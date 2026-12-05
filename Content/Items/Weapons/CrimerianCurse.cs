using DivineRoot.Content.Buffs;
using DivineRoot.Content.Projectiles.CrimerianHydra;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.Weapons
{
    public sealed class CrimerianCurse : ModItem
    {
        public override string LocalizationCategory => "Items.Weapons.General";

        public override void SetDefaults()
        {
            Item.width = 48;
            Item.height = 54;
            Item.damage = 24;
            Item.DamageType = DamageClass.Summon;
            Item.mana = 8;
            Item.useTime = Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.UseSound = SoundID.Item44;
            Item.rare = ItemRarityID.LightRed;
            Item.shoot = ModContent.ProjectileType<CrimerianHydraHead>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            player.AddBuff(ModContent.BuffType<CrimerianHydraBuff>(), 2);
            int index = Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI);
            if (index < Main.maxProjectiles)
                Main.projectile[index].originalDamage = Item.damage;
            return false;
        }
    }
}
