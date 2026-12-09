using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Tiles
{
	public class RaggedPoleTile : RaggedPoleTileBase
	{
		protected override int TileWidth => 10;
		protected override int TileHeight => 18;

		private static readonly Rag[] rags = {
			new Rag("_Rag1", new Point(5, 37), 17, new Point(2, 9)),
			new Rag("_Rag2", new Point(101, 50), 52, new Point(8, 9)),
		};

		protected override Rag[] Rags => rags;
	}

	
	public class RaggedPoleGroundProtection : GlobalTile
	{
		private static bool Protected(int i, int j) {
			if (!WorldGen.InWorld(i, j - 1))
				return false;
			Tile above = Main.tile[i, j - 1];
			return above.HasTile && TileLoader.GetTile(above.TileType) is RaggedPoleTileBase;
		}

		public override bool CanKillTile(int i, int j, int type, ref bool blockDamaged) => !Protected(i, j);
		public override bool CanExplode(int i, int j, int type) => !Protected(i, j);
		public override bool Slope(int i, int j, int type) => !Protected(i, j);
		public override bool CanReplace(int i, int j, int type, int tileTypeBeingPlaced) => !Protected(i, j);
	}
}
