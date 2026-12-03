using System;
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
	public class RaggedPoleTile : ModTile
	{
		public const int TileWidth = 10;
		public const int TileHeight = 18;
		private const int DrawYOffset = 2;

		private sealed class Rag
		{
			public string Suffix;
			public Point Offset;
			public int BendRow;
			public Point AnchorCell;
			public Asset<Texture2D> Texture;
		}

		private static readonly Rag[] Rags = {
			new Rag { Suffix = "_Rag1", Offset = new Point(5, 37), BendRow = 17, AnchorCell = new Point(2, 9) },
			new Rag { Suffix = "_Rag2", Offset = new Point(101, 50), BendRow = 52, AnchorCell = new Point(8, 9) },
		};

		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileSolid[Type] = false;
			Main.tileLavaDeath[Type] = false;

			TileID.Sets.DisableSmartCursor[Type] = true;

			DustType = DustID.WoodFurniture;
			HitSound = SoundID.Dig;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3);
			TileObjectData.newTile.Width = TileWidth;
			TileObjectData.newTile.Height = TileHeight;
			TileObjectData.newTile.Origin = new Point16(5, TileHeight - 1);
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileHeight).ToArray();
			TileObjectData.newTile.CoordinatePadding = 2;
			TileObjectData.newTile.DrawYOffset = DrawYOffset;
			TileObjectData.newTile.UsesCustomCanPlace = true;
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.AnchorBottom = new AnchorData(
				AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide,
				3, 4);
			TileObjectData.addTile(Type);

			AddMapEntry(new Color(96, 40, 34), CreateMapEntryName());

			if (!Main.dedServ) {
				foreach (Rag rag in Rags) {
					rag.Texture = ModContent.Request<Texture2D>(Texture + rag.Suffix);
				}
			}
		}

		public override bool CanKillTile(int i, int j, ref bool blockDamaged) {
			return false;
		}

		public override bool CanExplode(int i, int j) {
			return false;
		}

		public override void NumDust(int i, int j, bool fail, ref int num) {
			num = fail ? 1 : 3;
		}

		private static int RagIndexAt(Tile tile) {
			int cx = tile.TileFrameX / 18;
			int cy = tile.TileFrameY / 18;
			for (int k = 0; k < Rags.Length; k++) {
				if (Rags[k].AnchorCell.X == cx && Rags[k].AnchorCell.Y == cy)
					return k;
			}
			return -1;
		}

		public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData) {
			if (RagIndexAt(drawData.tileCache) >= 0) {
				Main.instance.TilesRenderer.AddSpecialPoint(i, j, TileDrawing.TileCounterType.CustomNonSolid);
			}
		}
				public class RaggedPoleGroundProtection : GlobalTile
		{
			private static bool Protected(int i, int j) {
				if (!WorldGen.InWorld(i, j - 1))
					return false;
				Tile above = Main.tile[i, j - 1];
				return above.HasTile && above.TileType == ModContent.TileType<RaggedPoleTile>();
			}

			public override bool CanKillTile(int i, int j, int type, ref bool blockDamaged) => !Protected(i, j);
			public override bool CanExplode(int i, int j, int type) => !Protected(i, j);
			public override bool Slope(int i, int j, int type) => !Protected(i, j);
			public override bool CanReplace(int i, int j, int type, int tileTypeBeingPlaced) => !Protected(i, j);
		}


		public override void SpecialDraw(int i, int j, SpriteBatch spriteBatch) {
			Tile tile = Main.tile[i, j];
			int k = RagIndexAt(tile);
			if (k < 0 || !TileDrawing.IsVisible(tile))
				return;

			Rag rag = Rags[k];
			if (rag.Texture == null || !rag.Texture.IsLoaded)
				return;

			Texture2D texture = rag.Texture.Value;
			int originX = i - tile.TileFrameX / 18;
			int originY = j - tile.TileFrameY / 18;
			Vector2 topLeft = new Vector2(originX * 16 + rag.Offset.X, originY * 16 + rag.Offset.Y + DrawYOffset);
			Vector2 screen = new Vector2((int)Main.screenPosition.X, (int)Main.screenPosition.Y);

			float wind = MathHelper.Clamp(Main.windSpeedCurrent, -1f, 1f);
			float strength = Math.Abs(wind);
			float amplitude = 1.2f + 1.8f * strength;
			float lean = wind * 2.5f;
			float speed = 1.6f + 1.2f * strength;
			float phase = originX * 0.37f + originY * 0.11f + k * 1.7f;
			float time = Main.GlobalTimeWrappedHourly * speed + phase;

			DrawStrip(spriteBatch, texture, new Rectangle(0, 0, texture.Width, rag.BendRow), topLeft, screen, 0f);

			int length = texture.Height - rag.BendRow;
			for (int y = rag.BendRow; y < texture.Height; y += 2) {
				float u = (y - rag.BendRow) / (float)length;
				float weight = (float)Math.Pow(u, 1.4);
				float offset = weight * (lean + amplitude * (float)Math.Sin(time - u * 1.8f))
					+ 0.4f * u * (float)Math.Sin(time * 2.3f + phase * 0.3f - u * 4f);
				int height = Math.Min(2, texture.Height - y);
				DrawStrip(spriteBatch, texture, new Rectangle(0, y, texture.Width, height), topLeft + new Vector2(0f, y), screen, (float)Math.Round(offset));
			}
		}

		private static void DrawStrip(SpriteBatch spriteBatch, Texture2D texture, Rectangle source, Vector2 worldPosition, Vector2 screen, float offsetX) {
			Vector2 world = worldPosition + new Vector2(offsetX, 0f);
			Vector2 center = world + new Vector2(source.Width * 0.5f, source.Height * 0.5f);
			Color light = Lighting.GetColor((int)(center.X / 16f), (int)(center.Y / 16f));
			spriteBatch.Draw(texture, world - screen, source, light, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
		}
	}
}
