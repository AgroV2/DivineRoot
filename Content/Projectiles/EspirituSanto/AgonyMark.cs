using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using DivineRoot.Content.Buffs;

namespace DivineRoot.Content.Projectiles.EspirituSanto
{
    public sealed class AgonyMark : ModProjectile
    {
        private const int Duration = 240;
        private NPC Target => Main.npc[(int)Projectile.ai[0]];
        private bool IsOwner => Main.netMode != NetmodeID.Server && Projectile.owner == Main.myPlayer;
        public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.WoodenArrowFriendly}";

        internal static void Apply(Projectile source, NPC target)
        {
            int markerType = ModContent.ProjectileType<AgonyMark>();
            int debuffType = ModContent.BuffType<SantoAgony>();
            if (!target.active || target.life <= 0 || target.buffImmune[debuffType])
                return;

            foreach (Projectile mark in Main.ActiveProjectiles)
            {
                if (mark.type == markerType && (int)mark.ai[0] == target.whoAmI)
                    return;
            }

            target.AddBuff(debuffType, Duration);
            Projectile.NewProjectile(source.GetSource_FromThis(), target.Center, Vector2.Zero, markerType, 0, 0f,
                source.owner, target.whoAmI, target.type);
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.timeLeft = Duration;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanDamage() => false;
        public override bool PreDraw(ref Color lightColor) => false;

        public override void AI()
        {
            if ((uint)(int)Projectile.ai[0] >= (uint)Main.maxNPCs)
            {
                Projectile.Kill();
                return;
            }

            Player owner = Main.player[Projectile.owner];
            NPC target = Target;
            if (!target.active || target.life <= 0 || target.type != (int)Projectile.ai[1])
            {
                BurstAndKill();
                return;
            }

            Projectile.Center = target.Center;
            foreach (Projectile other in Main.ActiveProjectiles)
            {
                if (other.type == Type && other.ai[0] == Projectile.ai[0] && other.ai[1] == Projectile.ai[1] &&
                    (other.owner < Projectile.owner || (other.owner == Projectile.owner && other.identity < Projectile.identity)))
                {
                    Projectile.Kill();
                    return;
                }
            }

            if (!Main.dedServ && Projectile.timeLeft % 12 == 0)
            {
                Dust spark = Dust.NewDustPerfect(target.Center + Main.rand.NextVector2Circular(target.width * 0.42f, target.height * 0.38f),
                    DustID.Blood, -Vector2.UnitY * 0.5f, 85, default, 0.9f);
                spark.noGravity = true;
            }

            if (!IsOwner)
                return;

            int elapsed = Duration - Projectile.timeLeft + 1;
            if (elapsed % 60 == 0 && !target.dontTakeDamage && !target.immortal)
            {
                bool boss = SantoRunes.IsBoss(target);
                int damage = boss ? Math.Clamp(target.lifeMax / 500, 1, 8) : Math.Max(1, target.lifeMax / 20);
                NPC.HitInfo hit = new NPC.HitInfo
                {
                    Damage = damage,
                    SourceDamage = damage,
                    DamageType = DamageClass.Ranged,
                    HitDirection = owner.direction,
                    Knockback = 0f
                };

                var dealt = target.StrikeNPC(hit);
                if (Main.netMode == NetmodeID.MultiplayerClient)
                    NetMessage.SendStrikeNPC(target, hit);
                if (dealt > 0 && owner.active && !owner.dead && !target.SpawnedFromStatue)
                    owner.Heal(2 + ((elapsed / 60) & 1));
            }

            if (Projectile.timeLeft == 1 || target.life <= 0)
                BurstAndKill();
        }

        private void BurstAndKill()
        {
            if (IsOwner)
                EspirituSantoImpact.Spawn(Projectile, Projectile.Center, SantoRune.Agony);
            Projectile.Kill();
        }
    }
}
