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
	/// player (ZoneSystem.CreateGhostZones)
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
		/// whose session it is, and the zone of their reference position
		/// </summary>
		internal struct Scope
		{
			public bool On;
			public long Session;
			public Vector2s Zone;
		}

		/// <summary>
		/// The wards a player reaches, and the zones around them
		/// </summary>
		private class WardArea
		{
			public List<Vector3> Centers = new List<Vector3>();
			public List<Vector2s> Zones = new List<Vector2s>();
		}

		/// <summary>
		/// On the server, the wards each player reaches, by their session
		/// </summary>
		private static readonly Dictionary<long, WardArea> areas = new Dictionary<long, WardArea>();

		/// <summary>
		/// The wards this game's own player reaches
		/// </summary>
		private static WardArea local = new WardArea();

		/// <summary>
		/// On the server, where every ward in the world is, and the look through the world for them going on, and when
		/// the next starts and when the wards each player reaches are next worked out, by Time.time
		/// </summary>
		private static readonly List<Vector3> wards = new List<Vector3>();
		private static readonly List<ZDO> scan = new List<ZDO>();
		private static bool scanning;
		private static int scanIndex;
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
			scan.Clear();
			scanning = false;
			scanIndex = 0;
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
		/// Looks through the world for its wards a part at a time, every ScanInterval seconds, noting where they are once
		/// it's through, along with those loaded on the server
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
				scan.Clear();
			}
			if (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(VikingWard.PrefabName, scan, ref scanIndex))
			{
				return;
			}
			wards.Clear();
			foreach (ZDO zdo in scan)
			{
				if (!wards.Contains(zdo.GetPosition()))
				{
					wards.Add(zdo.GetPosition());
				}
			}
			// A ward placed after the look began was skipped if its part of the world was already looked through
			foreach (Vector3 position in VikingWard.LoadedPositions())
			{
				if (!wards.Contains(position))
				{
					wards.Add(position);
				}
			}
			scan.Clear();
			scanning = false;
			nextScan = Time.time + ScanInterval;
			lastScan = Time.time;
		}

		/// <summary>
		/// Works out the wards each player reaches - the host's own and every player connected - forgetting those who
		/// left, and sends each player theirs when they changed
		/// </summary>
		private static void Refresh()
		{
			HashSet<long> seen = new HashSet<long>();
			if (!ZNet.instance.IsDedicated())
			{
				long self = ZDOMan.GetSessionID();
				seen.Add(self);
				WardArea area = Reached(ZNet.instance.GetReferencePosition());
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
				WardArea area = Reached(peer.GetRefPos());
				bool changed = (!areas.TryGetValue(peer.m_uid, out WardArea last) || !WardChain.Same(last.Centers, area.Centers));
				areas[peer.m_uid] = area;
				if (changed)
				{
					Send(peer.m_uid, area.Centers);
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
		/// player or a ward already reached
		/// </summary>
		/// <param name="reference">The player's reference position</param>
		/// <returns>The wards and the zones around them</returns>
		private static WardArea Reached(Vector3 reference)
		{
			List<Vector3> centers = WardChain.Reached(reference, wards, MostReach, (Vector3 from, Vector3 point) => InGameArea(ZoneSystem.GetZone(from), point));
			return(AreaAround(centers));
		}

		/// <summary>
		/// Notes the wards around a list of their positions, with the zones around them - the zones loaded around a
		/// player standing at each, by the world's simulation distance
		/// </summary>
		/// <param name="centers">Where the wards are</param>
		/// <returns>The wards and their zones</returns>
		private static WardArea AreaAround(List<Vector3> centers)
		{
			WardArea area = new WardArea { Centers = centers };
			SimulationDistance distance = ZNet.instance.GetSyncedSimulationDistance();
			int near = distance.NearSimulationDistance;
			HashSet<Vector2s> zones = new HashSet<Vector2s>();
			foreach (Vector3 center in centers)
			{
				Vector2s middle = ZoneSystem.GetZone(center);
				for (int y = -near; y <= near; y++)
				{
					for (int x = -near; x <= near; x++)
					{
						Vector2s zone = new Vector2s(middle.x + x, middle.y + y);
						if ((distance.IsClassic || ZoneSystem.instance.ZonesWithinRadius(middle, zone, near)) && zones.Add(zone))
						{
							area.Zones.Add(zone);
						}
					}
				}
			}
			return(area);
		}

		/// <summary>
		/// Takes up the wards this game's own player reaches, writing to the log when how many changes
		/// </summary>
		/// <param name="area">The wards</param>
		private static void SetLocal(WardArea area)
		{
			if (area.Centers.Count != local.Centers.Count)
			{
				Plugin.Log.LogInfo("Wards: this game runs the area around " + area.Centers.Count + " Viking wards" + ((area.Centers.Count > 0) ? ", in " + area.Zones.Count + " zones" : ""));
			}
			local = area;
		}

		/// <summary>
		/// Sends a player the wards they reach
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="centers">Where the wards are</param>
		private static void Send(long session, List<Vector3> centers)
		{
			ZPackage package = new ZPackage();
			package.Write(centers.Count);
			foreach (Vector3 center in centers)
			{
				package.Write(center);
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(session, AreasRpc, package);
		}

		/// <summary>
		/// Takes up the wards the server says this game's player reaches - on a client, since the host works out its own
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="package">How many wards, and where each is</param>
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
			SetLocal(AreaAround(centers));
		}

		/// <summary>
		/// Notes that the game is doing something for a player, so the areas around the wards they reach count as theirs
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="reference">Their reference position</param>
		/// <returns>What it was doing before, to go back to (see Leave)</returns>
		public static Scope Enter(long session, Vector3 reference)
		{
			Scope before = current;
			current = new Scope { On = true, Session = session, Zone = ZoneSystem.GetZone(reference) };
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
		/// Gets the zones around one ward - those loaded around a player standing where it stands
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <returns>The zones</returns>
		public static List<Vector2s> ZonesAround(Vector3 center)
		{
			return(AreaAround(new List<Vector3> { center }).Zones);
		}

		/// <summary>
		/// Checks whether a point is in the area around one ward - the area around a player standing where it stands
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InAreaOf(Vector3 center, Vector3 point)
		{
			return(InGameArea(ZoneSystem.GetZone(center), point));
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
		/// On the server, gets how long ago it last finished looking through the world for its wards
		/// </summary>
		/// <returns>The seconds, or -1 when it hasn't yet</returns>
		public static float ScanAge()
		{
			return((lastScan < 0f) ? -1f : Time.time - lastScan);
		}

		/// <summary>
		/// On the server, notes a ward as it loads there, so a ward just placed is reached without waiting for the next
		/// look through the world, and has the wards each player reaches worked out again at once
		/// </summary>
		/// <param name="position">Where the ward is</param>
		public static void Noted(Vector3 position)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || wards.Contains(position))
			{
				return;
			}
			wards.Add(position);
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
		/// Checks whether a point is in the area around any of the wards a player reaches
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InWardArea(long session, Vector3 point)
		{
			WardArea area = AreaOf(session);
			if (area == null)
			{
				return(false);
			}
			foreach (Vector3 center in area.Centers)
			{
				if (InGameArea(ZoneSystem.GetZone(center), point))
				{
					return(true);
				}
			}
			return(false);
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
		/// took its distant objects from
		/// </summary>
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
