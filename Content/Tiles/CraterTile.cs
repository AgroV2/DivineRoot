using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace DivineRoot.Content.Tiles
{
			public class CraterTile : ModTile
	{
		public const int TileWidth = 83;
		public const int TileHeight = 43;

		private static readonly string[] LightMask = {
			"...................................................................................",
			"...................................................................................",
			"...................................................................................",
			"...................................................................................",
			"...................................................................................",
			"...................................................................................",
			"...................................................................................",
			"...................................................................................",
			"...................................................................................",
			".......................................##..........................................",
			".......................................##...........#..............................",
			".......................................##...........#..............................",
			"..........................#............##...........#..............................",
			"..........................#...........###..........................................",
			"..............##..........##..........###.........##...............................",
			"..............###.........###.........###.........##...............................",
			"..............####........###.........##..........#................................",
			"................###........##.........##.........##...........#....................",
			"................###.........##........###.......###.........###....................",
			".................###........###.......###.......###.........###....................",
			"..................###.......###.......###.......###.......####.....................",
			"...................##........##.......#.#......###........###......................",
			"...................####...##..##......#.##.....###......####.......................",
			"....................###...###.###....##.##....###.......###........................",
			".....................###..###.###....##.##....###.......###........................",
			"..............#.......##...###.##....#####....###......###.........................",
			"..............###.....##....#######.#######...##......###..........................",
			"..............####.........####.###.###..##...####..#####..##.....##...............",
			"..###...........#####...#..####.####.....##.....##.######..##....###...............",
			"..#####..........####...##..###..###....###..##.#.######..##...####................",
			"..########........#####.##..#.#.####....###.###.#.###.##.###..####.................",
			"......######........######.####.###.....##.###..#.###.#####..####..................",
			"........#######......#####.########.....#####...#.###.#####..##....................",
			"...........#####.....########.#####.....#.###...#.##..###..####...............#....",
			"............#######..##############...#..###......#...###.#####.........#######....",
			"............#...#######....####.###...#..##.#.........##.########.....#######......",
			"............############...#####.##......####............##...###..#########.......",
			"................#########..##....##......###.............##.############...........",
			"....................######.##....##...........#...........#############............",
			"....#######.........######....................#...........###......................",
			"....#############.......##.......................................##................",
			"........#####################.................................#################....",
			"........#####################...............................###################...."
		};

		private Asset<Texture2D> glowTexture;

		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			Main.tileLighted[Type] = true;

			TileID.Sets.DisableSmartCursor[Type] = true;

			DustType = DustID.Torch;
			HitSound = SoundID.Tink;
			MinPick = 225;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3);
			TileObjectData.newTile.Width = TileWidth;
			TileObjectData.newTile.Height = TileHeight;
			TileObjectData.newTile.Origin = new Point16(TileWidth / 2, TileHeight - 1);
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileHeight).ToArray();
			TileObjectData.newTile.CoordinatePadding = 2;
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.newTile.UsesCustomCanPlace = true;
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.AnchorBottom = new AnchorData(
				AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide,
				TileObjectData.newTile.Width, 0);
			TileObjectData.addTile(Type);

			AddMapEntry(new Color(160, 45, 15), CreateMapEntryName());

			if (!Main.dedServ) {
				glowTexture = ModContent.Request<Texture2D>(Texture + "_Glow");
			}
		}
				public class CraterGroundProtection : GlobalTile
		{
			private static bool Protected(int i, int j) {
				if (!WorldGen.InWorld(i, j - 1))
					return false;
				Tile above = Main.tile[i, j - 1];
				return above.HasTile && above.TileType == ModContent.TileType<CraterTile>();
			}

			public override bool CanKillTile(int i, int j, int type, ref bool blockDamaged) => !Protected(i, j);
			public override bool CanExplode(int i, int j, int type) => !Protected(i, j);
			public override bool Slope(int i, int j, int type) => !Protected(i, j);
			public override bool CanReplace(int i, int j, int type, int tileTypeBeingPlaced) => !Protected(i, j);
		}


		private static bool IsGlowingCell(Tile tile) {
			int cx = tile.TileFrameX / 18;
			int cy = tile.TileFrameY / 18;
			return cy >= 0 && cy < LightMask.Length && cx >= 0 && cx < LightMask[cy].Length && LightMask[cy][cx] == '#';
		}

		public override bool CanExplode(int i, int j) {
			return false;
		}

		public override void NumDust(int i, int j, bool fail, ref int num) {
			num = fail ? 1 : 3;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			if (!IsGlowingCell(Main.tile[i, j]))
				return;

			float pulse = 0.85f + 0.15f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 2f + i * 0.7f + j * 0.3f);
			r = 0.60f * pulse;
			g = 0.24f * pulse;
			b = 0.04f * pulse;
		}

		public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData) {
			if (!Main.gamePaused && Main.instance.IsActive && IsGlowingCell(drawData.tileCache) && Main.rand.NextBool(600)) {
				Dust dust = Dust.NewDustDirect(new Vector2(i * 16, j * 16), 16, 16, DustID.Torch, 0f, -1.5f, 100, default, 1.1f);
				dust.noGravity = true;
				dust.velocity *= 0.4f;
				dust.velocity.Y -= 0.8f;
			}
		}

		public override void PostDraw(int i, int j, SpriteBatch spriteBatch) {
			Tile tile = Main.tile[i, j];
			if (glowTexture == null || !TileDrawing.IsVisible(tile))
				return;

			Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			int yOffset = TileObjectData.GetTileData(tile)?.DrawYOffset ?? 0;
			Vector2 position = new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y + yOffset) + zero;
			Rectangle frame = new Rectangle(tile.TileFrameX, tile.TileFrameY, 16, 16);

			float pulse = 0.8f + 0.2f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 2f + i * 0.7f + j * 0.3f);
			spriteBatch.Draw(glowTexture.Value, position, frame, Color.White * pulse, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
		}
	}
}
