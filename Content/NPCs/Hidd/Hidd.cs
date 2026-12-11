using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.NPCs.Hidd
{
    [AutoloadBossHead]
    public sealed partial class Hidd : ModNPC
    {
        private enum Move
        {
            Idle, RamSetup, RamAim, Ram, Approach, Stomp, FirstJump, SecondJump, Dive,
            Split, Rest, FindWispGround, Wisps
        }

        internal const int Width = 108;
        internal const int Height = 150;
        private const int Defense = 12;
        private const int RestTicks = 180;
        private const int TrueMeleeClearance = 48;
        private const float SafeRadius = 148f;
        private static readonly Move[] phaseone = { Move.RamSetup, Move.Approach, Move.FirstJump };
        private static readonly Move[] phasetwo = { Move.RamSetup, Move.Approach, Move.FindWispGround, Move.FirstJump };

        private Move Current => (Move)NPC.ai[0];
        private int Timer => (int)NPC.ai[1];
        private int Phase => (int)NPC.ai[2];
        private int attackindex;
        private int sprouts;
        private int rams;
        private Vector2 splitcenter;
        private int splitside;

        private static bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
        private bool Grounded => NPC.collideY && NPC.velocity.Y >= 0f ||
            NPC.velocity.Y == 0f && Collision.TileCollision(NPC.position, Vector2.UnitY, NPC.width, NPC.height).Y == 0f;
        private float AttackScale => 1f + 0.08f * sprouts;
        internal bool Splitting => Current == Move.Split;
        internal bool ProtectingMelee => Current == Move.Wisps;

        public override void SetDefaults()
        {
            NPC.width = Width;
            NPC.height = Height;
            NPC.damage = 42;
            NPC.defense = Defense;
            NPC.lifeMax = 5200;
            NPC.aiStyle = -1;
            NPC.knockBackResist = 0f;
            NPC.npcSlots = 6f;
            NPC.boss = true;
            NPC.netAlways = true;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot)
        {
            return Current == Move.Ram || Current == Move.Dive || Current == Move.Split && Timer >= 167 && Timer < 204;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (Phase < 2)
            {
                int threshold = Phase == 0 ? NPC.lifeMax / 2 : NPC.lifeMax / 10;
                modifiers.SetMaxDamage(Math.Max(1, NPC.life - threshold));
            }
        }

        public override bool CheckDead()
        {
            if (Phase == 2)
                return true;

            NPC.life = Phase == 0 ? NPC.lifeMax / 2 : NPC.lifeMax / 10;
            NPC.netUpdate = true;
            return false;
        }

        public override void AI()
        {
            NPC.TargetClosest(false);
            if (!NPC.HasValidTarget || NPC.Distance(Main.player[NPC.target].Center) > 3200f)
            {
                NPC.noGravity = true;
                NPC.noTileCollide = true;
                NPC.dontTakeDamage = true;
                NPC.damage = 0;
                NPC.velocity.X *= 0.92f;
                NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, -8f, 0.08f);
                NPC.EncourageDespawn(30);
                return;
            }

            Player player = Main.player[NPC.target];
            if (Authority)
                updatephase(player);

            NPC.defense = Defense + sprouts * 4;
            NPC.damage = (int)(NPC.defDamage * AttackScale);
            NPC.dontTakeDamage = Splitting;
            NPC.hide = Splitting && Timer < 143;
            NPC.noGravity = Splitting || ProtectingMelee || Current == Move.Dive || Current == Move.Rest && !Grounded;
            NPC.noTileCollide = Splitting;
            NPC.ai[1]++;

            switch (Current)
            {
                case Move.Idle:
                    brake();
                    face(player.Center.X);
                    if (Timer >= 32)
                        nextattack();
                    break;
                case Move.RamSetup:
                    setupram(player);
                    break;
                case Move.RamAim:
                    brake();
                    face(player.Center.X);
                    if (Timer >= 25)
                    {
                        NPC.velocity.X = NPC.direction * 20f;
                        change(Move.Ram);
                    }
                    break;
                case Move.Ram:
                    ram(player);
                    break;
                case Move.Approach:
                    approach(player);
                    break;
                case Move.Stomp:
                    stomp(player);
                    break;
                case Move.FirstJump:
                case Move.SecondJump:
                case Move.Dive:
                    leap(player);
                    break;
                case Move.Split:
                    split(player);
                    break;
                case Move.Rest:
                    NPC.velocity = Vector2.Zero;
                    face(player.Center.X);
                    if (Timer >= RestTicks)
                        change(Move.Idle);
                    break;
                case Move.FindWispGround:
                    findwispground(player);
                    break;
                case Move.Wisps:
                    wisps(player);
                    break;
            }
        }

        private void updatephase(Player player)
        {
            if (Phase == 0 && NPC.life <= NPC.lifeMax / 2)
            {
                NPC.ai[2] = 1;
                attackindex = 0;
                splitcenter = player.Center;
                splitside = NPC.Center.X <= player.Center.X ? -1 : 1;
                NPC.velocity = Vector2.Zero;
                change(Move.Split);
                spawnsprouts(player);
            }

            if (Phase == 1 && NPC.life <= NPC.lifeMax / 10)
            {
                NPC.ai[2] = 2;
                NPC.netUpdate = true;
                spawnsprouts(player);
            }

            int alive = 0;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.ModNPC is HiddSprout && npc.ai[0] == NPC.whoAmI)
                    alive++;
            }

            if (sprouts != alive)
            {
                sprouts = alive;
                NPC.netUpdate = true;
            }
        }

        private void spawnsprouts(Player player)
        {
            for (int i = 0; i < 3; i++)
            {
                float offset = (i - 1) * 208f + (Phase == 1 ? -52f : 52f);
                Vector2 bottom = player.Bottom + new Vector2(offset, 0f);
                if (findground(bottom, HiddSprout.Width, HiddSprout.Height, 12, 20, 0, out Vector2 grounded))
                    bottom = grounded;

                NPC.NewNPC(NPC.GetSource_FromAI(), (int)bottom.X, (int)bottom.Y,
                    ModContent.NPCType<HiddSprout>(), ai0: NPC.whoAmI);
            }
        }

        private void nextattack()
        {
            Move[] attacks = Phase == 0 ? phaseone : phasetwo;
            rams = 0;
            change(attacks[attackindex++ % attacks.Length]);
        }

        private void setupram(Player player)
        {
            float distance = player.Center.X - NPC.Center.X;
            float spacing = Math.Abs(distance);
            if (Timer >= 75 || spacing >= 245f && spacing <= 510f && Grounded)
            {
                change(Move.RamAim);
                return;
            }

            face(player.Center.X);
            walk(spacing > 510f ? NPC.direction : -NPC.direction, 7f);
        }

        private void ram(Player player)
        {
            if (Timer > 1 && (NPC.collideX || Timer >= 35 || Timer >= 19 &&
                (player.Center.X - NPC.Center.X) * NPC.direction < -145f))
            {
                brake();
                rams++;
                change(Phase > 0 && rams == 1 ? Move.RamSetup : Move.Idle);
            }
        }

        private void approach(Player player)
        {
            float distance = player.Center.X - NPC.Center.X;
            face(player.Center.X);
            if (Grounded && (Math.Abs(distance) <= 85f || Timer >= 105))
            {
                change(Move.Stomp);
                return;
            }

            walk(NPC.direction, Math.Abs(distance) > 62f ? 9f : 0f);
            if (Timer >= 150)
                change(Move.Idle);
        }

        private void stomp(Player player)
        {
            brake();
            if (Timer == 25 && Grounded)
            {
                Vector2 foot = NPC.Bottom - Vector2.UnitY * 8f + new Vector2(NPC.direction * 16f, 0f);
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item14, foot);

                if (Authority)
                {
                    fire<HiddBurst>(foot, Vector2.Zero, Phase == 0 ? 35 : 48, Phase == 0 ? 90f : 112f, 12f);
                    if (Phase > 0)
                    {
                        for (int i = -2; i <= 2; i++)
                        {
                            Vector2 bottom = NPC.Bottom + new Vector2(i * 48f, 0f);
                            if (findground(bottom, 12, 16, 5, 8, 0, out Vector2 grounded))
                                bottom = grounded;

                            fire<HiddHomingMote>(bottom + Vector2.UnitY * 9f,
                                new Vector2(i * 0.85f, -3.6f), 23, player.whoAmI, NPC.whoAmI);
                        }
                    }
                }
            }

            if (Timer >= 56)
                change(Move.Idle);
        }

        private void leap(Player player)
        {
            if (Current == Move.Dive)
            {
                if (Timer >= 48 || Timer > 1 && NPC.collideY && NPC.velocity.Y >= 0f)
                    change(Move.Idle);
                return;
            }

            float horizontal = MathHelper.Clamp((player.Center.X - NPC.Center.X) / 36f, -7f, 7f);
            face(player.Center.X);
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, horizontal, 0.12f);

            if (Current == Move.FirstJump)
            {
                if (Timer == 1)
                    NPC.velocity.Y = -10f;
                if (Timer >= 17)
                {
                    NPC.velocity.Y = Math.Min(-10.5f, NPC.velocity.Y - 6f);
                    change(Move.SecondJump);
                }
                return;
            }

            if (Timer >= 18)
            {
                float downward = Math.Max(65f, player.Center.Y - NPC.Center.Y);
                Vector2 aim = new Vector2(player.Center.X - NPC.Center.X, downward);
                aim.X = MathHelper.Clamp(aim.X, -downward * 1.35f, downward * 1.35f);
                NPC.velocity = aim.SafeNormalize(Vector2.UnitY) * 23f;
                change(Move.Dive);
            }
        }

        private void split(Player player)
        {
            if (Timer == 1 && Authority)
            {
                launchecho(splitside, 25);
                launchecho(-splitside, 93);
            }

            if (Timer == 143)
            {
                NPC.Center = splitcenter + new Vector2(splitside * HiddEcho.StartDistance, 0f);
                NPC.velocity = Vector2.Zero;
                face(splitcenter.X);
                NPC.netUpdate = true;
            }

            if (Timer == 167)
                NPC.velocity.X = -splitside * HiddEcho.Speed;

            if (!Main.dedServ && Timer >= 143 && Timer < 167 && Timer % 6 == 5)
                HiddVisuals.warncharge(splitcenter);

            if (Timer >= 204)
            {
                NPC.velocity = Vector2.Zero;
                if (Authority)
                {
                    Vector2 focus = player.Bottom + new Vector2(-splitside * 135f, 0f);
                    if (findclearing(focus, out Vector2 bottom) || findground(focus, NPC.width, NPC.height, 12, 18, 0, out bottom))
                        NPC.Bottom = bottom;
                }

                change(Move.Rest);
            }
        }

        private void launchecho(int side, int delay)
        {
            Vector2 position = splitcenter + new Vector2(side * HiddEcho.StartDistance, 0f);
            fire<HiddEcho>(position, Vector2.Zero, 42, side, delay, NPC.whoAmI);
        }

        private void findwispground(Player player)
        {
            brake();
            face(player.Center.X);
            if (!Authority)
                return;

            bool nearby = Vector2.DistanceSquared(NPC.Bottom, player.Bottom) < 420f * 420f;
            if (nearby && Grounded && hasmeleeopening(NPC.Bottom, NPC.width, NPC.height, TrueMeleeClearance))
            {
                NPC.velocity = Vector2.Zero;
                change(Move.Wisps);
                return;
            }

            if (Timer is 30 or 45 or 60 &&
                findclearing(player.Bottom + new Vector2(NPC.direction * -135f, 0f), out Vector2 ground))
            {
                NPC.Bottom = ground;
                NPC.velocity = Vector2.Zero;
                change(Move.Wisps);
                return;
            }

            if (Timer >= 60)
                change(Move.Idle);
        }

        private void wisps(Player player)
        {
            NPC.velocity = Vector2.Zero;
            face(player.Center.X);

            if (Authority && Timer >= 30 && Timer <= 110 && (Timer - 30) % 20 == 0)
            {
                Vector2 focus = NPC.Center + Vector2.Clamp(player.Center - NPC.Center,
                    new Vector2(-240f, -135f), new Vector2(240f, 135f)) * 0.7f;

                for (int i = 0; i < 5; i++)
                {
                    const float radius = 54f;
                    float gap = SafeRadius + radius + 16f;
                    for (int attempt = 0; attempt < 16; attempt++)
                    {
                        Vector2 position = focus + Main.rand.NextVector2Circular(470f, 245f);
                        if (Vector2.DistanceSquared(NPC.Center, position) < gap * gap ||
                            !WorldGen.InWorld((int)(position.X / 16f), (int)(position.Y / 16f), 10) ||
                            Collision.SolidCollision(position - new Vector2(8f), 16, 16))
                            continue;

                        fire<HiddBurst>(position, Vector2.Zero, 29, radius, 40f);
                        break;
                    }
                }
            }

            if (Timer >= 166)
                change(Move.Idle);
        }

        private void fire<T>(Vector2 position, Vector2 velocity, float damage, float first, float second, float third = 0f)
            where T : ModProjectile
        {
            damage *= AttackScale;
            int scaled = NPC.GetAttackDamage_ForProjectiles(damage, damage * 1.25f);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), position, velocity, ModContent.ProjectileType<T>(),
                scaled, 0f, Main.myPlayer, first, second, third);
        }

        private void walk(int direction, float speed)
        {
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, direction * speed, 0.14f);
            if (speed > 0f && Grounded && NPC.collideX)
                NPC.velocity.Y = -8f;
        }

        private void brake() => NPC.velocity.X *= 0.76f;

        private void face(float x)
        {
            NPC.spriteDirection = NPC.direction = x >= NPC.Center.X ? 1 : -1;
        }

        private void change(Move move)
        {
            NPC.ai[0] = (int)move;
            NPC.ai[1] = 0f;
            NPC.netUpdate = true;
            if (move is Move.Rest or Move.Wisps)
            {
                NPC.hide = false;
                NPC.dontTakeDamage = false;
                NPC.noTileCollide = false;
            }
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(attackindex);
            writer.Write((byte)sprouts);
            writer.Write((byte)rams);
            writer.Write(splitcenter.X);
            writer.Write(splitcenter.Y);
            writer.Write((sbyte)splitside);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            attackindex = reader.ReadInt32();
            sprouts = reader.ReadByte();
            rams = reader.ReadByte();
            splitcenter = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            splitside = reader.ReadSByte();
        }
    }
}
