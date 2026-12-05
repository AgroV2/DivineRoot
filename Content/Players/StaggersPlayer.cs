using System;
using System.Collections.Generic;
using DivineRoot.Content.Projectiles.BloodyStaggers;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace DivineRoot.Content.Players
{
    public sealed class StaggersPlayer : ModPlayer
    {
        private const int DashesPerCycle = 2;
        private const int RechargeTicks = 120;
        private const int SlamCooldownTicks = 180;
        private const int MarkedHitCooldownRefund = 24;
        private const int MarkDurationTicks = 150;
        private int normalDashes = DashesPerCycle;
        private int recharge;
        private int slamCooldown;
        private readonly Dictionary<int, DashMark> marks = new();
        private readonly record struct DashMark(NPC Target, int Type, ulong ExpiresAt, int Charges);

        internal bool CanSlam => slamCooldown == 0;
        internal bool HasNormalDash => normalDashes > 0;

        internal float NormalDashFill(int pip)
        {
            if (pip < normalDashes)
                return 1f;

            return recharge > 0 ? 1f - recharge / (float)RechargeTicks : 0f;
        }

        public override void PostUpdate()
        {
            if (recharge > 0 && --recharge == 0)
                normalDashes = DashesPerCycle;
            if (slamCooldown > 0)
                slamCooldown--;
        }

        public override void UpdateDead()
        {
            marks.Clear();
        }

        internal NPC? FindMarkedDashTarget(Vector2 direction, float travel)
        {
            if (marks.Count == 0)
                return null;

            Vector2 start = Player.Center;
            Vector2 end = start + direction * (travel + StaggersHoldout.DashReach);
            NPC? nearest = null;
            float nearestContact = float.PositiveInfinity;
            foreach (NPC target in Main.ActiveNPCs)
            {
                if (GetMarkCharges(target) == 0 || !target.CanBeChasedBy() ||
                    Vector2.Dot(target.Center - start, direction) < 0f ||
                    !Collision.CanHitLine(start, 1, 1, target.Center, 1, 1))
                    continue;

                Rectangle box = target.Hitbox;
                float contact = 0f;
                if (Collision.CheckAABBvLineCollision(new Vector2(box.X, box.Y), new Vector2(box.Width, box.Height),
                    start, end, 17f, ref contact) && contact < nearestContact)
                {
                    nearest = target;
                    nearestContact = contact;
                }
            }
            return nearest;
        }

        internal int GetMarkCharges(NPC npc)
        {
            if (!marks.TryGetValue(npc.whoAmI, out DashMark mark))
                return 0;

            if (npc.active && npc.life > 0 && npc == mark.Target && npc.type == mark.Type && Main.GameUpdateCount < mark.ExpiresAt)
                return mark.Charges;

            marks.Remove(npc.whoAmI);
            return 0;
        }

        internal void SpendDash(NPC? target)
        {
            if (target != null && GetMarkCharges(target) > 0)
            {
                DashMark mark = marks[target.whoAmI];
                if (mark.Charges == 1)
                    marks.Remove(target.whoAmI);
                else
                    marks[target.whoAmI] = mark with { Charges = mark.Charges - 1 };
                return;
            }

            if (HasNormalDash)
            {
                normalDashes--;
                recharge = RechargeTicks;
            }
        }

        internal void StartSlam() => slamCooldown = SlamCooldownTicks;

        internal void RewardMarkedDashHit() => slamCooldown = Math.Max(0, slamCooldown - MarkedHitCooldownRefund);

        internal void RefillDash()
        {
            normalDashes = Math.Min(DashesPerCycle, normalDashes + 1);
            if (normalDashes == DashesPerCycle)
                recharge = 0;
        }

        internal void Mark(NPC target)
        {
            if (target.life <= 0 || !target.CanBeChasedBy())
                return;

            marks[target.whoAmI] = new DashMark(target, target.type, Main.GameUpdateCount + MarkDurationTicks, DashesPerCycle);
        }
    }
}
