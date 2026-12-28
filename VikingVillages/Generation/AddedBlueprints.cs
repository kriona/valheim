using System.Collections.Generic;
using System.IO;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The village designs other mods and content packs add (see VikingApi.AddBlueprints and ContentPacks), read from
	/// their folders on disk and built along with the mod's own
	/// </summary>
	/// <remarks>
	/// A village builds one design from every station folder its biome has, so an added design only joins the folders the
	/// mod has designs of its own in - in a folder of any other name, it would take a house's place in every village
	/// </remarks>
	internal static class AddedBlueprints
	{
		/// <summary>
		/// What a folder's designs are found by
		/// </summary>
		private const string FilePattern = "*.blueprint";

		/// <summary>
		/// The folders, in the order they were added, each laid out like the mod's Blueprints\Villages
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
			VillageBlueprints.ForgetVillages();
			return(null);
		}

		/// <summary>
		/// Lists the designs in a folder, at any depth
		/// </summary>
		/// <param name="folder">The folder's full path</param>
		/// <returns>Their paths, in name order</returns>
		private static List<string> Files(string folder)
		{
			List<string> files = new List<string>(Directory.GetFiles(folder, FilePattern, SearchOption.AllDirectories));
			files.Sort(System.StringComparer.OrdinalIgnoreCase);
			return(files);
		}

		/// <summary>
		/// Reads the designs in every folder added
		/// </summary>
		/// <param name="failed">Told of each file that can't be read, and why</param>
		/// <returns>The designs, each noting the folder it's from</returns>
		public static List<VillageBlueprints.Design> Read(System.Action<string, System.Exception> failed)
		{
			List<VillageBlueprints.Design> read = new List<VillageBlueprints.Design>();
			foreach (string folder in folders)
			{
				read.AddRange(ReadFolder(folder, failed));
			}
			return(read);
		}

		/// <summary>
		/// Reads the designs in a folder
		/// </summary>
		/// <param name="folder">The folder's full path</param>
		/// <param name="failed">Told of each file that can't be read, and why</param>
		/// <returns>The designs</returns>
		internal static List<VillageBlueprints.Design> ReadFolder(string folder, System.Action<string, System.Exception> failed)
		{
			List<VillageBlueprints.Design> read = new List<VillageBlueprints.Design>();
			foreach (string file in Files(folder))
			{
				try
				{
					string relative = file.Substring(folder.Length).Replace('\\', '/').TrimStart('/');
					VillageBlueprints.Design design = VillageBlueprints.ReadVillage(relative, File.ReadAllLines(file));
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
