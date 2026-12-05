using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.EspirituSanto
{
    public sealed class EspirituSantoImpact : ModProjectile
    {
        public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.WoodenArrowFriendly}";

        internal static void Spawn(Projectile source, Vector2 position, SantoRune rune)
        {
            Projectile.NewProjectile(source.GetSource_FromThis(), position, Vector2.Zero,
                ModContent.ProjectileType<EspirituSantoImpact>(), 0, 0f, source.owner, (float)rune);
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 18;
        }

        public override bool? CanDamage() => false;
        public override bool ShouldUpdatePosition() => false;
        public override bool PreDraw(ref Color lightColor) => false;

        public override void AI()
        {
            if (Main.dedServ || Projectile.localAI[0] != 0f)
                return;

            Projectile.localAI[0] = 1f;
            bool agony = (SantoRune)(int)Projectile.ai[0] == SantoRune.Agony;
            for (int i = 0; i < 26; i++)
            {
                Vector2 velocity = Main.rand.NextVector2Circular(3.5f, 3.5f);
                Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(12f, 12f),
                    agony ? DustID.Blood : DustID.Smoke, velocity, 65, new Color(91, 28, 44),
                    Main.rand.NextFloat(0.75f, 1.35f));
                dust.noGravity = !agony || i % 2 == 0;
            }

            if (agony)
            {
                for (int i = 0; i < 6; i++)
                    Gore.NewGore(Projectile.GetSource_FromThis(), Projectile.Center,
                        Main.rand.NextVector2Circular(3.1f, 3.5f) - Vector2.UnitY,
                        ModContent.GoreType<AgonyFragment>(), Main.rand.NextFloat(0.6f, 1.05f));
            }
        }
    }

    public sealed class AgonyFragment : ModGore
    {
        public override string Texture => "DivineRoot/Content/Projectiles/EspirituSanto/AgonyFragment";
    }
}
