namespace DivineRoot.Content.Tiles
{
	public class RaggedPoleTile2 : RaggedPoleTileBase
	{
		protected override int TileWidth => 8;
		protected override int TileHeight => 16;

		private static readonly Rag[] rags = {
			new Rag("_Rag1"),
			new Rag("_Rag2"),
		};

		protected override Rag[] Rags => rags;
	}
}
