using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Curlwood
{
    public sealed class CurlwoodSeed : ModProjectile
    {
        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.SentryShot[Type] = true;
            ProjectileID.Sets.SummonTagDamageMultiplier[Type] = 0.45f;
            ProjectileID.Sets.TrailCacheLength[Type] = 4;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 48;
            Projectile.tileCollide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (Projectile.localAI[0]++ == 0f && !Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item5 with { Volume = 0.25f, Pitch = 0.36f, PitchVariance = 0.14f, MaxInstances = 2 },
                    Projectile.Center);
                Scatter(3, -Projectile.velocity * 0.09f, new Color(143, 195, 185));
            }
        }

        public override void OnKill(int timeLeft)
        {
            if (!Main.dedServ && timeLeft > 0)
                Scatter(5, -Projectile.velocity * 0.16f, new Color(170, 182, 104));
        }

        private void Scatter(int count, Vector2 drift, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                Dust fleck = Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted,
                    drift + Main.rand.NextVector2Circular(1.4f, 1.3f), newColor: color, Scale: Main.rand.NextFloat(0.55f, 0.85f));
                fleck.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D sprite = TextureAssets.Projectile[Type].Value;
            Vector2 origin = sprite.Size() * 0.5f;
            Color tint = Color.Lerp(lightColor, Color.White, 0.35f);
            for (int i = Projectile.oldPos.Length - 1; i >= 0; i--)
            {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;

                float strength = 1f - i / (float)Projectile.oldPos.Length;
                Vector2 position = Projectile.oldPos[i] + Projectile.Size * 0.5f - Main.screenPosition;
                Main.EntitySpriteDraw(sprite, position, null, new Color(133, 197, 172) * (strength * 0.26f),
                    Projectile.rotation, origin, 0.45f + strength * 0.25f, SpriteEffects.None, 0);
            }
            Main.EntitySpriteDraw(sprite, Projectile.Center - Main.screenPosition, null, tint, Projectile.rotation,
                origin, 1f, SpriteEffects.None, 0);
            return false;
        }
    }
}
