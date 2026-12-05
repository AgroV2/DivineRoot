using System.Collections.Generic;
using DivineRoot.Content.Projectiles.CrimerianHydra;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace DivineRoot.Content.Players
{
    public sealed class CrimerianHydraPlayer : ModPlayer
    {
        private const float PassiveRange = 700f;
        private const float MarkRange = 1200f;
        private const int CoverGracePeriod = 30;
        private readonly List<(int Index, float DistanceSquared)> nearbyTargets = new();
        private ulong? lastScan;

        internal NPC? GetMarkedTarget()
        {
            int index = Player.MinionAttackTargetNPC;
            if ((uint)index >= (uint)Main.maxNPCs)
                return null;

            NPC target = Main.npc[index];
            return target.CanBeChasedBy() && Player.DistanceSQ(target.Center) <= MarkRange * MarkRange ? target : null;
        }

        internal NPC? GetPassiveTarget(CrimerianHydraHead head, ref int targetIndex, ref int blockedTicks)
        {
            NPC? current = (uint)targetIndex < (uint)Main.maxNPCs ? Main.npc[targetIndex] : null;
            Vector2 origin = head.Projectile.Center;
            if (current != null && current.CanBeChasedBy() && Player.DistanceSQ(current.Center) <= PassiveRange * PassiveRange)
            {
                blockedTicks = HasLineOfSight(origin, current) ? 0 : blockedTicks + 1;
                if (blockedTicks < CoverGracePeriod && !IsAssignedToAnotherHead(head, current))
                    return current;
            }
            else
                current = null;

            if (lastScan != Main.GameUpdateCount)
            {
                lastScan = Main.GameUpdateCount;
                nearbyTargets.Clear();
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    float distance = Player.DistanceSQ(npc.Center);
                    if (distance <= PassiveRange * PassiveRange && npc.CanBeChasedBy())
                        nearbyTargets.Add((npc.whoAmI, distance));
                }

                nearbyTargets.Sort(static (first, second) =>
                {
                    int order = first.DistanceSquared.CompareTo(second.DistanceSquared);
                    return order != 0 ? order : first.Index.CompareTo(second.Index);
                });
            }

            NPC? fallback = blockedTicks < CoverGracePeriod ? current : null;
            foreach (var entry in nearbyTargets)
            {
                NPC candidate = Main.npc[entry.Index];
                if (!candidate.CanBeChasedBy() || !HasLineOfSight(origin, candidate))
                    continue;

                fallback ??= candidate;
                if (!IsAssignedToAnotherHead(head, candidate))
                {
                    fallback = candidate;
                    break;
                }
            }

            int nextIndex = fallback?.whoAmI ?? -1;
            if (nextIndex != targetIndex)
                blockedTicks = 0;

            targetIndex = nextIndex;
            return fallback;
        }

        private static bool HasLineOfSight(Vector2 origin, NPC target) =>
            Collision.CanHitLine(origin, 1, 1, target.Center, 1, 1);

        private static bool IsAssignedToAnotherHead(CrimerianHydraHead head, NPC candidate)
        {
            int identity = candidate.realLife >= 0 ? candidate.realLife : candidate.whoAmI;
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner != head.Projectile.owner || projectile == head.Projectile ||
                    projectile.ModProjectile is not CrimerianHydraHead other)
                    continue;

                int index = other.PassiveTargetIndex;
                if ((uint)index >= (uint)Main.maxNPCs)
                    continue;

                NPC target = Main.npc[index];
                if (target.active && (target.realLife >= 0 ? target.realLife : index) == identity)
                    return true;
            }

            return false;
        }
    }
}
