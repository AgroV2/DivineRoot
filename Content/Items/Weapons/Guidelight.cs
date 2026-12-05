using DivineRoot.Content.Projectiles.Guidelight;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.Weapons
{
    public sealed class Guidelight : ModItem
    {
        internal const int BaseDamage = 10;
        internal const int WispDamage = 200 + BaseDamage * 2;
        public override string LocalizationCategory => "Items.Weapons.Hidd";
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 38;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 3;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Item.useAnimation = 18;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.channel = true;
            Item.rare = ItemRarityID.Blue;
            Item.shoot = ModContent.ProjectileType<GuidelightLantern>();
            Item.shootSpeed = 1f;
            Item.UseSound = SoundID.Item8 with { Volume = 0.35f, Pitch = -0.23f };
            Item.value = Item.sellPrice(silver: 80);
        }

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] == 0;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
            int type, int damage, float knockback)
        {
            if (Main.myPlayer != player.whoAmI)
                return false;

            Vector2 anchor = GuidelightLantern.ClampAnchor(player, Main.MouseWorld);
            Projectile.NewProjectile(source, anchor + new Vector2(0f, GuidelightLantern.HangDistance), Vector2.Zero, type, damage, knockback,
                player.whoAmI, anchor.X, anchor.Y);
            return false;
        }
    }
}
