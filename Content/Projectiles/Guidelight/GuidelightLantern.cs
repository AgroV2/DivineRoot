using System;
using GuidelightItem = DivineRoot.Content.Items.Weapons.Guidelight;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Guidelight
{
    public sealed class GuidelightLantern : ModProjectile
    {
        internal const float HangDistance = 52f;
        private const float MaxReach = 520f;
        private const int ManaInterval = 18;
        private readonly GuidelightStreak streak = new();
        private int age;
        private NPC? streakTarget;
        private int meterFlash;
        private Vector2 Anchor => new(Projectile.ai[0], Projectile.ai[1]);
        private Player Owner => Main.player[Projectile.owner];
        internal int Hits => meterFlash > 0 ? GuidelightStreak.RequiredHits : streak.Hits;

        public override string Texture => "DivineRoot/Content/Items/Weapons/Guidelight";

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.timeLeft = 120;
        }

        internal static Vector2 ClampAnchor(Player owner, Vector2 anchor)
        {
            Vector2 difference = anchor - owner.MountedCenter;
            return difference.LengthSquared() > MaxReach * MaxReach
                ? owner.MountedCenter + difference.SafeNormalize(Vector2.UnitX) * MaxReach : anchor;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanDamage() => false;
        public override bool? CanCutTiles() => false;
        public override bool CanHitPvp(Player target) => false;

        public override void AI()
        {
            Player owner = Owner;
            if (!owner.active || owner.dead)
            {
                Projectile.Kill();
                return;
            }

            age++;
            bool localOwner = Projectile.owner == Main.myPlayer;
            if (localOwner)
            {
                if (!owner.channel || owner.noItems || owner.CCed || owner.HeldItem.type != ModContent.ItemType<GuidelightItem>() ||
                    (age % ManaInterval == 0 && !owner.CheckMana(owner.HeldItem, pay: true)))
                {
                    Projectile.Kill();
                    return;
                }

                Vector2 next = ClampAnchor(owner, Main.MouseWorld);
                if (age % 4 == 0)
                    Projectile.netUpdate = true;
                Projectile.ai[0] = next.X;
                Projectile.ai[1] = next.Y;

                streak.Expire(Main.GameUpdateCount);
                if (meterFlash > 0)
                    meterFlash--;
                if (streakTarget != null && (!streakTarget.active || streakTarget.life <= 0))
                {
                    streak.Clear();
                    streakTarget = null;
                }
            }

            Projectile.timeLeft = 120;
            Vector2 anchor = Anchor;
            Vector2 rest = anchor + new Vector2(0f, HangDistance + MathF.Sin(age * 0.12f) * 1.7f);
            Vector2 velocity = (Projectile.velocity + (rest - Projectile.Center) * 0.17f) * 0.71f;
            Projectile.velocity = velocity;
            Projectile.Center += velocity;
            Projectile.rotation = MathHelper.Clamp((anchor.X - Projectile.Center.X) * 0.025f, -0.68f, 0.68f);
            Vector2 aim = (anchor - owner.MountedCenter).SafeNormalize(new Vector2(owner.direction, 0f));
            owner.ChangeDir(aim.X >= 0f ? 1 : -1);
            owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.ThreeQuarters, aim.ToRotation() - MathHelper.PiOver2);
            Lighting.AddLight(Projectile.Center, 0.10f, 0.43f, 0.47f);
            if (localOwner && (age - 1) % GuidelightStreak.PulseInterval == 0)
            {
                Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, Vector2.Zero,
                    ModContent.ProjectileType<GuidelightPulse>(), Projectile.damage, Projectile.knockBack,
                    Projectile.owner, GuidelightPulse.DamageWave, Projectile.identity);
            }
        }

        internal bool TryCreditPulseHit(NPC target, Vector2 pulseCenter)
        {
            int index = target.realLife >= 0 && target.realLife < Main.maxNPCs ? target.realLife : target.whoAmI;
            NPC focus = Main.npc[index];
            if (!streak.TryRegister(index, Main.GameUpdateCount, out bool released))
                return false;

            if (released)
            {
                streakTarget = null;
                meterFlash = 10;
                if (focus.active && focus.life > 0)
                    Projectile.NewProjectile(Projectile.GetSource_OnHit(target), pulseCenter,
                        GuidelightWisp.LaunchVelocity(pulseCenter, focus.Center, Owner.direction),
                        ModContent.ProjectileType<GuidelightWisp>(), GuidelightItem.WispDamage, 0f, Projectile.owner, index, focus.type);
                Projectile.NewProjectile(Projectile.GetSource_OnHit(target), pulseCenter, Vector2.Zero,
                    ModContent.ProjectileType<GuidelightPulse>(), 0, 0f, Projectile.owner, GuidelightPulse.WispRelease);
            }
            else
                streakTarget = focus;

            return true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 anchor = Anchor;
            Vector2 aim = (anchor - Owner.MountedCenter).SafeNormalize(new Vector2(Owner.direction, 0f));
            Vector2 hand = Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.ThreeQuarters,
                aim.ToRotation() - MathHelper.PiOver2);
            Vector2 toHook = anchor - hand;
            Vector2 previous = hand;
            for (int i = 1; i <= 16; i++)
            {
                float t = i / 16f;
                Vector2 point = hand + toHook * t + Vector2.UnitY * (MathF.Sin(t * MathHelper.Pi) * 13f);
                GuidelightVisuals.DrawLine(Main.spriteBatch, previous - Main.screenPosition, point - Main.screenPosition,
                    new Color(80, 204, 217, 0) * 0.22f, 1.2f);
                previous = point;
            }

            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Vector2 origin = texture.Size() * 0.5f;
            Vector2 ring = Projectile.Center + new Vector2(0f, 4f - origin.Y).RotatedBy(Projectile.rotation);
            GuidelightVisuals.DrawLine(Main.spriteBatch, anchor - Main.screenPosition, ring - Main.screenPosition,
                new Color(94, 228, 233, 0) * 0.64f, 1.7f);
            GuidelightVisuals.DrawHook(anchor - Main.screenPosition);
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null,
                Color.Lerp(lightColor, Color.White, 0.78f), Projectile.rotation, origin, 1f, SpriteEffects.None, 0);
            return false;
        }
    }
}
