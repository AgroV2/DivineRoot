using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace DivineRoot.Content.Projectiles.Guidelight
{
    internal static class GuidelightVisuals
    {
        internal static void DrawLine(SpriteBatch batch, Vector2 from, Vector2 to, Color color, float width)
        {
            Vector2 delta = to - from;
            batch.Draw(TextureAssets.MagicPixel.Value, from, new Rectangle(0, 0, 1, 1), color, delta.ToRotation(),
                new Vector2(0f, 0.5f), new Vector2(delta.Length() + 0.35f, width), SpriteEffects.None, 0f);
        }

        internal static void DrawHook(Vector2 point)
        {
            Color cyan = new(133, 239, 233, 0);
            Vector2 top = point - Vector2.UnitY * 4f;
            Vector2 bottom = point + Vector2.UnitY * 4f;
            Vector2 left = point - Vector2.UnitX * 3f;
            Vector2 right = point + Vector2.UnitX * 3f;
            DrawLine(Main.spriteBatch, top, left, cyan, 1.35f);
            DrawLine(Main.spriteBatch, left, bottom, cyan, 1.35f);
            DrawLine(Main.spriteBatch, bottom, right, cyan, 1.35f);
            DrawLine(Main.spriteBatch, right, top, cyan, 1.35f);
        }
    }
}
