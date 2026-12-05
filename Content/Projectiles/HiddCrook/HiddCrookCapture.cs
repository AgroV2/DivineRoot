using System;
using System.IO;
using System.Collections.Generic;
using DivineRoot.Content.Projectiles.EspirituSanto;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using CrookItem = DivineRoot.Content.Items.Weapons.HiddsCrook;

namespace DivineRoot.Content.Projectiles.HiddCrook
{
    public sealed class HiddCrookCapture : GlobalNPC
    {
        private enum Motion : byte { Free, Held, Thrown }
        private const int RecaptureDelay = 90;
        private Motion motion;
        private int owner = -1;
        private int identity = -1;
        private int cooldown;
        private int flightTicks;
        private int damage;
        private float knockback;
        private bool changedPhysics;
        private bool oldNoGravity;
        private bool oldNoTileCollide;
        private float oldRotation;
        private Vector2 safeCenter;
        private Vector2 travel;
        internal float Mass { get; private set; } = 1f;

        public override bool InstancePerEntity => true;
        private static bool Authority => Main.netMode != NetmodeID.MultiplayerClient;

        public override void SetDefaults(NPC npc)
        {
            motion = Motion.Free;
            owner = identity = -1;
            cooldown = 0;
            changedPhysics = false;
            Mass = 1f;
        }

        internal bool BelongsTo(Projectile projectile) =>
            motion == Motion.Held && owner == projectile.owner && identity == projectile.identity;

        internal bool CanCapture(NPC npc, Projectile projectile)
        {
            return motion == Motion.Free && cooldown == 0 && npc.CanBeChasedBy(projectile) &&
                npc.realLife < 0 && npc.type != NPCID.TargetDummy && !SantoRunes.IsBoss(npc);
        }

        internal void Attach(NPC npc, Projectile projectile)
        {
            Player player = Main.player[projectile.owner];
            if (!Authority || !player.active || player.dead || player.HeldItem.type != ModContent.ItemType<CrookItem>() ||
                !CanCapture(npc, projectile))
                return;

            owner = projectile.owner;
            identity = projectile.identity;
            Mass = HiddCrookMass.Get(npc);
            safeCenter = npc.Center;
            motion = Motion.Held;
            SetControlledPhysics(npc);
            npc.netUpdate = true;
        }

        internal void Throw(NPC npc, Projectile projectile, Vector2 mountedCenter, Vector2 cursorOffset)
        {
            if (!Authority || !BelongsTo(projectile))
                return;

            if (!float.IsFinite(cursorOffset.X) || !float.IsFinite(cursorOffset.Y))
                cursorOffset = projectile.velocity * 180f;
            else if (cursorOffset.LengthSquared() > 1200f * 1200f)
                cursorOffset = cursorOffset.SafeNormalize(projectile.velocity) * 1200f;

            if (projectile.ModProjectile is HiddCrookHoldout holdout)
                FollowFork(npc, holdout);

            npc.Center = safeCenter;
            travel = HiddCrookMass.Launch(npc.Center, mountedCenter + cursorOffset, Mass, out flightTicks);
            damage = projectile.damage;
            knockback = projectile.knockBack;
            motion = Motion.Thrown;
            npc.netUpdate = true;
        }

        public override bool PreAI(NPC npc)
        {
            if (cooldown > 0)
                cooldown--;
            if (motion == Motion.Free)
                return true;

            npc.velocity = Vector2.Zero;
            if (motion == Motion.Thrown)
            {
                UpdateFlight(npc);
                return false;
            }

            if (Authority && !HasActiveHoldout())
                Release(npc, returnToSafePosition: true);
            return false;
        }

        private bool HasActiveHoldout()
        {
            if ((uint)owner >= Main.maxPlayers || !Main.player[owner].active || Main.player[owner].dead)
                return false;

            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == owner && projectile.identity == identity &&
                    projectile.ModProjectile is HiddCrookHoldout holdout && holdout.KeepsEnemy)
                    return true;
            }

            return false;
        }

        internal void FollowFork(NPC npc, HiddCrookHoldout holdout)
        {
            npc.Center = holdout.HookPoint;
            npc.rotation = holdout.HookRotation;
            if (Authority && !Collision.SolidCollision(npc.position, npc.width, npc.height))
                safeCenter = npc.Center;
        }

        private void UpdateFlight(NPC npc)
        {
            if (flightTicks <= 0)
                return;

            Vector2 start = npc.Center;
            Vector2 step = Collision.TileCollision(npc.position, travel, npc.width, npc.height, fallThrough: true, fall2: true);
            bool wall = Vector2.DistanceSquared(step, travel) > 0.01f;
            flightTicks--;
            npc.rotation += 0.24f * (travel.X < 0f ? -1f : 1f);

            if (!Authority)
            {
                npc.Center += step;
                travel.Y += HiddCrookMass.Gravity;
                return;
            }

            NPC? enemy = FindCollision(npc, start, step, out float impactFraction);
            npc.Center = start + step * impactFraction;
            if (enemy != null || wall || flightTicks == 0)
            {
                Impact(npc, enemy);
                return;
            }

            travel.Y += HiddCrookMass.Gravity;
        }

        private static NPC? FindCollision(NPC body, Vector2 start, Vector2 step, out float fraction)
        {
            NPC? nearest = null;
            fraction = 1f;
            float stepLength = step.Length();
            foreach (NPC target in Main.ActiveNPCs)
            {
                if (target.whoAmI == body.whoAmI || target.friendly || target.dontTakeDamage || target.life <= 0 ||
                    target.GetGlobalNPC<HiddCrookCapture>().motion != Motion.Free)
                    continue;

                Rectangle expanded = target.Hitbox;
                expanded.Inflate(body.width / 2, body.height / 2);
                float contact = 0f;
                bool overlaps = expanded.Contains((int)start.X, (int)start.Y);
                if (!overlaps && (stepLength < 0.01f ||
                    !Collision.CheckAABBvLineCollision(new Vector2(expanded.X, expanded.Y),
                        new Vector2(expanded.Width, expanded.Height), start, start + step, 0.5f, ref contact)))
                    continue;

                float t = overlaps ? 0f : MathHelper.Clamp(contact / stepLength, 0f, 1f);
                if (nearest != null && t >= fraction ||
                    !Collision.CanHitLine(start, 1, 1, target.position, target.width, target.height))
                    continue;

                nearest = target;
                fraction = t;
            }
            return nearest;
        }

        private void Impact(NPC body, NPC? directHit)
        {
            int player = owner;
            int direction = travel.X < 0f ? -1 : 1;
            Vector2 point = body.Center;
            float speed = travel.Length();
            float radius = HiddCrookMass.BlastRadius(Mass);
            float blastDamage = damage * HiddCrookMass.ImpactScale(Mass, speed, body.lifeMax);
            float victimScale = HiddCrookMass.MomentumScale(Mass, speed) / 1.18f;
            int bodyDamage = (int)MathF.Round(damage * 1.65f * (0.75f + 0.25f * victimScale));
            Release(body, returnToSafePosition: false);

            HashSet<int> hitBodies = new() { SantoRunes.Root(body).whoAmI };
            if (directHit != null && hitBodies.Add(SantoRunes.Root(directHit).whoAmI))
                Strike(directHit, player, direction, (int)MathF.Round(blastDamage), knockback);

            foreach (NPC target in Main.ActiveNPCs)
            {
                if (target.friendly || target.dontTakeDamage || target.life <= 0 ||
                    target.GetGlobalNPC<HiddCrookCapture>().motion != Motion.Free)
                    continue;

                Vector2 nearest = HiddCrookHoldout.ClosestPoint(target.Hitbox, point);
                float distanceSquared = Vector2.DistanceSquared(nearest, point);
                if (distanceSquared > radius * radius ||
                    !Collision.CanHitLine(point, 1, 1, target.position, target.width, target.height) ||
                    !hitBodies.Add(SantoRunes.Root(target).whoAmI))
                    continue;

                float falloff = HiddCrookMass.BlastFalloff(MathF.Sqrt(distanceSquared), radius);
                int outward = nearest.X == point.X ? direction : nearest.X < point.X ? -1 : 1;
                Strike(target, player, outward, (int)MathF.Round(blastDamage * falloff), knockback * falloff);
            }

            Strike(body, player, direction, bodyDamage, knockback * 0.45f);
            Projectile.NewProjectile(body.GetSource_FromThis(), point, Vector2.Zero,
                ModContent.ProjectileType<HiddCrookImpact>(), 0, 0f, player, Mass);
        }

        private static void Strike(NPC npc, int player, int direction, int damage, float knockback)
        {
            if (!npc.active || npc.dontTakeDamage || damage <= 0)
                return;

            if (SantoRunes.IsBoss(npc))
                knockback = 0f;
            npc.PlayerInteraction(player);
            NPC.HitInfo hit = npc.CalculateHitInfo(damage, direction, knockBack: knockback, damageType: DamageClass.Melee);
            npc.StrikeNPC(hit, noPlayerInteraction: true);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendStrikeNPC(npc, hit);
        }

        private void SetControlledPhysics(NPC npc)
        {
            if (!changedPhysics)
            {
                oldNoGravity = npc.noGravity;
                oldNoTileCollide = npc.noTileCollide;
                oldRotation = npc.rotation;
                changedPhysics = true;
            }
            npc.noGravity = true;
            npc.noTileCollide = true;
            npc.velocity = Vector2.Zero;
        }

        private void RestorePhysics(NPC npc)
        {
            if (!changedPhysics)
                return;
            npc.noGravity = oldNoGravity;
            npc.noTileCollide = oldNoTileCollide;
            npc.rotation = oldRotation;
            changedPhysics = false;
        }

        private void Release(NPC npc, bool returnToSafePosition)
        {
            if (returnToSafePosition)
                npc.Center = safeCenter;
            RestorePhysics(npc);
            npc.velocity = Vector2.Zero;
            motion = Motion.Free;
            cooldown = RecaptureDelay;
            owner = identity = -1;
            npc.netUpdate = true;
        }

        public override bool CanHitPlayer(NPC npc, Player target, ref int cooldownSlot) => motion == Motion.Free;
        public override bool CanHitNPC(NPC npc, NPC target) => motion == Motion.Free;

        public override void SendExtraAI(NPC npc, BitWriter bits, BinaryWriter writer)
        {
            bits.WriteBit(motion != Motion.Free);
            bits.WriteBit(cooldown > 0);
            if (cooldown > 0)
                writer.Write((byte)cooldown);
            if (motion == Motion.Free)
                return;

            writer.Write((byte)motion);
            writer.Write((byte)owner);
            writer.Write(identity);
            writer.Write(Mass);
            if (motion == Motion.Thrown)
            {
                writer.Write((byte)flightTicks);
                writer.Write(travel.X);
                writer.Write(travel.Y);
            }
        }

        public override void ReceiveExtraAI(NPC npc, BitReader bits, BinaryReader reader)
        {
            bool controlled = bits.ReadBit();
            cooldown = bits.ReadBit() ? reader.ReadByte() : 0;
            if (!controlled)
            {
                motion = Motion.Free;
                RestorePhysics(npc);
                return;
            }

            motion = (Motion)reader.ReadByte();
            owner = reader.ReadByte();
            identity = reader.ReadInt32();
            Mass = reader.ReadSingle();
            if (motion == Motion.Thrown)
            {
                flightTicks = reader.ReadByte();
                travel = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }
            SetControlledPhysics(npc);
        }
    }
}
