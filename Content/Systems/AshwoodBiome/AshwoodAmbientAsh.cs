using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Systems.AshwoodBiome
{
    public class AshwoodAmbientAsh : ModSystem
    {
        public override void PostUpdateEverything()
        {
            if (Main.dedServ || Main.gameMenu || !Main.LocalPlayer.active)
                return;
            if (!Main.LocalPlayer.InModBiome<AshwoodBiome>())
                return;

            if (!Main.rand.NextBool(4))
                return;

            float x = Main.screenPosition.X + Main.rand.NextFloat(Main.screenWidth);
            float y = Main.screenPosition.Y + Main.rand.NextFloat(Main.screenHeight);

            int tx = (int)(x / 16f);
            int ty = (int)(y / 16f);
            if (tx < 1 || tx >= Main.maxTilesX - 1 || ty < 1 || ty >= Main.maxTilesY - 1)
                return;
            if (!AshwoodWorldSystem.IsInAshwoodRegion(tx, ty))
                return;

            Tile tile = Main.tile[tx, ty];
            if (tile.HasTile && Main.tileSolid[tile.TileType])
                return;

            Vector2 velocity = new Vector2(
                Main.rand.NextFloat(-0.35f, 0.35f),
                Main.rand.NextFloat(0.15f, 0.55f));

            Dust dust = Dust.NewDustPerfect(
                new Vector2(x, y),
                DustID.Ash,
                velocity,
                Main.rand.Next(60, 130),
                default,
                Main.rand.NextFloat(0.7f, 1.1f));
            dust.noGravity = true;
            dust.noLight = true;
        }
    }
}
