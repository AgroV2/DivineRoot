using System;
using DivineRoot.Content.Players;
using DivineRoot.Content.Projectiles.CrimerianHydra;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace DivineRoot.Content.Global
{
    public sealed class CrimerianHydraBrand : GlobalNPC
    {
        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            int headType = ModContent.ProjectileType<CrimerianHydraHead>();
            foreach (Player player in Main.ActivePlayers)
            {
                if (player.dead || player.MinionAttackTargetNPC != npc.whoAmI || player.ownedProjectileCounts[headType] == 0 ||
                    player.GetModPlayer<CrimerianHydraPlayer>().GetMarkedTarget() != npc)
                    continue;

                Texture2D texture = ModContent.Request<Texture2D>("DivineRoot/Content/Global/CrimerianHydraBrand").Value;
                float pulse = MathF.Sin((float)(Main.GameUpdateCount % 120UL) * MathHelper.TwoPi / 120f);
                Vector2 position = npc.Top - screenPos - Vector2.UnitY * (16f + pulse * 2f);
                Color tint = Color.Lerp(new Color(226, 162, 169), Color.White, (pulse + 1f) * 0.5f);
                spriteBatch.Draw(texture, position, null, tint, 0f, texture.Size() * 0.5f, 1f, SpriteEffects.None, 0f);
                return;
            }
        }
    }
}
