using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.Graphics;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace DivineRoot.Content.Tiles
{
    public class CraterBackgroundSystem : ModSystem
    {
        private static Asset<Texture2D> bodyTexture;
        private static int craterType = -1;

        public override void Load()
        {
            if (!Main.dedServ)
                bodyTexture = ModContent.Request<Texture2D>(
                    "DivineRoot/Content/Tiles/CraterTile", AssetRequestMode.ImmediateLoad);

            On_WallDrawing.DrawWalls += DrawCratersBehindWalls;
        }

        public override void Unload()
        {
            bodyTexture = null;
            craterType = -1;
            On_WallDrawing.DrawWalls -= DrawCratersBehindWalls;
        }

        private static void DrawCratersBehindWalls(
            On_WallDrawing.orig_DrawWalls orig, WallDrawing self)
        {
            DrawCraters();
            orig(self);
        }

        private static void DrawCraters()
        {
            if (Main.dedServ || Main.gameMenu || Main.netMode == NetmodeID.Server)
                return;

            Texture2D tex = bodyTexture?.Value;
            if (tex == null)
                return;
            Texture2D glow = CraterTile.GlowTexture?.Value;

            if (craterType < 0)
                craterType = ModContent.TileType<CraterTile>();

            Vector2 screen = Main.screenPosition;
            Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange, Main.offScreenRange);
            int minX = System.Math.Max(0, (int)((screen.X - zero.X) / 16f) - CraterTile.TileWidth);
            int maxX = System.Math.Min(Main.maxTilesX, (int)((screen.X + Main.screenWidth + zero.X) / 16f) + 1);
            int minY = System.Math.Max(0, (int)((screen.Y - zero.Y) / 16f) - CraterTile.TileHeight);
            int maxY = System.Math.Min(Main.maxTilesY, (int)((screen.Y + Main.screenHeight + zero.Y) / 16f) + 1);

            for (int i = minX; i < maxX; i++)
            {
                for (int j = minY; j < maxY; j++)
                {
                    Tile tile = Main.tile[i, j];
                    if (!tile.HasTile || tile.TileType != craterType)
                        continue;

                    Vector2 position = new Vector2(
                        i * 16 - (int)screen.X,
                        j * 16 - (int)screen.Y) + zero;
                    int yOffset = TileObjectData.GetTileData(tile)?.DrawYOffset ?? 0;
                    position.Y += yOffset;

                    Rectangle frame = new Rectangle(tile.TileFrameX, tile.TileFrameY, 16, 16);

                    Main.tileBatch.Draw(tex, position, frame, new VertexColors(Lighting.GetColor(i, j)),
                        Vector2.Zero, 1f, SpriteEffects.None);

                    if (glow != null)
                    {
                        float pulse = 0.8f + 0.2f * (float)System.Math.Sin(
                            Main.GlobalTimeWrappedHourly * 2f + i * 0.7f + j * 0.3f);
                        Main.tileBatch.Draw(glow, position, frame, new VertexColors(Color.White * pulse),
                            Vector2.Zero, 1f, SpriteEffects.None);
                    }
                }
            }
        }
    }
}
