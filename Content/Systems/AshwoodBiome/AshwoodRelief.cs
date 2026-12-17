using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;

namespace DivineRoot.Content.Systems.AshwoodBiome
{
    public enum ReliefKind
    {
        Plains,
        Hills,
        Terraces,
        Mesa,
        Ravine,
        Spires
    }

    public struct ReliefSegment
    {
        public ReliefKind Kind;
        public int Start;
        public int End;
    }

    public static class AshwoodRelief
    {
        private const float Blend = 14f;
        private const int MinGap = 20;

        public static List<ReliefSegment> Plan(int left, int right)
        {
            var list = new List<ReliefSegment>();
            var bag = new List<ReliefKind>();
            int x = left;
            ReliefKind last = ReliefKind.Plains;
            bool first = true;
            while (x <= right)
            {
                if (bag.Count == 0)
                {
                    for (int k = 0; k < 6; k++)
                        bag.Insert(WorldGen.genRand.Next(bag.Count + 1), (ReliefKind)k);
                    if (!first && bag[bag.Count - 1] == last)
                        (bag[0], bag[bag.Count - 1]) = (bag[bag.Count - 1], bag[0]);
                }
                ReliefKind kind = bag[bag.Count - 1];
                bag.RemoveAt(bag.Count - 1);
                int length = kind switch
                {
                    ReliefKind.Ravine => WorldGen.genRand.Next(40, 71),
                    ReliefKind.Mesa => WorldGen.genRand.Next(60, 111),
                    ReliefKind.Spires => WorldGen.genRand.Next(50, 91),
                    _ => WorldGen.genRand.Next(70, 141)
                };
                int end = Math.Min(right, x + length - 1);
                if (right - end < 30)
                    end = right;
                list.Add(new ReliefSegment { Kind = kind, Start = x, End = end });
                last = kind;
                first = false;
                x = end + 1;
            }
            return list;
        }

        public static void Profile(List<ReliefSegment> segments, int left, int right, int top,
            int baseFloor, int side, int seed, out int[] floors, out int[] ceilings)
        {
            Profile(segments, left, right, top, baseFloor, side, seed,
                out floors, out ceilings, out _);
        }

        public static void Profile(List<ReliefSegment> segments, int left, int right, int top,
            int baseFloor, int side, int seed, out int[] floors, out int[] ceilings,
            out int[] spireBases)
        {
            int width = right - left + 1;
            floors = new int[width];
            ceilings = new int[width];
            spireBases = new int[width];
            float[] spires = new float[width];
            float[] drapes = new float[width];

            foreach (ReliefSegment s in segments)
                if (s.Kind == ReliefKind.Spires)
                    for (int x = s.Start + 6; x < s.End - 6; x += WorldGen.genRand.Next(7, 15))
                        AddSpike(spires, x - left, WorldGen.genRand.Next(10, 27),
                            WorldGen.genRand.Next(1, 4) + 0.5f);

            for (int x = left + 4; x < right - 4; x += WorldGen.genRand.Next(5, 13))
                if (WorldGen.genRand.Next(3) != 0)
                    AddSpike(drapes, x - left, WorldGen.genRand.Next(4, 17),
                        WorldGen.genRand.Next(1, 4) + 0.5f);

            int lowest = Main.maxTilesY - 45;
            for (int x = left; x <= right; x++)
            {
                int i = x - left;
                float offset = Blended(segments, x, s => Offset(s, x, side, seed, spires[i]));
                float macro = 16f * (Fbm(x / 190f, 40 + side, seed, 2) - 0.5f);
                float wobble = 3f * (Noise(x / 9f, 60 + side, seed) - 0.5f);
                int floor = baseFloor + (int)Math.Round(macro + offset + wobble);

                float lift = 10f * Blended(segments, x, s => s.Kind == ReliefKind.Mesa ? 1f : 0f);
                int ceiling = top + 12 + (int)(16f * Noise(x / 35f, 5, seed) - lift + drapes[i]);

                ceiling = Math.Max(top + 4, ceiling);
                floor = Math.Min(lowest, floor);
                if (floor - ceiling < MinGap)
                    ceiling = Math.Max(top + 4, floor - MinGap);
                if (floor - ceiling < MinGap)
                    floor = ceiling + MinGap;

                floors[i] = floor;
                ceilings[i] = ceiling;
                float plainOffset = Blended(segments, x, s => Offset(s, x, side, seed, 0f));
                int plainFloor = baseFloor + (int)Math.Round(macro + plainOffset + wobble);
                spireBases[i] = Math.Max(floor, Math.Min(lowest, plainFloor));
            }
        }

        public static void DressSpires(int left, int right, int[] floors, int[] spireBases)
        {
            for (int x = left; x <= right; x++)
            {
                int i = x - left;
                for (int y = floors[i]; y < spireBases[i]; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (!IsAsh(tile))
                        continue;
                    SetIridescentBlock(tile);
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (WorldGen.InWorld(x + dx, y + dy, 2))
                                PaintIridescentWall(Main.tile[x + dx, y + dy]);
                }
            }
            for (int x = left; x <= right; x++)
                if (spireBases[x - left] > floors[x - left])
                    for (int y = floors[x - left] - 1; y <= spireBases[x - left]; y++)
                    {
                        WorldGen.TileFrame(x, y, resetFrame: true, noBreak: true);
                        WorldGen.SquareWallFrame(x, y, resetFrame: true);
                    }
        }

        public static int FloodRavines(List<ReliefSegment> segments, int left, int[] floors)
        {
            int filled = 0;
            foreach (ReliefSegment s in segments)
            {
                if (s.Kind != ReliefKind.Ravine)
                    continue;
                int a = s.Start - left, b = s.End - left;
                int deep = a;
                for (int i = a; i <= b; i++)
                    if (floors[i] > floors[deep])
                        deep = i;
                int rim = Math.Max(floors[a], floors[b]);
                if (floors[deep] - rim < 10)
                    continue;
                int level = floors[deep]
                    - (int)((floors[deep] - rim) * (0.25f + 0.25f * WorldGen.genRand.NextFloat()));
                int l = deep, r = deep;
                while (l > a && floors[l - 1] > level) l--;
                while (r < b && floors[r + 1] > level) r++;
                if (l == a || r == b)
                    continue;

                bool sealedBasin = true;
                for (int y = level; y <= floors[deep] && sealedBasin; y++)
                {
                    int lx = left + l - 1, rx = left + r + 1;
                    if (y >= floors[l - 1] && !Main.tile[lx, y].HasTile) sealedBasin = false;
                    if (y >= floors[r + 1] && !Main.tile[rx, y].HasTile) sealedBasin = false;
                }
                for (int i = l; i <= r && sealedBasin; i++)
                    if (!Main.tile[left + i, floors[i]].HasTile && Main.tile[left + i, floors[i]].LiquidAmount == 0)
                        sealedBasin = false;
                if (!sealedBasin)
                    continue;

                for (int i = l; i <= r; i++)
                    for (int y = level; y < floors[i]; y++)
                    {
                        Tile tile = Main.tile[left + i, y];
                        if (tile.HasTile)
                            continue;
                        tile.LiquidType = LiquidID.Lava;
                        tile.LiquidAmount = 255;
                    }
                filled++;
            }
            return filled;
        }

        public static int CarveGrottoes(int left, int right, int[] floors, Func<Tile, bool> canCarve)
        {
            int made = 0;
            for (int x = left + 30; x < right - 30; x++)
            {
                int i = x - left;
                int drop = floors[i + 4] - floors[i - 4];
                if (Math.Abs(drop) < 9 || WorldGen.genRand.Next(3) != 0)
                    continue;
                int dir = drop > 0 ? -1 : 1;
                int mouth = drop > 0 ? x + 4 : x - 4;
                int ground = floors[mouth - left];
                int length = WorldGen.genRand.Next(10, 21);
                int height = WorldGen.genRand.Next(4, 8);
                int back = mouth + dir * length;
                if (back < left + 2 || back > right - 2)
                    continue;
                if (LiquidInBox(Math.Min(mouth, back) - 2, ground - height - 3, Math.Max(mouth, back) + 2, ground + 2))
                    continue;

                int[] roofs = new int[length + 1];
                bool valid = true;
                for (int k = 0; k <= length && valid; k++)
                {
                    int gx = mouth + dir * k;
                    float u = k / (float)length;
                    int clearance = Math.Max(3,
                        (int)Math.Round(height * Math.Sqrt(Math.Max(0f, 1f - u * u))));
                    int roof = ground - clearance;
                    roofs[k] = roof;
                    if (k >= 8 && roof < floors[gx - left] + 2)
                        valid = false;
                    for (int y = roof; y < ground && valid; y++)
                        if (!canCarve(Main.tile[gx, y]))
                            valid = false;
                    if (!IsAsh(Main.tile[gx, ground]))
                        valid = false;
                }
                for (int y = ground - 3; y < ground && valid; y++)
                    if (!IsAsh(Main.tile[back + dir, y]))
                        valid = false;
                if (!valid)
                    continue;

                bool any = false;
                for (int k = 0; k <= length; k++)
                {
                    int gx = mouth + dir * k;
                    int roof = roofs[k];
                    for (int y = roof; y < ground; y++)
                    {
                        Tile tile = Main.tile[gx, y];
                        any |= tile.HasTile;
                        tile.HasTile = false;
                        tile.TileColor = 0;
                        tile.IsHalfBlock = false;
                        tile.Slope = SlopeType.Solid;
                        tile.LiquidAmount = 0;
                        PaintIridescentWall(tile);
                    }
                }
                if (!any)
                    continue;
                for (int k = 0; k <= length; k++)
                    for (int y = roofs[k]; y < ground; y++)
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = mouth + dir * k + (d == 0 ? -1 : d == 1 ? 1 : 0);
                            int ny = y + (d == 2 ? -1 : d == 3 ? 1 : 0);
                            Tile rim = Main.tile[nx, ny];
                            if (IsAsh(rim))
                            {
                                SetIridescentBlock(rim);
                                PaintIridescentWall(rim);
                            }
                        }
                for (int k = -1; k <= length + 1; k++)
                    for (int y = ground - height - 4; y <= ground + 1; y++)
                        if (WorldGen.InWorld(mouth + dir * k, y, 2))
                        {
                            WorldGen.TileFrame(mouth + dir * k, y, resetFrame: true, noBreak: true);
                            WorldGen.SquareWallFrame(mouth + dir * k, y, resetFrame: true);
                        }
                made++;
                x += length + 16;
            }
            return made;
        }

        private static bool IsAsh(Tile tile)
        {
            return tile.HasTile && (tile.TileType == TileID.Ash || tile.TileType == TileID.AshGrass);
        }

        private static void SetIridescentBlock(Tile tile)
        {
            tile.TileType = TileID.IridescentBrick;
            tile.TileColor = 0;
            tile.IsHalfBlock = false;
            tile.Slope = SlopeType.Solid;
            tile.TileFrameX = 0;
            tile.TileFrameY = 0;
        }

        private static void PaintIridescentWall(Tile tile)
        {
            if (tile.LiquidAmount == 0 && (tile.WallType == 0 || tile.WallType == WallID.AshWood))
            {
                tile.WallType = WallID.IridescentBrick;
                tile.WallColor = 0;
            }
        }

        public static int RaisePillars(int left, int right, int[] floors, int[] ceilings)
        {
            int target = WorldGen.genRand.Next(1, 4);
            int made = 0;
            var used = new List<int>();
            for (int attempt = 0; attempt < 80 && made < target; attempt++)
            {
                int x = WorldGen.genRand.Next(left + 30, right - 30);
                int i = x - left;
                int lo = int.MaxValue, hi = int.MinValue, roofTop = int.MaxValue;
                for (int d = -9; d <= 9; d++)
                {
                    lo = Math.Min(lo, floors[i + d]);
                    hi = Math.Max(hi, floors[i + d]);
                    roofTop = Math.Min(roofTop, ceilings[i + d]);
                }
                if (hi - lo > 3)
                    continue;
                bool clash = false;
                foreach (int u in used)
                    if (Math.Abs(u - x) < 70)
                        clash = true;
                if (clash)
                    continue;
                int c = ceilings[i], f = floors[i];
                int span = f - c;
                if (span < 16 || LiquidInBox(x - 9, roofTop, x + 9, hi))
                    continue;

                float mid = WorldGen.genRand.Next(2, 4) + 0.5f;
                float end = WorldGen.genRand.Next(5, 8) + 0.5f;
                bool arch = WorldGen.genRand.Next(4) != 0;
                int archHeight = WorldGen.genRand.Next(5, 7);
                float archHalf = 2.5f;
                int jitterSeed = WorldGen.genRand.Next(1, int.MaxValue);

                for (int y = roofTop; y < hi; y++)
                {
                    float t = Math.Clamp((y - c) / (float)span, 0f, 1f);
                    float s = 2f * t - 1f;
                    float half = mid + (end - mid) * s * s + 1.5f * (Noise(0f, y / 3f, jitterSeed) - 0.5f);
                    int reach = (int)Math.Ceiling(half);
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        if (Math.Abs(dx) > half)
                            continue;
                        if (arch && y >= f - archHeight)
                        {
                            float r = (f - 1 - y) / (float)archHeight;
                            if (r <= 1f && Math.Abs(dx) <= archHalf * Math.Sqrt(Math.Max(0f, 1f - r * r)))
                                continue;
                        }
                        int gx = x + dx;
                        if (!IsFree(gx, y))
                            continue;
                        Tile tile = Main.tile[gx, y];
                        tile.HasTile = true;
                        tile.TileType = TileID.Ash;
                        tile.TileColor = 0;
                        tile.IsHalfBlock = false;
                        tile.Slope = SlopeType.Solid;
                        tile.TileFrameX = 0;
                        tile.TileFrameY = 0;
                    }
                }
                for (int y = roofTop - 1; y <= hi; y++)
                    for (int dx = -9; dx <= 9; dx++)
                        WorldGen.TileFrame(x + dx, y, resetFrame: true, noBreak: true);
                used.Add(x);
                made++;
            }
            return made;
        }

        private static bool LiquidInBox(int x1, int y1, int x2, int y2)
        {
            for (int x = x1; x <= x2; x++)
                for (int y = y1; y <= y2; y++)
                    if (WorldGen.InWorld(x, y, 2) && Main.tile[x, y].LiquidAmount > 0)
                        return true;
            return false;
        }

        public static void SmoothSurface(int left, int right, int[] floors, int[] ceilings)
        {
            for (int x = left + 1; x < right; x++)
            {
                int i = x - left;

                int f = floors[i];
                if (IsBare(x, f) && IsFree(x, f - 1))
                {
                    bool r = floors[i + 1] == f + 1 && IsFree(x + 1, f) && Main.tile[x + 1, f + 1].HasTile;
                    bool l = floors[i - 1] == f + 1 && IsFree(x - 1, f) && Main.tile[x - 1, f + 1].HasTile;
                    if (r ^ l)
                    {
                        Tile tile = Main.tile[x, f];
                        tile.Slope = r ? SlopeType.SlopeDownRight : SlopeType.SlopeDownLeft;
                        WorldGen.TileFrame(x, f, resetFrame: true, noBreak: true);
                    }
                }

                int c = ceilings[i];
                if (IsBare(x, c) && IsFree(x, c + 1))
                {
                    bool r = ceilings[i + 1] == c - 1 && IsFree(x + 1, c) && Main.tile[x + 1, c - 1].HasTile;
                    bool l = ceilings[i - 1] == c - 1 && IsFree(x - 1, c) && Main.tile[x - 1, c - 1].HasTile;
                    if (r ^ l)
                    {
                        Tile tile = Main.tile[x, c];
                        tile.Slope = r ? SlopeType.SlopeUpRight : SlopeType.SlopeUpLeft;
                        WorldGen.TileFrame(x, c, resetFrame: true, noBreak: true);
                    }
                }
            }
        }

        private static float Offset(ReliefSegment s, int x, int side, int seed, float spire)
        {
            float t = Math.Clamp((x - s.Start) / (float)Math.Max(1, s.End - s.Start), 0f, 1f);
            float n = Fbm(x / 70f, 17 * side + 3, seed, 4);
            switch (s.Kind)
            {
                case ReliefKind.Hills:
                    float ridge = Ridge(x / 26f, 17 * side + 9, seed);
                    return 80f * (n - 0.5f) - 18f * ridge * ridge;
                case ReliefKind.Terraces:
                    float h = 110f * (Fbm(x / 90f, 17 * side + 5, seed, 3) - 0.5f);
                    float step = 7f;
                    float q = (float)Math.Floor(h / step);
                    float frac = SmoothStep(0.75f, 1f, h / step - q);
                    return (q + frac) * step;
                case ReliefKind.Mesa:
                    float plateau = SmoothStep(0f, 0.16f, t) * SmoothStep(1f, 0.84f, t);
                    float jag = 4f * (Noise(x / 6f, 70 + side, seed) - 0.5f);
                    return 6f * (n - 0.5f) - (24f + jag) * plateau;
                case ReliefKind.Ravine:
                    float center = 1f - Math.Abs(2f * t - 1f);
                    float cut = (float)Math.Pow(SmoothStep(0.15f, 1f, center), 0.6);
                    return 6f * (n - 0.5f) + 34f * cut;
                case ReliefKind.Spires:
                    return 6f * (n - 0.5f) - spire;
                default:
                    return 8f * (n - 0.5f);
            }
        }

        private static float Blended(List<ReliefSegment> segments, int x, Func<ReliefSegment, float> value)
        {
            int idx = 0;
            while (idx < segments.Count - 1 && x > segments[idx].End)
                idx++;
            ReliefSegment s = segments[idx];
            float v = value(s);
            if (idx + 1 < segments.Count && x > s.End - Blend)
            {
                float k = SmoothStep(-Blend, Blend, x - (s.End + 0.5f));
                v += (value(segments[idx + 1]) - v) * k;
            }
            else if (idx > 0 && x < s.Start + Blend)
            {
                float k = SmoothStep(-Blend, Blend, (s.Start - 0.5f) - x);
                v += (value(segments[idx - 1]) - v) * k;
            }
            return v;
        }

        private static void AddSpike(float[] profile, int center, float height, float halfWidth)
        {
            int reach = (int)Math.Ceiling(halfWidth);
            for (int dx = -reach; dx <= reach; dx++)
            {
                int i = center + dx;
                if (i < 0 || i >= profile.Length)
                    continue;
                float v = height * (1f - (float)Math.Pow(Math.Abs(dx) / (halfWidth + 0.5f), 1.6));
                if (v > profile[i])
                    profile[i] = v;
            }
        }

        private static bool IsBare(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 2))
                return false;
            Tile tile = Main.tile[x, y];
            return tile.HasTile && (tile.TileType == TileID.Ash || tile.TileType == TileID.AshGrass)
                && tile.Slope == SlopeType.Solid && !tile.IsHalfBlock;
        }

        private static bool IsFree(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 2))
                return false;
            Tile tile = Main.tile[x, y];
            return !tile.HasTile && tile.LiquidAmount == 0;
        }

        private static float SmoothStep(float a, float b, float x)
        {
            float t = Math.Clamp((x - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private static float Ridge(float x, int row, int seed)
        {
            return 1f - Math.Abs(2f * Noise(x, row, seed) - 1f);
        }

        private static float Fbm(float x, int row, int seed, int octaves)
        {
            float sum = 0f, amp = 1f, norm = 0f, freq = 1f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * Noise(x * freq, row + o * 31, seed + o * 1013);
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / norm;
        }

        private static float Noise(float x, float y, int seed)
        {
            int ix = (int)Math.Floor(x);
            int iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy, seed) + (Hash(ix + 1, iy, seed) - Hash(ix, iy, seed)) * fx;
            float b = Hash(ix, iy + 1, seed) + (Hash(ix + 1, iy + 1, seed) - Hash(ix, iy + 1, seed)) * fx;
            return a + (b - a) * fy;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (h ^ (h >> 16)) / (float)uint.MaxValue;
            }
        }
    }
}
