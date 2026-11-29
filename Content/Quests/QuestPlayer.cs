using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DivineRoot.Content.Quests
{
    public class QuestPlayer : ModPlayer
    {
        public const string QueenBeeHitFlag = "ArmsQueenBee_TookDamage";
        public const string QueenBeeKillFlag = "ArmsQueenBee_Killed";
        public const string BloodMoonSurvivedFlag = "ArmsBloodMoon_Survived";
        public const string EclipseHitFlag = "ArmsEclipse_TookDamage";
        public const string EclipseSurvivedFlag = "ArmsEclipse_Survived";

        private static readonly HashSet<int> WoodTypes = new() {
            ItemID.Wood,
            ItemID.BorealWood,
            ItemID.PalmWood,
            ItemID.Ebonwood,
            ItemID.Shadewood,
            ItemID.Pearlwood,
            ItemID.RichMahogany,
            ItemID.AshWood,
            ItemID.SpookyWood,
            ItemID.DynastyWood
        };

        private readonly Dictionary<QuestLine, string> active = new();
        private readonly HashSet<string> completed = new();
        private readonly Dictionary<string, int> progress = new();
        private readonly HashSet<string> flags = new();

        private bool wasBloodMoon;
        private bool wasEclipse;
        private bool bloodMoonDied;
        private bool eclipseTookDamage;

        public int TemporaryDiscountTicks { get; set; }
        public bool PermanentDiscount { get; set; }
        public bool AmmoConservation { get; set; }

        public int CompletedCount => completed.Count;

        public bool HasCompleted(string questId)
        {
            return completed.Contains(questId);
        }

        public int GetProgress(string questId)
        {
            return progress.TryGetValue(questId, out int value) ? value : 0;
        }

        public bool HasFlag(string flag)
        {
            return flags.Contains(flag);
        }

        public void SetFlag(string flag)
        {
            flags.Add(flag);
        }

        public bool IsActive(QuestDefinition quest)
        {
            return active.TryGetValue(quest.Line, out string activeId) && activeId == quest.Id;
        }

        public QuestDefinition? GetActiveDefinition(QuestLine line)
        {
            return active.TryGetValue(line, out string questId) ? QuestRegistry.Find(questId) : null;
        }

        public void AcceptQuest(QuestDefinition quest)
        {
            active[quest.Line] = quest.Id;
            progress[quest.Id] = 0;
            completed.Remove(quest.Id);

            ResetAttempt(quest);

            if (quest.Id == QuestRegistry.ArmsBloodMoon.Id)
            {
                bloodMoonDied = false;
            }
            else if (quest.Id == QuestRegistry.ArmsEclipse.Id)
            {
                eclipseTookDamage = false;
            }
        }

        /// <summary>
        /// Начинает новую попытку челленджа: флаги предыдущих попыток
        /// (урон, недособранный прогресс и т.п.) больше не учитываются.
        /// Возвращает true, если сброшены «грязные» флаги прошлой попытки.
        /// </summary>
        public bool ResetAttempt(QuestDefinition quest)
        {
            bool hadFlags = false;
            foreach (string flag in quest.AttemptFlags)
            {
                hadFlags |= flags.Remove(flag);
            }

            return hadFlags;
        }

        public bool IsComplete(QuestDefinition quest)
        {
            if (quest.Id == QuestRegistry.GuideWood.Id)
            {
                return CountWood() >= quest.Required;
            }

            if (quest.Id == QuestRegistry.GuideHellstone.Id)
            {
                return CountItem(ItemID.HellstoneBar) >= quest.Required;
            }

            if (quest.Id == QuestRegistry.GuideKingSlime.Id)
            {
                return GetProgress(quest.Id) >= quest.Required;
            }

            if (quest.Id == QuestRegistry.ArmsBloodMoon.Id)
            {
                return flags.Contains(BloodMoonSurvivedFlag);
            }

            if (quest.Id == QuestRegistry.ArmsQueenBee.Id)
            {
                return flags.Contains(QueenBeeKillFlag);
            }

            if (quest.Id == QuestRegistry.ArmsEclipse.Id)
            {
                return GetProgress(quest.Id) >= quest.Required && flags.Contains(EclipseSurvivedFlag);
            }

            return GetProgress(quest.Id) >= quest.Required;
        }

        public void CompleteQuest(QuestDefinition quest)
        {
            if (!IsComplete(quest) || completed.Contains(quest.Id))
            {
                return;
            }

            completed.Add(quest.Id);
            active.Remove(quest.Line);
            progress.Remove(quest.Id);
            ResetAttempt(quest);

            switch (quest.Id)
            {
                case "GuideWood":
                    TakeItems(WoodTypes, quest.Required);
                    GiveItem(ItemID.SilverCoin, 20);
                    break;
                case "GuideKills":
                    GiveItem(ItemID.LesserHealingPotion, 20);
                    break;
                case "GuideKingSlime":
                    GiveItem(ItemID.GoldCoin, 20);
                    break;
                case "GuideUnderworld":
                    GiveItem(ItemID.ObsidianSkinPotion, 5);
                    break;
                case "GuideHellstone":
                    TakeItems(new int[] { ItemID.HellstoneBar }, quest.Required);
                    GiveItem(ItemID.GoldCoin, 10);
                    break;
                case "ArmsDamage":
                    PermanentDiscount = true;
                    TemporaryDiscountTicks = 86400;
                    break;
                case "ArmsEclipse":
                    AmmoConservation = true;
                    break;
            }
        }

        public void AddProgress(string questId, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            QuestDefinition? quest = QuestRegistry.Find(questId);
            if (quest == null)
            {
                return;
            }

            int current = GetProgress(questId);
            progress[questId] = Math.Min(quest.Required, current + amount);
        }

        public override void ResetEffects()
        {
            if (AmmoConservation)
            {
                Player.ammoCost80 = true;
            }
        }

        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer || Main.dedServ)
            {
                return;
            }

            UpdateUnderworldQuest();
            UpdateBloodMoonQuest();
            UpdateEclipseQuest();

            if (TemporaryDiscountTicks > 0)
            {
                TemporaryDiscountTicks--;
            }
        }

        public override void OnHurt(Player.HurtInfo info)
        {
            if (Player.whoAmI != Main.myPlayer || Main.dedServ)
            {
                return;
            }

            if (IsActive(QuestRegistry.ArmsQueenBee) && NPC.AnyNPCs(NPCID.QueenBee))
            {
                if (flags.Add(QueenBeeHitFlag))
                {
                    DivineRoot.Mod?.Logger.Debug($"[QuestUI] queen bee fight: damage taken ({info.SourceDamage}), hit flag set");
                }
            }

            if (IsActive(QuestRegistry.ArmsEclipse) && Main.eclipse)
            {
                flags.Add(EclipseHitFlag);
                eclipseTookDamage = true;
            }

            if (IsActive(QuestRegistry.ArmsBloodMoon) && Main.bloodMoon && info.Damage >= Player.statLife)
            {
                bloodMoonDied = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Player.whoAmI != Main.myPlayer || Main.dedServ || damageDone <= 0)
            {
                return;
            }

            if (target.townNPC || target.friendly || target.type == NPCID.TargetDummy)
            {
                return;
            }

            if (IsActive(QuestRegistry.ArmsDamage))
            {
                AddProgress(QuestRegistry.ArmsDamage.Id, damageDone);
            }

            if (Main.eclipse && IsActive(QuestRegistry.ArmsEclipse))
            {
                AddProgress(QuestRegistry.ArmsEclipse.Id, damageDone);
            }
        }

        public int CountWood()
        {
            int count = 0;
            foreach (Item item in Player.inventory)
            {
                if (item != null && !item.IsAir && WoodTypes.Contains(item.type))
                {
                    count += item.stack;
                }
            }

            return count;
        }

        public int CountItem(int itemType)
        {
            int count = 0;
            foreach (Item item in Player.inventory)
            {
                if (item != null && !item.IsAir && item.type == itemType)
                {
                    count += item.stack;
                }
            }

            return count;
        }

        private void TakeItems(IEnumerable<int> itemTypes, int total)
        {
            HashSet<int> types = new(itemTypes);
            int remaining = total;
            for (int i = 0; i < Player.inventory.Length && remaining > 0; i++)
            {
                Item item = Player.inventory[i];
                if (item == null || item.IsAir || !types.Contains(item.type))
                {
                    continue;
                }

                int take = Math.Min(remaining, item.stack);
                item.stack -= take;
                remaining -= take;
                if (item.stack <= 0)
                {
                    Player.inventory[i] = new Item();
                }
            }
        }

        public string GetOfferText(QuestDefinition quest)
        {
            return $"{GetTitle(quest)}\n\n{GetDescription(quest)}\n\n{GetObjectiveText(quest)}\n\n{GetLabel("Reward")}: {GetRewardText(quest)}";
        }

        public string GetProgressText(QuestDefinition quest)
        {
            string status = IsComplete(quest) ? GetLabel("ReadyToTurnIn") : GetLabel("InProgress");
            return $"{GetTitle(quest)}\n\n{GetObjectiveText(quest)}\n\n{status}";
        }

        public string GetTurnInText(QuestDefinition quest)
        {
            return $"{GetTitle(quest)}\n\n{GetObjectiveText(quest)}\n\n{GetLabel("ReadyToTurnIn")}";
        }

        public string GetAcceptedText(QuestDefinition quest)
        {
            return $"{GetTitle(quest)}\n\n{GetLabel("Accepted")}\n\n{GetObjectiveText(quest)}";
        }

        public string GetCompletionText(QuestDefinition quest)
        {
            return $"{GetTitle(quest)}\n\n{GetLabel("TurnedIn")}\n\n{GetLabel("Reward")}: {GetRewardText(quest)}";
        }

        public string GetObjectiveText(QuestDefinition quest)
        {
            string objectiveKey = $"Mods.DivineRoot.Quests.{quest.Id}.Objective";

            switch (quest.Id)
            {
                case "GuideWood":
                    return string.Format(Language.GetTextValue(objectiveKey), Math.Min(CountWood(), quest.Required), quest.Required);
                case "GuideKills":
                    return string.Format(Language.GetTextValue(objectiveKey), GetProgress(quest.Id), quest.Required);
                case "GuideUnderworld":
                    return string.Format(Language.GetTextValue(objectiveKey), GetProgress(quest.Id) / 3600, quest.Required / 3600);
                case "GuideHellstone":
                    return string.Format(Language.GetTextValue(objectiveKey), Math.Min(CountItem(ItemID.HellstoneBar), quest.Required), quest.Required);
                case "ArmsDamage":
                    return string.Format(Language.GetTextValue(objectiveKey), GetProgress(quest.Id), quest.Required);
                case "ArmsEclipse":
                {
                    string text = string.Format(Language.GetTextValue(objectiveKey), GetProgress(quest.Id), quest.Required);
                    if (flags.Contains(EclipseHitFlag))
                    {
                        text += "\n" + Language.GetTextValue(objectiveKey + ".Hit");
                    }
                    return text;
                }
                case "ArmsQueenBee":
                {
                    string text = Language.GetTextValue(objectiveKey);
                    if (flags.Contains(QueenBeeHitFlag))
                    {
                        text += "\n" + Language.GetTextValue(objectiveKey + ".Hit");
                    }
                    return text;
                }
                case "ArmsBloodMoon":
                {
                    string text = Language.GetTextValue(objectiveKey);
                    if (flags.Contains(BloodMoonSurvivedFlag))
                    {
                        text += "\n" + Language.GetTextValue(objectiveKey + ".Survived");
                    }
                    else if (bloodMoonDied)
                    {
                        text += "\n" + Language.GetTextValue(objectiveKey + ".Died");
                    }
                    return text;
                }
                default:
                    return Language.GetTextValue(objectiveKey);
            }
        }

        public string GetRewardText(QuestDefinition quest)
        {
            return Language.GetTextValue($"Mods.DivineRoot.Quests.{quest.Id}.Reward");
        }

        private string GetTitle(QuestDefinition quest)
        {
            return Language.GetTextValue($"Mods.DivineRoot.Quests.{quest.Id}.Title");
        }

        private string GetDescription(QuestDefinition quest)
        {
            return Language.GetTextValue($"Mods.DivineRoot.Quests.{quest.Id}.Description");
        }

        private static string GetLabel(string key)
        {
            return Language.GetTextValue($"Mods.DivineRoot.Quests.{key}");
        }

        private void UpdateUnderworldQuest()
        {
            if (IsActive(QuestRegistry.GuideUnderworld) && Player.ZoneUnderworldHeight && !Player.dead)
            {
                AddProgress(QuestRegistry.GuideUnderworld.Id, 1);
            }
        }

        private void UpdateBloodMoonQuest()
        {
            if (Main.bloodMoon != wasBloodMoon)
            {
                if (Main.bloodMoon)
                {
                    flags.Remove(BloodMoonSurvivedFlag);
                    bloodMoonDied = false;
                }
                else if (IsActive(QuestRegistry.ArmsBloodMoon) && !bloodMoonDied && !Player.dead)
                {
                    flags.Add(BloodMoonSurvivedFlag);
                }

                wasBloodMoon = Main.bloodMoon;
            }

            if (Main.bloodMoon && Player.dead && IsActive(QuestRegistry.ArmsBloodMoon))
            {
                bloodMoonDied = true;
            }
        }

        private void UpdateEclipseQuest()
        {
            if (Main.eclipse != wasEclipse)
            {
                if (Main.eclipse)
                {
                    flags.Remove(EclipseHitFlag);
                    flags.Remove(EclipseSurvivedFlag);
                    eclipseTookDamage = false;
                }
                else if (IsActive(QuestRegistry.ArmsEclipse) && !eclipseTookDamage && !Player.dead)
                {
                    flags.Add(EclipseSurvivedFlag);
                }

                wasEclipse = Main.eclipse;
            }

            if (Main.eclipse && Player.dead && IsActive(QuestRegistry.ArmsEclipse))
            {
                flags.Add(EclipseHitFlag);
                eclipseTookDamage = true;
            }
        }

        private void GiveItem(int itemType, int stack)
        {
            Player.QuickSpawnItem(new EntitySource_Gift(Player), itemType, stack);
        }

        public override void SaveData(TagCompound tag)
        {
            List<string> activeEntries = new();
            foreach (KeyValuePair<QuestLine, string> entry in active)
            {
                activeEntries.Add($"{entry.Key}:{entry.Value}");
            }

            List<string> progressEntries = new();
            foreach (KeyValuePair<string, int> entry in progress)
            {
                progressEntries.Add($"{entry.Key}:{entry.Value}");
            }

            tag["active"] = activeEntries;
            tag["completed"] = new List<string>(completed);
            tag["progress"] = progressEntries;
            tag["flags"] = new List<string>(flags);
            tag["tempDiscount"] = TemporaryDiscountTicks;
            tag["permanentDiscount"] = PermanentDiscount;
            tag["ammoConservation"] = AmmoConservation;
        }

        public override void LoadData(TagCompound tag)
        {
            active.Clear();
            completed.Clear();
            progress.Clear();
            flags.Clear();

            if (tag.ContainsKey("active"))
            {
                foreach (string entry in tag.GetList<string>("active"))
                {
                    int split = entry.IndexOf(':');
                    if (split <= 0 || !Enum.TryParse(entry[..split], out QuestLine line))
                    {
                        continue;
                    }

                    active[line] = entry[(split + 1)..];
                }
            }

            if (tag.ContainsKey("completed"))
            {
                foreach (string questId in tag.GetList<string>("completed"))
                {
                    completed.Add(questId);
                }
            }

            if (tag.ContainsKey("progress"))
            {
                foreach (string entry in tag.GetList<string>("progress"))
                {
                    int split = entry.LastIndexOf(':');
                    if (split <= 0 || !int.TryParse(entry[(split + 1)..], out int value))
                    {
                        continue;
                    }

                    progress[entry[..split]] = value;
                }
            }

            if (tag.ContainsKey("flags"))
            {
                foreach (string flag in tag.GetList<string>("flags"))
                {
                    flags.Add(flag);
                }
            }

            TemporaryDiscountTicks = tag.GetInt("tempDiscount");
            PermanentDiscount = tag.GetBool("permanentDiscount");
            AmmoConservation = tag.GetBool("ammoConservation");
        }
    }
}