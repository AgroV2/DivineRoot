using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.NPCs.Hidd
{
    public sealed class HiddEcho : ModProjectile
    {
        internal const float StartDistance = 576f;
        internal const float Speed = 32f;
        private const int Lifetime = 150;
        private const int ChargeTicks = 37;
        private int ChargeAge => Lifetime - Projectile.timeLeft - (int)Projectile.ai[1];

        public override string Texture => "DivineRoot/Content/NPCs/Hidd/Hidd";

        public override void SetDefaults()
        {
            Projectile.width = Hidd.Width;
            Projectile.height = Hidd.Height;
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override bool? CanDamage() => ChargeAge >= 0 && ChargeAge < ChargeTicks ? null : false;

        public override void AI()
        {
            if (ChargeAge >= ChargeTicks || Main.netMode != NetmodeID.MultiplayerClient &&
                Hidd.owner(Projectile.ai[2]) is not { Splitting: true })
            {
                Projectile.Kill();
                return;
            }

            if (ChargeAge >= 0)
                Projectile.velocity.X = -Projectile.ai[0] * Speed;
            else if (!Main.dedServ && ChargeAge >= -24 && ChargeAge % 6 == 0)
                HiddVisuals.warncharge(Projectile.Center - new Vector2(Projectile.ai[0] * StartDistance, 0f));
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int age = ChargeAge;
            if (age >= -24)
            {
                int direction = -(int)Projectile.ai[0];
                Vector2 bottom = Projectile.Bottom - Main.screenPosition;
                float opacity = MathHelper.Lerp(0.42f, 0.9f, MathHelper.Clamp((age + 24f) / 24f, 0f, 1f));
                HiddVisuals.deer(bottom, direction, new Color(130, 240, 221) * opacity);
                HiddVisuals.mist(bottom - new Vector2(direction * 35f, 18f), age + 24, direction,
                    Color.PaleTurquoise * opacity, 3.1f);
            }

            return false;
        }
    }

    public sealed class HiddBurst : ModProjectile
    {
        private const int BurstTicks = 9;
        private float Radius => Projectile.ai[0];
        private int Delay => (int)Projectile.ai[1];
        private int Age => (int)Projectile.ai[2];

        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 60;
        }

        public override bool? CanDamage() => Age >= Delay && Age < Delay + 5 ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Vector2.DistanceSquared(closest, Projectile.Center) <= Radius * Radius;
        }

        public override void AI()
        {
            Projectile.ai[2]++;
            Lighting.AddLight(Projectile.Center, 0.16f, 0.45f, 0.33f);
            if (Age == Delay && !Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item74 with { Volume = 0.5f }, Projectile.Center);
                for (int i = 0; i < 12; i++)
                {
                    Vector2 radial = Main.rand.NextVector2Unit();
                    Dust.NewDustPerfect(Projectile.Center + radial * Radius * 0.6f, DustID.GrassBlades,
                        radial * 3f, 70, Color.PaleTurquoise, 1.15f).noGravity = true;
                }
            }

            if (Age >= Delay + BurstTicks)
                Projectile.Kill();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            bool exploding = Age >= Delay;
            float progress = exploding ? (Age - Delay) / (float)BurstTicks : Age / (float)Delay;
            HiddVisuals.burst(Projectile.Center - Main.screenPosition, Radius, progress, exploding);
            return false;
        }
    }

    public sealed class HiddHomingMote : ModProjectile
    {
        private const int Lifetime = 300;
        private int Age => Lifetime - Projectile.timeLeft;

        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Lifetime;
        }

        public override bool? CanDamage() => Projectile.tileCollide ? null : false;

        public override bool CanHitPlayer(Player target)
        {
            return Hidd.owner(Projectile.ai[1])?.insidemeleespace(target.Hitbox) != true;
        }

        public override void AI()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient && Hidd.owner(Projectile.ai[1]) == null)
            {
                Projectile.Kill();
                return;
            }

            if (!Projectile.tileCollide)
            {
                if (Age >= 2 && !Collision.SolidCollision(Projectile.position, Projectile.width, Projectile.height))
                    Projectile.tileCollide = true;
                else if (Age >= 24)
                    Projectile.Kill();
                return;
            }

            Player player = Main.player[(int)Projectile.ai[0]];
            if (!player.active || player.dead)
                player = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];

            if (player.active && !player.dead)
            {
                Vector2 toward = Projectile.DirectionTo(player.Center) * 4.3f;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, toward, 0.035f);
            }

            Lighting.AddLight(Projectile.Center, 0.14f, 0.44f, 0.33f);
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.dedServ)
                return;

            for (int i = 0; i < 7; i++)
            {
                Dust.NewDustPerfect(Projectile.Center, DustID.GrassBlades, Main.rand.NextVector2Circular(3f, 3f),
                    70, Color.PaleTurquoise, 1.15f).noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 position = Projectile.Center - Main.screenPosition;
            HiddVisuals.glow(position, 8f, Color.PaleTurquoise * 0.7f);
            HiddVisuals.mist(position - Projectile.velocity * 4f, Age, Projectile.velocity.X < 0f ? -1 : 1,
                Color.PaleTurquoise * 0.72f, 1.2f);
            return false;
        }
    }
}
