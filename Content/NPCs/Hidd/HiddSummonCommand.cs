using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace DivineRoot.Content.NPCs.Hidd
{
    public sealed class HiddSummonCommand : ModCommand
    {
        public override string Command => "hidd";
        public override CommandType Type => CommandType.Chat;

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            int type = ModContent.NPCType<Hidd>();
            if (Main.netMode != NetmodeID.SinglePlayer)
            {
                caller.Reply(Language.GetTextValue("Mods.DivineRoot.NPCs.Hidd.SinglePlayerOnly"));
                return;
            }

            Player player = caller.Player;
            if (player.dead || NPC.AnyNPCs(type))
                return;

            Vector2 offset = new Vector2(player.direction * 256f, 0f);
            if (Hidd.findground(player.Bottom + offset, Hidd.Width, Hidd.Height, 6, 12, 48, out Vector2 bottom) ||
                Hidd.findground(player.Bottom - offset, Hidd.Width, Hidd.Height, 6, 12, 48, out bottom))
                NPC.NewNPC(new EntitySource_BossSpawn(player), (int)bottom.X, (int)bottom.Y, type);
            else
                caller.Reply(Language.GetTextValue("Mods.DivineRoot.NPCs.Hidd.NoArena"));
        }
    }
}
