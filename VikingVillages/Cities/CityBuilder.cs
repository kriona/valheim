using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Builds a city where its anchor stands, on the client that owns the anchor, the first time all of its ground has
	/// loaded and settled - clearing the wild things off its ground, leveling it and digging the moat, painting its roads,
	/// building its pieces lowest first a batch a frame, and then setting it up as a village whose paths are laid and
	/// houses furnished, which brings its vikings (see VillageRespawn)
	/// </summary>
	/// <remarks>
	/// How far it has got is kept on the anchor (see CityAnchor.StageKey), so a build cut short, by the player leaving or
	/// the game closing, carries on where it stopped. Its ground is leveled a few rows of ground points at a time and its
	/// pieces built a batch at a time, each frame's share kept within a few milliseconds while no player is near (see
	/// Budget), so a city built in the background (see CitySetupQueue) doesn't hold up the game. The pieces still go up
	/// well inside the time a new piece has before it needs support, so each finds what holds it up standing once it's
	/// checked
	/// </remarks>
	internal static class CityBuilder
	{
		/// <summary>
		/// How far a city's build has got, as kept on its anchor
		/// </summary>
		internal enum Stage
		{
			Waiting = 0,
			Ground = 1,
			Pieces = 2,
			Done = 3
		}

		/// <summary>
		/// The most of a city's pieces built in a frame
		/// </summary>
		private const int PiecesPerFrame = 100;

		/// <summary>
		/// How long a city's build may take each frame, in milliseconds - while a player is within NearReach of it, and
		/// while none is, when it's built in the background
		/// </summary>
		internal const double NearBudget = 30.0;
		internal const double BackgroundBudget = 3.0;

		/// <summary>
		/// How near a city's anchor a player has to be for its build to take NearBudget a frame, in meters - past its
		/// ground by the game's area around a player
		/// </summary>
		private const float NearReach = CitySites.SiteReach + 150f;

		/// <summary>
		/// How long after its ground is leveled a city's pieces start going up, so the ground under them is solid first,
		/// in seconds
		/// </summary>
		private const float GroundSettle = 2f;

		/// <summary>
		/// How far apart the ground points a leveled heightmap is checked at lie, in points, and how far one can lie from
		/// the city's ground before it's counted as off, in meters - leaving room for the terrain modifiers of the world's
		/// that the clearing left (see CheckShaped)
		/// </summary>
		private const int ShapeCheckStep = 4;
		private const float ShapeSlack = 0.5f;

		/// <summary>
		/// How often the loaded anchors are looked for, in seconds
		/// </summary>
		private const float CheckInterval = 1f;

		/// <summary>
		/// How far apart the zones across a city's ground are checked to have loaded, in meters
		/// </summary>
		private const float ZoneCheckSpacing = 32f;

		/// <summary>
		/// How far above a city's ground a piece's collider can reach down to and still touch it, in meters
		/// </summary>
		private const float GroundTouch = 0.3f;

		/// <summary>
		/// How likely a city's Jarl is to be an NPC viking in any city but Arendelle (see ArendelleFolk)
		/// </summary>
		internal const float NPCJarlChance = 0.5f;

		/// <summary>
		/// The cities' plans as worked out, by their anchors, with their items in the order they're built
		/// </summary>
		private static readonly Dictionary<ZDOID, CityPlan> plans = new Dictionary<ZDOID, CityPlan>();
		private static readonly Dictionary<ZDOID, List<int>> orders = new Dictionary<ZDOID, List<int>>();

		/// <summary>
		/// The cities' plans as worked out, by their seeds, designs, where their anchors stand and their sizes
		/// </summary>
		private static readonly Dictionary<(CityKind, int, string, Vector3, CitySize), CityPlan> byPlace = new Dictionary<(CityKind, int, string, Vector3, CitySize), CityPlan>();

		/// <summary>
		/// When each city's ground was leveled, by its anchor
		/// </summary>
		private static readonly Dictionary<ZDOID, float> leveledAt = new Dictionary<ZDOID, float>();

		/// <summary>
		/// The city being worked on a share a frame - its ground being leveled (see Leveling) or its pieces built - and
		/// when to look for the loaded anchors again
		/// </summary>
		private static ZNetView building;
		private static Leveling leveling;
		private static float nextCheck;

		/// <summary>
		/// The heightmaps whose paint a finished city's grass clearing changed, with their terrain compilers, waiting to
		/// be saved and repainted one a frame (see RepaintNext), and the ground whose grass is grown again once they are
		/// </summary>
		private static readonly Queue<KeyValuePair<Heightmap, TerrainComp>> toRepaint = new Queue<KeyValuePair<Heightmap, TerrainComp>>();
		private static Vector3 grassMiddle;
		private static float grassRadius;

		/// <summary>
		/// A city's ground being leveled a share a frame (see LevelBatch) - its heightmaps, the one being worked on and
		/// how far down it, its terrain and the cells its designs mark, and the counts and time for the log
		/// </summary>
		private class Leveling
		{
			public Vector3 Anchor;
			public CityPlan Plan;
			public List<Heightmap> Maps;
			public int Map;
			public int Row;
			public TerrainComp Terrain;
			public bool[] DirtCells;
			public bool[] PavedCells;
			public bool[] FarmPathCells;
			public bool Changed;
			public int Heights;
			public int Painted;
			public int Zones;
			public int Saved;
			public int Frames;
			public long Ticks;
			public long Worst;
		}

		/// <summary>
		/// The Stopwatch time the city being built has taken building its batches - in all and in its slowest - and how
		/// many batches and pieces it has built
		/// </summary>
		private static long batchTicks;
		private static long batchWorst;
		private static int batches;
		private static int batchPieces;

		/// <summary>
		/// On the server, whether the world's cities have been listed to have their ground markers checked (see
		/// RepairNext), those left to check, how many there were and how many zones had none of their city's markers
		/// </summary>
		private static bool repairListed;
		private static readonly List<ZDO> toRepair = new List<ZDO>();
		private static int repairCities;
		private static int repairMissing;

		/// <summary>
		/// Checks whether a city has been built and set up as a village
		/// </summary>
		/// <param name="anchor">Its anchor's ZDO</param>
		/// <returns>True once it has</returns>
		public static bool IsBuilt(ZDO anchor)
		{
			return(anchor != null && anchor.GetInt(CityAnchor.StageKey) >= (int)Stage.Done);
		}

		/// <summary>
		/// Forgets the cities' plans as the world is left
		/// </summary>
		public static void Forget()
		{
			plans.Clear();
			orders.Clear();
			byPlace.Clear();
			leveledAt.Clear();
			building = null;
			leveling = null;
			toRepaint.Clear();
			repairListed = false;
			toRepair.Clear();
			CityGround.Forget();
			CityRegrowth.Forget();
		}

		/// <summary>
		/// On the server, checks the ground markers of another of the world's cities and layouts whose markers were placed
		/// each frame once a world is loaded, leaving any that are missing (see CityGround.Repair), and writes to the log
		/// how many were checked and how many zones had none once all of them are. A world's objects are all loaded before
		/// its first frame, so a marker not found is missing
		/// </summary>
		private static void RepairNext()
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			if (!repairListed)
			{
				repairListed = true;
				List<ZDO> anchors = CitySites.All();
				int index = 0;
				while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(CityAnchor.LayoutPrefabName, anchors, ref index))
				{
				}
				toRepair.AddRange(anchors.FindAll((ZDO zdo) => zdo.GetBool(CityAnchor.MarkedKey)));
				repairCities = toRepair.Count;
				repairMissing = 0;
				return;
			}
			if (toRepair.Count == 0)
			{
				return;
			}
			ZDO city = toRepair[toRepair.Count - 1];
			toRepair.RemoveAt(toRepair.Count - 1);
			CityPlan plan = (city.IsValid() ? PlanOf(city) : null);
			if (plan != null)
			{
				repairMissing += CityGround.Repair(city, plan);
			}
			if (toRepair.Count == 0)
			{
				Plugin.Log.LogInfo("City: checked the ground markers of the world's " + repairCities + " cities and layouts whose ground was marked - " + ((repairMissing > 0) ? repairMissing + " zones had none of their city's and were given one" : "every zone had its city's"));
			}
		}

		/// <summary>
		/// Builds again the heightmap of the next ground marker placed and repaints the next heightmap a finished city's
		/// grass clearing changed (see CityGround.PokeNext and RepaintNext), then levels a share of the ground of the city
		/// being worked on or builds a batch of its pieces, or looks for a loaded city this client owns that's ready for
		/// its next stage - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNetScene.instance == null || ZoneSystem.instance == null || ZDOMan.instance == null || !ServerCheck.Active)
			{
				return;
			}
			CityGround.PokeNext();
			RepaintNext();
			RepairNext();
			if (building != null)
			{
				bool more = (building.IsValid() && building.IsOwner() && ((leveling != null) ? LevelBatch(building) : BuildBatch(building)));
				if (!more)
				{
					building = null;
					leveling = null;
				}
				return;
			}
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				int prefab = instance.Key.GetPrefab();
				if (instance.Value == null || !(CityAnchor.IsAnchor(prefab) || CityAnchor.IsLayout(prefab)) || !instance.Value.IsOwner() || IsBuilt(instance.Key))
				{
					continue;
				}
				if (Step(instance.Value))
				{
					return;
				}
			}
		}

		/// <summary>
		/// Takes a city on to its next stage when it's ready for it
		/// </summary>
		/// <param name="view">The city's anchor, owned by this client</param>
		/// <returns>True when it did something</returns>
		private static bool Step(ZNetView view)
		{
			ZDO zdo = view.GetZDO();
			CityPlan plan = PlanOf(zdo);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = zdo.GetPosition();
			Stage stage = (Stage)zdo.GetInt(CityAnchor.StageKey);
			if (stage == Stage.Waiting)
			{
				if (!SiteSettled(anchor, plan) || !Named(zdo, anchor))
				{
					return(false);
				}
				// Clearing and the markers happen once, while the leveling after them may be cut short and start over
				if (!zdo.GetBool(CityAnchor.MarkedKey))
				{
					StepTimer timer = new StepTimer();
					float level = Level(anchor, plan);
					zdo.Set(CityAnchor.LevelKey, level);
					timer.Lap("finding the level");
					CityClearing.Clear(anchor, plan, level);
					timer.Lap("clearing");
					// The markers go first, so the ground is shaped as LevelBatch has its heightmaps built again
					int zones = CityGround.Place(CityKind.BaseOf(zdo), anchor, zdo.GetInt(CityAnchor.SeedKey), zdo.GetString(CityAnchor.DesignsKey), level, plan);
					timer.Lap("placing the ground markers");
					zdo.Set(CityAnchor.MarkedKey, true);
					if (EnvMan.instance != null)
					{
						zdo.Set(CityFields.PlantedDayKey, EnvMan.instance.GetDay());
					}
					Plugin.Log.LogInfo("City: cleared the ground of the city at " + Coords.Of(anchor) + " and left the markers that shape the ground of " + zones + " zones, to level it to " + level.ToString("F1"));
					Plugin.Log.LogInfo("City: " + DescribeGates(plan));
					Plugin.Log.LogInfo("City timing: clearing the ground of the city at " + Coords.Of(anchor) + " took " + timer.Describe() + ", in one frame");
					return(true);
				}
				leveling = StartLeveling(anchor, plan);
				building = view;
				return(true);
			}
			if (stage == Stage.Ground)
			{
				if (leveledAt.TryGetValue(zdo.m_uid, out float at) && Time.time < at + GroundSettle)
				{
					return(false);
				}
				if (!SiteSettled(anchor, plan))
				{
					return(false);
				}
				CityClearing.ClearSite(anchor, plan, "its pieces");
				building = view;
				batchTicks = 0L;
				batchWorst = 0L;
				batches = 0;
				batchPieces = 0;
				return(true);
			}
			if (stage == Stage.Pieces)
			{
				StepTimer timer = new StepTimer();
				float level = zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
				// The farms and the rest of the finishing go in frames of their own, the farms noted so they're built once
				if (!zdo.GetBool(CityAnchor.FarmsBuiltKey))
				{
					CityClearing.ClearSite(anchor, plan, "its farms");
					BuildFarms(zdo, anchor, level, plan);
					zdo.Set(CityAnchor.FarmsBuiltKey, true);
					timer.Lap("building the farms");
					Plugin.Log.LogInfo("City timing: building the farms of the city at " + Coords.Of(anchor) + " took " + timer.Describe() + ", in one frame");
					nextCheck = 0f;
					return(true);
				}
				ClearUnderPieces(anchor, level, plan, timer);
				Record(view, plan);
				timer.Lap("setting it up as a village");
				Plugin.Log.LogInfo("City timing: finishing the city at " + Coords.Of(anchor) + " took " + timer.Describe() + ", in one frame");
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a city has its name before its build starts, since its name can settle its colors (see
		/// CityColors.Named) - named by the server well before (see CityNaming), or by this game when it still has none,
		/// as it holds the anchor. A layout's anchor needs none
		/// </summary>
		/// <param name="zdo">The city's anchor's ZDO, owned by this client</param>
		/// <param name="anchor">Where it stands</param>
		/// <returns>True when it's named</returns>
		private static bool Named(ZDO zdo, Vector3 anchor)
		{
			if (CityAnchor.IsLayout(zdo.GetPrefab()))
			{
				return(true);
			}
			VillageNames.TryAutoName(zdo, anchor);
			return(VillageNames.EverNamed(zdo));
		}

		/// <summary>
		/// Gets how long a city's build may take this frame - NearBudget while the local player is within NearReach of
		/// it, and BackgroundBudget while they aren't, as when it's built in the background (see CitySetupQueue)
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>The time, in milliseconds</returns>
		private static double Budget(Vector3 anchor)
		{
			Player player = Player.m_localPlayer;
			return(BudgetAt((player != null) ? Utils.DistanceXZ(player.transform.position, anchor) : float.MaxValue));
		}

		/// <summary>
		/// Gets how long a city's build may take a frame with the local player a distance from its anchor (see Budget)
		/// </summary>
		/// <param name="distance">How far the player is from its anchor, seen from above, in meters</param>
		/// <returns>The time, in milliseconds</returns>
		internal static double BudgetAt(float distance)
		{
			return((distance <= NearReach) ? NearBudget : BackgroundBudget);
		}

		/// <summary>
		/// Converts a Stopwatch time to milliseconds
		/// </summary>
		/// <param name="ticks">The time, in Stopwatch ticks</param>
		/// <returns>The time, in milliseconds</returns>
		private static double Milliseconds(long ticks)
		{
			return(ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
		}

		/// <summary>
		/// Gets a city's plan, working it out from its seed the first time
		/// </summary>
		/// <param name="zdo">Its anchor's ZDO</param>
		/// <returns>The plan, or null when the city's designs are missing</returns>
		internal static CityPlan PlanOf(ZDO zdo)
		{
			if (plans.TryGetValue(zdo.m_uid, out CityPlan plan))
			{
				return(plan);
			}
			plan = PlanAt(CityKind.BaseOf(zdo), zdo.GetInt(CityAnchor.SeedKey), zdo.GetString(CityAnchor.DesignsKey), zdo.GetPosition(), CitySize.Of(zdo));
			if (plan == null)
			{
				return(null);
			}
			plans[zdo.m_uid] = plan;
			orders[zdo.m_uid] = BuildOrder(plan);
			return(plan);
		}

		/// <summary>
		/// Gets the plan of a city with a seed whose anchor stands at a spot, working it out the first time, with its
		/// gates on the sides the world's ground suits best (see CityGateSides) - for the city's ground markers too, which
		/// shape its ground without its anchor (see CityGround)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="seed">The city's seed</param>
		/// <param name="picks">Which designs it's built from (see CityAnchor.DesignsKey)</param>
		/// <param name="anchor">Where its anchor stands</param>
		/// <param name="size">How far it may reach (see CitySize.Of)</param>
		/// <returns>The plan, or null when the city's designs are missing</returns>
		internal static CityPlan PlanAt(CityKind city, int seed, string picks, Vector3 anchor, CitySize size)
		{
			if (byPlace.TryGetValue((city, seed, picks, anchor, size), out CityPlan plan))
			{
				return(plan);
			}
			CityDesigns designs = CityDesigns.Get(city, picks);
			if (designs == null || designs.Missing != null)
			{
				return(null);
			}
			StepTimer timer = new StepTimer();
			int[] ratings = CityGateSides.Rate(anchor, size);
			bool[] ways = CityGateSides.RateWays(anchor, size);
			timer.Lap("rating the gate sides");
			WorldGenerator world = WorldGenerator.instance;
			System.Func<Vector2, float> worldHeight = null;
			if (world != null)
			{
				worldHeight = (Vector2 point) => world.GetHeight(anchor.x + point.x, anchor.z + point.y);
			}
			float water = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : ZoneSystem.c_WaterLevel);
			plan = CityPlan.Make(designs, seed, CityDesigns.IsDoor, CropSpacing, ratings, worldHeight, ways, water, size);
			timer.Lap("laying it out");
			byPlace[(city, seed, picks, anchor, size)] = plan;
			// The seed and what the ground gave its gate sides are what lay the city out, so it can be laid out again
			string ground = ((ratings != null) ? ", gate ratings " + string.Join(" ", ratings) : "") + ((ways != null) ? ", ways out " + string.Join(" ", System.Array.ConvertAll(ways, (bool way) => (way ? "yes" : "no"))) : "");
			Plugin.Log.LogInfo("City timing: the plan of the city at " + Coords.Of(anchor) + " (seed " + seed + ", designs " + picks + ((size.Room > 0) ? ", " + size.Room + " meters larger each way than usual" : "") + ground + ") took " + timer.Describe() + ", with " + plan.Items.Count + " items");
			return(plan);
		}

		/// <summary>
		/// Works out how large a new city has to be at a spot already chosen - the usual size, unless it's built from
		/// designs other mods or content packs add that need more room. A larger city's ground can suit its gates on other
		/// sides, so it's laid out again at each size until it fits
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="seed">The city's seed</param>
		/// <param name="anchor">Where its anchor would stand</param>
		/// <returns>The size, or the largest there is when it fits none</returns>
		internal static CitySize SizeAt(CityKind city, int seed, Vector3 anchor)
		{
			string picks = CityDesigns.Pick(city, seed);
			CitySize size = CitySize.Usual;
			while (CitySizing.HasAdded(picks) && size != CitySize.Largest)
			{
				CityPlan plan = PlanAt(city, seed, picks, anchor, size);
				CitySize needed = ((plan != null) ? CitySize.ForWalls(plan.WallsReach) : size);
				if (needed.Room <= size.Room)
				{
					break;
				}
				size = needed;
			}
			return(size);
		}

		/// <summary>
		/// Leaves the largest of the buildings other mods and content packs add out of a new city, one after another,
		/// until the city fits the ground its site is picked for (see CityPlan.FitsSite)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="seed">The city's seed</param>
		/// <param name="picks">Its picks (see CityDesigns.Pick)</param>
		/// <param name="anchor">Where its anchor stands</param>
		/// <param name="size">How far it may reach</param>
		/// <returns>The picks it's built from</returns>
		internal static string Fitting(CityKind city, int seed, string picks, Vector3 anchor, CitySize size)
		{
			while (CityPicks.Read(picks).Exists((string pick) => CityPicks.StandIn(pick) != null))
			{
				CityPlan plan = PlanAt(city, seed, picks, anchor, size);
				if (plan == null || plan.FitsSite)
				{
					break;
				}
				string taken = CityDesigns.TakeLargest(city, ref picks);
				if (taken == null)
				{
					break;
				}
				Plugin.Log.LogWarning("City: left the added building " + taken + " out of the city at " + Coords.Of(anchor) + ", which would be too large for its ground with it");
			}
			return(picks);
		}

		/// <summary>
		/// Says for the log which sides a city's gates are on, which have farms, how each side was rated for a gate with a
		/// farm, and which have a way out for one without
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>The words</returns>
		internal static string DescribeGates(CityPlan plan)
		{
			List<string> gates = new List<string>();
			for (int i = 0; i < plan.Layout.Gates.Count; i++)
			{
				int side = plan.Layout.Gates[i];
				gates.Add(CityLayout.SideNames[side] + ((i < plan.Farms.Count) ? " with a farm" : ""));
			}
			List<string> ratings = new List<string>();
			for (int side = 0; side < CityLayout.Sides.Length; side++)
			{
				int rating = ((plan.GateRatings != null) ? plan.GateRatings[side] : CityGateSides.Open);
				bool way = ((plan.GateWays != null) ? plan.GateWays[side] : rating == CityGateSides.Open);
				ratings.Add(CityLayout.SideNames[side] + " " + CityGateSides.Names[rating] + (way ? " with a way out" : ""));
			}
			return(gates.Count + " gates, on the " + string.Join(", ", gates) + " - the sides rated " + string.Join(", ", ratings));
		}

		/// <summary>
		/// Gets how far apart a crop's plants grow, the way a village's beds space them (see Crops.GrowthOf)
		/// </summary>
		/// <param name="key">The crop's key</param>
		/// <returns>The spacing, in meters, or a meter when the game has no sapling for it</returns>
		private static float CropSpacing(string key)
		{
			Crops.Growth growth = Crops.GrowthOf(Crops.Find(key));
			return((growth != null) ? growth.Spacing : 1f);
		}

		/// <summary>
		/// Puts a city's items in the order they're built - lowest first, so what holds a piece up stands before it, and
		/// in the plan's order among those at the same height - with the trees last, once the beehives and what stands
		/// around them are up, so each tree is grown in a way that leaves the hives' bees happy (see GrowTree)
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>The items' indexes, in order</returns>
		internal static List<int> BuildOrder(CityPlan plan)
		{
			List<int> order = new List<int>();
			for (int i = 0; i < plan.Items.Count; i++)
			{
				order.Add(i);
			}
			order.Sort((int a, int b) =>
			{
				bool treeA = (plan.Items[a].Kind == CityPlan.ItemKind.Tree);
				bool treeB = (plan.Items[b].Kind == CityPlan.ItemKind.Tree);
				if (treeA != treeB)
				{
					return(treeA ? 1 : -1);
				}
				int byHeight = plan.Items[a].Position.y.CompareTo(plan.Items[b].Position.y);
				return((byHeight != 0) ? byHeight : a.CompareTo(b));
			});
			return(order);
		}

		/// <summary>
		/// Checks whether every zone across the ground a city's building reaches has loaded and settled, so all that the
		/// world put there is in
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>True when they have</returns>
		private static bool SiteSettled(Vector3 anchor, CityPlan plan)
		{
			foreach (CityLayout.Box site in plan.Areas)
			{
				for (float x = site.Min.x; x <= site.Max.x + ZoneCheckSpacing; x += ZoneCheckSpacing)
				{
					for (float z = site.Min.y; z <= site.Max.y + ZoneCheckSpacing; z += ZoneCheckSpacing)
					{
						Vector3 point = anchor + new Vector3(Mathf.Min(x, site.Max.x), 0f, Mathf.Min(z, site.Max.y));
						if (!VillageRespawn.ZoneSettled(point))
						{
							return(false);
						}
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Lists where the ground of a city not built yet loads around, as a ward's does (see WardSimulation), so all of
		/// its ground is loaded at once for it to be built - its middle and each of its farms' (see CityPlan.LoadPoints)
		/// </summary>
		/// <param name="zdo">The city's anchor</param>
		/// <returns>The points, or none once it's built</returns>
		public static List<Vector3> LoadPoints(ZDO zdo)
		{
			List<Vector3> points = new List<Vector3>();
			CityPlan plan = (IsBuilt(zdo) ? null : PlanOf(zdo));
			if (plan == null)
			{
				return(points);
			}
			Vector3 anchor = zdo.GetPosition();
			foreach (Vector2 point in plan.LoadPoints())
			{
				points.Add(anchor + new Vector3(point.x, 0f, point.y));
			}
			return(points);
		}

		/// <summary>
		/// Gets the height a city's ground is leveled to, as its plan worked it out from the world's ground (see
		/// CityPlan.Level), or its anchor's height for a plan made without it
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>The height</returns>
		private static float Level(Vector3 anchor, CityPlan plan)
		{
			return(float.IsNaN(plan.Level) ? anchor.y : plan.Level);
		}

		/// <summary>
		/// Starts leveling a city's ground (see LevelBatch) - finding the heightmaps reaching into one of its Areas, so no
		/// other zone gets a terrain compiler
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>The leveling, at its first heightmap</returns>
		private static Leveling StartLeveling(Vector3 anchor, CityPlan plan)
		{
			List<Heightmap> found = new List<Heightmap>();
			Heightmap.FindHeightmap(SiteMiddle(anchor, plan), SiteRadius(plan), found);
			List<Heightmap> maps = found.FindAll((Heightmap map) =>
			{
				CityLayout.Box ground = GroundOf(map, anchor);
				return(plan.Areas.Exists((CityLayout.Box area) => area.Overlaps(ground)));
			});
			return(new Leveling { Anchor = anchor, Plan = plan, Maps = maps });
		}

		/// <summary>
		/// Gets the middle of a city's ground
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>The middle</returns>
		private static Vector3 SiteMiddle(Vector3 anchor, CityPlan plan)
		{
			return(anchor + new Vector3((plan.Site.Min.x + plan.Site.Max.x) / 2f, 0f, (plan.Site.Min.y + plan.Site.Max.y) / 2f));
		}

		/// <summary>
		/// Gets how far around its middle a city's heightmaps are looked for
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>The radius, in meters</returns>
		private static float SiteRadius(CityPlan plan)
		{
			return(Mathf.Max(plan.Site.Max.x - plan.Site.Min.x, plan.Site.Max.y - plan.Site.Min.y) * 0.75f);
		}

		/// <summary>
		/// Levels a share of a city's ground, a row of ground points after another until the frame's Budget is spent -
		/// taking away what was dug and raised, so it lies the way its markers shape it - leveled to its height, its farms'
		/// terraces and banking back to the world's own (see CityGround) - digging its moat as deep as the game lets the
		/// ground be dug, so no one can dig it deeper (see CityPlan.InMoat), painting its roads, paths and the ground its
		/// designs mark paved with stone and its farms' paths and the ground its designs mark dirt with dirt, and tilling
		/// its farms' fields, leaving the rest grass. Each heightmap is saved and built again once its rows are done, and
		/// once they all are, the ground is noted as leveled
		/// </summary>
		/// <param name="view">The city's anchor, owned by this client</param>
		/// <returns>True while there's more to level, false once it's done or a heightmap unloaded, which starts it over
		/// the next time the city's ground has loaded</returns>
		private static bool LevelBatch(ZNetView view)
		{
			Leveling work = leveling;
			long start = System.Diagnostics.Stopwatch.GetTimestamp();
			double budget = Budget(work.Anchor);
			while (work.Map < work.Maps.Count)
			{
				Heightmap map = work.Maps[work.Map];
				if (map == null || (work.Row > 0 && work.Terrain == null))
				{
					Plugin.Log.LogInfo("City: the ground of the city at " + Coords.Of(work.Anchor) + " unloaded while it was being leveled, so it starts over once it's loaded again");
					return(false);
				}
				if (work.Row == 0 && !StartMap(work, map))
				{
					work.Map++;
					continue;
				}
				int size = work.Terrain.m_width + 1;
				while (work.Row < size)
				{
					LevelRow(work, map, work.Row);
					work.Row++;
					if (Milliseconds(System.Diagnostics.Stopwatch.GetTimestamp() - start) >= budget)
					{
						break;
					}
				}
				if (work.Row >= size)
				{
					if (work.Changed)
					{
						work.Terrain.Save();
						map.Poke(0, false);
						work.Saved++;
					}
					CheckShaped(work, map, view.GetZDO().GetFloat(CityAnchor.LevelKey, work.Anchor.y));
					work.Map++;
					work.Row = 0;
				}
				if (Milliseconds(System.Diagnostics.Stopwatch.GetTimestamp() - start) >= budget)
				{
					break;
				}
			}
			long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
			work.Ticks += ticks;
			work.Worst = System.Math.Max(work.Worst, ticks);
			work.Frames++;
			if (work.Map < work.Maps.Count)
			{
				return(true);
			}
			FinishLeveling(view.GetZDO(), work);
			return(false);
		}

		/// <summary>
		/// Starts on a heightmap of a city's ground being leveled - its terrain compiler, owned by this client, and the
		/// cells its designs mark
		/// </summary>
		/// <param name="work">The leveling</param>
		/// <param name="map">The heightmap</param>
		/// <returns>False when it has no terrain compiler ready, so it's passed over</returns>
		private static bool StartMap(Leveling work, Heightmap map)
		{
			TerrainComp terrain = map.GetAndCreateTerrainCompiler();
			if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
			{
				return(false);
			}
			work.Zones++;
			terrain.m_nview.ClaimOwnership();
			int size = terrain.m_width + 1;
			int paintHalf = (map.m_width + 1) / 2;
			work.Terrain = terrain;
			work.Changed = false;
			work.DirtCells = work.Plan.MarkDirtSquares(map.transform.position, work.Anchor, paintHalf, map.m_scale, size);
			work.PavedCells = work.Plan.MarkPavedSquares(map.transform.position, work.Anchor, paintHalf, map.m_scale, size);
			work.FarmPathCells = work.Plan.MarkFarmPaths(map.transform.position, work.Anchor, paintHalf, map.m_scale, size);
			return(true);
		}

		/// <summary>
		/// Levels and paints one row of a heightmap's ground points (see LevelBatch)
		/// </summary>
		/// <param name="work">The leveling, on the heightmap</param>
		/// <param name="map">The heightmap</param>
		/// <param name="i">The row</param>
		private static void LevelRow(Leveling work, Heightmap map, int i)
		{
			CityPlan plan = work.Plan;
			TerrainComp terrain = work.Terrain;
			Vector3 anchor = work.Anchor;
			int size = terrain.m_width + 1;
			int half = map.m_width / 2;
			int paintHalf = (map.m_width + 1) / 2;
			Color paved = Heightmap.m_paintMaskPaved;
			Color tilled = Heightmap.m_paintMaskCultivated;
			Color dirt = Heightmap.m_paintMaskDirt;
			for (int j = 0; j < size; j++)
			{
				int index = i * size + j;
				Vector3 vertex = map.transform.position + new Vector3((j - half) * map.m_scale, 0f, (i - half) * map.m_scale);
				Vector2 point = new Vector2(vertex.x - anchor.x, vertex.z - anchor.z);
				if (plan.InSite(point))
				{
					bool moat = plan.InMoat(point);
					terrain.m_levelDelta[index] = (moat ? -CityPlan.MoatDepth : 0f);
					terrain.m_smoothDelta[index] = 0f;
					terrain.m_modifiedHeight[index] = moat;
					work.Heights++;
					work.Changed = true;
				}
				Vector2 spot = CityPlan.CellSpot(map.transform.position, anchor, paintHalf, map.m_scale, i, j);
				// Ground a design marks dirt stays dirt where a road or a path to a door runs over it
				bool field = plan.InField(spot);
				bool marked = (!field && work.DirtCells != null && work.DirtCells[index]);
				bool road = (!field && !marked && ((work.PavedCells != null && work.PavedCells[index]) || plan.OnRoad(spot)));
				bool farmPath = (!field && !marked && !road && work.FarmPathCells != null && work.FarmPathCells[index] && plan.OffFieldsAndPens(spot));
				if (field || marked || road || farmPath)
				{
					Color color = (field ? tilled : (road ? paved : dirt));
					Color paint = terrain.m_paintMask[index];
					paint.r = color.r;
					paint.g = color.g;
					paint.b = color.b;
					terrain.m_paintMask[index] = paint;
					terrain.m_modifiedPaint[index] = true;
					work.Painted++;
					work.Changed = true;
				}
			}
		}

		/// <summary>
		/// Warns when a heightmap of a city's ground, once it's leveled and built again, doesn't lie the way the city's
		/// markers shape it (see CityGround) - checking every ShapeCheckStep-th ground point on the city's site, off its
		/// moat, against the city's ground worked out from the world's own height there, and noting how many of the
		/// city's markers stand in its zone, loaded or not, and how many points lie more than ShapeSlack off
		/// </summary>
		/// <param name="work">The leveling, done with the heightmap</param>
		/// <param name="map">The heightmap</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		private static void CheckShaped(Leveling work, Heightmap map, float level)
		{
			CityPlan plan = work.Plan;
			Vector3 anchor = work.Anchor;
			Vector3 origin = map.transform.position;
			int size = map.m_width + 1;
			int half = map.m_width / 2;
			if (map.m_buildData == null || map.m_buildData.m_baseHeights.Count != size * size || map.m_heights.Count != size * size)
			{
				return;
			}
			int points = 0;
			int off = 0;
			float worst = 0f;
			Vector3 worstAt = origin;
			float worstWanted = 0f;
			for (int i = 0; i < size; i += ShapeCheckStep)
			{
				for (int j = 0; j < size; j += ShapeCheckStep)
				{
					Vector2 point = new Vector2(origin.x + (j - half) * map.m_scale - anchor.x, origin.z + (i - half) * map.m_scale - anchor.z);
					if (!plan.InSite(point) || plan.InMoat(point))
					{
						continue;
					}
					int index = i * size + j;
					float wanted = CityGround.HeightAt(plan, point, map.m_buildData.m_baseHeights[index] + origin.y, level, false);
					float height = map.m_heights[index] + origin.y;
					points++;
					float gap = Mathf.Abs(height - wanted);
					if (gap <= ShapeSlack)
					{
						continue;
					}
					off++;
					if (gap > worst)
					{
						worst = gap;
						worstAt = new Vector3(anchor.x + point.x, height, anchor.z + point.y);
						worstWanted = wanted;
					}
				}
			}
			if (off == 0)
			{
				return;
			}
			Vector2s zone = ZoneSystem.GetZone(origin);
			Plugin.Log.LogWarning("City: the ground of the zone " + zone.x + "," + zone.y + " at " + Coords.Of(origin) + " of the city at " + Coords.Of(anchor) + " doesn't lie the way its markers shape it once it's leveled - " + off + " of the " + points + " ground points checked lie more than " + ShapeSlack.ToString("F1") + "m off, the worst at " + Coords.Of(worstAt, "F1") + ", " + worst.ToString("F1") + "m from the city's ground at " + worstWanted.ToString("F1") + " - with " + CityGround.MarkersIn(zone) + " ground markers in its zone, " + CityGround.LoadedNear(origin) + " of them loaded");
		}

		/// <summary>
		/// Notes a city's ground as leveled, once its last heightmap is done, so its pieces go up once it has settled
		/// </summary>
		/// <param name="zdo">The city's anchor's ZDO</param>
		/// <param name="work">The leveling, done</param>
		private static void FinishLeveling(ZDO zdo, Leveling work)
		{
			CityPlan plan = work.Plan;
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(SiteMiddle(work.Anchor, plan), SiteRadius(plan));
			}
			zdo.Set(CityAnchor.StageKey, (int)Stage.Ground);
			zdo.Set(CityAnchor.BuiltCountKey, 0);
			leveledAt[zdo.m_uid] = Time.time;
			nextCheck = 0f;
			Plugin.Log.LogInfo("City: leveled the ground of the city at " + Coords.Of(work.Anchor) + " to " + zdo.GetFloat(CityAnchor.LevelKey, work.Anchor.y).ToString("F1") + " and dug its moat, taking what was dug and raised off " + work.Heights + " ground points and paving " + work.Painted + " across " + work.Zones + " zones, with " + plan.DirtSquares.Count + " dirt squares, " + plan.PavedSquares.Count + " paved squares, " + plan.DoorPaths.Count + " door paths, " + plan.EdgePaths.Count + " paths from floors and stairs at the buildings' edges and " + plan.FarmPaths.Count + " farm paths");
			Plugin.Log.LogInfo("City timing: leveling the ground of the city at " + Coords.Of(work.Anchor) + " and saving and rebuilding " + work.Saved + " heightmaps took " + StepTimer.Format(Milliseconds(work.Ticks)) + " over " + work.Frames + " frames, the slowest " + StepTimer.Format(Milliseconds(work.Worst)));
			WarnGroundModifiers(work.Anchor, plan);
		}

		/// <summary>
		/// Warns of each terrain modifier of the world's, rather than a player's, still shaping a city's ground once it's
		/// leveled - one the clearing left, which pulls the ground it reaches back to its own height over the city's. One
		/// that only paints, like the dirt around a Plains rock left past the banks, doesn't move the ground
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		private static void WarnGroundModifiers(Vector3 anchor, CityPlan plan)
		{
			foreach (TerrainModifier modifier in TerrainModifier.GetAllInstances())
			{
				if (modifier == null || !modifier.enabled || modifier.m_playerModifiction || (!modifier.m_level && !modifier.m_smooth))
				{
					continue;
				}
				Vector3 position = modifier.transform.position;
				if (!plan.InSite(new Vector2(position.x - anchor.x, position.z - anchor.z)))
				{
					continue;
				}
				Plugin.Log.LogWarning("City: a terrain modifier of " + modifier.transform.root.name + " at " + Coords.Of(position, "F1") + " still shapes the ground of the city at " + Coords.Of(anchor) + ", reaching " + Mathf.Max(modifier.m_level ? modifier.m_levelRadius : 0f, modifier.m_smooth ? modifier.m_smoothRadius : 0f).ToString("F1") + "m around");
			}
		}

		/// <summary>
		/// Gets the ground a heightmap's heights and paint cover, in a city's coordinates, with a column to spare past
		/// each edge for its paint's last column, which has its middle past the zone's edge
		/// </summary>
		/// <param name="map">The heightmap</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>The box</returns>
		private static CityLayout.Box GroundOf(Heightmap map, Vector3 anchor)
		{
			Vector3 position = map.transform.position;
			float reach = map.m_width * map.m_scale / 2f + map.m_scale;
			return(CityLayout.Box.Around(new Vector2(position.x - anchor.x, position.z - anchor.z), new Vector2(reach, reach)));
		}

		/// <summary>
		/// Clears the grass from under every piece of a city that touches its ground - the square meters of ground under
		/// each of its colliders reaching down to the ground, painted the way the game clears ground (see
		/// TerrainComp.PaintCleared), so no grass grows up through its floors and walls. Each collider's own paint cells
		/// are marked, and only the heightmaps with any marked get a terrain compiler. The heightmaps changed are saved and
		/// repainted one a frame after (see RepaintNext)
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="level">The height its ground is leveled to</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="timer">Times finding the pieces and finding the grass under them apart</param>
		private static void ClearUnderPieces(Vector3 anchor, float level, CityPlan plan, StepTimer timer)
		{
			List<Rect> under = new List<Rect>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZNetView view = instance.Value;
				Vector3 position = instance.Key.GetPosition();
				if (view == null || !instance.Key.GetBool(VillageRecords.BuiltKey) || !plan.Site.Contains(new Vector2(position.x - anchor.x, position.z - anchor.z)) || view.GetComponent<WearNTear>() == null)
				{
					continue;
				}
				foreach (Collider collider in view.GetComponentsInChildren<Collider>())
				{
					if (collider.isTrigger || !collider.enabled)
					{
						continue;
					}
					Bounds bounds = collider.bounds;
					if (bounds.min.y <= level + GroundTouch)
					{
						under.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
					}
				}
			}
			timer.Lap("finding the pieces touching the ground");
			Vector3 middle = anchor + new Vector3((plan.Site.Min.x + plan.Site.Max.x) / 2f, 0f, (plan.Site.Min.y + plan.Site.Max.y) / 2f);
			float radius = Mathf.Max(plan.Site.Max.x - plan.Site.Min.x, plan.Site.Max.y - plan.Site.Min.y) * 0.75f;
			List<Heightmap> maps = new List<Heightmap>();
			Heightmap.FindHeightmap(middle, radius, maps);
			Color dirt = Heightmap.m_paintMaskDirt;
			int painted = 0;
			List<KeyValuePair<Heightmap, TerrainComp>> changedMaps = new List<KeyValuePair<Heightmap, TerrainComp>>();
			foreach (Heightmap map in maps)
			{
				int size = map.m_width + 1;
				bool[] marked = MarkUnder(map, under, size);
				if (marked == null)
				{
					continue;
				}
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
				{
					continue;
				}
				bool changed = false;
				for (int index = 0; index < marked.Length; index++)
				{
					if (!marked[index])
					{
						continue;
					}
					Color paint = terrain.m_paintMask[index];
					// Ground already cleared or paved keeps its paint
					if (paint.r > 0.5f || paint.g > 0.5f || paint.b > 0.5f)
					{
						continue;
					}
					if (!changed)
					{
						terrain.m_nview.ClaimOwnership();
					}
					paint.r = dirt.r;
					paint.g = dirt.g;
					paint.b = dirt.b;
					terrain.m_paintMask[index] = paint;
					terrain.m_modifiedPaint[index] = true;
					painted++;
					changed = true;
				}
				if (changed)
				{
					changedMaps.Add(new KeyValuePair<Heightmap, TerrainComp>(map, terrain));
				}
			}
			timer.Lap("finding the grass under them");
			foreach (KeyValuePair<Heightmap, TerrainComp> changed in changedMaps)
			{
				toRepaint.Enqueue(changed);
			}
			grassMiddle = middle;
			grassRadius = radius;
			Plugin.Log.LogInfo("City: cleared the grass from " + painted + " square meters under the " + under.Count + " parts of its pieces touching the ground, repainting its " + changedMaps.Count + " heightmaps one a frame");
		}

		/// <summary>
		/// Saves and repaints the next heightmap whose paint ClearUnderPieces changed, and once they're all done grows the
		/// city's grass again - one a frame, since saving and repainting all of a city's in one frame takes over a
		/// hundred milliseconds. A heightmap unloaded since is passed over, its change lost with it
		/// </summary>
		private static void RepaintNext()
		{
			if (toRepaint.Count == 0)
			{
				return;
			}
			KeyValuePair<Heightmap, TerrainComp> next = toRepaint.Dequeue();
			if (next.Key != null && next.Value != null && next.Value.m_nview != null && next.Value.m_nview.IsValid())
			{
				next.Value.Save();
				// Only the paint changed, so the heightmap is repainted without rebuilding its mesh and collider
				next.Key.Poke(0, true);
			}
			if (toRepaint.Count == 0 && ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(grassMiddle, grassRadius);
			}
		}

		/// <summary>
		/// Marks the paint cells of a heightmap whose middles lie under any of the rects seen from above, the way
		/// Rect.Contains takes in a point, walking each rect's own cells (see GroundRules.MaskCellSpan)
		/// </summary>
		/// <param name="map">The heightmap</param>
		/// <param name="under">The rects, in world coordinates</param>
		/// <param name="size">How many columns and rows its paint has</param>
		/// <returns>Whether each cell is marked, a row at a time, or null when none is</returns>
		private static bool[] MarkUnder(Heightmap map, List<Rect> under, int size)
		{
			Vector3 origin = map.transform.position;
			int half = (map.m_width + 1) / 2;
			bool[] marked = null;
			foreach (Rect rect in under)
			{
				if (!GroundRules.MaskCellSpan(rect.xMin, rect.xMax, origin.x, half, map.m_scale, size, out int west, out int east) || !GroundRules.MaskCellSpan(rect.yMin, rect.yMax, origin.z, half, map.m_scale, size, out int south, out int north))
				{
					continue;
				}
				marked = (marked ?? new bool[size * size]);
				for (int i = south; i <= north; i++)
				{
					for (int j = west; j <= east; j++)
					{
						marked[i * size + j] = true;
					}
				}
			}
			return(marked);
		}

		/// <summary>
		/// Builds the next batch of a city's items - up to PiecesPerFrame, stopping once the frame's Budget is spent -
		/// noting how far it has got on its anchor
		/// </summary>
		/// <param name="view">The city's anchor, owned by this client</param>
		/// <returns>True while there's more to build</returns>
		private static bool BuildBatch(ZNetView view)
		{
			ZDO zdo = view.GetZDO();
			CityPlan plan = PlanOf(zdo);
			if (plan == null || !orders.TryGetValue(zdo.m_uid, out List<int> order))
			{
				return(false);
			}
			Vector3 anchor = zdo.GetPosition();
			float level = zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			int built = zdo.GetInt(CityAnchor.BuiltCountKey);
			int most = Mathf.Min(order.Count, built + PiecesPerFrame);
			double budget = Budget(anchor);
			CityColors.Scheme scheme = CityColors.Of(zdo);
			long start = System.Diagnostics.Stopwatch.GetTimestamp();
			int end = built;
			while (end < most)
			{
				Build(plan, plan.Items[order[end]], zdo, anchor, level, scheme);
				end++;
				if (Milliseconds(System.Diagnostics.Stopwatch.GetTimestamp() - start) >= budget)
				{
					break;
				}
			}
			long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
			batchTicks += ticks;
			batchWorst = System.Math.Max(batchWorst, ticks);
			batches++;
			batchPieces += end - built;
			zdo.Set(CityAnchor.BuiltCountKey, end);
			if (end < order.Count)
			{
				return(true);
			}
			zdo.Set(CityAnchor.StageKey, (int)Stage.Pieces);
			Plugin.Log.LogInfo("City: built the " + order.Count + " pieces, trees and stakes of the city at " + Coords.Of(anchor));
			// A build cut short and carried on only timed the batches since
			bool whole = (batchPieces >= order.Count);
			Plugin.Log.LogInfo("City timing: building the pieces took " + StepTimer.Format(Milliseconds(batchTicks)) + " over " + batches + " frames of up to " + PiecesPerFrame + " pieces, the slowest " + StepTimer.Format(Milliseconds(batchWorst)) + (whole ? "" : " - carried on from a build cut short"));
			nextCheck = 0f;
			return(false);
		}

		/// <summary>
		/// Works out where one of a city's items stands in the world
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="level">The height its ground is leveled to</param>
		/// <returns>The spot</returns>
		internal static Vector3 SpotOf(CityPlan.Item item, Vector3 anchor, float level)
		{
			return(new Vector3(anchor.x + item.Position.x, level + item.Position.y, anchor.z + item.Position.z));
		}

		/// <summary>
		/// Builds one of a city's items - a design's piece, with its text when it's a sign, marked as the city's fire when
		/// it's the plaza's, in the city's colors when it's a banner, ward or portal (see CityColors), an item or armor
		/// stand with what its design shows on it, an armor stand's linen cape in the city's colors, a chest stocked and
		/// noted as the treasury's when it's one of the Shop's coin chests, and marked as the Player House's when it's one
		/// of its pieces (see CityPlayerHouse), marked as a piece of the gates when it's one (see CityGates.GateKey), a
		/// tree grown the way its sapling grows, a wild plant a design marks, a training dummy, noted as the city's (see
		/// VillageTraining.VillageKey), a hub portal, named after the city until it's joined (see CityHub.NameBuilt), a
		/// rock on a farm's bank, a bush in an open space inside the walls (see CityBushes), the city's standing stone,
		/// marked as the city's so it can't be mined (see CityStone), a feast marked as the city's (see CityFeasts.Mark),
		/// or a sharp stake
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="item">The item</param>
		/// <param name="city">The city's anchor's ZDO</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="level">The height its ground is leveled to</param>
		/// <param name="scheme">The city's color scheme</param>
		private static void Build(CityPlan plan, CityPlan.Item item, ZDO city, Vector3 anchor, float level, CityColors.Scheme scheme)
		{
			Vector3 position = SpotOf(item, anchor, level);
			if (item.Kind == CityPlan.ItemKind.Tree)
			{
				GrowTree(item.Tree, position);
				return;
			}
			if (item.Kind == CityPlan.ItemKind.Wild)
			{
				GrowWild(item.Prefab, position);
				return;
			}
			if (item.Kind == CityPlan.ItemKind.Rock)
			{
				PlaceRock(item.Prefab, position, item.Scale);
				return;
			}
			if (item.Kind == CityPlan.ItemKind.Bush)
			{
				PlaceBush(item, position);
				return;
			}
			if (item.Kind == CityPlan.ItemKind.Plant)
			{
				Plant(item, position);
				return;
			}
			GameObject prefab;
			if (item.Kind == CityPlan.ItemKind.Stake)
			{
				prefab = ZNetScene.instance.GetPrefab(CityPlan.StakePrefab);
			}
			else if (item.Kind == CityPlan.ItemKind.Prefab)
			{
				prefab = ZNetScene.instance.GetPrefab(item.Prefab);
			}
			else
			{
				string banner = CityColors.BannerFor(item.Part.Prefab, scheme);
				prefab = ((banner != item.Part.Prefab) ? (ZNetScene.instance.GetPrefab(banner) ?? item.Part.Resolved) : item.Part.Resolved);
			}
			if (prefab == null)
			{
				return;
			}
			foreach (GameObject instance in VillageBlueprints.Place(prefab, position, item.Rotation))
			{
				Furnish(plan, item, city, anchor, scheme, instance);
			}
		}

		/// <summary>
		/// Gives a piece just built for a city what Build says it has - its text, colors, stock and marks
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="item">The item it was built for</param>
		/// <param name="city">The city's anchor's ZDO</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="scheme">The city's color scheme</param>
		/// <param name="instance">The piece</param>
		private static void Furnish(CityPlan plan, CityPlan.Item item, ZDO city, Vector3 anchor, CityColors.Scheme scheme, GameObject instance)
		{
			ZNetView view = instance.GetComponent<ZNetView>();
			ZDO zdo = ((view != null) ? view.GetZDO() : null);
			if (zdo == null)
			{
				return;
			}
			CityFeasts.Mark(instance);
			CityColors.Tint(instance, zdo, scheme);
			CityHub.NameBuilt(city, plan, item, view);
			if (item.Part != null && item.Part.Text.Length > 0 && instance.GetComponent<Sign>() != null)
			{
				zdo.Set(ZDOVars.s_text, item.Part.Text);
			}
			ItemStand stand = instance.GetComponent<ItemStand>();
			if (item.Part != null && item.Part.Text.Length > 0 && stand != null)
			{
				CityItemStands.Attach(stand, zdo, item.Part.Text);
			}
			ArmorStand armorStand = instance.GetComponent<ArmorStand>();
			if (item.Part != null && item.Part.Text.Length > 0 && armorStand != null)
			{
				CityArmorStands.Dress(armorStand, zdo, item.Part.Text, scheme);
			}
			Container container = instance.GetComponent<Container>();
			if (container != null)
			{
				CityKind kind = CityKind.BaseOf(city);
				CityChests.Mark(zdo, item.Stock, kind == CityKind.Harbor);
				if (item.Stock != null)
				{
					CityStock.Fill(container, CityStock.EntriesFor(kind, item.Stock));
				}
			}
			if (item.Fermenter > 0)
			{
				CityBrewing.Start(zdo, item.Fermenter - 1, CityKind.BaseOf(city) == CityKind.Harbor);
			}
			if (CityPlayerHouse.Has(plan, item))
			{
				CityPlayerHouse.Mark(instance, zdo);
			}
			if (item.Part != null && item.Building < 0 && instance.GetComponent<Door>() != null && System.Array.IndexOf(CityGates.GatePrefabs, item.Part.Prefab) >= 0)
			{
				zdo.Set(CityGates.GateKey, true);
			}
			if (item.Part != null && item.Part.IsFire && item.Building < 0 && Utils.DistanceXZ(item.Position, plan.Fire) < 0.1f)
			{
				zdo.Set(VillagePaths.BonfireKey, true);
			}
			if (item.Kind == CityPlan.ItemKind.Prefab && item.Prefab == VillageTraining.DummyPrefab)
			{
				zdo.Set(VillageTraining.VillageKey, anchor);
			}
			if (item.Kind == CityPlan.ItemKind.Prefab && item.Prefab == CityStone.Prefab)
			{
				zdo.Set(CityStone.StoneKey, true);
			}
			if (item.Music != null)
			{
				zdo.Set(CityMusic.KindKey, item.Music);
			}
		}

		/// <summary>
		/// Plants one of a field's spots with its crop's sapling, or its seed sapling for a spot that grows seeds, turned
		/// at random, the way a village's fields are planted (see FarmFields.Plant) but without the cultivator's effect,
		/// since a city plants thousands at once - planted as long ago as its quarter's stage of the rotation (see
		/// CityFields.PlantedAt), or for the quarter ready on the city's first day, grown already the way the game grows
		/// the sapling (see Plant.Grow) - one of its grown crops at random, scaled between its sizes
		/// </summary>
		/// <param name="item">The plant</param>
		/// <param name="position">Where it grows, on the ground</param>
		private static void Plant(CityPlan.Item item, Vector3 position)
		{
			Crops.Crop crop = Crops.Find(item.Prefab);
			GameObject prefab = ((crop != null) ? ZNetScene.instance.GetPrefab((item.Seed && crop.SeedSapling != null) ? crop.SeedSapling : crop.Sapling) : null);
			if (prefab == null)
			{
				return;
			}
			Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
			Plant sapling = prefab.GetComponent<Plant>();
			// A vine grows against a piece it finds as it grows, so it's left to grow as a sapling
			if (CityFields.GrownAtStart(item.Quarter) && sapling != null && sapling.m_grownPrefabs.Length > 0 && sapling.m_attachDistance <= 0f)
			{
				GameObject grown = Object.Instantiate(sapling.m_grownPrefabs[Random.Range(0, sapling.m_grownPrefabs.Length)], position, rotation);
				ZNetView grownView = grown.GetComponent<ZNetView>();
				if (grownView != null && grownView.GetZDO() != null)
				{
					float scale = Random.Range(sapling.m_minScale, sapling.m_maxScale);
					grownView.SetLocalScale(new Vector3(scale, scale, scale));
				}
				return;
			}
			GameObject instance = Object.Instantiate(prefab, position, rotation);
			ZNetView view = instance.GetComponent<ZNetView>();
			if (view != null && view.IsValid() && ZNet.instance != null)
			{
				view.GetZDO().Set(ZDOVars.s_plantTime, CityFields.PlantedAt(ZNet.instance.GetTime().Ticks, item.Quarter));
			}
		}

		/// <summary>
		/// Builds what a city's farms have past their single pieces - each field's stone fence around its gate toward the
		/// path, the lox pen with its wall and spawners (see FarmPens.Build) and the windmill on its stone base (see
		/// FarmMill.BuildAt) - and notes the fields on the anchor
		/// </summary>
		/// <param name="zdo">The city's anchor's ZDO, owned by this client</param>
		/// <param name="anchor">Where the anchor stands</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <param name="plan">The city's plan</param>
		private static void BuildFarms(ZDO zdo, Vector3 anchor, float level, CityPlan plan)
		{
			List<FarmPens.Pen> pens = new List<FarmPens.Pen>();
			int biome = VillageCooking.BiomeAt(anchor);
			int sections = 0;
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				foreach (CityFarms.Thing thing in farm.Things)
				{
					Vector3 center = anchor + new Vector3(thing.Center.x, level + thing.Level - anchor.y, thing.Center.y);
					if (thing.Kind == CityFarms.Kind.Field)
					{
						sections += FarmFields.BuildFence(center, thing.Yaw, thing.Half, FarmFields.FencePrefab, 0f, biome);
					}
					else if (thing.Kind == CityFarms.Kind.Pen)
					{
						pens.Add(new FarmPens.Pen { Center = center, Yaw = thing.Yaw, Animal = CityFarms.PenAnimal });
					}
					else if (thing.Kind == CityFarms.Kind.Windmill)
					{
						FarmMill.BuildAt(center, thing.Yaw);
					}
				}
			}
			FarmPens.Build(pens, zdo, anchor);
			zdo.Set(CityFarms.FieldsKey, CityFarms.WriteFields(plan.Farms, anchor, level));
			Plugin.Log.LogInfo("City: built " + plan.Farms.Count + " farms with " + sections + " sections of field fence, " + pens.Count + " pens and their windmills");
		}

		/// <summary>
		/// How far from a tree a beehive is checked for, in meters - the 30 the game's cover rays reach to each
		/// side, those slanting between two reaching farther (see Cover.GetCoverForPoint), with room for the tree's crown
		/// </summary>
		private const float TreeHiveReach = 40f;

		/// <summary>
		/// How many ways a tree is turned to find one that leaves the beehives near it happy, evenly around
		/// </summary>
		private const int TreeTurns = 8;

		/// <summary>
		/// Grows a tree of a kind where a design marks one, the way the game grows a sapling into one (see Plant.Grow) -
		/// one of its grown trees at random, turned at random and scaled between its sizes. With beehives near it whose
		/// bees are happy (see Beehive.HaveFreeSpace), it tries its other grown trees, turns and its smallest size in
		/// turn until one leaves them all happy, or else grows the one that leaves the fewest too covered and warns of it
		/// </summary>
		/// <param name="kind">The tree's kind, one of CityPlan.TreeKinds</param>
		/// <param name="position">Where it grows, on the ground</param>
		/// <returns>The tree, or null when the kind has no sapling</returns>
		internal static GameObject GrowTree(string kind, Vector3 position)
		{
			Plant sapling = Sapling(kind);
			if (sapling == null || sapling.m_grownPrefabs.Length == 0)
			{
				Plugin.Log.LogWarning("City: found no sapling for the " + kind + " tree at " + Coords.Of(position, "F1"));
				return(null);
			}
			List<Beehive> hives = HappyHivesNear(position);
			float yaw = Random.Range(0f, 360f);
			float[] sizes = { Random.Range(sapling.m_minScale, sapling.m_maxScale), sapling.m_minScale };
			GameObject kept = null;
			Quaternion keptRotation = Quaternion.Euler(0f, yaw, 0f);
			float keptSize = sizes[0];
			int keptUnhappy = int.MaxValue;
			foreach (GameObject grown in Shuffled(sapling.m_grownPrefabs))
			{
				GameObject tree = Object.Instantiate(grown, position, keptRotation);
				bool better = false;
				foreach (float size in sizes)
				{
					for (int turn = 0; turn < TreeTurns && keptUnhappy > 0; turn++)
					{
						Quaternion rotation = Quaternion.Euler(0f, yaw + turn * 360f / TreeTurns, 0f);
						int unhappy = UnhappyWith(tree, rotation, size, hives);
						if (unhappy < keptUnhappy)
						{
							keptUnhappy = unhappy;
							keptRotation = rotation;
							keptSize = size;
							better = true;
						}
					}
				}
				if (better)
				{
					Discard(kept);
					kept = tree;
				}
				else
				{
					Discard(tree);
				}
				if (keptUnhappy == 0)
				{
					break;
				}
			}
			kept.transform.rotation = keptRotation;
			ZNetView view = kept.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				view.GetZDO().SetRotation(keptRotation);
				view.SetLocalScale(new Vector3(keptSize, keptSize, keptSize));
			}
			else
			{
				kept.transform.localScale = new Vector3(keptSize, keptSize, keptSize);
			}
			if (keptUnhappy > 0)
			{
				Plugin.Log.LogWarning("City: the " + kind + " tree at " + Coords.Of(position, "F1") + " leaves " + keptUnhappy + " beehive" + ((keptUnhappy == 1) ? "" : "s") + " near it too covered for their bees, whichever way it grows");
			}
			return(kept);
		}

		/// <summary>
		/// Finds the loaded beehives within TreeHiveReach of a spot whose bees are happy (see Beehive.HaveFreeSpace) -
		/// those a tree growing there mustn't cover too much
		/// </summary>
		/// <param name="position">The spot</param>
		/// <returns>The hives</returns>
		private static List<Beehive> HappyHivesNear(Vector3 position)
		{
			List<Beehive> near = new List<Beehive>();
			bool synced = false;
			foreach (Beehive hive in LoadedObjects.Hives.Loaded())
			{
				if (hive == null || hive.m_coverPoint == null || Vector3.Distance(hive.transform.position, position) > TreeHiveReach)
				{
					continue;
				}
				// What was built this frame is only in the physics once it's synced
				if (!synced)
				{
					Physics.SyncTransforms();
					synced = true;
				}
				if (hive.HaveFreeSpace())
				{
					near.Add(hive);
				}
			}
			return(near);
		}

		/// <summary>
		/// Turns and sizes a tree the way it's tried, and counts the beehives it leaves too covered for their bees
		/// </summary>
		/// <param name="tree">The tree</param>
		/// <param name="rotation">Which way it's turned</param>
		/// <param name="size">Its size</param>
		/// <param name="hives">The hives whose bees are happy without it (see HappyHivesNear)</param>
		/// <returns>How many it leaves too covered</returns>
		private static int UnhappyWith(GameObject tree, Quaternion rotation, float size, List<Beehive> hives)
		{
			if (hives.Count == 0)
			{
				return(0);
			}
			tree.transform.rotation = rotation;
			tree.transform.localScale = new Vector3(size, size, size);
			Physics.SyncTransforms();
			int unhappy = 0;
			foreach (Beehive hive in hives)
			{
				if (!hive.HaveFreeSpace())
				{
					unhappy++;
				}
			}
			return(unhappy);
		}

		/// <summary>
		/// Takes away a tree tried and not kept - out of the physics at once, before the next is tried, and out of the
		/// world with its ZDO
		/// </summary>
		/// <param name="tree">The tree, or null</param>
		private static void Discard(GameObject tree)
		{
			if (tree == null)
			{
				return;
			}
			tree.SetActive(false);
			ZNetScene.instance.Destroy(tree);
		}

		/// <summary>
		/// Lists a sapling's grown trees in a random order
		/// </summary>
		/// <param name="grown">The grown trees</param>
		/// <returns>The list</returns>
		private static List<GameObject> Shuffled(GameObject[] grown)
		{
			List<GameObject> list = new List<GameObject>(grown);
			for (int i = list.Count - 1; i > 0; i--)
			{
				int pick = Random.Range(0, i + 1);
				GameObject swap = list[i];
				list[i] = list[pick];
				list[pick] = swap;
			}
			return(list);
		}

		/// <summary>
		/// Grows a wild plant a design marks (see CityPlan.WildPlants) where its marker stood, turned at random, ready to
		/// pick the way one the world spawned is
		/// </summary>
		/// <param name="prefab">The plant's prefab</param>
		/// <param name="position">Where it grows</param>
		private static void GrowWild(string prefab, Vector3 position)
		{
			GameObject found = ZNetScene.instance.GetPrefab(prefab);
			if (found == null)
			{
				Plugin.Log.LogWarning("City: found no " + prefab + " to grow at " + Coords.Of(position, "F1"));
				return;
			}
			Object.Instantiate(found, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
		}

		/// <summary>
		/// Places a rock on a farm's bank (see CityBanks.AddRocks) - turned and tipped at random, sunk into the slope by
		/// CityBanks.RockSink at its prefab's size, and scaled to its share of that size, which the rock keeps when it
		/// loads again
		/// </summary>
		/// <param name="prefab">The rock's prefab</param>
		/// <param name="position">Where it stands, on the ground</param>
		/// <param name="scale">Its size, as a share of its prefab's</param>
		private static void PlaceRock(string prefab, Vector3 position, float scale)
		{
			GameObject found = ZNetScene.instance.GetPrefab(prefab);
			if (found == null)
			{
				Plugin.Log.LogWarning("City: found no " + prefab + " to place at " + Coords.Of(position, "F1"));
				return;
			}
			Quaternion rotation = Quaternion.Euler(Random.Range(-CityBanks.RockTilt, CityBanks.RockTilt), Random.Range(0f, 360f), Random.Range(-CityBanks.RockTilt, CityBanks.RockTilt));
			GameObject rock = Object.Instantiate(found, position + Vector3.down * (CityBanks.RockSink * scale), rotation);
			ZNetView view = rock.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				view.SetLocalScale(found.transform.localScale * scale);
			}
		}

		/// <summary>
		/// Places a bush in an open space inside a city's walls (see CityBushes) - turned and sized the way its plan
		/// picked, which the bush keeps when it loads again
		/// </summary>
		/// <param name="item">The bush's item</param>
		/// <param name="position">Where it stands, on the ground</param>
		internal static void PlaceBush(CityPlan.Item item, Vector3 position)
		{
			GameObject found = ZNetScene.instance.GetPrefab(item.Prefab);
			if (found == null)
			{
				Plugin.Log.LogWarning("City: found no " + item.Prefab + " to place at " + Coords.Of(position, "F1"));
				return;
			}
			GameObject bush = Object.Instantiate(found, position, item.Rotation);
			ZNetView view = bush.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				view.SetLocalScale(found.transform.localScale * item.Scale);
			}
		}

		/// <summary>
		/// Finds the sapling a tree of a kind grows from - the planted prefab whose name holds the kind and "sapling"
		/// </summary>
		/// <param name="kind">The tree's kind</param>
		/// <returns>Its sapling, or null when there's none</returns>
		internal static Plant Sapling(string kind)
		{
			foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
			{
				if (prefab == null || prefab.name.IndexOf("sapling", System.StringComparison.OrdinalIgnoreCase) < 0 || !prefab.name.StartsWith(kind, System.StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				Plant plant = prefab.GetComponent<Plant>();
				if (plant != null)
				{
					return(plant);
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out how far a city reaches from its middle - to the farthest corner of its walls or its farms - which it
		/// keeps as its fence, so its rings take in all of it. The circle takes in the wild ground beside its walls and
		/// past its farms too, so the pieces it owns are told by its plan instead (see Village.OwnsPiece)
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>The reach, in meters</returns>
		internal static float Reach(CityPlan plan)
		{
			List<CityLayout.Box> boxes = new List<CityLayout.Box> { plan.Walls.Line };
			boxes.AddRange(plan.Farms.ConvertAll((CityFarms.Farm farm) => farm.Box));
			float reach = 0f;
			foreach (CityLayout.Box box in boxes)
			{
				reach = Mathf.Max(reach, new Vector2(Mathf.Max(-box.Min.x, box.Max.x), Mathf.Max(-box.Min.y, box.Max.y)).magnitude);
			}
			return(reach);
		}

		/// <summary>
		/// Sets a built city up as a village - its buildings as its houses, its paths noted as laid and its houses as
		/// furnished, since it was built whole, its walls as its fence, and its head count, of which NPCs are NPC vikings.
		/// A layout is only noted as built
		/// </summary>
		/// <param name="view">The city's anchor, owned by this client</param>
		/// <param name="plan">The city's plan</param>
		private static void Record(ZNetView view, CityPlan plan)
		{
			ZDO zdo = view.GetZDO();
			Vector3 anchor = zdo.GetPosition();
			if (CityAnchor.IsLayout(zdo.GetPrefab()))
			{
				zdo.Set(CityAnchor.StageKey, (int)Stage.Done);
				Plugin.Log.LogInfo("City: the layout of the city at " + Coords.Of(anchor) + " is built, with " + plan.Buildings.Count + " buildings and no vikings");
				return;
			}
			float level = zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			List<VillagePaths.House> houses = new List<VillagePaths.House>();
			foreach (CityPlan.Building building in plan.Buildings)
			{
				Vector2 center = building.Placed.Center;
				Vector2 half = building.Design.Half;
				List<Vector3> doors = building.Doors.ConvertAll((Vector3 door) => anchor + new Vector3(door.x, level + door.y, door.z));
				houses.Add(new VillagePaths.House { Center = anchor + new Vector3(center.x, level - anchor.y, center.y), HalfSize = half.magnitude, Half = half, Yaw = building.Placed.Yaw, Doors = doors });
			}
			VillagePaths.RecordFounded(zdo);
			zdo.Set(VillagePaths.HousesKey, Village.WriteHouses(houses));
			Village.RecordHouses(zdo, houses);
			VillageFurnishing.MarkFurnished(zdo);
			zdo.Set(VillageFarmhouses.FenceKey, Reach(plan));
			CityKind city = CityKind.Of(zdo);
			zdo.Set(VillageRespawn.HeadCountKey, city.Population);
			// Arendelle's Jarl is Elsa, an NPC viking
			zdo.Set(CityAnchor.NPCsKey, city.NPCs + ((ArendelleFolk.Found(zdo) || Random.value < NPCJarlChance) ? 1 : 0));
			CityMarriage.PickFirstSpouses(zdo);
			zdo.Set(CityAnchor.StageKey, (int)Stage.Done);
			Village.RefreshSoon();
			VillageRespawn.CheckSoon();
			Plugin.Log.LogInfo("City: the " + city.Name + " at " + Coords.Of(anchor) + " is built, with " + houses.Count + " buildings, and its " + city.Population + " vikings are coming");
		}
	}
}
