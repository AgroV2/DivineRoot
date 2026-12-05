using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Tiles;

namespace DivineRoot.Content.Items
{
	public class RaggedPoleItem : ModItem
	{
		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults() {
			Item.DefaultToPlaceableTile(ModContent.TileType<RaggedPoleTile>());
			Item.width = 27;
			Item.height = 48;
			Item.rare = ItemRarityID.Blue;
			Item.value = 0;
		}
	}
}
