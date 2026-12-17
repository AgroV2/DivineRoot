using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace DivineRoot.Content.Systems.AshwoodBiome
{
    public class AshwoodLavaTint : ModSystem
    {
        private static readonly Color TintColor = new(255, 228, 78);
        private const float TintAlpha = 0.35f;

        private static int hookFires;
        private static bool drawnThisTick;

        public override void Load()
        {
            MethodInfo drawLiquid = typeof(Main).GetMethod("DrawLiquid",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            ModLoader.GetMod("DivineRoot").Logger.Info(
                "AshwoodLavaTint: Load, DrawLiquid found=" + (drawLiquid != null));
            if (drawLiquid != null)
            {
                MonoModHooks.Add(drawLiquid,
                    (Action<Main, bool, int, float, bool> orig, Main self,
                        bool bg, int waterStyle, float alpha, bool singlePass) =>
                    {
                        orig(self, bg, waterStyle, alpha, singlePass);
                        try
                        {
                            if (!bg)
                            {
                                hookFires++;
                                DrawLavaTint();
                            }
                        }
                        catch (Exception e)
                        {
                            ModLoader.GetMod("DivineRoot").Logger.Error("AshwoodLavaTint: " + e);
                        }
                    });
            }
        }

        public override void Unload()
        {
            hookFires = 0;
        }

        public override void PostUpdateEverything()
        {
            drawnThisTick = false;
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            layers.Insert(0, new LegacyGameInterfaceLayer(
                "DivineRoot: AshwoodLavaTint",
                DrawTintLayer,
                InterfaceScaleType.None));
        }

        private bool DrawTintLayer()
        {
            if (hookFires == 0 && !Main.dedServ && !Main.gameMenu)
                DrawLavaTint();
            return true;
        }

        private static void DrawLavaTint()
        {
            if (drawnThisTick || Main.dedServ || Main.gameMenu
                || Main.netMode == NetmodeID.Server)
                return;
            if (!Main.LocalPlayer.active || !Main.LocalPlayer.InModBiome<AshwoodBiome>())
                return;

            Vector2 drawOffset =
                (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange)) - Main.screenPosition;
            int left = Math.Max(0, (int)(Main.screenPosition.X / 16f) - 2);
            int right = Math.Min(Main.maxTilesX - 1, (int)((Main.screenPosition.X + Main.screenWidth) / 16f) + 2);
            int top = Math.Max(Main.UnderworldLayer, (int)(Main.screenPosition.Y / 16f) - 2);
            int bottom = Math.Min(Main.maxTilesY - 1, (int)((Main.screenPosition.Y + Main.screenHeight) / 16f) + 2);

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            drawnThisTick = true;

            for (int x = left; x <= right; x++)
            {
                for (int y = top; y <= bottom; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (tile.LiquidAmount <= 0 || tile.LiquidType != LiquidID.Lava)
                        continue;
                    if (!AshwoodWorldSystem.IsInAshwoodRegion(x, y))
                        continue;

                    bool fullBlock = tile.HasTile && Main.tileSolid[tile.TileType]
                        && tile.Slope == SlopeType.Solid && !tile.IsHalfBlock;
                    if (fullBlock)
                        continue;

                    int liquidTop;
                    if (tile.HasTile)
                    {
                        liquidTop = 0;
                    }
                    else
                    {
                        float fill = tile.LiquidAmount / 255f;
                        liquidTop = (int)(16f * (1f - fill));
                    }

                    Vector2 pos = new Vector2(x * 16, y * 16 + liquidTop) + drawOffset;
                    Main.spriteBatch.Draw(pixel,
                        new Rectangle((int)pos.X, (int)pos.Y, 16, 16 - liquidTop),
                        TintColor * TintAlpha);
                }
            }
        }
    }
}
