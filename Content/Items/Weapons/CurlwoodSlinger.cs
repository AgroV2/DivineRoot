using DivineRoot.Content.Projectiles.Curlwood;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.Weapons
{
    public sealed class CurlwoodSlinger : ModItem
    {
        public override string LocalizationCategory => "Items.Weapons.Hidd";

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 34;
            Item.damage = 9;
            Item.DamageType = DamageClass.Summon;
            Item.mana = 10;
            Item.knockBack = 0.75f;
            Item.useTime = Item.useAnimation = 28;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.sentry = true;
            Item.UseSound = SoundID.Item8 with { Volume = 0.5f, Pitch = -0.2f };
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(silver: 80);
            Item.shoot = ModContent.ProjectileType<CurlwoodSentry>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.whoAmI != Main.myPlayer)
                return false;

            player.FindSentryRestingSpot(type, out int x, out int y, out _);
            Vector2 center = new Vector2(x, y - CurlwoodSentry.BodyHeight / 2f);
            int index = Projectile.NewProjectile(source, center, Vector2.Zero, type,
                damage, knockback, player.whoAmI, ai2: player.direction);
            if (index < Main.maxProjectiles)
            {
                Main.projectile[index].originalDamage = Item.damage;
                player.UpdateMaxTurrets();
            }

            return false;
        }
    }
}
