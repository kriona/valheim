using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Runs the area around each Viking ward a player reaches (see WardChain) the way the game runs the area around the
	/// player - its ground loaded, its objects loaded and run by that player's game, and sent to it by the server - until
	/// no player reaches the ward any more, when the game unloads it as it unloads what a player leaves behind
	/// </summary>
	/// <remarks>
	/// The game loads and runs the world around one point for each player, their reference position: the zones whose
	/// ground is loaded (ZoneSystem.CreateLocalZones), the objects made (ZNetScene.CreateDestroyObjects), which game runs
	/// each object (ZDOMan.ReleaseNearbyZDOS), what the server sends each player (ZDOMan.CreateSyncList and
	/// ZDOPeer.ZDOSectorInvalidated) and whether a point is in a player's area (ZNetScene.PointInsideActiveArea). The
	/// server finds every ward in the world (see Scan), works out the wards each player reaches every RefreshInterval
	/// seconds and sends each player theirs. While the game does one of those things for a player (see Enter), the areas
	/// around that player's wards count as theirs too. The area around a ward is the one around a player standing where
	/// it stands, at the world's simulation distance, and its zones are generated on the server like those around a
	/// player (ZoneSystem.CreateGhostZones). A village is run through the wards whole or not at all: the server finds
	/// every village too, and leaves out of a player's ward areas each village the areas would run only part of, even
	/// with the game's own area around the player (see WardVillages.PartlyRun) - none of its circle counts as in the
	/// areas, its objects aren't made or sent for them, and the zones wholly inside it aren't kept loaded for them. A
	/// city reaches past the area around any one ward, so its wards are reached together (see Scan), and while they are
	/// its whole circle counts as in the areas, with every zone it touches (see WardVillages.WholeCities)
	/// </remarks>
	internal static class WardSimulation
	{
		/// <summary>
		/// The farthest from a player a Viking ward can be for their game to run the area around it, in meters
		/// </summary>
		public const float MostReach = 600f;

		/// <summary>
		/// How often the server works out the wards each player reaches, and how often it looks through the world for
		/// every ward again, in seconds
		/// </summary>
		private const float RefreshInterval = 2f;
		private const float ScanInterval = 10f;

		/// <summary>
		/// The routed RPC the server sends a player the wards they reach with
		/// </summary>
		private const string AreasRpc = Plugin.PluginGuid + ".WardAreas";

		/// <summary>
		/// What a game runs for a player and when, while the game does something for that player - whether it does,
		/// whose session it is, the zone of their reference position, and whether it's making the objects around them
		/// in this game
		/// </summary>
		internal struct Scope
		{
			public bool On;
			public long Session;
			public Vector2s Zone;
			public bool Making;
		}

		/// <summary>
		/// The wards a player reaches, the zones around them, the cities run whole through them and the villages left out
		/// of their areas, each by its middle and radius
		/// </summary>
		private class WardArea
		{
			public List<Vector3> Centers = new List<Vector3>();
			public List<Vector2s> Zones = new List<Vector2s>();
			public List<KeyValuePair<Vector3, float>> Cities = new List<KeyValuePair<Vector3, float>>();
			public List<KeyValuePair<Vector3, float>> Excluded = new List<KeyValuePair<Vector3, float>>();
		}

		/// <summary>
		/// How far past a village's radius a ward's zone can be for the area around the ward to reach the village, in
		/// zones - past the farthest the game's area reaches from the middle of its zone, the corner of its square
		/// </summary>
		private const float VillageReachZones = 2.5f;

		/// <summary>
		/// How near two villages' middles are for them to be the same village in the log, in meters
		/// </summary>
		private const float SameVillage = 10f;

		/// <summary>
		/// The prefabs the server looks through the world for - the ward, then the villages' generators and the anchors
		/// of villages players started and of cities
		/// </summary>
		private static readonly string[] ScanPrefabs = { VikingWard.PrefabName, VillagePaths.GeneratorPrefab, VillageFounding.PrefabName, CityAnchor.PrefabName, CityAnchor.LayoutPrefabName };

		/// <summary>
		/// On the server, the wards each player reaches, by their session
		/// </summary>
		private static readonly Dictionary<long, WardArea> areas = new Dictionary<long, WardArea>();

		/// <summary>
		/// The wards this game's own player reaches
		/// </summary>
		private static WardArea local = new WardArea();

		/// <summary>
		/// On the server, where every ward in the world is, the generator or anchor of every village, the look through
		/// the world for them going on and the prefab of ScanPrefabs it's at, and when the next starts and when the
		/// wards each player reaches are next worked out, by Time.time
		/// </summary>
		private static readonly List<Vector3> wards = new List<Vector3>();
		private static readonly List<ZDOID> villages = new List<ZDOID>();

		/// <summary>
		/// On the server, each ward's group, by its index in wards - the same for a city's wards and the points the
		/// ground of a city not built yet loads around, so they're reached together (see WardChain.Reached), and -1 for a
		/// ward in none
		/// </summary>
		private static readonly List<int> wardGroups = new List<int>();

		/// <summary>
		/// On the server, each city's circle, the whole of its ground, by its group (see CityCircle)
		/// </summary>
		private static readonly List<KeyValuePair<Vector3, float>> cityCircles = new List<KeyValuePair<Vector3, float>>();
		private static readonly List<ZDO> scan = new List<ZDO>();
		private static bool scanning;
		private static int scanIndex;
		private static int scanPrefab;
		private static float nextScan;
		private static float nextRefresh;

		/// <summary>
		/// When the server last finished looking through the world for its wards, by Time.time, or -1 before it has
		/// </summary>
		private static float lastScan = -1f;

		/// <summary>
		/// The player the game is doing something for (see Enter)
		/// </summary>
		private static Scope current;

		/// <summary>
		/// Whether the game's own area check is being run, so its patch leaves it be
		/// </summary>
		private static bool measuring;

		/// <summary>
		/// The frame the server last generated zones around the wards in
		/// </summary>
		private static int ghostFrame = -1;

		/// <summary>
		/// Registers the RPC with a world's routed RPC, forgetting the last world's wards
		/// </summary>
		public static void Register()
		{
			Forget();
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.Register<ZPackage>(AreasRpc, OnAreas);
			}
		}

		/// <summary>
		/// Forgets every ward found and reached
		/// </summary>
		public static void Forget()
		{
			areas.Clear();
			local = new WardArea();
			wards.Clear();
			wardGroups.Clear();
			cityCircles.Clear();
			villages.Clear();
			scan.Clear();
			scanning = false;
			scanIndex = 0;
			scanPrefab = 0;
			nextScan = 0f;
			nextRefresh = 0f;
			lastScan = -1f;
			current = new Scope();
		}

		/// <summary>
		/// On the server, keeps looking through the world for its wards, and every RefreshInterval seconds works out the
		/// wards each player reaches and sends them those that changed - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZDOMan.instance == null || ZoneSystem.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			Scan();
			if (Time.time < nextRefresh)
			{
				return;
			}
			nextRefresh = Time.time + RefreshInterval;
			Refresh();
		}

		/// <summary>
		/// Looks through the world for its wards and villages a part at a time, every ScanInterval seconds, a prefab of
		/// ScanPrefabs after another, noting where the wards are and each village's generator or anchor once it's
		/// through, along with those loaded on the server, taking the points the ground of a city not built yet loads
		/// around as wards (see CityBuilder.LoadPoints), and putting each city's wards in its group with them
		/// </summary>
		private static void Scan()
		{
			if (!scanning)
			{
				if (Time.time < nextScan)
				{
					return;
				}
				scanning = true;
				scanIndex = 0;
				scanPrefab = 0;
				scan.Clear();
			}
			if (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(ScanPrefabs[scanPrefab], scan, ref scanIndex))
			{
				return;
			}
			scanIndex = 0;
			scanPrefab++;
			if (scanPrefab < ScanPrefabs.Length)
			{
				return;
			}
			wards.Clear();
			wardGroups.Clear();
			cityCircles.Clear();
			villages.Clear();
			int wardHash = VikingWard.PrefabName.GetStableHashCode();
			List<ZDO> cities = new List<ZDO>();
			foreach (ZDO zdo in scan)
			{
				int prefab = zdo.GetPrefab();
				if (CityAnchor.IsAnchor(prefab) || CityAnchor.IsLayout(prefab))
				{
					cities.Add(zdo);
				}
				if (CityAnchor.IsLayout(prefab))
				{
					continue;
				}
				if (prefab != wardHash)
				{
					AddVillage(zdo);
				}
				else
				{
					AddWard(zdo.GetPosition(), -1);
				}
			}
			// A city not built yet has no wards, so its ground loads around the points it's built from, all at once
			for (int i = 0; i < cities.Count; i++)
			{
				cityCircles.Add(CityCircle(cities[i]));
				foreach (Vector3 point in CityBuilder.LoadPoints(cities[i]))
				{
					AddWard(point, i);
				}
			}
			// A ward placed or village started after the look began was skipped if its part of the world was already
			// looked through
			foreach (Vector3 position in VikingWard.LoadedPositions())
			{
				AddWard(position, -1);
			}
			// A city's ground reaches past the area the game runs around a player, and past the area around any one of
			// its wards, so its wards are reached together, running all of it whenever a player reaches any of them
			for (int w = 0; w < wards.Count; w++)
			{
				if (wardGroups[w] < 0)
				{
					wardGroups[w] = WardVillages.GroupOf(wards[w], cityCircles);
				}
			}
			foreach (Village village in Village.Loaded())
			{
				AddVillage(village.Zdo);
			}
			scan.Clear();
			scanning = false;
			nextScan = Time.time + ScanInterval;
			lastScan = Time.time;
		}

		/// <summary>
		/// Gets a city's circle - its anchor, where its plaza stands, and CitySites.SiteReach around it, which takes in
		/// its walls, moat and farms
		/// </summary>
		/// <param name="zdo">The city's anchor, or a layout's</param>
		/// <returns>Its middle and radius</returns>
		private static KeyValuePair<Vector3, float> CityCircle(ZDO zdo)
		{
			return(new KeyValuePair<Vector3, float>(zdo.GetPosition(), CitySites.SiteReach));
		}

		/// <summary>
		/// Notes a ward where none is noted yet, or puts the one there in a group when it's in none
		/// </summary>
		/// <param name="position">Where the ward is</param>
		/// <param name="group">Its group, or -1 for none</param>
		private static void AddWard(Vector3 position, int group)
		{
			int index = wards.IndexOf(position);
			if (index < 0)
			{
				wards.Add(position);
				wardGroups.Add(group);
			}
			else if (wardGroups[index] < 0)
			{
				wardGroups[index] = group;
			}
		}

		/// <summary>
		/// Notes a village's generator or anchor, once
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		private static void AddVillage(ZDO zdo)
		{
			if (zdo != null && !villages.Contains(zdo.m_uid))
			{
				villages.Add(zdo.m_uid);
			}
		}

		/// <summary>
		/// Reads every village's middle and radius from the generators and anchors found, as noted on them (see
		/// VillageSimulation.Remember) - leaving out those gone and those no game has noted yet
		/// </summary>
		/// <returns>Each village's middle and radius</returns>
		private static List<KeyValuePair<Vector3, float>> VillageCircles()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>>();
			foreach (ZDOID id in villages)
			{
				ZDO zdo = ZDOMan.instance.GetZDO(id);
				float radius = ((zdo != null) ? zdo.GetFloat(VillageSimulation.RadiusKey, 0f) : 0f);
				if (radius > 0f)
				{
					circles.Add(new KeyValuePair<Vector3, float>(zdo.GetVec3(VillageSimulation.MiddleKey, zdo.GetPosition()), radius));
				}
			}
			return(circles);
		}

		/// <summary>
		/// Works out the wards each player reaches - the host's own and every player connected - forgetting those who
		/// left, and sends each player theirs when they changed
		/// </summary>
		private static void Refresh()
		{
			HashSet<long> seen = new HashSet<long>();
			List<KeyValuePair<Vector3, float>> circles = VillageCircles();
			if (!ZNet.instance.IsDedicated())
			{
				long self = ZDOMan.GetSessionID();
				seen.Add(self);
				WardArea area = Reached(ZNet.instance.GetReferencePosition(), self, circles);
				areas[self] = area;
				SetLocal(area);
			}
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (!peer.IsReady())
				{
					continue;
				}
				seen.Add(peer.m_uid);
				WardArea area = Reached(peer.GetRefPos(), peer.m_uid, circles);
				bool changed = (!areas.TryGetValue(peer.m_uid, out WardArea last) || !WardChain.Same(last.Centers, area.Centers) || !WardVillages.Same(last.Cities, area.Cities) || !WardVillages.Same(last.Excluded, area.Excluded));
				areas[peer.m_uid] = area;
				if (changed)
				{
					Send(peer.m_uid, area);
				}
			}
			foreach (long session in new List<long>(areas.Keys))
			{
				if (!seen.Contains(session))
				{
					areas.Remove(session);
				}
			}
		}

		/// <summary>
		/// Works out the wards a player reaches (see WardChain.Reached), each within the game's own area around the
		/// player or a ward already reached, with all the wards of a city and the points a city not built yet loads
		/// around once one of them is, the cities they run whole (see WardVillages.WholeCities), and the villages their
		/// areas would run only part of, even with those cities, the game's own area around the player and the village
		/// the player is in (see VillageSimulation.Covers)
		/// </summary>
		/// <param name="reference">The player's reference position</param>
		/// <param name="session">The player's session</param>
		/// <param name="circles">Every village's middle and radius</param>
		/// <returns>The wards, the zones around them, the cities run whole and the villages left out</returns>
		private static WardArea Reached(Vector3 reference, long session, List<KeyValuePair<Vector3, float>> circles)
		{
			HashSet<int> groupsReached = new HashSet<int>();
			List<Vector3> centers = WardChain.Reached(reference, wards, MostReach, (Vector3 from, Vector3 point) => InGameArea(ZoneSystem.GetZone(from), point), wardGroups, groupsReached);
			List<KeyValuePair<Vector3, float>> cities = WardVillages.WholeCities(groupsReached, cityCircles, circles);
			List<KeyValuePair<Vector3, float>> excluded = new List<KeyValuePair<Vector3, float>>();
			if (centers.Count > 0)
			{
				Vector2s zone = ZoneSystem.GetZone(reference);
				List<KeyValuePair<Vector3, float>> near = circles.FindAll((KeyValuePair<Vector3, float> circle) => NearAny(centers, circle));
				excluded = WardVillages.PartlyRun(near, (Vector3 point) => InAnyArea(centers, point) || WardVillages.InAny(cities, point), (Vector3 point) => InGameArea(zone, point) || VillageSimulation.Covers(point, reference, session));
			}
			return(AreaAround(centers, cities, excluded));
		}

		/// <summary>
		/// Checks whether a village is near enough to any of the wards for the area around it to reach the village
		/// </summary>
		/// <param name="centers">Where the wards are</param>
		/// <param name="circle">The village's middle and radius</param>
		/// <returns>True when it is</returns>
		private static bool NearAny(List<Vector3> centers, KeyValuePair<Vector3, float> circle)
		{
			float reach = circle.Value + VillageReachZones * ZoneSystem.instance.m_zoneSize;
			foreach (Vector3 center in centers)
			{
				if (Utils.DistanceXZ(ZoneSystem.GetZonePos(ZoneSystem.GetZone(center)), circle.Key) <= reach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is in the game's own area around any of the wards
		/// </summary>
		/// <param name="centers">Where the wards are</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool InAnyArea(List<Vector3> centers, Vector3 point)
		{
			foreach (Vector3 center in centers)
			{
				if (InGameArea(ZoneSystem.GetZone(center), point))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Notes the wards around a list of their positions, with the zones around them - the zones loaded around a
		/// player standing at each, by the world's simulation distance, and every zone the circle of a city run whole
		/// touches, leaving out those wholly inside a village left out of their areas
		/// </summary>
		/// <param name="centers">Where the wards are</param>
		/// <param name="cities">The cities run whole through them, each by its middle and radius</param>
		/// <param name="excluded">The villages left out of their areas, each by its middle and radius</param>
		/// <returns>The wards, their zones, the cities run whole and the villages left out</returns>
		private static WardArea AreaAround(List<Vector3> centers, List<KeyValuePair<Vector3, float>> cities, List<KeyValuePair<Vector3, float>> excluded)
		{
			WardArea area = new WardArea { Centers = centers, Cities = cities, Excluded = excluded };
			SimulationDistance distance = ZNet.instance.GetSyncedSimulationDistance();
			int near = distance.NearSimulationDistance;
			float zoneSize = ZoneSystem.instance.m_zoneSize;
			HashSet<Vector2s> zones = new HashSet<Vector2s>();
			foreach (Vector3 center in centers)
			{
				Vector2s middle = ZoneSystem.GetZone(center);
				for (int y = -near; y <= near; y++)
				{
					for (int x = -near; x <= near; x++)
					{
						Vector2s zone = new Vector2s(middle.x + x, middle.y + y);
						if ((distance.IsClassic || ZoneSystem.instance.ZonesWithinRadius(middle, zone, near)) && zones.Add(zone) && !WardVillages.ZoneWithin(excluded, ZoneSystem.GetZonePos(zone), zoneSize))
						{
							area.Zones.Add(zone);
						}
					}
				}
			}
			foreach (KeyValuePair<Vector3, float> city in cities)
			{
				foreach (Vector2s zone in VillageRespawn.ZonesTouching(city.Key, city.Value, zoneSize))
				{
					if (zones.Add(zone) && !WardVillages.ZoneWithin(excluded, ZoneSystem.GetZonePos(zone), zoneSize))
					{
						area.Zones.Add(zone);
					}
				}
			}
			return(area);
		}

		/// <summary>
		/// Takes up the wards this game's own player reaches, writing to the log when how many changes, and each
		/// village left out of their areas and taken back in
		/// </summary>
		/// <param name="area">The wards</param>
		private static void SetLocal(WardArea area)
		{
			if (area.Centers.Count != local.Centers.Count)
			{
				Plugin.Log.LogInfo("Wards: this game runs the area around " + area.Centers.Count + " Viking wards" + ((area.Centers.Count > 0) ? ", in " + area.Zones.Count + " zones" : ""));
			}
			foreach (KeyValuePair<Vector3, float> circle in area.Excluded)
			{
				if (!HasVillage(local.Excluded, circle.Key))
				{
					Plugin.Log.LogInfo("Wards: the wards this game reaches would run only part of the village around " + circle.Key.ToString("F0") + ", " + circle.Value.ToString("F0") + "m from its middle to its edge, so they leave all of it out");
				}
			}
			foreach (KeyValuePair<Vector3, float> circle in local.Excluded)
			{
				if (!HasVillage(area.Excluded, circle.Key))
				{
					Plugin.Log.LogInfo("Wards: the wards this game reaches no longer leave out the village around " + circle.Key.ToString("F0") + " - they run all of it or none");
				}
			}
			local = area;
		}

		/// <summary>
		/// Checks whether a list of villages has one with its middle near a point, as a village's middle moves a little
		/// as it grows
		/// </summary>
		/// <param name="circles">Each village's middle and radius</param>
		/// <param name="middle">The point</param>
		/// <returns>True when it has</returns>
		private static bool HasVillage(List<KeyValuePair<Vector3, float>> circles, Vector3 middle)
		{
			return(circles.Exists((KeyValuePair<Vector3, float> circle) => Utils.DistanceXZ(circle.Key, middle) < SameVillage));
		}

		/// <summary>
		/// Sends a player the wards they reach, the villages left out of their areas and the cities run whole through them
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="area">The wards</param>
		private static void Send(long session, WardArea area)
		{
			ZPackage package = new ZPackage();
			package.Write(area.Centers.Count);
			foreach (Vector3 center in area.Centers)
			{
				package.Write(center);
			}
			WriteCircles(package, area.Excluded);
			WriteCircles(package, area.Cities);
			ZRoutedRpc.instance.InvokeRoutedRPC(session, AreasRpc, package);
		}

		/// <summary>
		/// Writes a list of circles to a package - how many, then each one's middle and radius
		/// </summary>
		/// <param name="package">The package</param>
		/// <param name="circles">Each circle's middle and radius</param>
		private static void WriteCircles(ZPackage package, List<KeyValuePair<Vector3, float>> circles)
		{
			package.Write(circles.Count);
			foreach (KeyValuePair<Vector3, float> circle in circles)
			{
				package.Write(circle.Key);
				package.Write(circle.Value);
			}
		}

		/// <summary>
		/// Reads a list of circles from a package, as WriteCircles writes them
		/// </summary>
		/// <param name="package">The package</param>
		/// <returns>Each circle's middle and radius</returns>
		private static List<KeyValuePair<Vector3, float>> ReadCircles(ZPackage package)
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>>();
			int count = package.ReadInt();
			for (int i = 0; i < count; i++)
			{
				Vector3 middle = package.ReadVector3();
				circles.Add(new KeyValuePair<Vector3, float>(middle, package.ReadSingle()));
			}
			return(circles);
		}

		/// <summary>
		/// Takes up the wards the server says this game's player reaches, the villages left out of their areas and the
		/// cities run whole through them - on a client, since the host works out its own
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="package">How many wards and where each is, then how many villages are left out and each one's
		/// middle and radius, then the same for the cities run whole</param>
		private static void OnAreas(long sender, ZPackage package)
		{
			if (ZNet.instance == null || ZoneSystem.instance == null || ZNet.instance.IsServer())
			{
				return;
			}
			List<Vector3> centers = new List<Vector3>();
			int count = package.ReadInt();
			for (int i = 0; i < count; i++)
			{
				centers.Add(package.ReadVector3());
			}
			List<KeyValuePair<Vector3, float>> excluded = ReadCircles(package);
			List<KeyValuePair<Vector3, float>> cities = ReadCircles(package);
			SetLocal(AreaAround(centers, cities, excluded));
		}

		/// <summary>
		/// Notes that the game is doing something for a player, so the areas around the wards they reach count as theirs
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="reference">Their reference position</param>
		/// <param name="making">Whether it's making the objects around them in this game</param>
		/// <returns>What it was doing before, to go back to (see Leave)</returns>
		public static Scope Enter(long session, Vector3 reference, bool making = false)
		{
			Scope before = current;
			current = new Scope { On = true, Session = session, Zone = ZoneSystem.GetZone(reference), Making = making };
			return(before);
		}

		/// <summary>
		/// Notes that the game is done doing something for a player
		/// </summary>
		/// <param name="before">What it was doing before (see Enter)</param>
		public static void Leave(Scope before)
		{
			current = before;
		}

		/// <summary>
		/// Gets the wards a player reaches - this game's own player's, or on the server any player's
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>The wards, or null when none are known</returns>
		private static WardArea AreaOf(long session)
		{
			if (session == ZDOMan.GetSessionID())
			{
				return(local);
			}
			return(areas.TryGetValue(session, out WardArea area) ? area : null);
		}

		/// <summary>
		/// Gets where the wards this game's own player reaches are, in the order they're reached
		/// </summary>
		/// <returns>A copy of their positions</returns>
		public static List<Vector3> LocalCenters()
		{
			return(new List<Vector3>(local.Centers));
		}

		/// <summary>
		/// Counts the zones around the wards this game's own player reaches, each counted once where their areas overlap
		/// </summary>
		/// <returns>How many</returns>
		public static int LocalZoneCount()
		{
			return(local.Zones.Count);
		}

		/// <summary>
		/// Gets the villages left out of the areas around the wards this game's own player reaches, since the wards
		/// would run only part of each
		/// </summary>
		/// <returns>A copy of each one's middle and radius</returns>
		public static List<KeyValuePair<Vector3, float>> LocalExcluded()
		{
			return(new List<KeyValuePair<Vector3, float>>(local.Excluded));
		}

		/// <summary>
		/// Gets the zones around one ward - those loaded around a player standing where it stands, leaving out those
		/// wholly inside a village left out of the areas of the wards this game's own player reaches
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <returns>The zones</returns>
		public static List<Vector2s> ZonesAround(Vector3 center)
		{
			return(AreaAround(new List<Vector3> { center }, new List<KeyValuePair<Vector3, float>>(), local.Excluded).Zones);
		}

		/// <summary>
		/// Checks whether a point is in the area around one ward - the area around a player standing where it stands,
		/// leaving out the villages left out of the areas of the wards this game's own player reaches
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InAreaOf(Vector3 center, Vector3 point)
		{
			return(!WardVillages.InAny(local.Excluded, point) && InGameArea(ZoneSystem.GetZone(center), point));
		}

		/// <summary>
		/// On the server, counts the wards it found in the world the last time it looked through it
		/// </summary>
		/// <returns>How many</returns>
		public static int KnownCount()
		{
			return(wards.Count);
		}

		/// <summary>
		/// On the server, counts the villages it found in the world the last time it looked through it, by their
		/// generators and anchors
		/// </summary>
		/// <returns>How many</returns>
		public static int KnownVillageCount()
		{
			return(villages.Count);
		}

		/// <summary>
		/// On the server, gets how long ago it last finished looking through the world for its wards
		/// </summary>
		/// <returns>The seconds, or -1 when it hasn't yet</returns>
		public static float ScanAge()
		{
			return((lastScan < 0f) ? -1f : Time.time - lastScan);
		}

		/// <summary>
		/// On the server, notes a ward as it loads there, so a ward just placed is reached without waiting for the next
		/// look through the world - in the group of the city it stands in - and has the wards each player reaches worked
		/// out again at once
		/// </summary>
		/// <param name="position">Where the ward is</param>
		public static void Noted(Vector3 position)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || wards.Contains(position))
			{
				return;
			}
			AddWard(position, WardVillages.GroupOf(position, cityCircles));
			nextRefresh = 0f;
		}

		/// <summary>
		/// On the server, counts the wards a player reaches
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>How many, or -1 when the server hasn't worked them out yet</returns>
		public static int ReachedCount(long session)
		{
			return(areas.TryGetValue(session, out WardArea area) ? area.Centers.Count : -1);
		}

		/// <summary>
		/// Checks whether a point is in the area around any of the wards a player reaches or in a city run whole through
		/// them, and not in a village left out of their areas
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InWardArea(long session, Vector3 point)
		{
			WardArea area = AreaOf(session);
			if (area == null || WardVillages.InAny(area.Excluded, point))
			{
				return(false);
			}
			return(WardVillages.InAny(area.Cities, point) || InAnyArea(area.Centers, point));
		}

		/// <summary>
		/// Checks whether a point is in a player's area through the wards they reach, where the game found it outside the
		/// area around a zone - the player the game is doing something for when it's around their zone, or else this
		/// game's own player when it's around theirs
		/// </summary>
		/// <param name="zone">The zone the area is around</param>
		/// <param name="point">The point</param>
		/// <returns>True when it counts as in the area</returns>
		public static bool ExtendsArea(Vector2s zone, Vector3 point)
		{
			if (measuring || ZNet.instance == null)
			{
				return(false);
			}
			if (current.On && zone == current.Zone)
			{
				return(InWardArea(current.Session, point));
			}
			if (zone == ZoneSystem.GetZone(ZNet.instance.GetReferencePosition()))
			{
				return(InWardArea(ZDOMan.GetSessionID(), point));
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is in the game's own area around a zone, leaving the wards out
		/// </summary>
		/// <param name="zone">The zone</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool InGameArea(Vector2s zone, Vector3 point)
		{
			bool was = measuring;
			measuring = true;
			try
			{
				return(ZNetScene.PointInsideActiveArea(zone, point));
			}
			finally
			{
				measuring = was;
			}
		}

		/// <summary>
		/// Adds the objects in the zones around the wards a player reaches to those the game found around them, while it
		/// does something for them - every object in a zone it didn't look in, and those it left out of a zone it only
		/// took its distant objects from - leaving out those in a village left out of the wards' areas, and while it's
		/// making them in this game, those not made yet in a zone whose ground hasn't loaded
		/// </summary>
		/// <remarks>
		/// The game makes the objects around the player only once all the ground there has loaded
		/// (ZoneSystem.IsActiveAreaLoaded), but the zones around the wards load one at a time. An object made before its
		/// zone's ground breaks - a terrain compiler finds no heightmap and throws, and what stands or walks there falls
		/// through. Those already made stay in the list, since the game destroys an object it no longer finds
		/// (ZNetScene.RemoveObjects)
		/// </remarks>
		/// <param name="man">The game's objects</param>
		/// <param name="sector">The zone the game looked around</param>
		/// <param name="distance">How far around it the game looked</param>
		/// <param name="objects">The objects it found, added to</param>
		public static void AddWardObjects(ZDOMan man, Vector2s sector, SimulationDistance distance, List<ZDO> objects)
		{
			if (!current.On || sector != current.Zone)
			{
				return;
			}
			WardArea area = AreaOf(current.Session);
			if (area == null || area.Zones.Count == 0)
			{
				return;
			}
			int start = objects.Count;
			HashSet<ZoneSystem.SectorIndex> added = new HashSet<ZoneSystem.SectorIndex>();
			foreach (Vector2s zone in area.Zones)
			{
				if (NearZone(sector, zone, distance))
				{
					continue;
				}
				ZoneSystem.SectorIndex index = ZoneSystem.SectorToIndex(zone);
				if (!man.m_visitedSectorIndices.Contains(index))
				{
					man.FindObjects(zone, objects, man.m_visitedSectorIndices);
					added.Add(index);
					continue;
				}
				if (!added.Add(index))
				{
					continue;
				}
				List<ZDO> inZone = man.m_objectsBySector[index.Sector];
				if (inZone != null)
				{
					foreach (ZDO zdo in inZone)
					{
						if (!zdo.Distant)
						{
							objects.Add(zdo);
						}
					}
				}
				if (man.m_portalObjects.TryGetValue(index, out List<ZDO> portals))
				{
					objects.AddRange(portals);
				}
			}
			if (area.Excluded.Count == 0 && !current.Making)
			{
				return;
			}
			int kept = start;
			for (int i = start; i < objects.Count; i++)
			{
				ZDO zdo = objects[i];
				if (WardVillages.InAny(area.Excluded, zdo.GetPosition()))
				{
					continue;
				}
				if (current.Making && !zdo.Created && !ZoneSystem.instance.m_zones.ContainsKey(zdo.GetSector()))
				{
					continue;
				}
				objects[kept] = zdo;
				kept++;
			}
			objects.RemoveRange(kept, objects.Count - kept);
		}

		/// <summary>
		/// Checks whether a zone is among those the game takes every object from around another, the way
		/// ZDOMan.FindSectorObjects picks them
		/// </summary>
		/// <param name="center">The zone looked around</param>
		/// <param name="zone">The zone</param>
		/// <param name="distance">How far around it the game looks</param>
		/// <returns>True when it is</returns>
		private static bool NearZone(Vector2s center, Vector2s zone, SimulationDistance distance)
		{
			int near = distance.NearSimulationDistance;
			if (!VillageSimulation.ZonesWithin(center, zone, near))
			{
				return(false);
			}
			return(distance.IsClassic || ZoneSystem.instance.ZonesWithinRadius(center, zone, near));
		}

		/// <summary>
		/// Keeps the zones around the wards this game's player reaches loaded, and loads one of them that isn't when the
		/// game loaded none around the player this time, as the game loads a zone at a time
		/// </summary>
		/// <param name="system">The game's zones</param>
		/// <param name="loaded">Whether a zone was loaded this time, set when one is loaded here</param>
		public static void KeepZonesLoaded(ZoneSystem system, ref bool loaded)
		{
			foreach (Vector2s zone in local.Zones)
			{
				if (system.m_zones.TryGetValue(zone, out ZoneSystem.ZoneData data))
				{
					data.m_ttl = 0f;
				}
				else if (!loaded && system.PokeLocalZone(zone))
				{
					loaded = true;
				}
			}
		}

		/// <summary>
		/// On the server, generates the zones around the wards every player reaches, as the game generates those around
		/// each player, once a frame - when it generated none around the player this time
		/// </summary>
		/// <param name="system">The game's zones</param>
		/// <param name="generated">Whether a zone was generated this time, set when one is generated here</param>
		public static void GenerateZones(ZoneSystem system, ref bool generated)
		{
			if (generated || ghostFrame == Time.frameCount)
			{
				return;
			}
			ghostFrame = Time.frameCount;
			foreach (WardArea area in areas.Values)
			{
				foreach (Vector3 center in area.Centers)
				{
					if (system.CreateGhostZones(center))
					{
						generated = true;
						return;
					}
				}
			}
		}
	}
}
