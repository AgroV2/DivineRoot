using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using BowItem = DivineRoot.Content.Items.Weapons.BloodBow;

namespace DivineRoot.Content.Projectiles.BloodBow;

public sealed class BloodBowHoldout : ModProjectile
{
    public override string Texture => $"Terraria/Images/Item_{ItemID.TendonBow}";

    public override void SetDefaults()
    {
        Projectile.width = 30;
        Projectile.height = 54;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 2;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        int timer = (int)Projectile.ai[0];
        if (!player.active || player.dead || player.noItems || player.CCed ||
            player.HeldItem.ModItem is not BowItem ||
            (timer < BloodRules.ChargeTicks && !player.channel))
        {
            Projectile.Kill();
            return;
        }

        if (Projectile.owner == Main.myPlayer)
        {
            Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
            if (Vector2.DistanceSquared(aim, Projectile.velocity) > 0.0001f)
            {
                Projectile.velocity = aim;
                Projectile.netUpdate = true;
            }
            if (Main.mouseRight && Main.mouseRightRelease)
                Rending.Detonate(player);
        }
        player.ChangeDir(Projectile.velocity.X >= 0 ? 1 : -1);
        Projectile.Center = player.MountedCenter + Projectile.velocity * 22f;
        Projectile.rotation = Projectile.velocity.ToRotation();
        player.heldProj = Projectile.whoAmI;
        player.itemTime = player.itemAnimation = 2;
        player.itemRotation = (Projectile.velocity * player.direction).ToRotation();
        Projectile.timeLeft = 2;

        Vector2 tip = Projectile.Center + Projectile.velocity * 27f;

        if (!Main.dedServ)
        {
            float charge = MathHelper.Clamp(timer / (float)BloodRules.ChargeTicks, 0f, 1f);
            Lighting.AddLight(tip, 0.8f * charge, 0.015f, 0.035f);
            if (timer < BloodRules.ChargeTicks)
            {
                for (int i = 0; i < 2 + (int)(charge * 2f); i++)
                {
                    Vector2 radial = Main.rand.NextVector2Unit();
                    float radius = Main.rand.NextFloat(30f, 76f) * (1f - charge * 0.45f);
                    Vector2 velocity = -radial * (3f + charge * 6f) +
                        radial.RotatedBy(MathHelper.PiOver2) * 1.5f;
                    Dust d = Dust.NewDustPerfect(tip + radial * radius, DustID.Blood,
                        velocity, 30, default, Main.rand.NextFloat(1f, 1.8f));
                    d.noGravity = true;
                    if (i == 0)
                    {
                        Dust glow = Dust.NewDustPerfect(tip + radial * radius,
                            DustID.RedTorch, velocity, 80, default, 1.1f);
                        glow.noGravity = true;
                    }
                }
            }
            if (timer == BloodRules.ChargeTicks)
            {
                SoundEngine.PlaySound(SoundID.Item4, tip);
                for (int i = 0; i < 36; i++)
                {
                    Vector2 direction = (i / 36f * MathHelper.TwoPi).ToRotationVector2();
                    Dust d = Dust.NewDustPerfect(tip, DustID.Blood,
                        direction * Main.rand.NextFloat(4f, 10f), 0, default, 1.7f);
                    d.noGravity = true;
                }
            }
        }

        int volleyTime = timer - BloodRules.ChargeTicks;
        int shot = (int)Projectile.ai[1];
        if (Projectile.owner == Main.myPlayer && volleyTime >= 0 && shot < BloodRules.ArrowCount &&
            volleyTime >= BloodRules.ShotTick(shot))
        {
            BowItem bow = (BowItem)player.HeldItem.ModItem;
            bool found;
            int ammo, damage;
            float speed, knockback;
            bow.PickingVolleyAmmo = true;
            try
            {
                found = player.PickAmmo(player.HeldItem, out _, out speed, out damage,
                    out knockback, out ammo);
            }
            finally { bow.PickingVolleyAmmo = false; }
            if (!found)
            {
                Projectile.Kill();
                return;
            }
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), tip,
                Projectile.velocity.RotatedByRandom(0.045f) * speed,
                ModContent.ProjectileType<BloodFleshProj>(),
                (int)(damage * BloodRules.RendMultiplier(ammo)), knockback,
                Projectile.owner, 0f, ammo);

            SoundEngine.PlaySound(SoundID.Item5, tip);
            if (!Main.dedServ)
                for (int i = 0; i < 8; i++)
                {
                    Dust d = Dust.NewDustPerfect(tip, DustID.Blood,
                        Projectile.velocity.RotatedByRandom(0.6f) *
                        Main.rand.NextFloat(3f, 11f), 0, default, 1.3f);
                    d.noGravity = true;
                }
            Projectile.ai[1]++;
            Projectile.netUpdate = true;
        }
        Projectile.ai[0]++;
        if (Projectile.ai[0] >= BloodRules.ChargeTicks + BloodRules.VolleyTicks)
            Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        SpriteEffects flip = Projectile.velocity.X < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Vector2 origin = new(2f, 20f);
        if (flip == SpriteEffects.FlipVertically)
            origin.Y = texture.Height - origin.Y;
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null,
            lightColor, Projectile.rotation, origin, 1f, flip, 0f);
        if (Projectile.ai[0] < BloodRules.ChargeTicks)
            BloodVisuals.Spiral(Projectile.Center + Projectile.velocity * 27f,
                Projectile.velocity, Projectile.ai[0] / BloodRules.ChargeTicks);
        else
            BloodVisuals.Flash(Projectile.Center + Projectile.velocity * 27f,
                Projectile.velocity, (Projectile.ai[0] - BloodRules.ChargeTicks) / 12f);
        return false;
    }
}
