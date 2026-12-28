using System.Collections.Generic;
using System.IO;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The village and city designs other mods and content packs add (see VikingApi.AddBlueprints and ContentPacks), read
	/// from their folders on disk and built along with the mod's own. A folder's city designs are in its Cities folder
	/// </summary>
	/// <remarks>
	/// A village builds one design from every station folder its biome has, so an added design only joins the folders the
	/// mod has its own designs in - in a folder of any other name, it would take a house's place in every village. A city
	/// has a plot for every kind of building, so a design of a new kind is built in each
	/// </remarks>
	internal static class AddedBlueprints
	{
		/// <summary>
		/// What a folder's designs are found by
		/// </summary>
		private const string FilePattern = "*.blueprint";

		/// <summary>
		/// The folders, in the order they were added, each laid out like the mod's Blueprints\Villages, with a Cities folder
		/// laid out like its Blueprints\Cities
		/// </summary>
		private static readonly List<string> folders = new List<string>();

		/// <summary>
		/// Adds a folder of designs
		/// </summary>
		/// <param name="folder">The folder's path</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public static string Add(string folder)
		{
			if (string.IsNullOrEmpty(folder))
			{
				return("no folder was given");
			}
			if (!Directory.Exists(folder))
			{
				return("there's no such folder");
			}
			string path = Path.GetFullPath(folder).TrimEnd('\\', '/');
			if (folders.Contains(path))
			{
				return("it's already added");
			}
			if (Files(path).Count == 0)
			{
				return("there are no .blueprint files in it");
			}
			folders.Add(path);
			VillageBlueprints.Forget();
			return(null);
		}

		/// <summary>
		/// Gets a design's path in the folder it's from
		/// </summary>
		/// <param name="folder">The folder's full path</param>
		/// <param name="file">The design's full path</param>
		/// <returns>The path with forward slashes, like Meadows/Houses/My_House_A_1.blueprint</returns>
		private static string Relative(string folder, string file)
		{
			return(file.Substring(folder.Length).Replace('\\', '/').TrimStart('/'));
		}

		/// <summary>
		/// Checks whether a design is a city's
		/// </summary>
		/// <param name="relative">Its path in the folder it's from (see Relative)</param>
		/// <returns>True when it's in the Cities folder</returns>
		internal static bool IsCitys(string relative)
		{
			return(relative.StartsWith(VillageBlueprints.CitiesFolder + "/", System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Lists where every added design is among the blueprints, for finding one by name (see RemovedBlueprints)
		/// </summary>
		/// <returns>The paths, like Cities/Plains/Gate2.blueprint</returns>
		public static List<string> Paths()
		{
			List<string> paths = new List<string>();
			foreach (string folder in folders)
			{
				foreach (string file in Files(folder))
				{
					string relative = Relative(folder, file);
					paths.Add(IsCitys(relative) ? relative : VillageBlueprints.VillagesFolder + "/" + relative);
				}
			}
			return(paths);
		}

		/// <summary>
		/// Names the added city designs, for comparing with the server's as a player joins - every game lays a city out
		/// from its designs. A design with other pieces than another of the same name has another number after it
		/// </summary>
		/// <returns>The names, like "the Plains blueprint Chapel (3f9a1c07)"</returns>
		public static List<string> CityNames()
		{
			if (folders.Count == 0)
			{
				return(new List<string>());
			}
			return(NamesOf(VillageBlueprints.All(VillageBlueprints.CitiesFolder)));
		}

		/// <summary>
		/// Names the added designs of a list that are for a kind of city there is (see CityNames)
		/// </summary>
		/// <param name="designs">The city designs</param>
		/// <returns>The names</returns>
		internal static List<string> NamesOf(List<VillageBlueprints.Design> designs)
		{
			List<string> names = new List<string>();
			foreach (CityKind city in CityKind.All)
			{
				foreach (VillageBlueprints.Design design in CityDesigns.Of(city, designs))
				{
					if (design.AddedFrom != null)
					{
						names.Add("the " + city.Folder + " blueprint " + CityPicks.NameIn(design.Id) + " (" + design.Id.Substring(CityPicks.NameIn(design.Id).Length + 1) + ")");
					}
				}
			}
			return(names);
		}

		/// <summary>
		/// Lists the designs in a folder, at any depth
		/// </summary>
		/// <param name="folder">The folder's full path</param>
		/// <returns>Their paths, in name order</returns>
		internal static List<string> Files(string folder)
		{
			List<string> files = new List<string>(Directory.GetFiles(folder, FilePattern, SearchOption.AllDirectories));
			files.Sort(System.StringComparer.OrdinalIgnoreCase);
			return(files);
		}

		/// <summary>
		/// Reads the villages' or the cities' designs in every folder added
		/// </summary>
		/// <param name="cities">True for the cities', false for the villages'</param>
		/// <param name="failed">Told of each file that can't be read, and why</param>
		/// <returns>The designs, each noting the folder it's from, without a city design two folders both have</returns>
		public static List<VillageBlueprints.Design> Read(bool cities, System.Action<string, System.Exception> failed)
		{
			List<VillageBlueprints.Design> read = new List<VillageBlueprints.Design>();
			foreach (string folder in folders)
			{
				read.AddRange(ReadFolder(folder, cities, failed).FindAll((VillageBlueprints.Design design) => !cities || !read.Exists((VillageBlueprints.Design other) => other.Id == design.Id && other.City == design.City)));
			}
			return(read);
		}

		/// <summary>
		/// Reads the villages' or the cities' designs in a folder
		/// </summary>
		/// <param name="folder">The folder's full path</param>
		/// <param name="cities">True for the cities', false for the villages'</param>
		/// <param name="failed">Told of each file that can't be read, and why</param>
		/// <returns>The designs</returns>
		internal static List<VillageBlueprints.Design> ReadFolder(string folder, bool cities, System.Action<string, System.Exception> failed)
		{
			List<VillageBlueprints.Design> read = new List<VillageBlueprints.Design>();
			foreach (string file in Files(folder))
			{
				string relative = Relative(folder, file);
				if (IsCitys(relative) != cities)
				{
					continue;
				}
				try
				{
					string[] lines = File.ReadAllLines(file);
					VillageBlueprints.Design design = (cities ? VillageBlueprints.ReadCity(relative, lines) : VillageBlueprints.ReadVillage(relative, lines));
					if (cities)
					{
						string problem = NameProblem(design.Id);
						if (problem != null)
						{
							failed(file, new System.FormatException(problem));
							continue;
						}
						design.Id = CityPicks.IdOf(design.Id, lines);
					}
					design.AddedFrom = folder;
					read.Add(design);
				}
				catch (System.Exception e)
				{
					failed(file, e);
				}
			}
			return(read);
		}

		/// <summary>
		/// Works out why a city design can't go by its file name, which is kept with each city built from it
		/// </summary>
		/// <param name="name">The file name, without its extension</param>
		/// <returns>Why, or null when it can</returns>
		internal static string NameProblem(string name)
		{
			foreach (char letter in name)
			{
				if (!char.IsLetterOrDigit(letter) && letter != '_' && letter != '-' && letter != ' ')
				{
					return("its name can only have letters, numbers, spaces, _ and -");
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out why a city can't use an added design, once the pieces of every design have been looked up - its
		/// folder isn't a kind of city's, or it's one of a kind the mod has its own of and lacks what the Vikings use in
		/// all of those: a crafting station, a bed or chest for each they have, a way in, or its place in the walls
		/// </summary>
		/// <param name="design">The added design, with its ground markers in it</param>
		/// <param name="designs">Every city design</param>
		/// <param name="isDoor">Checks whether a design's piece is a door</param>
		/// <returns>Why, or null when cities can use it</returns>
		internal static string CityProblem(VillageBlueprints.Design design, List<VillageBlueprints.Design> designs, System.Predicate<VillageBlueprints.Part> isDoor)
		{
			if (!System.Array.Exists(CityKind.All, (CityKind city) => string.Equals(city.Folder, design.City, System.StringComparison.OrdinalIgnoreCase)))
			{
				return((design.City.Length > 0) ? "there's no city called " + design.City : "it isn't in a city's folder, like Plains");
			}
			string kind = CityPicks.KindOf(CityDesigns.NameOf(design));
			List<VillageBlueprints.Design> own = designs.FindAll((VillageBlueprints.Design other) => other.AddedFrom == null && other.Usable && string.Equals(other.City, design.City, System.StringComparison.OrdinalIgnoreCase) && CityPicks.KindOf(CityDesigns.NameOf(other)) == kind);
			if (own.Count == 0)
			{
				return(null);
			}
			foreach (string station in own[0].Stations)
			{
				if (!design.Stations.Contains(station) && own.TrueForAll((VillageBlueprints.Design other) => other.Stations.Contains(station)))
				{
					return("it has no " + station + ", which a " + kind + " needs");
				}
			}
			int beds = Least(own, (VillageBlueprints.Design other) => other.Beds);
			if (design.Beds < beds)
			{
				return("it has " + design.Beds + " beds, and a " + kind + " needs " + beds);
			}
			int chests = Least(own, (VillageBlueprints.Design other) => CityStock.StandingChests(other).Count);
			if (CityStock.StandingChests(design).Count < chests)
			{
				return("it has " + CityStock.StandingChests(design).Count + " chests for the Vikings' things, and a " + kind + " needs " + chests);
			}
			if (design.Doors == 0 && Least(own, (VillageBlueprints.Design other) => other.Doors) > 0)
			{
				return("it has no door, which a " + kind + " needs");
			}
			if (kind == CityDesigns.GateName)
			{
				foreach (string piece in new[] { CityGates.DarkwoodGatePrefab, CityGates.DrawbridgePrefab })
				{
					System.Predicate<VillageBlueprints.Design> has = (VillageBlueprints.Design other) => other.Parts.Exists((VillageBlueprints.Part part) => part.Prefab == piece);
					if (!has(design) && own.TrueForAll(has))
					{
						return("it has no " + piece + ", which a " + kind + " needs");
					}
				}
			}
			bool fits = (CityDesigns.Measures(design, kind, isDoor) || !own.Exists((VillageBlueprints.Design other) => CityDesigns.Measures(other, kind, isDoor)));
			return(fits ? null : "it doesn't have the double walls a " + kind + " needs to stand in the city's walls");
		}

		/// <summary>
		/// Finds the least of something the mod's own designs have
		/// </summary>
		/// <param name="own">The designs, at least one</param>
		/// <param name="count">Counts it in a design</param>
		/// <returns>The least</returns>
		private static int Least(List<VillageBlueprints.Design> own, System.Func<VillageBlueprints.Design, int> count)
		{
			int least = int.MaxValue;
			foreach (VillageBlueprints.Design design in own)
			{
				least = System.Math.Min(least, count(design));
			}
			return(least);
		}

		/// <summary>
		/// Works out why a village can't use an added design, once the pieces of every design have been looked up - the
		/// biome's folder isn't a biome's, the mod has no designs in that folder of the biome, or a station building is
		/// missing a crafting station all of the mod's own have, which the village would then go without
		/// </summary>
		/// <param name="design">The added design, in a biome's folder</param>
		/// <param name="designs">Every village design</param>
		/// <returns>Why, or null when villages can use it</returns>
		internal static string Problem(VillageBlueprints.Design design, List<VillageBlueprints.Design> designs)
		{
			if (!System.Array.Exists(VikingGear.Biomes, (BiomeGear gear) => BlueprintPlan.FolderIsBiome(design.Biome, gear.Biome.ToString())))
			{
				return("there's no biome called " + design.Biome);
			}
			if (string.Equals(design.Kind, BlueprintPlan.HousesFolder, System.StringComparison.OrdinalIgnoreCase))
			{
				return(null);
			}
			if (BlueprintPlan.InBiomeFolder(design.Kind))
			{
				return("bonfires and windmills can't be added");
			}
			List<VillageBlueprints.Design> own = designs.FindAll((VillageBlueprints.Design other) => other.AddedFrom == null && other.Usable && BlueprintPlan.FolderIsBiome(design.Biome, other.Biome.Replace(" ", "")) && string.Equals(other.Kind, design.Kind, System.StringComparison.OrdinalIgnoreCase));
			if (own.Count == 0)
			{
				return(design.Biome + " villages have no " + design.Kind + " building");
			}
			foreach (string station in own[0].Stations)
			{
				if (!design.Stations.Contains(station) && own.TrueForAll((VillageBlueprints.Design other) => other.Stations.Contains(station)))
				{
					return("it has no " + station + ", which a " + design.Kind + " building needs");
				}
			}
			return(null);
		}
	}
}
