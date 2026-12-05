using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Ceremoniality
{
    public sealed class CeremonialityImpact : ModProjectile
    {
        private const int Lifetime = 18;
        private const int SparkCount = 13;
        private static readonly Color Copper = new(246, 111, 63, 0);
        private static readonly Color SparkCore = new(255, 221, 158, 0);

        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Lifetime;
        }

        public override bool? CanDamage() => false;
        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            if (Main.dedServ || Projectile.localAI[0] != 0f)
                return;

            Projectile.localAI[0] = 1f;
            Vector2 point = Projectile.Center;
            Lighting.AddLight(point, 0.62f, 0.23f, 0.10f);
            for (int i = 0; i < 5; i++)
            {
                Vector2 velocity = Main.rand.NextVector2Circular(1.45f, 1.05f) - Vector2.UnitY * 0.45f;
                Dust smoke = Dust.NewDustPerfect(point, DustID.Smoke, velocity, 125,
                    new Color(111, 87, 91), Main.rand.NextFloat(0.65f, 1.15f));
                smoke.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 point = Projectile.Center;
            Vector2 forward = Projectile.ai[0].ToRotationVector2();
            float age = Lifetime - Projectile.timeLeft;
            float progress = age / Lifetime;
            float drift = (age + 1f) * (1f - progress * 0.46f);
            float patternRotation = Projectile.identity * 0.73f;
            for (int i = 0; i < SparkCount; i++)
            {
                float lifetime = Lifetime - i % 5 * 2f;
                float remaining = MathHelper.Clamp(1f - age / lifetime, 0f, 1f);
                if (remaining <= 0f)
                    continue;

                float angle = patternRotation + i * MathHelper.TwoPi / SparkCount;
                Vector2 velocity = angle.ToRotationVector2() * (1.05f + i % 4 * 0.45f) + forward * 0.72f;
                Vector2 position = point + velocity * drift - Vector2.UnitY * (age * progress * 0.24f);
                Vector2 direction = velocity.SafeNormalize(forward);
                Color color = Color.Lerp(Copper, SparkCore, remaining * remaining);
                CeremonialityTracer.DrawStreak(position - direction * (0.55f + remaining * 1.6f), position,
                    color * (remaining * remaining), 0.65f + remaining * 0.85f);
            }
            return false;
        }
    }
}
