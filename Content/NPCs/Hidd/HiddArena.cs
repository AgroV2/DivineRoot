using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.NPCs.Hidd
{
    public sealed partial class Hidd
    {
        private bool findclearing(Vector2 focus, out Vector2 bottom)
        {
            if (findground(focus, NPC.width, NPC.height, 15, 20, TrueMeleeClearance, out bottom))
                return true;

            for (int offset = 32; offset <= 320; offset += 32)
            {
                Vector2 horizontal = new Vector2(offset, 0f);
                if (findground(focus + horizontal, NPC.width, NPC.height, 15, 20, TrueMeleeClearance, out bottom) ||
                    findground(focus - horizontal, NPC.width, NPC.height, 15, 20, TrueMeleeClearance, out bottom))
                    return true;
            }

            return false;
        }

        private static bool hasmeleeopening(Vector2 bottom, int width, int height, int clearance)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side < 0 ? bottom.X - width * 0.5f - clearance : bottom.X + width * 0.5f;
                Vector2 top = new Vector2(x, bottom.Y - height + 1f);
                Vector2 feet = new Vector2(x + (clearance - 20f) * 0.5f, bottom.Y - 44f);
                if (!Collision.SolidCollision(top, clearance, height - 3) &&
                    Collision.TileCollision(feet, new Vector2(0f, 20f), 20, 42).Y < 20f)
                    return true;
            }

            return false;
        }

        internal static bool findground(Vector2 focus, int width, int height, int rise, int drop, int clearance, out Vector2 bottom)
        {
            int tilex = (int)(focus.X / 16f);
            int tiley = (int)(focus.Y / 16f);
            for (int distance = 0; distance <= Math.Max(rise, drop); distance++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (side < 0 && (distance == 0 || distance > rise) || side > 0 && distance > drop)
                        continue;

                    int row = tiley + distance * side;
                    if (!WorldGen.InWorld(tilex, row, 15))
                        continue;

                    Vector2 top = new Vector2(focus.X - width * 0.5f, row * 16f - height - 1f);
                    if (Collision.SolidCollision(top, width, height))
                        continue;

                    float fall = Collision.TileCollision(top, new Vector2(0f, 17f), width, height).Y;
                    if (fall >= 17f)
                        continue;

                    Vector2 candidate = new Vector2(focus.X, top.Y + fall + height);
                    if (clearance > 0 && !hasmeleeopening(candidate, width, height, clearance))
                        continue;

                    bottom = candidate;
                    return true;
                }
            }

            bottom = default;
            return false;
        }

        internal static Hidd? owner(float index)
        {
            int slot = (int)index;
            return slot >= 0 && slot < Main.maxNPCs && Main.npc[slot].active ? Main.npc[slot].ModNPC as Hidd : null;
        }

        internal bool insidemeleespace(Rectangle target)
        {
            Vector2 closest = Vector2.Clamp(NPC.Center, target.TopLeft(), target.BottomRight());
            return ProtectingMelee && Vector2.DistanceSquared(closest, NPC.Center) <= SafeRadius * SafeRadius;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Splitting && Timer < 143)
                return false;

            Vector2 bottom = NPC.Bottom + Vector2.UnitY * NPC.gfxOffY;
            if (Current == Move.Wisps || Current == Move.RamAim || Splitting && Timer < 167)
            {
                Vector2 antlers = bottom + new Vector2(34f * NPC.spriteDirection, -137f);
                HiddVisuals.glow(antlers - screenPos, 18f, new Color(92, 218, 194) * 0.35f);
                Lighting.AddLight(antlers, 0.23f, 0.62f, 0.50f);
            }

            HiddVisuals.deer(bottom - screenPos, NPC.spriteDirection, drawColor);

            if (Current is Move.Ram or Move.Dive or Move.Split or Move.Wisps)
            {
                Vector2 mist = bottom - new Vector2(NPC.spriteDirection * 41f, 16f);
                HiddVisuals.mist(mist - screenPos, Timer, NPC.spriteDirection, Color.White * 0.65f, 2.2f);
            }

            return false;
        }
    }

    internal static class HiddVisuals
    {
        private static readonly Color mistcolor = new(135, 245, 208);

        internal static void warncharge(Vector2 center)
        {
            for (int offset = -512; offset <= 512; offset += 32)
            {
                Vector2 position = center + new Vector2(offset, 0f);
                Dust.NewDustPerfect(position, DustID.GrassBlades, Vector2.Zero, 130, mistcolor, 0.9f).noGravity = true;
            }
        }

        internal static void deer(Vector2 bottom, int direction, Color color)
        {
            Texture2D texture = TextureAssets.Npc[ModContent.NPCType<Hidd>()].Value;
            Main.EntitySpriteDraw(texture, bottom, null, color, 0f, new Vector2(texture.Width * 0.5f, texture.Height),
                1f, direction > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        }

        internal static void mist(Vector2 position, int timer, int direction, Color color, float scale)
        {
            int frame = timer / 5 % 5 + 1;
            Texture2D texture = ModContent.Request<Texture2D>($"DivineRoot/Content/NPCs/Hidd/HiddMist{frame}",
                AssetRequestMode.ImmediateLoad).Value;
            Main.EntitySpriteDraw(texture, position, null, color, 0f, texture.Size() * 0.5f, scale,
                direction > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        }

        internal static void glow(Vector2 center, float radius, Color color)
        {
            for (int i = 0; i < 3; i++)
                ring(center, radius * (1f - i * 0.28f), 3f, color * (1f + i * 0.3f));
        }

        internal static void burst(Vector2 center, float radius, float progress, bool exploding)
        {
            Color color = mistcolor * (exploding ? 0.92f : MathHelper.Lerp(0.28f, 0.75f, progress));
            ring(center, radius, exploding ? 4f : 2f, color);
            if (exploding)
                ring(center, radius * MathHelper.Lerp(0.25f, 0.92f, progress), 3f, color * 0.75f);
            else
                glow(center, 5f + progress * 7f, color);
        }

        private static void ring(Vector2 center, float radius, float thickness, Color color)
        {
            const int segments = 28;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 start = center + new Vector2(radius, 0f);
            for (int i = 1; i <= segments; i++)
            {
                Vector2 end = center + (MathHelper.TwoPi * i / segments).ToRotationVector2() * radius;
                Vector2 line = end - start;
                Main.EntitySpriteDraw(pixel, start, new Rectangle(0, 0, 1, 1), color, line.ToRotation(),
                    new Vector2(0f, 0.5f), new Vector2(line.Length() + 0.8f, thickness), SpriteEffects.None);
                start = end;
            }
        }
    }
}
