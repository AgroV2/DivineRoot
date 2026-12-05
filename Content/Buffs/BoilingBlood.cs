using System;
using DivineRoot.Content.Projectiles.CrimerianHydra;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Buffs
{
    public sealed class BoilingBlood : ModBuff
    {
        internal const int Duration = 7 * 60;

        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override bool ReApply(NPC npc, int time, int buffIndex)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                npc.GetGlobalNPC<BoilingBloodNpc>().AddStack();

            return false;
        }
    }

    public sealed class BoilingBloodNpc : GlobalNPC
    {
        private const int MaxStacks = 10;
        private const int LifeRegenLossPerStack = 4;
        private int stacks;

        public override bool InstancePerEntity => true;

        internal void AddStack() => stacks = Math.Min(Math.Max(stacks, 1) + 1, MaxStacks);

        public override void ResetEffects(NPC npc)
        {
            if (!npc.HasBuff(ModContent.BuffType<BoilingBlood>()))
                stacks = 0;
        }

        public override void UpdateLifeRegen(NPC npc, ref int damage)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || !npc.HasBuff(ModContent.BuffType<BoilingBlood>()))
                return;

            stacks = Math.Max(1, stacks);
            npc.lifeRegen = Math.Min(0, npc.lifeRegen) - stacks * LifeRegenLossPerStack;
            damage = Math.Max(damage, stacks);
        }

        public override void DrawEffects(NPC npc, ref Color drawColor)
        {
            if (!npc.HasBuff(ModContent.BuffType<BoilingBlood>()) || !Main.rand.NextBool(10))
                return;

            Vector2 ember = npc.position + new Vector2(Main.rand.NextFloat(npc.width), Main.rand.NextFloat(npc.height));
            BloodBrimstoneOrb.EmitEmber(ember, new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -1.1f), 0.8f);
        }
    }
}
