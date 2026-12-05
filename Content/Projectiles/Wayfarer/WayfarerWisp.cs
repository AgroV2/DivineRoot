using System;
using System.IO;
using DivineRoot.Content.Buffs;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Wayfarer
{
    public sealed class WayfarerWisp : ModProjectile, IPixelatedPrimitiveRenderer
    {
        private enum FlightPhase { Orbit, Windup, Dive, Return }

        private const int OrbitPeriod = 62;
        private const int WindupTicks = 8;
        private const int DiveTicks = 14;
        private const int ReturnTicks = 19;
        private const int FlightFrames = 6;
        private const int DiveFrames = 2;
        private const int TrailSamples = 12;
        private const float MaxTrailStep = 34f;
        private const float Range = 240f;
        private const float HardLeash = 420f;

        private int orbitClock;
        private bool spentHit;
        private bool hasDiveSegment;
        private Vector2 previousCenter;
        private Vector2 returnStart;
        private Vector2 returnHandle;
        private FlightPhase renderedPhase;
        private readonly Vector2[] trailPoints = new Vector2[TrailSamples + 1];

        private FlightPhase Phase => (FlightPhase)(int)Projectile.ai[0];
        private ref float Age => ref Projectile.ai[1];
        private int TargetIndex => (int)Projectile.ai[2] - 1;

        public override void SetStaticDefaults()
        {
            Main.projPet[Type] = true;
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
            ProjectileID.Sets.MinionSacrificable[Type] = true;
            ProjectileID.Sets.TrailCacheLength[Type] = TrailSamples;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.minion = true;
            Projectile.minionSlots = 1f;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.timeLeft = 2;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
        }

        private bool CanStrike => Phase == FlightPhase.Dive && hasDiveSegment && !spentHit;

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanCutTiles() => false;
        public override bool MinionContactDamage() => true;
        public override bool? CanDamage() => CanStrike ? null : false;
        public override bool? CanHitNPC(NPC target) => CanStrike ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (!hasDiveSegment)
                return false;

            Vector2 target = new(targetHitbox.X, targetHitbox.Y);
            Vector2 size = new(targetHitbox.Width, targetHitbox.Height);
            float contact = 0f;
            return Collision.CheckAABBvLineCollision(target, size, previousCenter, Projectile.Center, 12f, ref contact) &&
                Collision.CanHitLine(previousCenter, 1, 1, target, targetHitbox.Width, targetHitbox.Height);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            spentHit = true;
            if (Projectile.owner == Main.myPlayer)
                Projectile.netUpdate = true;

            if (!Main.dedServ)
            {
                Vector2 impact = previousCenter + Projectile.velocity.SafeNormalize(Vector2.UnitX) *
                    MathHelper.Clamp(Vector2.Distance(previousCenter, target.Center), 0f, Projectile.velocity.Length());
                for (int i = 0; i < 6; i++)
                {
                    Vector2 drift = -Projectile.velocity * 0.06f + Main.rand.NextVector2Circular(2.5f, 2.5f);
                    Dust fleck = Dust.NewDustPerfect(impact, DustID.TintableDustLighted, drift,
                        newColor: i % 2 == 0 ? new Color(144, 222, 212) : new Color(218, 241, 212), Scale: 0.8f);
                    fleck.noGravity = true;
                }
            }
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            bool controlsWisp = Main.myPlayer == Projectile.owner;
            if (!owner.active || owner.dead)
            {
                Projectile.Kill();
                return;
            }

            hasDiveSegment = false;
            if (controlsWisp && !owner.HasBuff(ModContent.BuffType<WayfarerWispsBuff>()))
                return;

            Projectile.timeLeft = 2;
            orbitClock = (orbitClock + 1) % (OrbitPeriod * 12);
            Vector2 slot = GetOrbitSlot(owner, out int launchTick, out int groupTick);
            previousCenter = Projectile.Center;

            if (Vector2.DistanceSquared(owner.Center, Projectile.Center) > HardLeash * HardLeash)
            {
                Projectile.Center = slot;
                Projectile.velocity = Vector2.Zero;
                Array.Clear(Projectile.oldPos, 0, Projectile.oldPos.Length);
                if (controlsWisp)
                    ChangePhase(FlightPhase.Orbit);
                return;
            }

            switch (Phase)
            {
                case FlightPhase.Orbit:
                    Projectile.Center = Vector2.Lerp(Projectile.Center, slot, 0.27f);
                    if (controlsWisp && groupTick == launchTick)
                    {
                        int target = FindTarget(owner);
                        if (target >= 0)
                            ChangePhase(FlightPhase.Windup, target);
                    }
                    break;
                case FlightPhase.Windup:
                    WindUp(owner, slot, controlsWisp);
                    break;
                case FlightPhase.Dive:
                    Dive(controlsWisp);
                    break;
                case FlightPhase.Return:
                    ReturnToOrbit(slot, controlsWisp);
                    break;
            }

            if (renderedPhase != Phase)
            {
                if (Phase == FlightPhase.Dive && !Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.23f, Pitch = 0.65f, PitchVariance = 0.13f },
                        Projectile.Center);
                renderedPhase = Phase;
            }
            if (!Main.dedServ)
                Lighting.AddLight(Projectile.Center, 0.07f, 0.19f, 0.21f);
        }

        private Vector2 GetOrbitSlot(Player owner, out int launchTick, out int groupTick)
        {
            int rank = 0;
            int count = 0;
            WayfarerWisp leader = this;
            foreach (Projectile other in Main.ActiveProjectiles)
            {
                if (other.owner != Projectile.owner || other.ModProjectile is not WayfarerWisp wisp)
                    continue;
                count++;
                if (other.identity < Projectile.identity)
                    rank++;
                if (other.identity < leader.Projectile.identity)
                    leader = wisp;
            }

            count = Math.Max(count, 1);
            int clock = leader.orbitClock + (leader.Projectile.whoAmI > Projectile.whoAmI ? 1 : 0);
            groupTick = clock % OrbitPeriod;
            launchTick = (10 + rank * OrbitPeriod / count) % OrbitPeriod;
            float angle = clock * (MathHelper.TwoPi / (OrbitPeriod * 2)) + rank * MathHelper.TwoPi / count;
            float radius = 36f + Math.Min(count - 1, 5) * 2f;
            Vector2 center = owner.Center + new Vector2(0f, -13f);
            Vector2 offset = new(MathF.Cos(angle) * radius, MathF.Sin(angle) * 20f);
            Vector2 slot = center + offset;
            if (!Collision.CanHitLine(owner.Center, 1, 1, slot, 1, 1))
                slot = center;
            return slot;
        }

        private int FindTarget(Player owner)
        {
            if (owner.HasMinionAttackTargetNPC && CanTarget(owner, Main.npc[owner.MinionAttackTargetNPC]))
                return owner.MinionAttackTargetNPC;

            Span<int> claims = stackalloc int[Main.maxNPCs];
            claims.Clear();
            foreach (Projectile other in Main.ActiveProjectiles)
            {
                if (other == Projectile || other.owner != Projectile.owner || other.ModProjectile is not WayfarerWisp wisp)
                    continue;
                if (wisp.TargetIndex >= 0 && wisp.Phase is FlightPhase.Windup or FlightPhase.Dive)
                    claims[wisp.TargetIndex]++;
            }

            int target = -1;
            float bestScore = float.PositiveInfinity;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!CanTarget(owner, npc))
                    continue;
                float score = Vector2.DistanceSquared(Projectile.Center, npc.Center) + claims[npc.whoAmI] * 36000f;
                if (score >= bestScore)
                    continue;

                bestScore = score;
                target = npc.whoAmI;
            }
            return target;
        }

        private bool CanTarget(Player owner, NPC npc) =>
            npc.CanBeChasedBy(Projectile) && Vector2.DistanceSquared(owner.Center, npc.Center) < Range * Range &&
            Collision.CanHitLine(Projectile.Center, 1, 1, npc.position, npc.width, npc.height);

        private void WindUp(Player owner, Vector2 slot, bool controlsWisp)
        {
            NPC target = Main.npc[TargetIndex];
            Vector2 toTarget = target.Center - Projectile.Center;
            Vector2 back = slot - toTarget.SafeNormalize(Vector2.UnitX) * 13f;
            if (!Collision.CanHitLine(slot, 1, 1, back, 1, 1))
                back = slot;
            Projectile.Center = Vector2.Lerp(Projectile.Center, back, 0.3f);
            if (++Age < WindupTicks || !controlsWisp)
                return;

            if (!CanTarget(owner, target))
            {
                BeginReturn();
                return;
            }

            toTarget = target.Center - Projectile.Center;
            float leadTicks = MathHelper.Clamp(toTarget.Length() / 22f, 0f, 5f);
            Vector2 lead = toTarget + target.velocity * leadTicks;
            float speed = MathHelper.Clamp((lead.Length() + 23f) / (DiveTicks - 2), 12f, 27f);
            Projectile.velocity = lead.SafeNormalize(Vector2.UnitX) * speed;
            spentHit = false;
            ChangePhase(FlightPhase.Dive, TargetIndex);
        }

        private void Dive(bool controlsWisp)
        {
            if (Age >= DiveTicks)
            {
                if (controlsWisp)
                    BeginReturn();
                return;
            }

            Vector2 step = Projectile.velocity;
            Vector2 next = Projectile.Center + step;
            if (!Collision.CanHitLine(Projectile.Center, 1, 1, next, 1, 1))
            {
                Age = DiveTicks - 1;
                do
                {
                    step *= 0.5f;
                    next = Projectile.Center + step;
                } while (step.LengthSquared() >= 1f &&
                    !Collision.CanHitLine(Projectile.Center, 1, 1, next, 1, 1));

                if (step.LengthSquared() < 1f)
                {
                    if (controlsWisp)
                        BeginReturn();
                    return;
                }
            }

            Projectile.Center = next;
            hasDiveSegment = true;
            Age++;
        }

        private void BeginReturn()
        {
            returnStart = Projectile.Center;
            returnHandle = returnStart + Projectile.velocity.SafeNormalize(Vector2.Zero) * 34f + new Vector2(0f, -25f);
            Projectile.velocity = Vector2.Zero;
            ChangePhase(FlightPhase.Return);
        }

        private void ReturnToOrbit(Vector2 slot, bool controlsWisp)
        {
            float t = MathHelper.Clamp(++Age / ReturnTicks, 0f, 1f);
            Vector2 outbound = Vector2.Lerp(returnStart, returnHandle, t);
            Vector2 inbound = Vector2.Lerp(returnHandle, slot, t);
            Projectile.Center = Vector2.Lerp(outbound, inbound, t);
            if (t >= 1f && controlsWisp)
                ChangePhase(FlightPhase.Orbit);
        }

        private void ChangePhase(FlightPhase phase, int target = -1)
        {
            Projectile.ai[0] = (float)phase;
            Projectile.ai[1] = 0f;
            Projectile.ai[2] = target + 1;
            Projectile.netUpdate = true;
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(spentHit);
            bool returning = Phase == FlightPhase.Return;
            writer.Write(returning);
            if (returning)
            {
                writer.Write(returnStart.X);
                writer.Write(returnStart.Y);
                writer.Write(returnHandle.X);
                writer.Write(returnHandle.Y);
            }
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            spentHit = reader.ReadBoolean();
            if (reader.ReadBoolean())
            {
                returnStart = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                returnHandle = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            if (Phase is not (FlightPhase.Dive or FlightPhase.Return))
                return;

            bool diving = Phase == FlightPhase.Dive;
            float returnFade = 1f - MathHelper.Clamp(Age / ReturnTicks, 0f, 1f);
            float maxLength = diving ? 94f : MathHelper.Lerp(46f, 84f, returnFade);
            int samples = diving ? Math.Min((int)Age, TrailSamples) : TrailSamples;
            int count = CollectTrailPoints(samples, maxLength);
            if (count < 3)
                return;

            var path = new ArraySegment<Vector2>(trailPoints, 0, count);
            PrimitiveRenderer.RenderTrail(path, new PrimitiveSettings(WakeWidth, WakeColor, Pixelate: true), 18);
            PrimitiveRenderer.RenderTrail(path, new PrimitiveSettings(FilamentWidth, FilamentColor, Pixelate: true), 18);
        }

        private int CollectTrailPoints(int samples, float remainingLength)
        {
            Vector2 last = Projectile.Center;
            Vector2 halfSize = Projectile.Size * 0.5f;
            trailPoints[0] = last;
            int count = 1;

            for (int i = 0; i < samples; i++)
            {
                Vector2 oldPosition = Projectile.oldPos[i];
                if (oldPosition == Vector2.Zero)
                    break;

                Vector2 next = oldPosition + halfSize;
                Vector2 segment = next - last;
                float lengthSquared = segment.LengthSquared();
                if (lengthSquared < 0.25f)
                    continue;
                if (lengthSquared > MaxTrailStep * MaxTrailStep)
                    break;

                float length = MathF.Sqrt(lengthSquared);
                if (length >= remainingLength)
                {
                    trailPoints[count++] = last + segment * (remainingLength / length);
                    break;
                }

                trailPoints[count++] = next;
                remainingLength -= length;
                last = next;
            }

            return count;
        }

        private float ReturnStrength => Phase == FlightPhase.Dive ? 1f :
            0.65f * (1f - MathHelper.Clamp(Age / ReturnTicks, 0f, 1f));

        private float WakeWidth(float completion)
        {
            float taper = 1f - completion;
            float width = Phase == FlightPhase.Dive ? 5.1f : 3.4f;
            return 0.35f + width * taper * taper;
        }

        private Color WakeColor(float completion)
        {
            float taper = 1f - completion;
            return Color.Lerp(new Color(62, 180, 176), new Color(31, 85, 116), completion) *
                (0.48f * taper * ReturnStrength);
        }

        private static float FilamentWidth(float completion)
        {
            float taper = 1f - completion;
            return 0.15f + 1.45f * taper * taper;
        }

        private Color FilamentColor(float completion)
        {
            float taper = 1f - completion;
            float crest = 0.86f + 0.14f * MathF.Sin(completion * 14f - orbitClock * 0.42f);
            return Color.Lerp(new Color(222, 248, 215), new Color(79, 182, 183), completion) *
                (0.88f * taper * taper * crest * ReturnStrength);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            int height = texture.Height / (FlightFrames + DiveFrames);
            bool diving = Phase == FlightPhase.Dive;
            int frame = diving ? FlightFrames + (Age >= 4f ? 1 : 0) :
                (orbitClock / 5 + Projectile.identity) % FlightFrames;
            float tilt = diving ? Projectile.velocity.ToRotation() :
                MathHelper.Clamp((Projectile.Center.X - previousCenter.X) * 0.05f, -0.35f, 0.35f);
            Color tint = Color.Lerp(lightColor, Color.White, Phase == FlightPhase.Windup ? 0.9f : 0.78f);
            Rectangle source = new(0, frame * height, texture.Width, height);
            Main.EntitySpriteDraw(texture, (Projectile.Center - Main.screenPosition).Floor(), source, tint, tilt,
                new Vector2(texture.Width * 0.5f, height * 0.5f), 1f, SpriteEffects.None, 0);
            return false;
        }
    }
}
