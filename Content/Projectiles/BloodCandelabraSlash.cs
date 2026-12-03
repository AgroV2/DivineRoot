using System;
using DivineRoot.Content.Buffs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles
{
    
    
    
    
    
    
    public class BloodCandelabraSlash : ModProjectile
    {
        public const int WindupDuration = 4;
        public const int SwingDuration = 8;
        public const int FadeDuration = 6;
        public const float SwingRange = MathHelper.Pi * 1.15f;

        private const float BladeWidth = 28f;
        private const int DebuffDuration = 60 * 6;
        private const int FrameCount = 8;
        private const float FrameSize = 84f;
        private const float WindupPullback = 0.35f;

        
        private const float BladeLength = FrameSize * 1.41421356f;

        private static int TotalDuration => WindupDuration + SwingDuration + FadeDuration;

        public override string Texture => "DivineRoot/Content/Items/Weapons/BloodCandelabra";

        private bool FireMode => (int)Projectile.ai[0] % 2 == 1;
        private bool UpwardSwing => Projectile.ai[0] >= 2f;
        private float StartAngle => Projectile.ai[1];
        private float Facing => Projectile.ai[2];

        
        private float SweepSign => Facing * (UpwardSwing ? -1f : 1f);

        private float Age => TotalDuration - Projectile.timeLeft;
        private bool Swinging => Age >= WindupDuration && Age < WindupDuration + SwingDuration;
        private float SwingProgress => MathHelper.Clamp((Age - WindupDuration) / SwingDuration, 0f, 1f);

        
        private float LashProgress => 1f - MathF.Pow(1f - SwingProgress, 3f);

        private float CurrentAngle => AngleAt(Age);

        private float VisualFade =>
            MathHelper.Clamp(Age / 2f, 0f, 1f) *
            MathHelper.Clamp((TotalDuration - Age) / FadeDuration, 0f, 1f);

        private float AngleAt(float age)
        {
            if (age < WindupDuration)
                return StartAngle - SweepSign * WindupPullback * MathHelper.Clamp(age / WindupDuration, 0f, 1f);

            float t = MathHelper.Clamp((age - WindupDuration) / SwingDuration, 0f, 1f);
            return StartAngle + SweepSign * SwingRange * (1f - MathF.Pow(1f - t, 3f));
        }

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.HeldProjDoesNotUsePlayerGfxOffY[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = TotalDuration;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = TotalDuration;
            Projectile.ownerHitCheck = true;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            
            
            Projectile.spriteDirection = Facing >= 0f ? 1 : -1;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];

            
            owner.itemAnimation = 2;
            owner.itemTime = 2;

            if (!owner.active || owner.dead || owner.noItems || owner.CCed)
            {
                Projectile.Kill();
                return;
            }

            Projectile.Center = owner.Center;
            Projectile.velocity = Vector2.Zero;
            owner.heldProj = Projectile.whoAmI;

            if (Age == WindupDuration)
            {
                SoundEngine.PlaySound(SoundID.Item1 with
                {
                    Volume = 0.6f,
                    Pitch = FireMode ? 0.4f : 0.1f,
                    MaxInstances = 4
                }, Projectile.Center);
            }

            if (Main.dedServ)
                return;

            
            owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, CurrentAngle - MathHelper.PiOver2);

            Vector2 hand = GetHandPosition(owner);
            Vector2 tip = hand + CurrentAngle.ToRotationVector2() * BladeLength;

            Vector3 lightColor = FireMode ? new Vector3(1f, 0.45f, 0.12f) : new Vector3(0.85f, 0.08f, 0.12f);
            Lighting.AddLight(tip, lightColor * VisualFade * 0.9f);

            if (Swinging)
                SpawnSwingDust(hand, tip);
        }

        private Vector2 GetHandPosition(Player owner)
        {
            Vector2 hand = owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, CurrentAngle - MathHelper.PiOver2);
            hand.Y += owner.gfxOffY;
            return hand;
        }

        private void SpawnSwingDust(Vector2 hand, Vector2 tip)
        {
            
            Vector2 tangent = CurrentAngle.ToRotationVector2().RotatedBy(MathHelper.PiOver2 * SweepSign);

            for (int i = 0; i < 2; i++)
            {
                Vector2 position = Vector2.Lerp(hand, tip, Main.rand.NextFloat(0.4f, 1f));
                Vector2 velocity = tangent * Main.rand.NextFloat(2f, 5f) + Main.rand.NextVector2Circular(1f, 1f);

                if (FireMode)
                {
                    Dust fire = Dust.NewDustPerfect(position, DustID.Torch, velocity, 0, default, Main.rand.NextFloat(1.1f, 1.8f));
                    fire.noGravity = true;

                    if (Main.rand.NextBool(3))
                    {
                        Dust spark = Dust.NewDustPerfect(position, DustID.Flare, velocity * 1.4f, 0, default, Main.rand.NextFloat(0.5f, 0.9f));
                        spark.noGravity = true;
                    }
                }
                else
                {
                    Dust blood = Dust.NewDustPerfect(position, DustID.Blood, velocity, 0, default, Main.rand.NextFloat(0.9f, 1.6f));
                    blood.noGravity = Main.rand.NextBool(3);
                }
            }
        }

        public override bool? CanDamage() => Swinging;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (!Swinging)
                return false;

            Player owner = Main.player[Projectile.owner];
            Vector2 hand = GetHandPosition(owner);

            
            
            for (float step = 0f; step <= 1f; step += 0.5f)
            {
                float angle = AngleAt(Age - step);
                Vector2 tip = hand + angle.ToRotationVector2() * BladeLength;
                float collisionPoint = 0f;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), hand, tip, BladeWidth, ref collisionPoint))
                    return true;
            }

            return false;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            
            modifiers.HitDirectionOverride = target.Center.X > Main.player[Projectile.owner].Center.X ? 1 : -1;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            int bleedingType = ModContent.BuffType<Bleeding>();
            bool hasBleeding = target.HasBuff(bleedingType);
            bool hasOnFire = target.HasBuff(BuffID.OnFire);

            if (hasBleeding && hasOnFire)
            {
                
                int buffIndex = target.FindBuffIndex(bleedingType);
                if (buffIndex >= 0)
                    target.DelBuff(buffIndex);

                buffIndex = target.FindBuffIndex(BuffID.OnFire);
                if (buffIndex >= 0)
                    target.DelBuff(buffIndex);

                target.AddBuff(ModContent.BuffType<BurningWound>(), BurningWound.DurationTicks);
                SpawnBloodburnBurst(target);
            }
            else
            {
                target.AddBuff(FireMode ? BuffID.OnFire : bleedingType, DebuffDuration);
                SpawnHitDust(target);
            }
        }

        private void SpawnBloodburnBurst(NPC target)
        {
            SoundEngine.PlaySound(SoundID.NPCHit13, target.Center);

            if (Main.dedServ)
                return;

            
            for (int i = 0; i < 24; i++)
            {
                float angle = Main.rand.NextFloat(MathHelper.TwoPi);
                float distance = Main.rand.NextFloat(40f, 90f);
                Vector2 position = target.Center + angle.ToRotationVector2() * distance;
                Vector2 velocity = (target.Center - position) / Main.rand.NextFloat(14f, 22f);

                Dust dust = Dust.NewDustPerfect(position,
                    i % 2 == 0 ? DustID.Torch : DustID.Blood,
                    velocity, 0, default, Main.rand.NextFloat(1f, 1.6f));
                dust.noGravity = true;
            }

            for (int i = 0; i < 8; i++)
            {
                float angle = Main.rand.NextFloat(MathHelper.TwoPi);
                float distance = Main.rand.NextFloat(50f, 110f);
                Vector2 position = target.Center + angle.ToRotationVector2() * distance;
                Vector2 velocity = (target.Center - position) / Main.rand.NextFloat(10f, 16f);

                Dust flare = Dust.NewDustPerfect(position, DustID.Flare, velocity, 0, default, Main.rand.NextFloat(0.6f, 1.1f));
                flare.noGravity = true;
            }
        }

        private void SpawnHitDust(NPC target)
        {
            if (Main.dedServ)
                return;

            int dustType = FireMode ? DustID.Torch : DustID.Blood;
            for (int i = 0; i < 8; i++)
            {
                Dust dust = Dust.NewDustPerfect(target.Center, dustType,
                    Main.rand.NextVector2Circular(3.5f, 3.5f),
                    0, default, Main.rand.NextFloat(0.9f, 1.5f));
                dust.noGravity = FireMode || Main.rand.NextBool(2);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Player owner = Main.player[Projectile.owner];
            Texture2D texture = TextureAssets.Projectile[Type].Value;

            
            int frame = (int)MathHelper.Clamp(LashProgress * FrameCount, 0f, FrameCount - 1f);
            Rectangle frameRect = texture.Frame(1, FrameCount, 0, frame);

            
            
            
            Vector2 hand = GetHandPosition(owner);
            Vector2 origin;
            float rotationOffset;
            SpriteEffects effects;

            if (Projectile.spriteDirection > 0)
            {
                origin = new Vector2(0f, frameRect.Height);
                rotationOffset = MathHelper.PiOver4;
                effects = SpriteEffects.None;
            }
            else
            {
                origin = new Vector2(frameRect.Width, frameRect.Height);
                rotationOffset = MathHelper.PiOver4 * 3f;
                effects = SpriteEffects.FlipHorizontally;
            }

            float rotation = CurrentAngle + rotationOffset;
            Color drawColor = Lighting.GetColor(hand.ToTileCoordinates()) * VisualFade;
            Main.spriteBatch.Draw(texture, hand - Main.screenPosition, frameRect, drawColor, rotation, origin, Projectile.scale, effects, 0f);
            return false;
        }
    }
}
