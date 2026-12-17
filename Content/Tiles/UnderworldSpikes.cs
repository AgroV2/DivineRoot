namespace DivineRoot.Content.Tiles
{
	public class SwordTile1 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 3;
		protected override int TileHeight => 5;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 30;
	}

	public class SwordTile2 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 3;
		protected override int TileHeight => 5;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 26;
	}

	public class SwordTile3 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 3;
		protected override int TileHeight => 5;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 30;
	}

	public class SwordTile4 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 3;
		protected override int TileHeight => 5;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 26;
	}

	public class StalagmiteTile1 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 3;
		protected override int TileHeight => 14;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 4;
		public override bool LevelsGround => true;
	}

	public class StalagmiteTile2 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 12;
		protected override int TileHeight => 13;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 4;
		public override bool LevelsGround => true;
	}

	public class StalagmiteTile3 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 5;
		protected override int TileHeight => 8;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 4;
		public override bool LevelsGround => true;
	}

	public class StalagmiteTile4 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 9;
		protected override int TileHeight => 17;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 4;
		public override bool LevelsGround => true;
	}

	public class StalagmiteTile5 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 2;
		protected override int TileHeight => 4;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 4;
	}

	public class StalagmiteTile6 : UnderworldWallSpikeTileBase
	{
		protected override int TileWidth => 2;
		protected override int TileHeight => 4;
	}

	public class StalagmiteTile7 : UnderworldSpikeTileBase
	{
		protected override int TileWidth => 2;
		protected override int TileHeight => 4;
		protected override bool GrowsFromGround => true;
		protected override int DrawOffsetY => 4;
	}

	public class StalagmiteTile8 : UnderworldWallSpikeTileBase
	{
		protected override int TileWidth => 2;
		protected override int TileHeight => 4;
	}
}
