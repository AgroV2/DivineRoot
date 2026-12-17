using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace DivineRoot.Content.Tiles
{
	public abstract class UnderworldSpikeTileBase : ModTile
	{
		protected abstract int TileWidth { get; }
		protected abstract int TileHeight { get; }

		protected abstract bool GrowsFromGround { get; }

		public virtual bool LevelsGround => false;

		protected virtual int DrawOffsetY => 0;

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
			TileObjectData.newTile.DrawYOffset = DrawOffsetY;
			TileObjectData.newTile.UsesCustomCanPlace = true;
			TileObjectData.newTile.LavaDeath = false;

			if (GrowsFromGround)
			{
				TileObjectData.newTile.Origin = new Point16(TileWidth / 2, TileHeight - 1);
				TileObjectData.newTile.AnchorTop = default;
				TileObjectData.newTile.AnchorBottom = new AnchorData(
					AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide,
					TileWidth, 0);
			}
			else
			{
				TileObjectData.newTile.Origin = new Point16(TileWidth / 2, 0);
				TileObjectData.newTile.AnchorBottom = default;
				TileObjectData.newTile.AnchorTop = new AnchorData(
					AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide,
					TileWidth, 0);
			}

			TileObjectData.addTile(Type);

			AddMapEntry(new Color(74, 34, 28), CreateMapEntryName());
		}
	}
}
