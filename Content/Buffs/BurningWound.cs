using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace DivineRoot.Content.Buffs
{
    
    
    
    
    
    public class BurningWound : ModBuff
    {
        public const int DurationTicks = 60 * 10;
        public const float MeleeDamageTakenMultiplier = 1.1f;

        public override string Texture => $"Terraria/Images/Buff_{BuffID.BloodButcherer}";

        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.buffNoSave[Type] = true;
            Main.pvpBuff[Type] = true;
            BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
        }

        public override void Update(NPC npc, ref int buffIndex)
        {
            if (Main.dedServ)
                return;

            if (Main.rand.NextBool(8))
            {
                Vector2 position = npc.Center + Main.rand.NextVector2Circular(npc.width * 0.5f, npc.height * 0.5f);
                Dust dust = Dust.NewDustPerfect(position,
                    Main.rand.NextBool(2) ? DustID.Torch : DustID.Blood,
                    new Vector2(0f, -Main.rand.NextFloat(0.5f, 1.5f)),
                    0, default, Main.rand.NextFloat(0.8f, 1.3f));
                dust.noGravity = true;
            }
        }
    }

    public class BurningWoundGlobalNPC : GlobalNPC
    {
        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
        {
            if (npc.HasBuff(ModContent.BuffType<BurningWound>()) &&
                modifiers.DamageType.CountsAsClass(DamageClass.Melee))
            {
                modifiers.FinalDamage *= BurningWound.MeleeDamageTakenMultiplier;
            }
        }
    }
}
