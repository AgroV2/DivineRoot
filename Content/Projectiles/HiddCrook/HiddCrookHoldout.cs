using System;
using System.IO;
using DivineRoot.Content.Projectiles.EspirituSanto;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using CrookItem = DivineRoot.Content.Items.Weapons.HiddsCrook;

namespace DivineRoot.Content.Projectiles.HiddCrook
{
    public sealed class HiddCrookHoldout : ModProjectile, IPixelatedPrimitiveRenderer
    {
        private enum Move { AttackSpin, Stab, Bash, CarrySpin, Windup, Throw, Recover }
        private const int AttackSpinTicks = 21;
        private const int StabTicks = 14;
        private const int BashTicks = 15;
        private const int SpinTicks = 30;
        private const int WindupTicks = 14;
        private const int Frames = 4;
        private const float HookReach = 103f;
        private static readonly Vector2 Grip = new(37f, 22f);

        private Player Owner => Main.player[Projectile.owner];
        private bool IsOwner => Main.netMode != NetmodeID.Server && Projectile.owner == Main.myPlayer;
        private bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
        private Move State => (Move)(int)Projectile.ai[0];
        private int Age => (int)Projectile.ai[1];
        private int TargetIndex => (int)Projectile.ai[2] - 1;
        private Vector2 Aim => Projectile.velocity.SafeNormalize(new Vector2(Owner.direction, 0f));
        private Vector2 throwOffset;
        private float transitionRotation;
        private Vector2 gripWorld;
        private float rotation;
        private int facing = 1;
        private int frame;
        private bool hasPose;
        private Move seenMove;
        private int lastSpinCue = -1;
        private bool attackCue;
        private int catchCandidate = -1;
        private Vector2 previousGrip;
        private float previousRotation;
        private bool canSweep;
        private bool followUpOnPose;
        private const int TrailSamples = 8;
        private readonly Vector2[] trail = new Vector2[TrailSamples];
        private int trailCount;
        internal bool KeepsEnemy => State is Move.CarrySpin or Move.Windup or Move.Throw;
        internal Vector2 HookPoint => WeaponPoint(new Vector2(105f - frame * 2f, 23f + frame * 2f));
        internal float HookRotation => rotation;
        private Vector2 ThrowAim => throwOffset.SafeNormalize(Aim);

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 16;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 2;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanCutTiles() => false;
        public override bool CanHitPvp(Player target) => false;
        internal static float InitialAttack(bool stab, bool bash) =>
            (float)(stab ? Move.Stab : bash ? Move.Bash : Move.AttackSpin);

        public override bool? CanDamage() => State switch
        {
            Move.AttackSpin => Age is >= 4 and <= 19,
            Move.Stab => Age is >= 4 and <= 7,
            Move.Bash => Age is >= 6 and <= 11,
            _ => false
        };

        public override void AI()
        {
            if (!Owner.active || Owner.dead || IsOwner &&
                (Owner.HeldItem.type != ModContent.ItemType<CrookItem>() || Owner.noItems || Owner.CCed))
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Projectile.Center = Owner.MountedCenter;
            Owner.heldProj = Projectile.whoAmI;
            Owner.itemTime = Math.Max(Owner.itemTime, 2);
            Owner.itemAnimation = Math.Max(Owner.itemAnimation, 2);

            Projectile.ai[1]++;
            if (IsOwner)
                UpdateInput();
            if (!Projectile.active)
                return;

            previousGrip = gripWorld;
            previousRotation = rotation;
            bool changed = seenMove != State;
            canSweep = hasPose && !changed;
            UpdatePose();
            if (IsOwner && followUpOnPose)
                BeginCarry();
            UpdateCapture();

            if (!Main.dedServ)
            {
                PlayCues(changed);
                UpdateTrail(changed);
            }
            seenMove = State;
        }

        private void UpdateInput()
        {
            switch (State)
            {
                case Move.AttackSpin when Age >= AttackSpinTicks:
                case Move.Bash when Age >= BashTicks:
                    followUpOnPose = true;
                    break;
                case Move.Stab when Age >= StabTicks:
                    Owner.GetModPlayer<HiddCrookCombo>().FinishStab();
                    Owner.itemTime = 0;
                    Owner.itemAnimation = 0;
                    Projectile.Kill();
                    break;
                case Move.CarrySpin when GetTarget() == null:
                case Move.Windup when GetTarget() == null:
                    Enter(Move.Recover);
                    break;
                case Move.CarrySpin when Age >= SpinTicks:
                    NPC? target = GetTarget();
                    bool attached = target != null && target.GetGlobalNPC<HiddCrookCapture>().BelongsTo(Projectile);
                    Enter(attached ? Move.Windup : Move.Recover, attached ? TargetIndex : -1);
                    break;
                case Move.Windup when Age >= WindupTicks:
                    throwOffset = Main.MouseWorld - Owner.MountedCenter;
                    Enter(Move.Throw, TargetIndex);
                    break;
                case Move.Throw when Age >= 13:
                    Enter(Move.Recover);
                    break;
                case Move.Recover when Age >= 6:
                    Projectile.Kill();
                    break;
            }
        }

        private void BeginCarry()
        {
            followUpOnPose = false;
            if ((uint)catchCandidate < Main.maxNPCs)
            {
                NPC target = Main.npc[catchCandidate];
                Vector2 near = ClosestPoint(target.Hitbox, Owner.MountedCenter);
                if (target.active && target.life > 0 &&
                    Vector2.DistanceSquared(near, Owner.MountedCenter) <= HookReach * HookReach &&
                    Collision.CanHitLine(Owner.MountedCenter, 1, 1, near, 1, 1) &&
                    target.GetGlobalNPC<HiddCrookCapture>().CanCapture(target, Projectile))
                {
                    Enter(Move.CarrySpin, catchCandidate);
                    transitionRotation = (near - Owner.MountedCenter).SafeNormalize(Aim).ToRotation();
                    return;
                }
            }
            Enter(Move.Recover);
        }

        private void UpdateCapture()
        {
            NPC? target = GetTarget();
            if (target == null)
                return;

            HiddCrookCapture capture = target.GetGlobalNPC<HiddCrookCapture>();
            if (Authority && State == Move.CarrySpin && Age <= 12 && !capture.BelongsTo(Projectile))
            {
                Vector2 near = ClosestPoint(target.Hitbox, Owner.MountedCenter);
                if (Vector2.DistanceSquared(near, Owner.MountedCenter) <= HookReach * HookReach &&
                    Collision.CanHitLine(Owner.MountedCenter, 1, 1, near, 1, 1))
                    capture.Attach(target, Projectile);
            }
            else if (Authority && State == Move.Throw && capture.BelongsTo(Projectile))
            {
                capture.Throw(target, Projectile, Owner.MountedCenter, throwOffset);
            }

            if (KeepsEnemy && capture.BelongsTo(Projectile))
                capture.FollowFork(target, this);
        }

        private NPC? GetTarget()
        {
            if ((uint)TargetIndex >= Main.maxNPCs)
                return null;

            NPC target = Main.npc[TargetIndex];
            return target.active && target.life > 0 ? target : null;
        }

        private void Enter(Move move, int target = -1)
        {
            transitionRotation = rotation;
            Projectile.ai[0] = (float)move;
            Projectile.ai[1] = 0f;
            Projectile.ai[2] = target + 1;
            Projectile.netUpdate = true;
        }

        private void UpdatePose()
        {
            float aim = Aim.ToRotation();
            int originalFacing = Aim.X < 0f ? -1 : 1;
            facing = originalFacing;
            float reach = 0f;
            frame = 0;
            NPC? target = GetTarget();
            float mass = target == null ? 1f : target.GetGlobalNPC<HiddCrookCapture>().Mass;
            switch (State)
            {
                case Move.AttackSpin:
                    float sweep = Ease(Age / (float)AttackSpinTicks);
                    rotation = aim + facing * (0.22f - sweep * MathHelper.TwoPi);
                    reach = -4f + 6f * MathF.Sin(sweep * MathHelper.Pi);
                    frame = Age is >= 6 and <= 17 ? 1 : 0;
                    break;
                case Move.Stab:
                    float thrust = Ease((Age - 1) / 4f) * (1f - Ease((Age - 7) / 7f));
                    rotation = aim + MathHelper.Pi + facing * (0.29f - thrust * 0.29f);
                    reach = -18f - 14f * thrust;
                    break;
                case Move.Bash:
                    float lift = Ease(Age / 5f);
                    float chop = Ease((Age - 5) / 6f);
                    rotation = aim + facing * MathHelper.Lerp(0.24f - lift * 1.8f, 0.46f, chop);
                    reach = MathHelper.Lerp(-10f, 9f, chop);
                    frame = Age is >= 7 and <= 11 ? 2 : 0;
                    break;
                case Move.CarrySpin:
                    float spin = HiddCrookMass.SpinProgress(Age / (float)SpinTicks, mass);
                    rotation = transitionRotation - facing * spin * MathHelper.TwoPi * 2f;
                    reach = -8f;
                    frame = Math.Clamp(1 + (int)MathF.Round(mass * 0.65f + spin), 1, 3);
                    break;
                case Move.Windup:
                    Vector2 track = IsOwner ? (Main.MouseWorld - Owner.MountedCenter).SafeNormalize(Aim) : Aim;
                    if (IsOwner && Age % 3 == 0)
                    {
                        Projectile.velocity = track;
                        Projectile.netUpdate = true;
                    }
                    facing = track.X < 0f ? -1 : 1;
                    float back = MathHelper.Lerp(0.28f, 2.45f, Ease(Age / 8f));
                    float swing = Ease((Age - 8f) / 6f);
                    rotation = track.ToRotation() - facing * MathHelper.Lerp(back, -0.03f, swing);
                    reach = MathHelper.Lerp(-6f, 9f, swing);
                    frame = 3;
                    break;
                case Move.Throw:
                    Vector2 direction = ThrowAim;
                    facing = MathF.Abs(direction.X) < 0.002f ? originalFacing : direction.X < 0f ? -1 : 1;
                    float cast = Ease(Age / 6f);
                    rotation = direction.ToRotation() + facing * MathHelper.Lerp(0.03f, 0.32f, cast);
                    reach = MathHelper.Lerp(9f, 4f, cast);
                    frame = Age < 3 ? 2 : 0;
                    break;
                default:
                    rotation = transitionRotation + MathHelper.WrapAngle(aim + facing * 0.34f - transitionRotation) * Ease(Age / 6f);
                    reach = -5f;
                    break;
            }

            Owner.ChangeDir(facing);
            float arm = (State == Move.Stab ? rotation - MathHelper.Pi : rotation) - MathHelper.PiOver2;
            var stretch = State is Move.CarrySpin or Move.Windup ?
                Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
            Owner.SetCompositeArmFront(true, stretch, arm);
            gripWorld = Owner.GetFrontHandPosition(stretch, arm) + new Vector2(0f, Owner.gfxOffY)
                + rotation.ToRotationVector2() * reach;
            float slide = State is Move.CarrySpin or Move.Windup ? 10f : State == Move.Throw ? 10f * (1f - Ease(Age / 9f)) : 0f;
            Vector2 rear = WeaponPoint(new Vector2(State == Move.Stab ? 56f : 25f - slide, 22f));
            Vector2 shoulder = Owner.MountedCenter + new Vector2(-facing * 4f, -3f * Owner.gravDir);
            Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters,
                (rear - shoulder).ToRotation() - MathHelper.PiOver2);
            hasPose = true;
        }

        private Vector2 WeaponPoint(Vector2 point) => LocalPoint(point, gripWorld, rotation);

        private Vector2 LocalPoint(Vector2 point, Vector2 pivot, float angle)
        {
            Vector2 offset = point - Grip;
            offset.Y *= facing;
            return pivot + offset.RotatedBy(angle);
        }

        private static float Ease(float t) => MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(t, 0f, 1f));

        internal static Vector2 ClosestPoint(Rectangle box, Vector2 point) => new(
            MathHelper.Clamp(point.X, box.Left, box.Right), MathHelper.Clamp(point.Y, box.Top, box.Bottom));

        internal static bool HitsLine(Rectangle box, Vector2 start, Vector2 end, float width)
        {
            float distance = 0f;
            return Collision.CheckAABBvLineCollision(new Vector2(box.X, box.Y), new Vector2(box.Width, box.Height),
                start, end, width, ref distance);
        }

        public override bool? CanHitNPC(NPC target) =>
            Collision.CanHitLine(Owner.MountedCenter, 1, 1, target.position, target.width, target.height) ? null : false;

        private Vector2 StrikeTip => State == Move.Stab ? WeaponPoint(new Vector2(4f, 22f)) : HookPoint;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (!hasPose)
                return false;

            Vector2 start = State == Move.Stab ? new Vector2(26f, 22f) :
                State == Move.Bash ? new Vector2(68f, 22f) : new Vector2(8f, 22f);
            Vector2 end = State == Move.Stab ? new Vector2(4f, 22f) : new Vector2(105f - frame * 2f, 23f + frame * 2f);
            int samples = canSweep && Vector2.DistanceSquared(previousGrip, gripWorld) < 28f * 28f ? 4 : 0;
            for (int i = 0; i <= samples; i++)
            {
                float t = i * 0.25f;
                float angle = rotation + MathHelper.WrapAngle(previousRotation - rotation) * t;
                Vector2 pivot = Vector2.Lerp(gripWorld, previousGrip, t);
                Vector2 from = LocalPoint(start, pivot, angle);
                Vector2 to = LocalPoint(end, pivot, angle);
                if (HitsLine(targetHitbox, from, to, State == Move.Bash ? 15f : 10f))
                    return true;
            }
            return false;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.SourceDamage *= State switch
            {
                Move.Stab => 0.92f,
                Move.Bash => 1.3f,
                _ => 1f
            };

            if (SantoRunes.IsBoss(target) || ((State is Move.AttackSpin or Move.Bash) &&
                target.GetGlobalNPC<HiddCrookCapture>().CanCapture(target, Projectile)))
                modifiers.Knockback *= 0f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (IsOwner && (State is Move.AttackSpin or Move.Bash) && catchCandidate < 0 && target.life > 0 &&
                target.GetGlobalNPC<HiddCrookCapture>().CanCapture(target, Projectile))
                catchCandidate = target.whoAmI;

            if (Main.dedServ)
                return;

            Vector2 point = ClosestPoint(target.Hitbox, StrikeTip);
            Scatter(point, State == Move.Bash ? 14 : 7);
            if (State == Move.Bash)
                SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.55f, Pitch = -0.24f }, point);
        }

        private void PlayCues(bool changed)
        {
            if (!attackCue && Age >= (State == Move.Bash ? 6 : 4) &&
                (State is Move.AttackSpin or Move.Stab or Move.Bash))
            {
                attackCue = true;
                float pitch = State == Move.Stab ? 0.24f : State == Move.Bash ? -0.35f : -0.09f;
                SoundEngine.PlaySound(SoundID.Item1 with { Volume = 0.60f, Pitch = pitch }, gripWorld);
            }

            if (State == Move.CarrySpin && Age / 12 != lastSpinCue)
            {
                lastSpinCue = Age / 12;
                SoundEngine.PlaySound(SoundID.Item1 with { Volume = 0.45f, Pitch = 0.10f }, gripWorld);
                Scatter(HookPoint, 4);
            }

            if (changed && State == Move.Throw)
            {
                SoundEngine.PlaySound(SoundID.Item1 with { Volume = 0.7f, Pitch = -0.32f }, gripWorld);
                Scatter(HookPoint, 8);
            }
        }

        private static void Scatter(Vector2 point, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Dust fleck = Dust.NewDustPerfect(point, DustID.TintableDustLighted,
                    Main.rand.NextVector2Circular(2.6f, 2.6f), newColor: i % 3 == 0 ?
                    new Color(227, 235, 196) : new Color(110, 190, 173), Scale: 0.75f);
                fleck.noGravity = true;
            }
        }

        private void UpdateTrail(bool changed)
        {
            bool active = State is Move.AttackSpin or Move.Stab or Move.Bash or Move.CarrySpin or Move.Throw;
            if (changed || !active || trailCount > 0 && Vector2.DistanceSquared(trail[0], StrikeTip) > 64f * 64f)
                trailCount = 0;
            if (!active || trailCount > 0 && Vector2.DistanceSquared(trail[0], StrikeTip) < 0.25f)
                return;

            trailCount = Math.Min(trailCount + 1, TrailSamples);
            for (int i = trailCount - 1; i > 0; i--)
                trail[i] = trail[i - 1];
            trail[0] = StrikeTip;
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            if (trailCount < 3)
                return;
            var points = new ArraySegment<Vector2>(trail, 0, trailCount);
            PrimitiveRenderer.RenderTrail(points, new PrimitiveSettings(WakeWidth, WakeColor, Pixelate: true), 15);
            PrimitiveRenderer.RenderTrail(points, new PrimitiveSettings(EdgeWidth, EdgeColor, Pixelate: true), 15);
        }

        private float WakeWidth(float completion) => 0.4f + (State == Move.Bash ? 6f : 4f) * (1f - completion);
        private static float EdgeWidth(float completion) => 0.25f + 1.3f * (1f - completion);
        private static Color WakeColor(float completion) => new Color(57, 154, 146) * (0.47f * (1f - completion));
        private static Color EdgeColor(float completion) => new Color(220, 242, 205) * (0.76f * (1f - completion) * (1f - completion));

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(transitionRotation);
            writer.Write(throwOffset.X);
            writer.Write(throwOffset.Y);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            transitionRotation = reader.ReadSingle();
            throwOffset = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (!hasPose)
                return false;

            Texture2D texture = TextureAssets.Projectile[Type].Value;
            int height = texture.Height / Frames;
            Rectangle source = new(0, frame * height, texture.Width, height);
            bool flip = facing < 0;
            Vector2 origin = new(Grip.X, flip ? height - Grip.Y : Grip.Y);
            Main.EntitySpriteDraw(texture, gripWorld - Main.screenPosition, source, lightColor, rotation,
                origin, 1f, flip ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);
            if ((State == Move.Windup && Age >= 7) || (State == Move.Stab && Age >= 11))
            {
                Vector2 tip = StrikeTip - Main.screenPosition;
                Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, tip, new Rectangle(0, 0, 1, 1),
                    new Color(228, 250, 217, 0), rotation, new Vector2(0.5f), new Vector2(10f, 2f), SpriteEffects.None, 0);
            }
            return false;
        }
    }
}
