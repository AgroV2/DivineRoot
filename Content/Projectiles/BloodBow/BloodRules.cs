using System;
using Terraria.ID;

namespace DivineRoot.Content.Projectiles.BloodBow;

internal static class BloodRules
{
    public const int ChargeTicks = 90;
    public const int VolleyTicks = 30;
    public const int ArrowCount = 14;
    public const int FlightUpdates = 4;
    public static int ShotTick(int index) => index * (VolleyTicks - 1) / (ArrowCount - 1);
    public static int EmbedTicks(int ammo) =>
        ammo == ItemID.ShimmerArrow || ammo == ItemID.MoonlordArrow ? 2700 : 1800;
    public static float RendMultiplier(int ammo) =>
        ammo == ItemID.MoonlordArrow ? 1.5f : ammo == ItemID.UnholyArrow ? 1.25f : 1f;
    public static int RendDamage(int count, float weightedMultipliers) =>
        (int)MathF.Round(500f * (1f + 0.2f * (count - 1)) * weightedMultipliers / count);
    public static int Debuff(int ammo) => ammo switch
    {
        ItemID.FlamingArrow => BuffID.OnFire,
        ItemID.FrostburnArrow => BuffID.Frostburn,
        ItemID.CursedArrow => BuffID.CursedInferno,
        ItemID.IchorArrow => BuffID.Ichor,
        ItemID.VenomArrow => BuffID.Venom,
        _ => 0
    };
}
