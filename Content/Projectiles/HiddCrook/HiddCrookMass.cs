using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.HiddCrook
{
    internal sealed class HiddCrookMass : ModSystem
    {
        private static readonly Dictionary<int, float> PoseAreas = new();
        internal const float Gravity = 0.34f;

        public override void Unload() => PoseAreas.Clear();

        internal static float Get(NPC npc)
        {
            float hitbox = npc.width * npc.height;
            float neutralArea = npc.ModNPC is { Mod.Name: "DivineRoot" } modNpc ? modNpc.Name switch
            {
                "HarpyNoShots" => 2100f,
                "PrimordialDemon" => 3960f,
                "PrimordialDemonSphere" => 781f,
                _ => 0f
            } : 0f;

            if (neutralArea <= 0f && Main.netMode == NetmodeID.SinglePlayer)
                neutralArea = MeasureNeutralPose(npc);
            float body = neutralArea > 0f ? neutralArea * npc.scale * npc.scale : hitbox * 0.75f;
            return FromAreas(body, hitbox);
        }

        private static float MeasureNeutralPose(NPC npc)
        {
            if (PoseAreas.TryGetValue(npc.type, out float area))
                return area;

            var asset = TextureAssets.Npc[npc.type];
            if (asset == null || !asset.IsLoaded)
                return 0f;

            Texture2D texture = asset.Value;
            int height = texture.Height / Math.Max(1, Main.npcFrameCount[npc.type]);
            if (height <= 0 || texture.Width * (long)height > 262144)
                return 0f;

            Color[] pixels = new Color[texture.Width * height];
            try
            {
                texture.GetData(0, new Rectangle(0, 0, texture.Width, height), pixels, 0, pixels.Length);
            }
            catch (InvalidOperationException)
            {
                PoseAreas[npc.type] = 0f;
                return 0f;
            }
            float total = 0f;
            foreach (Color pixel in pixels)
                if (pixel.A >= 96)
                    total += pixel.A / 255f;

            PoseAreas[npc.type] = total;
            return total;
        }

        internal static float FromAreas(float body, float hitbox) =>
            MathHelper.Clamp(MathF.Sqrt((0.7f * body + 0.3f * hitbox) / 600f), 0.45f, 4.5f);

        internal static float SpinProgress(float fraction, float mass) =>
            MathF.Pow(MathHelper.Clamp(fraction, 0f, 1f), MathHelper.Clamp(0.92f + (mass - 1f) * 0.29f, 0.72f, 1.9f));

        internal static float MaxRange(float mass) => MathHelper.Clamp(310f / MathF.Sqrt(mass), 142f, 440f);
        internal static float Speed(float mass) => MathHelper.Clamp(13f + mass * 6f, 15f, 36f);
        internal static float BlastRadius(float mass) => MathHelper.Clamp(32f + 26f * MathF.Sqrt(mass), 48f, 88f);

        internal static float BlastFalloff(float distance, float radius)
        {
            float edge = MathHelper.Clamp(distance / radius, 0f, 1f);
            return 1f - 0.45f * edge;
        }

        internal static float MomentumScale(float mass, float impactSpeed)
        {
            float momentum = mass * impactSpeed / 19f;
            return MathHelper.Clamp(0.65f + 0.53f * MathF.Pow(momentum, 0.67f), 0.8f, 2.8f);
        }

        internal static float ImpactScale(float mass, float impactSpeed, int maxHealth)
        {
            float healthBonus = MathHelper.Clamp(MathF.Log2(MathF.Max(1f, maxHealth / 60f)) * 0.08f, 0f, 0.30f);
            return MomentumScale(mass, impactSpeed) * (1f + healthBonus);
        }

        internal static Vector2 Launch(Vector2 center, Vector2 cursor, float mass, out int ticks)
        {
            Vector2 delta = cursor - center;
            float distance = delta.Length();
            float range = MaxRange(mass);
            if (distance > range)
            {
                delta *= range / distance;
                distance = range;
            }

            ticks = Math.Clamp((int)MathF.Ceiling(distance / Speed(mass)), 4, 32);
            return delta / ticks - Vector2.UnitY * (Gravity * (ticks - 1) * 0.5f);
        }
    }
}
