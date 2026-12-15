using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules a village built from blueprints follows - which designs its farmhouses are built from, by the tiers a
	/// village of its size uses, which station upgrades its designs are built with and which left out the vikings build
	/// later, and which of its pieces stand on the ground
	/// </summary>
	/// <remarks>
	/// A biome's designs are in Blueprints\Villages\&lt;Biome&gt;\: its houses in Houses\, and each station building in a
	/// folder of its own, like Workbench\. A village builds one design from each station folder and houses for the rest.
	/// A design's tier is the letter before the number at the end of its file name, like the A of Meadows_House_A_1 - a village of up to 3
	/// houses uses tier A, one of 4 uses A and B with at least one B, and one of 5 or more uses A, B and C with at least
	/// one C
	/// </remarks>
	internal static class BlueprintPlan
	{
		/// <summary>
		/// The folder of a biome's houses - every other folder holds a station building
		/// </summary>
		internal const string HousesFolder = "Houses";

		/// <summary>
		/// The chance each station upgrade in a design is built with it, past those that take the station to its level in
		/// the biome before the village's, which are always built (see BuiltUpgrades)
		/// </summary>
		internal const float UpgradeChance = 1f / 3f;

		/// <summary>
		/// How far above a design's lowest floor a floor can be and still count as standing on the ground, in meters
		/// </summary>
		internal const float GroundFloorReach = 0.5f;

		/// <summary>
		/// How far above a village design's lowest piece its lowest floor has to be for it to be raised, like a Swamp
		/// house on stilts, in meters - by the pieces' middles, so a little more than a beam below a floor reaches down
		/// </summary>
		internal const float RaisedHeight = 1.5f;

		/// <summary>
		/// Checks whether a village design is raised - its lowest floor more than RaisedHeight above its lowest piece -
		/// so it stands on its lowest piece rather than its floors (see VillageBlueprints.StandRaised)
		/// </summary>
		/// <param name="lowestFloor">The height of its lowest floor's middle</param>
		/// <param name="lowestPiece">The height of its lowest piece's middle</param>
		/// <returns>True when it is</returns>
		internal static bool IsRaised(float lowestFloor, float lowestPiece)
		{
			return(lowestFloor - lowestPiece > RaisedHeight);
		}

		/// <summary>
		/// The most the ground can rise and fall under a design standing on its floors, in meters - its lowest floor stands
		/// at the ground's average height, and the ground under its floors is raised or dug to it as the village is set
		/// up (see VillagePaths.LevelBlueprintFloors)
		/// </summary>
		internal const float MaxUnevenness = 2f;

		/// <summary>
		/// For a raised design, standing its base at the ground's average height, how far below its lowest floor the
		/// highest ground under it has to stay, and the furthest the lowest ground can drop below its base, which posts
		/// under its stilts make up (see PostsBelow), in meters
		/// </summary>
		internal const float RaisedClearance = 0.5f;
		internal const float MaxRaisedDrop = 6f;

		/// <summary>
		/// Checks whether the ground under a design is even enough for it - rising and falling no more than MaxUnevenness,
		/// or for a raised design, staying RaisedClearance under its lowest floor and dropping no more than MaxRaisedDrop
		/// below its base
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="average">The ground's average height, where it stands</param>
		/// <param name="raised">Whether it's raised</param>
		/// <param name="lift">How far its lowest floor stands above its base, for a raised design, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool GroundFits(float low, float high, float average, bool raised, float lift)
		{
			if (!raised)
			{
				return(high - low <= MaxUnevenness);
			}
			return(high - average <= lift - RaisedClearance && average - low <= MaxRaisedDrop);
		}

		/// <summary>
		/// How far above the water a raised design's lowest floor has to stand, in meters
		/// </summary>
		internal const float RaisedWaterClearance = 1f;

		/// <summary>
		/// Checks whether a design stands high enough - on ground no lower than the farm's own rooms stand on, or for a
		/// raised design, like a Swamp house on stilts in the water, with its lowest floor RaisedWaterClearance above the
		/// water
		/// </summary>
		/// <param name="ground">The height its base stands at</param>
		/// <param name="lowestGround">The lowest the farm's own rooms can stand</param>
		/// <param name="water">The water's height</param>
		/// <param name="raised">Whether it's raised</param>
		/// <param name="lift">How far its lowest floor stands above its base, for a raised design, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool HighEnough(float ground, float lowestGround, float water, bool raised, float lift)
		{
			if (!raised)
			{
				return(ground >= lowestGround);
			}
			return(ground + lift >= water + RaisedWaterClearance);
		}

		/// <summary>
		/// How far above the ground a raised design's stilt can end before posts are added under it, how far above the
		/// design's base its foot can be to count as a stilt, and the most posts added under one, in meters and posts
		/// </summary>
		internal const float PostGap = 0.1f;
		internal const float StiltReach = 0.5f;
		internal const int MostPosts = 10;

		/// <summary>
		/// Checks whether a piece can be a raised design's stilt - a pole standing upright
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="rotation">How it's turned</param>
		/// <returns>True when it can</returns>
		internal static bool IsStilt(string prefab, Quaternion rotation)
		{
			return(prefab.IndexOf("pole", System.StringComparison.OrdinalIgnoreCase) >= 0 && (rotation * Vector3.up).y > 0.99f);
		}

		/// <summary>
		/// Works out how many posts, each as long as the stilt, go under a raised design's stilt to reach the ground - none
		/// when its foot is within PostGap of the ground or below it, and no more than MostPosts
		/// </summary>
		/// <param name="foot">The height of the stilt's foot</param>
		/// <param name="ground">The height of the ground under it</param>
		/// <param name="length">How long the stilt is, in meters</param>
		/// <returns>How many posts</returns>
		internal static int PostsBelow(float foot, float ground, float length)
		{
			if (foot - ground <= PostGap || length < 0.1f)
			{
				return(0);
			}
			return(Mathf.Min(MostPosts, Mathf.CeilToInt((foot - ground) / length)));
		}

		/// <summary>
		/// How far past a floor's edge, and how far above or below it, a fire can stand and still count as on it, in
		/// meters
		/// </summary>
		private const float FloorEdge = 0.1f;
		private const float FireBelowFloor = 0.3f;
		private const float FireAboveFloor = 0.6f;

		/// <summary>
		/// The name every floor piece's prefab has in it, like wood_floor and stone_floor_2x2
		/// </summary>
		private const string FloorName = "floor";

		/// <summary>
		/// Gets the tiers a village of a number of houses builds with
		/// </summary>
		/// <param name="houses">How many houses it has, station buildings included</param>
		/// <returns>The tiers' letters, like "AB"</returns>
		internal static string AllowedTiers(int houses)
		{
			if (houses <= 3)
			{
				return("A");
			}
			return((houses == 4) ? "AB" : "ABC");
		}

		/// <summary>
		/// Gets the tier at least one of a village's buildings has to be, by how many houses it has
		/// </summary>
		/// <param name="houses">How many houses it has, station buildings included</param>
		/// <returns>The tier's letter, or '\0' when any allowed tier will do</returns>
		internal static char RequiredTier(int houses)
		{
			if (houses <= 3)
			{
				return('\0');
			}
			return((houses == 4) ? 'B' : 'C');
		}

		/// <summary>
		/// Reads a design's tier from its file name - the letter before the design's number at its end, each after an
		/// underscore, like the A of Meadows_House_A_1
		/// </summary>
		/// <param name="file">The design's file name, with or without its extension</param>
		/// <returns>The tier's letter in upper case, or '\0' when the name doesn't end with a letter and a number</returns>
		internal static char TierOf(string file)
		{
			string name = System.IO.Path.GetFileNameWithoutExtension(file);
			if (string.IsNullOrEmpty(name))
			{
				return('\0');
			}
			string[] parts = name.Split('_');
			if (parts.Length < 2)
			{
				return('\0');
			}
			string tier = parts[parts.Length - 2];
			string number = parts[parts.Length - 1];
			if (tier.Length != 1 || !char.IsLetter(tier[0]) || number.Length == 0)
			{
				return('\0');
			}
			foreach (char digit in number)
			{
				if (!char.IsDigit(digit))
				{
					return('\0');
				}
			}
			return(char.ToUpperInvariant(tier[0]));
		}

		/// <summary>
		/// Reads which biome and folder a village design is in, from its path under Blueprints\Villages
		/// </summary>
		/// <param name="relative">Its path under Blueprints\Villages, like Meadows/Houses/Meadows_House_A_1.blueprint</param>
		/// <param name="biome">Set to its biome's folder, like Meadows</param>
		/// <param name="kind">Set to its folder in the biome, like Houses or Workbench</param>
		/// <returns>False when it isn't in a folder of a biome's folder</returns>
		internal static bool ReadFolders(string relative, out string biome, out string kind)
		{
			string[] parts = relative.Replace('\\', '/').Split('/');
			if (parts.Length != 3 || parts[0].Length == 0 || parts[1].Length == 0)
			{
				biome = null;
				kind = null;
				return(false);
			}
			biome = parts[0];
			kind = parts[1];
			return(true);
		}

		/// <summary>
		/// Checks whether a biome's folder is named for a biome - its name in the game, like BlackForest, in any case,
		/// with or without spaces between its words, so Black Forest does too, and with or without an s on the end, so
		/// Mountains and Ashlands do too
		/// </summary>
		/// <param name="folder">The folder's name</param>
		/// <param name="biome">The biome's name in the game</param>
		/// <returns>True when it is</returns>
		internal static bool FolderIsBiome(string folder, string biome)
		{
			folder = folder.Replace(" ", "");
			return(string.Equals(folder, biome, System.StringComparison.OrdinalIgnoreCase) || string.Equals(folder, biome + "s", System.StringComparison.OrdinalIgnoreCase) || string.Equals(folder + "s", biome, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Checks whether a piece is a floor, by its prefab's name
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsFloor(string prefab)
		{
			return(prefab.IndexOf(FloorName, System.StringComparison.OrdinalIgnoreCase) >= 0);
		}

		/// <summary>
		/// Gets half the width of a floor piece, by its prefab's name - 1x1 floors are a meter across, and the rest two
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>Half its width, in meters</returns>
		internal static float FloorHalf(string prefab)
		{
			return((prefab.IndexOf("1x1", System.StringComparison.OrdinalIgnoreCase) >= 0) ? 0.5f : 1f);
		}

		/// <summary>
		/// Picks the designs a village's farmhouses are built from - one from each station folder first, while there are
		/// houses for them, then houses for the rest, each of a tier the village's size allows. One building, a station
		/// building or a house, is of the tier the village has to have at least one of when there's a design of it. A
		/// station folder with no design of an allowed tier uses any of its designs, and the houses don't repeat until
		/// every house of an allowed tier has been used
		/// </summary>
		/// <param name="houses">How many farmhouses the village has</param>
		/// <param name="stationFolders">The designs of each station folder</param>
		/// <param name="houseDesigns">The house designs</param>
		/// <param name="random">Picks a number from 0 up to but not including the one given</param>
		/// <returns>A design for each farmhouse, station buildings first, or null for one built as the game's own
		/// farmhouse, when there's no house of an allowed tier</returns>
		internal static List<VillageBlueprints.Design> Pick(int houses, List<List<VillageBlueprints.Design>> stationFolders, List<VillageBlueprints.Design> houseDesigns, System.Func<int, int> random)
		{
			VillageBlueprints.Design[] picked = new VillageBlueprints.Design[Mathf.Max(0, houses)];
			int stations = Mathf.Min(stationFolders.Count, picked.Length);
			string allowed = AllowedTiers(houses);
			char required = RequiredTier(houses);
			if (required != '\0')
			{
				List<KeyValuePair<int, VillageBlueprints.Design>> candidates = new List<KeyValuePair<int, VillageBlueprints.Design>>();
				for (int i = 0; i < stations; i++)
				{
					foreach (VillageBlueprints.Design design in stationFolders[i])
					{
						if (design.Tier == required)
						{
							candidates.Add(new KeyValuePair<int, VillageBlueprints.Design>(i, design));
						}
					}
				}
				if (picked.Length > stations)
				{
					foreach (VillageBlueprints.Design design in houseDesigns)
					{
						if (design.Tier == required)
						{
							candidates.Add(new KeyValuePair<int, VillageBlueprints.Design>(stations, design));
						}
					}
				}
				if (candidates.Count > 0)
				{
					KeyValuePair<int, VillageBlueprints.Design> chosen = candidates[random(candidates.Count)];
					picked[chosen.Key] = chosen.Value;
				}
			}
			for (int i = 0; i < stations; i++)
			{
				if (picked[i] != null)
				{
					continue;
				}
				List<VillageBlueprints.Design> pool = stationFolders[i].FindAll((VillageBlueprints.Design design) => allowed.IndexOf(design.Tier) >= 0);
				if (pool.Count == 0)
				{
					pool = stationFolders[i];
				}
				if (pool.Count > 0)
				{
					picked[i] = pool[random(pool.Count)];
				}
			}
			List<VillageBlueprints.Design> allowedHouses = houseDesigns.FindAll((VillageBlueprints.Design design) => allowed.IndexOf(design.Tier) >= 0);
			HashSet<VillageBlueprints.Design> used = new HashSet<VillageBlueprints.Design>();
			for (int i = stations; i < picked.Length; i++)
			{
				if (picked[i] != null)
				{
					used.Add(picked[i]);
					continue;
				}
				if (allowedHouses.Count == 0)
				{
					continue;
				}
				List<VillageBlueprints.Design> unused = allowedHouses.FindAll((VillageBlueprints.Design design) => !used.Contains(design));
				if (unused.Count == 0)
				{
					used.Clear();
					unused = allowedHouses;
				}
				picked[i] = unused[random(unused.Count)];
				used.Add(picked[i]);
			}
			return(new List<VillageBlueprints.Design>(picked));
		}

		/// <summary>
		/// Checks whether a village of a biome builds the game's own farmhouse where none of its designs finds room - only
		/// in the Meadows, the game's own farms' biome. From the Black Forest on, the farmhouse is left out instead
		/// </summary>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <returns>True when it does</returns>
		internal static bool BuildsGameFarmhouses(int biome)
		{
			return(biome < ResourceBook.BlackForest);
		}

		/// <summary>
		/// Lists the designs a farmhouse whose design found no room is built from instead, in the order they're tried -
		/// for a station building, the other designs of its station folder first, so the village keeps the building, and
		/// then the tier A houses, each list smallest first
		/// </summary>
		/// <param name="failed">The design that found no room, which isn't listed, or null</param>
		/// <param name="stationFolders">The designs of each station folder</param>
		/// <param name="houseDesigns">The house designs</param>
		/// <returns>The designs to try</returns>
		internal static List<VillageBlueprints.Design> Fallbacks(VillageBlueprints.Design failed, List<List<VillageBlueprints.Design>> stationFolders, List<VillageBlueprints.Design> houseDesigns)
		{
			List<VillageBlueprints.Design> order = new List<VillageBlueprints.Design>();
			if (failed != null)
			{
				List<VillageBlueprints.Design> folder = stationFolders.Find((List<VillageBlueprints.Design> designs) => designs.Contains(failed));
				if (folder != null)
				{
					order.AddRange(SmallestFirst(folder.FindAll((VillageBlueprints.Design design) => design != failed)));
				}
			}
			order.AddRange(SmallestFirst(houseDesigns.FindAll((VillageBlueprints.Design design) => design.Tier == 'A' && design != failed)));
			return(order);
		}

		/// <summary>
		/// Sorts designs by the ground their footprints take up, smallest first
		/// </summary>
		/// <param name="designs">The designs, sorted in place</param>
		/// <returns>The same list</returns>
		private static List<VillageBlueprints.Design> SmallestFirst(List<VillageBlueprints.Design> designs)
		{
			designs.Sort((VillageBlueprints.Design a, VillageBlueprints.Design b) => (a.Half.x * a.Half.y).CompareTo(b.Half.x * b.Half.y));
			return(designs);
		}

		/// <summary>
		/// Picks which station upgrades left out of a design the village's vikings build later - as many as the station
		/// is short of its level in the village's biome, counting each upgrade it was built with once, taking the
		/// station's own upgrades in their order first and then any other left out, each prefab once
		/// </summary>
		/// <param name="kept">The prefabs of the upgrades the station was built with</param>
		/// <param name="leftOut">The prefabs of the upgrades left out, in the design's order</param>
		/// <param name="order">The station's upgrades in the order they add its levels (see StationUpgrades)</param>
		/// <param name="level">The level the station is upgraded to in the village's biome</param>
		/// <returns>The indexes in leftOut of the upgrades to build</returns>
		internal static List<int> UpgradesToBuild(ICollection<string> kept, List<string> leftOut, string[] order, int level)
		{
			List<int> chosen = new List<int>();
			HashSet<string> counted = new HashSet<string>(kept);
			int shortBy = level - 1 - counted.Count;
			List<int> candidates = new List<int>();
			foreach (string extension in order)
			{
				int index = leftOut.IndexOf(extension);
				if (index >= 0)
				{
					candidates.Add(index);
				}
			}
			for (int i = 0; i < leftOut.Count; i++)
			{
				if (!candidates.Contains(i))
				{
					candidates.Add(i);
				}
			}
			foreach (int index in candidates)
			{
				if (chosen.Count >= shortBy)
				{
					break;
				}
				if (counted.Add(leftOut[index]))
				{
					chosen.Add(index);
				}
			}
			return(chosen);
		}

		/// <summary>
		/// Picks which of a station's upgrades in a design are built with it - those that take it to its level in the
		/// biome before the village's always, picked as UpgradesToBuild picks them, and each of the rest when its roll
		/// comes in under UpgradeChance
		/// </summary>
		/// <param name="upgrades">The prefabs of the station's upgrades in the design, in its order</param>
		/// <param name="order">The station's upgrades in the order they add its levels (see StationUpgrades)</param>
		/// <param name="previousLevel">The level the station is upgraded to in the biome before the village's</param>
		/// <param name="roll">Gives a number from 0 up to 1 for each upgrade rolled for</param>
		/// <returns>Whether each upgrade is built, by its index in upgrades</returns>
		internal static bool[] BuiltUpgrades(List<string> upgrades, string[] order, int previousLevel, System.Func<float> roll)
		{
			bool[] built = new bool[upgrades.Count];
			foreach (int index in UpgradesToBuild(new HashSet<string>(), upgrades, order, previousLevel))
			{
				built[index] = true;
			}
			for (int i = 0; i < built.Length; i++)
			{
				if (!built[i])
				{
					built[i] = (roll() < UpgradeChance);
				}
			}
			return(built);
		}

		/// <summary>
		/// Checks whether a fire in a design stands on one of its floors - over the floor, seen from above, and close to
		/// its height
		/// </summary>
		/// <param name="fire">Where the fire stands</param>
		/// <param name="floors">Each floor's position, rotation and prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool OnFloor(Vector3 fire, List<VillageBlueprints.Part> floors)
		{
			foreach (VillageBlueprints.Part floor in floors)
			{
				float above = fire.y - floor.Position.y;
				if (above < -FireBelowFloor || above > FireAboveFloor)
				{
					continue;
				}
				Vector3 offset = fire - floor.Position;
				Vector3 right = floor.Rotation * Vector3.right;
				Vector3 forward = floor.Rotation * Vector3.forward;
				float half = FloorHalf(floor.Prefab) + FloorEdge;
				if (Mathf.Abs(offset.x * right.x + offset.z * right.z) <= half && Mathf.Abs(offset.x * forward.x + offset.z * forward.z) <= half)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Picks the floors that stand on the ground - those within GroundFloorReach of the lowest
		/// </summary>
		/// <param name="bottoms">The height of each floor's underside</param>
		/// <returns>The indexes of the floors on the ground</returns>
		internal static List<int> GroundFloors(List<float> bottoms)
		{
			List<int> ground = new List<int>();
			if (bottoms.Count == 0)
			{
				return(ground);
			}
			float lowest = float.MaxValue;
			foreach (float bottom in bottoms)
			{
				lowest = Mathf.Min(lowest, bottom);
			}
			for (int i = 0; i < bottoms.Count; i++)
			{
				if (bottoms[i] - lowest <= GroundFloorReach)
				{
					ground.Add(i);
				}
			}
			return(ground);
		}
	}
}
