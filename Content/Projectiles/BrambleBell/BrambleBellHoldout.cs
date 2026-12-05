using DivineRoot.Content.Projectiles.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;
using BrambleBellItem = DivineRoot.Content.Items.Weapons.BrambleBell;

namespace DivineRoot.Content.Projectiles.BrambleBell
{
    public sealed class BrambleBellHoldout : RangerHoldout
    {
        private static readonly Vector2 Muzzle = new(78f, 11f);
        private bool fired;

        public override string Texture => "DivineRoot/Content/Items/Weapons/BrambleBell";
        protected override int WeaponItemType => ModContent.ItemType<BrambleBellItem>();
        protected override Vector2 GripOrigin => new(42f, 19f);

        protected override void UpdateHoldout()
        {
            if (!fired && HasInputAuthority)
            {
                fired = true;
                FirePod();
                KickBack(4f);
            }

            if (Projectile.ai[2]-- <= 0f)
                Projectile.Kill();
        }

        private void FirePod()
        {
            Vector2 muzzle = WeaponPoint(Muzzle);
            if (!Collision.CanHitLine(Projectile.Center, 1, 1, muzzle, 1, 1) ||
                Collision.SolidCollision(muzzle - new Vector2(5f), 10, 10))
                muzzle = Projectile.Center;

            var source = new EntitySource_ItemUse_WithAmmo(Owner, Owner.HeldItem, (int)Projectile.ai[1]);
            Projectile.NewProjectile(source, muzzle, Aim * Projectile.ai[0],
                ModContent.ProjectileType<BramblePod>(), Projectile.damage, Projectile.knockBack, Owner.whoAmI);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawWeapon(TextureAssets.Projectile[Type].Value, null, lightColor);
            return false;
        }
    }
}
