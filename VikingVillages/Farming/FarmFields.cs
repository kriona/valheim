using System.Collections.Generic;
using Kriona.Shared;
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
		internal const string AshlandsGatePrefab = "iron_grate";

		/// <summary>
		/// How far above the ground the roundpole gate's and the iron gate's pivots stand, and how far the roundpole
		/// gate's middle is off its pivot, in meters, so it sits in its section of fence - the iron gate's middle is
		/// at its pivot
		/// </summary>
		private const float GateLift = 1f;
		private const float GateShift = 0.2f;

		/// <summary>
		/// The wall a pen for big animals that would step over a fence is built with - the 4x2 stone wall, two meters high,
		/// with the 2x1 stone wall stacked two high for a section half as long - and the wooden gate in it, three meters
		/// high, or the iron gate in the Ashlands
		/// </summary>
		internal const string WallPrefab = "stone_wall_4x2";
		internal const string ShortWallPrefab = "stone_wall_2x1";
		internal const string WallGatePrefab = "wood_gate";

		/// <summary>
		/// How far above the ground the middle of the 4x2 wall and of each 2x1 wall stands, in meters - each stands on its
		/// middle, the 2x1 walls one on the other - and how far above it the pivots of the wooden gate and the iron gate
		/// stand, both centered in their section and three meters high
		/// </summary>
		private const float WallLift = 1f;
		private static readonly float[] ShortWallLifts = { 0.5f, 1.5f };
		private const float WallGateLift = 1f;

		/// <summary>
		/// The names of the terrain operations that till a field's leveled ground, and till a spot of it
		/// </summary>
		private const string WideTillOpName = "kriona_VikingVillages_fieldTillWide";
		private const string TillOpName = "kriona_VikingVillages_fieldTill";

		/// <summary>
		/// The hoe's path the operations are copied from
		/// </summary>
		private const string PathPiece = "path_v2";

		/// <summary>
		/// How far past a fence's reach the ground is leveled, how far each of the tilling operations laid across a field
		/// reaches, how far apart they're laid, and how far tilling a spot reaches, in meters - the tilling reaching well
		/// past the spots between them, since the ground only counts as tilled where it's painted more than halfway (see
		/// Heightmap.IsCultivated)
		/// </summary>
		internal const float LevelMargin = 0.5f;
		private const float WideTillRadius = 2f;
		private const float TillStep = 1.5f;
		private const float TillRadius = 1.25f;

		/// <summary>
		/// How far past the inside of a fence the ground is leveled, in meters
		/// </summary>
		internal const float LevelReach = FarmPlots.FenceReach + LevelMargin;

		/// <summary>
		/// How steeply the ground in front of a field's or pen's gate climbs or drops to its leveled ground, as the rise
		/// over the run, how far out past the leveled ground it's sloped - far enough for the most a plot's ground rises
		/// or falls (see FarmPlots.MaxUnevenness) - and how far either side of the gate's middle, in meters, and how far
		/// the ground it slopes keeps from building pieces, in meters
		/// </summary>
		internal const float GateWaySlope = 0.5f;
		internal const float GateWayLength = FarmPlots.MaxUnevenness / GateWaySlope;
		internal const float GateWayHalf = 1.5f;
		private const float GateWayKeep = 0.75f;

		/// <summary>
		/// How far from a spot a plant counts as growing there, and how far a vine reaches from its spot and still counts,
		/// in meters
		/// </summary>
		private const float SpotReach = 0.3f;
		private const float VineReach = 1f;

		/// <summary>
		/// The colliders found around a spot while checking whether something grows there (see Growing), kept between
		/// checks so a look over a whole field makes no new lists
		/// </summary>
		private static readonly Collider[] growingHits = new Collider[64];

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
		private static GameObject wideTillOp;
		private static GameObject tillOp;

		/// <summary>
		/// Adds the terrain operations that till a field to the game's, building them the first time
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
			if (wideTillOp == null)
			{
				wideTillOp = CopyOp(path, WideTillOpName);
				wideTillOp.GetComponent<TerrainOp>().m_settings = TillSettings(WideTillRadius);
			}
			if (tillOp == null)
			{
				tillOp = CopyOp(path, TillOpName);
				tillOp.GetComponent<TerrainOp>().m_settings = TillSettings(TillRadius);
			}
			Register(db, wideTillOp, WideTillOpName);
			Register(db, tillOp, TillOpName);
		}

		/// <summary>
		/// Makes the settings of a terrain operation that only tills, painting the ground cultivated without changing its
		/// height
		/// </summary>
		/// <param name="radius">How far it reaches, in meters</param>
		/// <returns>The settings</returns>
		private static TerrainOp.Settings TillSettings(float radius)
		{
			TerrainOp.Settings settings = new TerrainOp.Settings();
			settings.m_level = false;
			settings.m_raise = false;
			settings.m_smooth = false;
			settings.m_paintCleared = true;
			settings.m_paintType = TerrainModifier.PaintType.Cultivate;
			settings.m_paintRadius = radius;
			settings.m_paintCurve = null;
			settings.m_halfOffset = false;
			return(settings);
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
		/// Lays a village's fields once its ground is reshaped - each leveled at the height of its ground, with the ground
		/// in front of its gate sloped to it, tilled, fenced and planted - noting the height each was leveled at on the
		/// farm's generator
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
				LevelGateWay(plot.Center, plot.Yaw, half);
				sections +=BuildFence(plot.Center, plot.Yaw, half, FencePrefab, 0f, biome);
				// Each spot is tilled on its own as well, so the ground right under every plant is tilled however the
				// leveling's paint fell. The whole field is planted at once, without the cultivator's effect for each plant
				foreach (FarmPlots.Spot spot in FarmPlots.Spots(plot))
				{
					Till(spot.Position);
					if (Plant(spot, false) != null)
					{
						planted++;
					}
				}
			}
			generator.Set(FarmPlots.PlotsKey, FarmPlots.Write(plots));
			Plugin.Log.LogInfo("Laid " + plots.Count + " fields in the village at " + Coords.Of(farm) + ", with " + sections + " sections of fence and " + planted + " plants");
		}

		/// <summary>
		/// Works out the height a fenced field or pen is leveled at - the middle of the ground under it, so as little is
		/// moved as can be, though no lower than FarmPlots.WaterClearance above the water, so one by the water is raised
		/// out of it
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
			return(MiddleHeight(heights, ZoneSystem.instance.m_waterLevel));
		}

		/// <summary>
		/// Picks the middle of some heights of the ground, though no lower than FarmPlots.WaterClearance above the water
		/// </summary>
		/// <param name="heights">The heights, sorted in place</param>
		/// <param name="water">The water's height</param>
		/// <returns>The height</returns>
		internal static float MiddleHeight(List<float> heights, float water)
		{
			heights.Sort();
			return(Mathf.Max(heights[heights.Count / 2], water + FarmPlots.WaterClearance));
		}

		/// <summary>
		/// Notes the ground leveled for a field, pen or windmill, out past its fence, the way a house's footprint is
		/// noted, for the village's ground to be fitted to (see VillagePaths.Grid.FitToPlots)
		/// </summary>
		/// <param name="center">Its middle</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <returns>The ground</returns>
		internal static VillagePaths.House LeveledGround(Vector3 center, float yaw, Vector2 half)
		{
			return(new VillagePaths.House { Center = center, Yaw = yaw, Half = half + new Vector2(LevelReach, LevelReach) });
		}

		/// <summary>
		/// Levels a fenced field's or pen's ground out past its fence perfectly flat, tilling it for a field
		/// </summary>
		/// <remarks>
		/// The ground is set to the height straight on the terrain, the way the village's ground is reshaped (see
		/// VillagePaths.Reshape), rather than with level operations - each of those works out its change from the ground's
		/// height as last built, so overlapping ones laid in the same frame would each add the change again, raising or
		/// sinking the ground where they overlap. The tilling is painted with operations that only paint, which don't
		/// depend on the ground's height
		/// </remarks>
		/// <param name="center">Its middle, at the height to level to</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <param name="till">True to till the ground once it's leveled</param>
		internal static void Level(Vector3 center, float yaw, Vector2 half, bool till)
		{
			Vector2 reach = half + new Vector2(LevelReach, LevelReach);
			SetHeight(center, yaw, reach, center.y);
			if (!till || wideTillOp == null)
			{
				return;
			}
			for (float x = -reach.x; x <= reach.x + 0.01f; x += TillStep)
			{
				for (float z = -reach.y; z <= reach.y + 0.01f; z += TillStep)
				{
					TerrainBatch.Apply(wideTillOp, center + FarmPlots.Turn(new Vector3(x, 0f, z), yaw));
				}
			}
		}

		/// <summary>
		/// Sets the ground across a turned rectangle to a height, on every heightmap it reaches, and rebuilds them at once
		/// </summary>
		/// <param name="center">The rectangle's middle</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="reach">Half its size across and along it, in meters</param>
		/// <param name="height">The height</param>
		private static void SetHeight(Vector3 center, float yaw, Vector2 reach, float height)
		{
			ShapeGround(center, reach.magnitude + 1f, (Vector3 vertex, float ground) =>
			{
				Vector3 local = FarmPlots.Turn(vertex - center, -yaw);
				return((Mathf.Abs(local.x) > reach.x || Mathf.Abs(local.z) > reach.y) ? (float?)null : height);
			});
		}

		/// <summary>
		/// Slopes the ground in front of a field's or pen's gate to its leveled ground, so the way in through the gate
		/// climbs or drops no steeper than GateWaySlope rather than leaving a step at the leveled ground's edge - GateWayHalf
		/// either side of the gate's middle and GateWayLength out, moving the ground only toward the level (see
		/// GateWayHeight) and leaving it alone within GateWayKeep of a building piece
		/// </summary>
		/// <remarks>
		/// Laid after the ground is leveled and before the fence is put up, so its own fence and gate aren't among the
		/// pieces it keeps clear of
		/// </remarks>
		/// <param name="center">Its middle, at the height it's leveled at</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		internal static void LevelGateWay(Vector3 center, float yaw, Vector2 half)
		{
			float start = GateWayStart(half);
			int pieces = LayerMask.GetMask("piece");
			float radius = new Vector2(start + GateWayLength, Mathf.Abs(FarmPlots.GateAlong) + GateWayHalf).magnitude + 1f;
			ShapeGround(center, radius, (Vector3 vertex, float ground) =>
			{
				Vector3 local = FarmPlots.Turn(vertex - center, -yaw);
				if (!InGateWay(local, half))
				{
					return(null);
				}
				float height = GateWayHeight(ground, center.y, local.x - start);
				if (Mathf.Abs(height - ground) < 0.01f)
				{
					return(null);
				}
				Vector3 low = new Vector3(vertex.x, Mathf.Min(ground, height), vertex.z);
				Vector3 high = new Vector3(vertex.x, Mathf.Max(ground, height) + GateWayKeep, vertex.z);
				if (Physics.CheckCapsule(low, high, GateWayKeep, pieces, QueryTriggerInteraction.Ignore))
				{
					return(null);
				}
				return(height);
			});
		}

		/// <summary>
		/// Gets how far out from a field's or pen's middle, across it, its leveled ground ends on its gate's side - where
		/// the ground in front of its gate starts to slope
		/// </summary>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <returns>The distance, in meters</returns>
		internal static float GateWayStart(Vector2 half)
		{
			return(half.x + FarmPlots.FenceReach + LevelMargin);
		}

		/// <summary>
		/// Checks whether a point in a field's or pen's frame lies in the way in front of its gate that's sloped to its
		/// leveled ground - past the leveled ground on the gate's side, no more than GateWayLength out, and within
		/// GateWayHalf of the gate's middle along that side
		/// </summary>
		/// <param name="local">The point, across along x and along along z</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool InGateWay(Vector3 local, Vector2 half)
		{
			float start = GateWayStart(half);
			return(local.x > start && local.x <= start + GateWayLength && Mathf.Abs(local.z - FarmPlots.GateAlong) <= GateWayHalf);
		}

		/// <summary>
		/// Works out the height of the ground in front of a gate, a distance out past the leveled ground - left where it
		/// stands when it's within GateWaySlope of the level for that distance, or else moved toward the level until it is
		/// </summary>
		/// <param name="ground">The ground's height there</param>
		/// <param name="level">The height the field or pen is leveled at</param>
		/// <param name="distance">How far out past the leveled ground it is, in meters</param>
		/// <returns>The height</returns>
		internal static float GateWayHeight(float ground, float level, float distance)
		{
			float rise = GateWaySlope * Mathf.Max(0f, distance);
			return(Mathf.Clamp(ground, level - rise, level + rise));
		}

		/// <summary>
		/// Sets the ground on every heightmap within a distance of a point to the heights a function gives each of its
		/// vertices, the way a level operation does, and rebuilds them at once
		/// </summary>
		/// <param name="center">The middle of the ground to set</param>
		/// <param name="radius">How far from it the ground is set, in meters</param>
		/// <param name="heightAt">The height for a vertex, given where it stands and the ground's height there now, or
		/// null to leave it</param>
		private static void ShapeGround(Vector3 center, float radius, System.Func<Vector3, float, float?> heightAt)
		{
			List<Heightmap> maps = new List<Heightmap>();
			Heightmap.FindHeightmap(center, radius, maps);
			foreach (Heightmap map in maps)
			{
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
				{
					continue;
				}
				terrain.m_nview.ClaimOwnership();
				int size = terrain.m_width + 1;
				int middle = map.m_width / 2;
				bool changed = false;
				for (int i = 0; i < size; i++)
				{
					for (int j = 0; j < size; j++)
					{
						Vector3 vertex = map.transform.position + new Vector3((j - middle) * map.m_scale, 0f, (i - middle) * map.m_scale);
						float ground = map.GetHeight(j, i);
						float? height = heightAt(vertex, ground);
						if (height == null)
						{
							continue;
						}
						int index = i * size + j;
						float change = height.Value - ground;
						terrain.m_levelDelta[index] = Mathf.Clamp(terrain.m_levelDelta[index] + change + terrain.m_smoothDelta[index], -8f, 8f);
						terrain.m_smoothDelta[index] = 0f;
						terrain.m_modifiedHeight[index] = true;
						changed = true;
					}
				}
				if (changed)
				{
					terrain.Save();
					// Rebuilt at once, so what's leveled after this frame starts from the ground as it now stands
					map.Poke(0, false);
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
		/// <param name="openBack">Whether to leave out the side opposite its gate, for a pen against the village's stake
		/// wall</param>
		/// <returns>How many sections it put up</returns>
		internal static int BuildFence(Vector3 center, float yaw, Vector2 half, string fencePrefab, float shift, int biome, bool openBack = false)
		{
			GameObject fence = ZNetScene.instance.GetPrefab(fencePrefab);
			bool ashlands = (biome == ResourceBook.AshLands);
			GameObject gate = ZNetScene.instance.GetPrefab(ashlands ? AshlandsGatePrefab : GatePrefab);
			float gateShift = (ashlands ? 0f : GateShift);
			if (fence == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + fencePrefab + " prefab to fence a village's field or pen");
				return(0);
			}
			int built = 0;
			List<FarmPlots.Section> sections = FarmPlots.Fence(half);
			foreach (FarmPlots.Section section in (openBack ? FarmPlots.WithoutBack(sections) : sections))
			{
				Quaternion facing = Quaternion.Euler(0f, yaw + (section.Along ? 90f : 0f), 0f);
				Vector3 at = center + FarmPlots.Turn(new Vector3(section.Local.x, 0f, section.Local.y), yaw);
				GameObject instance;
				if (section.Gate && gate != null)
				{
					instance = Object.Instantiate(gate, at + facing * Vector3.right * gateShift + Vector3.up * GateLift, facing);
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
		/// Puts up the wall of a pen, with its gate on the side facing the farm's middle - a 4x2 stone wall for each
		/// section of it, two 2x1 stone walls one on the other for a short one, and the wooden gate, or the iron gate in
		/// the Ashlands (see FarmPlots.Walls)
		/// </summary>
		/// <param name="center">Its middle, at the height it's leveled at</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half its size inside its wall, across and along it, in meters</param>
		/// <param name="biome">The village's biome, by VikingGear's order, which picks its gate</param>
		/// <param name="openBack">Whether to leave out the side opposite its gate, for a pen against the village's stake
		/// wall</param>
		/// <returns>How many pieces it put up</returns>
		internal static int BuildWall(Vector3 center, float yaw, Vector2 half, int biome, bool openBack)
		{
			GameObject wall = ZNetScene.instance.GetPrefab(WallPrefab);
			GameObject shortWall = ZNetScene.instance.GetPrefab(ShortWallPrefab);
			GameObject gate = ZNetScene.instance.GetPrefab((biome == ResourceBook.AshLands) ? AshlandsGatePrefab : WallGatePrefab);
			if (wall == null || shortWall == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + WallPrefab + " or " + ShortWallPrefab + " prefab to wall a village's pen");
				return(0);
			}
			int built = 0;
			List<FarmPlots.Section> sections = FarmPlots.Walls(half);
			foreach (FarmPlots.Section section in (openBack ? FarmPlots.WithoutBack(sections) : sections))
			{
				Quaternion facing = Quaternion.Euler(0f, yaw + (section.Along ? 90f : 0f), 0f);
				Vector3 at = center + FarmPlots.Turn(new Vector3(section.Local.x, 0f, section.Local.y), yaw);
				if (section.Gate && gate != null)
				{
					VillageRecords.MarkBuilt(Object.Instantiate(gate, at + Vector3.up * WallGateLift, facing));
					built++;
				}
				else if (section.Long)
				{
					VillageRecords.MarkBuilt(Object.Instantiate(wall, at + Vector3.up * WallLift, facing));
					built++;
				}
				else
				{
					foreach (float lift in ShortWallLifts)
					{
						VillageRecords.MarkBuilt(Object.Instantiate(shortWall, at + Vector3.up * lift, facing));
						built++;
					}
				}
			}
			return(built);
		}

		/// <summary>
		/// Plants a spot of a field, the way a player's cultivator does - its crop's sapling, or its seed sapling for a
		/// spot that grows seeds - turned at random
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="effects">Whether the cultivator's effect plays, as when a viking plants it, rather than a field
		/// planted whole as its village is laid</param>
		/// <returns>The sapling, or null when the game has none for the crop</returns>
		public static GameObject Plant(FarmPlots.Spot spot, bool effects)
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
			Piece piece = (effects ? instance.GetComponent<Piece>() : null);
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
				TerrainBatch.Apply(tillOp, spot);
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
			Vector3 middle = spot.Position + Vector3.up * 0.3f;
			float radius = (vine ? VineReach : SpotReach) + 0.3f;
			// A full buffer may have left colliders out, so the spot is looked at again with a list of every one
			int count = Physics.OverlapSphereNonAlloc(middle, radius, growingHits);
			Collider[] hits = growingHits;
			if (count >= growingHits.Length)
			{
				hits = Physics.OverlapSphere(middle, radius);
				count = hits.Length;
			}
			for (int i = 0; i < count; i++)
			{
				Collider hit = hits[i];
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
