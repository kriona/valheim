using System;
using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The blueprints other mods and content packs take out (see VikingApi.RemoveBlueprint and ContentPacks), so no new
	/// village or city is built with them. They're taken out once every design is read, so one mod can add a gate and take
	/// out the mod's own, in any order
	/// </summary>
	internal static class RemovedBlueprints
	{
		/// <summary>
		/// What's noted on a design taken out, for the vv_blueprints command
		/// </summary>
		internal const string Note = "taken out by a mod or content pack - not used";

		/// <summary>
		/// The names taken out, as Tidy leaves them
		/// </summary>
		private static readonly List<string> names = new List<string>();

		/// <summary>
		/// Takes out a blueprint
		/// </summary>
		/// <param name="name">Its file name, with or without the end of its path before it and .blueprint after it, like
		/// Plains/Gate</param>
		/// <returns>Why it can't be, or null once it is</returns>
		public static string Remove(string name)
		{
			string tidy = Tidy(name ?? "");
			if (tidy.Length == 0)
			{
				return("it's empty");
			}
			if (!names.Contains(tidy))
			{
				names.Add(tidy);
				VillageBlueprints.Forget();
			}
			return(null);
		}

		/// <summary>
		/// Writes a blueprint's name or path one way - with forward slashes, no spaces and no .blueprint
		/// </summary>
		/// <param name="name">The name or path</param>
		/// <returns>The tidied name</returns>
		internal static string Tidy(string name)
		{
			string tidy = name.Replace('\\', '/').Replace(" ", "").Trim('/');
			string extension = VillageBlueprints.ResourceExtension;
			return(tidy.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? tidy.Substring(0, tidy.Length - extension.Length) : tidy);
		}

		/// <summary>
		/// Checks whether a name is a design's
		/// </summary>
		/// <param name="name">The name, tidied - a file name, or the end of a path with one</param>
		/// <param name="path">The design's path, tidied (see PathOf)</param>
		/// <returns>True when it is</returns>
		internal static bool Matches(string name, string path)
		{
			return(string.Equals(path, name, StringComparison.OrdinalIgnoreCase) || path.EndsWith("/" + name, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Gets where a design is among the blueprints, tidied
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>The path, like Cities/Plains/Gate or Villages/Meadows/Houses/Meadows_House_A_1</returns>
		internal static string PathOf(VillageBlueprints.Design design)
		{
			string folder = ((design.City != null) ? VillageBlueprints.CitiesFolder + "/" + design.City : VillageBlueprints.VillagesFolder + "/" + design.Biome + "/" + design.Kind);
			return(Tidy(folder + "/" + (design.File ?? design.Name)));
		}

		/// <summary>
		/// Names what a design is one of, whose last design can't be taken out when the mod has its own - in a village, its
		/// folder and tier, and in a city, its kind (see CityPicks)
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>The words, like "Plains Gate" or "Meadows Houses tier A"</returns>
		internal static string GroupOf(VillageBlueprints.Design design)
		{
			if (design.City != null)
			{
				return(design.City + " " + CityPicks.KindOf(CityDesigns.NameOf(design)));
			}
			return(design.Biome + " " + design.Kind + ((design.Tier != '\0') ? " tier " + design.Tier : ""));
		}

		/// <summary>
		/// Finds the designs the names taken out are of, keeping one of each group the mod has its own designs in when
		/// none would be left
		/// </summary>
		/// <param name="designs">The designs of the villages or of the cities, checked</param>
		/// <param name="removed">The names, tidied</param>
		/// <param name="kept">Set to those kept as the last of their group</param>
		/// <returns>The designs to take out</returns>
		internal static List<VillageBlueprints.Design> Find(List<VillageBlueprints.Design> designs, List<string> removed, out List<VillageBlueprints.Design> kept)
		{
			List<VillageBlueprints.Design> found = designs.FindAll((VillageBlueprints.Design design) => design.Usable && removed.Exists((string name) => Matches(name, PathOf(design))));
			kept = new List<VillageBlueprints.Design>();
			foreach (VillageBlueprints.Design design in found.FindAll((VillageBlueprints.Design candidate) => candidate.AddedFrom == null))
			{
				string group = GroupOf(design);
				if (!designs.Exists((VillageBlueprints.Design other) => other.Usable && !found.Contains(other) && string.Equals(GroupOf(other), group, StringComparison.OrdinalIgnoreCase)))
				{
					found.Remove(design);
					kept.Add(design);
				}
			}
			return(found);
		}

		/// <summary>
		/// Takes the designs out of those new villages or cities are built with, logging those that had to stay. A city's
		/// stays usable, for the cities already built with it
		/// </summary>
		/// <param name="designs">The designs of the villages or of the cities, checked</param>
		public static void TakeOut(List<VillageBlueprints.Design> designs)
		{
			if (names.Count == 0)
			{
				return;
			}
			List<VillageBlueprints.Design> found = Find(designs, names, out List<VillageBlueprints.Design> kept);
			foreach (VillageBlueprints.Design design in found)
			{
				design.TakenOut = true;
				design.Usable = (design.City != null);
				design.Problems.Add(Note);
			}
			foreach (VillageBlueprints.Design design in kept)
			{
				Plugin.Log.LogWarning("Couldn't take out the blueprint " + design.File + " - it's the only " + GroupOf(design) + " blueprint, and one is needed");
			}
		}

		/// <summary>
		/// Lists the names taken out that no design has
		/// </summary>
		/// <param name="paths">Every design's path, tidied</param>
		/// <returns>The names</returns>
		public static List<string> Unknown(List<string> paths)
		{
			return(names.FindAll((string name) => !paths.Exists((string path) => Matches(name, path))));
		}
	}
}
