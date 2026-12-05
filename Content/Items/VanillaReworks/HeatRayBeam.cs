using System;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.VanillaReworks
{
    public sealed class HeatRayBeam : ModProjectile, IPixelatedPrimitiveRenderer
    {
        private const float MaxRange = 1600f;
        private const float HitWidth = 10f;
        private static readonly Vector2 Grip = new(14f, 23f);
        private static readonly Vector2 Muzzle = new(49f, 14f);
        private readonly float[] raySamples = new float[3];
        private readonly Vector2[] beamSpine = new Vector2[40];
        private readonly Vector2[] filament = new Vector2[40];
        private Vector2 aim = Vector2.UnitX;
        private Vector2 syncedAim;
        private Vector2 muzzle;
        private float reach;
        private float intensity;
        private int age;
        private int facing = 1;

        private Player Owner => Main.player[Projectile.owner];
        public override string Texture => HeatRayRework.ArtPath;

        public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)MaxRange + 100;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 8;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.netImportant = true;
            Projectile.hide = true;
            Projectile.timeLeft = 90;
            Projectile.usesLocalNPCImmunity = true;
        }

        internal void Refresh(Vector2 direction, int damage, float knockback, int cadence)
        {
            Projectile.velocity = direction;
            Projectile.damage = damage;
            Projectile.knockBack = knockback;
            Projectile.ai[0] = cadence + 2;
            Projectile.ai[1] = cadence;
            Projectile.netUpdate = true;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanDamage() => Projectile.ai[0] > 0f && reach > 0f ? null : false;

        public override void AI()
        {
            if (!Owner.active || Owner.dead)
            {
                Projectile.Kill();
                return;
            }

            if (Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.Server)
            {
                if (Owner.HeldItem.type != ItemID.HeatRay)
                {
                    Projectile.Kill();
                    return;
                }

                if (Projectile.ai[0] > 0f && age >= 4 && (!Owner.controlUseItem || Owner.CCed || Owner.noItems))
                {
                    Projectile.ai[0] = 0f;
                    Projectile.netUpdate = true;
                }

                Projectile.velocity = (Main.MouseWorld - Owner.MountedCenter).SafeNormalize(Projectile.velocity);
                if (age % 3 == 0 && Vector2.DistanceSquared(syncedAim, Projectile.velocity) > 0.0003f)
                {
                    syncedAim = Projectile.velocity;
                    Projectile.netUpdate = true;
                }
            }

            aim = Projectile.velocity.SafeNormalize(new Vector2(Owner.direction, 0f));
            if (MathF.Abs(aim.X) > 0.002f)
                facing = aim.X < 0f ? -1 : 1;
            Owner.ChangeDir(facing);
            Owner.heldProj = Projectile.whoAmI;
            float armAngle = aim.ToRotation() - MathHelper.PiOver2;
            Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armAngle);
            Projectile.Center = Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armAngle);
            Vector2 offset = Muzzle - Grip;
            offset.Y *= facing;
            muzzle = Projectile.Center + offset.RotatedBy(aim.ToRotation());

            if (Projectile.ai[0] > 0f)
                Projectile.ai[0]--;
            Projectile.localNPCHitCooldown = Math.Max(1, (int)Projectile.ai[1]);
            intensity = MathHelper.Clamp(intensity + (Projectile.ai[0] > 0f ? 0.34f : -0.18f), 0f, 1f);
            if (intensity <= 0f)
            {
                if (Projectile.owner == Main.myPlayer || --Projectile.ai[0] < -15f)
                    Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 90;
            ScanBeam();
            if (!Main.dedServ)
                EmitHeat();
            age++;
        }

        private void ScanBeam()
        {
            reach = 0f;
            if (!Collision.CanHitLine(Owner.Center, 1, 1, muzzle, 1, 1))
                return;

            Collision.LaserScan(muzzle, aim, HitWidth, MaxRange, raySamples);
            reach = MathF.Min(raySamples[0], MathF.Min(raySamples[1], raySamples[2]));
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float contact = 0f;
            return reach > 0f && Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                muzzle, muzzle + aim * reach, HitWidth, ref contact);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.dedServ)
                return;

            Vector2 impact = muzzle + aim * MathHelper.Clamp(Vector2.Dot(target.Center - muzzle, aim), 0f, reach);
            for (int i = 0; i < 5; i++)
                Dust.NewDustPerfect(impact, DustID.Torch, Main.rand.NextVector2Circular(3f, 3f),
                    Scale: 1.25f).noGravity = true;
        }

        private void EmitHeat()
        {
            Vector3 heat = new Vector3(1f, 0.35f, 0.055f) * intensity;
            for (float distance = 0; distance < reach; distance += 48f)
                Lighting.AddLight(muzzle + aim * distance, heat);

            if (age % 2 != 0)
                return;

            Vector2 jet = aim.RotatedByRandom(0.28f) * Main.rand.NextFloat(2f, 5f);
            Dust.NewDustPerfect(muzzle, DustID.Torch, jet, Scale: 1.1f * intensity).noGravity = true;
            if (reach > 0f && reach < MaxRange - 2f)
            {
                Vector2 hit = muzzle + aim * Math.Max(0f, reach - 3f);
                for (int i = 0; i < 3; i++)
                    Dust.NewDustPerfect(hit, DustID.Torch, (-aim).RotatedByRandom(1.1f)
                        * Main.rand.NextFloat(2f, 6f), Scale: 1.35f * intensity).noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = ModContent.Request<Texture2D>(Texture).Value;
            Vector2 origin = facing == 1 ? Grip : new Vector2(Grip.X, texture.Height - Grip.Y);
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor,
                aim.ToRotation(), origin, 1f, facing == 1 ? SpriteEffects.None : SpriteEffects.FlipVertically, 0);

            Color hot = new Color(255, 190, 75, 0) * intensity;
            Vector2 normal = new(-aim.Y, aim.X);
            OnyxBoltVisual.DrawStreak(muzzle - aim * 7f, muzzle + aim * 14f, hot, 5f * intensity);
            OnyxBoltVisual.DrawStreak(muzzle - normal * 6f, muzzle + normal * 6f, hot, 2f * intensity);
            if (reach > 4f && reach < MaxRange - 2f)
            {
                Vector2 tip = muzzle + aim * reach;
                OnyxBoltVisual.DrawStreak(tip - normal * 8f * intensity, tip + normal * 8f * intensity,
                    hot, 3f * intensity);
            }
            return false;
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            if (intensity <= 0f || reach < 4f)
                return;

            for (int i = 0; i < beamSpine.Length; i++)
                beamSpine[i] = muzzle + aim * (reach * i / (beamSpine.Length - 1));

            float phase = age * 0.31f;
            PrimitiveRenderer.RenderTrail(beamSpine, new PrimitiveSettings(
                t => (23f + 4f * MathF.Sin(t * 28f - phase)) * Envelope(t),
                t => new Color(180, 35, 9, 0) * (0.42f * Envelope(t)), Pixelate: true), 64);
            PrimitiveRenderer.RenderTrail(beamSpine, new PrimitiveSettings(
                t => (11f + 2f * MathF.Sin(t * 42f - phase * 1.5f)) * Envelope(t),
                t => Color.Lerp(new Color(255, 124, 19, 0), new Color(255, 49, 9, 0), t)
                    * (0.92f * Envelope(t)), Pixelate: true), 64);
            PrimitiveRenderer.RenderTrail(beamSpine, new PrimitiveSettings(
                t => 4.8f * Envelope(t),
                t => new Color(255, 239, 159, 0) * Envelope(t), Pixelate: true), 64);

            Vector2 perpendicular = new(-aim.Y, aim.X);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < filament.Length; i++)
                {
                    float t = i / (float)(filament.Length - 1);
                    float wave = (8f + MathF.Sin(reach * t * 0.042f - phase) * 5f) * Envelope(t);
                    filament[i] = beamSpine[i] + perpendicular * (wave * side);
                }

                PrimitiveRenderer.RenderTrail(filament, new PrimitiveSettings(
                    t => 1.8f * Envelope(t),
                    t => new Color(255, 136, 39, 0) * (0.77f * Envelope(t)), Pixelate: true), 64);
            }
        }

        private float Envelope(float t) => intensity * (0.38f + 0.62f * MathF.Sin(MathHelper.Pi * t));
    }
}
