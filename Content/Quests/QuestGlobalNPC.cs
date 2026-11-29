using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Quests
{
    public class QuestGlobalNPC : GlobalNPC
    {
        private static readonly Condition MeteorShotCondition = new(
            "Mods.DivineRoot.Quests.Condition.MeteorShot",
            () => Main.LocalPlayer.GetModPlayer<QuestPlayer>().HasCompleted(QuestRegistry.ArmsBloodMoon.Id));

        private static readonly Condition BeenadeCondition = new(
            "Mods.DivineRoot.Quests.Condition.Beenade",
            () => Main.LocalPlayer.GetModPlayer<QuestPlayer>().HasCompleted(QuestRegistry.ArmsQueenBee.Id));

        public override bool PreChatButtonClicked(NPC npc, bool firstButton)
        {
            return !QuestUI.HasPendingFor(npc);
        }

        public override void OnSpawn(NPC npc, IEntitySource source)
        {
            if (Main.dedServ || Main.LocalPlayer == null)
            {
                return;
            }

            QuestPlayer questPlayer = Main.LocalPlayer.GetModPlayer<QuestPlayer>();

            
            
            
            foreach (QuestDefinition quest in QuestRegistry.All)
            {
                if (!quest.MatchesAttemptSpawn(npc.type))
                {
                    continue;
                }

                bool hadStaleFlags = questPlayer.ResetAttempt(quest);
                if (questPlayer.IsActive(quest))
                {
                    Log($"attempt reset for '{quest.Id}' (npc type {npc.type}): " + (hadStaleFlags ? "stale flags cleared" : "fresh attempt"));
                }
            }
        }

        public override void OnKill(NPC npc)
        {
            if (Main.dedServ || Main.LocalPlayer == null)
            {
                return;
            }

            if (npc.townNPC || npc.friendly || npc.lifeMax <= 5 || npc.type == NPCID.TargetDummy)
            {
                return;
            }

            QuestPlayer questPlayer = Main.LocalPlayer.GetModPlayer<QuestPlayer>();

            
            
            
            if (npc.type == NPCID.KingSlime && questPlayer.IsActive(QuestRegistry.GuideKingSlime))
            {
                questPlayer.AddProgress(QuestRegistry.GuideKingSlime.Id, 1);
            }

            if (npc.type == NPCID.QueenBee)
            {
                if (!questPlayer.IsActive(QuestRegistry.ArmsQueenBee))
                {
                    Log("queen bee killed but ArmsQueenBee quest is not active");
                }
                else if (questPlayer.HasFlag(QuestPlayer.QueenBeeHitFlag))
                {
                    Log("queen bee killed but player took damage during the fight");
                }
                else
                {
                    questPlayer.SetFlag(QuestPlayer.QueenBeeKillFlag);
                    Log("queen bee killed without damage: kill flag set");
                }

                return;
            }

            
            int killerIndex = npc.lastInteraction;
            if (killerIndex < 0 || killerIndex >= Main.maxPlayers)
            {
                return;
            }

            Player? killer = Main.player[killerIndex];
            if (killer == null || !killer.active || killer.whoAmI != Main.myPlayer)
            {
                return;
            }

            if (questPlayer.IsActive(QuestRegistry.GuideKills))
            {
                questPlayer.AddProgress(QuestRegistry.GuideKills.Id, 1);
            }
        }

        private static void Log(string message)
        {
            DivineRoot.Mod?.Logger.Debug($"[QuestUI] {message}");
        }

        public override void ModifyShop(NPCShop shop)
        {
            if (shop.NpcType != NPCID.ArmsDealer)
            {
                return;
            }

            shop.Add(ItemID.MeteorShot, MeteorShotCondition);
            shop.Add(ItemID.Beenade, BeenadeCondition);
        }

        public override void ModifyActiveShop(NPC npc, string shopName, Item[] items)
        {
            if (npc.type != NPCID.ArmsDealer)
            {
                return;
            }

            QuestPlayer questPlayer = Main.LocalPlayer.GetModPlayer<QuestPlayer>();
            if (questPlayer.TemporaryDiscountTicks <= 0 && !questPlayer.PermanentDiscount)
            {
                return;
            }

            float multiplier = questPlayer.TemporaryDiscountTicks > 0 ? 0.5f : 0.8f;

            foreach (Item item in items)
            {
                if (item == null || item.IsAir || item.value <= 0 || item.shopSpecialCurrency != -1)
                {
                    continue;
                }

                int basePrice = item.shopCustomPrice ?? item.value;
                item.shopCustomPrice = System.Math.Max(1, (int)(basePrice * multiplier));
            }
        }
    }
}