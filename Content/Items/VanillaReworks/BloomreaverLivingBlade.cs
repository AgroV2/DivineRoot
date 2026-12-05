using System;
using Luminance.Core.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Items.VanillaReworks
{
    public sealed class BloomreaverLivingBlade : ModProjectile, IPixelatedPrimitiveRenderer
    {
        private const int MinimumCharge = 9;
        private const int MaximumCharge = 24;
        private const int ExtendTime = 8;
        private const int RetractTime = 15;
        private const float MinimumRange = 178f;
        private const float MaximumRange = 304f;
        private const int CellWidth = 56;
        private const int CellHeight = 36;
        private readonly Vector2[] blade = new Vector2[16];
        private int bladePoints;
        private bool opened;
        private Vector2 lastSyncedAim;
        private Player Owner => Main.player[Projectile.owner];
        private bool IsOwner => Main.netMode != NetmodeID.Server && Projectile.owner == Main.myPlayer;
        private int Charge => (int)Projectile.ai[0];
        private bool Released => Projectile.ai[2] > 0f;
        private int SlashAge => (int)Projectile.ai[2] - 1;
        private float ChargeStrength => MathHelper.Clamp((Charge - MinimumCharge) / (float)(MaximumCharge - MinimumCharge), 0f, 1f);
        private float Opening => !Released ? 0f : SlashAge < ExtendTime
            ? MathHelper.Clamp((SlashAge + 1f) / ExtendTime, 0f, 1f)
            : 1f - MathHelper.Clamp((SlashAge - ExtendTime) / (float)RetractTime, 0f, 1f);
        private Vector2 Aim => Projectile.velocity.SafeNormalize(new Vector2(Owner.direction, 0f));
        public override string Texture => BloomreaverRework.ArtPath + "LivingBladeSheet";

        public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)MaximumRange + 64;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 8;
            Projectile.hide = true;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.netImportant = true;
            Projectile.timeLeft = 2;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool CanHitPvp(Player target) => false;
        public override bool? CanCutTiles() => false;
        public override bool? CanDamage() => Released && Opening >= 0.28f && SlashAge < ExtendTime + 10 ? null : false;

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.SourceDamage *= MathHelper.Lerp(1.05f, 1.42f, ChargeStrength);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            for (int i = 1; i < bladePoints; i++)
            {
                float contact = 0f;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                    blade[i - 1], blade[i], MathHelper.Lerp(10f, 17f, i / (float)(bladePoints - 1)), ref contact))
                    return true;
            }
            return false;
        }

        public override void AI()
        {
            if (!Owner.active || Owner.dead ||
                (IsOwner && (Owner.HeldItem.type != ItemID.Seedler || Owner.CCed || Owner.noItems)))
            {
                Projectile.Kill();
                return;
            }

            if (Released)
            {
                Projectile.ai[2]++;
                if (SlashAge > ExtendTime + RetractTime)
                {
                    Projectile.Kill();
                    return;
                }
            }
            else
            {
                Projectile.ai[0] = Math.Min(Charge + 1, MaximumCharge);
                if (IsOwner)
                {
                    Projectile.velocity = (Main.MouseWorld - Owner.MountedCenter).SafeNormalize(Aim);
                    bool held = Main.mouseRight || Owner.controlUseTile;
                    if (Charge >= MinimumCharge && (!held || Owner.mouseInterface || Charge >= MaximumCharge))
                    {
                        Projectile.ai[1] = MathHelper.Lerp(MinimumRange, MaximumRange, ChargeStrength);
                        Projectile.ai[2] = 1f;
                        Projectile.netUpdate = true;
                    }
                    else if (Charge % 4 == 0 && Vector2.DistanceSquared(Projectile.velocity, lastSyncedAim) > 0.002f)
                    {
                        lastSyncedAim = Projectile.velocity;
                        Projectile.netUpdate = true;
                    }
                }
            }

            Projectile.timeLeft = 2;
            Owner.itemTime = Math.Max(Owner.itemTime, 2);
            Owner.itemAnimation = Math.Max(Owner.itemAnimation, 2);
            Owner.GetModPlayer<BloomreaverComboPlayer>().LivingBladeProjectile = Projectile.whoAmI;
            PoseOwner();
            BuildBlade();

            if (Main.dedServ)
                return;

            if (Released && !opened)
            {
                opened = true;
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.24f, Volume = 0.9f }, Projectile.Center);
                SoundEngine.PlaySound(SoundID.Grass with { Pitch = 0.3f, Volume = 0.8f }, Projectile.Center);
            }

            if (bladePoints > 1)
            {
                Vector2 tip = blade[bladePoints - 1];
                Lighting.AddLight(tip, new Vector3(0.55f, 0.12f, 0.29f) * (0.25f + Opening * 0.75f));
                if (Released && SlashAge <= ExtendTime + 2 && SlashAge % 2 == 0)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        Dust.NewDustPerfect(tip + Main.rand.NextVector2Circular(9f, 9f), DustID.TintableDustLighted,
                            -Aim.RotatedByRandom(0.9f) * Main.rand.NextFloat(1f, 5f),
                            newColor: i == 0 ? new Color(137, 171, 71) : new Color(248, 134, 180),
                            Scale: 1.15f).noGravity = true;
                    }
                }
            }
        }

        internal void PoseOwner()
        {
            if (!Owner.active || Owner.dead || Owner.HeldItem.type != ItemID.Seedler)
                return;

            Vector2 aim = Aim;
            int facing = MathF.Abs(aim.X) < 0.01f ? Owner.direction : Math.Sign(aim.X);
            Projectile.direction = facing;
            Owner.ChangeDir(facing);
            Owner.heldProj = Projectile.whoAmI;
            float windup = Released ? -0.13f + Opening * 0.28f : -0.16f - ChargeStrength * 0.42f;
            Vector2 armDirection = aim.RotatedBy(windup * facing * Owner.gravDir);
            armDirection.Y *= Owner.gravDir;
            float armRotation = armDirection.ToRotation() - MathHelper.PiOver2;
            Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
            Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, armRotation - facing * 0.35f);
            Projectile.Center = Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armRotation);
        }

        private void BuildBlade()
        {
            blade[0] = Projectile.Center;
            bladePoints = 1;
            Vector2 axis = Aim;
            Vector2 across = new(-axis.Y, axis.X);
            float length = MathHelper.Lerp(27f, Math.Max(27f, Projectile.ai[1]), Opening);
            float phase = Released ? SlashAge * 0.31f : Charge * 0.14f;

            for (int i = 1; i < blade.Length; i++)
            {
                float t = i / (float)(blade.Length - 1);
                float bend = MathF.Sin(t * MathHelper.Pi) * MathF.Sin(t * 3.2f - phase)
                    * (5f + Opening * 31f) * Projectile.direction;
                Vector2 point = Projectile.Center + axis * (length * t) + across * bend;
                if (!Collision.CanHitLine(blade[i - 1], 1, 1, point, 1, 1))
                    break;

                blade[bladePoints++] = point;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawHilt(lightColor);
            if (bladePoints < 2)
                return false;

            Texture2D sheet = ModContent.Request<Texture2D>(Texture).Value;
            int frame = Released ? Math.Min(7, 1 + (int)MathF.Round(Opening * 6f)) : ChargeStrength > 0.45f ? 1 : 0;
            int column = frame * CellWidth;
            Color petals = Color.Lerp(lightColor, new Color(255, 197, 219), 0.45f + Opening * 0.30f);
            if (Opening > 0.08f)
            {
                Rectangle stem = new(column, CellHeight, CellWidth, CellHeight);
                for (int i = 1; i < bladePoints; i++)
                {
                    Vector2 start = blade[i - 1];
                    Vector2 delta = blade[i] - start;
                    float thickness = MathHelper.Lerp(0.56f, 0.88f, i / (float)(bladePoints - 1));
                    Main.EntitySpriteDraw(sheet, start + delta * 0.5f - Main.screenPosition, stem,
                        petals, delta.ToRotation(), new Vector2(28f, 18f), new Vector2(delta.Length() / 44f * 1.2f, thickness),
                        SpriteEffects.None, 0);
                }
            }

            Vector2 tip = blade[bladePoints - 1];
            float rotation = (tip - blade[Math.Max(0, bladePoints - 3)]).ToRotation();
            Main.EntitySpriteDraw(sheet, tip - Main.screenPosition, new Rectangle(column, 0, CellWidth, CellHeight),
                petals, rotation, new Vector2(54f, 18f), MathHelper.Lerp(0.62f, 1f, Opening), SpriteEffects.None, 0);
            return false;
        }

        private void DrawHilt(Color color)
        {
            Texture2D sword = ModContent.Request<Texture2D>(BloomreaverRework.ArtPath).Value;
            const int cropTop = 55;
            bool left = Projectile.direction < 0;
            bool inverted = Owner.gravDir < 0f;
            Vector2 grip = BloomreaverHoldout.SwordGrip - new Vector2(0f, cropTop);
            Vector2 tipDirection = BloomreaverHoldout.SwordTip - BloomreaverHoldout.SwordGrip;
            SpriteEffects effects = SpriteEffects.None;
            if (left)
            {
                effects |= SpriteEffects.FlipHorizontally;
                grip.X = sword.Width - grip.X;
                tipDirection.X = -tipDirection.X;
            }
            if (inverted)
            {
                effects |= SpriteEffects.FlipVertically;
                grip.Y = sword.Height - cropTop - grip.Y;
                tipDirection.Y = -tipDirection.Y;
            }
            Main.EntitySpriteDraw(sword, Projectile.Center - Main.screenPosition, new Rectangle(0, cropTop, sword.Width, sword.Height - cropTop),
                color, Aim.ToRotation() - tipDirection.ToRotation(), grip, Owner.GetAdjustedItemScale(Owner.HeldItem),
                effects, 0);
        }

        public void RenderPixelatedPrimitives(SpriteBatch spriteBatch)
        {
            if (bladePoints < 3 || Opening <= 0.1f)
                return;

            var path = new ArraySegment<Vector2>(blade, 0, bladePoints);
            PrimitiveRenderer.RenderTrail(path, new PrimitiveSettings(
                t => MathHelper.Lerp(3f, 14f, t) * Opening,
                t => new Color(190, 53, 121, 0) * (Opening * t * 0.48f), Pixelate: true), 30);
            PrimitiveRenderer.RenderTrail(path, new PrimitiveSettings(
                t => MathHelper.Lerp(0.8f, 2.8f, t),
                t => Color.Lerp(new Color(144, 182, 63, 0), new Color(255, 170, 192, 0), t) * (Opening * 0.65f),
                Pixelate: true), 30);
        }
    }
}
