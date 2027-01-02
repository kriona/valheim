using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Laying the paths - joining the houses by the shortest set of paths, finding what blocks them, painting them
	/// with the hoe's path and clearing the clutter and wilds on them
	/// </summary>
	internal static partial class VillagePaths
	{
		/// <summary>
		/// Finds the clutter a path clears lying at a spot - branches, stones, small trees and small rocks
		/// </summary>
		/// <param name="blockers">The objects around the path</param>
		/// <param name="spot">The spot</param>
		/// <returns>The clutter</returns>
		private static List<ZNetView> ClutterAt(List<Blocker> blockers, Vector3 spot)
		{
			List<ZNetView> clutter = new List<ZNetView>();
			foreach (Blocker blocker in blockers)
			{
				if (blocker.Kind == Kind.Clear && blocker.View != null && Utils.DistanceXZ(spot, blocker.Center) <= blocker.Radius + ClearRadius)
				{
					clutter.Add(blocker.View);
				}
			}
			return(clutter);
		}

		/// <summary>
		/// Checks whether every zone across an area has loaded
		/// </summary>
		/// <param name="min">The area's lowest corner</param>
		/// <param name="max">The area's highest corner</param>
		/// <returns>True when they all have</returns>
		private static bool AreaLoaded(Vector3 min, Vector3 max)
		{
			for (float x = min.x; x <= max.x + ZoneCheckSpacing; x += ZoneCheckSpacing)
			{
				for (float z = min.z; z <= max.z + ZoneCheckSpacing; z += ZoneCheckSpacing)
				{
					if (!ZoneSystem.instance.IsZoneLoaded(new Vector3(Mathf.Min(x, max.x), 0f, Mathf.Min(z, max.z))))
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// How long each village has waited for the objects around it to load, by its generator
		/// </summary>
		private static readonly Dictionary<ZDOID, AreaWait> areaWaits = new Dictionary<ZDOID, AreaWait>();

		/// <summary>
		/// Checks whether every zone across an area has loaded along with the objects in it, which the game makes a few
		/// at a time once their zones have loaded - or none more of them have loaded for a while (see AreaWait). It goes
		/// through every object there, so it's for a look every WaitingInterval rather than every frame
		/// </summary>
		/// <param name="generator">The generator of the village that's waiting</param>
		/// <param name="min">The area's lowest corner</param>
		/// <param name="max">The area's highest corner</param>
		/// <returns>True when the village can go on</returns>
		private static bool AreaReady(ZDO generator, Vector3 min, Vector3 max)
		{
			if (!AreaLoaded(min, max))
			{
				areaWaits.Remove(generator.m_uid);
				return(false);
			}
			List<ZDO> missing = FindUnloaded(min, max);
			if (missing.Count == 0)
			{
				areaWaits.Remove(generator.m_uid);
				return(true);
			}
			if (!areaWaits.TryGetValue(generator.m_uid, out AreaWait wait))
			{
				wait = new AreaWait();
				areaWaits[generator.m_uid] = wait;
			}
			bool gaveUp = wait.GaveUp;
			bool ready = wait.Look(missing.Count, ZoneSystem.instance.IsActiveAreaLoaded(), Time.time);
			if (ready && !gaveUp && (TestLog.On || Player.m_debugMode))
			{
				TestLog.Count("Troubles", "village went on with objects around it never loaded");
				Plugin.Log.LogInfo("The village at " + Coords.Of(generator.GetPosition()) + " went on with its paths with " + missing.Count + " objects around it never loaded, none more having loaded for " + AreaWait.StallMax.ToString("F0") + "s: " + DescribeUnloaded(missing));
			}
			return(ready);
		}

		/// <summary>
		/// Finds the objects across an area that the game has yet to make - leaving out those it never will, whose
		/// prefab is missing or kept out of the world while its mod is off (see HiddenPrefabs)
		/// </summary>
		/// <param name="min">The area's lowest corner</param>
		/// <param name="max">The area's highest corner</param>
		/// <returns>The objects</returns>
		private static List<ZDO> FindUnloaded(Vector3 min, Vector3 max)
		{
			List<ZDO> objects = new List<ZDO>();
			HashSet<ZoneSystem.SectorIndex> visited = new HashSet<ZoneSystem.SectorIndex>();
			Vector2s first = ZoneSystem.GetZone(min);
			Vector2s last = ZoneSystem.GetZone(max);
			for (int x = first.x; x <= last.x; x++)
			{
				for (int y = first.y; y <= last.y; y++)
				{
					ZDOMan.instance.FindObjects(new Vector2s(x, y), objects, visited);
				}
			}
			return(objects.FindAll((ZDO zdo) =>
			{
				if (ZNetScene.instance.HaveInstance(zdo))
				{
					return(false);
				}
				Vector3 position = zdo.GetPosition();
				bool inside = (position.x >= min.x && position.x <= max.x && position.z >= min.z && position.z <= max.z);
				return(inside && ZNetScene.instance.IsPrefabZDOValid(zdo));
			}));
		}

		/// <summary>
		/// Describes objects that haven't loaded for the log - how many of each prefab there are and where the first of
		/// each is
		/// </summary>
		/// <param name="missing">The objects</param>
		/// <returns>The description, like "2 Beech1 (first at 120, 340), 1 bed (first at 131, 352)"</returns>
		private static string DescribeUnloaded(List<ZDO> missing)
		{
			Dictionary<int, List<ZDO>> kinds = new Dictionary<int, List<ZDO>>();
			foreach (ZDO zdo in missing)
			{
				if (!kinds.TryGetValue(zdo.GetPrefab(), out List<ZDO> kind))
				{
					kind = new List<ZDO>();
					kinds[zdo.GetPrefab()] = kind;
				}
				kind.Add(zdo);
			}
			List<string> parts = new List<string>();
			foreach (KeyValuePair<int, List<ZDO>> kind in kinds)
			{
				parts.Add(kind.Value.Count + " " + ZNetScene.instance.GetPrefab(kind.Key).name + " (first at " + Coords.Of(kind.Value[0].GetPosition()) + ")");
			}
			return(string.Join(", ", parts));
		}

		/// <summary>
		/// Lists the straight lines a village's paths run between its houses, for how far the village reaches (see
		/// Village.Zones) until its paths have been traced on the ground (see VillageGroundPaths) - the houses with a
		/// path joined the way the paths are laid between them (see SpanningTree): a
		/// farm's own houses once its paths are laid, the houses added for players' beds once theirs is made, and a
		/// village a player started's fire, which its houses' paths lead back to
		/// </summary>
		/// <remarks>
		/// The paths themselves wind around what stands in the way and aren't kept, so their lines stand in for them
		/// </remarks>
		/// <param name="village">The village, its houses read</param>
		/// <returns>Each line's ends</returns>
		public static List<KeyValuePair<Vector3, Vector3>> PathLines(Village village)
		{
			List<KeyValuePair<Vector3, Vector3>> lines = new List<KeyValuePair<Vector3, Vector3>>();
			if (!Laid(village.Zdo))
			{
				return(lines);
			}
			bool founded = village.IsFounded();
			List<House> pathed = PathedHouses(village.Zdo);
			List<House> joined = village.Houses.FindAll((House house) => (VillageBeds.IsAdded(village, house) ? HasHouse(pathed, house) : !founded));
			if (founded && joined.Count > 0)
			{
				joined.Insert(0, new House { Center = village.Farm });
			}
			if (joined.Count < 2)
			{
				return(lines);
			}
			foreach (KeyValuePair<int, int> edge in SpanningTree(joined))
			{
				lines.Add(new KeyValuePair<Vector3, Vector3>(joined[edge.Key].Center, joined[edge.Value].Center));
			}
			return(lines);
		}

		/// <summary>
		/// Joins the houses with the shortest set of straight lines across the ground that connects them all, starting
		/// from the first
		/// </summary>
		/// <param name="houses">The houses</param>
		/// <returns>The pairs of houses to join, by index</returns>
		internal static List<KeyValuePair<int, int>> SpanningTree(List<House> houses)
		{
			List<KeyValuePair<int, int>> edges = new List<KeyValuePair<int, int>>();
			HashSet<int> joined = new HashSet<int> { 0 };
			while (joined.Count < houses.Count)
			{
				int bestFrom = -1;
				int bestTo = -1;
				float bestDistance = float.MaxValue;
				foreach (int from in joined)
				{
					for (int to = 0; to < houses.Count; to++)
					{
						if (joined.Contains(to))
						{
							continue;
						}
						float distance = Utils.DistanceXZ(houses[from].Center, houses[to].Center);
						if (distance < bestDistance)
						{
							bestFrom = from;
							bestTo = to;
							bestDistance = distance;
						}
					}
				}
				// The houses left have no distance to measure to them - a middle that isn't a number or is infinitely
				// far - so they're left out
				if (bestTo < 0)
				{
					break;
				}
				joined.Add(bestTo);
				edges.Add(new KeyValuePair<int, int>(bestFrom, bestTo));
			}
			return(edges);
		}

		/// <summary>
		/// Finds the loaded objects across an area that a path steers around or clears
		/// </summary>
		/// <param name="min">The area's lowest corner</param>
		/// <param name="max">The area's highest corner</param>
		/// <returns>The objects</returns>
		internal static List<Blocker> FindBlockers(Vector3 min, Vector3 max)
		{
			List<Blocker> blockers = new List<Blocker>();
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
				Bounds bounds;
				List<Collider> colliders = new List<Collider>();
				if (!Measure(view.gameObject, out bounds, colliders))
				{
					continue;
				}
				// An oak is measured by its trunk alone - its branches spread far wider, and the vikings walk under them
				bool oak = VillageOaks.IsOak(view);
				Blocker blocker = new Blocker();
				blocker.View = view;
				blocker.Colliders = (oak ? new List<Collider>() : colliders);
				blocker.Center = (oak ? position : bounds.center);
				blocker.Radius = (oak ? VillageOaks.TrunkRadius * view.transform.localScale.x : Mathf.Max(bounds.extents.x, bounds.extents.z));
				blocker.Kind = Classify(view, blocker.Radius * 2f);
				blocker.Structure = (blocker.Kind == Kind.Avoid && (oak || view.GetComponent<WearNTear>() != null));
				if (blocker.Kind != Kind.Ignore)
				{
					blockers.Add(blocker);
				}
			}
			return(blockers);
		}

		/// <summary>
		/// How near each other two building pieces have to stand, past their edges, to count as one group, and how far
		/// from its middle a group can reach and still be small enough to ride the ground (see LooseGroups), in meters
		/// </summary>
		internal const float LooseLink = 0.5f;
		internal const float LooseReach = 1.5f;

		/// <summary>
		/// Picks out the building pieces no player built that stand in small groups on their own, like a signpost on its
		/// post, so the ground under them is flattened with the rest and they rise and fall with it (see Blocker.Rides),
		/// rather than keeping their own ground and ending up in a dip or on a mound
		/// </summary>
		/// <param name="blockers">The objects around the village, marked as they're picked out</param>
		private static void LooseRiders(List<Blocker> blockers)
		{
			List<int> pieces = new List<int>();
			for (int i = 0; i < blockers.Count; i++)
			{
				Blocker blocker = blockers[i];
				if (blocker.Structure && blocker.View != null && blocker.View.GetComponent<WearNTear>() != null && blocker.View.IsValid() && blocker.View.GetZDO().GetLong(ZDOVars.s_creator, 0L) == 0L)
				{
					pieces.Add(i);
				}
			}
			List<Vector3> centers = pieces.ConvertAll((int i) => blockers[i].Center);
			List<float> radii = pieces.ConvertAll((int i) => blockers[i].Radius);
			List<bool> loose = LooseGroups(centers, radii, LooseLink, LooseReach);
			for (int i = 0; i < pieces.Count; i++)
			{
				if (loose[i])
				{
					Blocker blocker = blockers[pieces[i]];
					blocker.Structure = false;
					blocker.Rides = true;
					blockers[pieces[i]] = blocker;
				}
			}
		}

		/// <summary>
		/// Works out which pieces stand in small groups on their own - grouping pieces whose edges come within a distance
		/// of each other, seen from above, and taking a group whose pieces all reach no farther than a distance from its
		/// middle as small
		/// </summary>
		/// <param name="centers">Each piece's middle</param>
		/// <param name="radii">How far each piece reaches from its middle</param>
		/// <param name="link">How near two pieces' edges have to come to be one group, in meters</param>
		/// <param name="reach">How far from its middle a small group reaches at most, in meters</param>
		/// <returns>Whether each piece is in a small group</returns>
		internal static List<bool> LooseGroups(List<Vector3> centers, List<float> radii, float link, float reach)
		{
			int count = centers.Count;
			int[] group = new int[count];
			for (int i = 0; i < count; i++)
			{
				group[i] = i;
			}
			for (int i = 0; i < count; i++)
			{
				for (int j = i + 1; j < count; j++)
				{
					if (Utils.DistanceXZ(centers[i], centers[j]) <= radii[i] + radii[j] + link)
					{
						int a = Root(group, i);
						int b = Root(group, j);
						if (a != b)
						{
							group[b] = a;
						}
					}
				}
			}
			Dictionary<int, List<int>> members = new Dictionary<int, List<int>>();
			for (int i = 0; i < count; i++)
			{
				int root = Root(group, i);
				if (!members.TryGetValue(root, out List<int> list))
				{
					list = new List<int>();
					members[root] = list;
				}
				list.Add(i);
			}
			List<bool> loose = new List<bool>(new bool[count]);
			foreach (List<int> list in members.Values)
			{
				Vector3 middle = Vector3.zero;
				foreach (int i in list)
				{
					middle += centers[i];
				}
				middle /= list.Count;
				bool small = list.TrueForAll((int i) => Utils.DistanceXZ(centers[i], middle) + radii[i] <= reach);
				foreach (int i in list)
				{
					loose[i] = small;
				}
			}
			return(loose);
		}

		/// <summary>
		/// Finds the group a piece is in, for LooseGroups
		/// </summary>
		/// <param name="group">Each piece's link toward its group's first piece</param>
		/// <param name="i">The piece</param>
		/// <returns>The group's first piece</returns>
		private static int Root(int[] group, int i)
		{
			while (group[i] != i)
			{
				group[i] = group[group[i]];
				i = group[i];
			}
			return(i);
		}

		/// <summary>
		/// Measures an object by its solid colliders, or by what's drawn of it when it has none
		/// </summary>
		/// <param name="target">The object</param>
		/// <param name="bounds">How far it reaches</param>
		/// <param name="colliders">Its solid colliders, filled in</param>
		/// <returns>False when it has nothing to measure</returns>
		private static bool Measure(GameObject target, out Bounds bounds, List<Collider> colliders)
		{
			bounds = new Bounds();
			bool found = false;
			foreach (Collider collider in target.GetComponentsInChildren<Collider>())
			{
				if (collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				colliders.Add(collider);
				if (found)
				{
					bounds.Encapsulate(collider.bounds);
				}
				else
				{
					bounds = collider.bounds;
					found = true;
				}
			}
			if (found)
			{
				return(true);
			}
			foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>())
			{
				if (renderer is ParticleSystemRenderer)
				{
					continue;
				}
				if (found)
				{
					bounds.Encapsulate(renderer.bounds);
				}
				else
				{
					bounds = renderer.bounds;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Decides whether a path steers around an object, clears it or ignores it
		/// </summary>
		/// <param name="view">The object</param>
		/// <param name="size">How far across it is</param>
		/// <returns>What the path does about it</returns>
		private static Kind Classify(ZNetView view, float size)
		{
			GameObject target = view.gameObject;
			// A location's proxy and generator hold the whole location, which is measured piece by piece instead
			if (size > MaxSize || target.GetComponent<Character>() != null || target.GetComponent<ItemDrop>() != null || target.GetComponent<Ragdoll>() != null || target.GetComponent<DungeonGenerator>() != null || target.GetComponent<LocationProxy>() != null || target.GetComponent<TerrainComp>() != null)
			{
				return(Kind.Ignore);
			}
			string name = Utils.GetPrefabName(target);
			if (target.GetComponent<WearNTear>() != null)
			{
				return(Kind.Avoid);
			}
			if (IsBush(name))
			{
				return(Kind.Avoid);
			}
			if (target.GetComponent<Pickable>() != null)
			{
				return(ClutterPickables.Contains(name) ? Kind.Clear : Kind.Ignore);
			}
			// Grown trees are TreeBase, while small trees, saplings and stumps are Destructible like rocks
			if (target.GetComponent<TreeBase>() != null)
			{
				return(Kind.Avoid);
			}
			if (target.GetComponent<MineRock>() != null || target.GetComponent<MineRock5>() != null)
			{
				return((size <= SmallSize) ? Kind.Clear : Kind.Avoid);
			}
			if (target.GetComponent<Destructible>() != null)
			{
				return((size <= SmallSize) ? Kind.Clear : Kind.Avoid);
			}
			return(Kind.Avoid);
		}

		/// <summary>
		/// Checks whether a prefab is a bush, by its name (see BushNames)
		/// </summary>
		/// <param name="name">The prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsBush(string name)
		{
			return(Contains(name.ToLowerInvariant(), BushNames));
		}

		/// <summary>
		/// Checks whether a name holds any of some parts
		/// </summary>
		/// <param name="name">The name, in lowercase</param>
		/// <param name="parts">The parts, in lowercase</param>
		/// <returns>True when it holds one</returns>
		private static bool Contains(string name, string[] parts)
		{
			foreach (string part in parts)
			{
				if (name.Contains(part))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// A patch of ground painted solid dirt (see PaintDirt) - the box it lies in, seen from above, and which spots of
		/// the box it covers
		/// </summary>
		private struct DirtPatch
		{
			public Vector2 Low;
			public Vector2 High;
			public System.Func<Vector2, bool> Covers;
		}

		/// <summary>
		/// Paints a village's paths the game's dirt, as the hoe's path does, leaving out where they cross water - the
		/// ground within PathPaintRadius of each stretch of path, so each path is one solid band, on the Mountains' snow too
		/// </summary>
		/// <param name="legs">The paths, each a line of points</param>
		/// <returns>How many square meters of paint it changed</returns>
		private static int Paint(List<List<Vector3>> legs)
		{
			List<DirtPatch> patches = new List<DirtPatch>();
			foreach (List<Vector3> leg in legs)
			{
				foreach (KeyValuePair<Vector2, Vector2> stretch in DryStretches(leg, ZoneSystem.instance.m_waterLevel + WetHeight))
				{
					Vector2 from = stretch.Key;
					Vector2 to = stretch.Value;
					patches.Add(new DirtPatch { Low = Vector2.Min(from, to) - Vector2.one * PathPaintRadius, High = Vector2.Max(from, to) + Vector2.one * PathPaintRadius, Covers = (Vector2 cell) => (VillageStakeWall.DistanceToSegment(cell, from, to) <= PathPaintRadius) });
				}
			}
			return(PaintDirt(patches));
		}

		/// <summary>
		/// Paints patches of ground the game's dirt, which no grass grows on - each square meter of a zone's ground paint
		/// a patch covers, written into the paint whole, so the patch is solid to its edge
		/// rather than fading out like a hoe's stroke
		/// </summary>
		/// <param name="patches">The patches</param>
		/// <returns>How many square meters of paint it changed</returns>
		private static int PaintDirt(List<DirtPatch> patches)
		{
			if (patches.Count == 0)
			{
				return(0);
			}
			Vector2 low = patches[0].Low;
			Vector2 high = patches[0].High;
			foreach (DirtPatch patch in patches)
			{
				low = Vector2.Min(low, patch.Low);
				high = Vector2.Max(high, patch.High);
			}
			Vector2 middle = (low + high) / 2f;
			float reach = (high - low).magnitude / 2f;
			List<Heightmap> maps = new List<Heightmap>();
			Heightmap.FindHeightmap(new Vector3(middle.x, 0f, middle.y), reach, maps);
			Color dirt = Heightmap.m_paintMaskDirt;
			int painted = 0;
			foreach (Heightmap map in maps)
			{
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
				{
					continue;
				}
				int size = terrain.m_width + 1;
				int half = (map.m_width + 1) / 2;
				Vector3 zone = map.transform.position;
				bool changed = false;
				foreach (DirtPatch patch in patches)
				{
					if (!GroundRules.MaskCellSpan(patch.Low.x, patch.High.x, zone.x, half, map.m_scale, size, out int firstColumn, out int lastColumn) || !GroundRules.MaskCellSpan(patch.Low.y, patch.High.y, zone.z, half, map.m_scale, size, out int firstRow, out int lastRow))
					{
						continue;
					}
					for (int i = firstRow; i <= lastRow; i++)
					{
						for (int j = firstColumn; j <= lastColumn; j++)
						{
							Vector2 cell = new Vector2(zone.x + GroundRules.MaskCellOffset(j, half, map.m_scale), zone.z + GroundRules.MaskCellOffset(i, half, map.m_scale));
							if (!patch.Covers(cell))
							{
								continue;
							}
							int index = i * size + j;
							Color paint = terrain.m_paintMask[index];
							if (terrain.m_modifiedPaint[index] && paint.r == dirt.r && paint.g == dirt.g && paint.b == dirt.b)
							{
								continue;
							}
							if (!changed && !terrain.m_nview.IsOwner())
							{
								terrain.m_nview.ClaimOwnership();
							}
							paint.r = dirt.r;
							paint.g = dirt.g;
							paint.b = dirt.b;
							terrain.m_paintMask[index] = paint;
							terrain.m_modifiedPaint[index] = true;
							changed = true;
							painted++;
						}
					}
				}
				if (changed)
				{
					TerrainBatch.NotePainted(terrain, new Vector3(middle.x, 0f, middle.y), reach);
				}
			}
			return(painted);
		}

		/// <summary>
		/// Lists the stretches of a path between two neighboring points that are both out of the water, which are
		/// painted, seen from above - a path of one point out of the water is a stretch of no length there
		/// </summary>
		/// <param name="path">The path's points</param>
		/// <param name="water">The height a point under water is below</param>
		/// <returns>Each stretch's ends, east and north</returns>
		internal static List<KeyValuePair<Vector2, Vector2>> DryStretches(List<Vector3> path, float water)
		{
			List<KeyValuePair<Vector2, Vector2>> stretches = new List<KeyValuePair<Vector2, Vector2>>();
			if (path.Count == 1 && path[0].y >= water)
			{
				Vector2 only = new Vector2(path[0].x, path[0].z);
				stretches.Add(new KeyValuePair<Vector2, Vector2>(only, only));
			}
			for (int i = 1; i < path.Count; i++)
			{
				if (path[i - 1].y >= water && path[i].y >= water)
				{
					stretches.Add(new KeyValuePair<Vector2, Vector2>(new Vector2(path[i - 1].x, path[i - 1].z), new Vector2(path[i].x, path[i].z)));
				}
			}
			return(stretches);
		}

		/// <summary>
		/// Picks the points along a path the hoe's path is painted at - the first out of the water, then each at least a
		/// spacing across the ground from the last painted, and the last - leaving out those under water, though the
		/// distance across them still counts
		/// </summary>
		/// <param name="path">The path's points</param>
		/// <param name="spacing">How far apart the painted points are, in meters</param>
		/// <param name="water">The height a point under water is below</param>
		/// <returns>The painted points' places in the path, in order</returns>
		internal static List<int> PaintSteps(List<Vector3> path, float spacing, float water)
		{
			List<int> steps = new List<int>();
			float travelled = spacing;
			for (int i = 0; i < path.Count; i++)
			{
				if (i > 0)
				{
					travelled += Utils.DistanceXZ(path[i - 1], path[i]);
				}
				if (path[i].y < water)
				{
					continue;
				}
				if (travelled >= spacing || i == path.Count - 1)
				{
					travelled = 0f;
					steps.Add(i);
				}
			}
			return(steps);
		}

		/// <summary>
		/// Paints the ground under each floor piece of the village's houses solid dirt (see PaintDirt), so no grass grows
		/// through the floors - leaving the ground where it is, and the ground under a raised blueprint house, like a
		/// Swamp house on stilts, as it grows (see VillageBlueprints.IsRaisedHouse)
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="blockers">The objects around the village</param>
		/// <returns>How many floor pieces it painted under</returns>
		private static int PaintFloors(ZDO zdo, List<House> houses, List<Blocker> blockers)
		{
			List<House> grounded = houses.FindAll((House house) => !VillageBlueprints.IsRaisedHouse(zdo, house));
			List<DirtPatch> patches = new List<DirtPatch>();
			foreach (Blocker blocker in blockers)
			{
				if (!blocker.Structure || blocker.View == null || !blocker.View.IsValid())
				{
					continue;
				}
				string name = Utils.GetPrefabName(blocker.View.gameObject);
				if (name.IndexOf(FloorName, System.StringComparison.OrdinalIgnoreCase) < 0 || !grounded.Exists((House house) => Village.InHouse(house, blocker.Center, 1f)))
				{
					continue;
				}
				// A circle reaching the floor's corners, however it's turned
				Vector2 center = new Vector2(blocker.Center.x, blocker.Center.z);
				float radius = Mathf.Max(FloorPaintRadius, blocker.Radius);
				patches.Add(new DirtPatch { Low = center - Vector2.one * radius, High = center + Vector2.one * radius, Covers = (Vector2 cell) => ((cell - center).sqrMagnitude <= radius * radius) });
			}
			PaintDirt(patches);
			return(patches.Count);
		}

		/// <summary>
		/// Paints the ground across the inside of each blueprint building standing on its floors solid dirt (see
		/// PaintDirt), so no grass grows on the open ground leveled with its floors, like the gap a hearth stands in - the
		/// same ground the leveling counts as inside its walls (see Grid.FitToFloors). A raised blueprint house, like a
		/// Swamp house on stilts, is left as it grows
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses</param>
		/// <returns>How many buildings it painted inside</returns>
		private static int PaintInsides(ZDO zdo, List<House> houses)
		{
			List<DirtPatch> patches = new List<DirtPatch>();
			foreach (House house in houses)
			{
				if (!VillageBlueprints.IsBlueprintHouse(zdo, house) || VillageBlueprints.IsRaisedHouse(zdo, house))
				{
					continue;
				}
				FootprintBox(house, out Vector2 low, out Vector2 high);
				House inside = house;
				patches.Add(new DirtPatch { Low = low, High = high, Covers = (Vector2 cell) => Village.InHouse(inside, new Vector3(cell.x, 0f, cell.y), 0f) });
			}
			PaintDirt(patches);
			return(patches.Count);
		}

		/// <summary>
		/// Works out the box a house's walls lie in, seen from above, as the house is turned
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="low">The box's least corner, x and z</param>
		/// <param name="high">The box's greatest corner, x and z</param>
		internal static void FootprintBox(House house, out Vector2 low, out Vector2 high)
		{
			Vector2 half = Village.HouseHalf(house);
			low = new Vector2(float.MaxValue, float.MaxValue);
			high = new Vector2(float.MinValue, float.MinValue);
			foreach (Vector2 corner in new[] { new Vector2(half.x, half.y), new Vector2(-half.x, half.y), new Vector2(half.x, -half.y), new Vector2(-half.x, -half.y) })
			{
				Vector3 point = VillageBarrels.HouseWorld(house, corner);
				low = Vector2.Min(low, new Vector2(point.x, point.z));
				high = Vector2.Max(high, new Vector2(point.x, point.z));
			}
		}

		/// <summary>
		/// Works out how far from a farm's middle the trees, bushes, rocks and logs are cleared - FarmClearMargin past
		/// its fence, or past the largest fence a farm gets when its generator didn't note its own
		/// </summary>
		/// <param name="generator">The farm's generator's ZDO</param>
		/// <returns>The distance, in meters</returns>
		private static float FarmClearRadius(ZDO generator)
		{
			return(generator.GetFloat(VillageFarmhouses.FenceKey, VillageFarmhouses.FenceRadiusMax) + FarmClearMargin);
		}

		/// <summary>
		/// Lists the prefabs the world grows across its zones - its trees, bushes, rocks, logs and what's picked (see
		/// ZoneSystem.m_vegetation)
		/// </summary>
		/// <returns>The prefabs' name hashes</returns>
		internal static HashSet<int> WildPrefabs()
		{
			HashSet<int> wilds = new HashSet<int>();
			if (ZoneSystem.instance == null)
			{
				return(wilds);
			}
			foreach (ZoneSystem.ZoneVegetation vegetation in ZoneSystem.instance.m_vegetation)
			{
				if (vegetation.m_prefab != null)
				{
					wilds.Add(vegetation.m_prefab.name.GetStableHashCode());
				}
			}
			return(wilds);
		}

		/// <summary>
		/// Removes the trees, bushes, rocks and logs the world grew within a distance of a farm's middle - in its own
		/// zone and the zones around it, which its widened fields, pens and houses reach into - and within each of the
		/// village's houses' half size of its middle, for a house standing just outside the fence or off on its own,
		/// leaving what's picked, like branches, stones and berries (see ClearPickables), and the oaks, which the village
		/// is built around (see VillageOaks)
		/// </summary>
		/// <remarks>
		/// A location only clears what grows in its own zone, as it's generated, so this is done once everything around
		/// the village has loaded, whichever zone was generated first. A zone counts as loaded before the game has made
		/// an object for each of its ZDOs, which it does a few at a time, so the clearing goes by the zones' ZDOs rather
		/// than the objects made so far
		/// </remarks>
		/// <param name="farm">The farm's generator</param>
		/// <param name="radius">How far from its middle to clear, in meters</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="cleared">Each thing cleared, as its prefab and where it stood, added to, or null</param>
		/// <returns>How many things were cleared</returns>
		private static int ClearWilds(Vector3 farm, float radius, List<House> houses, List<string> cleared = null)
		{
			HashSet<int> wilds = WildPrefabs();
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(farm, radius, zdos);
			foreach (House house in houses)
			{
				if (Utils.DistanceXZ(house.Center, farm) + house.HalfSize > radius)
				{
					VillageRespawn.ZdosNear(house.Center, house.HalfSize, zdos);
				}
			}
			HashSet<ZDO> seen = new HashSet<ZDO>();
			Dictionary<int, bool> kept = new Dictionary<int, bool>();
			int count = 0;
			foreach (ZDO zdo in zdos)
			{
				int prefab = zdo.GetPrefab();
				if (!wilds.Contains(prefab) || !seen.Add(zdo) || !InClearing(zdo.GetPosition(), farm, radius, houses))
				{
					continue;
				}
				if (!kept.TryGetValue(prefab, out bool keep))
				{
					GameObject found = ZNetScene.instance.GetPrefab(prefab);
					keep = (found == null || found.GetComponent<Pickable>() != null || VillageOaks.IsOak(prefab));
					kept[prefab] = keep;
				}
				if (keep)
				{
					continue;
				}
				if (cleared != null)
				{
					GameObject found = ZNetScene.instance.GetPrefab(prefab);
					cleared.Add(found.name + " at " + Coords.Of(zdo.GetPosition(), "F1"));
				}
				RemoveWild(zdo);
				count++;
			}
			return(count);
		}

		/// <summary>
		/// Removes something the world grew, whether or not the game has made its object yet
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		internal static void RemoveWild(ZDO zdo)
		{
			ZNetView view = ZNetScene.instance.FindInstance(zdo);
			if (view != null)
			{
				view.ClaimOwnership();
				ZNetScene.instance.Destroy(view.gameObject);
			}
			else
			{
				zdo.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(zdo);
			}
		}

		/// <summary>
		/// Removes what's picked that the world grew, like berry bushes and stones, from the ground a new village's
		/// fields, pens and windmill are leveled on, so none ends up in a fence, where no viking reaches it, or where a
		/// crop goes. What a player or a mod built or could have planted stays, and so does what stands in a village
		/// that's already laid (see ClearsPickable)
		/// </summary>
		/// <remarks>
		/// Only for a village being laid - a wild pickable can be the same prefab as a crop its vikings grow later. It
		/// goes by the zones' ZDOs, as ClearWilds does
		/// </remarks>
		/// <param name="leveled">The ground that's leveled (see FarmFields.LeveledGround)</param>
		/// <returns>Each thing cleared, as its prefab and where it stood</returns>
		private static List<string> ClearPickables(List<House> leveled)
		{
			List<string> cleared = new List<string>();
			if (leveled.Count == 0)
			{
				return(cleared);
			}
			HashSet<int> wilds = WildPrefabs();
			wilds.ExceptWith(PlantedPrefabs());
			List<ZDO> zdos = new List<ZDO>();
			foreach (House ground in leveled)
			{
				VillageRespawn.ZdosNear(ground.Center, ground.Half.magnitude, zdos);
			}
			HashSet<ZDO> seen = new HashSet<ZDO>();
			foreach (ZDO zdo in zdos)
			{
				if (!wilds.Contains(zdo.GetPrefab()) || !seen.Add(zdo))
				{
					continue;
				}
				Vector3 at = zdo.GetPosition();
				bool built = (zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || zdo.GetBool(VillageRecords.BuiltKey));
				if (!ClearsPickable(at, leveled, built))
				{
					continue;
				}
				GameObject prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
				if (prefab == null || prefab.GetComponent<Pickable>() == null || InLaidVillage(at))
				{
					continue;
				}
				cleared.Add(prefab.name + " at " + Coords.Of(at, "F1"));
				RemoveWild(zdo);
			}
			return(cleared);
		}

		/// <summary>
		/// Checks whether a wild pickable is cleared for a village's fields, pens and windmill - when it stands on the
		/// ground leveled for one, which runs out past its fence, and nobody built it
		/// </summary>
		/// <param name="point">Where it stands</param>
		/// <param name="leveled">The ground that's leveled (see FarmFields.LeveledGround)</param>
		/// <param name="built">Whether a player or a mod built it</param>
		/// <returns>True when it is</returns>
		internal static bool ClearsPickable(Vector3 point, List<House> leveled, bool built)
		{
			return(!built && leveled.Exists((House ground) => Village.InHouse(ground, point, 0f)));
		}

		/// <summary>
		/// Lists the prefabs that plants grow into, the game's and other mods', like carrots grown for their seeds -
		/// nothing on one tells whether it was planted or grew wild
		/// </summary>
		/// <returns>The prefabs' name hashes</returns>
		private static HashSet<int> PlantedPrefabs()
		{
			HashSet<int> planted = new HashSet<int>();
			foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
			{
				Plant plant = ((prefab != null) ? prefab.GetComponent<Plant>() : null);
				if (plant == null || plant.m_grownPrefabs == null)
				{
					continue;
				}
				foreach (GameObject grown in plant.m_grownPrefabs)
				{
					if (grown != null)
					{
						planted.Add(grown.name.GetStableHashCode());
					}
				}
			}
			return(planted);
		}

		/// <summary>
		/// Checks whether a point is in a loaded village whose paths have been laid, like in its forage patch
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool InLaidVillage(Vector3 point)
		{
			foreach (Village village in Village.Loaded())
			{
				if (Laid(village.Zdo) && village.Contains(point))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is on the ground cleared of trees, bushes, rocks and logs around a village (see
		/// ClearWilds) - within a distance of its farm's middle, or within one of its houses' half size of the house's
		/// middle, measured level
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="farm">The farm's middle</param>
		/// <param name="radius">How far from the farm's middle is cleared, in meters</param>
		/// <param name="houses">The village's houses</param>
		/// <returns>True when it is</returns>
		internal static bool InClearing(Vector3 point, Vector3 farm, float radius, List<House> houses)
		{
			if (Utils.DistanceXZ(point, farm) <= radius)
			{
				return(true);
			}
			return(houses.Exists((House house) => Utils.DistanceXZ(point, house.Center) <= house.HalfSize));
		}

		/// <summary>
		/// Clears the trees, bushes, rocks and logs around a village's farm and its houses again (see ClearWilds), for
		/// what the game hadn't brought in yet when its paths were laid - like a ZDO still on its way from the server
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		/// <returns>Each thing cleared, as its prefab and where it stood</returns>
		internal static List<string> ClearWildsAgain(Village village)
		{
			List<string> cleared = new List<string>();
			ClearWilds(village.Farm, FarmClearRadius(village.Zdo), village.Houses, cleared);
			return(cleared);
		}

		/// <summary>
		/// Removes the tar lying within a distance of a farm's middle, like a tar pit's - any of it reaching that far in -
		/// along with the creature spawners standing in it, which bring its tar growths back, noting where each lay so its
		/// hollow can be filled (see Grid.FillHollows). The village's own livestock spawners stay
		/// </summary>
		/// <param name="farm">The farm's middle</param>
		/// <param name="radius">How far from its middle to clear, in meters</param>
		/// <returns>Where the tar lay</returns>
		private static List<Hollow> ClearTar(Vector3 farm, float radius)
		{
			List<Hollow> hollows = new List<Hollow>();
			List<ZNetView> found = new List<ZNetView>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZNetView view = instance.Value;
				LiquidVolume liquid = ((view != null && view.IsValid()) ? view.GetComponent<LiquidVolume>() : null);
				if (liquid == null || liquid.m_liquidType != LiquidType.Tar)
				{
					continue;
				}
				float half = liquid.m_width * liquid.m_scale / 2f;
				if (Utils.DistanceXZ(view.transform.position, farm) > radius + half)
				{
					continue;
				}
				hollows.Add(new Hollow { Center = view.transform.position, Half = half });
				found.Add(view);
			}
			if (hollows.Count > 0)
			{
				foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
				{
					ZNetView view = instance.Value;
					if (view == null || !view.IsValid() || view.GetComponent<CreatureSpawner>() == null || instance.Key.GetString(Livestock.KindKey).Length > 0)
					{
						continue;
					}
					Vector3 at = view.transform.position;
					if (hollows.Exists((Hollow hollow) => Mathf.Abs(at.x - hollow.Center.x) <= hollow.Half && Mathf.Abs(at.z - hollow.Center.z) <= hollow.Half))
					{
						found.Add(view);
					}
				}
			}
			foreach (ZNetView view in found)
			{
				view.ClaimOwnership();
				ZNetScene.instance.Destroy(view.gameObject);
			}
			return(hollows);
		}

		/// <summary>
		/// Removes the wild creatures standing within a distance of a farm's middle as its village is laid - enemies and
		/// animals the world spawned there before it went up, which would otherwise be inside its pens and fields or
		/// fighting its vikings from the start, zombie vikings among them. Players, living vikings, valkyries and tamed
		/// creatures are left alone
		/// </summary>
		/// <param name="farm">The farm's middle</param>
		/// <param name="radius">How far from its middle to clear, in meters</param>
		/// <returns>How many creatures were removed</returns>
		internal static int ClearCreatures(Vector3 farm, float radius)
		{
			return(ClearCreatures((Vector3 at) => Utils.DistanceXZ(at, farm) <= radius, null));
		}

		/// <summary>
		/// Removes the wild creatures standing in an area - enemies and animals the world spawned, zombie vikings among
		/// them. Players, living vikings, valkyries, tamed creatures and a village's own training dummies, like those a
		/// city's blueprints put up (see VillageTraining.IsDummy), are left alone
		/// </summary>
		/// <param name="inside">Whether a spot is in the area</param>
		/// <param name="removed">How many of each prefab were removed, added to, or null</param>
		/// <returns>How many creatures were removed</returns>
		internal static int ClearCreatures(System.Func<Vector3, bool> inside, Dictionary<string, int> removed)
		{
			List<Character> found = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsPlayer() || character.IsTamed() || character.GetComponent<BaseAI>() == null || character.m_nview == null || !character.m_nview.IsValid())
				{
					continue;
				}
				if (Kriona.Vikings.VikingCore.IsLivingViking(character) || Kriona.Vikings.ValkyrieLink.IsValkyrie(character) || VillageTraining.IsDummy(character))
				{
					continue;
				}
				if (inside(character.transform.position))
				{
					found.Add(character);
				}
			}
			foreach (Character character in found)
			{
				if (removed != null)
				{
					string name = Utils.GetPrefabName(character.gameObject);
					removed.TryGetValue(name, out int count);
					removed[name] = count + 1;
				}
				character.m_nview.ClaimOwnership();
				ZNetScene.instance.Destroy(character.gameObject);
			}
			return(found.Count);
		}

		/// <summary>
		/// Removes the clutter lying on the paths or under the fire - branches, stones, small trees and small rocks
		/// </summary>
		/// <param name="blockers">The objects around the village</param>
		/// <param name="path">Every path's points, or the fire's spot</param>
		/// <param name="room">How far from each point it's cleared, in meters</param>
		/// <returns>How many things were cleared</returns>
		internal static int Clear(List<Blocker> blockers, List<Vector3> path, float room = ClearRadius)
		{
			int cleared = 0;
			foreach (Blocker blocker in blockers)
			{
				if (blocker.Kind != Kind.Clear || blocker.View == null || !blocker.View.IsValid())
				{
					continue;
				}
				float reach = blocker.Radius + room;
				foreach (Vector3 point in path)
				{
					if (Utils.DistanceXZ(point, blocker.Center) <= reach)
					{
						blocker.View.ClaimOwnership();
						ZNetScene.instance.Destroy(blocker.View.gameObject);
						cleared++;
						break;
					}
				}
			}
			return(cleared);
		}
	}
}
