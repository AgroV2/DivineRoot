using System;
using System.Collections.Generic;
using DivineRoot.Content.Buffs;
using DivineRoot.Content.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.CrimerianHydra
{
    public sealed class CrimerianHydraHead : ModProjectile
    {
        private const float SegmentStep = 10f;
        private const int HeadsPerFan = 5;
        private const int HeadsPerRow = 4;
        private const float HeadTurnSpeed = 0.20f;
        private const int ShotInterval = 66;
        private const int RoarDuration = 20;
        private const int WindupTicks = 10;
        private const int RecoilTicks = 14;
        private const int EmergenceTicks = 18;
        private const int TearTick = 4;
        private const float ColumnSpacing = 102f;
        private const float RowSpacing = 114f;
        private const int ClearanceWidth = 50;
        private const int ClearanceHeight = 40;
        private static readonly Vector2 ClearanceHalfSize = new(ClearanceWidth * 0.5f, ClearanceHeight * 0.5f);
        private static readonly Vector2 HeadPivot = new(8f, 26f);
        private static readonly Vector2 JawPivot = new(26f, 27f);
        private int branchIndex;
        private float? headAngle;
        private int shotCooldown = 12;
        private int roarTicks;
        private int markedTargetIndex = -1;
        private int passiveTargetIndex = -1;
        private int blockedTicks;
        private int windupTargetIndex = -1;
        private float? lastFoldedHeight;

        internal int PassiveTargetIndex => passiveTargetIndex;
        private ref float AttackFrame => ref Projectile.ai[0];
        private ref float EmergenceAge => ref Projectile.ai[1];

        public override void SetStaticDefaults()
        {
            Main.projPet[Type] = true;
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
            ProjectileID.Sets.MinionSacrificable[Type] = true;
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
            ProjectileID.Sets.DontAttachHideToAlpha[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 54;
            Projectile.height = 40;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.minion = true;
            Projectile.minionSlots = 1f;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.hide = true;
            Projectile.netImportant = true;
            Projectile.timeLeft = 2;
        }

        public override bool? CanDamage() => false;
        public override bool? CanCutTiles() => false;
        public override bool ShouldUpdatePosition() => false;

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
            List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
        {
            behindNPCs.Add(index);
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead)
            {
                Projectile.Kill();
                return;
            }

            if (Main.myPlayer == Projectile.owner && !owner.HasBuff(ModContent.BuffType<CrimerianHydraBuff>()))
                return;

            Projectile.timeLeft = 2;
            branchIndex = 0;
            int headCount = 0;
            foreach (Projectile other in Main.ActiveProjectiles)
            {
                if (other.owner != Projectile.owner || other.type != Type)
                    continue;

                headCount++;
                if (other.identity < Projectile.identity)
                    branchIndex++;
            }

            int row = branchIndex / HeadsPerRow;
            int headInRow = branchIndex % HeadsPerRow;
            int rowCount = Math.Min(HeadsPerRow, headCount - row * HeadsPerRow);
            float fanPosition = rowCount <= 1 ? 0.5f : headInRow / (float)(rowCount - 1);
            int facing = owner.direction;
            float column = headInRow - (rowCount - 1) * 0.5f;
            float fanRise = 56f + 19f * (1f - MathF.Abs(fanPosition * 2f - 1f)) + row * RowSpacing;
            Vector2 root = ClotCenter(owner);
            Vector2 slot = new((column * ColumnSpacing - 12f) * facing, -fanRise);
            Projectile.Center = FitFormationSlot(root, slot, row > 0);
            float restingTilt = MathHelper.Lerp(0.15f, -0.2f, fanPosition);
            float idleAngle = (restingTilt + MathF.Sin(IdlePhase(0.06f)) * 0.14f) * facing;
            if (facing == -1)
                idleAngle += MathHelper.Pi;

            CrimerianHydraPlayer targeting = owner.GetModPlayer<CrimerianHydraPlayer>();
            NPC? markedTarget = targeting.GetMarkedTarget();
            UpdateMark(markedTarget);
            NPC? target = markedTarget ?? targeting.GetPassiveTarget(this, ref passiveTargetIndex, ref blockedTicks);
            Vector2 aimPoint = target == null ? Projectile.Center : PredictAimPoint(target, Projectile.Center);
            Vector2 toTarget = aimPoint - Projectile.Center;
            float desiredAngle = toTarget.LengthSquared() > 1f ? toTarget.ToRotation() : idleAngle;
            UpdateHeadAim(idleAngle, desiredAngle);
            UpdateAttack(target, aimPoint, desiredAngle, headCount);
            AdvanceEmergence(owner);
        }

        private Vector2 FitFormationSlot(Vector2 root, Vector2 slot, bool upperRow)
        {
            Vector2 desired = root + slot;
            float foldedHeight = slot.Y;
            if (Collision.SolidCollision(desired - ClearanceHalfSize, ClearanceWidth, ClearanceHeight)
                || !Collision.CanHitLine(root, 1, 1, desired, 1, 1))
            {
                Vector2 sweep = new(desired.X, root.Y);
                Vector2 lift = Collision.TileCollision(sweep - new Vector2(3f, ClearanceHeight * 0.5f),
                    new Vector2(0f, slot.Y), 6, ClearanceHeight, fallThrough: true, fall2: true);
                foldedHeight = MathHelper.Clamp(lift.Y, slot.Y, 0f);

                float offset = upperRow ? MathF.Sign(slot.X) * ColumnSpacing * 0.5f : 0f;
                if (upperRow && foldedHeight - slot.Y > 38f &&
                    HasHeadRoom(root, new Vector2(desired.X + offset, root.Y + foldedHeight)))
                    desired.X += offset;

                bool found = false;
                for (int step = 0; step <= 5; step++)
                {
                    float height = MathHelper.Lerp(foldedHeight, 0f, step / 5f);
                    if (HasHeadRoom(root, new Vector2(desired.X, root.Y + height)))
                    {
                        foldedHeight = height;
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    float blockedX = desired.X;
                    desired.X = root.X;
                    foldedHeight = 0f;
                    for (int step = 1; step <= 4; step++)
                    {
                        float x = MathHelper.Lerp(blockedX, root.X, step / 5f);
                        if (!HasHeadRoom(root, new Vector2(x, root.Y)))
                            continue;

                        desired.X = x;
                        break;
                    }
                }
            }

            float previous = lastFoldedHeight ?? foldedHeight;
            float eased = MathHelper.Lerp(previous, foldedHeight, 0.26f);
            if (MathF.Abs(eased - foldedHeight) < 0.5f || !HasHeadRoom(root, new Vector2(desired.X, root.Y + eased)))
                eased = foldedHeight;
            lastFoldedHeight = eased;
            return new Vector2(desired.X, root.Y + eased);
        }

        private static bool HasHeadRoom(Vector2 root, Vector2 position) =>
            !Collision.SolidCollision(position - ClearanceHalfSize, ClearanceWidth, ClearanceHeight)
            && Collision.CanHitLine(root, 1, 1, position, 1, 1);

        private static Vector2 PredictAimPoint(NPC target, Vector2 origin)
        {
            Vector2 center = target.Center;
            Vector2 displacement = center - origin;
            Vector2 motion = target.velocity;
            float speed = BloodBrimstoneOrb.TravelSpeed;
            float c = displacement.LengthSquared();
            float b = 2f * Vector2.Dot(displacement, motion);
            float a = motion.LengthSquared() - speed * speed;
            float discriminant = b * b - 4f * a * c;
            if (c < 1f || discriminant < 0f)
                return center;

            float denominator = MathF.Sqrt(discriminant) - b;
            if (denominator <= 0.001f)
                return center;

            float interceptTicks = Math.Min(2f * c / denominator, 50f);
            Vector2 predicted = center + motion * interceptTicks;
            return Collision.CanHitLine(origin, 1, 1, predicted, 1, 1) ? predicted : center;
        }

        private float IdlePhase(float speed) =>
            (float)(Main.GameUpdateCount % 216000UL) * speed * (1f + Projectile.identity % 5 * 0.095f)
            + Projectile.identity * 1.93f;

        private void AdvanceEmergence(Player owner)
        {
            if (EmergenceAge >= EmergenceTicks)
                return;

            EmergenceAge++;
            if (EmergenceAge != TearTick || Main.dedServ)
                return;

            Vector2 root = ClotCenter(owner);
            Vector2 outward = (Projectile.Center - root).SafeNormalize(-Vector2.UnitY);
            for (int i = -4; i <= 4; i++)
                BloodBrimstoneOrb.EmitEmber(root + outward * 7f,
                    outward.RotatedBy(i * 0.22f) * (3.2f - Math.Abs(i) * 0.37f), 0.9f);
        }

        private void UpdateMark(NPC? markedTarget)
        {
            if (roarTicks > 0)
                roarTicks--;

            int index = markedTarget?.whoAmI ?? -1;
            if (index == markedTargetIndex)
                return;

            markedTargetIndex = index;
            if (markedTarget == null)
                return;

            roarTicks = RoarDuration;
            shotCooldown = Math.Max(shotCooldown, RoarDuration + branchIndex % HeadsPerFan * 3);
            if (AttackFrame > 0f && Main.myPlayer == Projectile.owner)
                SetAttackFrame(0f);
            if (Main.dedServ)
                return;

            if (branchIndex == 0)
            {
                Vector2 radius = new(markedTarget.width * 0.55f + 7f, markedTarget.height * 0.55f + 7f);
                for (int i = 0; i < 12; i++)
                {
                    Vector2 outward = (MathHelper.TwoPi * i / 12f).ToRotationVector2();
                    BloodBrimstoneOrb.EmitEmber(markedTarget.Center + outward * radius, outward * 1.8f, 1f);
                }
            }
        }

        private void UpdateHeadAim(float idleAngle, float desiredAngle)
        {
            float angle = headAngle ?? idleAngle;
            float turn = MathHelper.WrapAngle(desiredAngle - angle);
            angle = MathHelper.WrapAngle(angle + MathHelper.Clamp(turn, -HeadTurnSpeed, HeadTurnSpeed));
            headAngle = angle;

            Projectile.spriteDirection = MathF.Cos(angle) < 0f ? -1 : 1;
            Projectile.rotation = Projectile.spriteDirection == -1 ? MathHelper.WrapAngle(angle - MathHelper.Pi) : angle;
        }

        private void UpdateAttack(NPC? target, Vector2 aimPoint, float desiredAngle, int headCount)
        {
            if (shotCooldown > 0)
                shotCooldown--;

            if (AttackFrame < 0f)
            {
                AttackFrame++;
                return;
            }

            if (Main.myPlayer != Projectile.owner)
            {
                if (AttackFrame > 1f)
                    AttackFrame--;
                return;
            }

            if (target == null || (AttackFrame > 0f && target.whoAmI != windupTargetIndex))
            {
                if (AttackFrame > 0f)
                    SetAttackFrame(0f);
                return;
            }

            if (AttackFrame > 1f)
            {
                AttackFrame--;
                return;
            }

            float angle = headAngle.GetValueOrDefault();
            bool aligned = MathF.Abs(MathHelper.WrapAngle(desiredAngle - angle)) <= 0.16f;
            if (!aligned || !Collision.CanHitLine(Projectile.Center, 1, 1, aimPoint, 1, 1))
            {
                if (AttackFrame > 0f)
                    SetAttackFrame(0f);
                return;
            }

            if (AttackFrame == 0f)
            {
                if (shotCooldown == 0)
                {
                    windupTargetIndex = target.whoAmI;
                    SetAttackFrame(WindupTicks);
                }
                return;
            }

            Vector2 toTarget = aimPoint - Projectile.Center;
            Vector2 direction = toTarget.SafeNormalize(angle.ToRotationVector2());
            float mouthOffset = MathHelper.Clamp(Vector2.Distance(Projectile.Center, target.Center) - 4f, 0f, 42f);
            Vector2 mouth = Projectile.Center + direction * mouthOffset;
            if (!Collision.CanHitLine(Projectile.Center, 1, 1, mouth, 1, 1))
                mouth = Projectile.Center;
            Vector2 velocity = (PredictAimPoint(target, mouth) - mouth).SafeNormalize(direction) * BloodBrimstoneOrb.TravelSpeed;
            Projectile.NewProjectile(Projectile.GetSource_FromAI(), mouth, velocity,
                ModContent.ProjectileType<BloodBrimstoneOrb>(), Projectile.damage, 1f, Projectile.owner, headCount);
            shotCooldown = ShotInterval - WindupTicks + branchIndex % HeadsPerFan * 2;
            SetAttackFrame(-RecoilTicks);
        }

        private void SetAttackFrame(float frame)
        {
            AttackFrame = frame;
            Projectile.netUpdate = true;
        }

        private static Vector2 ClotCenter(Player owner) =>
            owner.MountedCenter + new Vector2(-14f * owner.direction, -4f + owner.gfxOffY);

        public override bool PreDraw(ref Color lightColor)
        {
            Player owner = Main.player[Projectile.owner];
            int facing = owner.direction;
            Vector2 root = ClotCenter(owner);
            Vector2 connection = root + new Vector2(-3f * facing, -4f);
            float charge = AttackFrame > 0 ? (WindupTicks + 1f - AttackFrame) / WindupTicks : 0f;
            float recoil = AttackFrame < 0 ? -AttackFrame / RecoilTicks : 0f;
            Vector2 aim = headAngle.GetValueOrDefault().ToRotationVector2();
            float snap = recoil * recoil * 10f - MathF.Sin(recoil * MathHelper.Pi) * 5f;
            float calm = 1f - MathF.Max(charge, recoil);
            float sway = MathF.Sin(IdlePhase(0.043f)) * 3.8f + MathF.Sin(IdlePhase(0.097f) + 1f) * 1.6f;
            float bob = MathF.Sin(IdlePhase(0.058f) - 1.2f) * 5f;
            Vector2 settled = Projectile.Center + new Vector2(sway * facing, bob) * calm + aim * (snap - 8f * charge * charge);
            float emerge = MathHelper.Clamp((EmergenceAge - TearTick) / (EmergenceTicks - (float)TearTick), 0f, 1f);
            float rise = 1f - (1f - emerge) * (1f - emerge) * (1f - emerge);
            float tear = 1f - MathHelper.Clamp(MathF.Abs(EmergenceAge - TearTick) / 5f, 0f, 1f);
            Vector2 headPosition = Vector2.Lerp(connection, settled, rise);
            float bendSway = MathF.Sin(IdlePhase(0.046f) - 1.4f) * 8f * rise;
            Vector2 curve = connection + new Vector2((-7f + bendSway) * facing, (headPosition.Y - connection.Y) * 0.55f);
            Texture2D segment = ModContent.Request<Texture2D>(Texture + "Segment").Value;
            if (rise > 0f)
                DrawNeck(segment, connection, curve, headPosition, recoil, facing);

            SpriteEffects flip = facing == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            if (branchIndex == 0)
            {
                Texture2D clot = ModContent.Request<Texture2D>(Texture + "Clot").Value;
                float swell = tear;
                foreach (Projectile other in Main.ActiveProjectiles)
                {
                    if (other.owner == Projectile.owner && other.type == Type)
                        swell = MathF.Max(swell, 1f - MathHelper.Clamp(MathF.Abs(other.ai[1] - TearTick) / 5f, 0f, 1f));
                }
                DrawPart(clot, root, clot.Size() * 0.5f, 0f, new Vector2(1f + swell * 0.19f, 1f - swell * 0.14f), flip);
            }

            if (EmergenceAge < TearTick)
                return false;

            Texture2D head = TextureAssets.Projectile[Type].Value;
            Vector2 pivot = HeadPivot;
            SpriteEffects headFlip = SpriteEffects.None;
            if (Projectile.spriteDirection == -1)
            {
                pivot.X = head.Width - pivot.X;
                headFlip = SpriteEffects.FlipHorizontally;
            }

            float roar = MathF.Sin(roarTicks / (float)RoarDuration * MathHelper.Pi);
            float jawOpen = MathF.Max(roar * 0.18f + tear * 0.28f, charge * 0.37f + recoil * 0.15f);
            Vector2 headScale = new(0.42f + rise * 0.58f, 0.46f + rise * 0.54f + tear * 0.19f);
            if (jawOpen <= 0.01f)
            {
                DrawPart(head, headPosition, pivot, Projectile.rotation, headScale, headFlip);
                return false;
            }

            int headFacing = Projectile.spriteDirection == -1 ? -1 : 1;
            Vector2 jawPivot = JawPivot;
            if (headFacing == -1)
                jawPivot.X = head.Width - jawPivot.X;

            Vector2 jawPosition = headPosition + ((jawPivot - pivot) * headScale).RotatedBy(Projectile.rotation);
            if (charge > 0f)
            {
                CrimerianBloodfireVisuals.Draw(jawPosition + aim * 4f, aim.ToRotation(),
                    Main.GlobalTimeWrappedHourly * 12f, charge * 0.82f, 0.32f + charge * 0.28f, 0f);
            }

            Texture2D jaw = ModContent.Request<Texture2D>(Texture + "Jaw").Value;
            Texture2D crown = ModContent.Request<Texture2D>(Texture + "Upper").Value;
            DrawPart(jaw, jawPosition, jawPivot, Projectile.rotation + jawOpen * headFacing, headScale, headFlip);
            DrawPart(crown, headPosition, pivot, Projectile.rotation, headScale, headFlip);
            return false;
        }

        private static void DrawNeck(Texture2D texture, Vector2 start, Vector2 bend, Vector2 end, float recoil, int facing)
        {
            float longest = MathF.Max(Vector2.Distance(start, bend), Vector2.Distance(bend, end));
            int count = Math.Max(1, (int)MathF.Ceiling((2f * longest + recoil * 44f) / SegmentStep));
            Vector2 previous = start;
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)count;
                Vector2 point = Vector2.Lerp(Vector2.Lerp(start, bend, t), Vector2.Lerp(bend, end, t), t);
                float wave = MathF.Max(0f, 1f - MathF.Abs(t - recoil) * 4f);
                point.X += MathF.Sin(t * MathHelper.Pi) * wave * recoil * 11f * facing;
                Vector2 step = point - previous;
                Vector2 center = (point + previous) * 0.5f;
                DrawPart(texture, center, texture.Size() * 0.5f, step.ToRotation(), Vector2.One, SpriteEffects.None);
                previous = point;
            }
        }

        private static void DrawPart(Texture2D texture, Vector2 position, Vector2 origin, float rotation,
            Vector2 scale, SpriteEffects effects)
        {
            Point tile = position.ToTileCoordinates();
            Color ambient = Lighting.GetColor(tile.X, tile.Y);
            Color color = Color.Lerp(ambient, Color.White, 0.28f);
            Main.EntitySpriteDraw(texture, position - Main.screenPosition, null, color, rotation, origin, scale, effects, 0);
        }
    }
}
