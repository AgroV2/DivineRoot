using System;
using DivineRoot.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.CrimerianHydra
{
    public sealed class BloodBrimstoneOrb : ModProjectile
    {
        internal const float TravelSpeed = 14.5f;
        private const float DamagePerHead = 0.01f;
        private const int Lifetime = 110;
        private const int LaunchFlashTicks = 7;
        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.MinionShot[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.friendly = true;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.penetrate = 1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override void AI()
        {
            if (Main.dedServ)
                return;

            int age = Lifetime - Projectile.timeLeft;
            float flash = MathHelper.Clamp(1f - age / (float)LaunchFlashTicks, 0f, 1f);
            Lighting.AddLight(Projectile.Center, 0.32f + flash * 0.38f, 0.044f + flash * 0.12f, 0.025f);
            if (age == 0)
            {
                Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                for (int i = -2; i <= 2; i++)
                {
                    Vector2 ray = direction.RotatedBy(i * 0.24f);
                    EmitSpark(Projectile.Center, ray * (4.4f - Math.Abs(i) * 0.7f), i == 0 ? 1.25f : 0.8f);
                }
            }
            if (age % 3 == 0)
            {
                Vector2 behind = Projectile.Center - Projectile.velocity * 0.65f;
                Vector2 drift = -Projectile.velocity * 0.14f + Main.rand.NextVector2Circular(0.85f, 0.85f);
                EmitEmber(behind, drift, 0.85f);
                if (age % 6 == 0)
                    EmitSpark(behind, drift * 1.2f, 0.65f);
            }
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.SourceDamage *= 1f + Projectile.ai[0] * DamagePerHead;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if ((uint)target.realLife < (uint)Main.maxNPCs && Main.npc[target.realLife].active)
                target = Main.npc[target.realLife];

            target.AddBuff(ModContent.BuffType<BoilingBlood>(), BoilingBlood.Duration);
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.dedServ || timeLeft <= 0)
                return;

            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            float spin = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < 10; i++)
            {
                Vector2 ray = (spin + i * MathHelper.TwoPi / 10f).ToRotationVector2();
                Vector2 velocity = ray * Main.rand.NextFloat(2.8f, 5f) - direction * 0.8f;
                EmitSpark(Projectile.Center + ray * 3f, velocity, i % 2 == 0 ? 1.18f : 0.75f);
                if (i % 2 == 0)
                    EmitEmber(Projectile.Center, velocity * 0.48f, 1.05f);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int age = Lifetime - Projectile.timeLeft;
            float wake = Projectile.velocity.Length() * age;
            float flash = MathHelper.Clamp(1f - age / (float)LaunchFlashTicks, 0f, 1f);
            Vector2 drawCenter = Projectile.Center + Projectile.velocity.SafeNormalize(Vector2.UnitX) * (18f * flash * flash);
            if (flash > 0f && !Collision.CanHitLine(Projectile.Center, 1, 1, drawCenter, 1, 1))
                drawCenter = Projectile.Center;

            CrimerianBloodfireVisuals.Draw(drawCenter, Projectile.velocity.ToRotation(),
                MathHelper.PiOver2 + age * 0.36f, 1f, 1f + flash * flash * 0.52f, wake);
            return false;
        }

        internal static void EmitEmber(Vector2 position, Vector2 velocity, float scale)
        {
            Dust dust = Dust.NewDustPerfect(position, DustID.Torch, velocity, 105, new Color(210, 44, 42), scale);
            dust.noGravity = true;
            dust.noLight = true;
        }

        private static void EmitSpark(Vector2 position, Vector2 velocity, float scale)
        {
            Dust dust = Dust.NewDustPerfect(position, DustID.Torch, velocity, 35, new Color(255, 118, 62), scale);
            dust.noGravity = true;
            dust.noLight = true;
        }
    }
}
