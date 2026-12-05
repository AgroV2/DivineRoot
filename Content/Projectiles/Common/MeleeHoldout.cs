using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Common
{
    public abstract class MeleeHoldout : ModProjectile
    {
        private const float WindupEnd = 0.625f;
        private const float LinearCutStart = 0.46f;
        private const float LinearCutEnd = 0.73f;
        private int age;
        private int selectedSlot = -1;
        private byte cycle;
        private Vector2 previousGrip;
        private float previousBladeAngle;
        private bool sweepFromPreviousPose;
        private bool aimInitialized;
        private bool playedSwingSound;
        private float aimAngle;
        private float rotationOffset;

        protected Player Owner => Main.player[Projectile.owner];
        protected bool HasInputAuthority => Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.Server;
        protected abstract int WeaponItemType { get; }
        protected abstract Vector2 GripOrigin { get; }
        protected abstract Vector2 BladeTip { get; }
        protected virtual float BladeHitWidth => 14f;
        protected virtual bool FlipBladeOnRisingSwing => false;
        protected virtual bool UseLinearSwing => false;
        protected bool IsRisingSwing => Projectile.ai[1] < 0f;
        private bool FlipBladeVertically => (Owner.gravDir < 0f) ^ (FlipBladeOnRisingSwing && IsRisingSwing);
        protected float Progress { get; private set; }
        protected bool HasCrossedAim { get; private set; }
        protected float BladeAngle { get; private set; }
        protected int SwingDirection { get; private set; }
        protected float DrawScale { get; private set; } = 1f;
        protected bool IsCutting => age < (int)Projectile.ai[0] &&
            (UseLinearSwing ? Progress >= LinearCutStart && Progress <= LinearCutEnd : Progress >= WindupEnd);
        protected bool IsSwinging { get; private set; }

        public sealed override void SetDefaults()
        {
            Projectile.width = Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.hide = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.ownerHitCheck = true;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 2;
            Projectile.netImportant = true;
            Projectile.DamageType = DamageClass.Melee;
        }

        public sealed override bool? CanDamage() => IsSwinging ? null : false;
        public sealed override bool ShouldUpdatePosition() => false;

        public sealed override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float length = Vector2.Distance(GripOrigin, BladeTip) * DrawScale;
            int samples = sweepFromPreviousPose ? 4 : 1;
            for (int i = 1; i <= samples; i++)
            {
                float fraction = i / (float)samples;
                Vector2 hand = Vector2.Lerp(previousGrip, Projectile.Center, fraction);
                float angle = previousBladeAngle.AngleLerp(BladeAngle, fraction);
                float contact = 0f;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), hand,
                    hand + angle.ToRotationVector2() * length, BladeHitWidth * DrawScale, ref contact))
                    return true;
            }

            return false;
        }

        public sealed override void AI()
        {
            if (selectedSlot < 0)
                selectedSlot = Owner.selectedItem;
            int duration = System.Math.Max(1, (int)Projectile.ai[0]);
            if (!Owner.active || Owner.dead || age > duration + 1 ||
                (HasInputAuthority && (Owner.HeldItem.type != WeaponItemType || Owner.selectedItem != selectedSlot
                    || Owner.CCed || Owner.noItems)))
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            if (age >= duration)
            {
                IsSwinging = false;
                age++;
                return;
            }

            previousGrip = Projectile.Center;
            previousBladeAngle = BladeAngle;
            sweepFromPreviousPose = age > 0 && IsCutting;
            int tick = Math.Min(age + 1, duration - 1);
            Progress = tick / (float)duration;
            if (HasInputAuthority && !UseLinearSwing && Progress < WindupEnd)
            {
                Projectile.velocity = (Main.MouseWorld - Owner.MountedCenter).SafeNormalize(Projectile.velocity);
                if (age % 4 == 0)
                    Projectile.netUpdate = true;
            }

            Projectile.direction = Projectile.velocity.X < 0f ? -1 : 1;
            SwingDirection = (IsRisingSwing ? -1 : 1) * Projectile.direction * (int)Owner.gravDir;
            Owner.ChangeDir(Projectile.direction);
            if (Owner.HeldItem.type == WeaponItemType)
                DrawScale = Owner.GetAdjustedItemScale(Owner.HeldItem);

            float targetAim = Projectile.velocity.ToRotation();
            aimAngle = aimInitialized && !UseLinearSwing ? aimAngle.AngleLerp(targetAim, 0.1f) : targetAim;
            aimInitialized = true;
            int cutLength = duration - duration / 3;
            int cutTick = tick - duration / 3;
            float targetOffset;
            if (UseLinearSwing)
            {
                targetOffset = Progress < LinearCutStart
                    ? MathHelper.SmoothStep(64f, 82f, Progress / LinearCutStart)
                    : Progress <= LinearCutEnd
                        ? MathHelper.Lerp(82f, -56f, (Progress - LinearCutStart) / (LinearCutEnd - LinearCutStart))
                        : MathHelper.SmoothStep(-56f, -64f, (Progress - LinearCutEnd) / (1f - LinearCutEnd));
            }
            else if (IsCutting)
            {
                float cut = MathHelper.Clamp(cutTick / (float)cutLength, 0f, 1f);
                targetOffset = MathHelper.Lerp(150f, -120f, GuardEasing(cut));
            }
            else
            {
                float pullback = Utils.GetLerpValue(0.35f, 0.65f, Progress, true);
                targetOffset = 120f * (1f + pullback * 0.45f);
            }

            int firstHitTick = (int)(cutLength * 0.5f) + 1;
            int lastHitTick = Math.Max(firstHitTick, (int)(cutLength * 0.7f) - 1);
            IsSwinging = IsCutting && (UseLinearSwing || cutTick >= firstHitTick && cutTick <= lastHitTick
                || cutLength < 5 && tick == duration - 1);
            float nextOffset = MathHelper.ToRadians(-targetOffset * SwingDirection);
            rotationOffset = UseLinearSwing ? nextOffset : MathHelper.Lerp(rotationOffset, nextOffset, 0.2f);
            BladeAngle = aimAngle + rotationOffset;
            Projectile.Center = UseLinearSwing
                ? Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, ArmRotation)
                : Owner.Center;
            HasCrossedAim = (IsCutting && rotationOffset * SwingDirection >= 0f) || tick == duration - 1;
            if (IsCutting && !playedSwingSound &&
                (UseLinearSwing ? HasCrossedAim : cutTick >= (int)(cutLength * 0.4f)))
            {
                playedSwingSound = true;
                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item1 with
                    {
                        Volume = 0.8f,
                        Pitch = 0.45f,
                        PitchVariance = 0.2f
                    }, Owner.Center);
                }
            }
            Projectile.rotation = BladeAngle - SpriteOffset(BladeTip).ToRotation();
            Owner.GetModPlayer<MeleeHoldoutPosePlayer>().SwingProjectile = Projectile.whoAmI;
            ApplyArmPose();
            UpdateSwing();
            age++;
        }

        protected void BeginNextSwing(Vector2 aim, int duration, float direction, float shotSpeed, int damage, float knockback)
        {
            Projectile.velocity = aim;
            Projectile.ai[0] = duration;
            Projectile.ai[1] = direction;
            Projectile.ai[2] = shotSpeed;
            Projectile.damage = damage;
            Projectile.knockBack = knockback;
            cycle++;
            ResetCycle(0);
            Projectile.netUpdate = true;
        }

        private void ResetCycle(int elapsed)
        {
            age = elapsed;
            Progress = 0f;
            IsSwinging = false;
            playedSwingSound = false;
            Array.Clear(Projectile.localNPCImmunity, 0, Projectile.localNPCImmunity.Length);
            Projectile.numHits = 0;
            OnSwingReset();
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(cycle);
            writer.Write(age);
            writer.Write(aimInitialized);
            writer.Write(aimAngle);
            writer.Write(rotationOffset);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            byte incomingCycle = reader.ReadByte();
            int elapsed = reader.ReadInt32();
            bool syncedAimInitialized = reader.ReadBoolean();
            float syncedAim = reader.ReadSingle();
            float syncedOffset = reader.ReadSingle();
            if (cycle != incomingCycle)
            {
                cycle = incomingCycle;
                ResetCycle(elapsed);
            }
            aimAngle = syncedAim;
            rotationOffset = syncedOffset;
            aimInitialized = syncedAimInitialized;
        }

        private static float GuardEasing(float progress)
        {
            if (progress <= 0f || progress >= 1f)
                return progress;
            return progress < 0.5f
                ? 0.5f * MathF.Pow(2f, 20f * progress - 10f)
                : 1f - 0.5f * MathF.Pow(2f, -20f * progress - 10f);
        }

        private float ArmRotation
        {
            get
            {
                Vector2 axis = BladeAngle.ToRotationVector2();
                axis.Y *= Owner.gravDir;
                return axis.ToRotation() - MathHelper.ToRadians(95f);
            }
        }

        internal void ApplyArmPose()
        {
            Owner.heldProj = Projectile.whoAmI;
            float pose = ArmRotation;
            Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, pose);
            Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, pose);
        }

        protected virtual void OnSwingReset() { }
        protected virtual void UpdateSwing() { }

        protected Vector2 WeaponPoint(Vector2 point) =>
            Projectile.Center + SpriteOffset(point).RotatedBy(Projectile.rotation) * DrawScale;

        private Vector2 SpriteOffset(Vector2 point)
        {
            Vector2 offset = point - GripOrigin;
            return new Vector2(offset.X * Projectile.direction, FlipBladeVertically ? -offset.Y : offset.Y);
        }

        protected virtual void DrawSwingEffects(SpriteBatch batch) { }

        public sealed override bool PreDraw(ref Color lightColor)
        {
            DrawSwingEffects(Main.spriteBatch);
            Texture2D texture = ModContent.Request<Texture2D>(Texture).Value;
            bool left = Projectile.direction < 0;
            bool inverted = FlipBladeVertically;
            SpriteEffects effects = (left ? SpriteEffects.FlipHorizontally : SpriteEffects.None)
                | (inverted ? SpriteEffects.FlipVertically : SpriteEffects.None);
            Vector2 origin = new(left ? texture.Width - GripOrigin.X : GripOrigin.X,
                inverted ? texture.Height - GripOrigin.Y : GripOrigin.Y);
            Main.EntitySpriteDraw(texture, Projectile.Center + new Vector2(0f, Owner.gfxOffY) - Main.screenPosition, null, lightColor,
                Projectile.rotation, origin, DrawScale, effects, 0);
            return false;
        }
    }

    public sealed class MeleeHoldoutPosePlayer : ModPlayer
    {
        internal int SwingProjectile { get; set; } = -1;

        public override void FrameEffects()
        {
            if (SwingProjectile >= 0)
            {
                Projectile projectile = Main.projectile[SwingProjectile];
                if (projectile.active && projectile.owner == Player.whoAmI && projectile.ModProjectile is MeleeHoldout swing)
                    swing.ApplyArmPose();
                else
                    SwingProjectile = -1;
            }
        }
    }
}
