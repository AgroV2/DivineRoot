using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Tiles;

namespace DivineRoot.Content.Items
{
	public class CraterItem : ModItem
	{
		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults() {
			Item.DefaultToPlaceableTile(ModContent.TileType<CraterTile>());
			Item.width = 48;
			Item.height = 24;
			Item.rare = ItemRarityID.Orange;
			Item.value = 0;
		}
	}
}
