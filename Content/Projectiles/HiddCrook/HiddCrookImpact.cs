using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.HiddCrook
{
    public sealed class HiddCrookImpact : ModProjectile, IPixelatedPrimitiveRenderer
    {
        private const int Duration = 15;
        private const int RingSegments = 22;
        private readonly Vector2[] ring = new Vector2[RingSegments + 1];
        private float Fade => Projectile.timeLeft / (float)Duration;
        private float Heft => MathHelper.Clamp(Projectile.ai[0], 0.5f, 3f);
        public override string Texture => "Terraria/Images/MagicPixel";
        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.tileCollide = false;
            Projectile.timeLeft = Duration;
        }

        public override bool? CanDamage() => false;

        public override void AI()
        {
            if (Main.dedServ || Projectile.localAI[0]++ > 0f)
                return;

            float heft = Heft;
            SoundEngine.PlaySound(SoundID.Item70 with { Volume = 0.64f, Pitch = 0.12f - heft * 0.09f },
                Projectile.Center);
            for (int i = 0; i < 10 + (int)(heft * 4f); i++)
            {
                Vector2 velocity = Main.rand.NextVector2Circular(2.4f + heft, 2.8f) - Vector2.UnitY;
                Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted, velocity,
                    newColor: i % 3 == 0 ? new Color(222, 232, 194) : new Color(106, 184, 168),
                    Scale: Main.rand.NextFloat(0.65f, 1.15f));
                dust.noGravity = i % 2 == 0;
            }
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            float expansion = MathHelper.Clamp((Duration - Projectile.timeLeft) / 7f, 0f, 1f);
            float radius = MathHelper.Lerp(6f, HiddCrookMass.BlastRadius(Projectile.ai[0]), 1f - (1f - expansion) * (1f - expansion));
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * MathHelper.TwoPi / RingSegments;
                Vector2 direction = angle.ToRotationVector2();
                ring[i] = Projectile.Center + direction * radius;
            }
            ring[RingSegments] = ring[0];
            PrimitiveRenderer.RenderTrail(ring, new PrimitiveSettings(RingWidth, RingColor, Pixelate: true), 24);
        }

        private float RingWidth(float completion) => 0.5f + Fade * (2.0f + 0.5f * Heft);
        private Color RingColor(float completion) => new Color(144, 224, 190) * (Fade * Fade * 0.8f);

        public override bool PreDraw(ref Color lightColor)
        {
            float flash = MathHelper.Clamp(Fade * 2f - 1f, 0f, 1f);
            Vector2 screen = Projectile.Center - Main.screenPosition;
            Rectangle pixel = new(0, 0, 1, 1);
            Color flare = new Color(234, 247, 200, 0) * (flash * flash);
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, screen, pixel, flare, 0.2f, new Vector2(0.5f),
                new Vector2(18f, 2f) * flash, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, screen, pixel, flare, -1.37f, new Vector2(0.5f),
                new Vector2(12f, 2f) * flash, SpriteEffects.None, 0);
            return false;
        }
    }
}
