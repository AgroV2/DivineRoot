using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.NPCs.Hidd
{
    public sealed class HiddSprout : ModNPC
    {
        internal const int Width = 54;
        internal const int Height = 138;

        public override void SetDefaults()
        {
            NPC.width = Width;
            NPC.height = Height;
            NPC.lifeMax = 230;
            NPC.defense = 6;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.npcSlots = 0f;
            NPC.noGravity = true;
            NPC.HitSound = SoundID.NPCHit7;
            NPC.DeathSound = SoundID.NPCDeath1;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override void AI()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient &&
                (Hidd.owner(NPC.ai[0]) is not Hidd hidd || hidd.NPC.timeLeft <= 30))
            {
                NPC.active = false;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
                return;
            }

            NPC.velocity = Vector2.Zero;
            Lighting.AddLight(NPC.Center, 0.11f, 0.28f, 0.21f);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[Type].Value;
            Main.EntitySpriteDraw(texture, NPC.Bottom - screenPos, null, drawColor, 0f,
                new Vector2(texture.Width * 0.5f, texture.Height), 1f, SpriteEffects.None);
            return false;
        }
    }
}
