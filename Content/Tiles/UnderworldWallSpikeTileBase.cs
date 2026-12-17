using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace DivineRoot.Content.Tiles
{
	public abstract class UnderworldWallSpikeTileBase : ModTile
	{
		protected abstract int TileWidth { get; }
		protected abstract int TileHeight { get; }

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileSolid[Type] = false;
			Main.tileLavaDeath[Type] = false;

			TileID.Sets.DisableSmartCursor[Type] = true;

			DustType = DustID.Stone;
			HitSound = SoundID.Tink;
			MineResist = 2f;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3);
			TileObjectData.newTile.Width = TileWidth;
			TileObjectData.newTile.Height = TileHeight;
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinatePadding = 2;
			TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileHeight).ToArray();
			TileObjectData.newTile.UsesCustomCanPlace = true;
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.Origin = new Point16(0, 0);
			TileObjectData.newTile.AnchorTop = default;
			TileObjectData.newTile.AnchorBottom = default;
			int anchorLength = System.Math.Min(2, TileHeight);
			int anchorStart = (TileHeight - anchorLength) / 2;
			TileObjectData.newTile.AnchorLeft = new AnchorData(
				AnchorType.SolidTile | AnchorType.SolidSide, anchorLength, anchorStart);
			TileObjectData.newTile.AnchorRight = new AnchorData(
				AnchorType.SolidTile | AnchorType.SolidSide, anchorLength, anchorStart);
			TileObjectData.addTile(Type);

			AddMapEntry(new Color(74, 34, 28), CreateMapEntryName());
		}

		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
		{
			Tile tile = Main.tile[i, j];
			if (tile.TileFrameX != 0 || tile.TileFrameY != 0)
				return false;

			Texture2D texture = TextureAssets.Tile[Type].Value;
			bool flip = !SolidWall(i - 1, j);

			Vector2 basePosition = new Vector2(i * 16, j * 16) - Main.screenPosition;
			if (!Main.drawToScreen)
				basePosition += new Vector2(Main.offScreenRange);

			for (int dy = 0; dy < TileHeight; dy++)
			{
				for (int dx = 0; dx < TileWidth; dx++)
				{
					int srcColumn = flip ? (TileWidth - 1 - dx) : dx;
					var source = new Rectangle(srcColumn * 18, dy * 18, 16, 16);
					Vector2 position = basePosition + new Vector2(dx * 16, dy * 16);
					Color light = Lighting.GetColor(i + dx, j + dy);
					spriteBatch.Draw(texture, position, source, light, 0f, Vector2.Zero, 1f,
						SpriteEffects.None, 0f);
				}
			}

			return false;
		}

		private static bool SolidWall(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 1))
				return false;
			Tile tile = Main.tile[x, y];
			return tile.HasTile && !tile.IsActuated && Main.tileSolid[tile.TileType];
		}
	}
}
