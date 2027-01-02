using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The ground a city is built on, made the ground's own height rather than a change dug or raised into it - so the
	/// game's limit of 8 meters up or down from the ground's own height (see TerrainComp.ApplyToHeightmap) counts from
	/// the city's ground, and a city can be leveled however far its site lies from the world's height. Its moat is left
	/// at the city's height here and dug by the building as a change to the ground, as deep as that limit (see
	/// CityPlan.InMoat), so no one can dig it deeper. In the Ashlands, its ground has no lava either (see ClearLava)
	/// </summary>
	/// <remarks>
	/// A city leaves a marker in each zone its ground reaches into - an object with nothing to see, kept with the world,
	/// holding where the city's anchor stands, its seed and the height its ground is leveled to. While a marker is in
	/// the world, its zone's heightmap is shaped to the city's ground (see CityPlan.GroundAt) before the game's terrain
	/// modifiers and the ground players dig and raise are put on it, the way the terrain modifiers of the game's
	/// locations shape the ground under them (see Heightmap.ApplyModifiers). Since each zone has its own marker, its
	/// ground is shaped whenever it's loaded, however far it lies from the city's anchor. A zone's heightmap finds its
	/// markers from the ZDOs in the zone, whether their objects are loaded or not, since the game loads and unloads a
	/// zone's objects over several frames - a viking made before its zone's marker, or still standing there after the
	/// marker unloaded, would otherwise find the world's own ground over its head and fall through it
	/// </remarks>
	internal static class CityGround
	{
		/// <summary>
		/// The marker's prefab
		/// </summary>
		public const string PrefabName = "VikingCityGround";
		public static readonly int PrefabHash = PrefabName.GetStableHashCode();

		/// <summary>
		/// On a marker, where its city's anchor stands - beside its city's seed, designs, size and level, under the
		/// anchor's own keys (CityAnchor.SeedKey, DesignsKey, RoomKey and LevelKey)
		/// </summary>
		public static readonly int AnchorKey = "kriona.VikingVillages.cityGroundAnchor".GetStableHashCode();

		/// <summary>
		/// How far past a city's ground a zone can lie and still get a marker, in meters, so a zone whose edge only
		/// touches it gets one too
		/// </summary>
		private const float ZoneMargin = 1f;

		/// <summary>
		/// How far from a zone's middle the grass is grown again once its ground changes shape, in meters - out to its
		/// corners
		/// </summary>
		private const float GrassReach = 46f;

		private static GameObject prefab;
		private static GameObject prefabHolder;

		/// <summary>
		/// The markers loaded now, which shape the distant ground too
		/// </summary>
		private static readonly List<CityGroundMarker> loaded = new List<CityGroundMarker>();

		/// <summary>
		/// The anchors of the cities a heightmap has been shaped to so far, as it's shaped
		/// </summary>
		private static readonly List<Vector3> shaped = new List<Vector3>();

		/// <summary>
		/// The ZDOs of the markers that may stand on a heightmap, as it's shaped
		/// </summary>
		private static readonly List<ZDO> candidates = new List<ZDO>();

		/// <summary>
		/// Whether markers are being placed (see Place), and where the markers placed stand, waiting to have their zones'
		/// heightmaps built again one a frame (see PokeNext) - building every zone of a city's ground again in one frame
		/// takes a few hundred milliseconds
		/// </summary>
		private static bool placing;
		private static readonly Queue<Vector3> toPoke = new Queue<Vector3>();

		/// <summary>
		/// The heightmaps about to be built again for a marker (see Poke), whose water takes on the waves of the new
		/// ground's depth once they are (see Rebuilt)
		/// </summary>
		private static readonly HashSet<Heightmap> poked = new HashSet<Heightmap>();

		/// <summary>
		/// Adds the marker's prefab to a world's prefabs, building it the first time, with its markers kept out of the
		/// world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			if (scene.m_namedPrefabs.ContainsKey(PrefabHash))
			{
				return;
			}
			prefab = (prefab ?? BuildPrefab());
			scene.m_prefabs.Add(prefab);
			scene.m_namedPrefabs.Add(PrefabHash, prefab);
			HiddenPrefabs.Hide(Plugin.PluginGuid, PrefabName);
		}

		/// <summary>
		/// Builds the marker - an empty object kept with the world, with nothing to see or bump into
		/// </summary>
		/// <remarks>
		/// It sits under an inactive object, so its network view and marker don't wake while it's set up, and it's kept
		/// across worlds
		/// </remarks>
		/// <returns>The prefab</returns>
		private static GameObject BuildPrefab()
		{
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("VikingVillages city ground");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject marker = new GameObject(PrefabName);
			marker.transform.SetParent(prefabHolder.transform, false);
			ZNetView view = marker.AddComponent<ZNetView>();
			view.m_persistent = true;
			view.m_type = ZDO.ObjectType.Default;
			marker.AddComponent<CityGroundMarker>();
			return(marker);
		}

		/// <summary>
		/// Leaves a city's markers, one in the middle of each zone its ground reaches into, so its ground is shaped from
		/// then on - their zones' heightmaps built again one a frame after (see PokeNext)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="seed">The city's seed</param>
		/// <param name="picks">Which designs it's built from (see CityAnchor.DesignsKey)</param>
		/// <param name="level">The height its ground is leveled to</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>How many markers it left</returns>
		public static int Place(CityKind city, Vector3 anchor, int seed, string picks, float level, CityPlan plan)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(PrefabHash) : null);
			if (found == null)
			{
				return(0);
			}
			int placed = 0;
			List<string> left = new List<string>();
			placing = true;
			try
			{
				foreach (Vector2Int zone in Zones(new Vector2(anchor.x, anchor.z), plan))
				{
					Vector2 middle = ZoneMiddle(zone);
					GameObject instance = Object.Instantiate(found, new Vector3(middle.x, level, middle.y), Quaternion.identity);
					ZNetView view = instance.GetComponent<ZNetView>();
					ZDO zdo = ((view != null) ? view.GetZDO() : null);
					if (zdo == null)
					{
						left.Add(zone.x + "," + zone.y + " none");
						continue;
					}
					zdo.Set(AnchorKey, anchor);
					zdo.Set(CityAnchor.SeedKey, seed);
					zdo.Set(CityAnchor.DesignsKey, picks);
					zdo.Set(CityAnchor.LevelKey, level);
					plan.Size.Note(zdo);
					city.Note(zdo);
					left.Add(zone.x + "," + zone.y + " " + zdo.m_uid);
					placed++;
				}
			}
			finally
			{
				placing = false;
			}
			Plugin.Log.LogInfo("City ground audit: left the ground markers of the city at " + Coords.Of(anchor) + " - by zone: " + string.Join(", ", left));
			return(placed);
		}

		/// <summary>
		/// Has the zone's heightmap of the next marker placed waiting built again (see Place) - call it every frame
		/// </summary>
		public static void PokeNext()
		{
			if (toPoke.Count > 0)
			{
				Poke(toPoke.Dequeue());
			}
		}

		/// <summary>
		/// Forgets the markers placed waiting to have their heightmaps built again, as the world is left
		/// </summary>
		public static void Forget()
		{
			toPoke.Clear();
			poked.Clear();
		}

		/// <summary>
		/// Gives the water over a heightmap built again for a marker the waves of its new depth, so ground raised out of
		/// deep water isn't washed over by the waves of the deep sea (see CalmWater.MatchGround)
		/// </summary>
		/// <param name="map">The heightmap, built again</param>
		public static void Rebuilt(Heightmap map)
		{
			if (poked.Remove(map))
			{
				CalmWater.MatchGround(map);
			}
		}

		/// <summary>
		/// Lists the zones a city's ground reaches into - each zone the ground of one of its Areas comes within
		/// ZoneMargin of
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands, seen from above</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>The zones, each once</returns>
		internal static List<Vector2Int> Zones(Vector2 anchor, CityPlan plan)
		{
			List<Vector2Int> zones = new List<Vector2Int>();
			foreach (CityLayout.Box area in plan.Areas)
			{
				int west = ZoneOf(anchor.x + area.Min.x - ZoneMargin);
				int east = ZoneOf(anchor.x + area.Max.x + ZoneMargin);
				int south = ZoneOf(anchor.y + area.Min.y - ZoneMargin);
				int north = ZoneOf(anchor.y + area.Max.y + ZoneMargin);
				for (int x = west; x <= east; x++)
				{
					for (int z = south; z <= north; z++)
					{
						Vector2Int zone = new Vector2Int(x, z);
						if (!zones.Contains(zone))
						{
							zones.Add(zone);
						}
					}
				}
			}
			return(zones);
		}

		/// <summary>
		/// Gets the zone a spot lies in along one direction, the way ZoneSystem.GetZone does
		/// </summary>
		/// <param name="coordinate">The spot's x or z</param>
		/// <returns>The zone's x or y</returns>
		internal static int ZoneOf(float coordinate)
		{
			return(Mathf.FloorToInt((coordinate + ZoneSystem.c_ZoneSizeHalf) / ZoneSystem.c_ZoneSize));
		}

		/// <summary>
		/// Gets the middle of a zone, the way ZoneSystem.GetZonePos does
		/// </summary>
		/// <param name="zone">The zone</param>
		/// <returns>Its middle, seen from above</returns>
		internal static Vector2 ZoneMiddle(Vector2Int zone)
		{
			return(new Vector2(zone.x * ZoneSystem.c_ZoneSize, zone.y * ZoneSystem.c_ZoneSize));
		}

		/// <summary>
		/// Gets the height of a city's ground at a point - level inside its moat, its farms' terraces across its farms,
		/// dug down in the moat and banking back to the world's height past them (see CityPlan.GroundAt), or the world's
		/// height where the city's ground doesn't reach
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="ground">The world's height there</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <param name="dug">Whether the moat is dug - false for the heightmap's own ground</param>
		/// <returns>The height</returns>
		internal static float HeightAt(CityPlan plan, Vector2 point, float ground, float level, bool dug = true)
		{
			if (!plan.InSite(point))
			{
				return(ground);
			}
			return(level + plan.GroundAt(point, ground - level, dug));
		}

		/// <summary>
		/// Notes a marker as loaded and has its zone's heightmap shaped to its city's ground - at once, or in its turn
		/// for one just placed (see PokeNext)
		/// </summary>
		/// <param name="marker">The marker, as it wakes</param>
		public static void Add(CityGroundMarker marker)
		{
			loaded.Add(marker);
			if (placing)
			{
				toPoke.Enqueue(marker.transform.position);
				return;
			}
			Poke(marker.transform.position);
		}

		/// <summary>
		/// Forgets a marker as it's unloaded or taken out of the world, having its zone's heightmap shaped again without
		/// it once it's out of the world or the mod is off - a marker only unloaded still shapes its zone through its ZDO
		/// (see Shape)
		/// </summary>
		/// <param name="marker">The marker, as it's destroyed</param>
		public static void Remove(CityGroundMarker marker)
		{
			if (loaded.Remove(marker) && (!ModSwitch.IsOn || Gone(marker.Id)))
			{
				Poke(marker.transform.position);
			}
		}

		/// <summary>
		/// Checks whether a marker's ZDO is out of the world - gone, or being destroyed by this game, which drops it
		/// from its ZDOs a frame later, before the heightmap is built again
		/// </summary>
		/// <param name="id">The ID of the marker's ZDO, or ZDOID.None when it's unknown</param>
		/// <returns>True when it is, or when it can't be told</returns>
		private static bool Gone(ZDOID id)
		{
			if (id == ZDOID.None || ZDOMan.instance == null)
			{
				return(true);
			}
			return(ZDOMan.instance.GetZDO(id) == null || ZDOMan.instance.m_destroySendList.Contains(id));
		}

		/// <summary>
		/// Has the heightmap at a marker built again at the end of the frame, the way a terrain modifier does as it
		/// wakes, and grows its grass again
		/// </summary>
		/// <param name="position">Where the marker stands</param>
		private static void Poke(Vector3 position)
		{
			Heightmap map = Heightmap.FindHeightmap(position);
			if (map != null)
			{
				poked.Add(map);
				map.Poke(2);
			}
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(position, GrassReach);
			}
		}

		/// <summary>
		/// Shapes a heightmap being built to the ground of the cities whose markers stand on it, while it still holds the
		/// world's own heights, so the game's terrain modifiers and the ground players dig and raise go on top of it - a
		/// zone's heightmap from the markers whose ZDOs are in its zone, loaded or not, and the distant ground from the
		/// markers loaded
		/// </summary>
		/// <param name="map">The heightmap</param>
		public static void Shape(Heightmap map)
		{
			candidates.Clear();
			foreach (CityGroundMarker marker in loaded)
			{
				ZDO zdo = marker.Zdo;
				if (zdo != null)
				{
					candidates.Add(zdo);
				}
			}
			if (!map.IsDistantLod)
			{
				AddZoneMarkers(ZoneSystem.GetZone(map.transform.position));
			}
			if (candidates.Count == 0)
			{
				return;
			}
			Vector3 center = map.transform.position;
			float reach = map.m_width * map.m_scale / 2f;
			shaped.Clear();
			foreach (ZDO zdo in candidates)
			{
				Vector3 position = zdo.GetPosition();
				if (Mathf.Abs(position.x - center.x) > reach || Mathf.Abs(position.z - center.z) > reach)
				{
					continue;
				}
				Vector3 anchor = zdo.GetVec3(AnchorKey, Vector3.zero);
				if (shaped.Contains(anchor))
				{
					continue;
				}
				shaped.Add(anchor);
				CityPlan plan = CityBuilder.PlanAt(CityKind.BaseOf(zdo), zdo.GetInt(CityAnchor.SeedKey), zdo.GetString(CityAnchor.DesignsKey), anchor, CitySize.Of(zdo));
				if (plan != null)
				{
					ShapeCity(map, plan, anchor, zdo.GetFloat(CityAnchor.LevelKey, anchor.y));
					ClearLava(map, plan, anchor);
				}
			}
		}

		/// <summary>
		/// Adds the ZDOs of the markers in a zone to the candidates, whether their objects are loaded or not
		/// </summary>
		/// <param name="zone">The zone</param>
		private static void AddZoneMarkers(Vector2s zone)
		{
			if (ZDOMan.instance == null || ZDOMan.instance.m_objectsBySector == null)
			{
				return;
			}
			List<ZDO> inZone = ZDOMan.instance.m_objectsBySector[ZoneSystem.SectorToIndex(zone).Sector];
			if (inZone == null)
			{
				return;
			}
			foreach (ZDO zdo in inZone)
			{
				if (zdo.GetPrefab() == PrefabHash && !candidates.Contains(zdo))
				{
					candidates.Add(zdo);
				}
			}
		}

		/// <summary>
		/// Counts the markers whose ZDOs are in a zone, whether their objects are loaded or not
		/// </summary>
		/// <param name="zone">The zone</param>
		/// <returns>How many there are</returns>
		internal static int MarkersIn(Vector2s zone)
		{
			return(MarkersOf(zone).Count);
		}

		/// <summary>
		/// Lists the ZDOs of the markers in a zone, whether their objects are loaded or not
		/// </summary>
		/// <param name="zone">The zone</param>
		/// <returns>The markers' ZDOs</returns>
		private static List<ZDO> MarkersOf(Vector2s zone)
		{
			if (ZDOMan.instance == null || ZDOMan.instance.m_objectsBySector == null)
			{
				return(new List<ZDO>());
			}
			List<ZDO> inZone = ZDOMan.instance.m_objectsBySector[ZoneSystem.SectorToIndex(zone).Sector];
			return((inZone != null) ? inZone.FindAll((ZDO zdo) => zdo.GetPrefab() == PrefabHash) : new List<ZDO>());
		}

		/// <summary>
		/// Checks that each zone a city's ground reaches into holds one of the city's markers, writing to the log each zone
		/// that has none, with any other cities' markers there, and leaving a new marker in it, so its ground is shaped
		/// from then on, once its heightmap is built again as the marker loads. Only the server knows every object in the
		/// world, so only it can tell a marker is missing
		/// </summary>
		/// <param name="city">The city's anchor's ZDO, its markers placed</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>How many zones had none</returns>
		internal static int Repair(ZDO city, CityPlan plan)
		{
			Vector3 anchor = city.GetPosition();
			int seed = city.GetInt(CityAnchor.SeedKey);
			float level = city.GetFloat(CityAnchor.LevelKey, anchor.y);
			int missing = 0;
			foreach (Vector2Int zone in Zones(new Vector2(anchor.x, anchor.z), plan))
			{
				List<ZDO> markers = MarkersOf(new Vector2s(zone.x, zone.y));
				if (markers.Exists((ZDO marker) => marker.GetVec3(AnchorKey, Vector3.zero) == anchor))
				{
					continue;
				}
				Vector2 middle = ZoneMiddle(zone);
				ZDO zdo = ZDOMan.instance.CreateNewZDO(new Vector3(middle.x, level, middle.y), PrefabHash);
				zdo.SetPrefab(PrefabHash);
				zdo.Persistent = true;
				zdo.Type = ZDO.ObjectType.Default;
				zdo.Set(AnchorKey, anchor);
				zdo.Set(CityAnchor.SeedKey, seed);
				zdo.Set(CityAnchor.DesignsKey, city.GetString(CityAnchor.DesignsKey));
				zdo.Set(CityAnchor.LevelKey, level);
				plan.Size.Note(zdo);
				CityKind.BaseOf(city).Note(zdo);
				missing++;
				string others = string.Join(", ", markers.ConvertAll((ZDO marker) => "one of the city at " + Coords.Of(marker.GetVec3(AnchorKey, Vector3.zero)) + " at " + Coords.Of(marker.GetPosition())));
				Plugin.Log.LogWarning("City: the zone " + zone.x + "," + zone.y + " of the city at " + Coords.Of(anchor) + " had none of the city's ground markers, so its ground lay as the world made it - left one at " + Coords.Of(zdo.GetPosition()) + ((markers.Count > 0) ? ", beside " + others : ""));
			}
			return(missing);
		}

		/// <summary>
		/// Counts the markers loaded within half a zone of a point, either way along x and z
		/// </summary>
		/// <param name="point">The point, like a zone's middle</param>
		/// <returns>How many there are</returns>
		internal static int LoadedNear(Vector3 point)
		{
			return(loaded.FindAll((CityGroundMarker marker) => marker != null && Mathf.Abs(marker.transform.position.x - point.x) <= ZoneSystem.c_ZoneSizeHalf && Mathf.Abs(marker.transform.position.z - point.z) <= ZoneSystem.c_ZoneSizeHalf).Count);
		}

		/// <summary>
		/// Shapes a heightmap to a city's ground, its moat left undug
		/// </summary>
		/// <param name="map">The heightmap, holding the world's own heights</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="level">The height its ground is leveled to</param>
		private static void ShapeCity(Heightmap map, CityPlan plan, Vector3 anchor, float level)
		{
			int size = map.m_width + 1;
			int half = map.m_width / 2;
			Vector3 origin = map.transform.position;
			for (int i = 0; i < size; i++)
			{
				for (int j = 0; j < size; j++)
				{
					Vector2 point = new Vector2(origin.x + (j - half) * map.m_scale - anchor.x, origin.z + (i - half) * map.m_scale - anchor.z);
					int index = i * size + j;
					map.m_heights[index] = HeightAt(plan, point, map.m_heights[index] + origin.y, level, false) - origin.y;
				}
			}
		}

		/// <summary>
		/// Takes the Ashlands' lava out of a city's ground in a heightmap, leaving plain ash (see CityPlan.LavaLeft)
		/// </summary>
		/// <remarks>
		/// The game reads lava from the alpha of the ground's paint (see Heightmap.GetLava). The terrain compiler puts
		/// the cells painted or hoed over the heightmap's right after this, each with the alpha it had as it was painted,
		/// so its cells lose their lava too. Only the Ashlands' alpha is lava - in other biomes it's how much grows there
		/// </remarks>
		/// <param name="map">The heightmap, holding the world's own paint</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		private static void ClearLava(Heightmap map, CityPlan plan, Vector3 anchor)
		{
			if (WorldGenerator.instance == null || WorldGenerator.instance.GetBiome(anchor.x, anchor.z) != Heightmap.Biome.AshLands)
			{
				return;
			}
			int size = map.m_width + 1;
			int half = size / 2;
			Vector3 origin = map.transform.position;
			Color[] mask = map.m_paintMask.GetPixels();
			TerrainComp terrain = (map.IsDistantLod ? null : TerrainComp.FindTerrainCompiler(origin));
			Color[] painted = ((terrain != null && terrain.m_initialized && terrain.m_paintMask.Length == mask.Length) ? terrain.m_paintMask : null);
			bool changed = false;
			for (int index = 0; index < mask.Length; index++)
			{
				if (mask[index].a <= 0f)
				{
					continue;
				}
				float left = plan.LavaLeft(CityPlan.CellSpot(origin, anchor, half, map.m_scale, index / size, index % size));
				if (left >= 1f)
				{
					continue;
				}
				mask[index].a *= left;
				changed = true;
				if (painted != null)
				{
					painted[index].a = Mathf.Min(painted[index].a, mask[index].a);
				}
			}
			if (changed)
			{
				map.m_paintMask.SetPixels(mask);
			}
		}
	}
}
