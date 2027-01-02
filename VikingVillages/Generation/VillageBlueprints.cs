using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Designs saved as blueprints - the houses village farms are built with alongside the game's own farmhouses, and
	/// the city's buildings
	/// </summary>
	/// <remarks>
	/// The designs are carried in the mod's DLL, embedded from the .blueprint files in the project's Blueprints folder:
	/// those in Blueprints\Villages are village farmhouses, and those in Blueprints\Cities the city's buildings. Each is
	/// the text format PlanBuild and Infinity Hammer save, a few header lines then one line per piece after #Pieces,
	/// its fields split by ';': prefab, category, position x, y and z, rotation x, y, z and w, its text in quotes, like
	/// a sign's, and more this ignores.
	/// Snap points, terrain and the other sections are skipped, and so are PlanBuild's markers. A design is laid out
	/// around the middle of its pieces, with its lowest piece standing on the ground, so it doesn't matter where its
	/// blueprint's center was. A village house with no door isn't used, since the vikings couldn't get in
	/// </remarks>
	internal static class VillageBlueprints
	{
		/// <summary>
		/// The farm generator's ZDO key for where its blueprint houses stand, so they're left as they're designed rather
		/// than furnished
		/// </summary>
		public static readonly int HousesKey = "kriona.VikingVillages.villageBlueprintHouses".GetStableHashCode();

		/// <summary>
		/// The farm generator's ZDO key for where those of its blueprint houses that are raised stand, which have no
		/// floors on the ground to level or paint under (see Design.Raised)
		/// </summary>
		public static readonly int RaisedHousesKey = "kriona.VikingVillages.villageBlueprintRaisedHouses".GetStableHashCode();

		/// <summary>
		/// The farm generator's ZDO key for the height the ground is dug to under those of its blueprint houses that keep
		/// room under their floors, by the house's middle (see Design.Gap)
		/// </summary>
		public static readonly int HouseGroundsKey = "kriona.VikingVillages.villageBlueprintHouseGrounds".GetStableHashCode();

		/// <summary>
		/// The farm generator's ZDO key for how many beds each of its blueprint houses has, which is how many vikings it's
		/// home to (see BedsPoint)
		/// </summary>
		public static readonly int HouseBedsKey = "kriona.VikingVillages.villageBlueprintHouseBeds".GetStableHashCode();

		/// <summary>
		/// The farm generator's ZDO key for the crafting stations a village built from blueprints has, by prefab and split
		/// by commas - those of its station buildings, the only ones it gets - set only on a village built from blueprints
		/// </summary>
		public static readonly int StationsKey = "kriona.VikingVillages.villageBlueprintStations".GetStableHashCode();

		/// <summary>
		/// The farm generator's ZDO key for the station upgrades left out of its blueprint buildings that its vikings
		/// build later, noted among the village's pieces as missing once they're noted (see VillageRecords)
		/// </summary>
		public static readonly int LeftOutKey = "kriona.VikingVillages.villageBlueprintLeftOut".GetStableHashCode();

		/// <summary>
		/// On a design's fire that stands on the ground rather than a floor, that it does, so it's set on the ground again
		/// once the village's ground is laid out (see VillageSupport.SettleFires)
		/// </summary>
		internal static readonly int GroundFireKey = "kriona.VikingVillages.villageGroundFire".GetStableHashCode();

		/// <summary>
		/// The starts of the names of the fireplaces that are a design's fires - set on the ground when they aren't on a
		/// floor - rather than hearths and lights, like torches, sconces and braziers, which stand where the design puts
		/// them
		/// </summary>
		private static readonly string[] FireNames = { "fire_pit", BonfirePrefab };

		/// <summary>
		/// The bonfire's prefab, which a biome's bonfire design has to have (see BonfireFor)
		/// </summary>
		private const string BonfirePrefab = "bonfire";

		/// <summary>
		/// The folders under Blueprints the designs come from - the houses village farms are built with, and the city's
		/// buildings
		/// </summary>
		public const string VillagesFolder = "Villages";
		public const string CitiesFolder = "Cities";

		/// <summary>
		/// The start of the name every blueprint embedded in the DLL has, before its folder, and the end of it
		/// </summary>
		private const string ResourcePrefix = "Blueprints/";
		internal const string ResourceExtension = ".blueprint";

		/// <summary>
		/// The start of the names of PlanBuild's markers - its center, snap point and terrain pieces - which aren't
		/// built
		/// </summary>
		internal const string MarkerPrefix = "piece_bp";

		/// <summary>
		/// How far past the pieces' own spots a design's footprint reaches, in meters, since a piece's spot is its middle
		/// or its foot rather than its edge
		/// </summary>
		internal const float FootprintMargin = 1f;

		/// <summary>
		/// How near a house has to stand to where a blueprint house was built to be that house, in meters
		/// </summary>
		private const float MatchDistance = 1f;

		/// <summary>
		/// A piece of a design - its prefab, and where it stands and which way it faces from the design's middle
		/// </summary>
		public class Part
		{
			public string Prefab;
			public Vector3 Position;
			public Quaternion Rotation;
			public GameObject Resolved;

			/// <summary>
			/// Whether it's a fire - a campfire or bonfire, never a hearth, torch, sconce or brazier (see IsFireName) - and
			/// for a fire, whether it stands on one of the design's floors, rather than on the ground
			/// </summary>
			public bool IsFire;
			public bool OnFloor;

			/// <summary>
			/// For a station upgrade, the prefab of the station it upgrades, or null
			/// </summary>
			public string UpgradeOf;

			/// <summary>
			/// The text saved with it, like a sign's, or ""
			/// </summary>
			public string Text = "";

			/// <summary>
			/// For a piece of a mirrored design, the piece it mirrors, or null (see BlueprintMirror)
			/// </summary>
			public Part Drawn;
		}

		/// <summary>
		/// A design read from a blueprint
		/// </summary>
		public class Design
		{
			public string Name;
			public string File;
			public List<Part> Parts = new List<Part>();

			/// <summary>
			/// For a village design, its biome's folder, like Meadows, and its folder in that, like Houses or Workbench,
			/// or null when it's in neither
			/// </summary>
			public string Biome;
			public string Kind;

			/// <summary>
			/// For a city design, the folder of the kind of city it's for, like Plains, or null for a village's
			/// </summary>
			public string City;

			/// <summary>
			/// For a city design, what a city's picks call it (see CityPicks) - its file name without the extension, and
			/// for one another mod or a content pack added, what's in it too, so two of the same name are told apart
			/// </summary>
			public string Id;

			/// <summary>
			/// For a design another mod or a content pack added, the folder it was read from, or null for one of the mod's
			/// own (see AddedBlueprints)
			/// </summary>
			public string AddedFrom;

			/// <summary>
			/// Whether another mod or a content pack took it out, so nothing new is built with it (see RemovedBlueprints)
			/// </summary>
			public bool TakenOut;

			/// <summary>
			/// Its tier, the letter its file name ends with (see BlueprintPlan), or '\0'
			/// </summary>
			public char Tier;

			/// <summary>
			/// The prefabs of the crafting stations in it
			/// </summary>
			public List<string> Stations = new List<string>();

			/// <summary>
			/// Half the size of its footprint across and deep, in meters, before it's turned
			/// </summary>
			public Vector2 Half;

			/// <summary>
			/// Which way its doors face out from its middle, before it's turned, and how many it has
			/// </summary>
			public Vector3 DoorDirection = Vector3.forward;

			/// <summary>
			/// Which way its beehives lie from its middle, before it's turned, or zero when it has none or they're spread
			/// around it - for a city laying it out with open ground on that side (see CityLayout.TowardOpenGround)
			/// </summary>
			public Vector3 HiveDirection;
			public int Doors;
			public int Beds;
			public int Chests;

			/// <summary>
			/// What's wrong with it, for the vv_blueprints command
			/// </summary>
			public List<string> Problems = new List<string>();

			/// <summary>
			/// Whether it's built - a village design has pieces, a door, a tier and is in a biome's folder, and a city
			/// building has pieces
			/// </summary>
			public bool Usable;

			/// <summary>
			/// Whether its pieces have been looked up in the game
			/// </summary>
			public bool Checked;

			/// <summary>
			/// For a city's design, whether its ground markers have been taken out (see CityDesigns.TakeGroundMarkers)
			/// </summary>
			public bool GroundMarked;

			/// <summary>
			/// For a city's design, the 1x1 wood floors taken out of its ground marker layer, each marking a square of
			/// ground painted dirt (see CityDesigns.TakeGroundMarkers)
			/// </summary>
			public List<Part> DirtMarkers = new List<Part>();

			/// <summary>
			/// For a city's design, the 1x1 wood floors taken out of its ground marker layer with a 1x1 grausten floor
			/// under them, each marking a square of ground paved (see CityDesigns.TakeGroundMarkers)
			/// </summary>
			public List<Part> PavedMarkers = new List<Part>();

			/// <summary>
			/// For a village's design, whether it's raised, like a Swamp house on stilts - standing on its lowest piece,
			/// with no floors on the ground (see StandRaised)
			/// </summary>
			public bool Raised;

			/// <summary>
			/// For a raised design, how far its lowest floor stands above its base, in meters
			/// </summary>
			public float Lift;

			/// <summary>
			/// How far under its floors a design has the ground dug, in meters (see BlueprintPlan.GroundGap) - 0 for one
			/// with the ground right under them
			/// </summary>
			public float Gap;

			/// <summary>
			/// For a mirrored design, the design it mirrors, or null (see BlueprintMirror)
			/// </summary>
			public Design Drawn;
		}

		/// <summary>
		/// The designs read from each folder, by the folder's name
		/// </summary>
		private static readonly Dictionary<string, List<Design>> designs = new Dictionary<string, List<Design>>();

		/// <summary>
		/// Forgets the designs, so they're read again with those of a folder just added (see AddedBlueprints) and without
		/// those just taken out (see RemovedBlueprints)
		/// </summary>
		public static void Forget()
		{
			designs.Clear();
			CityDesigns.Forget();
		}

		/// <summary>
		/// Lists every design in a folder, reading them the first time, and finding their pieces once the game has its
		/// prefabs
		/// </summary>
		/// <param name="folder">VillagesFolder or CitiesFolder</param>
		/// <returns>The designs</returns>
		public static List<Design> All(string folder)
		{
			if (!designs.TryGetValue(folder, out List<Design> list))
			{
				list = Load(folder);
				designs[folder] = list;
			}
			if (ZNetScene.instance != null)
			{
				bool looked = false;
				foreach (Design design in list)
				{
					if (!design.Checked)
					{
						Resolve(design, folder == VillagesFolder);
						looked = true;
					}
				}
				if (looked)
				{
					CheckAdded(list);
					RemovedBlueprints.TakeOut(list);
				}
			}
			return(list);
		}

		/// <summary>
		/// Leaves out the added designs villages or cities can't use (see AddedBlueprints.Problem and CityProblem), and
		/// logs what's wrong with each added design, for whoever made it
		/// </summary>
		/// <param name="list">Every village design or every city design, their pieces looked up</param>
		private static void CheckAdded(List<Design> list)
		{
			foreach (Design design in list)
			{
				if (design.AddedFrom == null)
				{
					continue;
				}
				string problem = null;
				if (design.Usable)
				{
					problem = ((design.City != null) ? AddedBlueprints.CityProblem(design, list, CityDesigns.IsDoor) : AddedBlueprints.Problem(design, list));
				}
				if (problem != null)
				{
					design.Problems.Add(problem + " - not used");
					design.Usable = false;
				}
				if (design.Problems.Count > 0)
				{
					Plugin.Log.LogWarning("The added blueprint " + design.File + " from " + design.AddedFrom + ": " + string.Join(", ", design.Problems));
				}
			}
		}

		/// <summary>
		/// Lists the usable designs a village of a biome is built with - its station buildings, a list for each station
		/// folder, its cookhouse first and the rest in name order (see BlueprintPlan.StationOrder), and its houses, which
		/// are the Meadows' when the mod has none for the biome, with any added for it (see AddedBlueprints). A biome past
		/// the Meadows with no cookhouse of its own borrows those of the hardest easier biome that has one
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="stationFolders">Set to the designs of each station folder</param>
		/// <param name="houses">Set to the house designs</param>
		/// <returns>False when the biome has no usable designs, or the game has no prefabs yet</returns>
		public static bool ForBiome(Heightmap.Biome biome, out List<List<Design>> stationFolders, out List<Design> houses)
		{
			stationFolders = new List<List<Design>>();
			houses = new List<Design>();
			if (ZNetScene.instance == null)
			{
				return(false);
			}
			SortedDictionary<string, List<Design>> byKind = new SortedDictionary<string, List<Design>>(System.StringComparer.OrdinalIgnoreCase);
			foreach (Design design in All(VillagesFolder))
			{
				if (!design.Usable || !BlueprintPlan.FolderIsBiome(design.Biome, biome.ToString()) || BlueprintPlan.InBiomeFolder(design.Kind))
				{
					continue;
				}
				if (string.Equals(design.Kind, BlueprintPlan.HousesFolder, System.StringComparison.OrdinalIgnoreCase))
				{
					houses.Add(design);
					continue;
				}
				if (!byKind.TryGetValue(design.Kind, out List<Design> kind))
				{
					kind = new List<Design>();
					byKind[design.Kind] = kind;
				}
				kind.Add(design);
			}
			if (!byKind.ContainsKey(BlueprintPlan.CookhouseFolder) && biome != Heightmap.Biome.Meadows)
			{
				List<Design> borrowed = BorrowedCookhouses(biome);
				if (borrowed.Count > 0)
				{
					byKind[BlueprintPlan.CookhouseFolder] = borrowed;
				}
			}
			foreach (string kind in BlueprintPlan.StationOrder(byKind.Keys))
			{
				stationFolders.Add(byKind[kind]);
			}
			if (!houses.Exists((Design design) => design.AddedFrom == null) && biome != Heightmap.Biome.Meadows)
			{
				foreach (Design design in All(VillagesFolder))
				{
					if (design.Usable && BlueprintPlan.FolderIsBiome(design.Biome, Heightmap.Biome.Meadows.ToString()) && string.Equals(design.Kind, BlueprintPlan.HousesFolder, System.StringComparison.OrdinalIgnoreCase))
					{
						houses.Add(design);
					}
				}
			}
			return(houses.Count > 0 || stationFolders.Count > 0);
		}

		/// <summary>
		/// Finds the cookhouses a biome with none of its own borrows - the usable designs in the Cookhouse folder of the
		/// hardest biome easier than it that has any
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <returns>The designs, none when no easier biome has a cookhouse</returns>
		private static List<Design> BorrowedCookhouses(Heightmap.Biome biome)
		{
			List<Design> borrowed = new List<Design>();
			for (int easier = VikingGear.IndexOf(biome) - 1; easier > 0 && borrowed.Count == 0; easier--)
			{
				string name = VikingGear.Get(easier).Biome.ToString();
				foreach (Design design in All(VillagesFolder))
				{
					if (design.Usable && BlueprintPlan.FolderIsBiome(design.Biome, name) && string.Equals(design.Kind, BlueprintPlan.CookhouseFolder, System.StringComparison.OrdinalIgnoreCase))
					{
						borrowed.Add(design);
					}
				}
			}
			return(borrowed);
		}

		/// <summary>
		/// Finds the design a village of a biome builds its bonfire with - the usable Bonfire.blueprint in the biome's
		/// folder (see BlueprintPlan.BonfireFile)
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <returns>The design, or null when the biome has none, or the game has no prefabs yet</returns>
		public static Design BonfireFor(Heightmap.Biome biome)
		{
			if (ZNetScene.instance == null)
			{
				return(null);
			}
			return(InBiomeFolder(biome, BlueprintPlan.BonfireKind));
		}

		/// <summary>
		/// Finds the design a village of a biome builds its windmill with - the usable Windmill.blueprint in the biome's
		/// folder (see BlueprintPlan.WindmillFile), or else that of the hardest easier biome that has one
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <returns>The design, or null when neither the biome nor an easier one has one, or the game has no prefabs
		/// yet</returns>
		public static Design WindmillFor(Heightmap.Biome biome)
		{
			if (ZNetScene.instance == null)
			{
				return(null);
			}
			Design found = null;
			for (int index = VikingGear.IndexOf(biome); index >= 0 && found == null; index--)
			{
				found = InBiomeFolder(VikingGear.Get(index).Biome, BlueprintPlan.WindmillKind);
			}
			return(found);
		}

		/// <summary>
		/// Finds a biome's usable design of a kind that stands in the biome's own folder, like its bonfire (see
		/// BlueprintPlan.InBiomeFolder)
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="kind">BlueprintPlan.BonfireKind or WindmillKind</param>
		/// <returns>The design, or null when the biome has none</returns>
		private static Design InBiomeFolder(Heightmap.Biome biome, string kind)
		{
			return(All(VillagesFolder).Find((Design design) => design.Usable && string.Equals(design.Kind, kind, System.StringComparison.OrdinalIgnoreCase) && BlueprintPlan.FolderIsBiome(design.Biome, biome.ToString())));
		}

		/// <summary>
		/// Adds the vv_blueprints command to the console, which lists the village house and city designs
		/// </summary>
		public static void RegisterCommand()
		{
			new Terminal.ConsoleCommand("vv_blueprints", "- lists the blueprints Viking Villages builds village houses and city buildings with", RunCommand);
		}

		/// <summary>
		/// Runs the vv_blueprints command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void RunCommand(Terminal.ConsoleEventArgs args)
		{
			if (ZNetScene.instance == null)
			{
				args.Context.AddString("Load a world first - the blueprints' pieces are looked up in the game");
				return;
			}
			ListDesigns(args.Context, All(VillagesFolder), "village house");
			ListDesigns(args.Context, All(CitiesFolder), "city building");
		}

		/// <summary>
		/// Writes a folder's designs to the console for the vv_blueprints command, each with its pieces, size, doors,
		/// beds and chests, and anything wrong with it
		/// </summary>
		/// <param name="context">The console</param>
		/// <param name="list">The designs</param>
		/// <param name="kind">What they're built as, for the heading</param>
		private static void ListDesigns(Terminal context, List<Design> list, string kind)
		{
			context.AddString(list.Count + " " + kind + " blueprints");
			foreach (Design design in list)
			{
				string size = (design.Half.x * 2f).ToString("F0") + "x" + (design.Half.y * 2f).ToString("F0") + "m";
				string where = ((design.Biome != null) ? design.Biome + "/" + design.Kind + ", tier " + ((design.Tier != '\0') ? design.Tier.ToString() : "none") + ", " : "");
				context.AddString(((design.Usable && !design.TakenOut) ? "  " : "  (not used) ") + design.Name + " - " + design.File + ": " + where + design.Parts.Count + " pieces, " + size + ", " + design.Doors + " doors, " + design.Beds + " beds, " + design.Chests + " chests");
				if (design.AddedFrom != null)
				{
					context.AddString("      added from " + design.AddedFrom);
				}
				foreach (string problem in design.Problems)
				{
					context.AddString("      " + problem);
				}
			}
		}

		/// <summary>
		/// Reads every design in a folder from the DLL, and those added after them
		/// </summary>
		/// <param name="folder">VillagesFolder or CitiesFolder</param>
		/// <returns>The designs, the DLL's in file name order</returns>
		private static List<Design> Load(string folder)
		{
			List<Design> loaded = new List<Design>();
			foreach (string name in ResourceNames(folder))
			{
				try
				{
					string path = name.Replace('\\', '/');
					if (folder == VillagesFolder)
					{
						loaded.Add(ReadVillage(path.Substring((ResourcePrefix + folder + "/").Length), ReadResource(name)));
						continue;
					}
					loaded.Add(ReadCity(path.Substring(ResourcePrefix.Length), ReadResource(name)));
				}
				catch (System.Exception e)
				{
					Plugin.Log.LogWarning("Couldn't read the blueprint " + name + ": " + e.Message);
				}
			}
			Plugin.Log.LogInfo("Read " + loaded.Count + " blueprints from " + ResourcePrefix + folder);
			List<Design> added = AddedBlueprints.Read(folder == CitiesFolder, (string file, System.Exception e) => Plugin.Log.LogWarning("Couldn't read the added blueprint " + file + ": " + e.Message));
			if (added.Count > 0)
			{
				Plugin.Log.LogInfo("Read " + added.Count + " blueprints added by other mods and content packs to " + folder);
				loaded.AddRange(added);
			}
			if (folder == VillagesFolder)
			{
				List<string> paths = AddedBlueprints.Paths();
				paths.AddRange(ResourceNames(VillagesFolder));
				paths.AddRange(ResourceNames(CitiesFolder));
				foreach (string name in RemovedBlueprints.Unknown(paths.ConvertAll(RemovedBlueprints.Tidy)))
				{
					Plugin.Log.LogWarning("Couldn't take out the blueprint " + name + " - there's none by that name");
				}
			}
			return(loaded);
		}

		/// <summary>
		/// Reads a city design from the lines of a blueprint, noting the kind of city it's for
		/// </summary>
		/// <param name="relative">Its path among the blueprints, like Cities/Plains/Gate.blueprint</param>
		/// <param name="lines">The blueprint's lines</param>
		/// <returns>The design</returns>
		internal static Design ReadCity(string relative, IEnumerable<string> lines)
		{
			string city = CityOf(ResourcePrefix + relative);
			Design design = Parse(relative, lines, city);
			design.City = city;
			design.Id = Path.GetFileNameWithoutExtension(relative);
			return(design);
		}

		/// <summary>
		/// Reads a village design from the lines of a blueprint, noting the folders it's in and standing it the way it's
		/// built
		/// </summary>
		/// <param name="relative">Its path in the villages' folder, like Meadows/Houses/Meadows_House_A_1.blueprint</param>
		/// <param name="lines">The blueprint's lines</param>
		/// <returns>The design</returns>
		internal static Design ReadVillage(string relative, IEnumerable<string> lines)
		{
			Design design = Parse(relative, lines);
			PlaceInFolders(design, relative);
			StandOnBlockFloor(design);
			StandRaised(design);
			return(design);
		}

		/// <summary>
		/// Reads which kind of city a city design is for, the folder it's in
		/// </summary>
		/// <param name="path">Its resource name with forward slashes, like Blueprints/Cities/Plains/Gate.blueprint</param>
		/// <returns>The folder, like Plains, or "" when it's in none</returns>
		internal static string CityOf(string path)
		{
			string relative = path.Substring((ResourcePrefix + CitiesFolder + "/").Length);
			int slash = relative.IndexOf('/');
			return((slash > 0) ? relative.Substring(0, slash) : "");
		}

		/// <summary>
		/// Stands a village design whose lowest floor is a block floor, like a Plains house's stone floor, on that floor's
		/// underside rather than its middle (see BlueprintPlan.BlockFloorDepth), so it sits on the ground the way it was
		/// built, with the ground meeting the floor's foot and the pieces around it, like its steps up to the door
		/// </summary>
		/// <param name="design">The design, laid out with its lowest floor at 0</param>
		internal static void StandOnBlockFloor(Design design)
		{
			Part lowest = null;
			foreach (Part part in design.Parts)
			{
				if (BlueprintPlan.IsFloor(part.Prefab) && (lowest == null || part.Position.y < lowest.Position.y))
				{
					lowest = part;
				}
			}
			float depth = ((lowest != null) ? BlueprintPlan.BlockFloorDepth(lowest.Prefab) : 0f);
			if (depth <= 0f)
			{
				return;
			}
			float lowestPiece = float.MaxValue;
			foreach (Part part in design.Parts)
			{
				part.Position.y += depth;
				lowestPiece = Mathf.Min(lowestPiece, part.Position.y);
			}
			design.Gap = BlueprintPlan.GroundGap(0f, lowestPiece);
		}

		/// <summary>
		/// Stands a raised village design, like a Swamp house on stilts, on its lowest piece rather than its lowest floor
		/// (see BlueprintPlan.IsRaised), noting it as raised
		/// </summary>
		/// <param name="design">The design, laid out with its lowest floor at 0</param>
		internal static void StandRaised(Design design)
		{
			float lowestFloor = float.MaxValue;
			float lowestPiece = float.MaxValue;
			float lowestClimb = float.MaxValue;
			foreach (Part part in design.Parts)
			{
				lowestPiece = Mathf.Min(lowestPiece, part.Position.y);
				if (BlueprintPlan.IsFloor(part.Prefab))
				{
					lowestFloor = Mathf.Min(lowestFloor, part.Position.y);
				}
				if (BlueprintPlan.IsClimb(part.Prefab))
				{
					lowestClimb = Mathf.Min(lowestClimb, part.Position.y);
				}
			}
			if (lowestFloor == float.MaxValue || !BlueprintPlan.IsRaised(lowestFloor, lowestPiece, lowestClimb))
			{
				return;
			}
			design.Raised = true;
			design.Lift = lowestFloor - lowestPiece;
			foreach (Part part in design.Parts)
			{
				part.Position.y -= lowestPiece;
			}
		}

		/// <summary>
		/// Notes which biome's folder and which folder in it a village design is in, and its tier, noting it as a problem
		/// when it's in no biome's folder or has no tier, which leaves it unused - but for a biome's bonfire or windmill,
		/// which has none
		/// </summary>
		/// <param name="design">The design</param>
		/// <param name="relative">Its path under Blueprints/Villages, like Meadows/Houses/Meadows_House_A_1.blueprint</param>
		internal static void PlaceInFolders(Design design, string relative)
		{
			if (BlueprintPlan.ReadFolders(relative, out string biome, out string kind))
			{
				design.Biome = biome;
				design.Kind = kind;
			}
			else
			{
				design.Problems.Add("not in a biome's Houses or station folder, like Meadows/Houses, nor its bonfire or windmill - not used");
			}
			if (BlueprintPlan.InBiomeFolder(design.Kind))
			{
				return;
			}
			design.Tier = BlueprintPlan.TierOf(design.File);
			if (design.Tier == '\0')
			{
				design.Problems.Add("its file name doesn't end with its tier and number, like House_A_1 - not used");
			}
		}

		/// <summary>
		/// Lists the blueprints embedded in the DLL from a folder under Blueprints
		/// </summary>
		/// <param name="folder">VillagesFolder or CitiesFolder</param>
		/// <returns>Their resource names, like Blueprints/Cities/Plains/Gate.blueprint, in name order</returns>
		internal static List<string> ResourceNames(string folder)
		{
			string prefix = ResourcePrefix + folder + "/";
			List<string> names = new List<string>();
			foreach (string name in typeof(Plugin).Assembly.GetManifestResourceNames())
			{
				// A build's folder separator ends up in the name, so a build on Windows gives Blueprints/Cities\Gate.blueprint
				string path = name.Replace('\\', '/');
				if (path.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase) && path.EndsWith(ResourceExtension, System.StringComparison.OrdinalIgnoreCase))
				{
					names.Add(name);
				}
			}
			names.Sort(System.StringComparer.OrdinalIgnoreCase);
			return(names);
		}

		/// <summary>
		/// Reads the lines of a blueprint embedded in the DLL
		/// </summary>
		/// <param name="name">Its resource name, from ResourceNames</param>
		/// <returns>Its lines</returns>
		internal static List<string> ReadResource(string name)
		{
			List<string> lines = new List<string>();
			using (Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream(name))
			{
				if (stream == null)
				{
					throw new FileNotFoundException("No embedded blueprint " + name);
				}
				using (StreamReader reader = new StreamReader(stream))
				{
					string line;
					while ((line = reader.ReadLine()) != null)
					{
						lines.Add(line);
					}
				}
			}
			return(lines);
		}

		/// <summary>
		/// Reads a design from the lines of a blueprint and lays its pieces out around its middle, on the ground - the
		/// piece lines after #Pieces, up to the next section, leaving out PlanBuild's markers
		/// </summary>
		/// <param name="file">The blueprint's file, whose name the design goes by unless the blueprint names it</param>
		/// <param name="lines">The blueprint's lines</param>
		/// <param name="city">For a city's blueprint, the folder of the kind of city it's for, like Plains, or null</param>
		/// <returns>The design</returns>
		internal static Design Parse(string file, IEnumerable<string> lines, string city = null)
		{
			Design design = new Design();
			design.File = Path.GetFileName(file);
			design.Name = Path.GetFileNameWithoutExtension(file);
			bool inPieces = false;
			int unreadable = 0;
			foreach (string raw in lines)
			{
				string line = raw.Trim();
				if (line.Length == 0)
				{
					continue;
				}
				if (line.StartsWith("#"))
				{
					if (line.StartsWith("#Name:"))
					{
						string name = line.Substring("#Name:".Length).Trim();
						if (name.Length > 0)
						{
							design.Name = name;
						}
					}
					inPieces = (line == "#Pieces");
					continue;
				}
				if (!inPieces)
				{
					continue;
				}
				Part part = ReadPart(line, city);
				if (part == null)
				{
					unreadable++;
					continue;
				}
				if (!part.Prefab.StartsWith(MarkerPrefix, System.StringComparison.OrdinalIgnoreCase))
				{
					design.Parts.Add(part);
				}
			}
			if (unreadable > 0)
			{
				design.Problems.Add(unreadable + " piece lines it couldn't read");
			}
			if (design.Parts.Count == 0)
			{
				design.Problems.Add("no pieces");
				return(design);
			}
			// Laid out around the middle of its footprint, its lowest floor on the ground, or its lowest piece when it has
			// no floor
			Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
			Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
			float lowestFloor = float.MaxValue;
			foreach (Part part in design.Parts)
			{
				min = Vector3.Min(min, part.Position);
				max = Vector3.Max(max, part.Position);
				if (BlueprintPlan.IsFloor(part.Prefab))
				{
					lowestFloor = Mathf.Min(lowestFloor, part.Position.y);
				}
			}
			Vector3 middle = new Vector3((min.x + max.x) / 2f, ((lowestFloor < float.MaxValue) ? lowestFloor : min.y), (min.z + max.z) / 2f);
			foreach (Part part in design.Parts)
			{
				part.Position -= middle;
			}
			if (lowestFloor < float.MaxValue)
			{
				design.Gap = BlueprintPlan.GroundGap(lowestFloor, min.y);
			}
			design.Half = new Vector2((max.x - min.x) / 2f + FootprintMargin, (max.z - min.z) / 2f + FootprintMargin);
			return(design);
		}

		/// <summary>
		/// Reads a piece line of a blueprint, reading the game's wards as Viking wards (see VikingWard.PrefabFor), so the
		/// world around them keeps running while a player is near (see WardSimulation)
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="city">For a city's blueprint, the folder of the kind of city it's for, like Plains, or null</param>
		/// <returns>The piece, or null when the line can't be read</returns>
		internal static Part ReadPart(string line, string city = null)
		{
			string[] fields = line.Split(';');
			if (fields.Length < 9 || fields[0].Trim().Length == 0)
			{
				return(null);
			}
			float[] numbers = new float[7];
			for (int i = 0; i < 7; i++)
			{
				// Older blueprints were saved with commas for decimal points
				if (!float.TryParse(fields[i + 2].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i]))
				{
					return(null);
				}
			}
			Quaternion rotation = new Quaternion(numbers[3], numbers[4], numbers[5], numbers[6]);
			float length = Mathf.Sqrt(rotation.x * rotation.x + rotation.y * rotation.y + rotation.z * rotation.z + rotation.w * rotation.w);
			if (length < 0.0001f)
			{
				return(null);
			}
			Part part = new Part();
			part.Prefab = VikingWard.PrefabFor(fields[0].Trim(), city);
			part.Position = new Vector3(numbers[0], numbers[1], numbers[2]);
			part.Rotation = new Quaternion(rotation.x / length, rotation.y / length, rotation.z / length, rotation.w / length);
			// The text after the rotation is saved in quotes, like a sign's "Birch"
			if (fields.Length > 9)
			{
				part.Text = fields[9].Trim().Trim('"');
			}
			return(part);
		}

		/// <summary>
		/// Finds what a blueprint's piece is built from - the game's prefab, or Dvergr Build Pieces' piece when the game has
		/// none by that name or has it as a prop no hammer builds
		/// </summary>
		/// <param name="prefabName">The piece's name in the blueprint</param>
		/// <returns>The prefab, for Place, or null when there's none</returns>
		internal static GameObject PieceFor(string prefabName)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			if (prefab != null && prefab.GetComponent<Piece>() != null)
			{
				return(prefab);
			}
			GameObject dvergr = DvergrPiecesLink.PieceFor(prefabName);
			return((dvergr != null) ? dvergr : prefab);
		}

		/// <summary>
		/// Finds the prefab of each of a design's pieces, leaving out those the game doesn't have or that aren't
		/// building pieces or reinforced grausten (see ReinforcedGrausten), works out which way its doors face and which
		/// side its beehives are on, and notes its fires, whether each stands on a floor, its crafting stations and their
		/// upgrades
		/// </summary>
		/// <param name="design">The design</param>
		/// <param name="village">Whether it's a village design, which isn't used without a door, a tier and a biome's
		/// folder, and should have a bed</param>
		private static void Resolve(Design design, bool village)
		{
			design.Checked = true;
			Dictionary<string, int> unknown = new Dictionary<string, int>();
			Dictionary<string, int> notPieces = new Dictionary<string, int>();
			List<Vector3> doors = new List<Vector3>();
			List<Vector3> hives = new List<Vector3>();
			List<Part> kept = new List<Part>();
			List<Part> floors = design.Parts.FindAll((Part part) => BlueprintPlan.IsFloor(part.Prefab));
			foreach (Part part in design.Parts)
			{
				GameObject prefab = PieceFor(part.Prefab);
				if (prefab == null)
				{
					unknown[part.Prefab] = (unknown.TryGetValue(part.Prefab, out int count) ? count : 0) + 1;
					continue;
				}
				if (prefab.GetComponent<Piece>() == null && !ReinforcedGrausten.Is(part.Prefab))
				{
					notPieces[part.Prefab] = (notPieces.TryGetValue(part.Prefab, out int count) ? count : 0) + 1;
					continue;
				}
				part.Resolved = prefab;
				kept.Add(part);
				if (prefab.GetComponent<Door>() != null)
				{
					design.Doors++;
					doors.Add(part.Position);
				}
				if (prefab.GetComponent<Beehive>() != null)
				{
					hives.Add(part.Position);
				}
				if (prefab.GetComponent<Bed>() != null)
				{
					design.Beds++;
				}
				if (prefab.GetComponent<Container>() != null)
				{
					design.Chests++;
				}
				if (prefab.GetComponent<Fireplace>() != null && IsFireName(part.Prefab))
				{
					part.IsFire = true;
					part.OnFloor = BlueprintPlan.OnFloor(part.Position, floors);
				}
				if (prefab.GetComponent<CraftingStation>() != null && !design.Stations.Contains(part.Prefab))
				{
					design.Stations.Add(part.Prefab);
				}
				StationExtension extension = prefab.GetComponent<StationExtension>();
				if (extension != null && extension.m_craftingStation != null)
				{
					part.UpgradeOf = extension.m_craftingStation.name;
				}
			}
			design.Parts = kept;
			foreach (KeyValuePair<string, int> entry in unknown)
			{
				design.Problems.Add("unknown prefab " + entry.Key + " x" + entry.Value + ", left out");
			}
			foreach (KeyValuePair<string, int> entry in notPieces)
			{
				design.Problems.Add(entry.Key + " x" + entry.Value + " isn't a building piece, left out");
			}
			if (design.Doors > 0)
			{
				design.DoorDirection = DoorDirection(doors);
			}
			design.HiveDirection = HiveDirection(hives);
			if (!village)
			{
				design.Usable = (design.Parts.Count > 0);
				return;
			}
			if (BlueprintPlan.IsBonfire(design.Kind))
			{
				design.Usable = (design.Biome != null && design.Parts.Exists((Part part) => part.IsFire && part.Prefab.StartsWith(BonfirePrefab, System.StringComparison.OrdinalIgnoreCase)));
				if (!design.Usable)
				{
					design.Problems.Add("no bonfire - not used");
				}
				return;
			}
			if (BlueprintPlan.IsWindmill(design.Kind))
			{
				design.Usable = (design.Biome != null && design.Parts.Exists((Part part) => part.Prefab == CropUse.WindmillPrefab));
				if (!design.Usable)
				{
					design.Problems.Add("no windmill - not used");
				}
				return;
			}
			if (design.Doors == 0)
			{
				design.Problems.Add("no door - not used, since the vikings couldn't get in");
			}
			if (design.Parts.Count > 0 && design.Beds == 0)
			{
				design.Problems.Add("no bed - its vikings sleep sitting up");
			}
			if (design.Kind != null && !string.Equals(design.Kind, BlueprintPlan.HousesFolder, System.StringComparison.OrdinalIgnoreCase) && design.Stations.Count == 0)
			{
				design.Problems.Add("no crafting station, though it's in the " + design.Kind + " folder");
			}
			design.Usable = (design.Parts.Count > 0 && design.Doors > 0 && design.Biome != null && design.Tier != '\0');
		}

		/// <summary>
		/// Checks whether a fireplace is one of a design's fires - a campfire or bonfire of any kind - by its prefab's
		/// name, rather than a hearth or a light like a torch, sconce or brazier
		/// </summary>
		/// <param name="prefab">The fireplace's prefab name</param>
		/// <returns>True when it's a fire</returns>
		internal static bool IsFireName(string prefab)
		{
			foreach (string name in FireNames)
			{
				if (prefab.StartsWith(name, System.StringComparison.OrdinalIgnoreCase))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out which way a design's doors face out from its middle, seen from above - toward where they are on
		/// the whole, or forward when they're spread evenly around it
		/// </summary>
		/// <param name="doors">Where its doors stand, around its middle</param>
		/// <returns>The direction, level and of length 1</returns>
		internal static Vector3 DoorDirection(List<Vector3> doors)
		{
			Vector3 sum = Vector3.zero;
			foreach (Vector3 door in doors)
			{
				sum += new Vector3(door.x, 0f, door.z);
			}
			return((sum.sqrMagnitude > 0.01f) ? sum.normalized : Vector3.forward);
		}

		/// <summary>
		/// How far from a design's middle its beehives stand on average, at least, for them to be on one side of it
		/// (see HiveDirection), in meters
		/// </summary>
		private const float HiveSideLeast = 1f;

		/// <summary>
		/// Works out which way a design's beehives lie from its middle, seen from above - toward where they are on the
		/// whole, or zero when it has none or they're spread around it
		/// </summary>
		/// <param name="hives">Where its beehives stand, around its middle</param>
		/// <returns>The direction, level and of length 1, or zero</returns>
		internal static Vector3 HiveDirection(List<Vector3> hives)
		{
			if (hives.Count == 0)
			{
				return(Vector3.zero);
			}
			Vector3 sum = Vector3.zero;
			foreach (Vector3 hive in hives)
			{
				sum += new Vector3(hive.x, 0f, hive.z);
			}
			return((sum.magnitude / hives.Count >= HiveSideLeast) ? sum.normalized : Vector3.zero);
		}

		/// <summary>
		/// Builds a design, as the farm it's in is generated - every piece made new, so at full health, and filled with
		/// fuel when it burns any (see VillageRecords.MarkBuilt), each fire not on a floor set on the ground where it
		/// stands and marked with GroundFireKey, and each station's upgrades from a biome before the village's, and each of
		/// the rest only one time in three (see BlueprintPlan.BuiltUpgrades) - but for a cauldron's, which are all built - and its Wood Dragon
		/// Adornments as a random adornment (see BlueprintPlan.RandomAdornment)
		/// </summary>
		/// <param name="design">The design</param>
		/// <param name="position">Where its middle stands, on the ground</param>
		/// <param name="rotation">Which way it's turned</param>
		/// <param name="mode">How the farm is being placed - a ghost placement saves its pieces without showing them</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes, which says how far its stations are
		/// upgraded</param>
		/// <returns>The upgrades left out that the village's vikings build later, as the pieces they'd be</returns>
		public static List<PieceRecord> Build(Design design, Vector3 position, Quaternion rotation, ZoneSystem.SpawnMode mode, int biome)
		{
			List<Part> leftOut = new List<Part>();
			Dictionary<string, HashSet<string>> keptUpgrades = new Dictionary<string, HashSet<string>>();
			Dictionary<string, List<Part>> byStation = new Dictionary<string, List<Part>>();
			foreach (Part part in design.Parts)
			{
				if (part.UpgradeOf == null)
				{
					continue;
				}
				if (!byStation.ContainsKey(part.UpgradeOf))
				{
					byStation[part.UpgradeOf] = new List<Part>();
					keptUpgrades[part.UpgradeOf] = new HashSet<string>();
				}
				byStation[part.UpgradeOf].Add(part);
			}
			foreach (KeyValuePair<string, List<Part>> station in byStation)
			{
				bool[] built = BlueprintPlan.BuiltUpgrades(station.Value.ConvertAll((Part part) => part.Prefab), biome, () => Random.value);
				// A cookhouse's cauldron cooks only the meals its level allows, so it's built with every extension its design has
				if (station.Key == VillageCooking.CauldronPrefab)
				{
					for (int i = 0; i < built.Length; i++)
					{
						built[i] = true;
					}
				}
				for (int i = 0; i < built.Length; i++)
				{
					if (built[i])
					{
						keptUpgrades[station.Key].Add(station.Value[i].Prefab);
					}
					else
					{
						leftOut.Add(station.Value[i]);
					}
				}
			}
			// Every Wood Dragon Adornment of the building is built as the same adornment, picked for it at random
			GameObject adornment = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(BlueprintPlan.PickAdornment(Random.value)) : null);
			foreach (Part part in design.Parts)
			{
				if (leftOut.Contains(part))
				{
					continue;
				}
				Vector3 spot = position + rotation * part.Position;
				bool groundFire = (part.IsFire && !part.OnFloor);
				if (groundFire)
				{
					spot.y = BlueprintPlan.FireHeight(VillageLayout.GroundHeight(spot));
				}
				GameObject prefab = ((part.Prefab == BlueprintPlan.RandomAdornment && adornment != null) ? adornment : part.Resolved);
				foreach (GameObject piece in Place(prefab, spot, rotation * part.Rotation))
				{
					ZNetView view = piece.GetComponent<ZNetView>();
					ZDO zdo = ((view != null) ? view.GetZDO() : null);
					if (groundFire && zdo != null)
					{
						zdo.Set(GroundFireKey, true);
					}
					// The generation is in its ghost window, so the piece's ZDO is saved and the object can go, the same as
					// the generator's own rooms - one of Dvergr Build Pieces' pieces is made from its ZDO, which the game
					// lists as loaded even then, so it's taken off the list
					if (mode == ZoneSystem.SpawnMode.Ghost)
					{
						if (zdo != null)
						{
							ZNetScene.instance.m_instances.Remove(zdo);
						}
						Object.Destroy(piece);
					}
				}
			}
			return(UpgradesToBuild(leftOut, keptUpgrades, position, rotation, biome));
		}

		/// <summary>
		/// Builds one of a design's pieces, new and undamaged, as the village's own, filled with fuel when it burns any
		/// (see VillageRecords.MarkBuilt) - left for the caller to take away in a ghost placement, once it's done with it
		/// </summary>
		/// <param name="prefab">The piece's prefab, or Dvergr Build Pieces' piece (see PieceFor)</param>
		/// <param name="spot">Where it stands</param>
		/// <param name="turn">How it's turned</param>
		/// <returns>The piece, both halves of one of Dvergr Build Pieces' curved walls, or none when that mod couldn't
		/// place it</returns>
		internal static GameObject[] Place(GameObject prefab, Vector3 spot, Quaternion turn)
		{
			GameObject[] pieces = ((ZNetScene.instance.GetPrefab(prefab.name) != null) ? new[] { Object.Instantiate(prefab, spot, turn) } : DvergrPiecesLink.Place(prefab.name, spot, turn));
			if (pieces == null)
			{
				Plugin.Log.LogWarning("Dvergr Build Pieces couldn't place " + prefab.name + " at " + Coords.Of(spot, "F1"));
				return(new GameObject[0]);
			}
			foreach (GameObject piece in pieces)
			{
				MarkPlaced(piece);
			}
			return(pieces);
		}

		/// <summary>
		/// Marks a piece just placed as the village's own, filled with fuel when it burns any, and clear of snow
		/// </summary>
		/// <param name="piece">The piece</param>
		private static void MarkPlaced(GameObject piece)
		{
			VillageRecords.MarkBuilt(piece);
			ZNetView view = piece.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null && piece.GetComponent<WearNTear>() != null)
			{
				view.GetZDO().Set(ZDOVars.s_preSnow, true);
			}
		}

		/// <summary>
		/// Picks which station upgrades left out of a design its village's vikings build later, by station - as many as
		/// each station is short of its level in the village's biome (see BlueprintPlan.UpgradesToBuild)
		/// </summary>
		/// <param name="leftOut">The upgrades left out</param>
		/// <param name="kept">The prefabs of the upgrades each station was built with, by the station's prefab</param>
		/// <param name="position">Where the design's middle stands</param>
		/// <param name="rotation">Which way it's turned</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes</param>
		/// <returns>The upgrades to build, as the pieces they'd be</returns>
		private static List<PieceRecord> UpgradesToBuild(List<Part> leftOut, Dictionary<string, HashSet<string>> kept, Vector3 position, Quaternion rotation, int biome)
		{
			List<PieceRecord> records = new List<PieceRecord>();
			foreach (KeyValuePair<string, HashSet<string>> station in kept)
			{
				List<Part> stationLeftOut = leftOut.FindAll((Part part) => part.UpgradeOf == station.Key);
				if (stationLeftOut.Count == 0 || !StationUpgrades.Find(station.Key, out StationUpgrades.Station kind))
				{
					continue;
				}
				List<string> prefabs = stationLeftOut.ConvertAll((Part part) => part.Prefab);
				foreach (int index in BlueprintPlan.UpgradesToBuild(station.Value, prefabs, kind.Extensions, StationUpgrades.Level(kind, biome)))
				{
					Part part = stationLeftOut[index];
					int prefab = part.Prefab.GetStableHashCode();
					records.Add(new PieceRecord { Prefab = prefab, Position = position + rotation * part.Position, Rotation = rotation * part.Rotation, Wood = VillageRecords.WoodCost(prefab) });
				}
			}
			return(records);
		}

		/// <summary>
		/// Notes in a farm generator's ZDO the station upgrades left out of its blueprint buildings that its vikings build
		/// later, adding them to those noted already
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="upgrades">The upgrades, as the pieces they'd be</param>
		public static void RecordLeftOut(DungeonGenerator generator, List<PieceRecord> upgrades)
		{
			RecordLeftOut((generator.m_nview != null) ? generator.m_nview.GetZDO() : null, upgrades);
		}

		/// <summary>
		/// Notes in a farm generator's ZDO the station upgrades left out of its blueprint buildings that its vikings build
		/// later, adding them to those noted already
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO, or null</param>
		/// <param name="upgrades">The upgrades, as the pieces they'd be</param>
		public static void RecordLeftOut(ZDO zdo, List<PieceRecord> upgrades)
		{
			if (zdo == null || upgrades.Count == 0)
			{
				return;
			}
			List<PieceRecord> all = ReadLeftOut(zdo);
			all.AddRange(upgrades);
			ZPackage pkg = new ZPackage();
			pkg.Write(all.Count);
			foreach (PieceRecord record in all)
			{
				pkg.Write(record.Prefab);
				pkg.Write(record.Position);
				pkg.Write(record.Rotation);
			}
			zdo.Set(LeftOutKey, pkg.GetArray());
		}

		/// <summary>
		/// Reads the station upgrades left out of a village's blueprint buildings that its vikings build later (see
		/// RecordLeftOut)
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <returns>The upgrades, as the pieces they'd be</returns>
		public static List<PieceRecord> ReadLeftOut(ZDO zdo)
		{
			List<PieceRecord> records = new List<PieceRecord>();
			byte[] bytes = ((zdo != null) ? zdo.GetByteArray(LeftOutKey) : null);
			if (bytes == null)
			{
				return(records);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				int prefab = pkg.ReadInt();
				Vector3 position = pkg.ReadVector3();
				Quaternion rotation = pkg.ReadQuaternion();
				records.Add(new PieceRecord { Prefab = prefab, Position = position, Rotation = rotation, Wood = VillageRecords.WoodCost(prefab) });
			}
			return(records);
		}

		/// <summary>
		/// Notes in a farm generator's ZDO that its village is built from blueprints, and the crafting stations its
		/// station buildings bring, which are all the stations it gets
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="stations">The stations' prefabs</param>
		public static void RecordStations(DungeonGenerator generator, List<string> stations)
		{
			ZDO zdo = ((generator.m_nview != null) ? generator.m_nview.GetZDO() : null);
			if (zdo != null)
			{
				zdo.Set(StationsKey, string.Join(",", stations));
			}
		}

		/// <summary>
		/// Lists the crafting stations a village built from blueprints gets (see RecordStations)
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <returns>The stations' prefabs, or null when the village isn't built from blueprints</returns>
		public static List<string> PlannedStations(ZDO zdo)
		{
			string stations = ((zdo != null) ? zdo.GetString(StationsKey, null) : null);
			if (stations == null)
			{
				return(null);
			}
			return(new List<string>(stations.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries)));
		}

		/// <summary>
		/// Checks whether a spot is in one of a village's houses built from a blueprint
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="position">The spot</param>
		/// <returns>True when it is</returns>
		public static bool InBlueprintHouse(Village village, Vector3 position)
		{
			foreach (VillagePaths.House house in village.Houses)
			{
				if (Village.InHouse(house, position, 0.5f) && IsBlueprintHouse(village.Zdo, house))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Notes in a farm generator's ZDO that a blueprint house stands at a spot, whether it's raised, how far under its
		/// floors the ground is dug and how many beds it has
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="center">Where the house's middle stands, at its lowest floor's height</param>
		/// <param name="built">The design it's built from</param>
		public static void RecordHouse(DungeonGenerator generator, Vector3 center, Design built)
		{
			RecordHouse((generator.m_nview != null) ? generator.m_nview.GetZDO() : null, center, built);
		}

		/// <summary>
		/// Notes in a farm generator's ZDO that a blueprint house stands at a spot, whether it's raised, how far under its
		/// floors the ground is dug and how many beds it has
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO, or null</param>
		/// <param name="center">Where the house's middle stands, at its lowest floor's height</param>
		/// <param name="built">The design it's built from</param>
		public static void RecordHouse(ZDO zdo, Vector3 center, Design built)
		{
			RecordHouse(zdo, center, built.Raised, built.Gap);
			if (zdo == null)
			{
				return;
			}
			List<Vector3> beds = ReadPoints(zdo.GetByteArray(HouseBedsKey));
			beds.Add(BedsPoint(center, built.Beds));
			zdo.Set(HouseBedsKey, WritePoints(beds));
		}

		/// <summary>
		/// Packs where a blueprint house stands and how many beds it has into one point to keep in a ZDO - its middle
		/// across the ground, with the bed count in place of its height
		/// </summary>
		/// <param name="center">Where the house's middle stands</param>
		/// <param name="beds">How many beds it has</param>
		/// <returns>The point</returns>
		internal static Vector3 BedsPoint(Vector3 center, int beds)
		{
			return(new Vector3(center.x, beds, center.z));
		}

		/// <summary>
		/// Finds how many beds a farm's house built from a blueprint has (see RecordHouse)
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="house">The house</param>
		/// <param name="beds">Set to how many beds it has</param>
		/// <returns>False when it wasn't built from a blueprint</returns>
		public static bool BedsIn(ZDO zdo, VillagePaths.House house, out int beds)
		{
			return(BedsAt(ReadPoints((zdo != null) ? zdo.GetByteArray(HouseBedsKey) : null), house.Center, out beds));
		}

		/// <summary>
		/// Finds the bed count noted for the blueprint house standing at a spot (see BedsPoint)
		/// </summary>
		/// <param name="points">The noted houses' points</param>
		/// <param name="center">Where the house's middle stands</param>
		/// <param name="beds">Set to how many beds it has</param>
		/// <returns>False when no house was noted there</returns>
		internal static bool BedsAt(List<Vector3> points, Vector3 center, out int beds)
		{
			foreach (Vector3 point in points)
			{
				if (Utils.DistanceXZ(point, center) <= MatchDistance)
				{
					beds = Mathf.RoundToInt(point.y);
					return(true);
				}
			}
			beds = 0;
			return(false);
		}

		/// <summary>
		/// Notes in a farm generator's ZDO that a blueprint house stands at a spot, whether it's raised and how far under
		/// its floors the ground is dug
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO, or null</param>
		/// <param name="center">Where the house's middle stands, at its lowest floor's height</param>
		/// <param name="raised">Whether its design is raised (see Design.Raised)</param>
		/// <param name="gap">How far under its floors its design has the ground dug (see Design.Gap)</param>
		private static void RecordHouse(ZDO zdo, Vector3 center, bool raised, float gap)
		{
			if (zdo == null)
			{
				return;
			}
			List<Vector3> houses = ReadHouses(zdo);
			houses.Add(center);
			zdo.Set(HousesKey, WritePoints(houses));
			if (raised)
			{
				List<Vector3> raisedHouses = ReadPoints(zdo.GetByteArray(RaisedHousesKey));
				raisedHouses.Add(center);
				zdo.Set(RaisedHousesKey, WritePoints(raisedHouses));
			}
			if (gap > 0f)
			{
				List<Vector3> grounds = ReadPoints(zdo.GetByteArray(HouseGroundsKey));
				grounds.Add(new Vector3(center.x, center.y - gap, center.z));
				zdo.Set(HouseGroundsKey, WritePoints(grounds));
			}
		}

		/// <summary>
		/// Finds the height the ground is dug to under a farm's blueprint house that keeps room under its floors, like a
		/// Mountains house whose floors stand clear of the snow (see Design.Gap)
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="house">The house</param>
		/// <param name="ground">Set to the height</param>
		/// <returns>False when the house has the ground right under its floors</returns>
		public static bool HouseGround(ZDO zdo, VillagePaths.House house, out float ground)
		{
			ground = 0f;
			foreach (Vector3 point in ReadPoints((zdo != null) ? zdo.GetByteArray(HouseGroundsKey) : null))
			{
				if (Utils.DistanceXZ(point, house.Center) <= MatchDistance)
				{
					ground = point.y;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a farm's house was built from a raised blueprint, like a Swamp house on stilts, which has no
		/// floors on the ground
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="house">The house</param>
		/// <returns>True when it was</returns>
		public static bool IsRaisedHouse(ZDO zdo, VillagePaths.House house)
		{
			foreach (Vector3 center in ReadPoints((zdo != null) ? zdo.GetByteArray(RaisedHousesKey) : null))
			{
				if (Utils.DistanceXZ(center, house.Center) <= MatchDistance)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a village's house was built from a blueprint
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="house">The house</param>
		/// <returns>True when it was</returns>
		public static bool IsBlueprintHouse(Village village, VillagePaths.House house)
		{
			return(IsBlueprintHouse(village.Zdo, house));
		}

		/// <summary>
		/// Checks whether a farm's house was built from a blueprint
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="house">The house</param>
		/// <returns>True when it was</returns>
		public static bool IsBlueprintHouse(ZDO zdo, VillagePaths.House house)
		{
			foreach (Vector3 center in ReadHouses(zdo))
			{
				if (Utils.DistanceXZ(center, house.Center) <= MatchDistance)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Reads where a farm's blueprint houses stand from its generator's ZDO
		/// </summary>
		/// <param name="zdo">The generator's ZDO</param>
		/// <returns>Where their middles stand</returns>
		private static List<Vector3> ReadHouses(ZDO zdo)
		{
			return(ReadPoints((zdo != null) ? zdo.GetByteArray(HousesKey) : null));
		}

		/// <summary>
		/// Packs a list of points to keep in a ZDO - how many there are, then each in turn - the way the farm's blueprint
		/// houses and the sitting logs its vikings are to take down (see VillageSeats.TakeDowns) are kept
		/// </summary>
		/// <param name="points">The points</param>
		/// <returns>The packed points</returns>
		internal static byte[] WritePoints(List<Vector3> points)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(points.Count);
			foreach (Vector3 point in points)
			{
				pkg.Write(point);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Unpacks a list of points kept in a ZDO (see WritePoints)
		/// </summary>
		/// <param name="bytes">The packed points, or null when none were kept</param>
		/// <returns>The points, in the order they were packed</returns>
		internal static List<Vector3> ReadPoints(byte[] bytes)
		{
			List<Vector3> points = new List<Vector3>();
			if (bytes == null)
			{
				return(points);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				points.Add(pkg.ReadVector3());
			}
			return(points);
		}
	}
}
