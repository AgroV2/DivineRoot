using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BloodBow;

internal static class Rending
{
    public static void Detonate(Player player)
    {
        if (player.whoAmI != Main.myPlayer || Main.dedServ)
            return;
        var groups = new Dictionary<int, List<BloodFleshProj>>();
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.owner != player.whoAmI || p.ModProjectile is not BloodFleshProj arrow || !arrow.Embedded)
                continue;
            if (!groups.TryGetValue(arrow.TargetIndex, out var list))
                groups[arrow.TargetIndex] = list = new List<BloodFleshProj>();
            list.Add(arrow);
        }
        foreach (var pair in groups)
        {
            if (pair.Key < 0 || pair.Key >= Main.maxNPCs)
                continue;
            NPC target = Main.npc[pair.Key];
            if (!Eligible(target))
                continue;
            DetonateGroup(player, target, pair.Value);
        }
    }

    private static bool Eligible(NPC npc) =>
        npc.active && npc.life > 0 && !npc.friendly && !npc.dontTakeDamage && npc.CanBeChasedBy();

    private static void Hit(Player player, NPC npc, int damage) =>
        player.ApplyDamageToNPC(npc, damage, 3f, npc.Center.X >= player.Center.X ? 1 : -1,
            false, DamageClass.Ranged);

    private static void DetonateGroup(Player player, NPC target, List<BloodFleshProj> arrows)
    {
        Vector2 center = target.Center;
        bool hellfire = false, bone = false, area = false;
        float multipliers = 0f;
        var buffs = new HashSet<int>();
        foreach (BloodFleshProj arrow in arrows)
        {
            int ammo = arrow.Ammo;
            multipliers += BloodRules.RendMultiplier(ammo);
            hellfire |= ammo == ItemID.HellfireArrow;
            bone |= ammo == ItemID.BoneArrow;
            area |= ammo == ItemID.JestersArrow || ammo == ItemID.MoonlordArrow;
            int buff = BloodRules.Debuff(ammo);
            if (buff != 0)
                buffs.Add(buff);
        }
        int damage = BloodRules.RendDamage(arrows.Count, multipliers);
        foreach (int buff in buffs)
            target.AddBuff(buff, arrows.Count * 60);

        foreach (BloodFleshProj arrow in arrows)
        {
            int ammo = arrow.Ammo;
            if (ammo == ItemID.HolyArrow)
            {
                Vector2 spawn = center + new Vector2(Main.rand.NextFloat(-160f, 160f), -600f);
                Projectile.NewProjectile(player.GetSource_ItemUse(player.HeldItem), spawn,
                    (center - spawn).SafeNormalize(Vector2.UnitY) * 18f, ProjectileID.HallowStar,
                    Math.Max(1, arrow.Projectile.damage / 2), 1f, player.whoAmI);
            }
            if (ammo == ItemID.ChlorophyteArrow)
                Projectile.NewProjectile(player.GetSource_ItemUse(player.HeldItem), center,
                    Main.rand.NextVector2Unit() * 16f, ModContent.ProjectileType<BloodShardProj>(),
                    arrow.Projectile.damage, 2f, player.whoAmI, target.whoAmI + 1);
            arrow.Projectile.Kill();
        }
        Hit(player, target, damage);

        float radius = hellfire ? 240f : 96f;
        NPC nearest = null;
        float nearestDistance = 480f;
        var secondaryHits = new Dictionary<int, int>();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.whoAmI == target.whoAmI || !Eligible(npc))
                continue;
            float distance = Vector2.Distance(center, npc.Center);
            if (area && distance <= 320f)
                secondaryHits[npc.whoAmI] = damage;
            else if (distance <= radius)
                secondaryHits[npc.whoAmI] = Math.Max(1, damage / 4);
            if (distance >= 16f && distance < nearestDistance)
            {
                nearest = npc;
                nearestDistance = distance;
            }
        }
        if (bone && !area && nearest != null)
            secondaryHits[nearest.whoAmI] = damage;
        foreach (var hit in secondaryHits)
        {
            NPC npc = Main.npc[hit.Key];
            if (Eligible(npc))
                Hit(player, npc, hit.Value);
        }

        Projectile.NewProjectile(player.GetSource_ItemUse(player.HeldItem), center, Vector2.Zero,
            ModContent.ProjectileType<BloodRendBurst>(), 0, 0f, player.whoAmI,
            hellfire ? 240f : area ? 320f : 96f);
    }
}
