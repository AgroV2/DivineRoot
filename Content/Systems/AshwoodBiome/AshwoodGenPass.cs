using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.IO;
using Terraria.WorldBuilding;
using Terraria.DataStructures;
using Terraria.Utilities;
using StructureHelper.API;
using DivineRoot.Content.Tiles;

namespace DivineRoot.Content.Systems.AshwoodBiome
{

    public class AshwoodGenPass : GenPass
    {

        public AshwoodGenPass(string name, float weight) : base(name, weight) { }

        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            progress.Message = "Ashwood: ash terraces and lava basins";
            AshwoodWorldSystem.AshwoodTiles.Clear();
            int side = WorldGen.genRand.Next(2);
            AshwoodWorldSystem.AshwoodSide = side;
            List<Point16> floor = GenerateAshwoodTerrain(side);
            List<LavaRiver> lavaRivers = FindLavaRivers(side);
            progress.Set(0.75f);
            progress.Message = "Ashwood: crater and descent";
            List<Rectangle> crater = PlaceKratir(floor, side);
            progress.Message = "Ashwood: ash-wall shells";
            PlaceAshWalls(crater, side);
            RemoveUnsupportedOre(side);
            RelocateAshwoodHellstone(crater, side);
            RemoveUnsupportedVegetation(side);
            RemoveVanillaAshVegetation(side);
            RemoveAshwoodObsidianChests(side);
            progress.Message = "Ashwood: ashland ruins";
            PlaceAshlands(lavaRivers, crater, side);
            progress.Set(1f);
        }

        private static List<Point16> GenerateAshwoodTerrain(int chosenSide)
        {
            int seed = WorldGen.genRand.Next(1, int.MaxValue);
            int top = Main.UnderworldLayer;
            int height = Main.maxTilesY - top;
            int edge = Main.maxTilesX / 6;
            List<Point16> anchors = new List<Point16>();
            Mod mod = ModContent.GetInstance<AshwoodWorldSystem>().Mod;
            List<ushort> poles = new List<ushort>();
            foreach (string name in new[] { "RaggedPoleTile", "RaggedPoleTile3", "RaggedPoleTile4" })
                if (ModContent.TryFind<ModTile>(mod.Name, name, out var pole))
                    poles.Add(pole.Type);
            int ravines = 0, grottoes = 0, pillars = 0;
            int pools = 0, covers = 0, poleCount = 0, trees = 0, vines = 0, chains = 0, columns = 0, clusters = 0;
            var poleCounts = new Dictionary<ushort, int>();
            foreach (ushort type in poles) poleCounts[type] = 0;
            {
                int side = chosenSide;
                int left = side == 0 ? 12 : Main.maxTilesX - edge;
                int right = side == 0 ? edge - 1 : Main.maxTilesX - 13;
                List<ReliefSegment> segments = AshwoodRelief.Plan(left, right);
                AshwoodRelief.Profile(segments, left, right, top,
                    top - BottomLift + (int)(height * 0.57f), side, seed,
                    out int[] floors, out int[] ceilings, out int[] spireBases);
                ceilingLeft = left;
                ceilingProfile = ceilings;
                for (int x = left; x <= right; x++)
                {
                    int floor = floors[x - left];
                    int ceiling = ceilings[x - left];
                    for (int y = top; y < Main.maxTilesY - 10; y++)
                    {
                        Tile tile = Main.tile[x, y];
                        bool ground = y >= floor || y <= ceiling;
                        if (ground ? !CanEditTerrain(tile) : !CanCarveTerrain(tile))
                            continue;
                        tile.LiquidAmount = 0;
                        if (ground)
                        {
                            SetBlock(x, y, y == floor ? TileID.AshGrass : TileID.Ash);
                            if (y == floor || y == floor + 1)
                                AshwoodWorldSystem.AshwoodTiles.Add(new Point16(x, y));
                        }
                        else
                        {
                            tile.HasTile = false;
                            tile.TileColor = 0;
                            if (tile.WallType < WallID.Count)
                                tile.WallType = 0;
                        }
                    }
                    if (x % 5 == 0)
                        anchors.Add(new Point16(x, floor));
                }

                AshwoodRelief.DressSpires(left, right, floors, spireBases);

                for (int x = left + 26; x < right - 24; x += WorldGen.genRand.Next(38, 56))
                {
                    int kind = WorldGen.genRand.Next(3);
                    int radius, depth;
                    float p;
                    if (kind == 0)
                    { radius = WorldGen.genRand.Next(12, 20); depth = WorldGen.genRand.Next(8, 15); p = 1.0f + WorldGen.genRand.Next(4) * 0.2f; }
                    else if (kind == 1)
                    { radius = WorldGen.genRand.Next(15, 25); depth = WorldGen.genRand.Next(4, 8); p = 1.4f + WorldGen.genRand.Next(4) * 0.2f; }
                    else
                    { radius = WorldGen.genRand.Next(8, 14); depth = WorldGen.genRand.Next(11, 20); p = 0.7f + WorldGen.genRand.Next(3) * 0.15f; }
                    if (x - radius < left + 1 || x + radius > right - 1) continue;
                    int flatLo = int.MaxValue, flatHi = int.MinValue;
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        flatLo = System.Math.Min(flatLo, floors[x + dx - left]);
                        flatHi = System.Math.Max(flatHi, floors[x + dx - left]);
                    }
                    if (flatHi - flatLo > 8) continue;

                    int lip = 0;
                    for (int dx = -radius; dx <= radius; dx++)
                        lip = System.Math.Max(lip, floors[x + dx - left] + 2);
                    bool covered = pools % 3 == 0;
                    bool rim = WorldGen.genRand.Next(3) == 0;
                    ushort rimType = WorldGen.genRand.NextBool() ? TileID.Obsidian : TileID.Ash;
                    int level = lip + (kind == 1 ? 1 : WorldGen.genRand.Next(1, 5));

                    int[] beds = new int[radius * 2 + 1];
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        float nd = dx / (float)radius;
                        float a = System.Math.Abs(nd);
                        float f = (float)System.Math.Pow(System.Math.Max(0f, 1f - nd * nd), p);
                        int bed = lip + (int)System.Math.Round(depth * f);
                        if (bed < lip + 1) bed = lip + 1;
                        beds[dx + radius] = bed;
                        for (int y = floors[x + dx - left]; y <= bed + 2; y++)
                        {
                            Tile tile = Main.tile[x + dx, y];
                            if (y >= bed ? !CanEditTerrain(tile) : !CanCarveTerrain(tile))
                                continue;
                            if (y >= bed)
                                SetBlock(x + dx, y, rim && a > 0.8f ? rimType : TileID.Ash);
                            else
                            {
                                tile.HasTile = false;
                                tile.LiquidType = LiquidID.Lava;
                                tile.LiquidAmount = y >= level ? (byte)255 : (byte)0;
                            }
                        }
                        if (covered && a > 0.15f && a < 0.85f
                            && CanEditTerrain(Main.tile[x + dx, lip]))
                            SetBlock(x + dx, lip, TileID.Ash);
                    }

                    for (int i = 0; i < beds.Length; i++)
                    {
                        Tile tile = Main.tile[x + i - radius, beds[i]];
                        if (!tile.HasTile) continue;
                        bool deeperRight = i + 1 < beds.Length && beds[i + 1] == beds[i] + 1;
                        bool deeperLeft = i > 0 && beds[i - 1] == beds[i] + 1;
                        if (deeperRight) tile.Slope = SlopeType.SlopeDownRight;
                        else if (deeperLeft) tile.Slope = SlopeType.SlopeDownLeft;
                        if (deeperRight || deeperLeft)
                            WorldGen.TileFrame(x + i - radius, beds[i], resetFrame: true, noBreak: true);
                    }

                    if (kind != 1 && radius >= 8 && WorldGen.genRand.Next(4) == 0)
                    {
                        int peak = lip + 1;
                        int baseY = lip + depth;
                        float h = System.Math.Max(1, baseY - peak);
                        for (int y = baseY; y >= peak; y--)
                        {
                            float t = (y - peak) / h;
                            float profile = (float)System.Math.Sqrt(
                                System.Math.Max(0f, 1f - (1f - t) * (1f - t)));
                            int halfW = System.Math.Min(radius - 3,
                                (int)System.Math.Round((radius - 4) * profile));
                            if (halfW < 1) continue;
                            for (int dx = -halfW; dx <= halfW; dx++)
                            {
                                Tile tile = Main.tile[x + dx, y];
                                if (!CanCarveTerrain(tile)) continue;
                                SetBlock(x + dx, y, TileID.Ash);
                            }
                        }
                    }

                    pools++;
                    if (covered) covers++;
                }

                ravines += AshwoodRelief.FloodRavines(segments, left, floors);
                grottoes += AshwoodRelief.CarveGrottoes(left, right, floors, CanCarveTerrain);
                pillars += AshwoodRelief.RaisePillars(left, right, floors, ceilings);

                for (int x = left + 6; x < right - 6; x += WorldGen.genRand.Next(3, 8))
                {
                    int floor = floors[x - left];
                    if (!DryAshFloor(x, floor)) continue;
                    bool bed = true;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Tile ground = Main.tile[x + dx, floor];
                        if (!ground.HasTile || (ground.TileType != TileID.Ash
                            && ground.TileType != TileID.AshGrass)) bed = false;
                    }
                    if (!bed) continue;
                    for (int dx = -1; dx <= 1; dx++)
                        SetBlock(x + dx, floor, TileID.AshGrass);
                    if (WorldGen.TryGrowingTreeByType(TileID.TreeAsh, x, floor))
                        trees++;
                }

                int poleIndex = 0;
                for (int x = left + 5; x < right - 5 && poles.Count > 0;
                    x += WorldGen.genRand.Next(4, 9))
                {
                    ushort type = poles[poleIndex++ % poles.Count];
                    var data = Terraria.ObjectData.TileObjectData.GetTileData(type, 0);
                    int floor = floors[x - left];
                    int objectTop = floor - (data?.Height ?? WorldGen.genRand.Next(4, 8));
                    if (data != null && data.AnchorTop.tileCount > 0)
                    {
                        int ceiling = floor - 1;
                        while (ceiling > top && !SolidSupport(x, ceiling)) ceiling--;
                        objectTop = ceiling + 1;
                    }
                    if (TryPlacePole(x, objectTop, type, data,
                        data?.Height ?? floor - objectTop))
                    {
                        poleCount++;
                        poleCounts[type]++;
                    }
                }

                for (int x = left + 4; x < right - 4; x++)
                {
                    if (WorldGen.genRand.Next(3) != 0) continue;
                    int ceiling = CeilingAt(x);
                    Tile attach = Main.tile[x, ceiling];
                    if (!attach.HasTile || (attach.TileType != TileID.Ash
                        && attach.TileType != TileID.AshGrass)) continue;
                    if (Main.tile[x, ceiling + 1].HasTile) continue;
                    int length = WorldGen.genRand.Next(6, 27);
                    int placed = 0;
                    for (int y = ceiling + 1; y < Main.maxTilesY - 10 && placed < length; y++)
                    {
                        Tile tile = Main.tile[x, y];
                        if (tile.HasTile || tile.LiquidAmount > 0) break;
                        SetBlock(x, y, TileID.AshVines);
                        placed++;
                    }
                    if (placed == 0) continue;
                    SetBlock(x, ceiling, TileID.AshGrass);
                    for (int y = ceiling; y <= ceiling + placed; y++)
                        WorldGen.TileFrame(x, y, resetFrame: true, noBreak: true);
                    vines++;
                }

                for (int x = left + 6; x < right - 6; x += WorldGen.genRand.Next(16, 30))
                {
                    if (WorldGen.genRand.Next(2) != 0) continue;
                    int ceiling = CeilingAt(x);
                    if (!SolidSupport(x, ceiling)) continue;
                    int bottom = -1;
                    bool blocked = false;
                    for (int y = ceiling + 1; y < Main.maxTilesY - 10; y++)
                    {
                        Tile tile = Main.tile[x, y];
                        if (!tile.HasTile) continue;
                        if (SolidSupport(x, y)) bottom = y;
                        else blocked = true;
                        break;
                    }
                    if (blocked || bottom < 0 || bottom - ceiling < 6) continue;
                    for (int y = ceiling + 1; y < bottom; y++)
                    {
                        Tile tile = Main.tile[x, y];
                        tile.HasTile = true;
                        tile.TileType = TileID.Chain;
                        tile.TileColor = 0;
                        tile.IsHalfBlock = false;
                        tile.Slope = SlopeType.Solid;
                        tile.IsActuated = false;
                        tile.TileFrameX = 0;
                        tile.TileFrameY = 0;
                    }
                    for (int y = ceiling + 1; y < bottom; y++)
                        WorldGen.TileFrame(x, y, resetFrame: true, noBreak: true);
                    chains++;
                }

                clusters += PlaceFloatingVineClusters(left, right, top, floors, seed);
                DecorateCaverns(left, right, top, floors, seed);
                columns += PlaceBrickColumns(left, right, top, floors, seed);
                AshwoodRelief.SmoothSurface(left, right, floors, ceilings);
                int grassSurfaces = CoverAshwoodSurfaces(left, right, top, Main.maxTilesY - 10);
                mod.Logger.Info($"Ashwood: ash-grass surfaces covered={grassSurfaces}");
            }
            mod.Logger.Info($"Ashwood: rebuilt terrain; pools={pools}, covered={covers}, "
                + $"ashwood trees={trees}, pole placements={poleCount}, pole types={poles.Count}, "
                + $"vines={vines}, chains={chains}, columns={columns}, floating clusters={clusters}, "
                + $"ravines={ravines}, grottoes={grottoes}, pillars={pillars}");
            foreach (ushort type in poles)
                mod.Logger.Info($"Ashwood: {TileLoader.GetTile(type).Name} placed={poleCounts[type]}");
            return anchors;
        }

        private static int ceilingLeft;
        private static int[] ceilingProfile;

        private static int CeilingAt(int x)
        {
            return ceilingProfile[x - ceilingLeft];
        }

        private static bool SolidSupport(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 2)) return false;
            Tile tile = Main.tile[x, y];
            return tile.HasTile && !tile.IsActuated && Main.tileSolid[tile.TileType]
                && !Main.tileSolidTop[tile.TileType] && !tile.IsHalfBlock
                && tile.Slope == SlopeType.Solid;
        }

        private static bool PoleAnchor(int x, int y, Terraria.DataStructures.AnchorData anchor,
            bool horizontal, Terraria.ObjectData.TileObjectData data)
        {
            for (int i = 0; i < anchor.tileCount; i++)
            {
                int ax = x + (horizontal ? anchor.checkStart + i : 0);
                int ay = y + (horizontal ? 0 : anchor.checkStart + i);
                if (!SolidSupport(ax, ay) || !data.isValidTileAnchor(Main.tile[ax, ay].TileType))
                    return false;
            }
            return true;
        }

        private static bool TryPlacePole(int left, int top, ushort type,
            Terraria.ObjectData.TileObjectData data, int simpleHeight)
        {
            int width = data?.Width ?? 1, height = data?.Height ?? simpleHeight;
            if (width < 1 || height < 1 || !WorldGen.InWorld(left, top, 2)
                || !WorldGen.InWorld(left + width, top + height, 2)) return false;
            for (int dx = 0; dx < width; dx++)
                for (int dy = 0; dy < height; dy++)
                    if (Main.tile[left + dx, top + dy].HasTile
                        || Main.tile[left + dx, top + dy].LiquidAmount > 0) return false;
            if (data == null)
            {
                if (!SolidSupport(left, top + height)) return false;
            }
            else
            {
                if (!PoleAnchor(left, top - 1, data.AnchorTop, true, data)
                    || !PoleAnchor(left, top + height, data.AnchorBottom, true, data)
                    || !PoleAnchor(left - 1, top, data.AnchorLeft, false, data)
                    || !PoleAnchor(left + width, top, data.AnchorRight, false, data)) return false;
                if (data.AnchorTop.tileCount + data.AnchorBottom.tileCount
                    + data.AnchorLeft.tileCount + data.AnchorRight.tileCount == 0
                    && !SolidSupport(left, top + height)) return false;
                if (data.AnchorWall)
                    for (int dx = 0; dx < width; dx++)
                        for (int dy = 0; dy < height; dy++)
                            if (!data.isValidWallAnchor(Main.tile[left + dx, top + dy].WallType))
                                return false;
                if (WorldGen.PlaceObject(left + data.Origin.X, top + data.Origin.Y,
                    type, mute: true)) return true;
            }
            int frameY = 0;
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    Tile tile = Main.tile[left + dx, top + dy];
                    tile.HasTile = true;
                    tile.TileType = type;
                    tile.TileColor = 0;
                    tile.IsHalfBlock = false;
                    tile.Slope = SlopeType.Solid;
                    tile.IsActuated = false;
                    tile.TileFrameX = (short)(data == null ? 0
                        : dx * (data.CoordinateWidth + data.CoordinatePadding));
                    tile.TileFrameY = (short)(data == null ? 0 : frameY);
                }
                if (data != null)
                    frameY += data.CoordinateHeights[dy] + data.CoordinatePadding;
            }
            return true;
        }

        private static int VegetationKind(Tile tile)
        {
            if (!tile.HasTile || tile.TileType >= TileID.Count) return 0;
            ushort type = tile.TileType;
            if (TileID.Sets.IsATreeTrunk[type] || type == TileID.MushroomTrees
                || type == TileID.AshWood) return 1;
            if (TileID.Sets.IsVine[type] || type == TileID.WaterDrip
                || type == TileID.LavaDrip || type == TileID.HoneyDrip
                || type == TileID.SandDrip) return 2;
            if (TileID.Sets.Grass[type] || type == TileID.AshGrass) return 3;
            if (type == TileID.Stalactite) return 5;
            if (Main.tileCut[type] || TileID.Sets.TreeSapling[type]
                || type == TileID.SmallPiles || type == TileID.LargePiles
                || type == TileID.LargePiles2 || type == TileID.PlantDetritus) return 4;
            return 0;
        }

        private static void RemoveUnsupportedVegetation(int side)
        {
            int removed = 0, clusters = 0, changed;
            int edge = Main.maxTilesX / 6;
            do
            {
                changed = 0;
                var visited = new HashSet<Point16>();
                for (int x = side == 0 ? 1 : Main.maxTilesX - edge;
                    x < (side == 0 ? edge : Main.maxTilesX - 1); x++)
                for (int y = Main.UnderworldLayer; y < Main.maxTilesY - 1; y++)
                {
                    int kind = VegetationKind(Main.tile[x, y]);
                    Point16 first = new Point16(x, y);
                    if (kind == 0 || !visited.Add(first)) continue;
                    var queue = new Queue<Point16>();
                    var cells = new List<Point16>();
                    queue.Enqueue(first);
                    bool supported = false;
                    while (queue.Count > 0)
                    {
                        Point16 p = queue.Dequeue();
                        cells.Add(p);
                        for (int direction = 0; direction < 4; direction++)
                        {
                            int nx = p.X + (direction == 0 ? -1 : direction == 1 ? 1 : 0);
                            int ny = p.Y + (direction == 2 ? -1 : direction == 3 ? 1 : 0);
                            if (!WorldGen.InWorld(nx, ny, 1)) { supported = true; continue; }
                            Tile neighbor = Main.tile[nx, ny];
                            if (VegetationKind(neighbor) == kind)
                            {
                                Point16 next = new Point16(nx, ny);
                                if (visited.Add(next)) queue.Enqueue(next);
                            }
                            else if (neighbor.HasTile && !neighbor.IsActuated
                                && Main.tileSolid[neighbor.TileType]
                                && !Main.tileSolidTop[neighbor.TileType]
                                && (kind == 3 || direction == (kind == 2 ? 2 : 3)
                                    || (kind == 5 && direction == 2)))
                                supported = true;
                        }
                    }
                    if (supported) continue;
                    clusters++;
                    foreach (Point16 p in cells)
                        if (AshwoodWorldSystem.IsInAshwoodRegion(p.X, p.Y))
                        {
                            Tile tile = Main.tile[p.X, p.Y];
                            tile.HasTile = false;
                            tile.TileColor = 0;
                            tile.LiquidAmount = 0;
                            changed++;
                        }
                }
                removed += changed;
            } while (changed > 0);
            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: removed {removed} unsupported vegetation/debris tiles in {clusters} clusters");
        }

        private static void RemoveVanillaAshVegetation(int chosenSide)
        {
            int edge = Main.maxTilesX / 6;
            int left = chosenSide == 0 ? Main.maxTilesX - edge : 1;
            int right = chosenSide == 0 ? Main.maxTilesX - 2 : edge - 1;
            int top = Main.UnderworldLayer;
            int bottom = Main.maxTilesY - 1;

            int trees = 0, grass = 0, vines = 0;
            var visitedTrees = new HashSet<Point16>();
            var queue = new Queue<Point16>();

            for (int x = left; x <= right; x++)
                for (int y = top; y < bottom; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (!tile.HasTile) continue;

                    if (tile.TileType == TileID.AshVines)
                    {
                        tile.HasTile = false;
                        tile.TileColor = 0;
                        if (WorldGen.InWorld(x, y - 1, 1))
                            WorldGen.TileFrame(x, y - 1, resetFrame: true, noBreak: true);
                        vines++;
                    }
                    else if (tile.TileType == TileID.AshGrass)
                    {
                        tile.TileType = TileID.Ash;
                        tile.TileColor = 0;
                        WorldGen.TileFrame(x, y, resetFrame: true, noBreak: true);
                        grass++;
                    }
                    else if (tile.TileType == TileID.TreeAsh
                        && visitedTrees.Add(new Point16(x, y)))
                    {
                        queue.Enqueue(new Point16(x, y));
                        while (queue.Count > 0)
                        {
                            Point16 p = queue.Dequeue();
                            Tile current = Main.tile[p.X, p.Y];
                            if (!current.HasTile || current.TileType != TileID.TreeAsh) continue;
                            current.HasTile = false;
                            current.TileColor = 0;
                            for (int direction = 0; direction < 4; direction++)
                            {
                                int nx = p.X + (direction == 0 ? -1 : direction == 1 ? 1 : 0);
                                int ny = p.Y + (direction == 2 ? -1 : direction == 3 ? 1 : 0);
                                if (!WorldGen.InWorld(nx, ny, 1)) continue;
                                Tile neighbor = Main.tile[nx, ny];
                                if (neighbor.HasTile && neighbor.TileType == TileID.TreeAsh
                                    && visitedTrees.Add(new Point16(nx, ny)))
                                    queue.Enqueue(new Point16(nx, ny));
                            }
                        }
                        trees++;
                    }
                }

            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: removed vanilla ash vegetation on the opposite edge; "
                + $"trees={trees}, grass={grass}, vines={vines}");
        }

        private static bool DryAshFloor(int x, int y)
        {
            Tile floor = Main.tile[x, y], air = Main.tile[x, y - 1];
            return floor.HasTile && (floor.TileType == TileID.Ash || floor.TileType == TileID.AshGrass)
                && !air.HasTile && air.LiquidAmount == 0;
        }

        private static bool TryPlaceObject(int x, int y, ushort type, int style)
        {
            if (!WorldGen.InWorld(x, y, 3)) return false;
            WorldGen.PlaceObject(x, y, type, mute: true, style: style);
            return Main.tile[x, y].HasTile && Main.tile[x, y].TileType == type;
        }

        private static bool LavaInColumn(int x, int y1, int y2)
        {
            for (int y = y1; y <= y2 && y < Main.maxTilesY - 1; y++)
                if (Main.tile[x, y].LiquidAmount > 0 && Main.tile[x, y].LiquidType == LiquidID.Lava)
                    return true;
            return false;
        }

        private static void DecorateCaverns(int left, int right, int top, int[] floors, int seed)
        {
            int chandeliers = 0, braziers = 0, campfires = 0, drips = 0, fires = 0;
            for (int x = left + 6; x < right - 6; x++)
            {
                int ceiling = CeilingAt(x);
                if (!SolidSupport(x, ceiling)) continue;
                int floor = floors[x - left];

                if (WorldGen.genRand.Next(10) == 0
                    && LavaInColumn(x, ceiling + 1, Main.maxTilesY - 20)
                    && TryPlaceObject(x, ceiling + 1, TileID.LavaDrip, 0)) drips++;

                if (WorldGen.genRand.Next(16) == 0)
                {
                    bool placed = false;
                    if (WorldGen.genRand.Next(3) == 0 && SolidSupport(x + 1, ceiling))
                    {
                        bool room = true;
                        for (int dx = 0; dx < 2 && room; dx++)
                            for (int dy = 1; dy <= 3; dy++)
                                if (Main.tile[x + dx, ceiling + dy].HasTile
                                    || Main.tile[x + dx, ceiling + dy].LiquidAmount > 0) room = false;
                        if (room && TryPlaceObject(x, ceiling + 1, TileID.BrazierSuspended, 0))
                        {
                            braziers++;
                            placed = true;
                        }
                    }
                    if (!placed)
                    {
                        bool room = true;
                        for (int dx = -1; dx <= 1 && room; dx++)
                            for (int dy = 1; dy <= 3; dy++)
                                if (Main.tile[x + dx, ceiling + dy].HasTile
                                    || Main.tile[x + dx, ceiling + dy].LiquidAmount > 0) room = false;
                        if (room && WorldGen.InWorld(x - 1, ceiling + 1, 2)
                            && TryPlaceObject(x, ceiling + 1, TileID.Chandeliers, 48))
                            chandeliers++;
                    }
                }

                if (WorldGen.genRand.Next(40) == 0 && DryAshFloor(x, floor)
                    && !Main.tile[x, floor - 1].HasTile)
                {
                    Tile fire = Main.tile[x, floor - 1];
                    fire.HasTile = true;
                    fire.TileType = TileID.LivingFire;
                    fire.TileColor = 0;
                    fire.IsHalfBlock = false;
                    fire.Slope = SlopeType.Solid;
                    fire.TileFrameX = 0;
                    fire.TileFrameY = 0;
                    WorldGen.TileFrame(x, floor - 1, resetFrame: true, noBreak: true);
                    fires++;
                }

                if (WorldGen.genRand.Next(50) == 0)
                {
                    bool room = SolidSupport(x, floor) && SolidSupport(x + 1, floor)
                        && SolidSupport(x + 2, floor);
                    for (int dx = 0; dx < 3 && room; dx++)
                        for (int dy = 1; dy <= 2; dy++)
                            if (Main.tile[x + dx, floor - dy].HasTile
                                || Main.tile[x + dx, floor - dy].LiquidAmount > 0) room = false;
                    if (room && TryPlaceObject(x, floor - 2, TileID.Campfire, 0)) campfires++;
                }
            }
            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: dressing; chandeliers={chandeliers}, braziers={braziers}, campfires={campfires}, "
                + $"lava drips={drips}, living fire={fires}");
        }

        private const int ColumnsPerBiome = 5;

        private static int PlaceBrickColumns(int left, int right, int top, int[] floors, int seed)
        {
            int placed = 0;
            int[] used = new int[ColumnsPerBiome];
            for (int attempt = 0; attempt < ColumnsPerBiome * 16 && placed < ColumnsPerBiome; attempt++)
            {
                int x = WorldGen.genRand.Next(left + 20, right - 20);
                int floor = floors[x - left];
                int ceiling = CeilingAt(x);
                int top0 = ceiling + 1;
                int bottom0 = floor - 1;
                if (bottom0 - top0 < 12) continue;
                bool clash = false;
                for (int i = 0; i < placed; i++)
                    if (System.Math.Abs(used[i] - x) < 24) clash = true;
                if (clash) continue;

                ushort wall = WorldGen.genRand.NextBool()
                    ? WallID.HellstoneBrick : WallID.ObsidianBrick;

                for (int y = top0; y <= bottom0; y++)
                {
                    int distTop = y - top0, distBot = bottom0 - y;
                    int half = (distTop < 2 || distBot < 2) ? 2 : 1;
                    for (int dx = -half; dx <= half; dx++)
                    {
                        int cx = x + dx;
                        if (!WorldGen.InWorld(cx, y, 1)) continue;
                        Tile tile = Main.tile[cx, y];
                        if (tile.HasTile || tile.WallType != 0) continue;
                        tile.WallType = wall;
                    }
                }
                for (int y = top0 - 1; y <= bottom0 + 1; y++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int cx = x + dx;
                        if (WorldGen.InWorld(cx, y, 1))
                            WorldGen.SquareWallFrame(cx, y, resetFrame: true);
                    }
                used[placed] = x;
                placed++;
            }
            if (placed > 0)
                ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                    $"Ashwood: brick columns placed={placed}");
            return placed;
        }

        private static int PlaceFloatingVineClusters(int left, int right, int top, int[] floors, int seed)
        {
            int placed = 0;
            int target = WorldGen.genRand.Next(7, 11);
            for (int attempt = 0; attempt < target * 80 && placed < target; attempt++)
            {
                int x = WorldGen.genRand.Next(left + 14, right - 14);
                int floor = floors[x - left];
                int ceiling = CeilingAt(x);
                int lo = ceiling + 10;
                int hi = floor - 12;
                if (hi - lo < 3) continue;
                int y = WorldGen.genRand.Next(lo, hi);

                int count = WorldGen.genRand.Next(3, 6);
                var cells = new List<Point> { new Point(x, y) };
                var seen = new HashSet<Point> { new Point(x, y) };
                int guard = 0;
                while (cells.Count < count && guard++ < 300)
                {
                    Point baseCell = cells[WorldGen.genRand.Next(cells.Count)];
                    int dir = WorldGen.genRand.Next(4);
                    int nx = baseCell.X + (dir == 0 ? -1 : dir == 1 ? 1 : 0);
                    int ny = baseCell.Y + (dir == 2 ? -1 : dir == 3 ? 1 : 0);
                    if (System.Math.Abs(nx - x) > 4 || System.Math.Abs(ny - y) > 3) continue;
                    var next = new Point(nx, ny);
                    if (seen.Add(next)) cells.Add(next);
                }

                bool ok = true;
                foreach (Point c in cells)
                {
                    for (int dx = -1; dx <= 1 && ok; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (!IsFreeAir(c.X + dx, c.Y + dy)) { ok = false; break; }
                    if (!ok) break;
                }
                if (!ok) continue;

                var roots = new List<Point>();
                foreach (Point c in cells)
                {
                    bool coveredBelow = false;
                    foreach (Point o in cells)
                        if (o.X == c.X && o.Y == c.Y + 1) { coveredBelow = true; break; }
                    if (!coveredBelow) roots.Add(c);
                }
                if (roots.Count == 0) continue;

                foreach (Point c in cells)
                {
                    bool root = false;
                    foreach (Point r in roots) if (r == c) { root = true; break; }
                    SetBlock(c.X, c.Y, root ? TileID.AshGrass : TileID.Ash);
                }
                foreach (Point r in roots)
                {
                    int length = WorldGen.genRand.Next(2, 9);
                    for (int dy = 1; dy <= length; dy++)
                    {
                        if (!IsFreeAir(r.X, r.Y + dy)) break;
                        SetBlock(r.X, r.Y + dy, TileID.AshVines);
                        WorldGen.TileFrame(r.X, r.Y + dy, resetFrame: true, noBreak: true);
                    }
                }
                foreach (Point c in cells)
                    WorldGen.TileFrame(c.X, c.Y, resetFrame: true, noBreak: true);
                placed++;
            }
            return placed;
        }

        private static bool IsFreeAir(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 2)) return false;
            Tile tile = Main.tile[x, y];
            return !tile.HasTile && tile.LiquidAmount == 0;
        }

        private static void PlaceAshWalls(List<Rectangle> crater, int chosenSide)
        {
            int top = Main.UnderworldLayer;
            int edge = Main.maxTilesX / 6;
            int yEnd = Main.maxTilesY - 1;
            int placed = 0;
            {
                int side = chosenSide;
                int left = side == 0 ? 12 : Main.maxTilesX - edge;
                int right = side == 0 ? edge - 1 : Main.maxTilesX - 13;
                int width = right - left + 1;
                int height = yEnd - top;
                bool[,] wall = new bool[width, height];

                for (int x = left; x <= right; x++)
                    for (int y = top; y < yEnd; y++)
                    {
                        if (SimpleInAny(crater, x, y)) continue;
                        Tile tile = Main.tile[x, y];
                        if (tile.HasTile || tile.WallType != 0) continue;
                        if (HasSolidNeighbour(x, y)
                            && ColumnNoise(x / 18f, y / 14f, 983) > 0.54f)
                            wall[x - left, y - top] = true;
                    }

                for (int step = 0; step < 1; step++)
                {
                    bool[,] grow = (bool[,])wall.Clone();
                    for (int x = left; x <= right; x++)
                        for (int y = top; y < yEnd; y++)
                        {
                            if (SimpleInAny(crater, x, y)) continue;
                            if (wall[x - left, y - top]) continue;
                            Tile tile = Main.tile[x, y];
                            if (tile.HasTile || tile.WallType != 0) continue;
                            if (!TouchesWall(wall, x - left, y - top, width, height)) continue;
                            if (ColumnNoise(x / 24f, y / 16f, 991 + step * 7)
                                > 0.78f)
                                grow[x - left, y - top] = true;
                        }
                    wall = grow;
                }

                for (int x = left; x <= right; x++)
                    for (int y = top; y < yEnd; y++)
                    {
                        if (SimpleInAny(crater, x, y)) continue;
                        if (!wall[x - left, y - top]) continue;
                        Tile tile = Main.tile[x, y];
                        if (tile.HasTile || tile.WallType != 0) continue;
                        tile.WallType = WallID.AshWood;
                        placed++;
                    }
            }
            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: ash-wall shell placed={placed}");
        }

        private static bool HasSolidNeighbour(int x, int y)
        {
            return SolidAt(x - 1, y) || SolidAt(x + 1, y)
                || SolidAt(x, y - 1) || SolidAt(x, y + 1);
        }

        private static bool SolidAt(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 1)) return false;
            Tile tile = Main.tile[x, y];
            return tile.HasTile && Main.tileSolid[tile.TileType] && !tile.IsActuated;
        }

        private static bool TouchesWall(bool[,] wall, int x, int y, int w, int h)
        {
            if (x > 0 && wall[x - 1, y]) return true;
            if (x < w - 1 && wall[x + 1, y]) return true;
            if (y > 0 && wall[x, y - 1]) return true;
            if (y < h - 1 && wall[x, y + 1]) return true;
            return false;
        }

        private static bool SimpleInAny(List<Rectangle> rects, int x, int y)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                Rectangle r = rects[i];
                if (x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom) return true;
            }
            return false;
        }

        private static bool CanEditTerrain(Tile tile)
        {
            return !tile.HasTile || CanReplaceColumnTile(tile);
        }

        private static bool IsOreType(ushort type)
        {
            return type == TileID.Hellstone || TileID.Sets.Ore[type];
        }

        private static bool IsCarvableOre(Tile tile)
        {
            return tile.HasTile && IsOreType(tile.TileType)
                && !Main.tileFrameImportant[tile.TileType]
                && !TileID.Sets.BasicChest[tile.TileType] && !Main.tileContainer[tile.TileType];
        }

        private static bool CanCarveTerrain(Tile tile)
        {
            if (!tile.HasTile)
                return true;
            if (!CanEditTerrain(tile) && !IsCarvableOre(tile))
            {
                ushort type = tile.TileType;
                if (type >= TileID.Count)
                    return false;
                if (TileID.Sets.BasicChest[type] || Main.tileContainer[type]
                    || type == TileID.BlueDungeonBrick || type == TileID.GreenDungeonBrick
                    || type == TileID.PinkDungeonBrick || type == TileID.LihzahrdBrick)
                    return false;
                if (Main.tileFrameImportant[type] && Main.tileSolid[type])
                    return false;
                return true;
            }
            return true;
        }

        private static bool CanForceCarveDescent(Tile tile)
        {
            if (!tile.HasTile)
                return true;
            ushort type = tile.TileType;
            return type < TileID.Count && Main.tileSolid[type]
                && !Main.tileFrameImportant[type]
                && !TileID.Sets.BasicChest[type] && !Main.tileContainer[type];
        }

        private static void RemoveUnsupportedOre(int side)
        {
            var visited = new HashSet<Point16>();
            var queue = new Queue<Point16>();
            var cluster = new List<Point16>();
            int removed = 0, clusters = 0;
            int edge = Main.maxTilesX / 6;
            {
                int left = side == 0 ? 1 : Main.maxTilesX - edge;
                int right = side == 0 ? edge - 1 : Main.maxTilesX - 2;
                for (int x = left; x <= right; x++)
                    for (int y = Main.UnderworldLayer; y < Main.maxTilesY - 1; y++)
                    {
                        Point16 start = new Point16(x, y);
                        if (!IsCarvableOre(Main.tile[x, y]) || !visited.Add(start))
                            continue;
                        cluster.Clear();
                        queue.Enqueue(start);
                        bool supported = false;
                        while (queue.Count > 0)
                        {
                            Point16 point = queue.Dequeue();
                            cluster.Add(point);
                            for (int direction = 0; direction < 4; direction++)
                            {
                                int nx = point.X + (direction == 0 ? -1 : direction == 1 ? 1 : 0);
                                int ny = point.Y + (direction == 2 ? -1 : direction == 3 ? 1 : 0);
                                if (!WorldGen.InWorld(nx, ny, 1))
                                {
                                    supported = true;
                                    continue;
                                }
                                Tile neighbor = Main.tile[nx, ny];
                                if (IsCarvableOre(neighbor))
                                {
                                    Point16 next = new Point16(nx, ny);
                                    if (visited.Add(next)) queue.Enqueue(next);
                                }
                                else if (neighbor.HasTile && Main.tileSolid[neighbor.TileType]
                                    && !IsOreType(neighbor.TileType))
                                    supported = true;
                            }
                        }
                        if (supported) continue;
                        clusters++;
                        foreach (Point16 point in cluster)
                            if (AshwoodWorldSystem.IsInAshwoodRegion(point.X, point.Y))
                            {
                                Tile tile = Main.tile[point.X, point.Y];
                                tile.HasTile = false;
                                tile.TileColor = 0;
                                tile.IsHalfBlock = false;
                                tile.Slope = SlopeType.Solid;
                                removed++;
                            }
                    }
            }
            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: removed {removed} unsupported ore tiles in {clusters} clusters");
        }

        private const float HellstoneDepthFraction = 0.70f;

        private static void RelocateAshwoodHellstone(List<Rectangle> crater, int chosenSide)
        {
            int top = Main.UnderworldLayer;
            int bottom = Main.maxTilesY - 1;
            int edge = Main.maxTilesX / 6;
            int left = chosenSide == 0 ? 1 : Main.maxTilesX - edge;
            int right = chosenSide == 0 ? edge - 1 : Main.maxTilesX - 2;
            int cutoffY = top + (int)((bottom - top) * HellstoneDepthFraction);

            int removed = 0, veins = 0;

            for (int x = left; x <= right; x++)
            {
                for (int y = top; y < cutoffY; y++)
                {
                    if (SimpleInAny(crater, x, y))
                        continue;
                    Tile tile = Main.tile[x, y];
                    if (!tile.HasTile || tile.TileType != TileID.Hellstone)
                        continue;
                    tile.TileType = TileID.Ash;
                    tile.TileColor = 0;
                    WorldGen.TileFrame(x, y, resetFrame: true, noBreak: true);
                    removed++;
                }
            }

            int targetVeins = System.Math.Max(12, (right - left) / 12);
            for (int attempt = 0; attempt < targetVeins * 12 && veins < targetVeins; attempt++)
            {
                int x = WorldGen.genRand.Next(left + 6, right - 6);
                int y = WorldGen.genRand.Next(cutoffY + 2, bottom - 4);
                if (SimpleInAny(crater, x, y))
                    continue;
                Tile seed = Main.tile[x, y];
                if (!seed.HasTile || seed.TileType != TileID.Ash)
                    continue;

                int size = WorldGen.genRand.Next(4, 12);
                var cells = new List<Point> { new Point(x, y) };
                var seen = new HashSet<Point> { new Point(x, y) };
                int guard = 0;
                while (cells.Count < size && guard++ < 200)
                {
                    Point c = cells[WorldGen.genRand.Next(cells.Count)];
                    int dir = WorldGen.genRand.Next(4);
                    int nx = c.X + (dir == 0 ? -1 : dir == 1 ? 1 : 0);
                    int ny = c.Y + (dir == 2 ? -1 : dir == 3 ? 1 : 0);
                    if (nx < left || nx > right || ny <= cutoffY || ny >= bottom)
                        continue;
                    if (SimpleInAny(crater, nx, ny))
                        continue;
                    Tile neighbor = Main.tile[nx, ny];
                    if (!neighbor.HasTile || neighbor.TileType != TileID.Ash)
                        continue;
                    var next = new Point(nx, ny);
                    if (seen.Add(next))
                        cells.Add(next);
                }
                if (cells.Count < 3)
                    continue;

                foreach (Point c in cells)
                {
                    Tile t = Main.tile[c.X, c.Y];
                    t.TileType = TileID.Hellstone;
                    t.TileColor = 0;
                }
                foreach (Point c in cells)
                    WorldGen.TileFrame(c.X, c.Y, resetFrame: true, noBreak: true);
                veins++;
            }

            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: hellstone limited below y={cutoffY}; removed={removed}, new veins={veins}");
        }

        private const int ObsidianChestStyle = 8;

        private static bool IsObsidianChestTile(Tile tile)
        {
            if (!tile.HasTile)
                return false;
            if (tile.TileType != TileID.Containers2 && tile.TileType != TileID.FakeContainers2)
                return false;
            return tile.TileFrameX / 36 == ObsidianChestStyle;
        }

        private static void RemoveAshwoodObsidianChests(int chosenSide)
        {
            int top = Main.UnderworldLayer;
            int bottom = Main.maxTilesY - 1;
            int edge = Main.maxTilesX / 6;
            int left = chosenSide == 0 ? 1 : Main.maxTilesX - edge;
            int right = chosenSide == 0 ? edge - 1 : Main.maxTilesX - 2;
            int removed = 0;

            for (int x = left; x <= right; x++)
            {
                for (int y = top; y < bottom; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (!IsObsidianChestTile(tile))
                        continue;

                    int offsetX = (tile.TileFrameX % 36) / 18;
                    int offsetY = (tile.TileFrameY % 36) / 18;
                    int leftX = x - offsetX;
                    int topY = y - offsetY;
                    if (!WorldGen.InWorld(leftX, topY, 1)
                        || !WorldGen.InWorld(leftX + 1, topY + 1, 1))
                        continue;
                    if (!AshwoodWorldSystem.IsInAshwoodRegion(leftX, topY))
                        continue;

                    for (int dx = 0; dx < 2; dx++)
                    {
                        for (int dy = 0; dy < 2; dy++)
                        {
                            Tile part = Main.tile[leftX + dx, topY + dy];
                            if (!IsObsidianChestTile(part))
                                continue;
                            part.HasTile = false;
                            part.TileFrameX = 0;
                            part.TileFrameY = 0;
                            part.TileColor = 0;
                            part.IsHalfBlock = false;
                            part.Slope = SlopeType.Solid;
                            WorldGen.TileFrame(leftX + dx, topY + dy, resetFrame: true, noBreak: true);
                        }
                    }

                    for (int i = 0; i < Main.chest.Length; i++)
                    {
                        Chest chest = Main.chest[i];
                        if (chest != null && chest.x == leftX && chest.y == topY)
                        {
                            chest.x = -1;
                            chest.y = -1;
                        }
                    }
                    removed++;
                }
            }

            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: removed {removed} obsidian chests");
        }

        private static void SetBlock(int x, int y, ushort type)
        {
            Tile tile = Main.tile[x, y];
            tile.HasTile = true;
            tile.TileType = type;
            tile.TileColor = 0;
            tile.IsHalfBlock = false;
            tile.Slope = SlopeType.Solid;
            tile.TileFrameX = 0;
            tile.TileFrameY = 0;
            tile.LiquidAmount = 0;
        }


        private sealed class LavaRiver
        {
            public readonly List<Point> Cells = new List<Point>();
            public int MinX = int.MaxValue, MaxX = int.MinValue;
            public int MinY = int.MaxValue, MaxY = int.MinValue;
            public int CenterX => (MinX + MaxX) / 2;
            public int Width => MaxX - MinX + 1;
            public int Area => Cells.Count;
        }

        private struct SavedTile
        {
            public bool HasTile;
            public ushort Type;
            public short FrameX, FrameY;
            public SlopeType Slope;
            public bool HalfBlock, Actuated;
            public byte TileColor;
            public ushort WallType;
            public byte WallColor;
            public byte LiquidAmount;
            public int LiquidType;
        }

        private static SavedTile CaptureTile(Tile tile)
        {
            return new SavedTile
            {
                HasTile = tile.HasTile,
                Type = tile.TileType,
                FrameX = tile.TileFrameX,
                FrameY = tile.TileFrameY,
                Slope = tile.Slope,
                HalfBlock = tile.IsHalfBlock,
                Actuated = tile.IsActuated,
                TileColor = tile.TileColor,
                WallType = tile.WallType,
                WallColor = tile.WallColor,
                LiquidAmount = tile.LiquidAmount,
                LiquidType = tile.LiquidType
            };
        }

        private static void RestoreAirCell(int x, int y, SavedTile saved)
        {
            Tile tile = Main.tile[x, y];
            if (tile.HasTile)
                return;

            if (saved.HasTile)
            {
                tile.HasTile = true;
                tile.TileType = saved.Type;
                tile.TileFrameX = saved.FrameX;
                tile.TileFrameY = saved.FrameY;
                tile.Slope = saved.Slope;
                tile.IsHalfBlock = saved.HalfBlock;
                tile.IsActuated = saved.Actuated;
                tile.TileColor = saved.TileColor;
            }
            if (tile.WallType == 0 && saved.WallType != 0)
            {
                tile.WallType = saved.WallType;
                tile.WallColor = saved.WallColor;
            }
            if (!tile.HasTile && saved.LiquidAmount > 0)
            {
                tile.LiquidAmount = saved.LiquidAmount;
                tile.LiquidType = saved.LiquidType;
            }
        }

        private static List<LavaRiver> FindLavaRivers(int side)
        {
            int edge = Main.maxTilesX / 6;
            int left = side == 0 ? 12 : Main.maxTilesX - edge;
            int right = side == 0 ? edge - 1 : Main.maxTilesX - 13;
            int top = Main.UnderworldLayer;
            int bottom = Main.maxTilesY - 10;
            int width = right - left + 1;
            int height = bottom - top;
            var rivers = new List<LavaRiver>();
            if (width <= 0 || height <= 0)
                return rivers;

            bool[,] visited = new bool[width, height];
            var queue = new Queue<Point>();
            for (int sx = left; sx <= right; sx++)
            {
                for (int sy = top; sy < bottom; sy++)
                {
                    int lx = sx - left;
                    int ly = sy - top;
                    if (visited[lx, ly])
                        continue;
                    Tile start = Main.tile[sx, sy];
                    if (start.HasTile || start.LiquidAmount <= 0 || start.LiquidType != LiquidID.Lava)
                        continue;

                    var river = new LavaRiver();
                    visited[lx, ly] = true;
                    queue.Enqueue(new Point(sx, sy));
                    while (queue.Count > 0)
                    {
                        Point p = queue.Dequeue();
                        river.Cells.Add(p);
                        if (p.X < river.MinX) river.MinX = p.X;
                        if (p.X > river.MaxX) river.MaxX = p.X;
                        if (p.Y < river.MinY) river.MinY = p.Y;
                        if (p.Y > river.MaxY) river.MaxY = p.Y;

                        for (int d = 0; d < 4; d++)
                        {
                            int nx = p.X + (d == 0 ? -1 : d == 1 ? 1 : 0);
                            int ny = p.Y + (d == 2 ? -1 : d == 3 ? 1 : 0);
                            if (nx < left || nx > right || ny < top || ny >= bottom)
                                continue;
                            int nlx = nx - left, nly = ny - top;
                            if (visited[nlx, nly])
                                continue;
                            Tile neighbor = Main.tile[nx, ny];
                            if (neighbor.HasTile || neighbor.LiquidAmount <= 0
                                || neighbor.LiquidType != LiquidID.Lava)
                                continue;
                            visited[nlx, nly] = true;
                            queue.Enqueue(new Point(nx, ny));
                        }
                    }
                    if (river.Area < 50 || river.Width < 12
                        || river.MaxX <= left + 1 || river.MinX >= right - 1
                        || river.MaxY >= Main.maxTilesY - 46)
                        continue;
                    rivers.Add(river);
                }
            }
            return rivers;
        }

        private static void PlaceAshlands(List<LavaRiver> rivers, List<Rectangle> crater, int side)
        {
            if (rivers == null || rivers.Count == 0)
                return;

            Mod mod = ModContent.GetInstance<AshwoodWorldSystem>().Mod;
            string[] paths =
            {
                "Content/Systems/AshwoodBiome/Structures/ashland1",
                "Content/Systems/AshwoodBiome/Structures/ashland2",
                "Content/Systems/AshwoodBiome/Structures/ashland3"
            };
            var avoid = new List<Rectangle>(crater);
            if (crater.Count > 0)
            {
                Rectangle c = crater[0];
                int columnTop = System.Math.Max(0, Main.UnderworldLayer);
                int columnHeight = System.Math.Max(1, c.Top - columnTop);
                avoid.Add(new Rectangle(c.X + c.Width / 2 - 48, columnTop, 96, columnHeight));
            }

            UnifiedRandom rand = WorldGen.genRand;
            var available = new List<LavaRiver>(rivers);
            var placed = new List<Rectangle>();
            int placedCount = 0;

            for (int n = 0; n < paths.Length; n++)
            {
                string path = paths[n];
                Point16 size;
                try
                {
                    size = Generator.GetStructureDimensions(path, mod);
                }
                catch (System.Exception e)
                {
                    mod.Logger.Error($"Ashwood: ashland{n + 1} structure not found: {e.Message}");
                    continue;
                }

                int w = size.X, h = size.Y;
                bool success = false;
                while (available.Count > 0 && !success)
                {
                    int pick = rand.Next(available.Count);
                    LavaRiver river = available[pick];
                    available.RemoveAt(pick);

                    int left = river.CenterX - w / 2;
                    int centerBottom = -1;
                    for (int i = 0; i < river.Cells.Count; i++)
                    {
                        Point p = river.Cells[i];
                        if (p.X == river.CenterX && p.Y > centerBottom)
                            centerBottom = p.Y;
                    }
                    if (centerBottom < 0)
                        centerBottom = river.MaxY;
                    int floorY = centerBottom + 1;
                    int top = floorY - h + 1;

                    if (left < 0 || top < 0
                        || left + w >= Main.maxTilesX || top + h >= Main.maxTilesY)
                        continue;
                    if (!AshwoodWorldSystem.IsInAshwoodRegion(left, top)
                        || !AshwoodWorldSystem.IsInAshwoodRegion(left + w - 1, top + h - 1))
                        continue;
                    Rectangle area = new Rectangle(left, top, w, h);
                    bool blocked = false;
                    for (int i = 0; i < avoid.Count; i++)
                        if (avoid[i].Intersects(area)) { blocked = true; break; }
                    if (blocked)
                        continue;
                    for (int i = 0; i < placed.Count; i++)
                        if (placed[i].Intersects(area)) { blocked = true; break; }
                    if (blocked)
                        continue;

                    Point16 pos = new Point16(left, top);
                    if (!Generator.IsInBounds(path, mod, pos))
                        continue;

                    SavedTile[,] saved = new SavedTile[w, h];
                    for (int dx = 0; dx < w; dx++)
                        for (int dy = 0; dy < h; dy++)
                            saved[dx, dy] = CaptureTile(Main.tile[left + dx, top + dy]);

                    bool wasGenerating = WorldGen.generatingWorld;
                    try
                    {
                        WorldGen.generatingWorld = true;
                        Generator.GenerateStructure(path, pos, mod);
                    }
                    finally
                    {
                        WorldGen.generatingWorld = wasGenerating;
                    }

                    for (int dx = 0; dx < w; dx++)
                        for (int dy = 0; dy < h; dy++)
                            RestoreAirCell(left + dx, top + dy, saved[dx, dy]);

                    placed.Add(area);
                    placedCount++;
                    mod.Logger.Info(
                        $"Ashwood: ashland{n + 1} placed at {left}, {top} "
                        + $"(lava river center x={river.CenterX}, bed y={floorY}, area={river.Area})");
                    success = true;
                }
            }

            if (placedCount < paths.Length)
                mod.Logger.Warn($"Ashwood: placed {placedCount} of {paths.Length} ashland structures, no valid spot found");
        }

        private const string KratirPath = "Content/Systems/AshwoodBiome/Structures/kratir";
        private const int BottomLift = 26;
        private const int KratirCount = 1;
        private const int EdgeMargin = 60;
        private const int PlaceAttempts = 200;

        private static List<Rectangle> PlaceKratir(List<Point16> ashWoodTiles, int side)
        {
            Mod mod = ModContent.GetInstance<AshwoodWorldSystem>().Mod;
            Point16 size;
            try
            {
                size = Generator.GetStructureDimensions(KratirPath, mod);
            }
            catch (System.Exception e)
            {
                mod.Logger.Error("Ashwood: kratir structure not found: " + e.Message);
                return new List<Rectangle>();
            }

            int w = size.X;
            int h = size.Y;

            int underworldHeight = Main.maxTilesY - Main.UnderworldLayer;
            int top = Main.UnderworldLayer - BottomLift + System.Math.Max(0, (underworldHeight - h) / 2);
            if (top + h >= Main.maxTilesY - 5)
                top = Main.maxTilesY - h - 6;
            if (top < 0)
                return new List<Rectangle>();

            UnifiedRandom rand = WorldGen.genRand;
            List<Rectangle> placed = new List<Rectangle>();

            for (int n = 0; n < KratirCount; n++)
            {
                for (int attempt = 0; attempt < PlaceAttempts; attempt++)
                {
                    int centerX;
                    if (ashWoodTiles.Count > 0 && attempt < PlaceAttempts / 2)
                        centerX = ashWoodTiles[rand.Next(ashWoodTiles.Count)].X;
                    else
                    {
                        int edgeWidth = Main.maxTilesX / 6;
                        centerX = side == 0
                            ? rand.Next(0, edgeWidth)
                            : rand.Next(Main.maxTilesX - edgeWidth, Main.maxTilesX);
                    }

                    int left = centerX - w / 2;
                    if (left < EdgeMargin || left + w >= Main.maxTilesX - EdgeMargin)
                        continue;

                    if (!AshwoodWorldSystem.IsInAshwoodRegion(left, top) ||
                        !AshwoodWorldSystem.IsInAshwoodRegion(left + w - 1, top + h - 1))
                        continue;

                    Rectangle area = new Rectangle(left, top, w, h);
                    bool overlaps = false;
                    foreach (Rectangle r in placed)
                    {
                        if (r.Intersects(area))
                        {
                            overlaps = true;
                            break;
                        }
                    }
                    if (overlaps)
                        continue;

                    Point16 pos = new Point16(left, top);
                    if (!Generator.IsInBounds(KratirPath, mod, pos))
                        continue;

                    bool wasGenerating = WorldGen.generatingWorld;
                    try
                    {
                        WorldGen.generatingWorld = true;
                        Generator.GenerateStructure(KratirPath, pos, mod);
                    }
                    finally
                    {
                        WorldGen.generatingWorld = wasGenerating;
                    }
                    placed.Add(area);
                    int craterType = ModContent.TileType<CraterTile>();
                    int craterCenterX = left + w / 2;
                    int craterTopY = top;
                    bool foundCrater = false;
                    for (int dy = 0; dy < h && !foundCrater; dy++)
                    {
                        for (int dx = 0; dx < w; dx++)
                        {
                            Tile tile = Main.tile[left + dx, top + dy];
                            if (tile.HasTile && tile.TileType == craterType
                                && tile.TileFrameX == 0 && tile.TileFrameY == 0)
                            {
                                craterCenterX = left + dx + CraterTile.TileWidth / 2;
                                craterTopY = top + dy;
                                foundCrater = true;
                                break;
                            }
                        }
                    }
                    PlaceAshColumn(craterCenterX, top);
                    mod.Logger.Info($"Ashwood: kratir placed at {left}, {top} "
                        + $"(crater center x={craterCenterX}, crater top y={craterTopY})");
                    break;
                }
            }

            if (placed.Count < KratirCount)
                mod.Logger.Warn($"Ashwood: placed {placed.Count} of {KratirCount} kratir, no valid spot found");
            return placed;
        }

        private static bool ExposedToAirOrPlant(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 1)) return false;
            Tile neighbor = Main.tile[x, y];
            if (!neighbor.HasTile) return neighbor.LiquidAmount == 0;
            ushort type = neighbor.TileType;
            return type < TileID.Count
                && (TileID.Sets.IsVine[type] || Main.tileCut[type]);
        }

        private static int CoverAshwoodSurfaces(int left, int right, int top, int bottom)
        {
            int covered = 0;
            left = System.Math.Max(1, left);
            right = System.Math.Min(Main.maxTilesX - 2, right);
            top = System.Math.Max(1, top);
            bottom = System.Math.Min(Main.maxTilesY - 2, bottom);
            for (int x = left; x <= right; x++)
                for (int y = top; y <= bottom; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (!tile.HasTile || tile.TileType != TileID.Ash) continue;
                    if (!ExposedToAirOrPlant(x, y - 1) && !ExposedToAirOrPlant(x, y + 1))
                        continue;
                    if (!AshwoodWorldSystem.IsInAshwoodRegion(x, y)) continue;
                    tile.TileType = TileID.AshGrass;
                    tile.TileColor = 0;
                    WorldGen.TileFrame(x, y, resetFrame: true, noBreak: true);
                    covered++;
                }
            return covered;
        }

        private static void PlaceAshColumn(int centerX, int craterTop)
        {
            int bottom = System.Math.Min(craterTop - 1, Main.maxTilesY - 2);
            int searchTop = System.Math.Max(10, (int)(Main.worldSurface * 0.35));
            int surface = -1;
            for (int y = searchTop; y <= bottom; y++)
            {
                Tile tile = Main.tile[centerX, y];
                if (tile.HasTile && Main.tileSolid[tile.TileType])
                {
                    surface = y;
                    break;
                }
            }
            if (surface < 0 || surface >= bottom)
                return;

            int height = bottom - surface;
            int seed = WorldGen.genRand.Next(1, int.MaxValue);
            bool[,] solid = new bool[91, height + 7];
            for (int dx = -45; dx <= 45; dx++)
            {
                for (int dy = -3; dy <= height + 3; dy++)
                {
                    int x = centerX + dx;
                    int y = surface + dy;
                    if (WorldGen.InWorld(x, y, 1))
                    {
                        Tile tile = Main.tile[x, y];
                        solid[dx + 45, dy + 3] = tile.HasTile
                            && Main.tileSolid[tile.TileType] && tile.LiquidAmount == 0;
                    }
                }
            }

            for (int y = surface; y <= bottom; y++)
            {
                float t = (bottom - y) / (float)height;
                float halfWidth = 35f - 15f * t;
                float bend = 2f * (float)System.Math.Sin(y * 0.029 + seed % 100);
                float edge = 2.5f * (ColumnNoise(0, y / 9f, seed) - 0.5f);
                for (int x = centerX - 41; x <= centerX + 41; x++)
                {
                    if (!WorldGen.InWorld(x, y, 2)
                        || System.Math.Abs(x - centerX - bend) > halfWidth + edge)
                        continue;

                    Tile tile = Main.tile[x, y];
                    float patches = ColumnNoise(x / 9f, y / 12f, seed + 1);
                    float veins = ColumnNoise((x + y * 0.32f) / 5f, y / 23f, seed + 2);
                    ushort type;
                    if (t < 1f / 3f)
                        type = patches > 0.48f ? TileID.HellstoneBrick : TileID.Ash;
                    else if (t < 2f / 3f)
                        type = veins > 0.68f ? TileID.HellstoneBrick
                            : patches > 0.56f ? TileID.FleshBlock : TileID.Ash;
                    else
                        type = patches > 0.61f ? TileID.AshWood
                            : veins > 0.56f ? TileID.FleshBlock : TileID.Ash;

                    bool lava = t < 0.30f && y <= bottom - 4
                        && System.Math.Abs(x - centerX - bend) < halfWidth - 5f
                        && ColumnNoise(x / 5f, y / 6f, seed + 3) > 0.66f + t * 0.9f;
                    if (lava)
                    {
                        for (int nx = -2; nx <= 2 && lava; nx++)
                            for (int ny = -2; ny <= 2; ny++)
                                if (!solid[x - centerX + nx + 45, y - surface + ny + 3])
                                {
                                    lava = false;
                                    break;
                                }
                    }

                    if (!CanReplaceColumnTile(tile) && !(lava && IsCarvableOre(tile)))
                        continue;

                    tile.TileType = type;
                    tile.TileColor = type == TileID.FleshBlock ? PaintID.OrangePaint : (byte)0;
                    tile.IsHalfBlock = false;
                    tile.Slope = SlopeType.Solid;
                    tile.TileFrameX = 0;
                    tile.TileFrameY = 0;
                    tile.LiquidAmount = 0;
                    if (lava)
                    {
                        tile.HasTile = false;
                        tile.TileColor = 0;
                        tile.LiquidType = LiquidID.Lava;
                        tile.LiquidAmount = 255;
                    }
                }
            }
            CarveDescent(centerX, surface, bottom, seed);
            CoverAshwoodSurfaces(centerX - 45, centerX + 45, surface - 4, bottom);
            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: ash column from y {surface} to {bottom} at x {centerX}");
        }

        private static void CarveDescent(int centerX, int surface, int bottom, int seed)
        {
            int minX = centerX - 30, width = 60;
            int startY = System.Math.Max(10, surface - 8);
            int rows = bottom - startY - 1;
            int count = width * rows;
            float[] distance = new float[count];
            int[] parent = new int[count];
            System.Array.Fill(distance, float.MaxValue);
            System.Array.Fill(parent, -1);
            bool[] allowed = new bool[count];
            var queue = new System.Collections.Generic.PriorityQueue<int, float>();

            int FindRoute(bool allowMasonry)
            {
                for (int row = 0; row < rows; row++)
                    for (int col = 0; col < width; col++)
                    {
                        bool valid = true;
                        for (int dx = 0; dx < 2 && valid; dx++)
                            for (int dy = 0; dy < 3; dy++)
                            {
                                Tile tile = Main.tile[minX + col + dx, startY + row + dy];
                                bool canCarve = CanCarveTerrain(tile)
                                    || (allowMasonry && CanForceCarveDescent(tile));
                                if (!canCarve)
                                {
                                    valid = false;
                                    break;
                                }
                            }
                        allowed[row * width + col] = valid;
                    }

                System.Array.Fill(distance, float.MaxValue);
                System.Array.Fill(parent, -1);
                queue.Clear();
                for (int col = 25; col <= 35; col++)
                    if (allowed[col])
                    {
                        distance[col] = System.Math.Abs(col - 30);
                        queue.Enqueue(col, distance[col]);
                    }
                int found = -1;
                while (queue.TryDequeue(out int current, out float cost))
                {
                    if (cost > distance[current]) continue;
                    int row = current / width, col = current % width;
                    if (row == rows - 1) { found = current; break; }
                    for (int move = 0; move < 3; move++)
                    {
                        int nr = row + (move == 0 ? 1 : 0);
                        int nc = col + (move == 1 ? -1 : move == 2 ? 1 : 0);
                        if (nc < 0 || nc >= width || nr >= rows) continue;
                        int next = nr * width + nc;
                        if (!allowed[next]) continue;
                        float taper = System.Math.Clamp((rows - 1 - nr) / 45f, 0f, 1f);
                        float target = 30f + (10f * (float)System.Math.Sin(nr / 34f)
                            + 3f * (float)System.Math.Sin(nr / 13f)) * taper;
                        float candidate = cost + (move == 0 ? 1f : 1.45f)
                            + System.Math.Abs(nc - target) * 0.16f;
                        if (candidate >= distance[next]) continue;
                        distance[next] = candidate;
                        parent[next] = current;
                        queue.Enqueue(next, candidate);
                    }
                }
                return found;
            }

            int finish = FindRoute(false);
            bool forceCarve = false;
            if (finish < 0)
            {
                forceCarve = true;
                finish = FindRoute(true);
            }
            if (finish < 0)
            {
                ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Warn(
                    "Ashwood: descent blocked by protected tiles; no destructive fallback used");
                return;
            }
            if (forceCarve)
            {
                ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                    "Ashwood: descent rerouted through protected brick layer");
            }
            List<Point> route = new List<Point>();
            for (int i = finish; i >= 0; i = parent[i])
                route.Add(new Point(minX + i % width, startY + i / width));
            route.Reverse();
            int maskLeft = minX - 5, maskTop = startY;
            bool[,] open = new bool[width + 12, bottom - startY + 1];
            foreach (Point point in route)
            {
                int radius = 2 + (int)(2 * ColumnNoise(0, point.Y / 13f, seed + 17));
                for (int x = point.X - radius; x <= point.X + radius + 1; x++)
                    for (int y = point.Y; y <= System.Math.Min(bottom, point.Y + 3); y++)
                        if (CanCarveTerrain(Main.tile[x, y])
                            || (forceCarve && CanForceCarveDescent(Main.tile[x, y])))
                            open[x - maskLeft, y - maskTop] = true;
            }
            for (int dx = 1; dx < open.GetLength(0) - 1; dx++)
                for (int dy = 0; dy < open.GetLength(1); dy++)
                {
                    int x = maskLeft + dx, y = maskTop + dy;
                    Tile tile = Main.tile[x, y];
                    if (open[dx, dy])
                    {
                        tile.HasTile = false;
                        tile.TileColor = 0;
                        tile.LiquidAmount = 0;
                    }
                    else if (y >= surface && (open[dx - 1, dy] || open[dx + 1, dy]
                        || (dy > 0 && open[dx, dy - 1])
                        || (dy + 1 < open.GetLength(1) && open[dx, dy + 1])))
                    {
                        if (CanEditTerrain(tile))
                            SetBlock(x, y, y > Main.UnderworldLayer - 120
                                ? TileID.HellstoneBrick : TileID.Ash);
                    }
                }
            ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
                $"Ashwood: descent route {route[0].X},{route[0].Y} to "
                + $"{route[route.Count - 1].X},{bottom}; {route.Count} anchors");
        }

        private static bool CanReplaceColumnTile(Tile tile)
        {
            if (!tile.HasTile)
                return false;
            ushort type = tile.TileType;
            return type < TileID.Count && Main.tileSolid[type]
                && !Main.tileFrameImportant[type] && !IsOreType(type)
                && !TileID.Sets.BasicChest[type] && !Main.tileContainer[type]
                && type != TileID.BlueDungeonBrick && type != TileID.GreenDungeonBrick
                && type != TileID.PinkDungeonBrick && type != TileID.LihzahrdBrick;
        }

        private static float ColumnNoise(float x, float y, int seed)
        {
            int ix = (int)System.Math.Floor(x);
            int iy = (int)System.Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = MathHelper.Lerp(ColumnHash(ix, iy, seed), ColumnHash(ix + 1, iy, seed), fx);
            float b = MathHelper.Lerp(ColumnHash(ix, iy + 1, seed), ColumnHash(ix + 1, iy + 1, seed), fx);
            return MathHelper.Lerp(a, b, fy);
        }

        private static float ColumnHash(int x, int y, int seed)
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
