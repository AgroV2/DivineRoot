using DivineRoot.Content.Players;
using DivineRoot.Content.Projectiles.BloodyStaggers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace DivineRoot.Content.Global
{
    public sealed class StaggersMarkVisual : GlobalNPC
    {
        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            StaggersPlayer state = Main.LocalPlayer.GetModPlayer<StaggersPlayer>();
            int charges = state.GetMarkCharges(npc);
            if (charges == 0)
                return;

            Vector2 center = npc.Top - screenPos - new Vector2(0f, 17f);
            StaggersEffects.Draw(spriteBatch, StaggersEffects.Style.Mark, center, new Vector2(29f, 27f), 0f,
                charges * 0.5f, 0.82f, false);
            for (int i = 0; i < charges; i++)
            {
                Vector2 pip = center + new Vector2((i - (charges - 1) * 0.5f) * 5f, -6f);
                StaggersPierce.DrawRay(pip - Vector2.UnitY, pip + Vector2.UnitY * 2f, new Color(182, 112, 85, 0), 2f);
            }
        }
    }
}
