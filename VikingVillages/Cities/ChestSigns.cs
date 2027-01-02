using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The signs a city building's design names its chests' jobs with - each reads Chest, a colon and the job, like
	/// "Chest: Pantry", and goes with the chest nearest it. None is built. The jobs no sign names go to the chests with no
	/// sign, in the order they stand. A building with no chest signs, or with a mistake in them, gives all its chests
	/// their jobs that way (see CityStock.ChestsOf)
	/// </summary>
	internal static class ChestSigns
	{
		/// <summary>
		/// The start of a chest sign's text, before its colon
		/// </summary>
		internal const string Start = "Chest";

		/// <summary>
		/// How far a sign can be from the middle of its chest, in meters - far enough for the front of a black metal chest,
		/// the biggest
		/// </summary>
		internal const float Reach = 1.5f;

		/// <summary>
		/// How far a chest's middle is above its position, which is at its foot, in meters
		/// </summary>
		private const float MiddleUp = 0.5f;

		/// <summary>
		/// What the signs call each building's chests, in the order of their roles in CityChests.Roles. Chests that share a
		/// job have the same name, and take its roles in the order they stand
		/// </summary>
		internal static readonly Dictionary<string, string[]> Names = new Dictionary<string, string[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "Bakery", new[] { "Cloudberries", "Barley Flour", "Feasts", "Bread", "Wood", "Misc", "Raw Lox Meat" } },
			{ "Cookhouse", new[] { "Onions", "Onion Soup", "Pantry", "Raw Lox Meat", "Cooked Lox Meat", "Wood", "Misc" } },
			{ CityDesigns.FarmhouseName, new[] { "Onions", "Onions", "Onion Seeds", "Onion Seeds", "Barley", "Barley", "Flax", "Flax", "Tools", "Meat and Pelts" } },
			{ "Storage_Hall", new[] { "Wood", "Stone", "Feathers", "Resin", "Fine Wood", "Core Wood", "Trophies", "Parts", "Extra Resources", "Extra Resources", "Anything Else", "Anything Else" } },
			{ "Jarl", new[] { "Misc" } },
			{ "Brewery", new[] { "Honey", "Mead Ingredients", "Mead Bases", "Meads", "Wood", "Misc" } },
			{ CityHomes.SmithName, new[] { "Ore", "Metal", "Wood", "Hides", "Misc" } },
			{ "Shop", new[] { "Treasure", "Treasure", "Coins", "Coins", "Coins", "Misc" } },
			{ CityHomes.WeaverName, new[] { "Linen Thread", "Linen Thread", "Clothes", "Caps", "Caps", "Misc" } },
			{ CityDesigns.BarracksName, new[] { "Weapons", "Arrows", "Basic Arrows", "Onion Soup", "Cooked Lox Meat", "Cooked Deer Meat", "Meads", "Mixed Food" } },
			{ CityDesigns.TavernName, new[] { "Food", "Tankards" } }
		};

		/// <summary>
		/// What the signs call the chests of a harbor's buildings that keep other things than a Plains city's, those only a
		/// harbor has last (see CityChests.MistlandsRoles), null for a chest a harbor has no use for
		/// </summary>
		internal static readonly Dictionary<string, string[]> MistlandsNames = new Dictionary<string, string[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "Bakery", new[] { "Cloudberries", "Barley", "Feasts", null, "Wood", "Misc", null } },
			{ "Cookhouse", new[] { "Raw Fish", "Cooked Fish", "Pantry", "Raw Seeker Meat", "Cooked Seeker Meat", "Wood", "Misc", "Sap", "Mushrooms" } },
			{ "Storage_Hall", new[] { "Wood", "Stone", "Feathers", "Resin", "Fine Wood", "Core Wood", "Trophies", "Parts", "Extra Resources", "Extra Resources", "Anything Else", "Anything Else", "Tools" } },
			{ CityHomes.SmithName, new[] { "Ore", "Metal", "Wood", "Hides", "Misc", "Carapace" } },
			{ CityDesigns.BarracksName, new[] { "Weapons", "Arrows", "Basic Arrows", "Cooked Fish", "Cooked Seeker Meat", "Cooked Hare Meat", "Meads", "Mixed Food" } }
		};

		/// <summary>
		/// What the signs call the chests of an Ashlands city's buildings that keep other things than a Plains city's, those
		/// a Plains city has none of last (see CityChests.AshlandsRoles), null for a chest it has no use for
		/// </summary>
		internal static readonly Dictionary<string, string[]> AshlandsNames = new Dictionary<string, string[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "Bakery", new[] { "Cloudberries", "Vineberries", "Feasts", null, "Wood", "Misc", null } },
			{ "Cookhouse", new[] { "Onions", "Onion Soup", "Pantry", "Raw Asksvin Tails", "Cooked Asksvin Tails", "Wood", "Misc", "Sap", "Mushrooms" } },
			{ "Storage_Hall", new[] { "Wood", "Stone and Grausten", "Feathers", "Resin", "Fine Wood", "Core Wood", "Trophies", "Parts", "Extra Resources", "Extra Resources", "Anything Else", "Anything Else", "Farming and Fuel" } },
			{ CityHomes.SmithName, new[] { "Ore", "Metal", "Wood", "Hides", "Misc", "Asksvin Hides" } },
			{ CityDesigns.BarracksName, new[] { "Weapons", "Arrows", "Basic Arrows", "Onion Soup", "Cooked Asksvin Tails", "Cooked Volture Meat", "Meads", "Mixed Food" } }
		};

		/// <summary>
		/// What the signs call the chests of a Deep North city's buildings that keep other things than a Plains city's,
		/// those a Plains city has none of last (see CityChests.DeepNorthRoles)
		/// </summary>
		internal static readonly Dictionary<string, string[]> DeepNorthNames = new Dictionary<string, string[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "Bakery", new[] { "Berries", "Oats and Flour", "Feasts", "Cooked Seal Blubber", "Wood", "Misc", "Raw Seal Blubber" } },
			{ "Cookhouse", new[] { "Poteitr and Kale", "Meat in Bread", "Pantry", "Raw Moose Meat", "Cooked Moose Meat", "Wood", "Misc" } },
			{ "Storage_Hall", new[] { "Wood", "Stone", "Feathers", "Resin", "Fine Wood", "Core Wood", "Trophies", "Parts", "Extra Resources", "Extra Resources", "Anything Else", "Anything Else", "Farming and Fuel" } },
			{ CityHomes.SmithName, new[] { "Ore", "Metal", "Wood", "Hides", "Misc", "Moose and Seal Hides" } },
			{ CityDesigns.BarracksName, new[] { "Weapons", "Arrows", "Basic Arrows", "Cooked Seal Blubber", "Cooked Moose Meat", "Meat in Bread", "Meads", "Mixed Food" } }
		};

		/// <summary>
		/// Gets what the signs call a building's chests in a kind of city
		/// </summary>
		/// <param name="building">The building, as Names has it</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The names in the order of their roles, null for a chest the city has no use for</returns>
		internal static string[] NamesFor(string building, CityKind city)
		{
			Dictionary<string, string[]> own = ((city == CityKind.Mistlands) ? MistlandsNames : Names);
			if (city == CityKind.Ashlands)
			{
				own = AshlandsNames;
			}
			else if (city == CityKind.DeepNorth)
			{
				own = DeepNorthNames;
			}
			return(own.TryGetValue(building, out string[] names) ? names : Names[building]);
		}

		/// <summary>
		/// Reads the job a piece names as a chest sign, its words separated by any run of spaces
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>The job as written, or null when it's no chest sign</returns>
		internal static string JobOf(VillageBlueprints.Part part)
		{
			if (!string.Equals(part.Prefab, CityPlan.SignPrefab, System.StringComparison.OrdinalIgnoreCase))
			{
				return(null);
			}
			string job = CityPlan.AfterColon(part.Text, Start);
			return((job != null) ? string.Join(" ", job.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries)) : null);
		}

		/// <summary>
		/// Takes a design's chest signs as markers, which aren't built, leaving any pole behind one to be built
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="markers">The pieces taken as markers, added to</param>
		internal static void TakeMarkers(List<VillageBlueprints.Part> parts, HashSet<VillageBlueprints.Part> markers)
		{
			foreach (VillageBlueprints.Part part in parts)
			{
				if (JobOf(part) != null)
				{
					markers.Add(part);
				}
			}
		}

		/// <summary>
		/// Works out which role each of a building's chests has from its design's chest signs - the one its sign names, or
		/// with no sign, the next in order that no sign names
		/// </summary>
		/// <param name="building">The building, as Names has it</param>
		/// <param name="city">The kind of city it's in (see NamesFor)</param>
		/// <param name="chests">Its chests, in the order they stand</param>
		/// <param name="parts">The design's pieces</param>
		/// <param name="errors">What's wrong with the signs, added to</param>
		/// <returns>Each chest's place in the building's roles, or -1 for one past them - or null when there are no
		/// chest signs or something is wrong with them</returns>
		internal static int[] Roles(string building, CityKind city, List<VillageBlueprints.Part> chests, List<VillageBlueprints.Part> parts, List<string> errors)
		{
			List<VillageBlueprints.Part> signs = parts.FindAll((VillageBlueprints.Part part) => JobOf(part) != null);
			if (signs.Count == 0)
			{
				return(null);
			}
			int before = errors.Count;
			string[] names = NamesFor(building, city);
			HashSet<string> wantedNames = new HashSet<string>(System.Array.FindAll(names, (string name) => name != null));
			string[] jobs = new string[chests.Count];
			foreach (VillageBlueprints.Part sign in signs)
			{
				string job = JobOf(sign);
				string label = "the sign \"" + Start + ": " + job + "\"";
				string name = System.Array.Find(names, (string known) => string.Equals(known, job, System.StringComparison.OrdinalIgnoreCase));
				int nearest = Nearest(chests, sign);
				if (name == null)
				{
					errors.Add(label + " names none of its jobs, which are " + string.Join(", ", wantedNames));
				}
				else if (nearest < 0)
				{
					errors.Add(label + " has no chest within " + Reach.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "m");
				}
				else if (jobs[nearest] != null)
				{
					errors.Add(label + " is nearest the same chest as \"" + Start + ": " + jobs[nearest] + "\"");
				}
				else
				{
					jobs[nearest] = name;
				}
			}
			if (errors.Count > before)
			{
				return(null);
			}
			int[] roles = new int[chests.Count];
			bool[] taken = System.Array.ConvertAll(names, (string name) => name == null);
			for (int i = 0; i < roles.Length; i++)
			{
				roles[i] = ((jobs[i] != null) ? System.Array.FindIndex(names, (string name) => name == jobs[i]) : -1);
				while (roles[i] >= 0 && taken[roles[i]])
				{
					roles[i] = System.Array.FindIndex(names, roles[i] + 1, (string name) => name == jobs[i]);
				}
				if (roles[i] >= 0)
				{
					taken[roles[i]] = true;
				}
			}
			int unsigned = System.Array.FindAll(jobs, (string job) => job == null).Length;
			bool enough = (System.Array.FindAll(taken, (bool named) => !named).Length <= unsigned);
			foreach (string name in wantedNames)
			{
				int wanted = System.Array.FindAll(names, (string other) => other == name).Length;
				int found = System.Array.FindAll(jobs, (string job) => job == name).Length;
				if (found > wanted || (found < wanted && !enough))
				{
					errors.Add("it has " + found + " \"" + Start + ": " + name + "\" signs and needs " + wanted);
				}
			}
			if (errors.Count > before)
			{
				return(null);
			}
			for (int i = 0; i < roles.Length; i++)
			{
				int open = ((jobs[i] == null) ? System.Array.IndexOf(taken, false) : -1);
				if (open >= 0)
				{
					roles[i] = open;
					taken[open] = true;
				}
			}
			return(roles);
		}

		/// <summary>
		/// Finds the chest a sign goes with - the one whose middle is nearest it, as both stand in the blueprint as drawn
		/// (see BlueprintMirror.DrawnOf)
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <param name="sign">The sign</param>
		/// <returns>The chest's index, or -1 when none is within Reach</returns>
		private static int Nearest(List<VillageBlueprints.Part> chests, VillageBlueprints.Part sign)
		{
			Vector3 at = BlueprintMirror.DrawnOf(sign).Position;
			int nearest = -1;
			float closest = Reach;
			for (int i = 0; i < chests.Count; i++)
			{
				float distance = Vector3.Distance(BlueprintMirror.DrawnOf(chests[i]).Position + Vector3.up * MiddleUp, at);
				if (distance <= closest)
				{
					closest = distance;
					nearest = i;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Lists what's wrong with a design's chest signs - one naming no job, with no chest near it or sharing a chest with
		/// another, a job with too many, jobs with no sign and no chest left for them, or signs in a building whose chests
		/// have no jobs
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>Each mistake, starting with the blueprint's name</returns>
		internal static List<string> Errors(VillageBlueprints.Design design)
		{
			List<string> errors = new List<string>();
			string building = CityStock.BuildingOf(design);
			if (building != null)
			{
				Roles(building, CityKind.ByFolder(design.City), CityStock.StandingChests(design), design.Parts, errors);
			}
			else if (design.Parts.Exists((VillageBlueprints.Part part) => JobOf(part) != null))
			{
				errors.Add("it has chest signs, but its chests have no jobs");
			}
			return(errors.ConvertAll((string error) => (design.File ?? design.Name) + ": " + error));
		}
	}
}
