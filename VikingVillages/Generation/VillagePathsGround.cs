using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Reshaping the ground around a village - flattening it with the game's terrain operations, moving what stands in
	/// the way, and finding and leveling the spot for its fire
	/// </summary>
	internal static partial class VillagePaths
	{
		/// <summary>
		/// Reshapes the ground around a village to the grid's flattened heights, the way a level operation does, and
		/// moves what stands on the ground - trees, rocks, bushes and the rest - up or down with it
		/// </summary>
		/// <remarks>
		/// Each zone's terrain is changed through its own terrain compiler, which this client takes over so it can save
		/// the change for everyone. Building pieces stand where the ground isn't changed, so they're left alone - all but
		/// those in small groups on their own, like a signpost, whose ground is changed with the rest and which move with
		/// it (see LooseRiders)
		/// </remarks>
		/// <param name="grid">The village's ground, flattened</param>
		/// <param name="min">The area's lowest corner</param>
		/// <param name="max">The area's highest corner</param>
		/// <param name="blockers">The objects around the village</param>
		private static void Reshape(Grid grid, Vector3 min, Vector3 max, List<Blocker> blockers)
		{
			Vector3 center = (min + max) / 2f;
			float radius = Utils.DistanceXZ(min, max) / 2f;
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
				int half = map.m_width / 2;
				bool changed = false;
				for (int i = 0; i < size; i++)
				{
					for (int j = 0; j < size; j++)
					{
						Vector3 vertex = map.transform.position + new Vector3((j - half) * map.m_scale, 0f, (i - half) * map.m_scale);
						if (!grid.TryGetChange(vertex, out float change) || Mathf.Abs(change) < MinFlatten)
						{
							continue;
						}
						// The same as a level operation - the smoothing is folded into the level, which takes the change
						int index = i * size + j;
						terrain.m_levelDelta[index] = Mathf.Clamp(terrain.m_levelDelta[index] + change + terrain.m_smoothDelta[index], -8f, 8f);
						terrain.m_smoothDelta[index] = 0f;
						terrain.m_modifiedHeight[index] = true;
						changed = true;
					}
				}
				if (changed)
				{
					terrain.Save();
					// Rebuilt at once, since a level operation works out its change from the heightmap's heights - those for
					// the fire, the portal and the wisps, placed after it, would otherwise add the reshaping a second time
					map.Poke(0, false);
				}
			}
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(center, radius);
			}
			layingParts?.Lap("setting and rebuilding the ground");
			HashSet<ZNetView> riders = new HashSet<ZNetView>();
			foreach (Blocker blocker in blockers)
			{
				if (blocker.Rides && blocker.View != null)
				{
					riders.Add(blocker.View);
				}
			}
			MoveObjects(grid, min, max, riders);
			layingParts?.Lap("moving what stands on it");
		}

		/// <summary>
		/// Moves the objects standing on the ground around a village up or down with the ground under them, leaving
		/// building pieces, which stand where it isn't changed - but for those that ride the ground (see LooseRiders) -
		/// and creatures and dropped items, which find the ground on their own
		/// </summary>
		/// <param name="grid">The village's ground, flattened</param>
		/// <param name="min">The area's lowest corner</param>
		/// <param name="max">The area's highest corner</param>
		/// <param name="riders">The building pieces that ride the ground</param>
		private static void MoveObjects(Grid grid, Vector3 min, Vector3 max, HashSet<ZNetView> riders)
		{
			List<ZNetView> moving = new List<ZNetView>();
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (view == null)
				{
					continue;
				}
				Vector3 position = view.transform.position;
				if (position.x < min.x || position.x > max.x || position.z < min.z || position.z > max.z)
				{
					continue;
				}
				GameObject target = view.gameObject;
				if ((target.GetComponent<WearNTear>() != null && !riders.Contains(view)) || target.GetComponent<Character>() != null || target.GetComponent<ItemDrop>() != null || target.GetComponent<Ragdoll>() != null || target.GetComponent<TerrainComp>() != null || target.GetComponent<DungeonGenerator>() != null || target.GetComponent<LocationProxy>() != null)
				{
					continue;
				}
				moving.Add(view);
			}
			List<ZNetView> moved = new List<ZNetView>();
			foreach (ZNetView view in moving)
			{
				Vector3 position = view.transform.position;
				if (!grid.TryGetChange(position, out float change) || Mathf.Abs(change) < MinMove)
				{
					continue;
				}
				view.ClaimOwnership();
				position.y += change;
				view.transform.position = position;
				view.GetZDO().SetPosition(position);
				moved.Add(view);
			}
			SendMoved(moved);
		}

		/// <summary>
		/// Tells the other clients with some objects loaded where this client moved them, since objects that stand still
		/// don't follow their ZDO's position
		/// </summary>
		/// <param name="moved">The objects, owned by this client and standing where they went</param>
		internal static void SendMoved(List<ZNetView> moved)
		{
			if (moved.Count == 0 || ZRoutedRpc.instance == null)
			{
				return;
			}
			ZPackage pkg = new ZPackage();
			pkg.Write(moved.Count);
			foreach (ZNetView view in moved)
			{
				pkg.Write(view.GetZDO().m_uid);
				pkg.Write(view.transform.position);
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, MovedRpc, pkg);
		}

		/// <summary>
		/// Moves the objects another client moved with the ground around a village to where they went, on the clients
		/// that have them loaded
		/// </summary>
		/// <param name="sender">The client that moved them</param>
		/// <param name="pkg">Each object's ZDO and where it went</param>
		private static void OnMoved(long sender, ZPackage pkg)
		{
			if (ZNetScene.instance == null)
			{
				return;
			}
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				ZDOID id = pkg.ReadZDOID();
				Vector3 position = pkg.ReadVector3();
				GameObject found = ZNetScene.instance.FindInstance(id);
				ZNetView view = ((found != null) ? found.GetComponent<ZNetView>() : null);
				if (view != null && view.IsValid() && !view.IsOwner())
				{
					view.transform.position = position;
				}
			}
		}

		/// <summary>
		/// Finds each house's doors among the objects around the village - the doors within DoorReach of its walls, each
		/// by the middle of its doorway (see VikingDoors.DoorwayMiddle)
		/// </summary>
		/// <param name="houses">The houses, given their doors</param>
		/// <param name="blockers">The objects around the village</param>
		private static void FindDoors(List<House> houses, List<Blocker> blockers)
		{
			for (int i = 0; i < houses.Count; i++)
			{
				House house = houses[i];
				house.Doors = new List<Vector3>();
				foreach (Blocker blocker in blockers)
				{
					Door door = ((blocker.View != null) ? blocker.View.GetComponent<Door>() : null);
					if (door == null)
					{
						continue;
					}
					Vector3 middle = VikingDoors.DoorwayMiddle(door);
					if (Utils.DistanceXZ(middle, house.Center) <= house.HalfSize + DoorReach)
					{
						house.Doors.Add(middle);
					}
				}
				houses[i] = house;
			}
		}

		/// <summary>
		/// Finds the middle of some houses
		/// </summary>
		/// <param name="houses">The houses</param>
		/// <returns>The average of their middles</returns>
		private static Vector3 Middle(List<House> houses)
		{
			Vector3 sum = Vector3.zero;
			foreach (House house in houses)
			{
				sum += house.Center;
			}
			return((houses.Count > 0) ? sum / houses.Count : sum);
		}

		/// <summary>
		/// Finds the open ground for a bonfire nearest the middle of a farm when the middle itself has no room for it (see
		/// Grid.FindMiddleSpot), clear of its buildings and paths - flat ground if there's any, or else gently sloping
		/// ground to flatten for it
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="middle">The middle of the farm</param>
		/// <param name="room">How much open ground it needs around its middle, in meters (see BlueprintPlan.BonfireRoom)</param>
		/// <param name="spot">Where the bonfire goes - at the height the ground is flattened to, when it is</param>
		/// <param name="flatten">Whether the ground there is flattened first</param>
		/// <returns>False when there's no ground for it</returns>
		private static bool FindFireSpot(Grid grid, Vector3 middle, float room, out Vector3 spot, out bool flatten)
		{
			return(FindLevelSpot(grid, middle, room, 0f, BonfireSearch, out spot, out flatten));
		}

		/// <summary>
		/// Finds the open ground nearest a point with room all around it, clear of buildings and paths, the way a fire's
		/// is found - flat ground if there's any, or else gently sloping ground to flatten for it (see Flatten)
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="middle">The point</param>
		/// <param name="radius">How much room it needs around it, no more than FlattenReach, in meters</param>
		/// <param name="least">How far from the point it stands at the least, in meters</param>
		/// <param name="search">How far from the point to look, in meters</param>
		/// <param name="spot">The spot - at the height the ground is flattened to, when it is</param>
		/// <param name="flatten">Whether the ground there is flattened first</param>
		/// <returns>False when there's no ground for it</returns>
		internal static bool FindLevelSpot(Grid grid, Vector3 middle, float radius, float least, float search, out Vector3 spot, out bool flatten)
		{
			flatten = false;
			if (grid.FindOpenSpot(middle, radius, least, search, FireFlatness, out spot, out float level))
			{
				return(true);
			}
			if (levelOp == null || !grid.FindOpenSpot(middle, radius, least, search, FlattenLimit, out spot, out level))
			{
				return(false);
			}
			// Levels the ground halfway between its highest and lowest points, so it's cut and filled evenly
			spot.y = level;
			flatten = true;
			return(true);
		}

		/// <summary>
		/// How far from a spot flattening it levels the ground (see Flatten), in meters
		/// </summary>
		public const float FlattenReach = LevelRadius;

		/// <summary>
		/// Levels the ground within FlattenReach of a spot to the spot's height, smoothing it into the ground around, the
		/// way the ground under a village's fire is
		/// </summary>
		/// <param name="spot">The spot, at the height to level to</param>
		/// <returns>False when the terrain operation isn't set up</returns>
		public static bool Flatten(Vector3 spot)
		{
			if (levelOp == null)
			{
				return(false);
			}
			TerrainBatch.Apply(levelOp, spot);
			return(true);
		}

		/// <summary>
		/// Paints the ground out to FlattenReach of a spot the way the hoe's path does, for a village's training circle
		/// (see VillageTraining)
		/// </summary>
		/// <param name="spot">The circle's middle, on the ground</param>
		/// <returns>False when the terrain operation isn't set up</returns>
		public static bool PaintCircle(Vector3 spot)
		{
			if (circleOp == null)
			{
				return(false);
			}
			TerrainBatch.Apply(circleOp, spot);
			return(true);
		}

		/// <summary>
		/// Builds a village's bonfire at the spot found for it, flattening the ground there first when it needs it - or
		/// its biome's bonfire design, turned any way, on ground always flattened for it so each piece stands on the
		/// ground as it was designed
		/// </summary>
		/// <param name="spot">Where it goes (see FindFireSpot)</param>
		/// <param name="flatten">Whether the ground there is flattened first</param>
		/// <param name="design">The biome's bonfire design, or null for a bonfire alone (see VillageBlueprints.BonfireFor)</param>
		private static void PlaceBonfire(Vector3 spot, bool flatten, VillageBlueprints.Design design)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(BonfirePrefab);
			if (design == null && prefab == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + BonfirePrefab + " prefab to build a village's fire at " + Coords.Of(spot));
				return;
			}
			flatten = (flatten || (design != null && levelOp != null));
			if (flatten)
			{
				TerrainBatch.Apply(levelOp, spot);
			}
			Quaternion turn = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
			if (design == null)
			{
				MarkBonfire(Object.Instantiate(prefab, FireOnGround(spot), turn));
				Plugin.Log.LogInfo("Built a " + BonfirePrefab + " at " + Coords.Of(spot, "F1") + (flatten ? " on ground flattened for it" : ""));
				return;
			}
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				Vector3 at = spot + turn * part.Position;
				GameObject[] pieces = VillageBlueprints.Place(part.Resolved, (part.IsFire ? FireOnGround(at) : at), turn * part.Rotation);
				if (part.IsFire)
				{
					MarkBonfire(pieces[0]);
				}
			}
			Plugin.Log.LogInfo("Built the bonfire " + design.Name + " (" + design.Biome + "/" + design.File + ") at " + Coords.Of(spot, "F1") + (flatten ? " on ground flattened for it" : ""));
		}

		/// <summary>
		/// Sets a fire into the ground at a spot - a fire is a building piece, which breaks without support unless it
		/// touches the ground
		/// </summary>
		/// <param name="spot">The spot, on the ground</param>
		/// <returns>Where the fire stands</returns>
		private static Vector3 FireOnGround(Vector3 spot)
		{
			spot.y -= FireSink;
			return(spot);
		}

		/// <summary>
		/// Notes a fire built for a village as its bonfire
		/// </summary>
		/// <param name="fire">The fire</param>
		private static void MarkBonfire(GameObject fire)
		{
			VillageRecords.MarkBuilt(fire);
			ZNetView view = fire.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				view.GetZDO().Set(BonfireKey, true);
			}
		}

		/// <summary>
		/// Adds the terrain operations that paint a village's paths, flatten the ground for a fire and paint the ground
		/// under a house to the game's terrain operations, building them the first time - each painting at full strength
		/// out to its edge (see SolidPaintStrength)
		/// </summary>
		/// <remarks>
		/// Whoever owns a piece of ground applies the operations on it, finding each by its name, so the operations have
		/// to be known on every client
		/// </remarks>
		/// <param name="db">The ObjectDB, as it wakes</param>
		public static void RegisterLevelOp(ObjectDB db)
		{
			TerrainOp path = db.m_terrainOps.Find((TerrainOp op) => op != null && op.name == PathPiece);
			if (pathOp == null && path != null)
			{
				pathOp = CopyOp(path, PathOpName);
				TerrainOp solid = pathOp.GetComponent<TerrainOp>();
				TerrainOp.Settings settings = new TerrainOp.Settings();
				settings.m_level = false;
				settings.m_raise = false;
				settings.m_smooth = false;
				settings.m_paintCleared = true;
				settings.m_paintType = path.m_settings.m_paintType;
				settings.m_paintRadius = path.m_settings.m_paintRadius;
				settings.m_paintExp = path.m_settings.m_paintExp;
				settings.m_paintStrength = SolidPaintStrength;
				settings.m_paintCurve = path.m_settings.m_paintCurve;
				settings.m_halfOffset = path.m_settings.m_halfOffset;
				solid.m_settings = settings;
				solid.m_spawnOnPlaced = null;
			}
			if (levelOp == null)
			{
				if (path == null)
				{
					return;
				}
				levelOp = CopyOp(path, LevelOpName);
				TerrainOp level = levelOp.GetComponent<TerrainOp>();
				TerrainOp.Settings settings = new TerrainOp.Settings();
				settings.m_level = true;
				settings.m_levelRadius = LevelRadius;
				settings.m_square = false;
				settings.m_smooth = true;
				settings.m_smoothRadius = LevelSmoothRadius;
				settings.m_smoothPower = LevelSmoothPower;
				settings.m_paintCleared = true;
				settings.m_paintType = TerrainModifier.PaintType.Dirt;
				settings.m_paintRadius = LevelRadius;
				settings.m_paintStrength = SolidPaintStrength;
				settings.m_paintCurve = path.m_settings.m_paintCurve;
				level.m_settings = settings;
				level.m_spawnOnPlaced = null;
			}
			if (snowOp == null && path != null)
			{
				snowOp = CopyOp(path, SnowOpName);
				TerrainOp snow = snowOp.GetComponent<TerrainOp>();
				TerrainOp.Settings settings = new TerrainOp.Settings();
				settings.m_level = false;
				settings.m_raise = false;
				settings.m_smooth = false;
				settings.m_paintCleared = true;
				settings.m_paintType = TerrainModifier.PaintType.Reset;
				settings.m_paintRadius = SnowPaintRadius;
				settings.m_paintCurve = path.m_settings.m_paintCurve;
				snow.m_settings = settings;
				snow.m_spawnOnPlaced = null;
			}
			if (circleOp == null && path != null)
			{
				circleOp = CopyOp(path, CircleOpName);
				TerrainOp circle = circleOp.GetComponent<TerrainOp>();
				TerrainOp.Settings settings = new TerrainOp.Settings();
				settings.m_level = false;
				settings.m_raise = false;
				settings.m_smooth = false;
				settings.m_paintCleared = true;
				settings.m_paintType = path.m_settings.m_paintType;
				settings.m_paintRadius = LevelRadius;
				settings.m_paintStrength = SolidPaintStrength;
				settings.m_paintCurve = path.m_settings.m_paintCurve;
				circle.m_settings = settings;
				circle.m_spawnOnPlaced = null;
			}
			Register(db, pathOp, PathOpName);
			Register(db, levelOp, LevelOpName);
			Register(db, snowOp, SnowOpName);
			Register(db, circleOp, CircleOpName);
		}

		/// <summary>
		/// Copies the hoe's path as a terrain operation of the mod's own, kept inactive and without the path's piece
		/// </summary>
		/// <param name="path">The hoe's path</param>
		/// <param name="name">The copy's name</param>
		/// <returns>The copy, whose settings are the caller's to set</returns>
		private static GameObject CopyOp(TerrainOp path, string name)
		{
			if (opHolder == null)
			{
				opHolder = new GameObject("VikingVillages terrain ops");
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
			return(copy);
		}

		/// <summary>
		/// Adds one of the mod's terrain operations to the game's, by its name
		/// </summary>
		/// <param name="db">The ObjectDB</param>
		/// <param name="holder">The operation's object, or null when it couldn't be built</param>
		/// <param name="name">Its name</param>
		private static void Register(ObjectDB db, GameObject holder, string name)
		{
			TerrainOp op = ((holder != null) ? holder.GetComponent<TerrainOp>() : null);
			if (op == null)
			{
				return;
			}
			if (!db.m_terrainOps.Contains(op))
			{
				db.m_terrainOps.Add(op);
			}
			db.m_terrainOpsByHash[name.GetStableHashCode()] = op;
		}
	}
}
