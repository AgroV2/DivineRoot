using System;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Guidelight
{
    public sealed class GuidelightPulse : ModProjectile, IPixelatedPrimitiveRenderer
    {
        internal const float DamageWave = 0f;
        internal const float WispRelease = 1f;
        internal const float WispImpact = 2f;
        private const int Lifetime = 13;
        private const int Edges = 30;
        private const float DamageRadius = 48f;
        private const float VerticalRatio = 0.91f;
        private readonly Vector2[] ring = new Vector2[Edges + 1];
        private bool playedImpact;
        private bool creditedStreak;
        private bool StrongPulse => Projectile.ai[0] >= WispRelease;
        private float Fade => Projectile.timeLeft / (float)Lifetime;
        private float Radius => 10f + ((StrongPulse ? 61f : DamageRadius) - 10f) * (1f - Fade * Fade);
        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = (int)(DamageRadius * 2);
            Projectile.DamageType = DamageClass.Magic;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override bool? CanDamage() => Projectile.ai[0] == DamageWave && Projectile.damage > 0;
        public override bool ShouldUpdatePosition() => false;
        public override bool? CanCutTiles() => false;
        public override bool CanHitPvp(Player target) => false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 center = Projectile.Center;
            float dx = MathHelper.Clamp(center.X, targetHitbox.Left, targetHitbox.Right) - center.X;
            float dy = (MathHelper.Clamp(center.Y, targetHitbox.Top, targetHitbox.Bottom) - center.Y) / VerticalRatio;
            return dx * dx + dy * dy <= Radius * Radius;
        }

        public override bool? CanHitNPC(NPC target)
        {
            Player owner = Main.player[Projectile.owner];
            return owner.active && !owner.dead && Collision.CanHitLine(owner.Center, 1, 1, Projectile.Center, 1, 1) &&
                Collision.CanHitLine(Projectile.Center, 1, 1, target.Center, 1, 1) ? null : false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (creditedStreak || Main.myPlayer != Projectile.owner || damageDone <= 0)
                return;

            foreach (Projectile source in Main.ActiveProjectiles)
            {
                if (source.owner != Projectile.owner || source.identity != (int)Projectile.ai[1] ||
                    source.ModProjectile is not GuidelightLantern lantern)
                    continue;

                creditedStreak = lantern.TryCreditPulseHit(target, Projectile.Center);
                break;
            }
        }

        public override void AI()
        {
            if (!Main.dedServ && !playedImpact && Projectile.ai[0] == WispImpact)
            {
                playedImpact = true;
                SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.65f, Pitch = 0.14f, PitchVariance = 0.07f },
                    Projectile.Center);
            }
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            float radius = Radius;
            float phase = Projectile.identity * 0.6f + Fade * 1.8f;
            for (int i = 0; i < Edges; i++)
            {
                float angle = i * MathHelper.TwoPi / Edges;
                float ripple = MathF.Sin(angle * 4f + phase) * 1.35f * Fade;
                Vector2 radial = angle.ToRotationVector2() * (radius + ripple);
                ring[i] = Projectile.Center + radial * new Vector2(1f, VerticalRatio);
            }
            ring[Edges] = ring[0];

            PrimitiveRenderer.RenderTrail(ring, new PrimitiveSettings(HaloWidth, HaloColor, Pixelate: true), 36);
            PrimitiveRenderer.RenderTrail(ring, new PrimitiveSettings(RimWidth, RimColor, Pixelate: true), 36);
        }

        private float HaloWidth(float _) => 1.4f + Fade * (StrongPulse ? 4.1f : 2.5f);
        private Color HaloColor(float _) => new Color(26, 140, 160) * (Fade * Fade * 0.41f);
        private float RimWidth(float _) => 0.55f + Fade * 1.1f;
        private Color RimColor(float along)
        {
            float crest = 0.52f + 0.48f * MathF.Sin(along * MathHelper.TwoPi * 3f + Projectile.identity * 0.54f);
            return Color.Lerp(new Color(45, 144, 156), new Color(163, 255, 226), crest) * (Fade * 0.85f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 center = Projectile.Center - Main.screenPosition;
            float fade = Fade;
            for (int i = 0; i < (StrongPulse ? 10 : 6); i++)
            {
                float angle = i * 2.39996f + Projectile.identity * 0.67f;
                Vector2 ray = angle.ToRotationVector2();
                float distance = Radius * (0.72f + MathF.Abs(MathF.Sin(i * 1.9f)) * 0.36f);
                Vector2 outward = center + ray * distance;
                GuidelightVisuals.DrawLine(Main.spriteBatch, outward - ray * (5f * fade), outward,
                    new Color(152, 255, 238, 0) * (fade * fade * 0.8f), 1.25f);
            }
            return false;
        }
    }
}
