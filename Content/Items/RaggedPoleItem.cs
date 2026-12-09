using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Tiles;

namespace DivineRoot.Content.Items
{
	public class RaggedPoleItem : ModItem
	{
		private static int[] variants;
		private static int nextVariant;

		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 1;

			variants = new[] {
				ModContent.TileType<RaggedPoleTile>(),
				ModContent.TileType<RaggedPoleTile2>(),
				ModContent.TileType<RaggedPoleTile3>(),
				ModContent.TileType<RaggedPoleTile4>(),
			};
		}

		public override void SetDefaults() {
			Item.DefaultToPlaceableTile(ModContent.TileType<RaggedPoleTile>());
			Item.width = 27;
			Item.height = 48;
			Item.rare = ItemRarityID.Blue;
			Item.value = 0;
		}

		public override void HoldItem(Player player) {
			if (variants != null && variants.Length > 0)
				Item.createTile = variants[nextVariant];
		}

		internal static void AdvanceVariant() {
			if (variants != null && variants.Length > 0)
				nextVariant = (nextVariant + 1) % variants.Length;
		}
	}
}
