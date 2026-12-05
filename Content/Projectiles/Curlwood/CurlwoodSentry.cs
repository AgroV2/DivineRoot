using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Curlwood
{
    public sealed class CurlwoodSentry : ModProjectile
    {
        internal const int BodyHeight = 38;
        internal const int ShotInterval = 14;
        private const int FrameCount = 8;
        private const float TargetRange = 560f;
        private const float SeedSpeed = 15f;
        private const float MaxPitch = 0.72f;
        private static readonly Vector2 CupReleaseOffset = new Vector2(14f, -30f);
        private float pitch;
        private int shotsSinceSync;
        private bool touchedGround;

        private Vector2 ForkPivot => Projectile.Bottom - new Vector2(0f, 14f);

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = BodyHeight;
            Projectile.friendly = true;
            Projectile.sentry = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Projectile.SentryLifeTime;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
        }

        public override bool? CanDamage() => false;

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            touchedGround = oldVelocity.Y > 0f && Projectile.velocity.Y == 0f;
            return false;
        }

        public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
        {
            fallThrough = false;
            return true;
        }

        public override void AI()
        {
            bool grounded = touchedGround;
            touchedGround = false;
            Projectile.velocity.Y = MathHelper.Min(Projectile.velocity.Y + 0.4f, 10f);
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead)
            {
                Projectile.Kill();
                return;
            }

            bool controlsSentry = Projectile.owner == Main.myPlayer;
            int targetIndex = (int)Projectile.ai[1] - 1;
            if (controlsSentry)
            {
                int selectedTarget = FindTarget(owner, targetIndex);
                if (selectedTarget != targetIndex)
                {
                    targetIndex = selectedTarget;
                    Projectile.ai[1] = targetIndex + 1;
                    Projectile.netUpdate = true;
                }
            }

            NPC? target = targetIndex >= 0 ? Main.npc[targetIndex] : null;
            bool tracking = target != null && target.active;
            if (tracking)
            {
                Vector2 aimOrigin = ForkPivot + new Vector2(0f, -27f);
                Vector2 aim = LeadTarget(target!, aimOrigin);
                if (System.Math.Abs(aim.X) > 5f)
                    Projectile.ai[2] = aim.X < 0f ? -1f : 1f;

                float desiredPitch = MathHelper.Clamp(new Vector2(aim.X * Facing, aim.Y).ToRotation(),
                    -MaxPitch, MaxPitch) * Facing;
                pitch = MathHelper.Lerp(pitch, desiredPitch, 0.24f);
            }
            else
                pitch = MathHelper.Lerp(pitch, 0f, 0.16f);

            if (Projectile.ai[0] > 0f)
                Projectile.ai[0]--;
            if (!tracking || Projectile.ai[0] > 0f || !grounded)
                return;

            Projectile.ai[0] = ShotInterval;
            if (controlsSentry)
                Fire(target!);
        }

        private int Facing => Projectile.ai[2] < 0f ? -1 : 1;

        private int FindTarget(Player owner, int previousTarget)
        {
            if (owner.HasMinionAttackTargetNPC && CanTarget(Main.npc[owner.MinionAttackTargetNPC]))
                return owner.MinionAttackTargetNPC;

            if (previousTarget >= 0 && CanTarget(Main.npc[previousTarget]))
                return previousTarget;

            int closest = -1;
            float bestDistance = TargetRange * TargetRange;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                float distance = Vector2.DistanceSquared(ForkPivot, npc.Center);
                if (distance >= bestDistance || !CanTarget(npc))
                    continue;

                bestDistance = distance;
                closest = npc.whoAmI;
            }

            return closest;
        }

        private bool CanTarget(NPC npc) =>
            npc.CanBeChasedBy(Projectile) &&
            Vector2.DistanceSquared(ForkPivot, npc.Center) < TargetRange * TargetRange &&
            Collision.CanHitLine(ForkPivot + new Vector2(0f, -22f), 1, 1, npc.position, npc.width, npc.height);

        private void Fire(NPC npc)
        {
            Vector2 muzzle = ForkPivot + new Vector2(CupReleaseOffset.X * Facing, CupReleaseOffset.Y).RotatedBy(pitch);
            Vector2 clearOrigin = ForkPivot + new Vector2(0f, -22f);
            if (Vector2.DistanceSquared(clearOrigin, npc.Center) < Vector2.DistanceSquared(clearOrigin, muzzle) ||
                Collision.SolidCollision(muzzle - new Vector2(3f), 6, 6) ||
                !Collision.CanHitLine(clearOrigin, 1, 1, muzzle, 1, 1) ||
                !Collision.CanHitLine(muzzle, 1, 1, npc.position, npc.width, npc.height))
                muzzle = clearOrigin;

            Vector2 velocity = LeadTarget(npc, muzzle).SafeNormalize(new Vector2(Facing, 0f)) * SeedSpeed;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, velocity,
                ModContent.ProjectileType<CurlwoodSeed>(), Projectile.damage, Projectile.knockBack, Projectile.owner);

            if (++shotsSinceSync == 4)
            {
                shotsSinceSync = 0;
                Projectile.netUpdate = true;
            }
        }

        private static Vector2 LeadTarget(NPC npc, Vector2 origin)
        {
            Vector2 offset = npc.Center - origin;
            float travelTicks = MathHelper.Min(offset.Length() / SeedSpeed, 10f);
            return offset + npc.velocity * travelTicks;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D root = TextureAssets.Projectile[Type].Value;
            Texture2D fork = ModContent.Request<Texture2D>(Texture + "_Fork").Value;
            Vector2 ground = (Projectile.Bottom - Main.screenPosition).Floor();
            Main.EntitySpriteDraw(root, ground, null, lightColor, 0f,
                new Vector2(root.Width / 2f, root.Height), 1f, SpriteEffects.None, 0);

            int elapsed = ShotInterval - (int)Projectile.ai[0];
            int frame = 0;
            if (elapsed < 10)
                frame = 1 + elapsed * (FrameCount - 1) / 10;
            else if (Projectile.ai[1] > 0f)
                frame = FrameCount - 1;
            int frameHeight = fork.Height / FrameCount;
            Rectangle source = new Rectangle(0, frame * frameHeight, fork.Width, frameHeight);
            SpriteEffects flip = Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Main.EntitySpriteDraw(fork, (ForkPivot - Main.screenPosition).Floor(), source, lightColor, pitch,
                new Vector2(fork.Width / 2f, 50f), 1f, flip, 0);
            return false;
        }
    }
}
