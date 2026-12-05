using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Projectiles.Guidelight
{
    public sealed class GuidelightWisp : ModProjectile
    {
        private const int Frames = 4;
        private const int Lifetime = 100;
        private const int Emergence = 8;
        private int Age => Lifetime - Projectile.timeLeft;

        internal static Vector2 LaunchVelocity(Vector2 lantern, Vector2 target, int ownerFacing)
        {
            float horizontal = lantern.X - target.X;
            int side = System.MathF.Abs(horizontal) > 8f ? System.Math.Sign(horizontal) : ownerFacing;
            return new Vector2(side * 9.1f, -3.6f);
        }

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = Frames;
            ProjectileID.Sets.TrailCacheLength[Type] = 6;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 16;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.friendly = true;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Lifetime;
        }

        private NPC? Target
        {
            get
            {
                int index = (int)Projectile.ai[0];
                if ((uint)index >= Main.maxNPCs)
                    return null;

                NPC target = Main.npc[index];
                return target.active && target.life > 0 && target.type == (int)Projectile.ai[1] ? target : null;
            }
        }

        public override bool? CanDamage() => Age >= Emergence;
        public override bool? CanCutTiles() => false;
        public override bool CanHitPvp(Player target) => false;
        public override bool? CanHitNPC(NPC target)
        {
            int index = (int)Projectile.ai[0];
            bool isFocus = target.whoAmI == index || target.realLife == index;
            return isFocus && Target != null &&
                Collision.CanHitLine(Projectile.Center, 1, 1, target.Center, 1, 1) ? null : false;
        }

        public override void AI()
        {
            NPC? target = Target;
            if (target == null)
            {
                Projectile.Kill();
                return;
            }

            if (Age >= Emergence)
            {
                Vector2 offset = target.Center - Projectile.Center;
                float angle = Projectile.velocity.ToRotation();
                float maxTurn = offset.LengthSquared() < 29f * 29f ? 0.58f : 0.32f;
                float turn = MathHelper.Clamp(MathHelper.WrapAngle(offset.ToRotation() - angle), -maxTurn, maxTurn);
                float speed = MathHelper.Lerp(Projectile.velocity.Length(), 14.2f, 0.28f);
                Projectile.velocity = (angle + turn).ToRotationVector2() * speed;
            }

            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.frame = Age / 4 % Frames;
            Lighting.AddLight(Projectile.Center, 0.16f, 0.47f, 0.44f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.myPlayer == Projectile.owner)
                Projectile.NewProjectile(Projectile.GetSource_OnHit(target), Projectile.Center, Vector2.Zero,
                    ModContent.ProjectileType<GuidelightPulse>(), 0, 0f, Projectile.owner, GuidelightPulse.WispImpact);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            int frameHeight = texture.Height / Frames;
            Rectangle source = new(0, Projectile.frame * frameHeight, texture.Width, frameHeight);
            Vector2 origin = new(texture.Width * 0.5f, frameHeight * 0.5f);
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--)
            {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;

                float fade = 1f - i / (float)Projectile.oldPos.Length;
                Vector2 center = Projectile.oldPos[i] + Projectile.Size * 0.5f;
                Main.EntitySpriteDraw(texture, center - Main.screenPosition, source, new Color(58, 181, 187, 0) * (fade * 0.27f),
                    Projectile.rotation, origin, 0.66f + fade * 0.22f, SpriteEffects.None, 0);
            }

            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, source, Color.White,
                Projectile.rotation, origin, 1f, SpriteEffects.None, 0);
            return false;
        }
    }
}
