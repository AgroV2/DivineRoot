using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Projectiles.EspirituSanto;

namespace DivineRoot.Content.Items.Weapons
{
    public sealed class EspirituSanto : ModItem
    {
        public override string LocalizationCategory => "Items.Weapons.General";

        private bool loadingAmmo;

        public override void SetDefaults()
        {
            Item.width = 48;
            Item.height = 28;
            Item.damage = 24;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 2f;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Item.useAnimation = 10;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 2);
            Item.useAmmo = AmmoID.Arrow;
            Item.shoot = ModContent.ProjectileType<EspirituSantoHoldout>();
            Item.shootSpeed = 13f;
        }

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] == 0;

        public override bool CanConsumeAmmo(Item ammo, Player player) => loadingAmmo;

        internal bool PickLoadAmmo(Player player, out float speed, out int damage, out float knockback)
        {
            loadingAmmo = true;
            try
            {
                return player.PickAmmo(Item, out _, out speed, out damage, out knockback, out _);
            }
            finally
            {
                loadingAmmo = false;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, player.MountedCenter, velocity.SafeNormalize(new Vector2(player.direction, 0f)),
                Item.shoot, 0, 0f, player.whoAmI);
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.HellstoneBar, 10)
                .AddIngredient(ItemID.Bone, 12)
                .AddIngredient(ItemID.Obsidian, 8)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
