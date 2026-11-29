using System;

namespace DivineRoot.Content.Quests
{
    public enum QuestLine
    {
        Guide,
        ArmsDealer
    }

    public sealed class QuestDefinition
    {
        public string Id { get; }
        public QuestLine Line { get; }
        public int Required { get; }

        /// <summary>
        /// Типы NPC, чей спавн начинает новую попытку челленджа (например, босс).
        /// </summary>
        public int[] AttemptSpawnNpcTypes { get; }

        /// <summary>
        /// Флаги попытки: сбрасываются при принятии квеста, спавне триггера и сдаче.
        /// </summary>
        public string[] AttemptFlags { get; }

        public QuestDefinition(string id, QuestLine line, int required, int[]? attemptSpawnNpcTypes = null, string[]? attemptFlags = null)
        {
            Id = id;
            Line = line;
            Required = required;
            AttemptSpawnNpcTypes = attemptSpawnNpcTypes ?? Array.Empty<int>();
            AttemptFlags = attemptFlags ?? Array.Empty<string>();
        }

        public bool MatchesAttemptSpawn(int npcType)
        {
            foreach (int type in AttemptSpawnNpcTypes)
            {
                if (type == npcType)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
