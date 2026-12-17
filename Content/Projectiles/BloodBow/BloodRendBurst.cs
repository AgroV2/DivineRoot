using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BloodBow;

public sealed class BloodRendBurst : ModProjectile
{
    public override void SetStaticDefaults() =>
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 500;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 24;
        Projectile.penetrate = -1;
    }
    public override bool? CanDamage() => false;
    public override void AI()
    {
        if (Projectile.localAI[0]++ == 0 && !Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.NPCDeath13, Projectile.Center);
            for (int i = 0; i < 65; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Blood,
                    Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f, 16f), 0, default, Main.rand.NextFloat(1.2f, 2.2f));
                d.noGravity = true;
            }
        }
        if (!Main.dedServ)
            Lighting.AddLight(Projectile.Center, 1.5f * Projectile.timeLeft / 24f, 0.03f, 0.05f);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        BloodVisuals.Burst(Projectile.Center, Projectile.ai[0], 1f - Projectile.timeLeft / 24f);
        return false;
    }
}
