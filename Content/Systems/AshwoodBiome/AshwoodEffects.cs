using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Systems.AshwoodBiome
{
    public class AshwoodSpawnFilter : GlobalNPC
    {
        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            if (!spawnInfo.Player.InModBiome<AshwoodBiome>())
                return;
            pool.Remove(NPCID.Hellbat);
            pool.Remove(NPCID.Lavabat);
            pool.Remove(NPCID.LavaSlime);
        }
    }

    public class AshwoodLavaGlow : ModSystem
    {
        public override void PostUpdateEverything()
        {
            if (Main.dedServ || Main.gameMenu || !Main.LocalPlayer.active
                || !Main.LocalPlayer.InModBiome<AshwoodBiome>())
                return;

            int left = System.Math.Max(1, (int)Main.screenPosition.X / 16 - 4);
            int right = System.Math.Min(Main.maxTilesX - 2,
                (int)(Main.screenPosition.X + Main.screenWidth) / 16 + 4);
            int top = System.Math.Max(Main.UnderworldLayer,
                (int)Main.screenPosition.Y / 16 - 4);
            int bottom = System.Math.Min(Main.maxTilesY - 2,
                (int)(Main.screenPosition.Y + Main.screenHeight) / 16 + 4);
            float pulse = 0.94f + 0.06f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 2f);
            for (int x = left; x <= right; x += 2)
                for (int y = top; y <= bottom; y += 2)
                {
                    Tile tile = Main.tile[x, y];
                    if (AshwoodWorldSystem.IsInAshwoodRegion(x, y)
                        && tile.LiquidAmount > 0 && tile.LiquidType == LiquidID.Lava
                        && (!tile.HasTile || !Main.tileSolid[tile.TileType]))
                        Lighting.AddLight(new Vector2(x * 16 + 8, y * 16 + 8),
                            new Vector3(1.25f, 1.05f, 0.08f) * pulse);
                }
        }
    }
}
