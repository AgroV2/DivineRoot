using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Projectiles.Common;

namespace DivineRoot.Content.Items.VanillaReworks
{
    public sealed class OnyxBlasterHoldout : RangerHoldout
    {
        private static readonly Vector2 Muzzle = new(83f, 10f);
        private int age;

        protected override int WeaponItemType => ItemID.OnyxBlaster;
        protected override Vector2 GripOrigin => new(22f, 21f);
        public override string Texture => OnyxBlasterRework.ArtPath;

        protected override void UpdateHoldout()
        {
            if (age >= Projectile.ai[0])
            {
                Projectile.Kill();
                return;
            }

            if (age == 0)
            {
                KickBack(8f);
                if (!Main.dedServ)
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        Dust spark = Dust.NewDustPerfect(WeaponPoint(Muzzle), DustID.PurpleTorch,
                            Aim.RotatedBy(i * 0.22f) * (5f - Math.Abs(i)), Scale: 0.9f);
                        spark.noGravity = true;
                    }
                }
            }

            age++;
            if (!Main.dedServ && age < 9)
                Lighting.AddLight(WeaponPoint(Muzzle), new Vector3(0.85f, 0.12f, 0.68f) * (1f - age / 9f));
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawWeapon(ModContent.Request<Texture2D>(Texture).Value, null, lightColor);
            float flash = MathHelper.Clamp(1f - (age - 1) / 8f, 0f, 1f);
            if (flash <= 0f)
                return false;

            Vector2 muzzle = WeaponPoint(Muzzle);
            Vector2 normal = new(-Aim.Y, Aim.X);
            Vector2 tip = muzzle + Aim * (12f + 18f * flash);
            OnyxBoltVisual.DrawStreak(muzzle, tip, new Color(230, 36, 242, 0) * flash, 11f * flash);
            OnyxBoltVisual.DrawStreak(muzzle, tip - Aim * 4f, new Color(255, 195, 244, 0) * flash, 4f * flash);

            float radius = 4f + 15f * (1f - flash);
            Vector2 center = muzzle + Aim * (5f + radius * 0.6f);
            Vector2 previous = center + Aim * (radius * 0.35f);
            for (int i = 1; i <= 12; i++)
            {
                float angle = MathHelper.TwoPi * i / 12f;
                Vector2 next = center + Aim * (MathF.Cos(angle) * radius * 0.35f)
                    + normal * (MathF.Sin(angle) * radius);
                OnyxBoltVisual.DrawStreak(previous, next, new Color(207, 87, 255, 0) * flash, 1.7f);
                previous = next;
            }

            return false;
        }
    }
}
