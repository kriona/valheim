using System.Collections.Generic;
using Kriona.Areas;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Runs the area around each Viking ward a player reaches (see AreaChain) the way the game runs the area around the
	/// player - its ground loaded, its objects loaded and run by that player's game, and sent to it by the server -
	/// until no player reaches the ward any more, when the game unloads it as it unloads what a player leaves behind
	/// </summary>
	/// <remarks>
	/// The running is AreaRunner's, shared with Loadstone. The server finds every ward in the world (see Scan), works
	/// out the wards each player reaches every RefreshInterval seconds and hands each player's to AreaRunner, which
	/// sends each player theirs. The area around a ward is the one around a player standing where it stands, at the
	/// world's simulation distance. A village is run through the wards whole or not at all: the server finds every
	/// village too, and leaves out of a player's ward areas each village the areas would run only part of, even with
	/// the game's own area around the player (see WardVillages.PartlyRun) - none of its circle counts as in the areas,
	/// its objects aren't made or sent for them, and the zones wholly inside it aren't kept loaded for them. A city
	/// reaches past the area around any one ward, so its wards are reached together (see Scan), and while they are its
	/// whole circle counts as in the areas, with every zone it touches (see WardVillages.WholeCities). A city is never
	/// run only in part: its wards are reached as soon as the area around the player or any ward they reach comes
	/// within a zone of its circle, before any of it is in the game's own area (see Reached)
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
		/// How far past a village's radius a ward's zone can be for the area around the ward to reach the village, in
		/// zones - past the farthest the game's area reaches from the middle of its zone, the corner of its square
		/// </summary>
		private const float VillageReachZones = 2.5f;

		/// <summary>
		/// How near two villages' middles are for them to be the same village in the log, in meters
		/// </summary>
		private const float SameVillage = 10f;

		/// <summary>
		/// The prefabs the server looks through the world for - the wards, then the villages' generators and the anchors
		/// of villages players started and of cities
		/// </summary>
		private static readonly string[] ScanPrefabs = { VikingWard.PrefabName, VikingWard.DvergrPrefabName, VillagePaths.GeneratorPrefab, VillageFounding.PrefabName, CityAnchor.PrefabName, CityAnchor.LayoutPrefabName };

		/// <summary>
		/// On the server, where every ward in the world is, the generator or anchor of every village, the look through
		/// the world for them going on and the prefab of ScanPrefabs it's at, and when the next starts and when the
		/// wards each player reaches are next worked out, by Time.time
		/// </summary>
		private static readonly List<Vector3> wards = new List<Vector3>();
		private static readonly List<ZDOID> villages = new List<ZDOID>();

		/// <summary>
		/// On the server, each ward's group, by its index in wards - the same for a city's wards and the points the
		/// ground of a city not built yet loads around, so they're reached together (see AreaChain.Reached), and -1 for a
		/// ward in none
		/// </summary>
		private static readonly List<int> wardGroups = new List<int>();

		/// <summary>
		/// On the server, each city's circle, the whole of its ground, by its group (see CityCircle)
		/// </summary>
		private static readonly List<KeyValuePair<Vector3, float>> cityCircles = new List<KeyValuePair<Vector3, float>>();

		/// <summary>
		/// On the server, each city's anchor by its group, ZDOID.None for a layout's, which is never a village
		/// </summary>
		private static readonly List<ZDOID> cityAnchors = new List<ZDOID>();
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
		/// Registers the RPC with a world's routed RPC, forgetting the last world's wards, and logs the wards this game's
		/// player reaches as they change
		/// </summary>
		public static void Register()
		{
			Forget();
			AreaRunner.LocalChanged = LogLocal;
			AreaRunner.Register(AreasRpc);
		}

		/// <summary>
		/// Forgets every ward found and reached
		/// </summary>
		public static void Forget()
		{
			AreaRunner.Forget();
			VillageAhead.Forget();
			CityCatchUp.Forget();
			wards.Clear();
			wardGroups.Clear();
			cityCircles.Clear();
			cityAnchors.Clear();
			villages.Clear();
			scan.Clear();
			scanning = false;
			scanIndex = 0;
			scanPrefab = 0;
			nextScan = 0f;
			nextRefresh = 0f;
			lastScan = -1f;
		}

		/// <summary>
		/// On the server, keeps looking through the world for its wards, and every RefreshInterval seconds works out the
		/// wards each player reaches - call it from the plugin's Update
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
			cityAnchors.Clear();
			villages.Clear();
			int wardHash = VikingWard.PrefabName.GetStableHashCode();
			int dvergrWardHash = VikingWard.DvergrPrefabName.GetStableHashCode();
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
				if (prefab != wardHash && prefab != dvergrWardHash)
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
				cityAnchors.Add(CityAnchor.IsAnchor(cities[i].GetPrefab()) ? cities[i].m_uid : ZDOID.None);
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
		/// Gets a city's circle - its anchor, where its plaza stands, and its size's Site around it, which takes in its
		/// walls, moat and farms
		/// </summary>
		/// <param name="zdo">The city's anchor, or a layout's</param>
		/// <returns>Its middle and radius</returns>
		private static KeyValuePair<Vector3, float> CityCircle(ZDO zdo)
		{
			return(new KeyValuePair<Vector3, float>(zdo.GetPosition(), CitySize.Of(zdo).Site));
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
		/// Works out the wards each player reaches - the host's own and every player connected - and hands them to
		/// AreaRunner, forgetting those who left. The cities no player reaches any more and those reached again are
		/// handed to CityCatchUp first, so a city is caught up before any of its objects are sent to a player who reaches
		/// it
		/// </summary>
		private static void Refresh()
		{
			HashSet<long> seen = new HashSet<long>();
			HashSet<int> groups = new HashSet<int>();
			List<KeyValuePair<long, AreaRunner.Area>> areas = new List<KeyValuePair<long, AreaRunner.Area>>();
			List<KeyValuePair<Vector3, float>> circles = VillageCircles();
			if (!ZNet.instance.IsDedicated())
			{
				long self = ZDOMan.GetSessionID();
				seen.Add(self);
				areas.Add(new KeyValuePair<long, AreaRunner.Area>(self, Reached(ZNet.instance.GetReferencePosition(), self, circles, groups)));
			}
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (!peer.IsReady())
				{
					continue;
				}
				seen.Add(peer.m_uid);
				areas.Add(new KeyValuePair<long, AreaRunner.Area>(peer.m_uid, Reached(peer.GetRefPos(), peer.m_uid, circles, groups)));
			}
			CityCatchUp.Update(AnchorsOf(groups));
			foreach (KeyValuePair<long, AreaRunner.Area> area in areas)
			{
				AreaRunner.Set(area.Key, area.Value);
			}
			AreaRunner.Keep(seen);
			VillageAhead.Keep(seen);
		}

		/// <summary>
		/// Gets the anchors of the cities in some groups, leaving out layouts
		/// </summary>
		/// <param name="groups">The groups - each city's index in cityCircles</param>
		/// <returns>The anchors</returns>
		private static HashSet<ZDOID> AnchorsOf(HashSet<int> groups)
		{
			HashSet<ZDOID> anchors = new HashSet<ZDOID>();
			foreach (int group in groups)
			{
				if (group >= 0 && group < cityAnchors.Count && cityAnchors[group] != ZDOID.None)
				{
					anchors.Add(cityAnchors[group]);
				}
			}
			return(anchors);
		}

		/// <summary>
		/// On the server, lists the anchors of the world's cities as of the last look through the world, leaving out
		/// layouts and those gone since - none until the first look is through (see ScanAge), and one saved since the last
		/// look began only once the next is through. CitySites.All finds every one at once, by going through every object
		/// in the world
		/// </summary>
		/// <returns>Their ZDOs</returns>
		internal static List<ZDO> CityAnchors()
		{
			List<ZDO> anchors = new List<ZDO>();
			foreach (ZDOID id in cityAnchors)
			{
				ZDO zdo = ZDOMan.instance.GetZDO(id);
				if (zdo != null)
				{
					anchors.Add(zdo);
				}
			}
			return(anchors);
		}

		/// <summary>
		/// Works out the wards a player reaches (see AreaChain.Reached), each within the game's own area around the
		/// player or a ward already reached, with all the wards of a city and the points a city not built yet loads
		/// around once one of them is, or once the game's area around the player or a ward reached comes within a zone of
		/// the city's circle (see WardVillages.NearCities) - so a city is never run only in part - the cities they run
		/// whole (see WardVillages.WholeCities), the city being built in the background in their game, if any, wherever it
		/// is (see CitySetupQueue.RunningFor), the village a portal waits on being set up in their game, if any (see
		/// PortalVillageQueue.RunningFor), the village the player is coming near being set up before they get there, if any
		/// (see VillageAhead.RunningFor), and the villages their areas would run only part of, even with those
		/// cities, the game's own area around the player and the village the player is in (see VillageSimulation.Covers)
		/// </summary>
		/// <param name="reference">The player's reference position</param>
		/// <param name="session">The player's session</param>
		/// <param name="circles">Every village's middle and radius</param>
		/// <param name="reachedGroups">Added to with the groups of the cities run whole</param>
		/// <returns>The wards, the zones around them, the cities run whole and the villages left out</returns>
		private static AreaRunner.Area Reached(Vector3 reference, long session, List<KeyValuePair<Vector3, float>> circles, HashSet<int> reachedGroups)
		{
			Vector2s zone = ZoneSystem.GetZone(reference);
			HashSet<int> groupsReached = new HashSet<int>();
			// A city being built in the background runs whole in this player's game until it's built, wherever they are
			HashSet<int> nearCities = CityGroups(CitySetupQueue.RunningFor(session));
			List<Vector3> centers = AreaChain.Reached(reference, wards, MostReach, (Vector3 from, Vector3 point) => AreaRunner.InGameArea(ZoneSystem.GetZone(from), point), wardGroups, groupsReached, ((nearCities.Count > 0) ? nearCities : null));
			// A city is run whole as soon as any of the areas comes within a zone of its circle, which reaches its wards
			// and so may bring more areas near another
			List<KeyValuePair<Vector3, float>> allCities = WardVillages.WholeCities(AllGroups(), cityCircles, circles);
			float zoneSize = ZoneSystem.instance.m_zoneSize;
			float reach = MostReach + (ZNet.instance.GetSyncedSimulationDistance().NearSimulationDistance + 1) * zoneSize * 1.5f;
			while (true)
			{
				List<Vector3> sources = centers;
				bool more = false;
				foreach (int city in WardVillages.NearCities(allCities, zoneSize, zoneSize, reference, reach, (Vector3 point) => AreaRunner.InGameArea(zone, point) || AreaRunner.InAnyArea(sources, point)))
				{
					if (!groupsReached.Contains(city) && nearCities.Add(city))
					{
						more = true;
					}
				}
				if (!more)
				{
					break;
				}
				groupsReached.Clear();
				centers = AreaChain.Reached(reference, wards, MostReach, (Vector3 from, Vector3 point) => AreaRunner.InGameArea(ZoneSystem.GetZone(from), point), wardGroups, groupsReached, nearCities);
			}
			// A village a portal waits on runs in this player's game until it's set up and has its crafting stations, as if
			// they stood at its farm
			List<Vector3> setups = PortalVillageQueue.RunningFor(session);
			// So does the village the player is coming near, until it's set up
			setups.AddRange(VillageAhead.RunningFor(session, reference));
			// And a city's farm in the Meadows for as long as the city does - a player at the farm doesn't run the city
			foreach (ZDOID id in AnchorsOf(groupsReached))
			{
				Vector3 farm = CityOutpost.SiteOf(ZDOMan.instance.GetZDO(id));
				if (farm != Vector3.zero)
				{
					setups.Add(farm);
				}
			}
			if (setups.Count > 0)
			{
				centers = new List<Vector3>(centers);
				centers.AddRange(setups);
			}
			List<KeyValuePair<Vector3, float>> cities = WardVillages.WholeCities(groupsReached, cityCircles, circles);
			reachedGroups.UnionWith(groupsReached);
			List<KeyValuePair<Vector3, float>> excluded = new List<KeyValuePair<Vector3, float>>();
			if (centers.Count > 0)
			{
				List<KeyValuePair<Vector3, float>> near = circles.FindAll((KeyValuePair<Vector3, float> circle) => NearAny(centers, circle));
				excluded = WardVillages.PartlyRun(near, (Vector3 point) => AreaRunner.InAnyArea(centers, point) || AreaCircles.InAny(cities, point), (Vector3 point) => AreaRunner.InGameArea(zone, point) || VillageSimulation.Covers(point, reference, session));
			}
			return(AreaRunner.Build(centers, cities, excluded));
		}

		/// <summary>
		/// Gets the groups of the cities whose anchors stand at some places - each city's index in cityCircles
		/// </summary>
		/// <param name="anchors">Where the cities' anchors stand</param>
		/// <returns>The groups, leaving out any city not found yet</returns>
		private static HashSet<int> CityGroups(List<Vector3> anchors)
		{
			HashSet<int> groups = new HashSet<int>();
			for (int i = 0; i < cityCircles.Count; i++)
			{
				if (anchors.Exists((Vector3 anchor) => Utils.DistanceXZ(anchor, cityCircles[i].Key) <= 1f))
				{
					groups.Add(i);
				}
			}
			return(groups);
		}

		/// <summary>
		/// Gets every city's group - each city's index in cityCircles
		/// </summary>
		/// <returns>The groups</returns>
		private static HashSet<int> AllGroups()
		{
			HashSet<int> groups = new HashSet<int>();
			for (int i = 0; i < cityCircles.Count; i++)
			{
				groups.Add(i);
			}
			return(groups);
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
		/// Writes to the log when how many wards this game's own player reaches changes, and each village left out of
		/// their areas and taken back in (see AreaRunner.LocalChanged)
		/// </summary>
		/// <param name="before">The wards it reached</param>
		/// <param name="area">The wards it reaches</param>
		private static void LogLocal(AreaRunner.Area before, AreaRunner.Area area)
		{
			if (area.Centers.Count != before.Centers.Count)
			{
				Plugin.Log.LogInfo("Wards: this game runs the area around " + area.Centers.Count + " Viking wards" + ((area.Centers.Count > 0) ? ", in " + area.Zones.Count + " zones" : ""));
			}
			foreach (KeyValuePair<Vector3, float> circle in area.Excluded)
			{
				if (!HasVillage(before.Excluded, circle.Key))
				{
					Plugin.Log.LogInfo("Wards: the wards this game reaches would run only part of the village around " + Coords.Of(circle.Key) + ", " + circle.Value.ToString("F0") + "m from its middle to its edge, so they leave all of it out");
				}
			}
			foreach (KeyValuePair<Vector3, float> circle in before.Excluded)
			{
				if (!HasVillage(area.Excluded, circle.Key))
				{
					Plugin.Log.LogInfo("Wards: the wards this game reaches no longer leave out the village around " + Coords.Of(circle.Key) + " - they run all of it or none");
				}
			}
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
		/// Gets where the wards this game's own player reaches are, in the order they're reached
		/// </summary>
		/// <returns>A copy of their positions</returns>
		public static List<Vector3> LocalCenters()
		{
			return(new List<Vector3>(AreaRunner.Local().Centers));
		}

		/// <summary>
		/// Counts the zones around the wards this game's own player reaches, each counted once where their areas overlap
		/// </summary>
		/// <returns>How many</returns>
		public static int LocalZoneCount()
		{
			return(AreaRunner.Local().Zones.Count);
		}

		/// <summary>
		/// Gets the villages left out of the areas around the wards this game's own player reaches, since the wards
		/// would run only part of each
		/// </summary>
		/// <returns>A copy of each one's middle and radius</returns>
		public static List<KeyValuePair<Vector3, float>> LocalExcluded()
		{
			return(new List<KeyValuePair<Vector3, float>>(AreaRunner.Local().Excluded));
		}

		/// <summary>
		/// Gets the zones around one ward (see AreaRunner.ZonesAround)
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <returns>The zones</returns>
		public static List<Vector2s> ZonesAround(Vector3 center)
		{
			return(AreaRunner.ZonesAround(center));
		}

		/// <summary>
		/// Checks whether a point is in the area around one ward (see AreaRunner.InAreaOf)
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InAreaOf(Vector3 center, Vector3 point)
		{
			return(AreaRunner.InAreaOf(center, point));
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
			return(AreaRunner.ReachedCount(session));
		}
	}
}
