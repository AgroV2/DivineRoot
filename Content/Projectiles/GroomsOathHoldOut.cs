using System;
using System.Collections.Generic;
using log4net.Util;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Assets;

namespace DivineRoot.Content.Projectiles;

public class GroomOathHoldOut : ModProjectile
{
	public override string Texture => "DivineRoot/Content/Projectiles/GroomsOathHoldOut";

	public override void SetDefaults()
	{
		Projectile.width = 34;
		Projectile.height = 30;
		Projectile.friendly = true;
		Projectile.tileCollide = false;
		Projectile.ignoreWater = true;
		Projectile.penetrate = -1;
		Projectile.timeLeft = 60;
		AIType = -1;
		//Projectile.alpha = 67;
	}

	public override void AI()
	{
		Player owner = Main.player[Projectile.owner];
		if (this.Projectile.timeLeft == 60) {
			Projectile.NewProjectile(owner.GetSource_FromAI(), this.Projectile.Center, Vector2.Normalize(Main.MouseWorld - Projectile.Center), ModContent.ProjectileType<GroomOathProjectile>(), owner.HeldItem.damage, owner.HeldItem.knockBack, Main.myPlayer, 0, 0, 0);
		}
	}

	public override bool PreDraw(ref Color lightColor)
	{
		Player owner = Main.player[Projectile.owner];
		float dir = owner.direction < 0 ? MathF.PI * 0.4f : MathF.PI * 1.6f;
		owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, dir);
		owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, dir);
		Projectile.Center = owner.Center + (owner.compositeFrontArm.rotation + MathF.PI / 2f).ToRotationVector2() * (float)Projectile.width / 2f;
        SpriteEffects effects = owner.direction == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
		Texture2D txt = ((Texture2D)TextureAssets.Projectile[this.Type]);
		Rectangle rect = new Rectangle(0,0, txt.Width, txt.Height);
		Main.EntitySpriteDraw(txt, Projectile.position - Main.screenPosition, rect, lightColor, 0f, new Vector2(0.0f), 1f, effects);
		// это САМАЯ отвратительная хуйня которая может существовать. хуже только гитлер
		owner.heldProj = Projectile.whoAmI;
		return false;
	}
	public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
		//overPlayers.Add(index);
    }

    public override bool? CanDamage() => false;
}
