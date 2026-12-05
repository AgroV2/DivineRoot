using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Common
{
    public abstract class RangerHoldout : ModProjectile
    {
        private const float AimSyncThreshold = 0.018f;
        private int aimSyncTimer;
        private Vector2 lastSentAim;
        private int initialSelectedSlot = -1;
        private byte recoilSequence;

        protected Player Owner => Main.player[Projectile.owner];
        protected bool HasInputAuthority => Main.netMode != NetmodeID.Server && Projectile.owner == Main.myPlayer;
        protected Vector2 Aim { get; private set; } = Vector2.UnitX;
        protected float AimAngle => Aim.ToRotation();
        protected int Facing { get; private set; } = 1;
        protected float RecoilOffset { get; private set; }
        protected virtual float RecoilRecovery => 0.74f;
        protected virtual bool CanReadInput => !Owner.mouseInterface && !Owner.CCed && !Owner.noItems;
        protected abstract int WeaponItemType { get; }
        protected virtual Vector2 GripOrigin => Vector2.Zero;

        public sealed override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.hide = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.netImportant = true;
            Projectile.timeLeft = 2;
            Projectile.DamageType = DamageClass.Ranged;
        }

        public sealed override bool ShouldUpdatePosition() => false;
        public sealed override bool? CanDamage() => false;

        public sealed override void AI()
        {
            if (!Owner.active || Owner.dead)
            {
                Projectile.Kill();
                return;
            }

            if (initialSelectedSlot < 0)
                initialSelectedSlot = Owner.selectedItem;
            if (HasInputAuthority && (Owner.HeldItem.type != WeaponItemType || Owner.selectedItem != initialSelectedSlot))
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            UpdateAim();
            Owner.ChangeDir(Facing);
            Owner.heldProj = Projectile.whoAmI;
            RecoilOffset *= RecoilRecovery;

            PoseGrip();
            UpdateHoldout();
            PoseGrip();
            PoseSupportArm();
        }

        private void UpdateAim()
        {
            Vector2 fallback = new Vector2(Owner.direction, 0f);
            if (HasInputAuthority)
            {
                Projectile.velocity = (Main.MouseWorld - Owner.MountedCenter).SafeNormalize(Projectile.velocity.SafeNormalize(fallback));
                bool changed = Vector2.DistanceSquared(lastSentAim, Projectile.velocity) >= AimSyncThreshold * AimSyncThreshold;
                if (++aimSyncTimer >= 18 || (changed && aimSyncTimer >= 3))
                {
                    lastSentAim = Projectile.velocity;
                    Projectile.netUpdate = true;
                    aimSyncTimer = 0;
                }
            }

            Aim = Projectile.velocity.SafeNormalize(fallback);
            if (System.Math.Abs(Aim.X) > 0.002f)
                Facing = Aim.X < 0f ? -1 : 1;
            Projectile.direction = Facing;
            Projectile.spriteDirection = Facing;
            Projectile.rotation = AimAngle;
        }

        private void PoseGrip()
        {
            float armAngle = AimAngle - MathHelper.PiOver2;
            Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armAngle);
            Vector2 hand = Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armAngle);
            Projectile.Center = hand - Aim * RecoilOffset;
        }

        protected abstract void UpdateHoldout();
        protected virtual void PoseSupportArm() { }

        protected void KickBack(float pixels)
        {
            RecoilOffset = pixels;
            if (HasInputAuthority)
            {
                recoilSequence++;
                Projectile.netUpdate = true;
            }
            OnRecoil();
        }

        protected virtual void OnRecoil() { }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(recoilSequence);
            writer.Write(RecoilOffset);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            byte sequence = reader.ReadByte();
            float offset = reader.ReadSingle();
            if (sequence != recoilSequence)
            {
                recoilSequence = sequence;
                RecoilOffset = offset;
                if (offset > 0f)
                    OnRecoil();
            }
        }

        protected Vector2 WeaponPoint(Vector2 texturePoint) => Projectile.Center + WeaponOffset(texturePoint - GripOrigin);

        protected Vector2 WeaponOffset(Vector2 offset)
        {
            offset.Y *= Facing;
            return offset.RotatedBy(AimAngle);
        }

        protected void DrawWeapon(Texture2D texture, Rectangle? frame, Color color, int padding = 0)
        {
            SpriteEffects flip = Facing == -1 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Vector2 origin = GripOrigin + new Vector2(padding);
            if (flip == SpriteEffects.FlipVertically)
                origin.Y = (frame?.Height ?? texture.Height) - origin.Y;
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, frame,
                color, AimAngle, origin, 1f, flip, 0);
        }
    }
}
