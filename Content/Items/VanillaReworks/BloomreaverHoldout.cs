using System;
using DivineRoot.Content.Projectiles.Common;
using Luminance.Common.Utilities;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.VanillaReworks
{
    public sealed class BloomreaverHoldout : MeleeHoldout, IPixelatedPrimitiveRenderer
    {
        private static readonly Color Pink = new(254, 97, 164, 0);
        internal static readonly Vector2 SwordGrip = new(14f, 79f);
        internal static readonly Vector2 SwordTip = new(48f, 7f);
        private readonly Vector2[] edgeTrail = new Vector2[16];
        private readonly Petal[] petals = new Petal[24];
        private float lastAngle;
        private float sweep;
        private int nextPetal;
        private int trailCount;
        private bool firedSeed;

        protected override int WeaponItemType => ItemID.Seedler;
        protected override bool UseLinearSwing => true;
        protected override bool FlipBladeOnRisingSwing => true;
        protected override Vector2 GripOrigin => SwordGrip;
        protected override Vector2 BladeTip => SwordTip;
        public override string Texture => BloomreaverRework.ArtPath;
        internal int SeedType { get; set; } = ProjectileID.SeedlerNut;

        private float Strength => MathF.Sin(MathHelper.Pi * Progress);
        private float Radius => Vector2.Distance(GripOrigin, BladeTip) * DrawScale;

        internal void ContinueSwing(Vector2 aim, int duration, float direction, float shotSpeed,
            int seedType, int damage, float knockback)
        {
            SeedType = seedType;
            BeginNextSwing(aim, duration, direction, shotSpeed, damage, knockback);
        }

        protected override void OnSwingReset()
        {
            firedSeed = false;
            sweep = 0f;
            trailCount = 0;
        }

        protected override void UpdateSwing()
        {
            if (HasInputAuthority && !firedSeed && HasCrossedAim)
            {
                firedSeed = true;
                Vector2 cursor = Main.MouseWorld;
                Vector2 aim = (cursor - Projectile.Center).SafeNormalize(Projectile.velocity);
                Vector2 launch = Projectile.Center + aim * (Radius * 0.5f);
                if (!Collision.CanHitLine(Owner.MountedCenter, 1, 1, launch, 1, 1))
                    launch = Owner.MountedCenter;

                int seedCount = Main.rand.NextBool(4) ? 2 : 1;
                Vector2 normal = new(-aim.Y, aim.X);
                for (int i = 0; i < seedCount; i++)
                {
                    Vector2 origin = launch + normal * (seedCount == 1 ? 0f : i == 0 ? -7f : 7f);
                    if (!Collision.CanHitLine(Owner.MountedCenter, 1, 1, origin, 1, 1))
                        origin = launch;
                    Vector2 velocity = (cursor - origin).SafeNormalize(aim) * Projectile.ai[2];
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), origin, velocity,
                        SeedType, Projectile.damage, Projectile.knockBack, Projectile.owner);
                }
            }

            if (Main.dedServ)
                return;

            float delta = MathHelper.WrapAngle(BladeAngle - lastAngle);
            lastAngle = BladeAngle;
            if (IsCutting && delta * SwingDirection > 0.015f)
            {
                sweep = Math.Min(1.45f, sweep + MathF.Abs(delta));
                int retained = Math.Min(trailCount, edgeTrail.Length - 1);
                Array.Copy(edgeTrail, 0, edgeTrail, 1, retained);
                edgeTrail[0] = WeaponPoint(BladeTip);
                trailCount = retained + 1;
                EmitPetals(delta);
            }

            for (int i = 0; i < petals.Length; i++)
            {
                ref Petal petal = ref petals[i];
                if (petal.Life <= 0)
                    continue;

                petal.Position += petal.Velocity;
                petal.Velocity = petal.Velocity * 0.94f + new Vector2(0f, 0.06f);
                petal.Rotation += petal.Twist;
                petal.Life--;
            }
        }

        private void EmitPetals(float delta)
        {
            Vector2 tip = WeaponPoint(BladeTip);
            Vector2 tangent = (BladeAngle + SwingDirection * MathHelper.PiOver2).ToRotationVector2();
            int count = MathF.Abs(delta) > 0.12f ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                petals[nextPetal] = new Petal
                {
                    Position = tip + Main.rand.NextVector2Circular(7f, 7f),
                    Velocity = tangent * Main.rand.NextFloat(0.9f, 3.4f) + Main.rand.NextVector2Circular(1.4f, 1.4f),
                    Rotation = Main.rand.NextFloat(MathHelper.TwoPi),
                    Twist = Main.rand.NextFloat(-0.16f, 0.16f),
                    Frame = Main.rand.Next(4),
                    Life = Main.rand.Next(12, 21)
                };
                nextPetal = (nextPetal + 1) % petals.Length;
            }
        }

        protected override void DrawSwingEffects(SpriteBatch batch)
        {
            if (sweep > 0.08f && Strength > 0.01f &&
                ShaderManager.TryGetShader("DivineRoot.BloomreaverSwing", out ManagedShader shader))
            {
                Texture2D pixel = TextureAssets.MagicPixel.Value;
                batch.PrepareForShaders();
                try
                {
                    shader.TrySetParameter("Time", Main.GlobalTimeWrappedHourly);
                    shader.TrySetParameter("Strength", Strength);
                    shader.TrySetParameter("Sweep", sweep);
                    shader.TrySetParameter("Direction", (float)SwingDirection);
                    shader.Apply();
                    batch.Draw(pixel, Projectile.Center - Main.screenPosition, null, Color.White, BladeAngle,
                        pixel.Size() * 0.5f, new Vector2(Radius * 2.44f) / pixel.Size(), SpriteEffects.None, 0f);
                }
                finally
                {
                    batch.ResetToDefault();
                }
            }

            Texture2D atlas = ModContent.Request<Texture2D>(BloomreaverRework.ArtPath + "EffectsAtlas").Value;
            foreach (Petal petal in petals)
            {
                if (petal.Life <= 0)
                    continue;

                Rectangle frame = new(petal.Frame * 16, 0, 16, 16);
                float opacity = Math.Min(1f, petal.Life / 7f) * MathHelper.Clamp((1f - Progress) * 6f, 0f, 1f);
                batch.Draw(atlas, petal.Position - Main.screenPosition, frame, Color.White * opacity, petal.Rotation,
                    new Vector2(8f), 0.8f, SpriteEffects.None, 0f);
            }
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            if (Strength <= 0.01f || trailCount < 3)
                return;

            PrimitiveRenderer.RenderTrail(new ArraySegment<Vector2>(edgeTrail, 0, trailCount), new PrimitiveSettings(
                t => (2.2f - 1.7f * t) * Strength, t => Pink * (Strength * (1f - t) * 0.52f),
                Pixelate: true), 24);
        }

        private struct Petal
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Rotation;
            public float Twist;
            public int Frame;
            public int Life;
        }
    }
}
