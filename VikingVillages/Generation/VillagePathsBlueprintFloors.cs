using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Setting a village's blueprint buildings on the ground - their lowest floors (see BlueprintPlan.GroundFloors)
	/// leveled to and cleared under, once the ground around the village is loaded
	/// </summary>
	internal static partial class VillagePaths
	{
		/// <summary>
		/// How far past a ground floor's edge the ground is leveled to it, in meters - half the spacing of the ground's
		/// points, so those under its edges are taken in
		/// </summary>
		private const float FloorLevelMargin = 0.5f;

		/// <summary>
		/// How far up into a ground floor's underside the ground is raised, so it holds the floor up, in meters - at most
		/// half the floor's thickness, so no dirt shows through it
		/// </summary>
		private const float GroundIntoFloor = 0.1f;

		/// <summary>
		/// How far past a ground floor's edge, and how far below and above it, what stands under it is cleared, in meters
		/// </summary>
		private const float ClearMargin = 0.25f;
		private const float ClearBelow = 3f;
		private const float ClearAbove = 2f;

		/// <summary>
		/// How far past a ground floor's edge the world's trees, logs, bushes and pickables are cleared from around it,
		/// leaving its rocks and the grass, in meters
		/// </summary>
		private const float BrushMargin = 2f;

		/// <summary>
		/// Sets a village's blueprint buildings on the ground - clearing the trees, rocks, pickables and the rest of the
		/// world's growth under their ground floors, and any building piece there that's neither the village's nor a
		/// player's, then leveling the ground under each to just inside its underside, the way a level operation does
		/// </summary>
		/// <remarks>
		/// Each zone's terrain is changed through its own terrain compiler, which this client takes over so it can save
		/// the change for everyone, as Reshape does. The ground under the floors is painted with the rest of the
		/// village's floors (see PaintFloors)
		/// </remarks>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="blockers">The objects around the village</param>
		/// <returns>How many floors it set on the ground</returns>
		private static int LevelBlueprintFloors(ZDO zdo, List<House> houses, List<Blocker> blockers)
		{
			List<Bounds> floors = new List<Bounds>();
			foreach (House house in houses)
			{
				if (!VillageBlueprints.IsBlueprintHouse(zdo, house))
				{
					continue;
				}
				List<Bounds> found = new List<Bounds>();
				foreach (Blocker blocker in blockers)
				{
					if (!blocker.Structure || blocker.View == null || !blocker.View.IsValid() || !BlueprintPlan.IsFloor(Utils.GetPrefabName(blocker.View.gameObject)) || !Village.InHouse(house, blocker.Center, 1f) || !SolidBounds(blocker, out Bounds bounds))
					{
						continue;
					}
					found.Add(bounds);
				}
				foreach (int index in BlueprintPlan.GroundFloors(found.ConvertAll((Bounds bounds) => bounds.min.y)))
				{
					floors.Add(found[index]);
				}
			}
			if (floors.Count == 0)
			{
				return(0);
			}
			ClearUnderFloors(floors);
			LevelUnderFloors(floors);
			return(floors.Count);
		}

		/// <summary>
		/// Gets the space a building piece's solid colliders take up
		/// </summary>
		/// <param name="blocker">The piece</param>
		/// <param name="bounds">Set to the space, in the world</param>
		/// <returns>False when it has no solid colliders</returns>
		private static bool SolidBounds(Blocker blocker, out Bounds bounds)
		{
			bounds = new Bounds();
			bool any = false;
			if (blocker.Colliders == null)
			{
				return(false);
			}
			foreach (Collider collider in blocker.Colliders)
			{
				if (collider == null)
				{
					continue;
				}
				if (any)
				{
					bounds.Encapsulate(collider.bounds);
				}
				else
				{
					bounds = collider.bounds;
					any = true;
				}
			}
			return(any);
		}

		/// <summary>
		/// Checks whether a spot lies under one of the ground floors, seen from above, within a margin and a height
		/// below and above them
		/// </summary>
		/// <param name="floors">The floors' spaces</param>
		/// <param name="point">The spot</param>
		/// <param name="margin">How far past a floor's edge counts, in meters</param>
		/// <param name="below">How far below a floor's underside counts, in meters</param>
		/// <param name="above">How far above its top counts, in meters</param>
		/// <returns>True when it does</returns>
		private static bool UnderFloor(List<Bounds> floors, Vector3 point, float margin, float below, float above)
		{
			foreach (Bounds floor in floors)
			{
				if (point.x >= floor.min.x - margin && point.x <= floor.max.x + margin && point.z >= floor.min.z - margin && point.z <= floor.max.z + margin && point.y >= floor.min.y - below && point.y <= floor.max.y + above)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Takes away what stands under the ground floors - the world's trees, rocks, logs, bushes and pickables, but for
		/// the oaks the village is built around, and building pieces that are neither the village's own (see
		/// VillageRecords.MarkBuilt) nor a player's - and the world's trees, logs, bushes and pickables within
		/// BrushMargin of them, leaving creatures and dropped items
		/// </summary>
		/// <param name="floors">The floors' spaces</param>
		private static void ClearUnderFloors(List<Bounds> floors)
		{
			HashSet<int> wilds = WildPrefabs();
			List<ZNetView> cleared = new List<ZNetView>();
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (view == null || !view.IsValid() || !UnderFloor(floors, view.transform.position, BrushMargin, ClearBelow, ClearAbove))
				{
					continue;
				}
				if (!UnderFloor(floors, view.transform.position, ClearMargin, ClearBelow, ClearAbove))
				{
					if (wilds.Contains(view.GetZDO().GetPrefab()) && !VillageOaks.IsOak(view.GetZDO().GetPrefab()) && IsBrush(view.gameObject))
					{
						cleared.Add(view);
					}
					continue;
				}
				GameObject target = view.gameObject;
				ZDO zdo = view.GetZDO();
				if (target.GetComponent<Character>() != null || target.GetComponent<ItemDrop>() != null || target.GetComponent<TerrainComp>() != null || target.GetComponent<DungeonGenerator>() != null || target.GetComponent<LocationProxy>() != null || VillageOaks.IsOak(zdo.GetPrefab()))
				{
					continue;
				}
				bool piece = (target.GetComponent<Piece>() != null);
				bool wild = (wilds.Contains(zdo.GetPrefab()) || target.GetComponent<Pickable>() != null || target.GetComponent<PickableItem>() != null || target.GetComponent<TreeBase>() != null || target.GetComponent<TreeLog>() != null || target.GetComponent<MineRock>() != null || target.GetComponent<MineRock5>() != null || target.GetComponent<Destructible>() != null);
				if ((piece && !zdo.GetBool(VillageRecords.BuiltKey) && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L) || (!piece && wild))
				{
					cleared.Add(view);
				}
			}
			foreach (ZNetView view in cleared)
			{
				view.ClaimOwnership();
				ZNetScene.instance.Destroy(view.gameObject);
			}
			if (cleared.Count > 0)
			{
				Plugin.Log.LogInfo("Cleared " + cleared.Count + " things from under the ground floors of the village's blueprint buildings");
			}
		}

		/// <summary>
		/// Checks whether something the world grew is a tree, log, bush or pickable, rather than a rock - a rock can't
		/// be chopped
		/// </summary>
		/// <param name="target">The object</param>
		/// <returns>True when it is</returns>
		private static bool IsBrush(GameObject target)
		{
			if (target.GetComponent<MineRock>() != null || target.GetComponent<MineRock5>() != null)
			{
				return(false);
			}
			if (target.GetComponent<Pickable>() != null || target.GetComponent<PickableItem>() != null || target.GetComponent<TreeBase>() != null || target.GetComponent<TreeLog>() != null)
			{
				return(true);
			}
			Destructible destructible = target.GetComponent<Destructible>();
			return(destructible != null && destructible.m_damages.m_chop != HitData.DamageModifier.Immune);
		}

		/// <summary>
		/// Levels the ground under the ground floors to just inside their undersides (see GroundIntoFloor), raising or
		/// digging it, each point once - to the lowest floor over it where two meet
		/// </summary>
		/// <param name="floors">The floors' spaces</param>
		private static void LevelUnderFloors(List<Bounds> floors)
		{
			Bounds all = floors[0];
			foreach (Bounds floor in floors)
			{
				all.Encapsulate(floor);
			}
			float radius = Mathf.Max(all.extents.x, all.extents.z) * 1.5f + FloorLevelMargin + 1f;
			List<Heightmap> maps = new List<Heightmap>();
			Heightmap.FindHeightmap(all.center, radius, maps);
			int changed = 0;
			foreach (Heightmap map in maps)
			{
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
				{
					continue;
				}
				int size = terrain.m_width + 1;
				int half = map.m_width / 2;
				Dictionary<int, float> targets = new Dictionary<int, float>();
				for (int i = 0; i < size; i++)
				{
					for (int j = 0; j < size; j++)
					{
						Vector3 vertex = map.transform.position + new Vector3((j - half) * map.m_scale, 0f, (i - half) * map.m_scale);
						foreach (Bounds floor in floors)
						{
							if (vertex.x < floor.min.x - FloorLevelMargin || vertex.x > floor.max.x + FloorLevelMargin || vertex.z < floor.min.z - FloorLevelMargin || vertex.z > floor.max.z + FloorLevelMargin)
							{
								continue;
							}
							float target = floor.min.y + Mathf.Min(GroundIntoFloor, floor.size.y / 2f) - map.transform.position.y;
							int index = i * size + j;
							targets[index] = (targets.TryGetValue(index, out float had) ? Mathf.Min(had, target) : target);
						}
					}
				}
				if (targets.Count == 0)
				{
					continue;
				}
				terrain.m_nview.ClaimOwnership();
				foreach (KeyValuePair<int, float> target in targets)
				{
					int index = target.Key;
					float height = map.GetHeight(index % size, index / size);
					terrain.m_levelDelta[index] = LevelGroundRules.LevelDelta(terrain.m_levelDelta[index], terrain.m_smoothDelta[index], height, target.Value, out bool _);
					terrain.m_smoothDelta[index] = 0f;
					terrain.m_modifiedHeight[index] = true;
					changed++;
				}
				terrain.Save();
				map.Poke(0, false);
			}
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(all.center, radius);
			}
			Plugin.Log.LogInfo("Leveled " + changed + " ground points under " + floors.Count + " ground floors of the village's blueprint buildings");
		}
	}
}
