using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using DivineRoot.Content.Projectiles;

namespace DivineRoot.Content.Items.Weapons
{
    public class BloodCandelabra : ModItem
    {
        
        public int attackType = 0;
        public int comboExpireTimer = 0;

        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(6, 8));
        }

        public override void SetDefaults()
        {
            Item.damage = 45;
            Item.DamageType = DamageClass.Melee;
            Item.width = 40;
            Item.height = 40;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 5f;
            Item.value = Item.sellPrice(gold: 3);
            Item.rare = ItemRarityID.Pink;
            Item.autoReuse = true;

            
            
            
            
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shoot = ModContent.ProjectileType<BloodCandelabraSlash>();
            Item.shootSpeed = 0f;
        }

        
        public override bool AltFunctionUse(Player player) => true;

        public override void UpdateInventory(Player player)
        {
            if (comboExpireTimer++ >= 120)
                attackType = 0;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            
            float mode = (player.altFunctionUse == 2 ? 1f : 0f) + attackType * 2f;

            
            float startAngle;
            if (attackType == 0)
                startAngle = player.direction == 1 ? -MathHelper.Pi * 0.75f : MathHelper.Pi * 1.75f;
            else
                startAngle = player.direction == 1 ? MathHelper.Pi * 0.75f : MathHelper.Pi * 0.25f;

            Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, mode, startAngle, player.direction);

            attackType = (attackType + 1) % 2;
            comboExpireTimer = 0;
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.GoldBar, 10)
                .AddIngredient(ItemID.Torch, 5)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
