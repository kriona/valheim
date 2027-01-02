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
	/// folder of its own, like Workbench\ and Cookhouse\. A village builds one design from each station folder, its
	/// cookhouse first, and houses for the rest.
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
		/// The station folder of a biome's cookhouses, whose building a village puts up first, and which a biome past the
		/// Meadows with none of its own borrows from the hardest easier biome that has one
		/// </summary>
		internal const string CookhouseFolder = "Cookhouse";

		/// <summary>
		/// The name of a biome's bonfire design, which stands in the biome's own folder rather than one inside it, like
		/// Mountains/Bonfire.blueprint, and what its folder is read as (see ReadFolders)
		/// </summary>
		internal const string BonfireFile = "Bonfire.blueprint";
		internal const string BonfireKind = "Bonfire";

		/// <summary>
		/// The Wood Dragon Adornment, which a village design's builds are each given a random one of Adornments in
		/// place of, and those adornments - the dragon, the raven and the wolf
		/// </summary>
		internal const string RandomAdornment = "wood_dragon1";
		internal static readonly string[] Adornments = { "wood_dragon1", "darkwood_raven", "darkwood_wolf" };

		/// <summary>
		/// Picks the adornment a build of a village design puts in place of its Wood Dragon Adornments (see
		/// RandomAdornment)
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The adornment's prefab name</returns>
		internal static string PickAdornment(float roll)
		{
			int index = Mathf.Clamp((int)(roll * Adornments.Length), 0, Adornments.Length - 1);
			return(Adornments[index]);
		}

		/// <summary>
		/// Checks whether a village design is its biome's bonfire rather than a house or station building, by the folder
		/// it's read as being in (see ReadFolders)
		/// </summary>
		/// <param name="kind">Its folder in its biome's folder</param>
		/// <returns>True when it's a bonfire</returns>
		internal static bool IsBonfire(string kind)
		{
			return(string.Equals(kind, BonfireKind, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// The name of a biome's windmill design, which stands in the biome's own folder like its bonfire, like
		/// Plains/Windmill.blueprint, and what its folder is read as (see ReadFolders)
		/// </summary>
		internal const string WindmillFile = "Windmill.blueprint";
		internal const string WindmillKind = "Windmill";

		/// <summary>
		/// Checks whether a village design is its biome's windmill, by the folder it's read as being in (see ReadFolders)
		/// </summary>
		/// <param name="kind">Its folder in its biome's folder</param>
		/// <returns>True when it's a windmill</returns>
		internal static bool IsWindmill(string kind)
		{
			return(string.Equals(kind, WindmillKind, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Checks whether a village design stands in its biome's own folder - its bonfire or windmill - rather than being
		/// a house or station building, so it needs no tier, door or bed
		/// </summary>
		/// <param name="kind">Its folder in its biome's folder</param>
		/// <returns>True when it does</returns>
		internal static bool InBiomeFolder(string kind)
		{
			return(IsBonfire(kind) || IsWindmill(kind));
		}

		/// <summary>
		/// Works out how much open ground a village's bonfire needs around its middle - as far as its design reaches, or
		/// the room a bonfire alone needs when that's more, but no farther than the ground can be leveled for it
		/// </summary>
		/// <param name="half">How far its design reaches out from its middle, or zero for a bonfire alone</param>
		/// <param name="least">The room a bonfire alone needs, in meters</param>
		/// <param name="most">How far from its middle the ground can be leveled, in meters</param>
		/// <returns>The room, in meters</returns>
		internal static float BonfireRoom(Vector2 half, float least, float most)
		{
			return(Mathf.Clamp(Mathf.Max(half.x, half.y), least, most));
		}

		/// <summary>
		/// How many times as many spots a design looking for the best ground tries as one that takes the first that fits,
		/// and how much the ground's rise and fall under it counts against how high its lowest ground stands (see
		/// GroundScore)
		/// </summary>
		internal const int BestGroundTries = 3;
		internal const float BestGroundSpread = 0.5f;

		/// <summary>
		/// Puts a biome's station folders in the order their buildings are put up - its cookhouse first, then the rest by
		/// name
		/// </summary>
		/// <param name="kinds">The folders' names</param>
		/// <returns>The names, in order</returns>
		internal static List<string> StationOrder(IEnumerable<string> kinds)
		{
			List<string> order = new List<string>(kinds);
			order.Sort((string a, string b) =>
			{
				bool aCookhouse = string.Equals(a, CookhouseFolder, System.StringComparison.OrdinalIgnoreCase);
				bool bCookhouse = string.Equals(b, CookhouseFolder, System.StringComparison.OrdinalIgnoreCase);
				if (aCookhouse != bCookhouse)
				{
					return(aCookhouse ? -1 : 1);
				}
				return(string.Compare(a, b, System.StringComparison.OrdinalIgnoreCase));
			});
			return(order);
		}

		/// <summary>
		/// Scores the ground under a design looking for the best ground - the higher its lowest ground stands, the drier
		/// it is, less a share of how much the ground rises and falls under it, which the paths would have to level
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <returns>The score, higher for better ground</returns>
		internal static float GroundScore(float low, float high)
		{
			return(low - BestGroundSpread * (high - low));
		}

		/// <summary>
		/// The chance each station upgrade in a design is built with it, past those from a biome before the village's,
		/// which are always built (see BuiltUpgrades)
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
		/// Checks whether a village design is raised - its lowest floor more than RaisedHeight above its lowest piece, with
		/// a way up to it - so it stands on its lowest piece rather than its floors (see VillageBlueprints.StandRaised).
		/// One with no way up, like a cookhouse whose roof beams reach down past its floor, stands on its floor with the
		/// rest in the ground
		/// </summary>
		/// <param name="lowestFloor">The height of its lowest floor's middle</param>
		/// <param name="lowestPiece">The height of its lowest piece's middle</param>
		/// <param name="lowestClimb">The height of its lowest ladder or stair's middle (see IsClimb), or float.MaxValue
		/// with none</param>
		/// <returns>True when it is</returns>
		internal static bool IsRaised(float lowestFloor, float lowestPiece, float lowestClimb)
		{
			return(lowestFloor - lowestPiece > RaisedHeight && lowestFloor - lowestClimb > GroundFloorReach);
		}

		/// <summary>
		/// Checks whether a piece is a ladder or stair, by its name
		/// </summary>
		/// <param name="prefab">Its prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsClimb(string prefab)
		{
			return(prefab.IndexOf("ladder", System.StringComparison.OrdinalIgnoreCase) >= 0 || prefab.IndexOf("stair", System.StringComparison.OrdinalIgnoreCase) >= 0);
		}

		/// <summary>
		/// The least and most a village design's lowest piece can stand under its lowest floor for the design to keep
		/// that much room under its floors, like a Mountains house whose stair is set into the ground, so the snow on the
		/// ground stays under its floors, in meters - less is a fire pit or the like set into the floor, and more a beam
		/// reaching down
		/// </summary>
		internal const float MinGroundGap = 0.25f;
		internal const float MaxGroundGap = 0.75f;

		/// <summary>
		/// Works out how far under its floors a village design has the ground dug - as far as its lowest piece stands
		/// under them, when that's from MinGroundGap to MaxGroundGap. Its floors stand on the ground like any design's
		/// </summary>
		/// <param name="lowestFloor">The height of its lowest floor's middle</param>
		/// <param name="lowestPiece">The height of its lowest piece's middle</param>
		/// <returns>The depth, in meters, or 0 for a design with the ground right under its floors</returns>
		internal static float GroundGap(float lowestFloor, float lowestPiece)
		{
			float gap = lowestFloor - lowestPiece;
			return((gap >= MinGroundGap && gap <= MaxGroundGap) ? gap : 0f);
		}

		/// <summary>
		/// The most the ground can rise and fall under a design standing on its floors, in meters - its lowest floor stands
		/// at the ground's average height, and the ground under its floors is raised or dug to it as the village is set
		/// up (see VillagePaths.LevelBlueprintFloors)
		/// </summary>
		internal const float MaxUnevenness = 2f;

		/// <summary>
		/// The most the ground can rise and fall under a design standing on its floors in the Mountains, in meters, where a
		/// farm stands on ground more uneven than any other biome's (see VillageSiteRules.MountainsLooseDelta)
		/// </summary>
		internal const float MountainsUnevenness = 4f;

		/// <summary>
		/// Gets the most the ground can rise and fall under a design standing on its floors in a biome
		/// </summary>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <returns>MountainsUnevenness in the Mountains, and MaxUnevenness elsewhere, in meters</returns>
		internal static float Unevenness(int biome)
		{
			return((biome == ResourceBook.Mountain) ? MountainsUnevenness : MaxUnevenness);
		}

		/// <summary>
		/// For a raised design, how far below its lowest floor its stilts reach, which is as low as the ground under it
		/// can be, and how far below that floor the ground has to stay, in meters - the ground under it is raised or
		/// lowered into that band as the village is set up (see VillagePaths.Grid.FitToRaised)
		/// </summary>
		internal const float StiltDepth = 2f;
		internal const float RaisedClearance = 0.5f;

		/// <summary>
		/// The most the ground under a raised design can be raised or lowered into its band, in meters (see RaisedMove)
		/// </summary>
		internal const float MaxRaisedMove = 3f;

		/// <summary>
		/// Checks whether the ground under a design is even enough for it - rising and falling no more than MaxUnevenness,
		/// or for a raised design, needing no more than MaxRaisedMove of raising or lowering (see RaisedMove)
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="raised">Whether it's raised</param>
		/// <returns>True when it is</returns>
		internal static bool GroundFits(float low, float high, bool raised)
		{
			return(GroundFits(low, high, raised, MaxUnevenness));
		}

		/// <summary>
		/// Checks whether the ground under a design is even enough for it - rising and falling no more than a design on its
		/// floors takes, or for a raised design, needing no more than MaxRaisedMove of raising or lowering (see RaisedMove)
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="raised">Whether it's raised</param>
		/// <param name="unevenness">The most the ground can rise and fall under a design on its floors (see Unevenness),
		/// in meters</param>
		/// <returns>True when it is</returns>
		internal static bool GroundFits(float low, float high, bool raised, float unevenness)
		{
			if (!raised)
			{
				return(high - low <= unevenness);
			}
			return(RaisedMove(low, high) <= MaxRaisedMove);
		}

		/// <summary>
		/// Works out how far the ground under a raised design has to be raised or lowered to keep it between its stilts'
		/// feet and RaisedClearance under its lowest floor, standing where that's least (see RaisedBase) - none when the
		/// ground rises and falls no more than that band is deep, and otherwise as much at its lowest as at its highest
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <returns>The most the ground moves anywhere under it, in meters</returns>
		internal static float RaisedMove(float low, float high)
		{
			return(Mathf.Max(0f, (high - low - (StiltDepth - RaisedClearance)) / 2f));
		}

		/// <summary>
		/// Works out where a raised design's base stands - its stilts' feet on the lowest ground when the highest still
		/// stays RaisedClearance under its lowest floor, and otherwise halfway between, so the ground is raised at its
		/// lowest as far as it's lowered at its highest (see RaisedMove)
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="lift">How far its lowest floor stands above its base, in meters</param>
		/// <returns>The height its base stands at</returns>
		internal static float RaisedBase(float low, float high, float lift)
		{
			// The highest base that leaves no ground below the stilts' feet, and the lowest that keeps the highest ground
			// under the floor
			float onLowest = low - (lift - StiltDepth);
			float underFloor = high - (lift - RaisedClearance);
			if (underFloor <= onLowest)
			{
				return(onLowest);
			}
			return((onLowest + underFloor) / 2f);
		}

		/// <summary>
		/// How far above the water the lowest ground under a raised design has to be for it to stand on the ground
		/// instead, without its stilts (see StandsOnGround), in meters
		/// </summary>
		internal const float DryClearance = 0.5f;

		/// <summary>
		/// Checks whether a raised design stands on the ground instead, like a design on its floors, leaving out its
		/// stilts and ladders (see KeptOnGround) - where the ground under it is dry, even enough for a design on its floors
		/// and no lower than the farm's own rooms stand on, like a Swamp house beside the Swamp rather than in it
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="average">The ground's average height under it, where its lowest floor would stand</param>
		/// <param name="lowestGround">The lowest the farm's own rooms can stand</param>
		/// <param name="water">The water's height</param>
		/// <returns>True when it does</returns>
		internal static bool StandsOnGround(float low, float high, float average, float lowestGround, float water)
		{
			return(GroundFits(low, high, false) && low >= water + DryClearance && HighEnough(average, lowestGround, water, false, 0f));
		}

		/// <summary>
		/// Checks whether a piece of a raised design is kept when it stands on the ground instead - all but those more
		/// than GroundFloorReach below its lowest floor, like its stilts and ladders, which would be under the ground. A
		/// piece set on the ground wherever it stands, like a campfire or a standing torch, is always kept
		/// </summary>
		/// <param name="height">The piece's height above the design's base</param>
		/// <param name="lift">How far the design's lowest floor stands above its base, in meters</param>
		/// <param name="settles">Whether the piece is set on the ground wherever it stands</param>
		/// <returns>True when it's kept</returns>
		internal static bool KeptOnGround(float height, float lift, bool settles)
		{
			return(settles || height >= lift - GroundFloorReach);
		}

		/// <summary>
		/// The most the ground under a required building, or a house its farm is short of (see
		/// VillageLayout.BuildMissingHouses), can be raised or dug to suit it when it finds no ground that fits as it is
		/// (see RequiredFloor and RequiredRaisedBase), in meters - the most the game lets terrain move from where the world
		/// made it (see TerrainComp.LevelTerrain)
		/// </summary>
		internal const float RequiredGroundMove = 8f;

		/// <summary>
		/// Checks whether every village built from blueprints has a design's building - each station building, since its
		/// stations come only in it, and the cookhouse's cauldron cooks only over its own fire - so with no ground that
		/// fits as it is, the ground is raised or dug to it
		/// </summary>
		/// <param name="kind">The design's station folder, or the houses' folder</param>
		/// <returns>True when it does</returns>
		internal static bool IsRequired(string kind)
		{
			return(!string.IsNullOrEmpty(kind) && !string.Equals(kind, HousesFolder, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Counts the station buildings in a village's plan, which come first in it (see Pick)
		/// </summary>
		/// <param name="plan">The designs, null for one built as the game's own farmhouse, or null for no plan</param>
		/// <returns>The number of station buildings</returns>
		internal static int StationCount(List<VillageBlueprints.Design> plan)
		{
			return((plan != null) ? plan.FindAll((VillageBlueprints.Design design) => design != null && IsRequired(design.Kind)).Count : 0);
		}

		/// <summary>
		/// Works out the height the lowest floor of a required building standing on its floors is at on ground that doesn't
		/// fit it as it is - the ground's average height, the way any such design's is, or the lowest the farm's rooms can
		/// stand or DryClearance above the water when either is higher, the ground under it being raised to it as the
		/// village is set up. A raised one goes by RequiredRaisedBase
		/// </summary>
		/// <param name="average">The ground's average height under it</param>
		/// <param name="lowestGround">The lowest the farm's own rooms can stand</param>
		/// <param name="water">The water's height</param>
		/// <returns>The height</returns>
		internal static float RequiredFloor(float average, float lowestGround, float water)
		{
			return(Mathf.Max(average, Mathf.Max(lowestGround, water + DryClearance)));
		}

		/// <summary>
		/// Works out how far the ground under a building standing on its floors moves to meet its lowest floor - the most
		/// any of it is raised or dug
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="floor">The height its lowest floor stands at</param>
		/// <returns>How far, in meters</returns>
		internal static float GroundMove(float low, float high, float floor)
		{
			return(Mathf.Max(floor - low, high - floor));
		}

		/// <summary>
		/// Works out the height a required raised building's base stands at on ground that doesn't fit it as it is - where
		/// the ground moves least, the way any raised design's does (see RaisedBase), or as high as puts its lowest floor
		/// RaisedWaterClearance above the water when that's higher
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="lift">How far its lowest floor stands above its base, in meters</param>
		/// <param name="water">The water's height</param>
		/// <returns>The height</returns>
		internal static float RequiredRaisedBase(float low, float high, float lift, float water)
		{
			return(Mathf.Max(RaisedBase(low, high, lift), water + RaisedWaterClearance - lift));
		}

		/// <summary>
		/// Works out how far the ground under a raised building moves to stay between its stilts' feet and
		/// RaisedClearance under its lowest floor, with that floor at a height - the most any of it is raised or lowered
		/// </summary>
		/// <param name="low">The lowest ground under it</param>
		/// <param name="high">The highest ground under it</param>
		/// <param name="floor">The height its lowest floor stands at</param>
		/// <returns>How far, in meters</returns>
		internal static float RaisedGroundMove(float low, float high, float floor)
		{
			return(Mathf.Max(0f, Mathf.Max(floor - StiltDepth - low, high - (floor - RaisedClearance))));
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
		/// How far past a floor's edge, and how far above or below it, a fire can stand and still count as on it, in
		/// meters
		/// </summary>
		private const float FloorEdge = 0.1f;
		private const float FireBelowFloor = 0.3f;
		private const float FireAboveFloor = 0.6f;

		/// <summary>
		/// How far a fire not on a floor is sunk into the ground, so it touches the ground it needs for support without
		/// being buried, in meters
		/// </summary>
		private const float FireSink = 0.1f;

		/// <summary>
		/// Works out how high a fire that stands on the ground rather than a floor stands (see FireSink)
		/// </summary>
		/// <param name="ground">How high the ground is under it</param>
		/// <returns>How high it stands</returns>
		internal static float FireHeight(float ground)
		{
			return(ground - FireSink);
		}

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
		/// Reads which biome and folder a village design is in, from its path under Blueprints\Villages - a biome's
		/// bonfire or windmill, in the biome's own folder, read as being in BonfireKind or WindmillKind
		/// </summary>
		/// <param name="relative">Its path under Blueprints\Villages, like Meadows/Houses/Meadows_House_A_1.blueprint</param>
		/// <param name="biome">Set to its biome's folder, like Meadows</param>
		/// <param name="kind">Set to its folder in the biome, like Houses or Workbench</param>
		/// <returns>False when it isn't in a folder of a biome's folder, or a biome's bonfire or windmill</returns>
		internal static bool ReadFolders(string relative, out string biome, out string kind)
		{
			string[] parts = relative.Replace('\\', '/').Split('/');
			if (parts.Length == 2 && parts[0].Length > 0)
			{
				biome = parts[0];
				kind = (string.Equals(parts[1], BonfireFile, System.StringComparison.OrdinalIgnoreCase) ? BonfireKind : (string.Equals(parts[1], WindmillFile, System.StringComparison.OrdinalIgnoreCase) ? WindmillKind : null));
				if (kind != null)
				{
					return(true);
				}
			}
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
		/// The block floor's prefab, a meter thick with its spot at its middle (see BlockFloorDepth)
		/// </summary>
		private const string BlockFloorPrefab = "stone_floor_2x2";

		/// <summary>
		/// Gets how far a floor's underside stands below its spot, by its prefab's name - half a meter for a stone floor,
		/// a block that stands on the ground the way a player builds it, and 0 for any other floor, whose spot is its top,
		/// which the ground comes up flush with
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>The depth, in meters</returns>
		internal static float BlockFloorDepth(string prefab)
		{
			return(string.Equals(prefab, BlockFloorPrefab, System.StringComparison.OrdinalIgnoreCase) ? 0.5f : 0f);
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
		/// Picks which of a station's upgrades in a design are built with it - those from a biome before the village's
		/// always (see StationUpgrades.UpgradeBiome), and each of the rest, from its own biome or later, when its roll
		/// comes in under UpgradeChance
		/// </summary>
		/// <param name="upgrades">The prefabs of the station's upgrades in the design, in its order</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <param name="roll">Gives a number from 0 up to 1 for each upgrade rolled for</param>
		/// <returns>Whether each upgrade is built, by its index in upgrades</returns>
		internal static bool[] BuiltUpgrades(List<string> upgrades, int biome, System.Func<float> roll)
		{
			bool[] built = new bool[upgrades.Count];
			for (int i = 0; i < built.Length; i++)
			{
				int from = StationUpgrades.UpgradeBiome(upgrades[i]);
				built[i] = ((from >= 0 && from < biome) || roll() < UpgradeChance);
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
