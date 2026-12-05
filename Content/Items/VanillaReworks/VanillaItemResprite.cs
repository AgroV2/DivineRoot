using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.VanillaReworks
{
    public abstract class VanillaItemResprite : GlobalItem
    {
        protected abstract string RespritePath { get; }

        public sealed override bool PreDrawInInventory(Item item, SpriteBatch spriteBatch, Vector2 position,
            Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            Texture2D art = ModContent.Request<Texture2D>(RespritePath).Value;
            float fittedScale = scale * Math.Max(frame.Width, frame.Height) / Math.Max(art.Width, art.Height);
            Vector2 center = position + (frame.Size() * 0.5f - origin) * scale;
            spriteBatch.Draw(art, center, null, drawColor, 0f, art.Size() * 0.5f, fittedScale, SpriteEffects.None, 0f);
            return false;
        }

        public sealed override bool PreDrawInWorld(Item item, SpriteBatch spriteBatch, Color lightColor, Color alphaColor,
            ref float rotation, ref float scale, int whoAmI)
        {
            Texture2D art = ModContent.Request<Texture2D>(RespritePath).Value;
            Vector2 floor = new(item.Center.X, item.Bottom.Y);
            spriteBatch.Draw(art, floor - Main.screenPosition, null, item.GetAlpha(lightColor), rotation,
                new Vector2(art.Width * 0.5f, art.Height), scale, SpriteEffects.None, 0f);
            return false;
        }
    }
}
