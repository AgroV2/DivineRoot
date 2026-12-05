using DivineRoot.Content.Projectiles.BrambleBell;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.Weapons
{
    public sealed class BrambleBell : ModItem
    {
        public override string LocalizationCategory => "Items.Weapons.Hidd";
        public override void SetDefaults()
        {
            Item.width = 80;
            Item.height = 30;
            Item.damage = 36;
            Item.knockBack = 3.5f;
            Item.DamageType = DamageClass.Ranged;
            Item.useTime = Item.useAnimation = 78;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = true;
            Item.useAmmo = AmmoID.Bullet;
            Item.shoot = ModContent.ProjectileType<BramblePod>();
            Item.shootSpeed = 8.3f;
            Item.UseSound = SoundID.Item61;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.whoAmI != Main.myPlayer)
                return false;

            Vector2 aim = velocity.SafeNormalize(new Vector2(player.direction, 0f));
            Projectile.NewProjectile(source, player.MountedCenter, aim,
                ModContent.ProjectileType<BrambleBellHoldout>(), damage, knockback, player.whoAmI,
                MathHelper.Clamp(velocity.Length(), 8f, 13.5f), source.AmmoItemIdUsed, player.itemAnimation);

            return false;
        }
    }
}
