using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.VanillaReworks
{
    public sealed class OnyxBlasterRework : VanillaItemResprite
    {
        internal const string ArtPath = "DivineRoot/Content/Items/VanillaReworks/OnyxBlaster";
        protected override string RespritePath => ArtPath;

        public override bool AppliesToEntity(Item entity, bool lateInstantiation) => entity.type == ItemID.OnyxBlaster;

        public override void SetDefaults(Item entity)
        {
            entity.noUseGraphic = true;
        }

        public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int holdoutType = ModContent.ProjectileType<OnyxBlasterHoldout>();
            foreach (Projectile active in Main.ActiveProjectiles)
            {
                if (active.owner == player.whoAmI && active.type == holdoutType)
                    active.Kill();
            }

            Vector2 aim = velocity.SafeNormalize(new Vector2(player.direction, 0f));
            Projectile.NewProjectile(source, player.MountedCenter, aim, holdoutType, 0, 0f,
                player.whoAmI, player.itemAnimation);

            return true;
        }
    }
}
