using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BloodBow;

public sealed class BloodFleshProj : ModProjectile
{
    public override string Texture => "DivineRoot/Content/Projectiles/BloodBow/BloodFleshProj";

    private Vector2 offset;
    private int targetType;
    public bool Embedded => Projectile.ai[0] > 0;
    public int TargetIndex => (int)Projectile.ai[0] - 1;
    public int Ammo => (int)Projectile.ai[1];

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 28;
        ProjectileID.Sets.TrailingMode[Type] = 0;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 400;
    }
    public override void SetDefaults()
    {
        Projectile.width = 12;
        Projectile.height = 12;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = -1;
        Projectile.extraUpdates = BloodRules.FlightUpdates - 1;
        Projectile.timeLeft = 600 * BloodRules.FlightUpdates;
        Projectile.arrow = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool? CanDamage() => Embedded ? false : null;
    public override bool CanHitPvp(Player target) => false;
    public override bool ShouldUpdatePosition() => !Embedded;

    public override void AI()
    {
        if (!Embedded)
        {
            Projectile.extraUpdates = BloodRules.FlightUpdates - 1;
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            if (!Main.dedServ && Projectile.numUpdates == 0)
            {
                Lighting.AddLight(Projectile.Center, 0.65f, 0.01f, 0.025f);
                for (int i = 0; i < 2; i++)
                {
                    Vector2 behind = Projectile.Center - Projectile.velocity *
                        Main.rand.NextFloat(0f, 3f);
                    Dust d = Dust.NewDustPerfect(behind, DustID.Blood,
                        -Projectile.velocity * Main.rand.NextFloat(0.06f, 0.2f) +
                        Main.rand.NextVector2Circular(2.8f, 2.8f),
                        0, default, Main.rand.NextFloat(1.1f, 1.9f));
                    d.noGravity = true;
                }
            }
            return;
        }
        Projectile.extraUpdates = 0;
        int index = TargetIndex;
        if (index < 0 || index >= Main.maxNPCs)
        {
            Projectile.Kill();
            return;
        }
        NPC npc = Main.npc[index];
        if (!npc.active || npc.type != targetType || npc.life <= 0 || npc.friendly)
        {
            Projectile.Kill();
            return;
        }
        Projectile.Center = npc.Center + offset;
        Projectile.gfxOffY = npc.gfxOffY;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.owner != Main.myPlayer || Embedded)
            return;
        Projectile.ai[0] = target.whoAmI + 1;
        offset = Projectile.Center - target.Center;
        targetType = target.type;
        Projectile.extraUpdates = 0;
        Projectile.velocity = Vector2.Zero;
        Projectile.tileCollide = false;
        Projectile.timeLeft = BloodRules.EmbedTicks(Ammo);
        Projectile.netUpdate = true;
    }
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(offset.X);
        writer.Write(offset.Y);
        writer.Write(targetType);
        writer.Write(Projectile.timeLeft);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        offset = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        targetType = reader.ReadInt32();
        Projectile.timeLeft = reader.ReadInt32();
        Projectile.tileCollide = !Embedded;
        Projectile.extraUpdates = Embedded ? 0 : BloodRules.FlightUpdates - 1;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (!Embedded)
        {
            BloodVisuals.Trail(Projectile);
            return false;
        }
        return true;
    }
}
