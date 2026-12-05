using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Projectiles.Common;

namespace DivineRoot.Content.Projectiles
{
    [Autoload(false)]
    public sealed class ExampleHoldout : RangerHoldout
    {
        protected override int WeaponItemType => ItemID.Musket;
        protected override Vector2 GripOrigin => new Vector2(12f, 10f);
        public override string Texture => $"Terraria/Images/Item_{ItemID.Musket}";

        protected override void UpdateHoldout()
        {
            if (!HasInputAuthority || !CanReadInput || !Owner.controlUseItem || RecoilOffset > 0.5f)
                return;

            if (!Owner.PickAmmo(Owner.HeldItem, out int type, out float speed, out int damage, out float knockback, out _))
                return;

            Projectile.NewProjectile(Projectile.GetSource_FromThis(), WeaponPoint(new Vector2(34f, 8f)),
                Aim * speed, type, damage, knockback, Owner.whoAmI);
            KickBack(5f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawWeapon(TextureAssets.Item[ItemID.Musket].Value, null, lightColor);
            return false;
        }
    }
}
