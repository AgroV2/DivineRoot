using Luminance.Common.Utilities;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BloodyStaggers
{
    internal static class StaggersEffects
    {
        private static int reportedStyles;
        private const string AtlasPath = "DivineRoot/Content/Projectiles/BloodyStaggers/StaggersEffectsAtlas";
        private const int FrameSize = 128;
        private const int FrameCount = 10;
        private const int FramePadding = 8;
        private const int FrameStride = FrameSize + FramePadding * 2;
        internal enum Style { Dash, Slam, Pierce, Mark }

        internal static void Draw(SpriteBatch batch, Style style, Vector2 center, Vector2 size, float angle,
            float progress, float strength, bool pale)
        {
            strength *= style switch
            {
                Style.Dash => 0.53f,
                Style.Slam => 0.57f,
                Style.Pierce => 0.64f,
                _ => 0.86f,
            };
            if (strength <= 0f)
                return;

            SpriteEffects flip = style == Style.Slam && progress < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
            progress = System.MathF.Abs(progress);
            string shaderName = style switch
            {
                Style.Dash => "DivineRoot.StaggersDashWake",
                Style.Slam => "DivineRoot.StaggersSlamArc",
                Style.Pierce => "DivineRoot.StaggersPiercingTip",
                Style.Mark => "DivineRoot.StaggersTargetSigil",
                _ => throw new System.ArgumentOutOfRangeException(nameof(style)),
            };
            bool hasShader = ShaderManager.TryGetShader(shaderName, out ManagedShader shader);
            int flag = 1 << (int)style;
            if ((reportedStyles & flag) == 0)
            {
                reportedStyles |= flag;
                ModContent.GetInstance<StaggersHoldout>().Mod.Logger.Info(hasShader
                    ? $"Bloody Staggers: using compiled {shaderName}."
                    : $"Bloody Staggers: compiled {shaderName} unavailable; using its fallback atlas row.");
            }

            if (!hasShader)
            {
                DrawFallback(batch, style, center, size, angle, progress, strength, pale, flip);
                return;
            }

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 pixelSize = pixel.Size();
            batch.PrepareForShaders();
            try
            {
                if (style != Style.Dash)
                    shader.TrySetParameter("Progress", progress);
                if (style != Style.Pierce)
                    shader.TrySetParameter("Time", Main.GlobalTimeWrappedHourly);
                shader.TrySetParameter("Strength", strength);
                shader.TrySetParameter("Accent", pale ? new Vector3(0.26f, 0.30f, 0.48f) : new Vector3(0.72f, 0.043f, 0.14f));
                shader.TrySetParameter("Highlight", pale ? new Vector3(0.81f, 0.68f, 0.58f) : new Vector3(0.96f, 0.29f, 0.26f));
                shader.Apply();
                batch.Draw(pixel, center, null, Color.White, angle, pixelSize * 0.5f, size / pixelSize, flip, 0f);
            }
            finally
            {
                batch.ResetToDefault();
            }
        }

        private static void DrawFallback(SpriteBatch batch, Style style, Vector2 center, Vector2 size, float angle,
            float progress, float strength, bool pale, SpriteEffects flip)
        {
            Texture2D atlas = ModContent.Request<Texture2D>(AtlasPath).Value;
            int row = style == Style.Mark ? 4 : style == Style.Pierce && pale ? 3 : (int)style;
            float position = style switch
            {
                Style.Slam => progress / 1.45f,
                Style.Pierce => progress,
                _ => Main.GlobalTimeWrappedHourly % 1f,
            };
            int frame = (int)System.MathF.Round(MathHelper.Clamp(position, 0f, 1f) * (FrameCount - 1));
            Rectangle frameRect = new(frame * FrameStride + FramePadding, row * FrameStride + FramePadding,
                FrameSize, FrameSize);
            batch.Draw(atlas, center, frameRect, new Color(255, 255, 255, 0) * strength, angle, new Vector2(FrameSize * 0.5f),
                size / FrameSize, flip, 0f);
        }
    }
}
