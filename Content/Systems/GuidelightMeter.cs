using System.Collections.Generic;
using DivineRoot.Content.Projectiles.Guidelight;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace DivineRoot.Content.Systems
{
    public sealed class GuidelightMeter : ModSystem
    {
        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int cursor = layers.FindIndex(layer => layer.Name == "Vanilla: Cursor");
            if (cursor >= 0)
                layers.Insert(cursor, new LegacyGameInterfaceLayer("DivineRoot: Guidelight meter", DrawMeter, InterfaceScaleType.None));
        }

        private static bool DrawMeter()
        {
            if (Main.gameMenu || Main.mapFullscreen || Main.playerInventory || Main.LocalPlayer.dead)
                return true;

            int type = ModContent.ProjectileType<GuidelightLantern>();
            if (Main.LocalPlayer.ownedProjectileCounts[type] == 0)
                return true;

            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner != Main.myPlayer || projectile.ModProjectile is not GuidelightLantern lantern)
                    continue;

                DrawAtCursor(lantern.Hits);
                break;
            }
            return true;
        }

        private static void DrawAtCursor(int hits)
        {
            const int width = 63;
            const int height = 6;
            Vector2 cursor = Main.MouseScreen;
            int left = (int)MathHelper.Clamp(cursor.X - width * 0.5f, 6f, Main.screenWidth - width - 6f);
            int top = (int)MathHelper.Clamp(cursor.Y + 14f, 6f, Main.screenHeight - height - 6f);
            SpriteBatch batch = Main.spriteBatch;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Rectangle sample = new(0, 0, 1, 1);
            batch.Draw(pixel, new Rectangle(left, top, width, height), sample, new Color(12, 25, 34, 230));

            for (int i = 0; i < GuidelightStreak.RequiredHits; i++)
            {
                Color color = i < hits ? new Color(118, 230, 217) : new Color(34, 75, 86);
                batch.Draw(pixel, new Rectangle(left + 2 + i * 3, top + 2, 2, 2), sample, color);
            }
        }
    }
}
