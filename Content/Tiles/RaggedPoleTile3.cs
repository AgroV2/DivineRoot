namespace DivineRoot.Content.Tiles
{
	public class RaggedPoleTile3 : RaggedPoleTileBase
	{
		protected override int TileWidth => 5;
		protected override int TileHeight => 10;

		private static readonly Rag[] rags = {
			new Rag("_Rag1"),
			new Rag("_Rag2"),
		};

		protected override Rag[] Rags => rags;
	}
}
