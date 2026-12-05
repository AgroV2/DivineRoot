using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Projectiles.Common;
using SantoItem = DivineRoot.Content.Items.Weapons.EspirituSanto;

namespace DivineRoot.Content.Projectiles.EspirituSanto
{
    public sealed class EspirituSantoHoldout : RangerHoldout
    {
        private const int MaxBolts = 3;
        private const int LoadTicks = 24;
        private const int ShotInterval = 5;
        private const int PulseTicks = 5;
        private const int OutlinePadding = 2;
        private const int RecoveryTicks = 24;
        private const int RuneMask = 7;
        private const int FrameHeight = 70;
        private const float RuneOrbitRadius = 40f;
        private const int WispInterval = 8;
        private const int WispLifetime = 36;
        private static readonly int[] NockPixels = { 41, 40, 38, 36, 33, 30, 28, 26, 34, 44, 39, 42, 40, 41 };

        private enum Phase { Empty, Loading, Ready, Burst, Recover }
        private readonly record struct LoadedArrow(float Speed, int Damage, float Knockback);
        private readonly LoadedArrow[] arrows = new LoadedArrow[MaxBolts];
        private readonly float[] orbitOffsets = new float[MaxBolts];
        private readonly RuneWisp[] wisps = new RuneWisp[6];
        private bool firstLoad = true;
        private int previousOrbitCount;
        private int nextWisp;
        private int wispCooldown;
        private int outlineTicks;

        private struct RuneWisp
        {
            public SantoRune Rune;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Rotation;
            public float Spin;
            public float Scale;
            public int TicksLeft;
        }

        private Phase State => (Phase)(int)Projectile.ai[0];
        private int Age => (int)Projectile.ai[1];
        private int RuneSequence { get => (int)Projectile.ai[2]; set => Projectile.ai[2] = value; }
        private int LoadedCount => RuneSequence >= 64 ? 3 : RuneSequence >= 8 ? 2 : RuneSequence > 0 ? 1 : 0;

        protected override int WeaponItemType => ModContent.ItemType<SantoItem>();
        protected override Vector2 GripOrigin => new Vector2(40f, 43f);
        protected override float RecoilRecovery => 0.58f;
        public override string Texture => "DivineRoot/Content/Projectiles/EspirituSanto/EspirituSantoFiring";

        protected override void UpdateHoldout()
        {
            if (outlineTicks > 0)
                outlineTicks--;

            if (HasInputAuthority)
                ReadControls();
            if (!Main.dedServ)
            {
                UpdateOrbitOffsets();
                UpdateRuneWisps();
            }

            Projectile.ai[1] = Math.Min(Age + 1, 240);
        }

        private void ReadControls()
        {
            bool held = Owner.controlUseItem || Main.mouseLeft;
            bool canFire = !Owner.CCed && !Owner.noItems;

            if (LoadedCount > 0 && canFire && !held && State is (Phase.Loading or Phase.Ready))
            {
                FireNextBolt();
                return;
            }

            switch (State)
            {
                case Phase.Empty:
                    if (CanReadInput && (firstLoad || held))
                        LoadArrow();
                    firstLoad = false;
                    if (!held && canFire && LoadedCount > 0)
                        FireNextBolt();
                    break;
                case Phase.Loading when Age >= LoadTicks:
                    SetPhase(Phase.Ready);
                    break;
                case Phase.Ready when CanReadInput && held && LoadedCount < MaxBolts:
                    LoadArrow();
                    break;
                case Phase.Burst when Age >= ShotInterval && canFire:
                    FireNextBolt();
                    break;
                case Phase.Recover when Age >= RecoveryTicks:
                    SetPhase(Phase.Empty);
                    break;
            }
        }

        protected override void OnRecoil()
        {
            if (Main.dedServ)
                return;

            outlineTicks = PulseTicks;
            SoundEngine.PlaySound(SoundID.Item5 with { Volume = 0.72f, Pitch = -0.20f, MaxInstances = 3 }, Projectile.Center);
        }

        private void LoadArrow()
        {
            if (Owner.HeldItem.ModItem is not SantoItem item ||
                !item.PickLoadAmmo(Owner, out float speed, out int damage, out float knockback))
                return;

            int slot = LoadedCount;
            arrows[slot] = new LoadedArrow(speed, damage, knockback);
            int rune = Main.rand.Next(1, SantoRunes.Count + 1);
            RuneSequence |= rune << (slot * 3);
            SetPhase(Phase.Loading);
        }

        private void FireNextBolt()
        {
            int count = LoadedCount;
            LoadedArrow arrow = arrows[0];
            Vector2 muzzle = WeaponPoint(new Vector2(108f, 35f));
            if (!Collision.CanHitLine(Owner.MountedCenter, 2, 2, muzzle, 2, 2))
                muzzle = Owner.MountedCenter;

            Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, Aim * arrow.Speed,
                ModContent.ProjectileType<EspirituSantoBolt>(), arrow.Damage, arrow.Knockback,
                Owner.whoAmI, (float)GetRune(0));

            Array.Copy(arrows, 1, arrows, 0, count - 1);
            RuneSequence >>= 3;
            KickBack(3.5f);
            SetPhase(LoadedCount > 0 ? Phase.Burst : Phase.Recover);
        }

        private void SetPhase(Phase phase)
        {
            Projectile.ai[0] = (int)phase;
            Projectile.ai[1] = 0;
            Projectile.netUpdate = true;
        }

        private SantoRune GetRune(int slot) => (SantoRune)((RuneSequence >> (slot * 3)) & RuneMask);

        private int CurrentFrame => State switch
        {
            Phase.Loading when LoadedCount == 1 => Math.Clamp(Age * 7 / LoadTicks, 0, 7),
            Phase.Loading or Phase.Ready => 7,
            Phase.Burst => Math.Clamp(9 + Age / 2, 9, 11),
            Phase.Recover => Math.Clamp(9 + Age / 2, 9, 13),
            _ => 0
        };

        private Vector2 BoltSeat(int slot) => new Vector2(NockPixels[State == Phase.Burst ? 7 : CurrentFrame] * 2f + 1f + slot * 5f, 35f - slot * 4f);

        private Vector2 BoltPosition(int slot)
        {
            Vector2 seat = BoltSeat(slot);
            if (State == Phase.Loading && slot == LoadedCount - 1)
            {
                float insert = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(Age / (LoadTicks * 0.82f), 0f, 1f));
                seat -= new Vector2(23f, -18f) * (1f - insert);
            }
            return WeaponPoint(seat);
        }

        protected override void PoseSupportArm()
        {
            Vector2 target = WeaponPoint(new Vector2(67f, 38f));
            if (State == Phase.Loading && LoadedCount > 0)
                target = BoltPosition(LoadedCount - 1);

            Vector2 arm = target - Owner.MountedCenter + new Vector2(-Facing * 3f, 3f * Owner.gravDir);
            var stretch = arm.LengthSquared() < 14f * 14f
                ? Player.CompositeArmStretchAmount.ThreeQuarters
                : Player.CompositeArmStretchAmount.Full;
            Owner.SetCompositeArmBack(true, stretch, arm.ToRotation() - MathHelper.PiOver2);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int frameIndex = CurrentFrame;
            Texture2D sheet = TextureAssets.Projectile[Type].Value;
            if (outlineTicks > 0)
            {
                Texture2D outline = ModContent.Request<Texture2D>(Texture + "Outline").Value;
                int paddedHeight = FrameHeight + OutlinePadding * 2;
                Rectangle outlineFrame = new Rectangle(0, frameIndex * paddedHeight, outline.Width, paddedHeight);
                float pulse = 0.68f * outlineTicks / PulseTicks;
                DrawWeapon(outline, outlineFrame, new Color(235, 27, 47) * pulse, OutlinePadding);
            }

            DrawWeapon(sheet, new Rectangle(0, frameIndex * FrameHeight, sheet.Width, FrameHeight), lightColor);
            SpriteEffects flip = Facing == -1 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            for (int slot = LoadedCount - 1; slot >= 0; slot--)
            {
                Texture2D bolt = EspirituSantoBolt.GetBoltTexture(GetRune(slot));
                Main.EntitySpriteDraw(bolt, BoltPosition(slot) - Main.screenPosition, null, Color.White,
                    AimAngle, new Vector2(2f, 9f), 1f, flip, 0);
            }

            DrawRuneOrbit();
            DrawRuneWisps();
            return false;
        }

        private void UpdateOrbitOffsets()
        {
            int count = LoadedCount;
            if (count < previousOrbitCount)
                Array.Copy(orbitOffsets, previousOrbitCount - count, orbitOffsets, 0, count);

            for (int slot = 0; slot < count; slot++)
            {
                float target = MathHelper.TwoPi * slot / count;
                orbitOffsets[slot] = slot >= previousOrbitCount ? target :
                    MathHelper.WrapAngle(orbitOffsets[slot] + MathHelper.WrapAngle(target - orbitOffsets[slot]) * 0.18f);
            }

            previousOrbitCount = count;
        }

        private void DrawRuneOrbit()
        {
            float angle = Main.GlobalTimeWrappedHourly * 2.4f;
            for (int slot = 0; slot < LoadedCount; slot++)
            {
                Vector2 offset = (angle + orbitOffsets[slot]).ToRotationVector2() * RuneOrbitRadius;
                SantoRunes.DrawOrbitalGlyph(GetRune(slot), Owner.MountedCenter + offset, 0.74f);
            }
        }

        private void UpdateRuneWisps()
        {
            int fadeRate = State is Phase.Burst or Phase.Recover ? 5 : 1;
            for (int i = 0; i < wisps.Length; i++)
            {
                ref RuneWisp wisp = ref wisps[i];
                if (wisp.TicksLeft <= 0)
                    continue;

                wisp.Position += wisp.Velocity;
                wisp.Velocity = wisp.Velocity.RotatedBy(wisp.Spin * 0.35f);
                wisp.Rotation += wisp.Spin;
                wisp.TicksLeft -= fadeRate;
            }

            if (State != Phase.Loading || LoadedCount == 0)
            {
                wispCooldown = 0;
                return;
            }

            if (wispCooldown > 0)
            {
                wispCooldown--;
                return;
            }

            wispCooldown = WispInterval - 1;
            float angle = Main.rand.NextFloat(MathHelper.TwoPi);
            wisps[nextWisp] = new RuneWisp
            {
                Rune = GetRune(Main.rand.Next(LoadedCount)),
                Position = WeaponPoint(new Vector2(Main.rand.NextFloat(54f, 99f), Main.rand.NextFloat(30f, 40f))),
                Velocity = angle.ToRotationVector2() * Main.rand.NextFloat(0.45f, 1.1f) - Vector2.UnitY * 0.28f,
                Rotation = Main.rand.NextFloat(-0.22f, 0.22f),
                Spin = Main.rand.NextFloat(-0.018f, 0.018f),
                Scale = Main.rand.NextFloat(0.65f, 0.83f),
                TicksLeft = WispLifetime
            };
            nextWisp = (nextWisp + 1) % wisps.Length;
        }

        private void DrawRuneWisps()
        {
            foreach (RuneWisp wisp in wisps)
            {
                if (wisp.TicksLeft <= 0)
                    continue;

                float fadeIn = MathHelper.Clamp((WispLifetime - wisp.TicksLeft + 1) / 4f, 0f, 1f);
                float fadeOut = MathHelper.Clamp(wisp.TicksLeft / 15f, 0f, 1f);
                float opacity = 0.5f * Math.Min(fadeIn, fadeOut);
                SantoRunes.DrawGlyph(wisp.Rune, wisp.Position, wisp.Rotation, wisp.Scale, opacity);
            }
        }
    }
}
