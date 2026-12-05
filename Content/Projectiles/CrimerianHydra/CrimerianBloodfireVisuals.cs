using System;
using Luminance.Common.Utilities;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.CrimerianHydra
{
    internal sealed class CrimerianBloodfireVisuals : ModSystem
    {
        private const string ShaderName = "DivineRoot.CrimerianBloodfire";
        private const int Width = 104;
        private const int Height = 36;
        private const int PhaseCount = 16;
        private const int WakeSizes = 5;
        internal const float MaxWakeLength = 64f;
        private static readonly Vector2 FireOrigin = new(82f, 18f);
        private static readonly Vector2 QuadSize = new(Width, Height);
        private static readonly Texture2D?[,] proceduralFrames = new Texture2D[PhaseCount, WakeSizes];

        internal static void Draw(Vector2 position, float rotation, float phase, float strength, float size, float wakeLength)
        {
            strength = MathHelper.Clamp(strength, 0f, 1f);
            wakeLength = MathHelper.Clamp(wakeLength, 0f, MaxWakeLength);
            if (strength == 0f)
                return;

            if (!ShaderManager.TryGetShader(ShaderName, out ManagedShader shader))
            {
                Texture2D frame = GetProceduralFrame(phase, wakeLength);
                Main.EntitySpriteDraw(frame, position - Main.screenPosition, null, Color.White * strength,
                    rotation, FireOrigin, size, SpriteEffects.None, 0);
                return;
            }

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 pixelSize = pixel.Size();
            Main.spriteBatch.PrepareForShaders();
            try
            {
                shader.TrySetParameter("Phase", phase);
                shader.TrySetParameter("Strength", strength);
                shader.TrySetParameter("WakeLength", wakeLength);
                shader.Apply();
                Main.EntitySpriteDraw(pixel, position - Main.screenPosition, null, Color.White, rotation,
                    FireOrigin / QuadSize * pixelSize, QuadSize / pixelSize * size, SpriteEffects.None, 0);
            }
            finally
            {
                Main.spriteBatch.ResetToDefault();
            }
        }

        private static Texture2D GetProceduralFrame(float phase, float wakeLength)
        {
            int phaseIndex = (int)MathF.Floor((MathHelper.WrapAngle(phase) + MathHelper.Pi) / MathHelper.TwoPi * PhaseCount) % PhaseCount;
            int wakeIndex = (int)MathF.Round(wakeLength / MaxWakeLength * (WakeSizes - 1));
            if (proceduralFrames[phaseIndex, wakeIndex] is Texture2D existing)
                return existing;

            float sampledPhase = -MathHelper.Pi + phaseIndex * MathHelper.TwoPi / PhaseCount;
            float sampledWake = wakeIndex * MaxWakeLength / (WakeSizes - 1);
            Color[] pixels = new Color[Width * Height];
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                pixels[y * Width + x] = Shade(x + 0.5f - FireOrigin.X, y + 0.5f - FireOrigin.Y, sampledPhase, sampledWake);

            Texture2D frame = new(Main.instance.GraphicsDevice, Width, Height);
            frame.SetData(pixels);
            proceduralFrames[phaseIndex, wakeIndex] = frame;
            return frame;
        }

        private static Color Shade(float x, float y, float phase, float wake)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(phase);
            float flow = MathF.Sin(x * 0.48f - phase * 2f) * MathF.Sin(y * 0.64f + phase);
            float radius = 7.1f + pulse * pulse * 1.4f;
            float bodyDistance = new Vector2(x, y * 1.12f).Length() + flow * 1.4f;
            float body = 1f - Smooth(radius - 1.5f, radius + 0.9f, bodyDistance);
            float heat = (1f - Smooth(0.6f, 8.4f, new Vector2(x - 1.7f, y + 1.2f).Length() + flow)) * (0.86f + flow * 0.14f);
            Vector3 fire = Vector3.Lerp(new Vector3(0.48f, 0.021f, 0.088f), new Vector3(1f, 0.32f, 0.13f), heat);
            fire = Vector3.Lerp(fire, new Vector3(1f, 0.87f, 0.64f), heat * heat);
            float halo = 1f - Smooth(3f, 17f, new Vector2(x, y).Length());
            float rim = Smooth(radius - 3f, radius - 1f, bodyDistance) * (1f - Smooth(radius, radius + 2.5f, bodyDistance));
            float glint = (1f - Smooth(0f, 1.7f, MathF.Abs(y))) * (1f - Smooth(3f, 18f, MathF.Abs(x))) * pulse * pulse;
            Vector3 rgb = fire * body + new Vector3(0.57f, 0.043f, 0.094f) * (halo * halo * (0.68f + pulse * 0.28f))
                + new Vector3(0.95f, 0.14f, 0.091f) * (rim * (0.12f + 0.26f * pulse))
                + new Vector3(1f, 0.54f, 0.27f) * (glint * 0.55f);

            if (x < 0f && -x < wake)
            {
                float behind = -x;
                float fade = 1f - Smooth(0f, wake, behind);
                float bend = MathF.Sin(behind * 0.16f - phase) * (1f + (1f - fade) * 2.4f);
                float spread = 1f + fade * 2.1f;
                float strand = 1f - Smooth(0f, spread, MathF.Abs(y - bend));
                float fringe = 1f - Smooth(0f, spread * 2.8f, MathF.Abs(y - bend * 0.72f));
                float flicker = 0.70f + 0.30f * MathF.Sin(behind * 0.44f + phase * 2f);
                float flare = 0.5f + 0.5f * MathF.Sin(behind * 0.29f - phase * 2.4f);
                float tongueOffset = bend * 0.55f + MathF.Sin(behind * 0.19f - phase * 1.7f) * MathHelper.Lerp(2f, 6.5f, fade);
                float tongue = (1f - Smooth(0.2f, 2.9f, MathF.Abs(y - tongueOffset)))
                    * Smooth(6f, 13f, behind) * flare * flare;
                Vector3 strandColor = Vector3.Lerp(new Vector3(0.95f, 0.12f, 0.15f), new Vector3(1f, 0.47f, 0.19f), fade * fade);
                rgb += (strandColor * (strand * flicker * 0.71f) +
                    new Vector3(0.60f, 0.032f, 0.105f) * (fringe * fringe * 0.45f) +
                    new Vector3(1f, 0.19f, 0.067f) * (tongue * 0.77f)) * (fade * (1f - body));
            }

            return new Color(Math.Min(1f, rgb.X), Math.Min(1f, rgb.Y), Math.Min(1f, rgb.Z), body * 0.88f);
        }

        private static float Smooth(float start, float end, float value)
        {
            float t = MathHelper.Clamp((value - start) / (end - start), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        public override void Unload()
        {
            Main.QueueMainThreadAction(() =>
            {
                foreach (Texture2D? frame in proceduralFrames)
                    frame?.Dispose();
                Array.Clear(proceduralFrames, 0, proceduralFrames.Length);
            });
        }
    }
}
