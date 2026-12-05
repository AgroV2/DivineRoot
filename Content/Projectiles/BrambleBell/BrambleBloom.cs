using System;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BrambleBell
{
    public sealed class BrambleBloom : ModProjectile, IPixelatedPrimitiveRenderer
    {
        private const int Lifetime = 21;
        private const int ExpansionTicks = 8;
        private const int RingSegments = 32;
        private const float BlastRadius = 64f;
        private readonly Vector2[] ring = new Vector2[RingSegments + 1];
        private readonly Vector2[] branch = new Vector2[5];
        private bool started;
        private const int EmberCount = 16;
        private int Age => Lifetime - Projectile.timeLeft;
        private float Fade => Projectile.timeLeft / (float)Lifetime;
        private float Radius => RadiusAt(Age);

        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = (int)(BlastRadius * 2);
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanCutTiles() => false;
        public override bool CanHitPvp(Player target) => false;
        public override bool? CanDamage() => Age <= ExpansionTicks;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
            DistanceSquaredTo(targetHitbox) <= Radius * Radius;

        public override bool? CanHitNPC(NPC target)
        {
            Vector2 closest = ClosestPoint(target.Hitbox);
            return Collision.CanHitLine(Projectile.Center, 1, 1, closest, 1, 1) ||
                Collision.CanHitLine(Projectile.Center, 1, 1, target.position, target.width, target.height) ? null : false;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.SourceDamage *= DamageScale(MathF.Sqrt(DistanceSquaredTo(target.Hitbox)));
        }

        private Vector2 ClosestPoint(Rectangle hitbox)
        {
            Vector2 center = Projectile.Center;
            return new Vector2(MathHelper.Clamp(center.X, hitbox.Left, hitbox.Right),
                MathHelper.Clamp(center.Y, hitbox.Top, hitbox.Bottom));
        }

        private float DistanceSquaredTo(Rectangle hitbox) =>
            Vector2.DistanceSquared(Projectile.Center, ClosestPoint(hitbox));

        internal static float RadiusAt(int age)
        {
            float remaining = 1f - MathHelper.Clamp(age / (float)ExpansionTicks, 0f, 1f);
            return BlastRadius - (BlastRadius - 16f) * remaining * remaining;
        }

        internal static float DamageScale(float distance)
        {
            float falloff = MathHelper.Clamp((distance - 22f) / (BlastRadius - 22f), 0f, 1f);
            return MathHelper.Lerp(1f, 0.55f, falloff);
        }

        public override void AI()
        {
            if (Main.dedServ)
                return;

            Lighting.AddLight(Projectile.Center, 0.15f * Fade, 0.36f * Fade, 0.30f * Fade);
            if (started)
                return;

            started = true;
            SoundEngine.PlaySound(SoundID.Item62, Projectile.Center);
            for (int i = 0; i < 26; i++)
            {
                float angle = i * MathHelper.TwoPi / 26f + Projectile.ai[0];
                Vector2 direction = angle.ToRotationVector2();
                Dust fleck = Dust.NewDustPerfect(Projectile.Center + direction * 5f, DustID.TintableDustLighted,
                    direction * Main.rand.NextFloat(2.4f, 5.3f), newColor: i % 3 == 0 ?
                    new Color(242, 217, 149) : new Color(112, 205, 166), Scale: Main.rand.NextFloat(0.65f, 1.05f));
                fleck.noGravity = true;
            }
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            Vector2 center = Projectile.Center;
            float radius = Radius;
            float orientation = Projectile.ai[0];
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * MathHelper.TwoPi / RingSegments;
                float ripple = MathF.Sin(angle * 7f + orientation) * radius * 0.035f;
                ring[i] = center + angle.ToRotationVector2() * (radius + ripple);
            }
            ring[RingSegments] = ring[0];
            PrimitiveRenderer.RenderTrail(ring, new PrimitiveSettings(ShockWidth, ShockColor, Pixelate: true), 36);
            PrimitiveRenderer.RenderTrail(ring, new PrimitiveSettings(RingWidth, RingColor, Pixelate: true), 36);

            for (int i = 0; i < 7; i++)
            {
                float angle = orientation + i * MathHelper.TwoPi / 7f;
                float handedness = i % 2 == 0 ? -1f : 1f;
                branch[0] = center + angle.ToRotationVector2() * (radius * 0.18f);
                branch[1] = center + (angle + 0.21f * handedness).ToRotationVector2() * (radius * 0.38f);
                branch[2] = center + (angle + 0.11f * handedness).ToRotationVector2() * (radius * 0.59f);
                branch[3] = center + (angle - 0.10f * handedness).ToRotationVector2() * (radius * 0.76f);
                branch[4] = center + (angle - 0.22f * handedness).ToRotationVector2() * (radius * 0.91f);
                PrimitiveRenderer.RenderTrail(branch, new PrimitiveSettings(BranchWidth, BranchColor, Pixelate: true), 10);
            }
        }

        private float ShockWidth(float _) => 1.8f + 6f * Fade;
        private Color ShockColor(float _) => new Color(53, 156, 125) * (Fade * Fade * 0.48f);
        private float RingWidth(float _) => 0.55f + 1.65f * Fade;
        private Color RingColor(float completion)
        {
            float crest = 0.7f + 0.3f * MathF.Sin(completion * MathHelper.TwoPi * 7f + Projectile.ai[0]);
            Color rim = Color.Lerp(new Color(109, 225, 187), new Color(246, 223, 151), crest * crest * crest);
            return rim * (Fade * Fade * crest);
        }

        private float BranchWidth(float completion) => 0.25f + 3.7f * Fade * (1f - completion);
        private Color BranchColor(float completion) =>
            Color.Lerp(new Color(33, 95, 100), new Color(204, 229, 197), completion) * (Fade * Fade * (1f - completion * 0.42f));

        public override bool PreDraw(ref Color lightColor)
        {
            float flash = 1f - MathHelper.Clamp(Age / 8f, 0f, 1f);
            if (flash > 0f)
            {
                float size = 0.65f + Age * 0.16f;
                BramblePod.DrawLight(Projectile.Center, new Color(111, 225, 166, 0) * (flash * 0.95f),
                    0f, new Vector2(size * 1.5f));
                BramblePod.DrawLight(Projectile.Center, new Color(251, 225, 157, 0) * (flash * flash),
                    Projectile.ai[0], new Vector2(size, size * 0.46f));
                BramblePod.DrawLight(Projectile.Center, new Color(255, 250, 221, 0) * (flash * flash),
                    Projectile.ai[0] + MathHelper.PiOver2, new Vector2(size * 0.7f, size * 0.23f));
            }

            for (int i = 0; i < EmberCount; i++)
            {
                float angle = Projectile.ai[0] + i * 2.399963f;
                float speed = 2.8f + i % 5 * 0.61f;
                Vector2 launch = angle.ToRotationVector2() * speed - Vector2.UnitY * 1.9f;
                Vector2 gravity = Vector2.UnitY * 0.24f;
                Vector2 position = Projectile.Center + launch * Age + gravity * (Age * Age * 0.5f);
                Vector2 velocity = launch + gravity * Age;
                Color tint = i % 3 == 0 ? new Color(245, 210, 132, 0) : new Color(139, 239, 191, 0);
                float energy = Fade * Fade;
                BramblePod.DrawLight(position, tint * (0.83f * energy), velocity.ToRotation(),
                    new Vector2(0.09f + velocity.Length() * 0.025f, 0.10f) * (0.65f + Fade * 0.35f));
            }

            return false;
        }
    }
}
