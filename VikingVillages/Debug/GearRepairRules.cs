using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Works out what keeps a viking from repairing a worn piece of its gear, for the test log - the piece itself, the
	/// station it's repaired at, or the village's station of that kind (see VillageLife.GearRepairWhy)
	/// </summary>
	internal static class GearRepairRules
	{
		/// <summary>
		/// What keeps a piece from being repaired, from the piece itself down to a station that's busy - the later, the
		/// nearer the village is to repairing it, with None when a station could repair it now
		/// </summary>
		internal enum Block
		{
			CantRepair,
			NoRecipe,
			OtherStation,
			NoStation,
			FarmStation,
			OutOfRange,
			PastGates,
			LowLevel,
			NoRoof,
			NoFire,
			Avoided,
			Claimed,
			None
		}

		/// <summary>
		/// Works out what keeps a piece from being repaired at the piece and its recipe - before any station is looked at
		/// </summary>
		/// <param name="repairable">Whether the piece can be repaired at all</param>
		/// <param name="hasRecipe">Whether it has a recipe naming a station</param>
		/// <param name="stationTheyUse">Whether that station is one the village counts on to repair gear (see
		/// VillageLife.IsStationTheyUse)</param>
		/// <param name="found">Whether the village has a station of that kind</param>
		/// <returns>What keeps it, or None when it comes down to the village's station</returns>
		internal static Block ForPiece(bool repairable, bool hasRecipe, bool stationTheyUse, bool found)
		{
			if (!repairable)
			{
				return(Block.CantRepair);
			}
			if (!hasRecipe)
			{
				return(Block.NoRecipe);
			}
			if (!stationTheyUse)
			{
				return(Block.OtherStation);
			}
			return(found ? Block.None : Block.NoStation);
		}

		/// <summary>
		/// Works out what keeps a viking from repairing a piece at a station by where the station stands (see
		/// RepairStationRules) - before the station itself is looked at
		/// </summary>
		/// <param name="repairsAt">Whether it repairs the piece at a station standing there (see
		/// RepairStationRules.RepairsAt)</param>
		/// <param name="inRange">Whether its profession lets its jobs take it there</param>
		/// <param name="pastGates">Whether the walls stand between it and the station for the night</param>
		/// <returns>What keeps it, or None when it comes down to the station itself</returns>
		internal static Block ForPlace(bool repairsAt, bool inRange, bool pastGates)
		{
			if (!repairsAt)
			{
				return(Block.FarmStation);
			}
			if (!inRange)
			{
				return(Block.OutOfRange);
			}
			return(pastGates ? Block.PastGates : Block.None);
		}

		/// <summary>
		/// Works out what keeps one of the village's stations from repairing a piece
		/// </summary>
		/// <param name="levelEnough">Whether it's upgraded far enough for the piece</param>
		/// <param name="roofed">Whether it's under a roof, or doesn't need one</param>
		/// <param name="lit">Whether it has a fire going, or doesn't need one</param>
		/// <param name="avoided">Whether the viking is leaving it alone after it couldn't get to it</param>
		/// <param name="claimed">Whether another viking is working at it</param>
		/// <returns>What keeps it, or None when it could repair the piece now</returns>
		internal static Block ForStation(bool levelEnough, bool roofed, bool lit, bool avoided, bool claimed)
		{
			if (!levelEnough)
			{
				return(Block.LowLevel);
			}
			if (!roofed)
			{
				return(Block.NoRoof);
			}
			if (!lit)
			{
				return(Block.NoFire);
			}
			if (avoided)
			{
				return(Block.Avoided);
			}
			return(claimed ? Block.Claimed : Block.None);
		}

		/// <summary>
		/// Picks the nearer of two blocks to a repair, for the village's station that comes closest to repairing a piece
		/// </summary>
		/// <param name="a">One block</param>
		/// <param name="b">The other</param>
		/// <returns>The one nearer to a repair</returns>
		internal static Block Nearer(Block a, Block b)
		{
			return((b > a) ? b : a);
		}

		/// <summary>
		/// Describes one of the village's stations seen while looking for one to repair a tool, for the log
		/// </summary>
		/// <param name="prefab">The station's prefab name</param>
		/// <param name="where">Where it stands</param>
		/// <param name="level">Its level</param>
		/// <param name="block">What keeps it from repairing the tool (see ForStation)</param>
		/// <returns>The description, like "forge at (1 2 3) level 1, station too low a level"</returns>
		internal static string StationSeen(string prefab, string where, int level, Block block)
		{
			return(prefab + " at " + where + " level " + level + ((block == Block.None) ? "" : ", " + Name(block)));
		}

		/// <summary>
		/// Describes why no station repairs a tool, for the log - the station and level it needs, and the village's
		/// stations of that kind that were seen (see StationSeen)
		/// </summary>
		/// <param name="needed">The station it's repaired at, like "forge", or "forge or piece_workbench"</param>
		/// <param name="level">The level it needs</param>
		/// <param name="seen">The stations seen</param>
		/// <returns>The description</returns>
		internal static string StationMiss(string needed, int level, List<string> seen)
		{
			return("no station it can use repairs it - " + needed + " level " + level + " needed, " + ((seen.Count > 0) ? "the village's: " + string.Join("; ", seen) : "the village has none loaded"));
		}

		/// <summary>
		/// Names what keeps a piece from being repaired, for the test log's counts
		/// </summary>
		/// <param name="block">What keeps it</param>
		/// <returns>The name</returns>
		internal static string Name(Block block)
		{
			switch (block)
			{
				case Block.CantRepair:
					return("can't be repaired");
				case Block.NoRecipe:
					return("no recipe names a station");
				case Block.OtherStation:
					return("repaired at a station the vikings don't use");
				case Block.NoStation:
					return("no such station in the village");
				case Block.FarmStation:
					return("a farm's station, which repairs only farm tools");
				case Block.OutOfRange:
					return("station outside where its profession keeps it");
				case Block.PastGates:
					return("station outside the walls at night");
				case Block.LowLevel:
					return("station too low a level");
				case Block.NoRoof:
					return("station not under a roof");
				case Block.NoFire:
					return("station has no fire");
				case Block.Avoided:
					return("station left alone after a failed walk");
				case Block.Claimed:
					return("station held by another viking");
				default:
					return("a station could repair it");
			}
		}
	}
}
