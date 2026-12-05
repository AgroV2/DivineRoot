using DivineRoot.Content.Projectiles.Wayfarer;
using Terraria;
using Terraria.ModLoader;

namespace DivineRoot.Content.Buffs
{
    public sealed class WayfarerWispsBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.ownedProjectileCounts[ModContent.ProjectileType<WayfarerWisp>()] > 0)
                player.buffTime[buffIndex] = 18000;
            else
                player.DelBuff(buffIndex--);
        }
    }
}
