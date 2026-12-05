using DivineRoot.Content.Items.Weapons;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace DivineRoot.Content.Players
{
    public sealed class StaggersChargeLayer : PlayerDrawLayer
    {
        private const int PipWidth = 18;
        private const int PipHeight = 22;
        private const int FullPipX = 22;
        private const string TexturePath = "DivineRoot/Content/Players/StaggersChargePips";

        public override Position GetDefaultPosition() => PlayerDrawLayers.AfterLastVanillaLayer;

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            Player player = drawInfo.drawPlayer;
            if (Main.dedServ || player.whoAmI != Main.myPlayer || player.dead || drawInfo.shadow != 0f ||
                player.HeldItem.type != ModContent.ItemType<BloodyStaggers>())
                return;

            Texture2D texture = ModContent.Request<Texture2D>(TexturePath).Value;
            StaggersPlayer state = player.GetModPlayer<StaggersPlayer>();
            Vector2 center = drawInfo.Position - Main.screenPosition + new Vector2(player.width * 0.5f, -31f);
            for (int i = 0; i < 2; i++)
            {
                Vector2 topLeft = center + new Vector2(i * 22f - 20f, 0f);
                drawInfo.DrawDataCache.Add(new DrawData(texture, topLeft, new Rectangle(0, 0, PipWidth, PipHeight),
                    Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0));

                int filled = (int)(state.NormalDashFill(i) * PipHeight);
                if (filled <= 0)
                    continue;

                int top = PipHeight - filled;
                Rectangle crop = new(FullPipX, top, PipWidth, filled);
                drawInfo.DrawDataCache.Add(new DrawData(texture, topLeft + new Vector2(0f, top), crop,
                    Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0));
            }
        }
    }
}
