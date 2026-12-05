using System;
using StaggersItem = DivineRoot.Content.Items.Weapons.BloodyStaggers;
using DivineRoot.Content.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BloodyStaggers
{
    public sealed class StaggersHoldout : ModProjectile
    {
        internal const float MaxDashTravel = 480f;
        internal const float DashReach = 104f;
        private const int DashTicks = 16;
        private const int DashExitGraceTicks = 4;
        private const int SlamStart = 9;
        private const int SlamEnd = 15;
        private const float DashSpeed = 39f;
        private const float SlamReach = 144f;
        private const float SlamImpactReach = SlamReach * 0.79f;
        private static readonly Vector2 CrimsonGrip = new(38f, 15f);
        private static readonly Vector2 PaleGrip = new(40f, 17f);
        private bool playedCue;
        private bool movingPlayer;
        private bool landedDashHit;
        private int age;
        private Vector2 dashStart;
        private Vector2 slamImpact;
        private bool slamImpactPlanted;

        private Player Owner => Main.player[Projectile.owner];
        private bool Slam => Projectile.ai[0] == 0f;
        private int TargetIndex => (int)Projectile.ai[0] - 1;
        private int Age => age;
        private Vector2 Direction => Projectile.ai[1].ToRotationVector2();
        private int Facing => Direction.X >= 0f ? 1 : -1;
        private Player.CompositeArmStretchAmount ArmStretch => Slam && Age < SlamStart
            || !Slam && (Age == 1 || !DashInMotion)
                ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
        private bool DashInMotion => Age <= DashTicks && Projectile.ai[2] > 0f;
        private Vector2 Hand => Owner.GetFrontHandPosition(ArmStretch, AttackRotation(Age) - MathHelper.PiOver2)
            + new Vector2(0f, Owner.gfxOffY);
        private bool IsOwner => Main.myPlayer == Projectile.owner;

        public override string Texture => "DivineRoot/Content/Projectiles/BloodyStaggers/StaggersCrimson";

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 22;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanCutTiles() => false;
        public override bool CanHitPvp(Player target) => false;
        public override bool? CanDamage() => Slam ? Age >= SlamStart && Age <= SlamEnd
            : Age <= DashTicks && Projectile.ai[2] > 0f && !landedDashHit;

        public override void AI()
        {
            Player owner = Owner;
            if (!owner.active || owner.dead || owner.CCed || owner.noItems ||
                owner.HeldItem.type != ModContent.ItemType<StaggersItem>())
            {
                Projectile.Kill();
                return;
            }

            age++;
            if (Age == 1)
                dashStart = owner.Center;
            Projectile.Center = owner.MountedCenter;
            owner.heldProj = Projectile.whoAmI;
            owner.ChangeDir(Facing);
            float rotation = AttackRotation(Age);
            owner.SetCompositeArmFront(true, ArmStretch, rotation - MathHelper.PiOver2);
            float brace = Slam ? AttackRotation(Math.Max(1, Age - 3)) - Facing * 0.30f : rotation + Facing * 0.62f;
            owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, brace - MathHelper.PiOver2);

            if (!Main.dedServ && !playedCue && (!Slam || Age >= SlamStart))
            {
                playedCue = true;
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = Slam ? -0.38f : 0.24f }, Hand);
            }

            if (!Main.dedServ && Slam && Age >= SlamStart && Age <= SlamEnd && !slamImpactPlanted)
                TryFinishSlam();

            if (Slam || !IsOwner)
                return;

            if (Age > DashTicks || Projectile.ai[2] <= 0f)
            {
                EndMovement();
                return;
            }

            Vector2 aim = Direction;
            float traveled = Math.Max(0f, Vector2.Dot(owner.Center - dashStart, aim));
            float remaining = Projectile.ai[2] - traveled;
            if (remaining <= 1f)
            {
                EndDash();
                return;
            }

            Vector2 step = Collision.TileCollision(owner.position, aim * Math.Min(DashSpeed, remaining), owner.width, owner.height,
                gravDir: (int)owner.gravDir);
            if (Vector2.Dot(step, aim) <= 1f)
            {
                EndDash();
                return;
            }

            RefreshDashImmunity(owner);
            owner.velocity = step;
            movingPlayer = true;
        }

        private void EndMovement()
        {
            if (!movingPlayer)
                return;

            Owner.velocity *= 0.18f;
            movingPlayer = false;
        }

        private void EndDash()
        {
            Projectile.ai[2] = 0f;
            Projectile.netUpdate = true;
            EndMovement();
        }

        internal static void RefreshDashImmunity(Player player)
        {
            player.immune = true;
            player.immuneTime = Math.Max(player.immuneTime, DashExitGraceTicks);
            for (int i = 0; i < player.hurtCooldowns.Length; i++)
                player.hurtCooldowns[i] = Math.Max(player.hurtCooldowns[i], DashExitGraceTicks);
        }

        public override void OnKill(int timeLeft)
        {
            if (IsOwner)
                EndMovement();
        }

        public override bool? CanHitNPC(NPC target)
        {
            if ((!Slam && TargetIndex >= 0 && target.whoAmI != TargetIndex) ||
                !Collision.CanHitLine(Owner.Center, 1, 1, target.Center, 1, 1))
                return false;

            return null;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (!Slam)
                return HitsLine(targetHitbox, Hand - Direction * 8f, Hand + Direction * DashReach, 17f);

            for (int i = 0; i <= 6; i++)
            {
                Vector2 ray = AttackRotation(Age - i / 6f).ToRotationVector2();
                if (HitsLine(targetHitbox, Hand + ray * 10f, Hand + ray * SlamReach, 24f))
                    return true;
            }

            return false;
        }

        private static bool HitsLine(Rectangle box, Vector2 start, Vector2 end, float width)
        {
            float collisionPoint = 0f;
            return Collision.CheckAABBvLineCollision(new Vector2(box.X, box.Y), new Vector2(box.Width, box.Height),
                start, end, width, ref collisionPoint);
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = Slam && target.Center.X != Hand.X
                ? Math.Sign(target.Center.X - Hand.X) : Facing;
            if (Slam)
            {
                modifiers.SourceDamage *= 0.8f;
                modifiers.Knockback *= 1.6f;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!IsOwner)
                return;

            StaggersPlayer state = Owner.GetModPlayer<StaggersPlayer>();
            if (Slam)
                state.Mark(target);
            else
            {
                landedDashHit = true;
                if (TargetIndex >= 0)
                {
                    state.RewardMarkedDashHit();
                    SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.24f, Volume = 0.45f }, target.Center);
                }
            }

            bool killed = target.life <= 0 && (target.realLife < 0 || target.realLife == target.whoAmI);
            if (killed)
                state.RefillDash();

            Vector2 direction = Slam ? (target.Center - Hand).SafeNormalize(new Vector2(Facing, 0f)) : Direction;
            Vector2 impact = target.Center - direction * Math.Min(12f, target.width * 0.22f);
            Projectile.NewProjectile(Projectile.GetSource_OnHit(target), impact, Vector2.Zero,
                ModContent.ProjectileType<StaggersPierce>(), 0, 0f, Projectile.owner, direction.ToRotation(),
                Slam ? 1f : 0f, killed ? 1f : 0f);
        }

        private float AttackRotation(float tick)
        {
            if (!Slam)
            {
                float tipAngle = Age <= 1 ? -0.17f : DashInMotion ? 0f : 0.23f;
                return Projectile.ai[1] + tipAngle * Facing;
            }

            float localAngle = tick < SlamStart
                ? MathHelper.SmoothStep(0.20f, -1.44f, MathHelper.Clamp(tick / (SlamStart - 3), 0f, 1f))
                : tick > SlamEnd ? MathHelper.SmoothStep(1.44f, 0.94f, MathHelper.Clamp((tick - SlamEnd) / 7f, 0f, 1f))
                : MathHelper.Lerp(-1.44f, 1.44f, MathHelper.SmoothStep(0f, 1f,
                    MathHelper.Clamp((tick - SlamStart + 1) / (SlamEnd - SlamStart + 1), 0f, 1f)));
            return Projectile.ai[1] + localAngle * Facing;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D spear = Slam
                ? ModContent.Request<Texture2D>("DivineRoot/Content/Projectiles/BloodyStaggers/StaggersIvory").Value
                : TextureAssets.Projectile[Type].Value;
            if (Slam)
                DrawSlamArc();
            else
                DrawDashWake();
            DrawSpear(spear, Hand, AttackRotation(Age), Color.Lerp(lightColor, Color.White, 0.50f));
            return false;
        }

        private void DrawDashWake()
        {
            if (Age <= 1)
                return;

            Vector2 aim = Direction;
            Vector2 front = Hand - Main.screenPosition + aim * (DashReach + 12f);
            float length = DashReach + Math.Min(166f, Vector2.Distance(Owner.Center, dashStart));
            float fade = 1f - MathHelper.Clamp((Age - DashTicks) / 6f, 0f, 1f);
            if (Projectile.ai[2] <= 0f)
                fade *= Projectile.timeLeft / 22f;

            StaggersEffects.Draw(Main.spriteBatch, StaggersEffects.Style.Dash, front - aim * (length * 0.5f),
                new Vector2(length, TargetIndex >= 0 ? 64f : 50f), aim.ToRotation(), 0f, fade, false);
        }

        private void DrawSlamArc()
        {
            if (Age < SlamStart)
            {
                float readied = MathHelper.Clamp((Age - 5f) / 3f, 0f, 1f);
                float angle = AttackRotation(Age);
                Vector2 tip = Hand + angle.ToRotationVector2() * (SlamReach - 12f);
                StaggersEffects.Draw(Main.spriteBatch, StaggersEffects.Style.Pierce, tip - Main.screenPosition,
                    new Vector2(42f, 24f), angle, 0.46f, readied * 0.63f, true);
                return;
            }

            float fade = 1f - MathHelper.Clamp((Age - SlamEnd) / 7f, 0f, 1f);
            float front = Math.Min(Age, SlamEnd);
            float tail = Math.Max(SlamStart - 1, front - 4.8f);
            float startAngle = AttackRotation(tail);
            float endAngle = AttackRotation(front);
            float span = Math.Min(1.45f, MathF.Abs(endAngle - startAngle) * 0.5f + 0.10f);
            StaggersEffects.Draw(Main.spriteBatch, StaggersEffects.Style.Slam, Hand - Main.screenPosition,
                new Vector2(SlamReach * (2f / 0.82f)), (startAngle + endAngle) * 0.5f, span * Facing, fade, true);

            if (Age >= SlamEnd && slamImpactPlanted)
            {
                float impactProgress = MathHelper.Clamp((Age - SlamEnd) / 7f, 0f, 1f);
                Vector2 shockSize = new(26f + 30f * impactProgress, 48f + 48f * impactProgress);
                StaggersEffects.Draw(Main.spriteBatch, StaggersEffects.Style.Slam, slamImpact - Main.screenPosition,
                    shockSize, AttackRotation(SlamEnd) - Facing * MathHelper.PiOver2, 1.43f, fade * fade * 0.9f, true);
            }
        }

        private void TryFinishSlam()
        {
            Vector2 origin = Hand;
            Vector2 direction = AttackRotation(Age).ToRotationVector2();
            Vector2 impact = origin + direction * SlamImpactReach;
            bool hitSurface = false;
            for (int i = 1; i <= 24; i++)
            {
                Vector2 point = origin + direction * (SlamReach * i / 24f);
                if (!Collision.SolidCollision(point - new Vector2(2f), 4, 4))
                    continue;

                impact = point - direction * 5f;
                hitSurface = true;
                break;
            }

            if (!hitSurface && Age < SlamEnd)
                return;

            slamImpactPlanted = true;
            slamImpact = impact;
            SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.56f, Volume = hitSurface ? 0.42f : 0.24f }, impact);
            for (int i = 0; i < (hitSurface ? 10 : 5); i++)
            {
                Vector2 velocity = -direction * Main.rand.NextFloat(1.3f, 3.1f) + Main.rand.NextVector2Circular(2.3f, 1.6f);
                Dust spark = Dust.NewDustPerfect(impact, DustID.Torch, velocity, 145,
                    i % 3 == 0 ? new Color(162, 106, 72) : new Color(104, 115, 142), 0.68f);
                spark.noGravity = true;
                spark.noLight = true;
                if (hitSurface)
                {
                    Dust cloud = Dust.NewDustPerfect(impact, DustID.Smoke, velocity * 0.59f, 120,
                        new Color(119, 113, 111), Main.rand.NextFloat(0.85f, 1.25f));
                    cloud.noGravity = true;
                    cloud.noLight = true;
                }
            }
        }

        private void DrawSpear(Texture2D texture, Vector2 position, float angle, Color tint)
        {
            SpriteEffects flip = Facing < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Vector2 grip = Slam ? PaleGrip : CrimsonGrip;
            Vector2 origin = new(grip.X, Facing < 0 ? texture.Height - grip.Y : grip.Y);
            Main.EntitySpriteDraw(texture, position - Main.screenPosition, null, tint, angle, origin, 1f, flip, 0);
        }
    }
}
