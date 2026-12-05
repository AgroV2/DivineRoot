using System;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.BrambleBell
{
    public sealed class BramblePod : ModProjectile, IPixelatedPrimitiveRenderer
    {
        private const int TrailSamples = 11;
        private const float ContactWidth = 10f;
        private readonly Vector2[] trail = new Vector2[TrailSamples + 1];
        private Vector2 muzzle;
        private float muzzleRotation;

        internal static Texture2D BloomTexture => ModContent.Request<Texture2D>(
            "DivineRoot/Content/Projectiles/BrambleBell/BrambleLight").Value;

        internal static void DrawLight(Vector2 position, Color color, float angle, Vector2 scale)
        {
            Texture2D texture = BloomTexture;
            Main.EntitySpriteDraw(texture, position - Main.screenPosition, null, color, angle,
                texture.Size() * 0.5f, scale, SpriteEffects.None, 0);
        }

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailSamples;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 10;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.friendly = true;
            Projectile.tileCollide = true;
            Projectile.timeLeft = 100;
        }

        public override bool? CanDamage() => false;
        public override bool? CanCutTiles() => false;

        public override void AI()
        {
            if (++Projectile.localAI[0] == 1f && !Main.dedServ)
            {
                muzzle = Projectile.Center;
                muzzleRotation = Projectile.velocity.ToRotation();
                PuffAtMuzzle();
            }

            if (!Main.dedServ)
                Lighting.AddLight(Projectile.Center, 0.16f, 0.34f, 0.26f);

            Projectile.velocity.Y = MathHelper.Min(Projectile.velocity.Y + 0.22f, 13f);
            Projectile.rotation = Projectile.velocity.ToRotation();

            if (Main.myPlayer != Projectile.owner)
                return;

            Vector2 start = Projectile.Center;
            Vector2 step = Collision.TileCollision(Projectile.position, Projectile.velocity, Projectile.width, Projectile.height);
            Rectangle sweepBounds = new((int)MathF.Floor(MathF.Min(start.X, start.X + step.X)) - 6,
                (int)MathF.Floor(MathF.Min(start.Y, start.Y + step.Y)) - 6,
                (int)MathF.Ceiling(MathF.Abs(step.X)) + 13, (int)MathF.Ceiling(MathF.Abs(step.Y)) + 13);
            Vector2 nearestContact = start + step;
            float nearestDistance = float.PositiveInfinity;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.dontTakeDamage || npc.life <= 0 ||
                    !sweepBounds.Intersects(npc.Hitbox))
                    continue;

                float distance = 0f;
                bool overlaps = Projectile.Hitbox.Intersects(npc.Hitbox);
                if (!overlaps && (step.LengthSquared() < 0.1f ||
                    !Collision.CheckAABBvLineCollision(npc.position, npc.Size, start, start + step, ContactWidth, ref distance)))
                    continue;

                if (distance >= nearestDistance ||
                    !Collision.CanHitLine(start, 1, 1, npc.position, npc.width, npc.height))
                    continue;

                nearestDistance = distance;
                nearestContact = start + step.SafeNormalize(Vector2.Zero) * MathHelper.Clamp(distance, 0f, step.Length());
            }

            if (float.IsFinite(nearestDistance))
            {
                Projectile.Center = nearestContact;
                Projectile.Kill();
            }
        }

        public override void OnKill(int timeLeft)
        {
            if (Projectile.owner != Main.myPlayer)
                return;

            int blast = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                ModContent.ProjectileType<BrambleBloom>(), Projectile.damage, Projectile.knockBack, Projectile.owner,
                Projectile.velocity.ToRotation());
            if (blast < Main.maxProjectiles)
            {
                Main.projectile[blast].CritChance = Projectile.CritChance;
                Main.projectile[blast].ArmorPenetration = Projectile.ArmorPenetration;
            }
        }

        private void PuffAtMuzzle()
        {
            Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            for (int i = 0; i < 12; i++)
            {
                Vector2 velocity = forward * Main.rand.NextFloat(0.7f, 2.6f) +
                    Main.rand.NextVector2Circular(0.95f, 0.8f) - Vector2.UnitY * 0.65f;
                Dust puff = Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, velocity, 100,
                    new Color(164, 183, 170), Main.rand.NextFloat(0.65f, 1.05f));
                puff.noGravity = true;
            }

            for (int i = 0; i < 9; i++)
            {
                Vector2 velocity = forward.RotatedBy(Main.rand.NextFloat(-0.5f, 0.5f)) * Main.rand.NextFloat(2.5f, 6.5f);
                Dust spark = Dust.NewDustPerfect(muzzle, DustID.TintableDustLighted, velocity,
                    newColor: i % 3 == 0 ? new Color(244, 220, 155) : new Color(157, 235, 201), Scale: 0.8f);
                spark.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            float age = Projectile.localAI[0];
            if (age > 0f && age < 8f)
            {
                float flash = 1f - age / 8f;
                Vector2 forward = muzzleRotation.ToRotationVector2();
                DrawLight(muzzle + forward * 5f, new Color(245, 205, 123, 0) * (flash * flash),
                    muzzleRotation, new Vector2(1.25f + age * 0.03f, 0.47f));
                DrawLight(muzzle, new Color(232, 248, 208, 0) * flash, muzzleRotation, new Vector2(0.46f, 0.22f));
            }

            DrawLight(Projectile.Center, new Color(101, 224, 170, 0) * 0.64f,
                Projectile.rotation, new Vector2(0.72f, 0.54f));
            Texture2D sprite = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(sprite, Projectile.Center - Main.screenPosition, null,
                Color.Lerp(lightColor, Color.White, 0.74f), Projectile.rotation,
                sprite.Size() * 0.5f, 1f, SpriteEffects.None, 0);
            return false;
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            int samples = Math.Min((int)Projectile.localAI[0] - 1, TrailSamples);
            if (samples < 2)
                return;
            trail[0] = Projectile.Center;
            int count = 1;
            for (int i = 0; i < samples; i++)
            {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    break;

                Vector2 point = Projectile.oldPos[i] + Projectile.Size * 0.5f;
                float gap = Vector2.DistanceSquared(point, trail[count - 1]);
                if (gap > 28f * 28f)
                    break;
                if (gap > 0.25f)
                    trail[count++] = point;
            }

            if (count < 3)
                return;
            var points = new ArraySegment<Vector2>(trail, 0, count);
            PrimitiveRenderer.RenderTrail(points, new PrimitiveSettings(WakeWidth, WakeColor, Pixelate: true), 20);
            PrimitiveRenderer.RenderTrail(points, new PrimitiveSettings(CoreWidth, CoreColor, Pixelate: true), 20);
        }

        private static float WakeWidth(float completion) => 0.4f + 5.9f * (1f - completion);
        private static float CoreWidth(float completion) => 0.18f + 1.8f * (1f - completion) * (1f - completion);
        private static Color WakeColor(float completion) =>
            Color.Lerp(new Color(100, 209, 165), new Color(37, 115, 116), completion) * (0.55f * (1f - completion));
        private static Color CoreColor(float completion) =>
            Color.Lerp(new Color(242, 250, 202), new Color(119, 221, 179), completion) * (0.88f * (1f - completion));
    }
}
