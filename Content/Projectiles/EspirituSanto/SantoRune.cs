using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.NPCs.PrimordialDemon;

namespace DivineRoot.Content.Projectiles.EspirituSanto
{
    internal enum SantoRune
    {
        None,
        Death,
        Agony,
        Incineration,
        Severance,
        Echo
    }

    internal static class SantoRunes
    {
        internal const int Count = (int)SantoRune.Echo;
        private const int GlyphSize = 42;
        private const string GlyphPath = "DivineRoot/Content/Projectiles/EspirituSanto/Runes/";

        internal static bool IsBoss(NPC npc) =>
            npc.boss || npc.ModNPC is PrimordialDemon or PrimordialDemonSphere || npc.type is NPCID.WallofFleshEye or NPCID.SkeletronHand or NPCID.PrimeCannon
                or NPCID.PrimeLaser or NPCID.PrimeSaw or NPCID.PrimeVice or NPCID.GolemFistLeft
                or NPCID.GolemFistRight or NPCID.GolemHead or NPCID.GolemHeadFree
                or NPCID.MoonLordHand or NPCID.MoonLordHead or NPCID.Creeper or NPCID.Probe
            || Root(npc).boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type]
            || NPCID.Sets.ShouldBeCountedAsBoss[Root(npc).type];

        internal static NPC Root(NPC npc) =>
            npc.realLife >= 0 && npc.realLife < Main.maxNPCs && Main.npc[npc.realLife].active
                ? Main.npc[npc.realLife] : npc;

        internal static void DrawGlyph(SantoRune rune, Vector2 worldPosition, float rotation, float scale,
            float opacity)
        {
            if (rune == SantoRune.None)
                return;

            Vector2 position = worldPosition - Main.screenPosition;
            Texture2D glyph = ModContent.Request<Texture2D>(GlyphPath + rune).Value;
            Main.EntitySpriteDraw(glyph, position, null, Color.White * opacity,
                rotation, glyph.Size() * 0.5f, scale, SpriteEffects.None, 0);
        }

        internal static void DrawOrbitalGlyph(SantoRune rune, Vector2 worldPosition, float scale)
        {
            if (rune == SantoRune.None)
                return;

            DrawGlyph(rune, worldPosition, 0f, scale, 0.8f);
            Texture2D outline = ModContent.Request<Texture2D>(GlyphPath + "RuneGlow").Value;
            Rectangle frame = new Rectangle(0, ((int)rune - 1) * GlyphSize, GlyphSize, GlyphSize);
            Main.EntitySpriteDraw(outline, worldPosition - Main.screenPosition, frame, Color.White,
                0f, new Vector2(GlyphSize * 0.5f), scale, SpriteEffects.None, 0);
        }
    }
}
