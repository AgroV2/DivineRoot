using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Projectiles.Ceremoniality;

namespace DivineRoot.Content.Items.Weapons
{
    public sealed class Ceremoniality : ModItem
    {
        public override string LocalizationCategory => "Items.Weapons.General";

        private bool spendingRound;
        private ulong readyAt;
        private static int HoldoutType => ModContent.ProjectileType<CeremonialityHoldout>();

        internal int ElapsedCockTicks
        {
            get
            {
                ulong now = (ulong)Main.GameUpdateCount;
                if (readyAt <= now || readyAt - now > CeremonialityHoldout.CockingTicks)
                    return CeremonialityHoldout.CockingTicks;

                return CeremonialityHoldout.CockingTicks - (int)(readyAt - now);
            }
        }

        public override void SetDefaults()
        {
            Item.width = 48;
            Item.height = 22;
            Item.damage = 48;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 5f;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 3);
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Item.useAnimation = 12;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.useAmmo = AmmoID.Bullet;
            Item.shoot = ProjectileID.Bullet;
            Item.shootSpeed = 12f;
        }

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[HoldoutType] == 0;
        public override bool CanConsumeAmmo(Item ammo, Player player) => spendingRound;

        internal bool SpendRound(Player player, out int projectileType, out float speed, out int damage,
            out float knockback, out int ammoItemId)
        {
            spendingRound = true;
            try
            {
                if (!player.PickAmmo(Item, out projectileType, out speed, out damage, out knockback, out ammoItemId))
                    return false;

                if (projectileType <= 0)
                    projectileType = ProjectileID.Bullet;

                readyAt = (ulong)Main.GameUpdateCount + CeremonialityHoldout.CockingTicks;
                return true;
            }
            finally
            {
                spendingRound = false;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, player.MountedCenter,
                velocity.SafeNormalize(new Vector2(player.direction, 0f)),
                HoldoutType, 0, 0f, player.whoAmI, ElapsedCockTicks);
            return false;
        }
    }
}
