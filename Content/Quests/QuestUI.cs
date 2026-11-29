using System;
using System.Collections.Generic;
using System.Reflection;
using DivineRoot.Content.NPCs.DollGuide;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.UI.Chat;

namespace DivineRoot.Content.Quests
{
    public class QuestUI : ModSystem
    {
        private const string ChatLayerName = "Vanilla: NPC / Sign Dialog";
        private const string InventoryLayerName = "Vanilla: Inventory";
        private const int QuestButtonSize = 50;
        private const float ButtonScale = 2f;

        private static readonly FieldInfo? ChatCacheField = typeof(Main).GetField("_textDisplayCache", BindingFlags.Instance | BindingFlags.NonPublic);
        private static Asset<Texture2D>? _questsButtonTexture;
        private static Asset<Texture2D>? _questsButtonSelectedTexture;
        private static Asset<Texture2D>? _panelBackground;
        private static Asset<Texture2D>? _panelBorder;

        private static int pendingNpc = -1;
        private static string pendingQuestId = "";
        private static bool pendingIsOffer;
        private static bool showQuestList;

        
        private static bool loggedLayerSetup;
        private static int loggedTalkNpc = -1;
        private static string loggedPendingSignature = "";
        private static bool loggedHoverWithoutClick;

        private enum QuestChatAction
        {
            Open,
            Accept,
            Decline,
            TurnIn,
            Later
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int chatIndex = layers.FindIndex(layer => layer.Name == ChatLayerName);
            if (chatIndex != -1)
            {
                layers.Insert(chatIndex + 1, new LegacyGameInterfaceLayer(
                    "DivineRoot: Quest Chat",
                    DrawChatLayer,
                    InterfaceScaleType.UI));

                
                
                
                layers.Insert(0, new LegacyGameInterfaceLayer(
                    "DivineRoot: Quest Chat Clicks",
                    HandleChatClicksLayer,
                    InterfaceScaleType.UI));

                if (!loggedLayerSetup)
                {
                    loggedLayerSetup = true;
                    Log($"layers installed, vanilla chat layer index {chatIndex}");
                }
            }

            int inventoryIndex = layers.FindIndex(layer => layer.Name == InventoryLayerName);
            if (inventoryIndex != -1)
            {
                layers.Insert(inventoryIndex + 1, new LegacyGameInterfaceLayer(
                    "DivineRoot: Quest Inventory Button",
                    DrawInventoryButtonLayer,
                    InterfaceScaleType.UI));

                layers.Insert(inventoryIndex + 2, new LegacyGameInterfaceLayer(
                    "DivineRoot: Quest List",
                    DrawQuestListLayer,
                    InterfaceScaleType.UI));
            }
        }

        public override void PostSetupContent()
        {
            
            
            _questsButtonTexture = ModContent.Request<Texture2D>("DivineRoot/Content/Quests/QuestsButtonUI", AssetRequestMode.AsyncLoad);
            _questsButtonSelectedTexture = ModContent.Request<Texture2D>("DivineRoot/Content/Quests/QuestsButtonSelectedUI", AssetRequestMode.AsyncLoad);

            
            _panelBackground = Main.Assets.Request<Texture2D>("Images/UI/PanelBackground");
            _panelBorder = Main.Assets.Request<Texture2D>("Images/UI/PanelBorder");
        }

        public override void PostUpdateEverything()
        {
            if (Main.dedServ)
            {
                return;
            }

            if (Main.gameMenu)
            {
                ResetPending();
                showQuestList = false;
                loggedTalkNpc = -1;
                return;
            }

            if (!Main.playerInventory)
            {
                showQuestList = false;
            }

            if (Main.LocalPlayer?.talkNPC < 0 && loggedTalkNpc != -1)
            {
                loggedTalkNpc = -1;
            }
        }

        private static bool HandleChatClicksLayer()
        {
            if (Main.dedServ || Main.gameMenu)
            {
                return true;
            }

            HandleChatClicks();
            return true;
        }

        public static bool HasPendingFor(NPC npc)
        {
            return pendingNpc == npc.whoAmI;
        }

        private static void HandleChatClicks()
        {
            if (Main.LocalPlayer == null || !Main.LocalPlayer.active)
            {
                return;
            }

            int talkNpc = Main.LocalPlayer.talkNPC;
            if (talkNpc < 0 || talkNpc >= Main.maxNPCs)
            {
                return;
            }

            NPC npc = Main.npc[talkNpc];
            if (!npc.active || !IsTownNpc(npc))
            {
                return;
            }

            if (pendingNpc >= 0 && pendingNpc != talkNpc)
            {
                ResetPending();
            }

            if (loggedTalkNpc != talkNpc)
            {
                loggedTalkNpc = talkNpc;
                Log($"talk target: {npc.GivenOrTypeName} (type {npc.type})");
            }

            if (PlayerInput.IgnoreMouseInterface)
            {
                return;
            }

            List<(string Text, Rectangle Rect, QuestChatAction Action)> buttons = BuildChatButtons(npc);
            int hovered = -1;
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].Rect.Contains(new Point(Main.mouseX, Main.mouseY)))
                {
                    hovered = i;
                    break;
                }
            }

            if (hovered < 0)
            {
                loggedHoverWithoutClick = false;
                return;
            }

            Main.LocalPlayer.mouseInterface = true;

            if (!Main.mouseLeft || !Main.mouseLeftRelease)
            {
                if (Main.mouseLeft && !loggedHoverWithoutClick)
                {
                    loggedHoverWithoutClick = true;
                    Log($"hover '{buttons[hovered].Text}' but click already consumed (mouseLeft={Main.mouseLeft}, release={Main.mouseLeftRelease})");
                }

                return;
            }

            loggedHoverWithoutClick = false;
            Main.mouseLeftRelease = false;
            Main.LocalPlayer.releaseUseItem = false;
            Log($"click '{buttons[hovered].Text}' -> {buttons[hovered].Action}");
            ExecuteChatAction(npc, buttons[hovered].Action);
        }

        private static bool DrawChatLayer()
        {
            if (Main.dedServ)
            {
                return true;
            }

            if (Main.gameMenu)
            {
                ResetPending();
                return true;
            }

            int talkNpc = Main.LocalPlayer.talkNPC;
            if (talkNpc < 0 || talkNpc >= Main.maxNPCs)
            {
                ResetPending();
                return true;
            }

            if (pendingNpc >= 0 && pendingNpc != talkNpc)
            {
                ResetPending();
            }

            NPC npc = Main.npc[talkNpc];
            if (!npc.active || !IsTownNpc(npc))
            {
                ResetPending();
                return true;
            }

            List<(string Text, Rectangle Rect, QuestChatAction Action)> buttons = BuildChatButtons(npc);
            foreach ((string text, Rectangle rect, _) in buttons)
            {
                bool hover = !PlayerInput.IgnoreMouseInterface && rect.Contains(new Point(Main.mouseX, Main.mouseY));
                DrawChatTextButton(text, rect, hover);
                if (hover)
                {
                    Main.LocalPlayer.mouseInterface = true;
                }
            }

            return true;
        }

        private static void ExecuteChatAction(NPC npc, QuestChatAction action)
        {
            if (action == QuestChatAction.Open)
            {
                OpenQuests(npc);
                return;
            }

            QuestDefinition? quest = QuestRegistry.Find(pendingQuestId);
            if (quest == null)
            {
                Log($"stale pending quest id '{pendingQuestId}', resetting");
                ResetPending();
                return;
            }

            switch (action)
            {
                case QuestChatAction.Accept:
                    AcceptPending(quest);
                    break;
                case QuestChatAction.Decline:
                    DeclinePending();
                    break;
                case QuestChatAction.TurnIn:
                    TurnInPending(quest);
                    break;
                case QuestChatAction.Later:
                    LaterPending();
                    break;
            }
        }

        private static List<(string Text, Rectangle Rect, QuestChatAction Action)> BuildChatButtons(NPC npc)
        {
            var buttons = new List<(string Text, Rectangle Rect, QuestChatAction Action)>();
            if (!GetQuestLine(npc).HasValue)
            {
                return buttons;
            }

            int x = 180 + (Main.screenWidth - 800) / 2;
            int y = 130 + GetChatLines() * 30;
            bool hasPending = pendingNpc == npc.whoAmI
                && pendingQuestId.Length > 0
                && QuestRegistry.Find(pendingQuestId) != null;

            GetVanillaChatButtons(npc, out string button, out string button2);
            AdvanceChatButton(ref x, button);
            AdvanceChatButton(ref x, Lang.inter[52].Value);
            AdvanceChatButton(ref x, button2);

            if (!Main.remixWorld && !string.IsNullOrWhiteSpace(Main.LocalPlayer.currentShoppingSettings.HappinessReport))
            {
                AdvanceChatButton(ref x, Language.GetTextValue("UI.NPCCheckHappiness"));
            }

            if (hasPending)
            {
                string firstText = pendingIsOffer ? GetLabel("Accept") : GetLabel("TurnIn");
                string secondText = pendingIsOffer ? GetLabel("Decline") : GetLabel("Later");
                QuestChatAction firstAction = pendingIsOffer ? QuestChatAction.Accept : QuestChatAction.TurnIn;
                QuestChatAction secondAction = pendingIsOffer ? QuestChatAction.Decline : QuestChatAction.Later;

                AddChatButton(buttons, firstText, ref x, y, firstAction);
                AddChatButton(buttons, secondText, ref x, y, secondAction);
            }
            else
            {
                if (pendingNpc == npc.whoAmI)
                {
                    ResetPending();
                }

                AddChatButton(buttons, GetLabel("Button"), ref x, y, QuestChatAction.Open);
            }

            string signature = $"{npc.whoAmI}|{hasPending}|{pendingQuestId}|{pendingIsOffer}";
            if (signature != loggedPendingSignature)
            {
                loggedPendingSignature = signature;
                foreach ((string text, Rectangle rect, QuestChatAction action) in buttons)
                {
                    Log($"button '{text}' ({action}) at [{rect.X},{rect.Y} {rect.Width}x{rect.Height}]");
                }
            }

            return buttons;
        }

        private static void GetVanillaChatButtons(NPC npc, out string button, out string button2)
        {
            button = "";
            button2 = "";

            if (npc.ModNPC is DollGuide dollGuide)
            {
                dollGuide.SetChatButtons(ref button, ref button2);
                return;
            }

            if (npc.type == NPCID.Guide)
            {
                button = Lang.inter[51].Value;
                button2 = Lang.inter[25].Value;
            }
            else if (npc.type == NPCID.ArmsDealer)
            {
                button = Lang.inter[28].Value;
            }
        }

        private static void AdvanceChatButton(ref int x, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            x += (int)(FontAssets.MouseText.Value.MeasureString(text).X * 0.9f) + 30;
        }

        private static void AddChatButton(List<(string Text, Rectangle Rect, QuestChatAction Action)> buttons, string text, ref int x, int y, QuestChatAction action)
        {
            Vector2 size = FontAssets.MouseText.Value.MeasureString(text) * 0.9f;
            Rectangle rect = new(x, y, (int)Math.Ceiling(size.X) + 8, (int)Math.Ceiling(size.Y) + 4);
            buttons.Add((text, rect, action));
            x = rect.Right + 22;
        }

        private static void DrawChatTextButton(string text, Rectangle rect, bool hover)
        {
            int color = Main.mouseTextColor;
            Color baseColor = new(color, (int)(color / 1.1), color / 2, color);
            Color shadowColor = hover ? Color.Brown : Color.Black;
            Vector2 size = FontAssets.MouseText.Value.MeasureString(text) * 0.9f;
            Vector2 position = new(rect.X + size.X * 0.5f, rect.Y + size.Y * 0.5f);

            ChatManager.DrawColorCodedStringWithShadow(
                Main.spriteBatch,
                FontAssets.MouseText.Value,
                text,
                position,
                baseColor,
                shadowColor,
                0f,
                size * 0.5f,
                new Vector2(0.9f),
                -1f,
                2f);
        }

        private static bool DrawInventoryButtonLayer()
        {
            if (Main.gameMenu || Main.dedServ || !Main.playerInventory)
            {
                return true;
            }

            Rectangle hitbox = GetButtonHitbox();
            bool hover = hitbox.Contains(new Point(Main.mouseX, Main.mouseY));
            if (hover)
            {
                Main.LocalPlayer.mouseInterface = true;
            }

            
            Texture2D? texture = GetButtonTexture(selected: hover || showQuestList);
            if (texture != null)
            {
                
                
                
                
                
                int px = hitbox.X + (hitbox.Width - (int)(texture.Width * ButtonScale)) / 2;
                int py = hitbox.Y + (hitbox.Height - (int)(texture.Height * ButtonScale)) / 2;
                Color tint = hover ? Color.White : new Color(205, 205, 205);
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
                Main.spriteBatch.Draw(texture, new Vector2(px, py), null, tint, 0f, Vector2.Zero, ButtonScale, SpriteEffects.None, 0f);
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);

                if (hover)
                {
                    
                    Main.instance.MouseText(GetLabel("Button"));
                }
            }
            else
            {
                
                bool legacyHover = DrawButton(hitbox, GetLabel("Button"));
                if (legacyHover)
                {
                    Main.LocalPlayer.mouseInterface = true;
                }
            }

            if (ButtonClicked(hitbox))
            {
                showQuestList = !showQuestList;
            }

            return true;
        }

        private static bool DrawQuestListLayer()
        {
            if (Main.gameMenu || Main.dedServ || !Main.playerInventory || !showQuestList)
            {
                return true;
            }

            QuestPlayer questPlayer = Main.LocalPlayer.GetModPlayer<QuestPlayer>();

            Point buttonCenter = GetButtonCenter();
            int width = Math.Clamp(Main.screenWidth - buttonCenter.X - 10, 160, 340);
            List<(string Text, Color Color)> lines = BuildQuestListLines(questPlayer, width - 28);

            int lineHeight = 20;
            int titleHeight = 36;
            int padding = 10;
            
            
            int x = buttonCenter.X + 20;
            int y = 130;
            int height = Math.Min(titleHeight + lines.Count * lineHeight + padding * 2, Math.Max(0, Main.screenHeight - y - 10));
            Rectangle panel = new(x, y, width, height);

            DrawPanel(panel);

            Point mouse = new(Main.mouseX, Main.mouseY);
            if (panel.Contains(mouse))
            {
                Main.LocalPlayer.mouseInterface = true;
            }

            DrawText(GetLabel("ListTitle"), new Vector2(panel.X + padding, panel.Y + 8), new Color(210, 224, 255), 1f);

            Rectangle closeRect = new(panel.Right - 28, panel.Y + 6, 22, 22);
            bool closeHover = closeRect.Contains(new Point(Main.mouseX, Main.mouseY));
            if (closeHover)
            {
                Main.LocalPlayer.mouseInterface = true;
            }

            
            DrawCenteredText("X", closeRect, closeHover ? Color.White : new Color(190, 205, 240), 0.8f);

            if (ButtonClicked(closeRect))
            {
                showQuestList = false;
                return true;
            }

            int lineY = panel.Y + titleHeight;
            foreach ((string text, Color color) in lines)
            {
                if (lineY + lineHeight > panel.Bottom - padding)
                {
                    break;
                }

                DrawText(text, new Vector2(panel.X + padding, lineY), color);
                lineY += lineHeight;
            }

            return true;
        }

        private static List<(string Text, Color Color)> BuildQuestListLines(QuestPlayer questPlayer, int textWidth)
        {
            List<(string Text, Color Color)> lines = new();
            Color titleColor = new(190, 210, 255, 255);
            Color bodyColor = new(222, 230, 250, 255);
            Color mutedColor = new(148, 160, 195, 255);
            Color readyColor = new(120, 220, 120, 255);
            Color progressColor = new(235, 210, 120, 255);
            int activeCount = 0;

            foreach (QuestLine line in new[] { QuestLine.Guide, QuestLine.ArmsDealer })
            {
                QuestDefinition? quest = questPlayer.GetActiveDefinition(line);
                if (quest == null)
                {
                    continue;
                }

                activeCount++;
                string title = Language.GetTextValue($"Mods.DivineRoot.Quests.{quest.Id}.Title");
                foreach (string wrapped in WrapText($"{GetLineLabel(line)}: {title}", textWidth, 0.8f))
                {
                    lines.Add((wrapped, titleColor));
                }

                foreach (string wrapped in WrapText(questPlayer.GetObjectiveText(quest), textWidth, 0.8f))
                {
                    lines.Add(($"  {wrapped}", bodyColor));
                }

                bool complete = questPlayer.IsComplete(quest);
                lines.Add(($"  {(complete ? GetLabel("ReadyToTurnIn") : GetLabel("InProgress"))}", complete ? readyColor : progressColor));
                lines.Add(("", bodyColor));
            }

            if (activeCount == 0)
            {
                lines.Add(($"  {GetLabel("NoActive")}", mutedColor));
            }

            lines.Add(($"  {string.Format(GetLabel("CompletedCount"), questPlayer.CompletedCount, QuestRegistry.TotalCount)}", mutedColor));
            return lines;
        }

        private static void OpenQuests(NPC npc)
        {
            ResetPending();

            QuestPlayer questPlayer = Main.LocalPlayer.GetModPlayer<QuestPlayer>();
            QuestLine? line = GetQuestLine(npc);
            if (!line.HasValue)
            {
                Main.npcChatText = GetLabel("NoQuests");
                return;
            }

            QuestDefinition? active = questPlayer.GetActiveDefinition(line.Value);
            if (active != null)
            {
                if (questPlayer.IsComplete(active))
                {
                    pendingNpc = npc.whoAmI;
                    pendingQuestId = active.Id;
                    pendingIsOffer = false;
                    Main.npcChatText = questPlayer.GetTurnInText(active);
                }
                else
                {
                    Main.npcChatText = questPlayer.GetProgressText(active);
                }

                Log($"open line={line.Value}: active '{active.Id}', complete={questPlayer.IsComplete(active)}");
                return;
            }

            QuestDefinition? next = QuestRegistry.NextAvailable(line.Value, questPlayer);
            if (next == null)
            {
                Main.npcChatText = GetLabel("AllComplete");
                Log($"open line={line.Value}: all complete");
                return;
            }

            pendingNpc = npc.whoAmI;
            pendingQuestId = next.Id;
            pendingIsOffer = true;
            Main.npcChatText = questPlayer.GetOfferText(next);
            Log($"open line={line.Value}: offering '{next.Id}'");
        }

        private static void AcceptPending(QuestDefinition quest)
        {
            QuestPlayer questPlayer = Main.LocalPlayer.GetModPlayer<QuestPlayer>();
            questPlayer.AcceptQuest(quest);
            Main.npcChatText = questPlayer.GetAcceptedText(quest);
            ResetPending();
            Log($"accepted '{quest.Id}'");
        }

        private static void TurnInPending(QuestDefinition quest)
        {
            QuestPlayer questPlayer = Main.LocalPlayer.GetModPlayer<QuestPlayer>();
            if (!questPlayer.IsComplete(quest))
            {
                Main.npcChatText = GetLabel("NotReady");
                ResetPending();
                Log($"turn-in '{quest.Id}' refused: not complete");
                return;
            }

            questPlayer.CompleteQuest(quest);
            Main.npcChatText = questPlayer.GetCompletionText(quest);
            ResetPending();
            Log($"turned in '{quest.Id}'");
        }

        private static void DeclinePending()
        {
            Main.npcChatText = GetLabel("Declined");
            ResetPending();
            Log("declined offer");
        }

        private static void LaterPending()
        {
            Main.npcChatText = GetLabel("Later");
            ResetPending();
            Log("postponed turn-in");
        }

        private static void ResetPending()
        {
            pendingNpc = -1;
            pendingQuestId = "";
            pendingIsOffer = false;
        }

        private static void Log(string message)
        {
            DivineRoot.Mod?.Logger.Debug($"[QuestUI] {message}");
        }

        private static QuestLine? GetQuestLine(NPC npc)
        {
            if (npc.type == NPCID.Guide || npc.type == ModContent.NPCType<DollGuide>())
            {
                return QuestLine.Guide;
            }

            if (npc.type == NPCID.ArmsDealer)
            {
                return QuestLine.ArmsDealer;
            }

            return null;
        }

        private static bool IsTownNpc(NPC npc)
        {
            return npc.townNPC
                || npc.type == NPCID.TravellingMerchant
                || npc.type == NPCID.SkeletonMerchant
                || npc.type == ModContent.NPCType<DollGuide>();
        }

        private static Point GetButtonCenter()
        {
            
            
            
            
            
            const float invScale = 0.85f;
            int x = (int)(20f + 560f * invScale) + 55 + QuestButtonSize / 2;
            int y = 20 + QuestButtonSize / 2;
            return new Point(x, y);
        }

        private static Texture2D? GetButtonTexture(bool selected)
        {
            Asset<Texture2D>? asset = selected && _questsButtonSelectedTexture is { IsLoaded: true }
                ? _questsButtonSelectedTexture
                : _questsButtonTexture;
            return asset is { IsLoaded: true } ? asset.Value : null;
        }

        private static Rectangle GetButtonHitbox()
        {
            Point center = GetButtonCenter();
            Texture2D? normal = GetButtonTexture(selected: false);
            if (normal == null)
            {
                
                return new Rectangle(center.X - QuestButtonSize / 2, center.Y - QuestButtonSize / 2, QuestButtonSize, QuestButtonSize);
            }

            
            
            
            int width = (int)(Math.Max(normal.Width, GetButtonTexture(selected: true)?.Width ?? 0) * ButtonScale);
            int height = (int)(Math.Max(normal.Height, GetButtonTexture(selected: true)?.Height ?? 0) * ButtonScale);
            return new Rectangle(center.X - width / 2, center.Y - height / 2, width, height);
        }

        private static int GetChatLines()
        {
            if (ChatCacheField == null || Main.instance == null)
            {
                return 1;
            }

            object? cache = ChatCacheField.GetValue(Main.instance);
            if (cache == null)
            {
                return 1;
            }

            PropertyInfo? property = cache.GetType().GetProperty("AmountOfLines", BindingFlags.Instance | BindingFlags.Public);
            if (property == null || property.PropertyType != typeof(int))
            {
                return 1;
            }

            return Math.Max(1, (int)(property.GetValue(cache) ?? 1));
        }

        private static bool DrawButton(Rectangle rect, string text, bool blueStyle = false)
        {
            bool hover = rect.Contains(new Point(Main.mouseX, Main.mouseY));
            Color textColor;
            if (blueStyle)
            {
                
                Texture2D? background = _panelBackground is { IsLoaded: true } ? _panelBackground.Value : null;
                textColor = hover ? Color.White : new Color(205, 218, 250);
                if (background != null)
                {
                    Color backgroundTint = hover ? new Color(63, 82, 151) * 0.95f : new Color(63, 82, 151) * 0.7f;
                    DrawNineSlice(rect, background, backgroundTint, cornerSize: 6, barSize: 2);
                    DrawCenteredText(text, rect, textColor, 0.8f);
                    return hover;
                }
            }
            else
            {
                textColor = hover ? Color.White : new Color(225, 220, 205);
            }

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Color backgroundColor = blueStyle
                ? (hover ? new Color(70, 100, 170, 230) : new Color(30, 45, 90, 200))
                : (hover ? new Color(95, 80, 50, 255) : new Color(55, 48, 35, 245));
            Color borderColor = blueStyle
                ? (hover ? new Color(140, 170, 235, 255) : new Color(95, 118, 180, 230))
                : (hover ? new Color(210, 180, 115, 255) : new Color(135, 115, 75, 255));

            Main.spriteBatch.Draw(pixel, rect, backgroundColor);
            Main.spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, 2), borderColor);
            Main.spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), borderColor);
            Main.spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, 2, rect.Height), borderColor);
            Main.spriteBatch.Draw(pixel, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), borderColor);

            DrawCenteredText(text, rect, textColor, 0.8f);
            return hover;
        }

        private static bool ButtonClicked(Rectangle rect)
        {
            if (!Main.mouseLeft || !Main.mouseLeftRelease || !rect.Contains(new Point(Main.mouseX, Main.mouseY)))
            {
                return false;
            }

            Main.mouseLeftRelease = false;
            Main.LocalPlayer.mouseInterface = true;
            return true;
        }

        private static void DrawPanel(Rectangle rect)
        {
            Texture2D? background = _panelBackground is { IsLoaded: true } ? _panelBackground.Value : null;
            Texture2D? border = _panelBorder is { IsLoaded: true } ? _panelBorder.Value : null;
            if (background == null || border == null)
            {
                DrawFlatPanel(rect);
                return;
            }

            
            
            DrawNineSlice(rect, background, new Color(63, 82, 151) * 0.7f);
            DrawNineSlice(rect, border, Color.Black);
        }

        private static void DrawFlatPanel(Rectangle rect)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            
            
            Color border = new(95, 118, 180, 230);
            Color highlight = new(130, 158, 225, 200);
            Main.spriteBatch.Draw(pixel, rect, new Color(24, 36, 74, 190));
            Main.spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, 2), highlight);
            Main.spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), border);
            Main.spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, 2, rect.Height), border);
            Main.spriteBatch.Draw(pixel, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), border);
        }

        private static void DrawNineSlice(Rectangle rect, Texture2D texture, Color color, int cornerSize = 12, int barSize = 4)
        {
            if (rect.Width < cornerSize * 2 || rect.Height < cornerSize * 2)
            {
                Main.spriteBatch.Draw(texture, rect, color);
                return;
            }

            
            
            int right = rect.Right - cornerSize;
            int bottom = rect.Bottom - cornerSize;
            int centerX = rect.X + cornerSize;
            int centerY = rect.Y + cornerSize;
            int centerWidth = rect.Width - cornerSize * 2;
            int centerHeight = rect.Height - cornerSize * 2;
            int edge = cornerSize + barSize;

            Main.spriteBatch.Draw(texture, new Rectangle(rect.X, rect.Y, cornerSize, cornerSize), new Rectangle(0, 0, cornerSize, cornerSize), color);
            Main.spriteBatch.Draw(texture, new Rectangle(right, rect.Y, cornerSize, cornerSize), new Rectangle(edge, 0, cornerSize, cornerSize), color);
            Main.spriteBatch.Draw(texture, new Rectangle(rect.X, bottom, cornerSize, cornerSize), new Rectangle(0, edge, cornerSize, cornerSize), color);
            Main.spriteBatch.Draw(texture, new Rectangle(right, bottom, cornerSize, cornerSize), new Rectangle(edge, edge, cornerSize, cornerSize), color);
            Main.spriteBatch.Draw(texture, new Rectangle(centerX, rect.Y, centerWidth, cornerSize), new Rectangle(cornerSize, 0, barSize, cornerSize), color);
            Main.spriteBatch.Draw(texture, new Rectangle(centerX, bottom, centerWidth, cornerSize), new Rectangle(cornerSize, edge, barSize, cornerSize), color);
            Main.spriteBatch.Draw(texture, new Rectangle(rect.X, centerY, cornerSize, centerHeight), new Rectangle(0, cornerSize, cornerSize, barSize), color);
            Main.spriteBatch.Draw(texture, new Rectangle(right, centerY, cornerSize, centerHeight), new Rectangle(edge, cornerSize, cornerSize, barSize), color);
            Main.spriteBatch.Draw(texture, new Rectangle(centerX, centerY, centerWidth, centerHeight), new Rectangle(cornerSize, cornerSize, barSize, barSize), color);
        }

        private static void DrawCenteredText(string text, Rectangle rect, Color color, float scale)
        {
            Vector2 size = FontAssets.MouseText.Value.MeasureString(text) * scale;
            Vector2 position = new(rect.X + (rect.Width - size.X) / 2f, rect.Y + (rect.Height - size.Y) / 2f);
            DrawText(text, position, color, scale);
        }

        private static void DrawText(string text, Vector2 position, Color color, float scale = 0.8f)
        {
            Main.spriteBatch.DrawString(FontAssets.MouseText.Value, text, position + new Vector2(1f, 1f), Color.Black * 0.7f, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.DrawString(FontAssets.MouseText.Value, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        private static List<string> WrapText(string text, float maxWidth, float scale)
        {
            List<string> result = new();
            foreach (string paragraph in text.Split('\n'))
            {
                string currentLine = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string candidate = currentLine.Length == 0 ? word : currentLine + " " + word;
                    if (currentLine.Length > 0 && FontAssets.MouseText.Value.MeasureString(candidate).X * scale > maxWidth)
                    {
                        result.Add(currentLine);
                        currentLine = word;
                    }
                    else
                    {
                        currentLine = candidate;
                    }
                }

                result.Add(currentLine);
            }

            return result;
        }

        private static string GetLabel(string key)
        {
            return Language.GetTextValue($"Mods.DivineRoot.Quests.{key}");
        }

        private static string GetLineLabel(QuestLine line)
        {
            return Language.GetTextValue($"Mods.DivineRoot.Quests.Line.{line}");
        }
    }
}