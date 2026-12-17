using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BloodBow;

public sealed class BloodShardProj : ModProjectile
{
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 12;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 10;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 120;
    }
    public override bool? CanHitNPC(NPC target) =>
        target.whoAmI == (int)Projectile.ai[0] - 1 ? false : null;
    public override bool CanHitPvp(Player target) => false;
    public override void AI() =>
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
    public override bool PreDraw(ref Color lightColor)
    {
        BloodVisuals.Trail(Projectile, 0.55f);
        return true;
    }
}
