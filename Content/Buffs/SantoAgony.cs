using Terraria;
using Terraria.ModLoader;

namespace DivineRoot.Content.Buffs
{
    public sealed class SantoAgony : ModBuff
    {
        public override string Texture => "DivineRoot/Content/Projectiles/EspirituSanto/Runes/Agony";

        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.pvpBuff[Type] = false;
            Main.buffNoSave[Type] = true;
        }
    }
}
