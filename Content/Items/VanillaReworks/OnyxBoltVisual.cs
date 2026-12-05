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

namespace DivineRoot.Content.Items.VanillaReworks
{
    public sealed class OnyxBoltVisual : GlobalProjectile
    {
        private static readonly Rectangle Pixel = new(0, 0, 1, 1);
        private static readonly Color Violet = new(166, 49, 255, 0);
        private static readonly Color Pink = new(255, 155, 248, 0);
        private static readonly Color Obsidian = new(35, 18, 48);
        private bool fromOnyxBlaster;

        public override bool InstancePerEntity => true;

        public override bool AppliesToEntity(Projectile entity, bool lateInstantiation)
            => entity.type == ProjectileID.BlackBolt;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            fromOnyxBlaster = source is EntitySource_ItemUse { Item: { type: ItemID.OnyxBlaster } };
        }

        public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter binaryWriter)
            => bitWriter.WriteBit(fromOnyxBlaster);

        public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader binaryReader)
            => fromOnyxBlaster = bitReader.ReadBit();

        public override void PostAI(Projectile projectile)
        {
            if (fromOnyxBlaster && !Main.dedServ)
                Lighting.AddLight(projectile.Center, 0.44f, 0.07f, 0.58f);
        }

        public override bool PreDraw(Projectile projectile, ref Color lightColor)
        {
            if (!fromOnyxBlaster)
                return true;

            Vector2 center = projectile.Center;
            Vector2 axis = projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 normal = new(-axis.Y, axis.X);
            float phase = (float)(Main.GameUpdateCount % 24) * MathHelper.TwoPi / 24f;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 previous = center + axis * 5f;
                for (int i = 1; i <= 7; i++)
                {
                    float t = i / 7f;
                    float arc = MathF.Sin(t * MathHelper.Pi * 1.75f + phase) * (3f + 4f * t) * side;
                    Vector2 next = center + axis * (5f - t * 45f) + normal * arc;
                    DrawStreak(previous, next, Violet * (0.78f - t * 0.66f), 3.2f - 2f * t);
                    previous = next;
                }
            }

            Vector2 rear = center - axis * 12f;
            Vector2 tip = center + axis * 12f;
            DrawStreak(rear, tip, Obsidian, 5f);
            DrawStreak(center - axis * 7f, center + axis * 6f, Obsidian, 10f);
            DrawStreak(center - axis * 8f + normal * 3f, tip, Violet, 2f);
            DrawStreak(center - axis * 8f - normal * 3f, tip, Violet, 2f);
            DrawStreak(center - axis * 5f, tip, Pink, 2.4f);
            return false;
        }

        public override void OnKill(Projectile projectile, int timeLeft)
        {
            if (!fromOnyxBlaster || Main.dedServ)
                return;

            for (int i = 0; i < 12; i++)
            {
                float angle = i * MathHelper.TwoPi / 12f;
                Vector2 outward = angle.ToRotationVector2();
                Dust shard = Dust.NewDustPerfect(projectile.Center + outward * 6f, DustID.PurpleTorch,
                    outward * (i % 2 == 0 ? 5.5f : 3.2f), Scale: 1.15f);
                shard.noGravity = true;
            }
        }

        internal static void DrawStreak(Vector2 start, Vector2 end, Color color, float width)
        {
            Vector2 delta = end - start;
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, start - Main.screenPosition, Pixel,
                color, delta.ToRotation(), new Vector2(0f, 0.5f), new Vector2(delta.Length(), width),
                SpriteEffects.None, 0);
        }
    }
}
