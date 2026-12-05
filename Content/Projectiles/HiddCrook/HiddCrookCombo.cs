using Terraria;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.HiddCrook
{
    public sealed class HiddCrookCombo : ModPlayer
    {
        internal const int BashWindow = 18;
        private int stabSlot = -1;
        private uint readyUntil;

        internal void FinishStab()
        {
            stabSlot = Player.selectedItem;
            readyUntil = unchecked((uint)Main.GameUpdateCount + BashWindow);
        }

        internal bool ConsumeBash()
        {
            bool ready = stabSlot == Player.selectedItem &&
                InWindow((uint)Main.GameUpdateCount, readyUntil);
            Clear();
            return ready;
        }

        private static bool InWindow(uint now, uint end) => unchecked((int)(end - now)) >= 0;

        internal void Clear() => stabSlot = -1;

        public override void PostUpdate()
        {
            if (Player.dead || Player.selectedItem != stabSlot ||
                !InWindow((uint)Main.GameUpdateCount, readyUntil))
                Clear();
        }
    }
}
