using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Areas
{
	/// <summary>
	/// Runs the area around each point a player reaches the way the game runs the area around the player - its ground
	/// loaded, its objects loaded and run by that player's game, and sent to it by the server - until the player no
	/// longer reaches the point, when the game unloads it as it unloads what a player leaves behind
	/// </summary>
	/// <remarks>
	/// The game loads and runs the world around one point for each player, their reference position: the zones whose
	/// ground is loaded (ZoneSystem.CreateLocalZones), the objects made (ZNetScene.CreateDestroyObjects), which game runs
	/// each object (ZDOMan.ReleaseNearbyZDOS), what the server sends each player (ZDOMan.CreateSyncList and
	/// ZDOPeer.ZDOSectorInvalidated) and whether a point is in a player's area (ZNetScene.PointInsideActiveArea). The
	/// mod works out on the server the points each player reaches - the server's own session among them, which on a
	/// dedicated server runs what no player does - and hands them to Set, which sends each player theirs. While the game
	/// does one of those things for a player (see Enter), the areas around that player's points count as theirs too.
	/// The area around a point is the one around a player standing there, at the world's simulation distance, and its
	/// zones are generated on the server like those around a player (ZoneSystem.CreateGhostZones). An area can also run
	/// circles whole, with every zone they touch, and leave circles out, with nothing in them run through it.
	/// Viking Villages and Loadstone each run a copy, and the objects they add to the same list are added only once
	/// between them (see AddObjects)
	/// </remarks>
	internal static class AreaRunner
	{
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
		/// The points a player reaches, the zones around them - in a list and a set to look them up in - the circles run
		/// whole through them and the circles left out of their areas, each by its middle and radius
		/// </summary>
		internal class Area
		{
			public List<Vector3> Centers = new List<Vector3>();
			public List<Vector2s> Zones = new List<Vector2s>();
			public HashSet<Vector2s> ZoneSet = new HashSet<Vector2s>();
			public List<KeyValuePair<Vector3, float>> Whole = new List<KeyValuePair<Vector3, float>>();
			public List<KeyValuePair<Vector3, float>> Excluded = new List<KeyValuePair<Vector3, float>>();
		}

		/// <summary>
		/// The name every copy finds the zones added to the game's list of objects under, in the AppDomain's data (see
		/// AddObjects)
		/// </summary>
		private const string AddedKey = "kriona.Areas.added";

		/// <summary>
		/// On the server, the area each player reaches, by their session
		/// </summary>
		private static readonly Dictionary<long, Area> areas = new Dictionary<long, Area>();

		/// <summary>
		/// The area this game's own player reaches
		/// </summary>
		private static Area local = new Area();

		/// <summary>
		/// The player the game is doing something for (see Enter)
		/// </summary>
		private static Scope current;

		/// <summary>
		/// Whether the game's own area check is being run, so its patch leaves it be
		/// </summary>
		private static bool measuring;

		/// <summary>
		/// The frame the server last generated zones around the points in
		/// </summary>
		private static int ghostFrame = -1;

		/// <summary>
		/// The routed RPC the server sends a player their area with
		/// </summary>
		private static string rpcName;

		/// <summary>
		/// Called with the area this game's own player reached and the one it reaches, each time it takes up an area
		/// </summary>
		internal static System.Action<Area, Area> LocalChanged;

		/// <summary>
		/// Registers the RPC the server sends areas with, with a world's routed RPC, forgetting the last world's areas
		/// </summary>
		/// <param name="rpc">The RPC's name, the mod's own</param>
		internal static void Register(string rpc)
		{
			Forget();
			rpcName = rpc;
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.Register<ZPackage>(rpc, OnAreas);
			}
		}

		/// <summary>
		/// Forgets every area reached
		/// </summary>
		internal static void Forget()
		{
			areas.Clear();
			local = new Area();
			current = new Scope();
			ghostFrame = -1;
		}

		/// <summary>
		/// Gets the area this game's own player reaches
		/// </summary>
		/// <returns>The area</returns>
		internal static Area Local()
		{
			return(local);
		}

		/// <summary>
		/// On the server, takes up the area a player reaches - this game's own, or a connected player's, which is sent to
		/// them when it changed
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="area">The area (see Build)</param>
		internal static void Set(long session, Area area)
		{
			if (session == ZDOMan.GetSessionID())
			{
				areas[session] = area;
				SetLocal(area);
				return;
			}
			bool changed = (!areas.TryGetValue(session, out Area last) || !AreaChain.Same(last.Centers, area.Centers) || !AreaCircles.Same(last.Whole, area.Whole) || !AreaCircles.Same(last.Excluded, area.Excluded));
			areas[session] = area;
			if (changed)
			{
				Send(session, area);
			}
		}

		/// <summary>
		/// On the server, forgets the areas of the players who left
		/// </summary>
		/// <param name="seen">The sessions of the players still there</param>
		internal static void Keep(HashSet<long> seen)
		{
			foreach (long session in new List<long>(areas.Keys))
			{
				if (!seen.Contains(session))
				{
					areas.Remove(session);
				}
			}
		}

		/// <summary>
		/// Gets the area around a list of points, with the zones around them - the zones loaded around a player
		/// standing at each, by the world's simulation distance, and every zone a circle run whole touches, leaving out
		/// those wholly inside a circle left out
		/// </summary>
		/// <param name="centers">Where the points are</param>
		/// <param name="whole">The circles run whole through them, each by its middle and radius</param>
		/// <param name="excluded">The circles left out of their areas, each by its middle and radius</param>
		/// <returns>The area</returns>
		internal static Area Build(List<Vector3> centers, List<KeyValuePair<Vector3, float>> whole, List<KeyValuePair<Vector3, float>> excluded)
		{
			Area area = new Area { Centers = centers, Whole = whole, Excluded = excluded };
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
						if ((distance.IsClassic || ZoneSystem.instance.ZonesWithinRadius(middle, zone, near)) && zones.Add(zone) && !AreaCircles.ZoneWithin(excluded, ZoneSystem.GetZonePos(zone), zoneSize))
						{
							area.Zones.Add(zone);
						}
					}
				}
			}
			foreach (KeyValuePair<Vector3, float> circle in whole)
			{
				foreach (Vector2s zone in AreaCircles.ZonesTouching(circle.Key, circle.Value, zoneSize))
				{
					if (zones.Add(zone) && !AreaCircles.ZoneWithin(excluded, ZoneSystem.GetZonePos(zone), zoneSize))
					{
						area.Zones.Add(zone);
					}
				}
			}
			area.ZoneSet.UnionWith(area.Zones);
			return(area);
		}

		/// <summary>
		/// Takes up the area this game's own player reaches, telling LocalChanged
		/// </summary>
		/// <param name="area">The area</param>
		private static void SetLocal(Area area)
		{
			Area before = local;
			local = area;
			if (LocalChanged != null)
			{
				LocalChanged(before, area);
			}
		}

		/// <summary>
		/// Sends a player the area they reach - its points, the circles left out of it and the circles run whole
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="area">The area</param>
		private static void Send(long session, Area area)
		{
			if (rpcName == null || ZRoutedRpc.instance == null)
			{
				return;
			}
			ZPackage package = new ZPackage();
			package.Write(area.Centers.Count);
			foreach (Vector3 center in area.Centers)
			{
				package.Write(center);
			}
			WriteCircles(package, area.Excluded);
			WriteCircles(package, area.Whole);
			ZRoutedRpc.instance.InvokeRoutedRPC(session, rpcName, package);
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
		/// Takes up the area the server says this game's player reaches - on a client, since the host works out its own
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="package">How many points and where each is, then how many circles are left out and each one's
		/// middle and radius, then the same for the circles run whole</param>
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
			List<KeyValuePair<Vector3, float>> whole = ReadCircles(package);
			SetLocal(Build(centers, whole, excluded));
		}

		/// <summary>
		/// Notes that the game is doing something for a player, so the areas around the points they reach count as theirs
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="reference">Their reference position</param>
		/// <param name="making">Whether it's making the objects around them in this game</param>
		/// <returns>What it was doing before, to go back to (see Leave)</returns>
		internal static Scope Enter(long session, Vector3 reference, bool making = false)
		{
			Scope before = current;
			current = new Scope { On = true, Session = session, Zone = ZoneSystem.GetZone(reference), Making = making };
			return(before);
		}

		/// <summary>
		/// Notes that the game is done doing something for a player
		/// </summary>
		/// <param name="before">What it was doing before (see Enter)</param>
		internal static void Leave(Scope before)
		{
			current = before;
		}

		/// <summary>
		/// Gets the area a player reaches - this game's own player's, or on the server any player's
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>The area, or null when none is known</returns>
		private static Area AreaOf(long session)
		{
			if (session == ZDOMan.GetSessionID())
			{
				return(local);
			}
			return(areas.TryGetValue(session, out Area area) ? area : null);
		}

		/// <summary>
		/// On the server, counts the points a player reaches
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>How many, or -1 when the server hasn't worked them out yet</returns>
		internal static int ReachedCount(long session)
		{
			return(areas.TryGetValue(session, out Area area) ? area.Centers.Count : -1);
		}

		/// <summary>
		/// Gets the zones around one point - those loaded around a player standing there, leaving out those wholly
		/// inside a circle left out of the area this game's own player reaches
		/// </summary>
		/// <param name="center">Where the point is</param>
		/// <returns>The zones</returns>
		internal static List<Vector2s> ZonesAround(Vector3 center)
		{
			return(Build(new List<Vector3> { center }, new List<KeyValuePair<Vector3, float>>(), local.Excluded).Zones);
		}

		/// <summary>
		/// Checks whether a point is in the area around one point - the area around a player standing there, leaving
		/// out the circles left out of the area this game's own player reaches
		/// </summary>
		/// <param name="center">Where the point the area is around is</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InAreaOf(Vector3 center, Vector3 point)
		{
			return(!AreaCircles.InAny(local.Excluded, point) && InGameArea(ZoneSystem.GetZone(center), point));
		}

		/// <summary>
		/// Checks whether a point is in the area around any of the points a player reaches or in a circle run whole
		/// through them, and not in a circle left out of their area
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InArea(long session, Vector3 point)
		{
			Area area = AreaOf(session);
			if (area == null || AreaCircles.InAny(area.Excluded, point))
			{
				return(false);
			}
			return(AreaCircles.InAny(area.Whole, point) || InAnyArea(area.Centers, point));
		}

		/// <summary>
		/// Checks whether a point is in one of the zones loaded through the points a player reaches and the circles run
		/// whole through them, and not in a circle left out of their area - wider than InArea, since a zone is loaded
		/// whole while only the part of it in the area around a point or in a circle is run
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InZones(long session, Vector3 point)
		{
			Area area = AreaOf(session);
			return(area != null && AreaCircles.InZones(area.ZoneSet, area.Excluded, ZoneSystem.GetZone(point), point));
		}

		/// <summary>
		/// Checks whether a point is in a player's area through the points they reach, where the game found it outside
		/// the area around a zone - the player the game is doing something for when it's around their zone, or else
		/// this game's own player when it's around theirs
		/// </summary>
		/// <param name="zone">The zone the area is around</param>
		/// <param name="point">The point</param>
		/// <returns>True when it counts as in the area</returns>
		internal static bool ExtendsArea(Vector2s zone, Vector3 point)
		{
			if (measuring || ZNet.instance == null)
			{
				return(false);
			}
			if (current.On && zone == current.Zone)
			{
				return(InArea(current.Session, point));
			}
			if (zone == ZoneSystem.GetZone(ZNet.instance.GetReferencePosition()))
			{
				return(InArea(ZDOMan.GetSessionID(), point));
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is in the area around any of a list of points, as the game has it around a player
		/// </summary>
		/// <param name="centers">Where the points are</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InAnyArea(List<Vector3> centers, Vector3 point)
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
		/// Checks whether a point is in the game's own area around a zone, leaving the points' areas out
		/// </summary>
		/// <param name="zone">The zone</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InGameArea(Vector2s zone, Vector3 point)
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
		/// Starts a new list of the zones added to the game's list of objects, as the game starts finding the objects
		/// around a zone - shared with the other mod's copy, which starts it too (see AddObjects)
		/// </summary>
		internal static void StartFinding()
		{
			Added().Clear();
		}

		/// <summary>
		/// Gets the zones added to the game's list of objects this time, from the AppDomain's data, where every copy
		/// finds the same set
		/// </summary>
		/// <returns>The zones, by their index</returns>
		private static HashSet<ZoneSystem.SectorIndex> Added()
		{
			HashSet<ZoneSystem.SectorIndex> added = System.AppDomain.CurrentDomain.GetData(AddedKey) as HashSet<ZoneSystem.SectorIndex>;
			if (added == null)
			{
				added = new HashSet<ZoneSystem.SectorIndex>();
				System.AppDomain.CurrentDomain.SetData(AddedKey, added);
			}
			return(added);
		}

		/// <summary>
		/// Adds the objects in the zones around the points a player reaches to those the game found around them, while it
		/// does something for them - every object in a zone it didn't look in, and those it left out of a zone it only
		/// took its distant objects from - leaving out those in a circle left out of their area, and while it's making
		/// them in this game, those not made yet in a zone whose ground hasn't loaded
		/// </summary>
		/// <remarks>
		/// The game makes the objects around the player only once all the ground there has loaded
		/// (ZoneSystem.IsActiveAreaLoaded), but the zones around the points load one at a time. An object made before its
		/// zone's ground breaks - a terrain compiler finds no heightmap and throws, and what stands or walks there falls
		/// through. Those already made stay in the list, since the game destroys an object it no longer finds
		/// (ZNetScene.RemoveObjects). An object listed twice would be made twice, so a zone another mod's copy already
		/// added is left alone
		/// </remarks>
		/// <param name="man">The game's objects</param>
		/// <param name="sector">The zone the game looked around</param>
		/// <param name="distance">How far around it the game looked</param>
		/// <param name="objects">The objects it found, added to</param>
		internal static void AddObjects(ZDOMan man, Vector2s sector, SimulationDistance distance, List<ZDO> objects)
		{
			if (!current.On || sector != current.Zone)
			{
				return;
			}
			Area area = AreaOf(current.Session);
			if (area == null || area.Zones.Count == 0)
			{
				return;
			}
			int start = objects.Count;
			HashSet<ZoneSystem.SectorIndex> added = Added();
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
				if (AreaCircles.InAny(area.Excluded, zdo.GetPosition()))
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
			if (!AreaCircles.ZonesWithin(center, zone, near))
			{
				return(false);
			}
			return(distance.IsClassic || ZoneSystem.instance.ZonesWithinRadius(center, zone, near));
		}

		/// <summary>
		/// Keeps the zones around the points this game's player reaches loaded, and loads one of them that isn't when the
		/// game loaded none around the player this time, as the game loads a zone at a time
		/// </summary>
		/// <param name="system">The game's zones</param>
		/// <param name="loaded">Whether a zone was loaded this time, set when one is loaded here</param>
		internal static void KeepZonesLoaded(ZoneSystem system, ref bool loaded)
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
		/// On the server, generates the zones around the points every player reaches, as the game generates those around
		/// each player, once a frame - when it generated none around the player this time
		/// </summary>
		/// <param name="system">The game's zones</param>
		/// <param name="generated">Whether a zone was generated this time, set when one is generated here</param>
		internal static void GenerateZones(ZoneSystem system, ref bool generated)
		{
			if (generated || ghostFrame == Time.frameCount)
			{
				return;
			}
			ghostFrame = Time.frameCount;
			foreach (Area area in areas.Values)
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
