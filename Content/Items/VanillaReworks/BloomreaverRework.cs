using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.VanillaReworks
{
    public sealed class BloomreaverRework : GlobalItem
    {
        internal const string ArtPath = "DivineRoot/Content/Items/VanillaReworks/Bloomreaver";

        public override bool AppliesToEntity(Item entity, bool lateInstantiation) => entity.type == ItemID.Seedler;
        public override bool AltFunctionUse(Item item, Player player) => true;

        public override bool CanUseItem(Item item, Player player)
        {
            if (player.whoAmI != Main.myPlayer)
                return true;

            return player.ownedProjectileCounts[ModContent.ProjectileType<BloomreaverLivingBlade>()] == 0;
        }

        public override float UseSpeedMultiplier(Item item, Player player) => player.altFunctionUse == 2 ? 1.8f : 1f;

        public override void SetDefaults(Item entity)
        {
            entity.noUseGraphic = true;
            entity.noMelee = true;
            entity.damage = (int)System.MathF.Round(entity.damage * 1.25f);
            entity.scale *= 1.2f;
            entity.useTime = entity.useAnimation = 40;
            entity.UseSound = null;
        }

        public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            var combo = player.GetModPlayer<BloomreaverComboPlayer>();
            if (player.altFunctionUse == 2)
            {
                Vector2 aimDirection = velocity.SafeNormalize(new Vector2(player.direction, 0f));
                int livingBlade = Projectile.NewProjectile(source, player.MountedCenter, aimDirection,
                    ModContent.ProjectileType<BloomreaverLivingBlade>(), damage, knockback, player.whoAmI);
                if (livingBlade < Main.maxProjectiles)
                {
                    combo.LivingBladeProjectile = livingBlade;
                    foreach (Projectile active in Main.ActiveProjectiles)
                    {
                        if (active.owner == player.whoAmI && active.ModProjectile is BloomreaverHoldout)
                            active.Kill();
                    }
                }
                return false;
            }

            float direction = combo.NextSwingRises ? -1f : 1f;
            int duration = System.Math.Max(3, player.itemAnimation);
            float shotSpeed = velocity.Length();
            Vector2 aim = velocity.SafeNormalize(new Vector2(player.direction, 0f));

            foreach (Projectile active in Main.ActiveProjectiles)
            {
                if (active.owner == player.whoAmI && active.ModProjectile is BloomreaverHoldout current)
                {
                    current.ContinueSwing(aim, duration, direction, shotSpeed, type, damage, knockback);
                    combo.NextSwingRises = !combo.NextSwingRises;
                    return false;
                }
            }

            int index = Projectile.NewProjectile(source, player.MountedCenter, aim,
                ModContent.ProjectileType<BloomreaverHoldout>(), damage, knockback,
                player.whoAmI, duration, direction, shotSpeed);
            if (index < Main.maxProjectiles && Main.projectile[index].ModProjectile is BloomreaverHoldout holdout)
            {
                holdout.SeedType = type;
                combo.NextSwingRises = !combo.NextSwingRises;
            }
            return false;
        }

        public override bool PreDrawInInventory(Item item, SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
            Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            Texture2D art = ModContent.Request<Texture2D>(ArtPath).Value;
            float fittedScale = scale * System.Math.Min(frame.Width / (float)art.Width, frame.Height / (float)art.Height);
            Vector2 center = position + (frame.Size() * 0.5f - origin) * scale;
            spriteBatch.Draw(art, center, null, drawColor, 0f, art.Size() * 0.5f, fittedScale, SpriteEffects.None, 0f);
            return false;
        }

        public override bool PreDrawInWorld(Item item, SpriteBatch spriteBatch, Color lightColor, Color alphaColor,
            ref float rotation, ref float scale, int whoAmI)
        {
            Texture2D art = ModContent.Request<Texture2D>(ArtPath).Value;
            Vector2 floor = new(item.Center.X, item.Bottom.Y);
            spriteBatch.Draw(art, floor - Main.screenPosition, null, item.GetAlpha(lightColor), rotation,
                new Vector2(art.Width * 0.5f, art.Height), scale, SpriteEffects.None, 0f);
            return false;
        }
    }

    public sealed class BloomreaverComboPlayer : ModPlayer
    {
        internal bool NextSwingRises { get; set; } = true;
        internal int LivingBladeProjectile { get; set; } = -1;

        public override void UpdateDead() => NextSwingRises = true;

        public override void FrameEffects()
        {
            if (LivingBladeProjectile < 0)
                return;

            Projectile projectile = Main.projectile[LivingBladeProjectile];
            if (projectile.active && projectile.owner == Player.whoAmI && projectile.ModProjectile is BloomreaverLivingBlade blade)
                blade.PoseOwner();
            else
                LivingBladeProjectile = -1;
        }
    }

    public sealed class BloomreaverProjectileVisuals : GlobalProjectile
    {
        public override bool AppliesToEntity(Projectile entity, bool lateInstantiation)
            => entity.type is ProjectileID.SeedlerNut or ProjectileID.SeedlerThorn;

        public override bool PreDraw(Projectile projectile, ref Color lightColor)
        {
            bool bud = projectile.type == ProjectileID.SeedlerNut;
            Texture2D art = ModContent.Request<Texture2D>(BloomreaverRework.ArtPath + (bud ? "Bud" : "Petal")).Value;
            float rotation = bud ? projectile.rotation : projectile.velocity.ToRotation() + MathHelper.PiOver4;
            Main.EntitySpriteDraw(art, projectile.Center - Main.screenPosition, null, projectile.GetAlpha(lightColor),
                rotation, art.Size() * 0.5f, projectile.scale, SpriteEffects.None, 0);
            return false;
        }
    }
}
