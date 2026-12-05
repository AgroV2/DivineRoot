using DivineRoot.Content.Buffs;
using DivineRoot.Content.Projectiles.Wayfarer;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.Weapons
{
    public sealed class WayfarerWisps : ModItem
    {
        public override string LocalizationCategory => "Items.Weapons.Hidd";

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 34;
            Item.damage = 15;
            Item.DamageType = DamageClass.Summon;
            Item.mana = 8;
            Item.knockBack = 1f;
            Item.useTime = Item.useAnimation = 26;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.UseSound = SoundID.Item44 with { Volume = 0.5f, Pitch = 0.28f };
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(silver: 80);
            Item.shoot = ModContent.ProjectileType<WayfarerWisp>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.whoAmI != Main.myPlayer)
                return false;

            int index = Projectile.NewProjectile(source, player.Center, Vector2.Zero, type,
                damage, knockback, player.whoAmI);
            if (index < Main.maxProjectiles)
            {
                Main.projectile[index].originalDamage = Item.damage;
                player.AddBuff(ModContent.BuffType<WayfarerWispsBuff>(), 2);
            }

            return false;
        }
    }
}
