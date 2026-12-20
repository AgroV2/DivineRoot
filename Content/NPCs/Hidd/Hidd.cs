using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using DivineRoot.Content.Systems;
using Terraria.ID;
using Terraria.ModLoader;
using System;
using System.IO;

namespace DivineRoot.Content.NPCs.Hidd
{
    public class Hidd : ModNPC
    {
        public override string Texture => "DivineRoot/Content/NPCs/Hidd/Hidd";

        public override string BossHeadTexture => "DivineRoot/Content/NPCs/Hidd/Hidd";

        public override void SetDefaults()
        {
            NPC.width = 122;
            NPC.height = 156;

            NPC.aiStyle = -1;
            NPC.damage = 0;
            NPC.defense = 0;
            NPC.lifeMax = 100_000;
            NPC.knockBackResist = 0f;

            NPC.noGravity = false;
            NPC.noTileCollide = false;
            NPC.friendly = false;
            NPC.boss = true;

            NPC.value = 0f;
            NPC.npcSlots = 1f;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.stepSpeed = 1f;
            this.State = 0;
        }

        private enum HiddState { 
            PH1_IDLE = 0,
            PH1_RAM = 1,
            PH1_PRESTOMP = 2,
            PH1_STOMP = 3,
        }
        private ref float State => ref NPC.ai[0];
        // TODO: Rename
        private ref float coolTimer1 => ref NPC.ai[1];
        private ref float dice => ref NPC.ai[2];
        private ref float ramDir => ref NPC.ai[3];

        private Vector2 stompDir = Vector2.Zero;
        public override float SpawnChance(NPCSpawnInfo spawnInfo) => 0f;

        public override void OnKill()
        {
            WorldProgressSystem.DownedHidd = true;

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.WorldData);
        }
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write((double)this.stompDir.X);
            writer.Write((double)this.stompDir.Y);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            this.stompDir.X = (float)reader.ReadDouble();
            this.stompDir.X = (float)reader.ReadDouble();
        }
        private void FaceTarget(Vector2 target)
        {
            NPC.direction = target.X < NPC.Center.X ? -1 : 1;
        }

        public override void AI()
        {
            this.NPC.target = this.NPC.FindClosestPlayer();
            Player p = Main.player[NPC.target];
            NPC.spriteDirection = NPC.direction;

            Vector2 dirToTarget = Vector2.Normalize(p.Center - this.NPC.Center);

            int dirX = dirToTarget.X > 0 ? 1 : -1;
            int dirY = dirToTarget.Y > 0 ? 1 : -1;
            const int maxTimer1 = 60 * 4;
            const float maxVel = 6.0f;
            switch ((HiddState)this.State) {
                case HiddState.PH1_IDLE:
                    FaceTarget(p.Center);
                    Main.NewText($"IDLE{this.coolTimer1}");
                    if (this.coolTimer1 <= maxTimer1)
                    {
                        float zalupa = (float)(this.coolTimer1 / maxTimer1);
                        if (this.coolTimer1 == 0) {
                            this.NPC.velocity.X += 2 * dirX;
                        }
                        else
                        {
                            this.NPC.velocity.X += (maxVel / 120) * dirX;
                        }
                        this.NPC.velocity.X = float.Clamp(this.NPC.velocity.X, -maxVel, maxVel);
                        this.coolTimer1++;
                    }
                    else {
                        if (dice == 1)
                        {
                            this.State = (int)HiddState.PH1_PRESTOMP;
                            this.coolTimer1 = 0;
                        }
                        else if (dice == 0)
                        {
                            this.ramDir = dirX;
                            this.State = (int)HiddState.PH1_RAM;
                            this.coolTimer1 = 0;
                        }
                            this.dice++;
                        break;
                    }
                    break;
                case HiddState.PH1_RAM:
                    Main.NewText($"RAM {this.coolTimer1}");
                    const int maxRamTime = 60;
                    const float maxRamVel = 6.0f;
                    if (coolTimer1 == 0) {
                        this.NPC.velocity.Y = -maxRamVel * 1.2f;
                    }
                    if (this.coolTimer1 <= maxRamTime)
                    {
                        this.NPC.velocity.X = 2 * maxRamVel * ramDir;
                        this.coolTimer1++;
                    }
                    else
                    {
                        this.State = (float)(HiddState.PH1_IDLE);
                        this.coolTimer1 = 0;
                        break;
                    }
                    this.NPC.velocity.X = float.Clamp(this.NPC.velocity.X, -maxVel, maxVel);
                    break;
                case HiddState.PH1_PRESTOMP:
                    const int stomp = 50;
                    Main.NewText($"PRESTOMP {this.coolTimer1}");
                    if (coolTimer1 <= stomp)
                    {
                        if (this.coolTimer1 == 0)
                        {
                            this.NPC.velocity.Y = -maxRamVel * 2f;
                        }
                        else if (this.coolTimer1 == stomp) { 
                            this.State = (float)HiddState.PH1_STOMP;
                            this.coolTimer1 = 0;
                        }
                        this.coolTimer1++;
                    }
                    break;
                case HiddState.PH1_STOMP:
                    Main.NewText($"STOMP {this.coolTimer1}");
                    if (this.coolTimer1 < 220)
                    {
                        const float stompSpeed = 20;
                        this.NPC.velocity = dirToTarget * stompSpeed;
                    }
                    if (this.NPC.collideY)
                    {
                        this.coolTimer1 = 0;
                        this.State = (float)HiddState.PH1_IDLE;
                        break;
                    }
                    coolTimer1++;
                    break;
            }
            if (this.NPC.collideX)
            {
                float stepSpeed = 12;
                Collision.StepUp(ref this.NPC.position, ref this.NPC.velocity, this.NPC.width, this.NPC.height, ref stepSpeed, ref this.NPC.gfxOffY);
            }
            this.dice = (this.dice % 2);
        }

        public override bool PreAI()
        {
            this.AI();
            return false;
        }
    }
}
