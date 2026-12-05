using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace DivineRoot.Content.Projectiles.Ceremoniality
{
    public sealed class CeremonialityTracer : GlobalProjectile
    {
        internal const string ShotContext = "DivineRoot:CeremonialityShot";
        private const int TrailSamples = 6;
        private static readonly Rectangle PixelFrame = new(0, 0, 1, 1);
        private static readonly Color Ember = new(247, 96, 56, 0);
        private static readonly Color Rose = new(188, 51, 94, 0);
        private static readonly Color Highlight = new(255, 220, 155, 0);

        private bool marked;
        private Vector2[]? history;
        private int sampleCount;
        private ulong lastSample = ulong.MaxValue;

        public override bool InstancePerEntity => true;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            marked = source is EntitySource_ItemUse_WithAmmo { Context: ShotContext };
        }

        public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter binaryWriter)
        {
            bitWriter.WriteBit(marked);
        }

        public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader binaryReader)
        {
            marked = bitReader.ReadBit();
        }

        public override void PostAI(Projectile projectile)
        {
            ulong now = (ulong)Main.GameUpdateCount;
            if (!marked || Main.dedServ || lastSample == now)
                return;

            history ??= new Vector2[TrailSamples];
            float maxStep = MathHelper.Max(72f, projectile.velocity.Length() * projectile.MaxUpdates * 1.6f);
            if (sampleCount > 0 && Vector2.DistanceSquared(history[0], projectile.Center) > maxStep * maxStep)
                sampleCount = 0;

            int moveCount = Math.Min(sampleCount, history.Length - 1);
            Array.Copy(history, 0, history, 1, moveCount);
            history[0] = projectile.Center;
            sampleCount = moveCount + 1;
            lastSample = now;
        }

        public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!marked || Main.netMode == NetmodeID.Server || projectile.owner != Main.myPlayer)
                return;

            Rectangle bounds = target.Hitbox;
            Vector2 point = Vector2.Clamp(projectile.Center, new Vector2(bounds.Left, bounds.Top),
                new Vector2(bounds.Right, bounds.Bottom));
            Vector2 direction = projectile.velocity.SafeNormalize(new Vector2(hit.HitDirection < 0 ? -1f : 1f, 0f));
            Projectile.NewProjectile(projectile.GetSource_FromThis(), point, Vector2.Zero,
                ModContent.ProjectileType<CeremonialityImpact>(), 0, 0f, projectile.owner, direction.ToRotation());
        }

        public override bool PreDraw(Projectile projectile, ref Color lightColor)
        {
            if (!marked)
                return true;

            if (history is not null && projectile.velocity.LengthSquared() > 0.25f)
            {
                Vector2 end = projectile.Center;
                for (int i = 0; i < sampleCount; i++)
                {
                    Vector2 start = history[i];
                    float fade = 1f - i / (float)TrailSamples;
                    DrawStreak(start, end, Rose * (fade * fade * 0.34f), 4.3f * fade);
                    DrawStreak(start, end, Ember * (fade * 0.68f), 1.6f * fade);
                    end = start;
                }
            }

            return projectile.type != ProjectileID.Bullet;
        }

        public override void PostDraw(Projectile projectile, Color lightColor)
        {
            if (!marked || projectile.velocity.LengthSquared() <= 0.25f)
                return;

            Vector2 center = projectile.Center;
            Vector2 direction = projectile.velocity.SafeNormalize(Vector2.UnitX);
            bool plainBullet = projectile.type == ProjectileID.Bullet;
            Vector2 tail = center - direction * (plainBullet ? 5f : 2.5f);
            Vector2 tip = center + direction * (plainBullet ? 4f : 2f);
            Vector2 bevel = new Vector2(-direction.Y, direction.X) * 0.5f;

            if (plainBullet)
            {
                DrawStreak(tail, tip, new Color(57, 24, 41), 3.6f);
                DrawStreak(tail + direction, tip, new Color(190, 65, 56), 2.4f);
            }

            DrawStreak(center - direction * 2f + bevel, tip + bevel,
                Highlight * (plainBullet ? 0.94f : 0.65f), 1.2f);
        }

        internal static void DrawStreak(Vector2 start, Vector2 end, Color color, float width)
        {
            Vector2 delta = end - start;
            float length = delta.Length();
            if (length < 0.2f)
                return;

            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, start - Main.screenPosition, PixelFrame,
                color, delta.ToRotation(), new Vector2(0f, 0.5f), new Vector2(length, width), SpriteEffects.None, 0);
        }
    }
}
