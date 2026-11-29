using System.Collections.Generic;
using Terraria.ID;

namespace DivineRoot.Content.Quests
{
    public static class QuestRegistry
    {
        public static readonly QuestDefinition GuideWood = new("GuideWood", QuestLine.Guide, 10);
        public static readonly QuestDefinition GuideKills = new("GuideKills", QuestLine.Guide, 10);
        public static readonly QuestDefinition GuideKingSlime = new("GuideKingSlime", QuestLine.Guide, 1);
        public static readonly QuestDefinition GuideUnderworld = new("GuideUnderworld", QuestLine.Guide, 36000);
        public static readonly QuestDefinition GuideHellstone = new("GuideHellstone", QuestLine.Guide, 20);

        public static readonly QuestDefinition ArmsBloodMoon = new(
            "ArmsBloodMoon",
            QuestLine.ArmsDealer,
            1,
            attemptFlags: new[] { QuestPlayer.BloodMoonSurvivedFlag });

        public static readonly QuestDefinition ArmsDamage = new("ArmsDamage", QuestLine.ArmsDealer, 15000);

        public static readonly QuestDefinition ArmsQueenBee = new(
            "ArmsQueenBee",
            QuestLine.ArmsDealer,
            1,
            attemptSpawnNpcTypes: new int[] { NPCID.QueenBee },
            attemptFlags: new[] { QuestPlayer.QueenBeeHitFlag, QuestPlayer.QueenBeeKillFlag });

        public static readonly QuestDefinition ArmsEclipse = new(
            "ArmsEclipse",
            QuestLine.ArmsDealer,
            200000,
            attemptFlags: new[] { QuestPlayer.EclipseHitFlag, QuestPlayer.EclipseSurvivedFlag });

        private static readonly Dictionary<QuestLine, QuestDefinition[]> ByLine = new() {
            [QuestLine.Guide] = [GuideWood, GuideKills, GuideKingSlime, GuideUnderworld, GuideHellstone],
            [QuestLine.ArmsDealer] = [ArmsBloodMoon, ArmsDamage, ArmsQueenBee, ArmsEclipse]
        };

        private static readonly Dictionary<string, QuestDefinition> ById = new() {
            [GuideWood.Id] = GuideWood,
            [GuideKills.Id] = GuideKills,
            [GuideKingSlime.Id] = GuideKingSlime,
            [GuideUnderworld.Id] = GuideUnderworld,
            [GuideHellstone.Id] = GuideHellstone,
            [ArmsBloodMoon.Id] = ArmsBloodMoon,
            [ArmsDamage.Id] = ArmsDamage,
            [ArmsQueenBee.Id] = ArmsQueenBee,
            [ArmsEclipse.Id] = ArmsEclipse
        };

        public static int TotalCount => ById.Count;

        public static IReadOnlyCollection<QuestDefinition> All => ById.Values;

        public static IReadOnlyList<QuestDefinition> ForLine(QuestLine line)
        {
            return ByLine[line];
        }

        public static QuestDefinition? Find(string id)
        {
            return ById.TryGetValue(id, out QuestDefinition? quest) ? quest : null;
        }

        public static QuestDefinition? NextAvailable(QuestLine line, QuestPlayer player)
        {
            foreach (QuestDefinition quest in ForLine(line))
            {
                if (!player.HasCompleted(quest.Id))
                {
                    return quest;
                }
            }

            return null;
        }
    }
}