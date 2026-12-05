namespace DivineRoot.Content.Projectiles.Guidelight
{
    internal sealed class GuidelightStreak
    {
        internal const int RequiredHits = 20;
        internal const int PulseInterval = 15;
        private const int GraceTicks = 45;

        internal int Hits { get; private set; }
        internal int Target { get; private set; } = -1;
        private ulong lastHit;

        internal void Clear()
        {
            Hits = 0;
            Target = -1;
        }

        internal void Expire(ulong tick)
        {
            if (Target >= 0 && tick - lastHit > GraceTicks)
                Clear();
        }

        internal bool TryRegister(int target, ulong tick, out bool released)
        {
            Expire(tick);
            released = false;
            if (Target >= 0 && Target != target)
                return false;

            Target = target;
            lastHit = tick;
            if (++Hits == RequiredHits)
            {
                released = true;
                Clear();
            }
            return true;
        }
    }
}
