using DivineRoot.Content.Projectiles.HiddCrook;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.Weapons
{
    public sealed class HiddsCrook : ModItem
    {
        public override string LocalizationCategory => "Items.Weapons.Hidd";

        public override void SetDefaults()
        {
            Item.width = 38;
            Item.height = 40;
            Item.damage = 24;
            Item.knockBack = 3.2f;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = Item.useAnimation = 12;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shoot = ModContent.ProjectileType<HiddCrookHoldout>();
            Item.shootSpeed = 1f;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(silver: 80);
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] == 0;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.whoAmI != Main.myPlayer)
                return false;

            Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(new Vector2(player.direction, 0f));
            HiddCrookCombo combo = player.GetModPlayer<HiddCrookCombo>();
            bool stab = player.altFunctionUse == 2;
            if (stab)
                combo.Clear();

            bool bash = !stab && combo.ConsumeBash();
            Projectile.NewProjectile(source, player.MountedCenter, aim, type, damage, knockback, player.whoAmI,
                HiddCrookHoldout.InitialAttack(stab, bash));
            return false;
        }
    }
}
