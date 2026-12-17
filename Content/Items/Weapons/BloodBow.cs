using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Projectiles.BloodBow;

namespace DivineRoot.Content.Items.Weapons;

public sealed class BloodBow : ModItem
{
    public override string Texture => $"Terraria/Images/Item_{ItemID.TendonBow}";

    internal bool PickingVolleyAmmo;

    public override void SetDefaults()
    {
        Item.width = 30;
        Item.height = 54;
        Item.damage = 32;
        Item.DamageType = DamageClass.Ranged;
        Item.knockBack = 3f;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = 20;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.channel = true;
        Item.autoReuse = false;
        Item.shoot = ModContent.ProjectileType<BloodBowHoldout>();
        Item.shootSpeed = 15f;
        Item.useAmmo = AmmoID.Arrow;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.sellPrice(gold: 2);
    }

    public override bool AltFunctionUse(Player player) => true;
    public override bool NeedsAmmo(Player player) => player.altFunctionUse != 2;
    public override bool CanConsumeAmmo(Item ammo, Player player) => PickingVolleyAmmo;

    public override bool CanUseItem(Player player) =>
        player.altFunctionUse == 2 ||
        player.ownedProjectileCounts[ModContent.ProjectileType<BloodBowHoldout>()] == 0;

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
        Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer)
            return false;
        if (player.altFunctionUse == 2)
            Rending.Detonate(player);
        else
            Projectile.NewProjectile(source, player.MountedCenter,
                velocity.SafeNormalize(Vector2.UnitX * player.direction),
                ModContent.ProjectileType<BloodBowHoldout>(), 0, 0f, player.whoAmI);
        return false;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.TendonBow)
        .AddIngredient(ItemID.Vertebrae, 15)
        .AddIngredient(ItemID.CrimtaneBar, 12)
        .AddTile(TileID.Anvils)
        .Register();
}
