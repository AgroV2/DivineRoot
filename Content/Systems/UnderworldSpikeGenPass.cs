using System.Collections.Generic;
using DivineRoot.Content.Systems.AshwoodBiome;
using DivineRoot.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.WorldBuilding;

namespace DivineRoot.Content.Systems
{
	public class UnderworldSpikeGenPass : GenPass
	{
		public UnderworldSpikeGenPass() : base("Underworld Blades and Stalagmites", 1f) { }

		private const int AshwoodGroundGap = 10;
		private const int UnderworldGroundGap = 48;
		private const int AshwoodWallGap = 16;
		private const int UnderworldWallGap = 72;

		private const double AttemptChance = 0.7;

		private const int WallAnchorLength = 2;

		private const int MaxClearCells = 1;

		protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
		{
			progress.Message = "Underworld: ancient blades and stalagmites";

			int top = Main.UnderworldLayer;
			int bottom = Main.maxTilesY - 12;

			ushort[] groundTypes = WeightedPool(
				(ModContent.TileType<SwordTile1>(), 8),
				(ModContent.TileType<SwordTile2>(), 8),
				(ModContent.TileType<SwordTile3>(), 8),
				(ModContent.TileType<SwordTile4>(), 8),
				(ModContent.TileType<StalagmiteTile1>(), 6),
				(ModContent.TileType<StalagmiteTile2>(), 4),
				(ModContent.TileType<StalagmiteTile3>(), 5),
				(ModContent.TileType<StalagmiteTile4>(), 4),
				(ModContent.TileType<StalagmiteTile5>(), 14),
				(ModContent.TileType<StalagmiteTile7>(), 14));

			ushort[] wallTypes = WeightedPool(
				(ModContent.TileType<StalagmiteTile6>(), 1),
				(ModContent.TileType<StalagmiteTile8>(), 1));

			ushort smallGround = (ushort)ModContent.TileType<StalagmiteTile5>();

			ushort[] stalagmitesBySize =
			{
				(ushort)ModContent.TileType<StalagmiteTile2>(),
				(ushort)ModContent.TileType<StalagmiteTile4>(),
				(ushort)ModContent.TileType<StalagmiteTile1>(),
				(ushort)ModContent.TileType<StalagmiteTile3>(),
				(ushort)ModContent.TileType<StalagmiteTile5>(),
				(ushort)ModContent.TileType<StalagmiteTile7>(),
			};

			int lastGroundX = -1000, lastWallX = -1000;
			int placedGround = 0, placedWall = 0;

			for (int x = 24; x < Main.maxTilesX - 24; x++)
			{
				bool ashwood = AshwoodWorldSystem.IsInAshwoodRegion(x, top + 1);

				int groundGap = ashwood ? AshwoodGroundGap : UnderworldGroundGap;
				if (x - lastGroundX >= groundGap && WorldGen.genRand.NextDouble() < AttemptChance)
				{
					if (TryPlaceGroundColumn(x, groundTypes, smallGround, stalagmitesBySize, top, bottom))
					{
						placedGround++;
						lastGroundX = x;
					}
				}

				int wallGap = ashwood ? AshwoodWallGap : UnderworldWallGap;
				if (x - lastWallX >= wallGap && WorldGen.genRand.NextDouble() < AttemptChance)
				{
					if (TryPlaceWallColumn(x, wallTypes, top, bottom))
					{
						placedWall++;
						lastWallX = x;
					}
				}
			}

			ModContent.GetInstance<AshwoodWorldSystem>().Mod.Logger.Info(
				$"Underworld: spikes placed; ground={placedGround}, wall={placedWall}");
		}

		private static bool TryPlaceGroundColumn(int x, ushort[] groundTypes,
			ushort smallGround, ushort[] stalagmitesBySize, int top, int bottom)
		{
			var candidates = new List<int>();
			for (int y = top + 6; y <= bottom; y++)
			{
				if (!WorldGen.InWorld(x, y, 2))
					continue;
				Tile below = Main.tile[x, y];
				Tile above = Main.tile[x, y - 1];
				if (SolidGround(below) && !above.HasTile && above.LiquidAmount == 0)
					candidates.Add(y);
			}
			if (candidates.Count == 0)
				return false;

			for (int attempt = 0; attempt < 6 && candidates.Count > 0; attempt++)
			{
				int index = WorldGen.genRand.Next(candidates.Count);
				int y = candidates[index];
				candidates.RemoveAt(index);

				ushort type = groundTypes[WorldGen.genRand.Next(groundTypes.Length)];
				if (TryPlace(type, x, y))
					return true;

				int stalagmiteIndex = System.Array.IndexOf(stalagmitesBySize, type);
				if (stalagmiteIndex >= 0)
				{
					for (int k = stalagmiteIndex + 1; k < stalagmitesBySize.Length; k++)
						if (TryPlace(stalagmitesBySize[k], x, y))
							return true;
				}
				else if (TryPlace(smallGround, x, y))
				{
					return true;
				}
			}
			return false;
		}

		private static bool TryPlaceWallColumn(int x, ushort[] wallTypes, int top, int bottom)
		{
			ushort type = wallTypes[WorldGen.genRand.Next(wallTypes.Length)];
			TileObjectData data = TileObjectData.GetTileData(type, 0);
			if (data == null)
				return false;
			int height = data.Height;

			var candidates = new List<int>();
			int anchorStart = (height - WallAnchorLength) / 2;
			for (int y = top + 6; y <= bottom - height; y++)
			{
				bool ok = true;
				for (int i = 0; i < WallAnchorLength; i++)
					if (!SolidWall(x, y + anchorStart + i)) { ok = false; break; }
				if (ok)
					candidates.Add(y);
			}
			if (candidates.Count == 0)
				return false;

			for (int attempt = 0; attempt < 6 && candidates.Count > 0; attempt++)
			{
				int index = WorldGen.genRand.Next(candidates.Count);
				int y = candidates[index];
				candidates.RemoveAt(index);

				if (WorldGen.genRand.NextBool())
				{
					if (TryPlaceWall(type, x, y, true))
						return true;
					if (TryPlaceWall(type, x, y, false))
						return true;
				}
				else
				{
					if (TryPlaceWall(type, x, y, false))
						return true;
					if (TryPlaceWall(type, x, y, true))
						return true;
				}
			}
			return false;
		}

		private static bool IsAllowedAnchorTile(ushort type)
		{
			return type == TileID.Ash
				|| type == TileID.AshGrass
				|| type == TileID.Obsidian
				|| type == TileID.HellstoneBrick;
		}

		private static bool SolidGround(Tile tile)
		{
			if (!tile.HasTile || tile.IsActuated)
				return false;
			if (Main.tileFrameImportant[tile.TileType])
				return false;
			return Main.tileSolid[tile.TileType] && IsAllowedAnchorTile(tile.TileType);
		}

		private static bool SolidWall(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 1))
				return false;
			Tile tile = Main.tile[x, y];
			return tile.HasTile && !tile.IsActuated && Main.tileSolid[tile.TileType]
				&& IsAllowedAnchorTile(tile.TileType);
		}

		private static bool TryPlaceWall(ushort type, int wallX, int top, bool leftWall)
		{
			TileObjectData data = TileObjectData.GetTileData(type, 0);
			if (data == null)
				return false;

			int width = data.Width;
			int height = data.Height;
			int left = leftWall ? wallX + 1 : wallX - width;

			if (!WorldGen.InWorld(left, top, 3)
				|| !WorldGen.InWorld(left + width, top + height, 3))
				return false;

			int anchorStart = (height - WallAnchorLength) / 2;
			for (int i = 0; i < WallAnchorLength; i++)
				if (!SolidWall(wallX, top + anchorStart + i))
					return false;

			for (int dx = 0; dx < width; dx++)
				for (int dy = 0; dy < height; dy++)
				{
					Tile cell = Main.tile[left + dx, top + dy];
					if (cell.HasTile || cell.LiquidAmount > 0)
						return false;
				}

			FillFrames(type, data, left, top);
			return true;
		}

		private static bool TryPlace(ushort type, int surfaceX, int surfaceY)
		{
			TileObjectData data = TileObjectData.GetTileData(type, 0);
			if (data == null)
				return false;

			int width = data.Width;
			int height = data.Height;
			int left = surfaceX - data.Origin.X;
			int top = surfaceY - height;

			if (!WorldGen.InWorld(left, top, 3)
				|| !WorldGen.InWorld(left + width, top + height, 3))
				return false;

			bool levels = TileLoader.GetTile(type) is UnderworldSpikeTileBase spike && spike.LevelsGround;

			if (!levels)
			{
				for (int dx = 0; dx < width; dx++)
					for (int dy = 0; dy < height; dy++)
					{
						Tile cell = Main.tile[left + dx, top + dy];
						if (cell.HasTile || cell.LiquidAmount > 0)
							return false;
					}

				if (!HasSolidFooting(left, width, surfaceY))
					return false;
				FlattenSupport(left, width, surfaceY);
			}
			else
			{
				if (!CanClearArea(left, top, width, height))
					return false;
				if (!AllowedSupport(left, width, surfaceY))
					return false;
				if (CountClearCells(left, top, width, height) > MaxClearCells)
					return false;
				ClearFootprint(left, top, width, height);
				LevelSupport(left, width, surfaceY);
			}
			FillFrames(type, data, left, top);
			return true;
		}

		private static bool HasSolidFooting(int left, int width, int surfaceY)
		{
			for (int dx = 0; dx < width - 1; dx++)
			{
				int x = left + dx;
				if (SolidSupport(x, surfaceY) && SolidSupport(x + 1, surfaceY)
					&& SolidSupport(x, surfaceY + 1) && SolidSupport(x + 1, surfaceY + 1))
					return true;
			}
			return false;
		}

		private static bool SolidSupport(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 1))
				return false;
			Tile tile = Main.tile[x, y];
			return tile.HasTile && !tile.IsActuated && Main.tileSolid[tile.TileType]
				&& IsAllowedAnchorTile(tile.TileType);
		}

		private static bool AllowedSupport(int left, int width, int surfaceY)
		{
			for (int dx = 0; dx < width; dx++)
			{
				for (int row = 0; row < 2; row++)
				{
					Tile tile = Main.tile[left + dx, surfaceY + row];
					if (tile.HasTile && Main.tileSolid[tile.TileType]
						&& !Main.tileFrameImportant[tile.TileType]
						&& !IsAllowedAnchorTile(tile.TileType))
						return false;
				}
			}
			return true;
		}

		private static void FlattenSupport(int left, int width, int surfaceY)
		{
			for (int dx = 0; dx < width; dx++)
			{
				int x = left + dx;
				if (!WorldGen.InWorld(x, surfaceY, 1))
					continue;
				Tile tile = Main.tile[x, surfaceY];
				if (!tile.HasTile || !Main.tileSolid[tile.TileType]
					|| Main.tileFrameImportant[tile.TileType])
					continue;
				if (tile.Slope == SlopeType.Solid && !tile.IsHalfBlock)
					continue;
				tile.Slope = SlopeType.Solid;
				tile.IsHalfBlock = false;
				WorldGen.TileFrame(x, surfaceY, resetFrame: true, noBreak: true);
			}
		}

		private static bool CanClearArea(int left, int top, int width, int height)
		{
			for (int dx = 0; dx < width; dx++)
			{
				for (int dy = 0; dy < height + 2; dy++)
				{
					int x = left + dx;
					int y = top + dy;
					if (!WorldGen.InWorld(x, y, 1))
						return false;
					Tile tile = Main.tile[x, y];
					if (tile.HasTile && (Main.tileFrameImportant[tile.TileType]
						|| Main.tileContainer[tile.TileType]))
						return false;
				}
			}
			return true;
		}

		private static int CountClearCells(int left, int top, int width, int height)
		{
			int count = 0;
			for (int dx = 0; dx < width; dx++)
			{
				for (int dy = 0; dy < height; dy++)
				{
					Tile cell = Main.tile[left + dx, top + dy];
					if (cell.HasTile || cell.LiquidAmount > 0)
						count++;
				}
			}
			return count;
		}

		private static void ClearFootprint(int left, int top, int width, int height)
		{
			for (int dx = 0; dx < width; dx++)
			{
				for (int dy = 0; dy < height; dy++)
				{
					int x = left + dx;
					int y = top + dy;
					Tile cell = Main.tile[x, y];
					if (!cell.HasTile && cell.LiquidAmount == 0)
						continue;
					cell.HasTile = false;
					cell.LiquidAmount = 0;
					cell.TileColor = 0;
					WorldGen.TileFrame(x, y, resetFrame: true, noBreak: true);
				}
			}
		}

		private static void LevelSupport(int left, int width, int surfaceY)
		{
			ushort filler = TileID.Ash;
			bool foundFiller = false;
			for (int dx = 0; dx < width && !foundFiller; dx++)
			{
				for (int row = 0; row < 2; row++)
				{
					Tile tile = Main.tile[left + dx, surfaceY + row];
					if (tile.HasTile && Main.tileSolid[tile.TileType]
						&& !Main.tileFrameImportant[tile.TileType])
					{
						filler = tile.TileType;
						foundFiller = true;
						break;
					}
				}
			}

			for (int dx = 0; dx < width; dx++)
			{
				int x = left + dx;
				for (int row = 0; row < 2; row++)
				{
					int y = surfaceY + row;
					Tile tile = Main.tile[x, y];
					if (tile.HasTile && Main.tileSolid[tile.TileType]
						&& !Main.tileFrameImportant[tile.TileType])
					{
						tile.Slope = SlopeType.Solid;
						tile.IsHalfBlock = false;
						tile.IsActuated = false;
						tile.TileColor = 0;
					}
					else
					{
						tile.HasTile = true;
						tile.TileType = filler;
						tile.TileColor = 0;
						tile.IsHalfBlock = false;
						tile.Slope = SlopeType.Solid;
						tile.IsActuated = false;
						tile.LiquidAmount = 0;
					}
					WorldGen.TileFrame(x, y, resetFrame: true, noBreak: true);
				}
			}
		}

		private static void FillFrames(ushort type, TileObjectData data, int left, int top)
		{
			int frameY = 0;
			for (int dy = 0; dy < data.Height; dy++)
			{
				for (int dx = 0; dx < data.Width; dx++)
				{
					Tile cell = Main.tile[left + dx, top + dy];
					cell.HasTile = true;
					cell.TileType = type;
					cell.TileColor = 0;
					cell.IsHalfBlock = false;
					cell.Slope = SlopeType.Solid;
					cell.IsActuated = false;
					cell.TileFrameX = (short)(dx * (data.CoordinateWidth + data.CoordinatePadding));
					cell.TileFrameY = (short)frameY;
				}
				frameY += data.CoordinateHeights[dy] + data.CoordinatePadding;
			}

			WorldGen.TileFrame(left + data.Origin.X, top + data.Origin.Y, resetFrame: true, noBreak: true);
		}

		private static ushort[] WeightedPool(params (int type, int weight)[] entries)
		{
			var pool = new List<ushort>();
			foreach ((int type, int weight) entry in entries)
			{
				if (entry.type <= 0)
					continue;
				for (int i = 0; i < entry.weight; i++)
					pool.Add((ushort)entry.type);
			}
			return pool.ToArray();
		}
	}

	public class UnderworldSpikeWorldSystem : ModSystem
	{
		public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
		{
			int index = tasks.FindIndex(pass => pass.Name == "Ashwood Biome");
			if (index < 0)
				index = tasks.FindIndex(pass => pass.Name == "Final Cleanup");
			if (index < 0)
				index = tasks.Count - 1;
			tasks.Insert(index + 1, new UnderworldSpikeGenPass());
		}
	}
}
