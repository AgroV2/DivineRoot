using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Luminance.Core.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.EspirituSanto
{
    public sealed class EspirituSantoBolt : ModProjectile, IPixelatedPrimitiveRenderer
    {
        private const string AssetPath = "DivineRoot/Content/Projectiles/EspirituSanto/EspirituSantoBolt";
        private const int TrailSamples = 9;
        private readonly Vector2[] trail = new Vector2[TrailSamples + 1];
        private SantoRune Rune => (SantoRune)(int)Projectile.ai[0];
        private Vector2 Heading => Projectile.velocity.SafeNormalize(Vector2.UnitX);
        private Vector2 Tail => Projectile.Center - Heading * 25f;
        private bool IsOwner => Main.netMode != NetmodeID.Server && Projectile.owner == Main.myPlayer;
        private static float TrailWidth(float completion) => MathHelper.Lerp(5f, 0.5f, completion);
        private static Color TrailColor(float completion) =>
            Color.Lerp(new Color(255, 62, 30), new Color(115, 9, 39), completion) * (0.8f * (1f - completion));
            
        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailSamples;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.tileCollide = true;
            Projectile.penetrate = 1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 240;
        }

        public override void AI()
        {
            if (Projectile.localAI[0] == 0f && Rune == SantoRune.Echo)
                Projectile.penetrate = 2;

            Projectile.localAI[0]++;
            Projectile.rotation = Heading.ToRotation();

            if (!Main.dedServ)
            {
                Lighting.AddLight(Tail, 0.46f, 0.05f, 0.022f);
                if ((int)Projectile.localAI[0] % 2 == 0)
                {
                    Dust ember = Dust.NewDustPerfect(Tail, DustID.Torch, -Heading * 1.25f + Main.rand.NextVector2Circular(0.6f, 0.6f),
                        50, new Color(255, 45, 35), 0.85f);
                    ember.noGravity = true;
                }
            }
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            switch (Rune)
            {
                case SantoRune.Death:
                    if (SantoRunes.IsBoss(target))
                    {
                        int maxLife = SantoRunes.Root(target).lifeMax;
                        modifiers.FinalDamage.Flat += Math.Max(1, (int)Math.Round(maxLife * 0.0067));
                    }
                    else if (!target.immortal)
                        modifiers.SetInstantKill();
                    break;
                case SantoRune.Incineration:
                    modifiers.SourceDamage *= 3f;
                    break;
                case SantoRune.Severance:
                    modifiers.ScalingArmorPenetration += 0.65f;
                    modifiers.ArmorPenetration += 6f;
                    break;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!IsOwner)
                return;

            switch (Rune)
            {
                case SantoRune.Death when hit.InstantKill:
                    EspirituSantoImpact.Spawn(Projectile, target.Center, SantoRune.Death);
                    break;
                case SantoRune.Agony when target.active && target.life > 0:
                    AgonyMark.Apply(Projectile, SantoRunes.Root(target));
                    break;
                case SantoRune.Incineration:
                    target.AddBuff(BuffID.OnFire3, 180);
                    break;
            }
        }

        internal static Texture2D GetBoltTexture(SantoRune rune) =>
            ModContent.Request<Texture2D>(rune == SantoRune.Death ? AssetPath + "Death" : AssetPath).Value;

        public override bool PreDraw(ref Color lightColor)
        {
            SpriteEffects flip = Heading.X < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Texture2D texture = GetBoltTexture(Rune);
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, Color.White,
                Projectile.rotation, texture.Size() * 0.5f, 1f, flip, 0);
            return false;
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            int previous = Math.Min((int)Projectile.localAI[0] - 1, TrailSamples);
            if (previous < 2)
                return;

            trail[0] = Tail;
            Vector2 tailOffset = Projectile.Size * 0.5f - Heading * 25f;
            for (int i = 0; i < previous; i++)
                trail[i + 1] = Projectile.oldPos[i] + tailOffset;

            PrimitiveSettings settings = new PrimitiveSettings(TrailWidth, TrailColor, Pixelate: true);
            PrimitiveRenderer.RenderTrail(new ArraySegment<Vector2>(trail, 0, previous + 1), settings, 18);
        }
    }
}
