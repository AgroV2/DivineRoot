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
using System.Runtime.InteropServices;
using Microsoft.Build.Framework;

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
            NPC.damage = 1;
            NPC.defense = 1;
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

        private enum HiddState
        {
            PH1_IDLE = 0,
            PH1_PRERAM = 1,
            PH1_RAM = 2,
            PH1_PRESTOMP = 3,
            PH1_STOMP = 4,
        }
        private ref float State => ref NPC.ai[0];
        // TODO: Rename
        private ref float coolTimer1 => ref NPC.ai[1];
        private ref float dice => ref NPC.ai[2];
        private ref float ramDir => ref NPC.ai[3];

        public override float SpawnChance(NPCSpawnInfo spawnInfo) => 0f;

        public override void OnKill()
        {
            WorldProgressSystem.DownedHidd = true;

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.WorldData);
        }
        private void FaceTarget(Vector2 target)
        {
            NPC.direction = target.X < NPC.Center.X ? -1 : 1;
        }


        const float maxVel = 6.0f;

        void PH1_IDLE(Vector2 dirToTarget, int dirX, int dirY, Player target)
        {
            const int maxTimer1 = 60 * 4;
            FaceTarget(target.Center);
            if (this.coolTimer1 <= maxTimer1)
            {
                float zalupa = (float)(this.coolTimer1 / maxTimer1);
                if (this.coolTimer1 == 0)
                {
                    this.NPC.velocity.X += 2 * dirX;
                }
                else
                {
                    this.NPC.velocity.X += (maxVel / 120) * dirX;
                }
                this.coolTimer1++;
            }
            else
            {
                if (dice == 1)
                {
                    this.State = (int)HiddState.PH1_PRESTOMP;
                    this.coolTimer1 = 0;
                }
                else if (dice == 0)
                {
                    this.ramDir = dirX;
                    this.State = (int)HiddState.PH1_PRERAM;
                    this.coolTimer1 = 0;
                }
                this.dice++;
            }
        }

        const int maxRamTime = 90;
        const int maxPreRamTime = 140;
        const float ramSpeed = 16.0f;
        const float preRamSpeed = 16.0f;

        void PH1_PRERAM(Vector2 dirToTarget, int dirX, int dirY, Player target)
        {
            const float preRamDistance = (preRamSpeed * (maxRamTime - 1)) / 4;
            this.NPC.spriteDirection = dirX * -1;
            float targetX = this.NPC.Center.X + preRamDistance * dirX;
            this.NPC.velocity.X = (-1 * dirX * (this.coolTimer1 / maxPreRamTime) * ramSpeed);
            float fallibility = 0.9f;
            if (Vector2.Distance(this.NPC.Center, target.Center) > preRamDistance * fallibility || this.coolTimer1 >= maxPreRamTime)
            {
                this.State = (float)HiddState.PH1_RAM;
                this.ramDir = dirToTarget.X;
                this.coolTimer1 = 0;
                this.FaceTarget(target.Center);
                return;
            }
            coolTimer1++;
        }

        void PH1_RAM(Vector2 dirToTarget, int dirX, int dirY, Player target)
        {
            const float jumpForce = 7.0f;
            if (coolTimer1 == 0)
            {
                this.NPC.velocity.Y = -jumpForce;
            }
            if (this.coolTimer1 <= maxRamTime)
            {
                this.NPC.velocity.X = ramSpeed * ramDir;
            }
            else
            {
                this.State = (float)(HiddState.PH1_IDLE);
                this.coolTimer1 = 0;
                return;
            }
            this.coolTimer1++;
        }


        void PH1_PRESTOMP(Vector2 dirToTarget, int dirX, int dirY, Player target)
        {
            const int stomp = 70;
            const float prestompJumpForce = 6;
            const float flyDist = 16 * 12;
            float targetRotation = this.NPC.spriteDirection == 1 ? MathF.PI / 2f : MathF.PI * 1.5f;
            this.NPC.rotation = float.Lerp(this.NPC.rotation, targetRotation, coolTimer1 / stomp);
            if (coolTimer1 <= stomp)
            {
                if (this.coolTimer1 == 0)
                {
                    this.NPC.velocity.Y = -prestompJumpForce * 2f;
                }
                else if (this.coolTimer1 > 0 && this.coolTimer1 < stomp) {
                    float targetX = target.Center.X - this.NPC.width / 2;
                    this.NPC.position.X = float.Lerp(this.NPC.position.X, targetX, this.coolTimer1 / stomp);
                    float targetY = target.Center.Y - this.NPC.height / 2 - flyDist;
                    this.NPC.position.Y = float.Lerp(this.NPC.position.Y, targetY, this.coolTimer1 / stomp);
                }
                else if (this.coolTimer1 == stomp)
                {
                    this.State = (float)HiddState.PH1_STOMP;
                    this.coolTimer1 = 0;
                    return;
                }
                this.coolTimer1++;
            }
        }

        void PH1_STOMP(Vector2 dirToTarget, int dirX, int dirY, Player target)
        {
            if (this.coolTimer1 < 220)
            {
                const float stompSpeed = 16;
                this.NPC.noGravity = true;
                this.NPC.velocity.Y = stompSpeed;
                this.NPC.velocity.X = 0;
                Main.NewText($"STOMP:DESCENDING:VEL:{this.NPC.velocity.Y}");
            }
            if (this.coolTimer1 > 0 && this.NPC.collideY)
            {
                this.NPC.noGravity = false;
                this.coolTimer1 = 0;
                this.State = (float)HiddState.PH1_IDLE;
                this.NPC.rotation = 0f;
                return;
            }
            coolTimer1++;
        }
        public override void AI()
        {
            this.NPC.target = this.NPC.FindClosestPlayer();
            Player p = Main.player[NPC.target];
            NPC.spriteDirection = NPC.direction;

            Vector2 dirToTarget = Vector2.Normalize(p.Center - this.NPC.Center);

            int dirX = dirToTarget.X > 0 ? 1 : -1;
            int dirY = dirToTarget.Y > 0 ? 1 : -1;
            switch ((HiddState)this.State)
            {
                case HiddState.PH1_IDLE:
                    Main.NewText($"IDLE{this.coolTimer1}");
                    PH1_IDLE(dirToTarget, dirX, dirY, p);
                    break;
                case HiddState.PH1_PRERAM:
                    Main.NewText($"IDLE{this.coolTimer1}");
                    PH1_PRERAM(dirToTarget, dirX, dirY, p);
                    break;
                case HiddState.PH1_RAM:
                    Main.NewText($"RAM {this.coolTimer1}");
                    PH1_RAM(dirToTarget, dirX, dirY, p);
                    break;
                case HiddState.PH1_PRESTOMP:
                    Main.NewText($"PRESTOMP {this.coolTimer1}");
                    PH1_PRESTOMP(dirToTarget, dirX, dirY, p);
                    break;
                case HiddState.PH1_STOMP:
                    Main.NewText($"STOMP {this.coolTimer1}");
                    PH1_STOMP(dirToTarget, dirX, dirY, p);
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
