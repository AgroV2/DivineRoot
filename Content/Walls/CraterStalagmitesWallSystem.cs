using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using DivineRoot.Content.Tiles;

namespace DivineRoot.Content.Walls
{
    public class CraterStalagmitesWallSystem : ModSystem
    {
        private static Asset<Texture2D> stalagmitesTexture;
        private static Asset<Texture2D> craterTexture;

        public override void Load()
        {
            if (!Main.dedServ)
            {
                stalagmitesTexture = ModContent.Request<Texture2D>(
                    "DivineRoot/Content/Tiles/CraterStalagmites", AssetRequestMode.ImmediateLoad);
                craterTexture = ModContent.Request<Texture2D>(
                    "DivineRoot/Content/Tiles/CraterTile", AssetRequestMode.ImmediateLoad);
            }

            MethodInfo drawLiquid = typeof(Main).GetMethod("DrawLiquid",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (drawLiquid != null)
            {
                MonoModHooks.Add(drawLiquid,
                    (Action<Main, bool, int, float, bool> orig, Main self,
                        bool bg, int waterStyle, float alpha, bool drawSinglePassLiquids) =>
                    {
                        try
                        {
                            if (!bg && drawSinglePassLiquids)
                                DrawOverlay();
                        }
                        catch (Exception e)
                        {
                            ModLoader.GetMod("DivineRoot").Logger.Error(
                                "CraterStalagmitesWallSystem: " + e);
                        }

                        orig(self, bg, waterStyle, alpha, drawSinglePassLiquids);
                    });
            }
        }

        public override void Unload()
        {
            stalagmitesTexture = null;
            craterTexture = null;
        }

        private static void DrawOverlay()
        {
            if (Main.dedServ || Main.gameMenu)
                return;

            Texture2D texture = stalagmitesTexture?.Value;
            Texture2D craterTex = craterTexture?.Value;
            if (texture == null || craterTex == null)
                return;

            int craterType = ModContent.TileType<CraterTile>();

            Vector2 screen = Main.screenPosition;
            Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange, Main.offScreenRange);

            int minX = System.Math.Max(0, (int)((screen.X - zero.X) / 16f) - CraterTile.TileWidth);
            int maxX = System.Math.Min(Main.maxTilesX, (int)((screen.X + Main.screenWidth + zero.X) / 16f) + 1);
            int minY = System.Math.Max(0, (int)((screen.Y - zero.Y) / 16f) - CraterTile.TileHeight);
            int maxY = System.Math.Min(Main.maxTilesY, (int)((screen.Y + Main.screenHeight + zero.Y) / 16f) + 1);

            Vector2 drawOffset = zero - screen;

            for (int i = minX; i < maxX; i++)
            {
                for (int j = minY; j < maxY; j++)
                {
                    Tile tile = Main.tile[i, j];

                    if (!tile.HasTile || tile.TileType != craterType)
                        continue;
                    if (tile.TileFrameX != 0 || tile.TileFrameY != 0)
                        continue;

                    int footprintCols = 1;
                    while (i + footprintCols < Main.maxTilesX) {
                        Tile right = Main.tile[i + footprintCols, j];
                        if (!right.HasTile || right.TileType != craterType)
                            break;
                        footprintCols++;
                    }

                    int footprintRows = 1;
                    while (j + footprintRows < Main.maxTilesY) {
                        Tile below = Main.tile[i, j + footprintRows];
                        if (!below.HasTile || below.TileType != craterType)
                            break;
                        footprintRows++;
                    }

                    int craterWidth = footprintCols * 16;
                    int craterHeight = footprintRows * 16;

                    const float scale = 2f;
                    int drawWidth = (int)(texture.Width * scale);
                    int drawHeight = (int)(texture.Height * scale);

                    Vector2 worldPosition = new Vector2(
                        i * 16f + (craterWidth - drawWidth) / 2f,
                        j * 16f + 2f + craterHeight - drawHeight);
                    Vector2 drawPosition = worldPosition + drawOffset;

                    Rectangle destination = new Rectangle(
                        (int)drawPosition.X,
                        (int)drawPosition.Y,
                        drawWidth,
                        drawHeight);

                    Main.spriteBatch.Draw(
                        texture,
                        destination,
                        null,
                        Color.White);
                }
            }
        }
    }
}
