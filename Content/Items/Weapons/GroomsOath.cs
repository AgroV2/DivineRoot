using Terraria;
using Microsoft.Xna.Framework;
using Terraria.Audio;
using Terraria.ModLoader.Utilities;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Projectiles;

namespace DivineRoot.Content.Items.Weapons;

public class GroomsOath : ModItem
{
	public override void SetStaticDefaults()
	{
		Item.staff[Type] = true;
	}
	public override void SetDefaults()
	{
		Item.damage = 48;
		Item.DamageType = DamageClass.Magic;
		Item.mana = 1;
		Item.width = 58;
		Item.height = 54;
		Item.useTime = 60;
		Item.useAnimation = 60;
		Item.useStyle = ItemUseStyleID.HiddenAnimation;
		Item.rare = ItemRarityID.Pink;
		Item.noMelee = true;
		Item.knockBack = 0f;
		Item.shoot = ModContent.ProjectileType<GroomOathHoldOut>();
		Item.shootSpeed = 1f;
		Item.UseSound = SoundID.Item28;
		Item.noUseGraphic = true;
		Item.autoReuse = true;
		Item.scale = 0.5f;
	}
}
