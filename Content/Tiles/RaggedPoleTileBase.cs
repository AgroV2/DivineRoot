using System;
using System.Linq;
using DivineRoot.Content.Items;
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
	
	
	
	
	public abstract class RaggedPoleTileBase : ModTile
	{
		protected const int DrawYOffset = 2;
		protected const int Frame = 18;
		private const int RigidMargin = 8;

		
		protected sealed class Rag
		{
			public string Suffix;
			public Point Offset;
			public int BendRow;
			
			public int BendEnd;
			public Point AnchorCell;
			public Asset<Texture2D> Texture;
			public bool AutoPosition;

			internal bool MetricsReady;

			
			public Rag(string suffix, Point offset, int bendRow, Point anchorCell) {
				Suffix = suffix;
				Offset = offset;
				BendRow = bendRow;
				AnchorCell = anchorCell;
			}

			
			public Rag(string suffix) {
				Suffix = suffix;
				AutoPosition = true;
			}
		}

		protected abstract int TileWidth { get; }
		protected abstract int TileHeight { get; }
		protected abstract Rag[] Rags { get; }

		private int OriginX => TileWidth / 2;
		protected int PixelWidth => TileWidth * Frame - 2;
		protected int PixelHeight => TileHeight * Frame - 2;

		
		
		private int AnchorCount => Math.Min(3, TileWidth);
		private int AnchorStart => Math.Max(0, OriginX - AnchorCount / 2);

		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileSolid[Type] = false;
			Main.tileLavaDeath[Type] = false;

			TileID.Sets.DisableSmartCursor[Type] = true;

			DustType = DustID.WoodFurniture;
			HitSound = SoundID.Dig;
			MinPick = 225;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3);
			TileObjectData.newTile.Width = TileWidth;
			TileObjectData.newTile.Height = TileHeight;
			TileObjectData.newTile.Origin = new Point16(OriginX, TileHeight - 1);
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileHeight).ToArray();
			TileObjectData.newTile.CoordinatePadding = 2;
			TileObjectData.newTile.DrawYOffset = DrawYOffset;
			TileObjectData.newTile.UsesCustomCanPlace = true;
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.AnchorBottom = new AnchorData(
				AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide,
				AnchorCount, AnchorStart);
			TileObjectData.addTile(Type);

			AddMapEntry(new Color(96, 40, 34), CreateMapEntryName());

			Rag[] rags = Rags;
			for (int k = 0; k < rags.Length; k++) {
				Rag rag = rags[k];

				if (rag.AutoPosition) {
					
					rag.AnchorCell = new Point(
						TileWidth * (k + 1) / (rags.Length + 1),
						TileHeight / 3);
				}

				if (!Main.dedServ) {
					rag.Texture = ModContent.Request<Texture2D>(Texture + rag.Suffix, AssetRequestMode.ImmediateLoad);

					if (rag.AutoPosition && rag.Texture.IsLoaded) {
						Texture2D texture = rag.Texture.Value;
						rag.Offset = new Point(
							(PixelWidth - texture.Width) / 2,
							(PixelHeight - texture.Height) / 2);
					}
				}
			}
		}

		public override bool CanExplode(int i, int j) => false;

		public override void PlaceInWorld(int i, int j, Item item) {
			
			if (item != null && item.type == ModContent.ItemType<RaggedPoleItem>())
				RaggedPoleItem.AdvanceVariant();
		}

		public override void NumDust(int i, int j, bool fail, ref int num) {
			num = fail ? 1 : 3;
		}

		private int RagIndexAt(Tile tile) {
			int cx = tile.TileFrameX / Frame;
			int cy = tile.TileFrameY / Frame;
			Rag[] rags = Rags;
			for (int k = 0; k < rags.Length; k++) {
				if (rags[k].AnchorCell.X == cx && rags[k].AnchorCell.Y == cy)
					return k;
			}
			return -1;
		}

		public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData) {
			if (RagIndexAt(drawData.tileCache) >= 0) {
				Main.instance.TilesRenderer.AddSpecialPoint(i, j, TileDrawing.TileCounterType.CustomNonSolid);
			}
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
			if (rag.AutoPosition)
				EnsureMetrics(rag, texture);

			int originX = i - tile.TileFrameX / Frame;
			int originY = j - tile.TileFrameY / Frame;
			Vector2 topLeft = new Vector2(originX * 16 + rag.Offset.X, originY * 16 + rag.Offset.Y + DrawYOffset);
			Vector2 screen = new Vector2((int)Main.screenPosition.X, (int)Main.screenPosition.Y);

			float wind = MathHelper.Clamp(Main.windSpeedCurrent, -1f, 1f);
			float strength = Math.Abs(wind);
			float amplitude = 1.2f + 1.8f * strength;
			float lean = wind * 2.5f;
			float speed = 1.6f + 1.2f * strength;
			float phase = originX * 0.37f + originY * 0.11f + k * 1.7f;
			float time = Main.GlobalTimeWrappedHourly * speed + phase;

			int bendEnd = rag.BendEnd > 0 ? rag.BendEnd : texture.Height;
			DrawStrip(spriteBatch, texture, new Rectangle(0, 0, texture.Width, rag.BendRow), topLeft, screen, 0f);

			int length = Math.Max(1, bendEnd - rag.BendRow);
			for (int y = rag.BendRow; y < bendEnd; y += 2) {
				float u = (y - rag.BendRow) / (float)length;
				float weight = (float)Math.Pow(u, 1.4);
				float offset = weight * (lean + amplitude * (float)Math.Sin(time - u * 1.8f))
					+ 0.4f * u * (float)Math.Sin(time * 2.3f + phase * 0.3f - u * 4f);
				int height = Math.Min(2, texture.Height - y);
				DrawStrip(spriteBatch, texture, new Rectangle(0, y, texture.Width, height), topLeft + new Vector2(0f, y), screen, (float)Math.Round(offset));
			}
		}

		
		
		
		
		private static void EnsureMetrics(Rag rag, Texture2D texture) {
			if (rag.MetricsReady)
				return;

			rag.MetricsReady = true;
			rag.BendRow = Math.Clamp(RigidMargin, 0, texture.Height - 1);
			rag.BendEnd = texture.Height;

			try {
				Color[] data = new Color[texture.Width * texture.Height];
				texture.GetData(data);

				int top = texture.Height;
				int bottom = -1;
				for (int y = 0; y < texture.Height; y++) {
					for (int x = 0; x < texture.Width; x++) {
						if (data[y * texture.Width + x].A > 10) {
							if (top == texture.Height)
								top = y;
							bottom = y;
							break;
						}
					}
				}

				if (top < texture.Height) {
					rag.BendRow = Math.Clamp(top + RigidMargin, 0, texture.Height - 1);
					rag.BendEnd = Math.Clamp(bottom + 1, rag.BendRow + 1, texture.Height);
				}
			}
			catch {
				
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
