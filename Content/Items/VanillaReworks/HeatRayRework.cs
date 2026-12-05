using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.VanillaReworks
{
    public sealed class HeatRayRework : VanillaItemResprite
    {
        internal const string ArtPath = "DivineRoot/Content/Items/VanillaReworks/HeatRay";
        protected override string RespritePath => ArtPath;

        public override bool AppliesToEntity(Item entity, bool lateInstantiation) => entity.type == ItemID.HeatRay;

        public override void SetDefaults(Item entity) => entity.noUseGraphic = true;

        public override bool? CanAutoReuseItem(Item item, Player player) => true;

        public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int cadence = System.Math.Max(1, player.itemTime);
            Vector2 aim = velocity.SafeNormalize(new Vector2(player.direction, 0f));
            foreach (Projectile active in Main.ActiveProjectiles)
            {
                if (active.owner == player.whoAmI && active.ModProjectile is HeatRayBeam beam)
                {
                    beam.Refresh(aim, damage, knockback, cadence);
                    return false;
                }
            }

            Projectile.NewProjectile(source, player.MountedCenter, aim, ModContent.ProjectileType<HeatRayBeam>(),
                damage, knockback, player.whoAmI, cadence + 2, cadence);
            return false;
        }
    }
}
