using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Ceremoniality
{
    public sealed class CeremonialityCockingArmLayer : PlayerDrawLayer
    {
        private const int CompositeGlowFrameOffset = 224;

        public override Position GetDefaultPosition() => PlayerDrawLayers.AfterLastVanillaLayer;

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            int held = drawInfo.drawPlayer.heldProj;
            if (held < 0 || held >= Main.maxProjectiles)
                return;

            Projectile projectile = Main.projectile[held];
            if (!projectile.active || projectile.owner != drawInfo.drawPlayer.whoAmI ||
                projectile.ModProjectile is not CeremonialityHoldout holdout)
                return;

            float reachScale = holdout.BackArmDrawScale;
            if (reachScale <= 1f)
                return;

            Rectangle armFrame = drawInfo.compBackArmFrame;
            Rectangle glowFrame = armFrame;
            glowFrame.Y += CompositeGlowFrameOffset;
            var sprites = drawInfo.DrawDataCache;
            for (int i = 0; i < sprites.Count; i++)
            {
                DrawData sprite = sprites[i];
                if (sprite.useDestinationRectangle || (sprite.sourceRect != armFrame && sprite.sourceRect != glowFrame))
                    continue;

                sprite.scale.Y *= reachScale;
                sprites[i] = sprite;
            }
        }
    }
}
