using DivineRoot.Content.Players;
using DivineRoot.Content.Projectiles.BloodyStaggers;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.Weapons
{
    
    public sealed class BloodyStaggers : ModItem
    {
        private const float MinDashTravel = 105f;

        public override string LocalizationCategory => "Items.Weapons.General";

        public override void SetDefaults()
        {
            Item.width = 64;
            Item.height = 64;
            Item.damage = 42;
            Item.knockBack = 4f;
            Item.DamageType = DamageClass.Melee;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Item.useAnimation = 22;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = false;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.buyPrice(gold: 3);
            Item.shoot = ModContent.ProjectileType<StaggersHoldout>();
            Item.shootSpeed = 1f;
        }
        
        public override bool AltFunctionUse(Player player) => true;

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.CrimtaneBar, 10)
                .AddIngredient(ItemID.TissueSample, 5)
                .AddIngredient(ItemID.HellstoneBar, 8)
                .AddTile(TileID.Anvils)
                .Register();
        }

        public override bool CanUseItem(Player player)
        {
            if (player.ownedProjectileCounts[Item.shoot] > 0 || player.mount.Active || player.grapCount > 0)
                return false;

            if (player.whoAmI != Main.myPlayer)
                return true;

            StaggersPlayer state = player.GetModPlayer<StaggersPlayer>();
            if (player.altFunctionUse == 2)
                return state.CanSlam;

            GetDashPath(player, out Vector2 direction, out float travel);
            return state.HasNormalDash || state.FindMarkedDashTarget(direction, travel) != null;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.whoAmI != Main.myPlayer)
                return false;

            StaggersPlayer state = player.GetModPlayer<StaggersPlayer>();
            if (player.altFunctionUse == 2)
            {
                if (!state.CanSlam)
                    return false;

                Vector2 aim = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f));
                int slam = Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback,
                    player.whoAmI, 0f, aim.ToRotation());
                if (slam < Main.maxProjectiles)
                    state.StartSlam();
                return false;
            }

            GetDashPath(player, out Vector2 direction, out float travel);
            NPC? target = state.FindMarkedDashTarget(direction, travel);
            if (target == null && !state.HasNormalDash)
                return false;

            int dash = Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback,
                player.whoAmI, target == null ? -1f : target.whoAmI + 1f, direction.ToRotation(), travel);
            if (dash < Main.maxProjectiles)
            {
                state.SpendDash(target);
                StaggersHoldout.RefreshDashImmunity(player);
            }
            return false;
        }

        private static void GetDashPath(Player player, out Vector2 direction, out float travel)
        {
            Vector2 toCursor = Main.MouseWorld - player.Center;
            direction = toCursor.SafeNormalize(new Vector2(player.direction, 0f));
            travel = MathHelper.Clamp(toCursor.Length(), MinDashTravel, StaggersHoldout.MaxDashTravel);
        }
    }
}
