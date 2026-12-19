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
using DivineRoot.Content.Walls;

namespace DivineRoot.Content.Tiles
{
			public class CraterTile : ModTile
	{
		public const int TileWidth = 79;
		public const int TileHeight = 37;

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

		internal static Asset<Texture2D> GlowTexture;

		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			Main.tileLighted[Type] = true;

			TileID.Sets.DrawsWalls[Type] = true;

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
				GlowTexture = ModContent.Request<Texture2D>(Texture + "_Glow");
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

		public override bool CanKillTile(int i, int j, ref bool blockDamaged) {
			return false;
		}

		public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem) {
			fail = true;
		}

		public override bool CanExplode(int i, int j) {
			return false;
		}

		public override bool CanDrop(int i, int j) {
			return false;
		}

		public override void PlaceInWorld(int i, int j, Item item) {
			int left = i - TileWidth / 2;
			int top = j - (TileHeight - 1);
			if (WorldGen.InWorld(i, j) && Main.tile[i, j].HasTile && Main.tile[i, j].TileType == Type) {
				left = i - Main.tile[i, j].TileFrameX / 18;
				top = j - Main.tile[i, j].TileFrameY / 18;
			}
			int wallType = ModContent.WallType<CraterStalagmitesWall>();

			for (int x = left; x < left + TileWidth; x++) {
				for (int y = top; y < top + TileHeight; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					if (Main.tile[x, y].WallType == 0)
						Main.tile[x, y].WallType = (ushort)wallType;
				}
			}
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY) {
			int wallType = ModContent.WallType<CraterStalagmitesWall>();

			for (int x = i; x < i + TileWidth; x++) {
				for (int y = j; y < j + TileHeight; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					if (Main.tile[x, y].WallType == wallType)
						Main.tile[x, y].WallType = 0;
				}
			}
		}

		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch) {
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

		public override void PostDraw(int i, int j, SpriteBatch spriteBatch) {
			if (Main.gamePaused || !Main.instance.IsActive
				|| !IsGlowingCell(Main.tile[i, j]) || !Main.rand.NextBool(600))
				return;

			Dust dust = Dust.NewDustDirect(new Vector2(i * 16, j * 16), 16, 16, DustID.Torch, 0f, -1.5f, 100, default, 1.1f);
			dust.noGravity = true;
			dust.velocity *= 0.4f;
			dust.velocity.Y -= 0.8f;
		}
	}
}
