using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BloodyStaggers
{
    public sealed class StaggersPierce : ModProjectile
    {
        private const int Lifetime = 12;
        private bool emitted;
        private bool KillingBlow => Projectile.ai[2] == 1f;
        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.tileCollide = false;
            Projectile.timeLeft = Lifetime;
        }

        public override bool? CanDamage() => false;
        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            if (Main.dedServ || emitted)
                return;

            emitted = true;
            Vector2 aim = Projectile.ai[0].ToRotationVector2();
            if (Projectile.ai[1] == 1f)
            {
                for (int i = 0; i < (KillingBlow ? 6 : 3); i++)
                {
                    Vector2 drift = Main.rand.NextVector2Circular(1.9f, 1.5f) - aim * 0.8f;
                    Dust puff = Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, drift, 135,
                        new Color(96, 73, 77), Main.rand.NextFloat(0.7f, 1f));
                    puff.noGravity = true;
                    puff.noLight = true;
                }
            }
            int drops = KillingBlow ? 23 : 10;
            for (int i = 0; i < drops; i++)
            {
                float spread = KillingBlow ? 1.22f : 0.55f;
                Vector2 speed = aim.RotatedBy(Main.rand.NextFloat(-spread, spread))
                    * Main.rand.NextFloat(1.9f, KillingBlow ? 7.4f : 5.2f);
                speed.Y -= Main.rand.NextFloat(0f, KillingBlow ? 2.0f : 0.9f);
                Vector2 position = Projectile.Center + Main.rand.NextVector2Circular(3f, 3f);
                Dust drop = Dust.NewDustPerfect(position, DustID.Blood, speed, 18,
                    i % 3 == 0 ? new Color(165, 31, 54) : new Color(99, 13, 30), Main.rand.NextFloat(0.72f, KillingBlow ? 1.54f : 1.15f));
                drop.noGravity = i % 4 == 0;
                drop.noLight = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            float progress = 1f - Projectile.timeLeft / (float)Lifetime;
            float fade = 1f - MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((progress - 0.42f) / 0.58f, 0f, 1f));
            Vector2 aim = Projectile.ai[0].ToRotationVector2();
            Vector2 center = Projectile.Center - Main.screenPosition + aim * 12f;
            StaggersEffects.Draw(Main.spriteBatch, StaggersEffects.Style.Pierce, center,
                new Vector2(112f, 62f), Projectile.ai[0], progress, fade, Projectile.ai[1] == 1f);
            return false;
        }

        internal static void DrawRay(Vector2 from, Vector2 to, Color color, float width)
        {
            Vector2 delta = to - from;
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, from, new Rectangle(0, 0, 1, 1), color,
                delta.ToRotation(), new Vector2(0f, 0.5f), new Vector2(delta.Length(), width), SpriteEffects.None, 0);
        }
    }
}
