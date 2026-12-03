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
		Item.useAnimation = 18;
		Item.useStyle = ItemUseStyleID.Shoot;
		Item.rare = ItemRarityID.Pink;
		Item.noMelee = true;
		Item.knockBack = 0f;
		Item.shoot = ModContent.ProjectileType<GroomOathProjectile>();
		Item.shootSpeed = 1f;
		Item.autoReuse = true;
		Item.scale = 0.5f;
	}

    public override Vector2? HoldoutOffset()
    {
        return new Vector2(-4f, -4f);
    }

	private SoundStyle throwSound = new("DivineRoot/Content/Audio/ice_throw_2_sfx");

	public override bool Shoot(
		Player player,
		Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source,
		Vector2 position,
		Vector2 velocity,
		int type,
		int damage,
		float knockback)
	{
		throwSound.PitchVariance = 0.5f;
		SoundEngine.PlaySound(throwSound, player.position);
		return true;
	}
}
