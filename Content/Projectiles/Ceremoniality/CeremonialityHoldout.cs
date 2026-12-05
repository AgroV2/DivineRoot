using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Projectiles.Common;
using MusketItem = DivineRoot.Content.Items.Weapons.Ceremoniality;

namespace DivineRoot.Content.Projectiles.Ceremoniality
{
    public sealed class CeremonialityHoldout : RangerHoldout
    {
        internal const int CockingTicks = 30;
        private const int FallEnd = 2;
        private const int ReachStart = 6;
        private const int CockStart = 12;
        private const int CockEnd = 24;
        private const int FlashDuration = 5;
        private const float LoweredAngle = 0.93f;

        private static readonly Vector2 Muzzle = new(161f, 12f);
        private static readonly Vector2 Chamber = new(75f, 12f);
        private static readonly Vector2 ForeGrip = new(66f, 23f);
        private static readonly Vector2 SerpentinePivot = new(63f, 19f);
        private static readonly Vector2 SerpentineOrigin = new(13f, 19f);
        private static readonly Vector2 HookOffset = new(4f, -16f);
        private static readonly Vector2 KnuckleOffset = new(7f, -3f);
        private static readonly SoundStyle FireSound = new("DivineRoot/Assets/Sounds/Ceremoniality/CeremonialityShot")
        {
            Volume = 0.85f,
            PitchVariance = 0.09f
        };

        private bool firstShotRequested = true;
        private Vector2 flashPoint;
        private Vector2 flashDirection;
        private ulong flashUntil;
        private int CockAge => (int)Projectile.ai[0];
        private float CockingReach => Ease(CockAge, ReachStart, CockStart) * (1f - Ease(CockAge, CockEnd, CockingTicks));
        internal float BackArmDrawScale => 1f + 0.38f * CockingReach;

        protected override int WeaponItemType => ModContent.ItemType<MusketItem>();
        protected override Vector2 GripOrigin => new Vector2(50f, 21f);

        protected override void UpdateHoldout()
        {
            if (CockAge < CockingTicks)
            {
                Projectile.ai[0]++;
                if (HasInputAuthority && CockAge is CockStart or CockEnd or CockingTicks)
                    Projectile.netUpdate = true;
            }

            if (CockAge < CockingTicks || !HasInputAuthority)
                return;

            bool wantsToFire = CanReadInput && (firstShotRequested || Owner.controlUseItem || Main.mouseLeft);
            firstShotRequested = false;
            if (!wantsToFire || !TryFireRound())
                Projectile.Kill();
        }

        private bool TryFireRound()
        {
            if (Owner.HeldItem.ModItem is not MusketItem item ||
                !item.SpendRound(Owner, out int bullet, out float speed, out int damage,
                    out float knockback, out int ammoItemId))
                return false;

            var source = new EntitySource_ItemUse_WithAmmo(Owner, Owner.HeldItem, ammoItemId,
                CeremonialityTracer.ShotContext);
            Projectile.NewProjectile(source, WeaponPoint(Chamber), Aim * speed, bullet,
                damage, knockback, Owner.whoAmI);
            Projectile.ai[0] = 0f;
            KickBack(7f);
            return true;
        }

        protected override void OnRecoil()
        {
            if (Main.dedServ)
                return;

            flashDirection = Projectile.velocity.SafeNormalize(Aim);
            int facing = System.Math.Abs(flashDirection.X) > 0.002f ? (flashDirection.X < 0f ? -1 : 1) : Facing;
            Vector2 muzzleOffset = Muzzle - GripOrigin;
            muzzleOffset.Y *= facing;
            flashPoint = Projectile.Center + muzzleOffset.RotatedBy(flashDirection.ToRotation());
            if (!HasInputAuthority)
                flashPoint += flashDirection * RecoilOffset;

            flashUntil = (ulong)Main.GameUpdateCount + FlashDuration;
            SoundEngine.PlaySound(FireSound, flashPoint);
            Lighting.AddLight(flashPoint, 0.9f, 0.45f, 0.18f);

            SpawnMuzzleSmoke();

            for (int i = 0; i < 5; i++)
            {
                Vector2 velocity = flashDirection.RotatedBy(Main.rand.NextFloat(-0.46f, 0.46f)) * Main.rand.NextFloat(2.2f, 5.7f);
                Dust spark = Dust.NewDustPerfect(flashPoint, DustID.Torch, velocity, 0, default,
                    Main.rand.NextFloat(0.65f, 1f));
                spark.noGravity = true;
            }
        }

        private void SpawnMuzzleSmoke()
        {
            Vector2 normal = new(-flashDirection.Y, flashDirection.X);
            for (int i = 0; i < 22; i++)
            {
                bool jet = i < 8;
                float spread = jet ? 0.28f : 0.77f;
                float speed = jet ? Main.rand.NextFloat(2.7f, 4.6f) : Main.rand.NextFloat(0.45f, 1.7f);
                Vector2 velocity = flashDirection.RotatedBy(Main.rand.NextFloat(-spread, spread)) * speed;
                velocity.Y -= Main.rand.NextFloat(0.3f, 1.1f);

                float width = jet ? 2f : 5f;
                Vector2 position = flashPoint + flashDirection * Main.rand.NextFloat(2f, 10f)
                    + normal * Main.rand.NextFloat(-width, width);
                Color color = Color.Lerp(new Color(194, 178, 167), new Color(91, 80, 92), Main.rand.NextFloat());
                float scale = jet ? Main.rand.NextFloat(1.2f, 1.7f) : Main.rand.NextFloat(1.65f, 2.4f);
                Dust smoke = Dust.NewDustPerfect(position, DustID.Smoke, velocity, jet ? 75 : 95, color, scale);
                smoke.noGravity = true;
            }
        }

        private float SerpentineAngle()
        {
            if (CockAge < FallEnd)
                return LoweredAngle * Ease(CockAge, 0, FallEnd);

            return LoweredAngle * (1f - Ease(CockAge, CockStart, CockEnd));
        }

        protected override void PoseSupportArm()
        {
            float grip = CockingReach;
            Vector2 hook = SerpentinePivot + HookOffset.RotatedBy(SerpentineAngle());
            Vector2 target = WeaponPoint(Vector2.Lerp(ForeGrip, hook + KnuckleOffset, grip));
            Vector2 shoulder = Owner.MountedCenter + new Vector2(-Facing * 3f, 3f * Owner.gravDir);
            Vector2 arm = target - shoulder;
            var stretch = grip < 0.5f && arm.LengthSquared() < 14f * 14f
                ? Player.CompositeArmStretchAmount.ThreeQuarters
                : Player.CompositeArmStretchAmount.Full;
            Owner.SetCompositeArmBack(true, stretch, arm.ToRotation() - MathHelper.PiOver2);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawSerpentine(lightColor);
            DrawWeapon(TextureAssets.Projectile[Type].Value, null, lightColor);
            DrawMuzzleFlash();
            return false;
        }

        private void DrawMuzzleFlash()
        {
            ulong now = (ulong)Main.GameUpdateCount;
            if (flashUntil <= now)
                return;

            float brightness = (flashUntil - now) / (float)FlashDuration;
            Vector2 normal = new(-flashDirection.Y, flashDirection.X);
            Vector2 tip = flashPoint + flashDirection * (9f + brightness * 11f);
            var orange = new Color(255, 130, 43, 0) * brightness;
            var white = new Color(255, 235, 180, 0) * brightness;
            CeremonialityTracer.DrawStreak(flashPoint - flashDirection * 2f, tip, orange * 0.55f, 6f * brightness);
            CeremonialityTracer.DrawStreak(flashPoint, tip - flashDirection * 4f, white, 2.5f * brightness);
            CeremonialityTracer.DrawStreak(flashPoint, flashPoint + (flashDirection + normal) * 7f, orange, 1.5f * brightness);
            CeremonialityTracer.DrawStreak(flashPoint, flashPoint + (flashDirection - normal) * 5f, orange, 1.5f * brightness);
        }

        private void DrawSerpentine(Color lightColor)
        {
            Texture2D texture = ModContent.Request<Texture2D>(Texture + "Serpentine").Value;
            Vector2 origin = SerpentineOrigin;
            SpriteEffects flip = Facing < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            if (Facing < 0)
                origin.Y = texture.Height - origin.Y;

            Main.EntitySpriteDraw(texture, WeaponPoint(SerpentinePivot) - Main.screenPosition,
                null, lightColor, AimAngle + SerpentineAngle() * Facing, origin, 1f, flip, 0);
        }

        private static float Ease(int age, int start, int end) =>
            MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((age - start) / (float)(end - start), 0f, 1f));
    }
}
