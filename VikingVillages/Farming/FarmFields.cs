using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays a village's fields as its paths are laid - leveling and tilling each plot's ground, fencing it with stone
	/// around a gate facing the farm's middle and planting every spot of its beds - and tells the vikings what
	/// stands at each spot as they tend them (see VillageLife.FarmJob) - and levels and fences its pens the same way
	/// (see FarmPens)
	/// </summary>
	/// <remarks>
	/// The ground is leveled and tilled with terrain operations of the mod's own, known on every client like the ones
	/// the paths use, since whoever owns the ground applies them by name (see RegisterOps)
	/// </remarks>
	internal static class FarmFields
	{
		/// <summary>
		/// The fence a field is built with, and the gate of a field or pen - the roundpole gate, or the iron gate in the
		/// Ashlands
		/// </summary>
		internal const string FencePrefab = "stone_fence";
		internal const string GatePrefab = "wood_fence_gate";
		internal const string AshlandsGatePrefab = "stave_gate";

		/// <summary>
		/// How far above the ground the roundpole gate's middle stands, and how far its middle is off its hinge side, in
		/// meters, so it sits in its section of fence - the iron gate stands on the ground, centered
		/// </summary>
		private const float GateLift = 1f;
		private const float GateShift = 0.2f;

		/// <summary>
		/// The names of the terrain operations that level and till a field's ground, and till a spot of it again
		/// </summary>
		private const string LevelOpName = "kriona_VikingVillages_fieldLevel";
		private const string TillOpName = "kriona_VikingVillages_fieldTill";
		private const string PenLevelOpName = "kriona_VikingVillages_penLevel";

		/// <summary>
		/// The hoe's path the operations are copied from
		/// </summary>
		private const string PathPiece = "path_v2";

		/// <summary>
		/// How far each leveling operation levels, how far it tills, how far apart they're laid across a plot, and how
		/// far tilling a spot reaches, in meters - the tilling reaching well past the spots between them, since the ground
		/// only counts as tilled where it's painted more than halfway (see Heightmap.IsCultivated)
		/// </summary>
		private const float LevelRadius = 1f;
		private const float LevelPaintRadius = 2f;
		private const float LevelStep = 1.5f;
		private const float TillRadius = 1.25f;

		/// <summary>
		/// How far from a spot a plant counts as growing there, and how far a vine reaches from its spot and still counts,
		/// in meters
		/// </summary>
		private const float SpotReach = 0.3f;
		private const float VineReach = 1f;

		/// <summary>
		/// The covering circles a plot is kept clear of paths with - how far apart along it and how far out each reaches
		/// past the fence, in meters
		/// </summary>
		private const float KeepStep = 4f;
		private const float KeepMargin = 1.2f;

		/// <summary>
		/// The mod's terrain operations, held inactive
		/// </summary>
		private static GameObject opHolder;
		private static GameObject levelOp;
		private static GameObject tillOp;
		private static GameObject penLevelOp;

		/// <summary>
		/// Adds the terrain operations that level and till a field, and level a pen, to the game's, building them the
		/// first time
		/// </summary>
		/// <param name="db">The ObjectDB, as it wakes</param>
		public static void RegisterOps(ObjectDB db)
		{
			TerrainOp path = db.m_terrainOps.Find((TerrainOp op) => op != null && op.name == PathPiece);
			if (path == null)
			{
				return;
			}
			// The paint is centered on each operation, rather than half a meter off it the way the game's own snap to its
			// grid, and has no curve, so it fades only at its very edge
			if (levelOp == null)
			{
				levelOp = CopyOp(path, LevelOpName);
				TerrainOp.Settings settings = new TerrainOp.Settings();
				settings.m_level = true;
				settings.m_levelRadius = LevelRadius;
				settings.m_square = true;
				settings.m_smooth = false;
				settings.m_paintCleared = true;
				settings.m_paintType = TerrainModifier.PaintType.Cultivate;
				settings.m_paintRadius = LevelPaintRadius;
				settings.m_paintCurve = null;
				settings.m_halfOffset = false;
				levelOp.GetComponent<TerrainOp>().m_settings = settings;
			}
			if (tillOp == null)
			{
				tillOp = CopyOp(path, TillOpName);
				TerrainOp.Settings settings = new TerrainOp.Settings();
				settings.m_level = false;
				settings.m_raise = false;
				settings.m_smooth = false;
				settings.m_paintCleared = true;
				settings.m_paintType = TerrainModifier.PaintType.Cultivate;
				settings.m_paintRadius = TillRadius;
				settings.m_paintCurve = null;
				settings.m_halfOffset = false;
				tillOp.GetComponent<TerrainOp>().m_settings = settings;
			}
			if (penLevelOp == null)
			{
				penLevelOp = CopyOp(path, PenLevelOpName);
				TerrainOp.Settings settings = new TerrainOp.Settings();
				settings.m_level = true;
				settings.m_levelRadius = LevelRadius;
				settings.m_square = true;
				settings.m_smooth = false;
				settings.m_paintCleared = false;
				settings.m_halfOffset = false;
				penLevelOp.GetComponent<TerrainOp>().m_settings = settings;
			}
			Register(db, levelOp, LevelOpName);
			Register(db, tillOp, TillOpName);
			Register(db, penLevelOp, PenLevelOpName);
		}

		/// <summary>
		/// Copies the hoe's path as a terrain operation of the mod's own, kept inactive and without the path's piece or
		/// what it spawns
		/// </summary>
		/// <param name="path">The hoe's path</param>
		/// <param name="name">The copy's name</param>
		/// <returns>The copy, whose settings are the caller's to set</returns>
		private static GameObject CopyOp(TerrainOp path, string name)
		{
			if (opHolder == null)
			{
				opHolder = new GameObject("VikingVillages field ops");
				opHolder.SetActive(false);
				Object.DontDestroyOnLoad(opHolder);
			}
			GameObject copy = Object.Instantiate(path.gameObject, opHolder.transform, false);
			copy.name = name;
			Piece piece = copy.GetComponent<Piece>();
			if (piece != null)
			{
				Object.DestroyImmediate(piece);
			}
			copy.GetComponent<TerrainOp>().m_spawnOnPlaced = null;
			return(copy);
		}

		/// <summary>
		/// Adds one of the mod's terrain operations to the game's, by its name
		/// </summary>
		/// <param name="db">The ObjectDB</param>
		/// <param name="holder">The operation's object</param>
		/// <param name="name">Its name</param>
		private static void Register(ObjectDB db, GameObject holder, string name)
		{
			TerrainOp op = holder.GetComponent<TerrainOp>();
			if (!db.m_terrainOps.Contains(op))
			{
				db.m_terrainOps.Add(op);
			}
			db.m_terrainOpsByHash[name.GetStableHashCode()] = op;
		}

		/// <summary>
		/// Keeps a village's paths, and what's put up along them, off its plots - each covered by circles along it that
		/// the paths steer around
		/// </summary>
		/// <param name="grid">The village's ground</param>
		/// <param name="plots">Its plots</param>
		public static void Keep(VillagePaths.Grid grid, List<FarmPlots.Plot> plots)
		{
			List<VillagePaths.Blocker> blockers = new List<VillagePaths.Blocker>();
			foreach (FarmPlots.Plot plot in plots)
			{
				Vector2 half = FarmPlots.FenceHalf(plot.Beds.Count);
				float radius = Mathf.Sqrt(half.x * half.x + (KeepStep / 2f) * (KeepStep / 2f)) + KeepMargin;
				for (float along = -half.y; along <= half.y + 0.01f; along += KeepStep)
				{
					blockers.Add(new VillagePaths.Blocker { Center = FarmPlots.ToWorld(plot, new Vector2(0f, along)), Radius = radius, Kind = VillagePaths.Kind.Avoid });
				}
			}
			grid.Mark(blockers);
		}

		/// <summary>
		/// Lays a village's fields once its ground is reshaped - each leveled at the height of its ground, tilled, fenced
		/// and planted - noting the height each was leveled at on the farm's generator
		/// </summary>
		/// <param name="plots">The village's plots</param>
		/// <param name="generator">The farm's generator, owned by this client</param>
		/// <param name="farm">Where the generator stands</param>
		public static void Build(List<FarmPlots.Plot> plots, ZDO generator, Vector3 farm)
		{
			if (plots.Count == 0 || ZNetScene.instance == null)
			{
				return;
			}
			int planted = 0;
			int sections = 0;
			int biome = VillageCooking.BiomeAt(farm);
			foreach (FarmPlots.Plot plot in plots)
			{
				Vector2 half = FarmPlots.FenceHalf(plot.Beds.Count);
				plot.Center.y = LevelHeight(plot.Center, plot.Yaw, half);
				Level(plot.Center, plot.Yaw, half, true);
				sections += BuildFence(plot.Center, plot.Yaw, half, FencePrefab, 0f, biome);
				// Each spot is tilled on its own as well, so the ground right under every plant is tilled however the
				// leveling's paint fell
				foreach (FarmPlots.Spot spot in FarmPlots.Spots(plot))
				{
					Till(spot.Position);
					if (Plant(spot) != null)
					{
						planted++;
					}
				}
			}
			generator.Set(FarmPlots.PlotsKey, FarmPlots.Write(plots));
			Plugin.Log.LogInfo("Laid " + plots.Count + " fields in the village at " + farm.ToString("F0") + ", with " + sections + " sections of fence and " + planted + " plants");
		}

		/// <summary>
		/// Works out the height a fenced field or pen is leveled at - the middle of the ground under it, so as little is
		/// moved as can be
		/// </summary>
		/// <param name="center">Its middle</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <returns>The height</returns>
		internal static float LevelHeight(Vector3 center, float yaw, Vector2 half)
		{
			List<float> heights = new List<float>();
			for (int x = -1; x <= 1; x++)
			{
				for (int z = -1; z <= 1; z++)
				{
					heights.Add(ZoneSystem.instance.GetGroundHeight(center + FarmPlots.Turn(new Vector3(x * half.x, 0f, z * half.y), yaw)));
				}
			}
			heights.Sort();
			return(heights[heights.Count / 2]);
		}

		/// <summary>
		/// Levels a fenced field's or pen's ground out past its fence, tilling it for a field
		/// </summary>
		/// <param name="center">Its middle, at the height to level to</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <param name="till">True to till the ground as it's leveled</param>
		internal static void Level(Vector3 center, float yaw, Vector2 half, bool till)
		{
			GameObject op = (till ? levelOp : penLevelOp);
			if (op == null)
			{
				return;
			}
			Vector2 reach = half + new Vector2(FarmPlots.FenceReach, FarmPlots.FenceReach);
			for (float x = -reach.x; x <= reach.x + 0.01f; x += LevelStep)
			{
				for (float z = -reach.y; z <= reach.y + 0.01f; z += LevelStep)
				{
					Object.Instantiate(op, center + FarmPlots.Turn(new Vector3(x, 0f, z), yaw), Quaternion.Euler(0f, yaw, 0f));
				}
			}
		}

		/// <summary>
		/// Puts up the fence of a field or pen, with its gate on the side facing the farm's middle - a roundpole gate, or
		/// an iron gate in the Ashlands
		/// </summary>
		/// <param name="center">Its middle, at the height it's leveled at</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <param name="fencePrefab">The fence it's built with</param>
		/// <param name="shift">How far the fence's middle is off the middle of its length, in meters</param>
		/// <param name="biome">The village's biome, by VikingGear's order, which picks its gate</param>
		/// <returns>How many sections it put up</returns>
		internal static int BuildFence(Vector3 center, float yaw, Vector2 half, string fencePrefab, float shift, int biome)
		{
			GameObject fence = ZNetScene.instance.GetPrefab(fencePrefab);
			bool ashlands = (biome == ResourceBook.AshLands);
			GameObject gate = ZNetScene.instance.GetPrefab(ashlands ? AshlandsGatePrefab : GatePrefab);
			float gateShift = (ashlands ? 0f : GateShift);
			float gateLift = (ashlands ? 0f : GateLift);
			if (fence == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + fencePrefab + " prefab to fence a village's field or pen");
				return(0);
			}
			int built = 0;
			foreach (FarmPlots.Section section in FarmPlots.Fence(half))
			{
				Quaternion facing = Quaternion.Euler(0f, yaw + (section.Along ? 90f : 0f), 0f);
				Vector3 at = center + FarmPlots.Turn(new Vector3(section.Local.x, 0f, section.Local.y), yaw);
				GameObject instance;
				if (section.Gate && gate != null)
				{
					instance = Object.Instantiate(gate, at + facing * Vector3.right * gateShift + Vector3.up * gateLift, facing);
				}
				else
				{
					instance = Object.Instantiate(fence, at + facing * Vector3.right * shift, facing);
				}
				VillageRecords.MarkBuilt(instance);
				built++;
			}
			return(built);
		}

		/// <summary>
		/// Plants a spot of a field, the way a player's cultivator does - its crop's sapling, or its seed sapling for a
		/// spot that grows seeds - turned at random
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The sapling, or null when the game has none for the crop</returns>
		public static GameObject Plant(FarmPlots.Spot spot)
		{
			Crops.Crop crop = Crops.Find(spot.Crop);
			if (crop == null || ZNetScene.instance == null)
			{
				return(null);
			}
			GameObject prefab = ZNetScene.instance.GetPrefab((spot.Seed && crop.SeedSapling != null) ? crop.SeedSapling : crop.Sapling);
			if (prefab == null)
			{
				return(null);
			}
			Vector3 at = spot.Position;
			at.y = ZoneSystem.instance.GetGroundHeight(at);
			GameObject instance = Object.Instantiate(prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			Piece piece = instance.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_placeEffect.Create(at, instance.transform.rotation, instance.transform);
			}
			return(instance);
		}

		/// <summary>
		/// Tills a spot of a field, the way the cultivator does - as it's laid, and again when its ground has lost its
		/// tilling, painted over by a path, say
		/// </summary>
		/// <param name="spot">The spot</param>
		public static void Till(Vector3 spot)
		{
			if (tillOp != null)
			{
				Object.Instantiate(tillOp, spot, Quaternion.identity);
			}
		}

		/// <summary>
		/// Checks whether the ground at a spot is tilled
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it is, or when its ground isn't loaded to tell</returns>
		public static bool Tilled(Vector3 spot)
		{
			Heightmap ground = Heightmap.FindHeightmap(spot);
			return(ground == null || ground.IsCultivated(spot));
		}

		/// <summary>
		/// Checks whether anything of a crop grows at a spot of a field - a sapling, a grown plant or, for a vine, any of
		/// it near enough
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when something does</returns>
		public static bool Growing(FarmPlots.Spot spot)
		{
			Crops.Crop crop = Crops.Find(spot.Crop);
			bool vine = (crop != null && crop.Vine);
			Collider[] hits = Physics.OverlapSphere(spot.Position + Vector3.up * 0.3f, (vine ? VineReach : SpotReach) + 0.3f);
			foreach (Collider hit in hits)
			{
				if (hit == null)
				{
					continue;
				}
				if (Utils.DistanceXZ(hit.transform.position, spot.Position) > (vine ? VineReach : SpotReach))
				{
					continue;
				}
				if (vine ? hit.GetComponentInParent<Vine>() != null || hit.GetComponentInParent<Plant>() != null : hit.GetComponentInParent<Plant>() != null || hit.GetComponentInParent<Pickable>() != null)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point stands inside one of a village's plots, inside its fence
		/// </summary>
		/// <param name="plots">The plots</param>
		/// <param name="point">The point</param>
		/// <returns>The plot, or null when it's in none</returns>
		public static FarmPlots.Plot PlotAt(List<FarmPlots.Plot> plots, Vector3 point)
		{
			foreach (FarmPlots.Plot plot in plots)
			{
				Vector3 local = FarmPlots.Turn(point - plot.Center, -plot.Yaw);
				Vector2 half = FarmPlots.FenceHalf(plot.Beds.Count);
				if (Mathf.Abs(local.x) < half.x && Mathf.Abs(local.z) < half.y)
				{
					return(plot);
				}
			}
			return(null);
		}
	}
}
