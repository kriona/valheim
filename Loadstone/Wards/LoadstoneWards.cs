using System.Collections.Generic;
using Kriona.Areas;
using Kriona.Shared;
using UnityEngine;

namespace Loadstone.Wards
{
	/// <summary>
	/// Keeps the world around players' wards loaded and running - a ward kept loaded when a player is near runs on the
	/// game of each player who reaches it, as the game runs the area around the player, a ward kept loaded through a
	/// portal on the game of each player near the portal joined to one in its circle, and a ward kept always loaded runs
	/// on the server's own game, so on a dedicated server it runs with no player anywhere near (see AreaRunner)
	/// </summary>
	/// <remarks>
	/// The server looks through the world for every ward every ScanInterval seconds, and every RefreshInterval seconds
	/// works out the wards each game runs (see LoadReach.Centers) and hands them to AreaRunner, which sends each player
	/// theirs. A ward that's turned off keeps nothing loaded until it's turned on again (see KeptOf). A ward changed or
	/// turned on or off in a game is noted on the server at once (see Changed). A player reaches a ward kept
	/// loaded when they're near once it's within the area the game runs around them, or around another such ward they
	/// reach, and no more than MostReach away
	/// </remarks>
	internal static class LoadstoneWards
	{
		/// <summary>
		/// The farthest from a player a ward kept loaded when a player is near can be for their game to run the area
		/// around it, in meters
		/// </summary>
		private const float MostReach = 600f;

		/// <summary>
		/// How often the server works out the wards each game runs, and how often it looks through the world for every
		/// ward again, in seconds
		/// </summary>
		private const float RefreshInterval = 2f;
		private const float ScanInterval = 10f;

		/// <summary>
		/// The routed RPCs the server sends a player the wards they reach with, and a game tells the server a ward
		/// changed with
		/// </summary>
		private const string AreasRpc = Plugin.PluginGuid + ".Areas";
		private const string ChangedRpc = Plugin.PluginGuid + ".Changed";

		/// <summary>
		/// On a ward, what it keeps loaded (see LoadMode)
		/// </summary>
		public static readonly int ModeKey = "kriona.Loadstone.mode".GetStableHashCode();

		/// <summary>
		/// On the server, the prefabs of the players' wards, found the first time it looks through the world, and how far
		/// each one's circle reaches, in meters, by its prefab's hash
		/// </summary>
		private static List<string> wardPrefabs;
		private static readonly Dictionary<int, float> wardRadii = new Dictionary<int, float>();

		/// <summary>
		/// On the server, every ward that keeps something loaded, the look through the world for them going on and the
		/// ward prefab it's at, and when the next starts and when the wards each game runs are next worked out, by
		/// Time.time
		/// </summary>
		private static readonly List<LoadReach.Ward> wards = new List<LoadReach.Ward>();
		private static readonly List<ZDO> scan = new List<ZDO>();
		private static bool scanning;
		private static int scanIndex;
		private static int scanPrefab;
		private static float nextScan;
		private static float nextRefresh;

		/// <summary>
		/// Registers the RPCs with a world's routed RPC, forgetting the last world's wards, and logs the wards this game
		/// runs as they change
		/// </summary>
		public static void Register()
		{
			Forget();
			AreaRunner.LocalChanged = LogLocal;
			AreaRunner.Register(AreasRpc);
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.Register<Vector3, int>(ChangedRpc, OnChanged);
			}
		}

		/// <summary>
		/// Forgets every ward found and reached
		/// </summary>
		public static void Forget()
		{
			AreaRunner.Forget();
			wards.Clear();
			scan.Clear();
			scanning = false;
			scanIndex = 0;
			scanPrefab = 0;
			nextScan = 0f;
			nextRefresh = 0f;
		}

		/// <summary>
		/// Reads what a ward keeps loaded
		/// </summary>
		/// <param name="zdo">The ward's ZDO</param>
		/// <returns>The mode</returns>
		public static LoadMode ModeOf(ZDO zdo)
		{
			return(LoadModes.Read(zdo.GetInt(ModeKey, 0)));
		}

		/// <summary>
		/// Reads what a ward keeps loaded as it is - its mode while it's on, and nothing while it's off
		/// </summary>
		/// <param name="zdo">The ward's ZDO</param>
		/// <returns>The mode</returns>
		public static LoadMode KeptOf(ZDO zdo)
		{
			return(LoadModes.Effective(ModeOf(zdo), zdo.GetBool(ZDOVars.s_enabled)));
		}

		/// <summary>
		/// Tells the server a ward was changed or turned on or off, so it's noted without waiting for the next look
		/// through the world
		/// </summary>
		/// <param name="position">Where the ward stands</param>
		/// <param name="mode">What it keeps loaded as it is (see KeptOf)</param>
		public static void Changed(Vector3 position, LoadMode mode)
		{
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), ChangedRpc, position, (int)mode);
			}
		}

		/// <summary>
		/// On the server, notes a ward a game changed and has the wards each game runs worked out again at once - its
		/// circle taken as the players' first ward's until the next look through the world finds its own
		/// </summary>
		/// <param name="sender">The game that changed it</param>
		/// <param name="position">Where the ward stands</param>
		/// <param name="mode">What it keeps loaded</param>
		private static void OnChanged(long sender, Vector3 position, int mode)
		{
			if (!ModSwitch.IsOn || ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			LoadReach.Note(wards, position, LoadModes.Read(mode), ((wardPrefabs != null && wardPrefabs.Count > 0) ? wardRadii[wardPrefabs[0].GetStableHashCode()] : 0f));
			nextRefresh = 0f;
		}

		/// <summary>
		/// On the server, keeps looking through the world for its wards, and every RefreshInterval seconds works out the
		/// wards each game runs - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZDOMan.instance == null || ZoneSystem.instance == null || ZNetScene.instance == null || !ZNet.instance.IsServer())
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
		/// Finds the prefabs of the wards players build - those with the game's ward on them, kept for the players' side,
		/// which leaves out the Dvergr's and every ward Viking Villages adds, which has none
		/// </summary>
		/// <returns>The prefabs' names</returns>
		private static List<string> FindWardPrefabs()
		{
			List<string> found = new List<string>();
			foreach (GameObject prefab in ZNetScene.instance.m_namedPrefabs.Values)
			{
				PrivateArea ward = ((prefab != null) ? prefab.GetComponent<PrivateArea>() : null);
				if (ward != null && ward.m_ownerFaction == Character.Faction.Players && !found.Contains(prefab.name))
				{
					found.Add(prefab.name);
					wardRadii[prefab.name.GetStableHashCode()] = ward.m_radius;
				}
			}
			return(found);
		}

		/// <summary>
		/// Looks through the world for its wards a part at a time, every ScanInterval seconds, a ward prefab after
		/// another, noting those that keep something loaded once it's through
		/// </summary>
		private static void Scan()
		{
			if (wardPrefabs == null)
			{
				wardPrefabs = FindWardPrefabs();
			}
			if (wardPrefabs.Count == 0)
			{
				return;
			}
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
			if (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(wardPrefabs[scanPrefab], scan, ref scanIndex))
			{
				return;
			}
			scanIndex = 0;
			scanPrefab++;
			if (scanPrefab < wardPrefabs.Count)
			{
				return;
			}
			wards.Clear();
			foreach (ZDO zdo in scan)
			{
				LoadMode mode = KeptOf(zdo);
				if (mode != LoadMode.Off)
				{
					wards.Add(new LoadReach.Ward { Position = zdo.GetPosition(), Mode = mode, Radius = (wardRadii.TryGetValue(zdo.GetPrefab(), out float radius) ? radius : 0f) });
				}
			}
			scan.Clear();
			scanning = false;
			nextScan = Time.time + ScanInterval;
		}

		/// <summary>
		/// Works out the wards each game runs - the server's own and every player connected - and hands them to
		/// AreaRunner, forgetting the players who left
		/// </summary>
		private static void Refresh()
		{
			HashSet<long> seen = new HashSet<long>();
			List<KeyValuePair<Vector3, Vector3>> links = new List<KeyValuePair<Vector3, Vector3>>();
			if (wards.Exists((LoadReach.Ward ward) => ward.Mode == LoadMode.Portal))
			{
				links = LoadReach.PortalLinks(wards, JoinedPortals());
			}
			long self = ZDOMan.GetSessionID();
			seen.Add(self);
			AreaRunner.Set(self, AreaOf(ZNet.instance.GetReferencePosition(), !ZNet.instance.IsDedicated(), true, links));
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (!peer.IsReady())
				{
					continue;
				}
				seen.Add(peer.m_uid);
				AreaRunner.Set(peer.m_uid, AreaOf(peer.GetRefPos(), true, false, links));
			}
			AreaRunner.Keep(seen);
		}

		/// <summary>
		/// Lists the world's joined portals, loaded or not, as the game joins them by their tags
		/// </summary>
		/// <returns>Where each stands, and where the one it's joined to does</returns>
		private static List<KeyValuePair<Vector3, Vector3>> JoinedPortals()
		{
			List<KeyValuePair<Vector3, Vector3>> portals = new List<KeyValuePair<Vector3, Vector3>>();
			foreach (ZDO portal in ZDOMan.instance.GetPortalList())
			{
				ZDOID other = portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal);
				ZDO joined = (other.IsNone() ? null : ZDOMan.instance.GetZDO(other));
				if (joined != null)
				{
					portals.Add(new KeyValuePair<Vector3, Vector3>(portal.GetPosition(), joined.GetPosition()));
				}
			}
			return(portals);
		}

		/// <summary>
		/// Works out the area a game runs through the wards (see LoadReach.Centers)
		/// </summary>
		/// <param name="reference">The game's reference position - its player's</param>
		/// <param name="player">Whether the game has a player, who reaches the wards near them</param>
		/// <param name="server">Whether it's the server's own game</param>
		/// <param name="links">The portals that load wards (see LoadReach.PortalLinks)</param>
		/// <returns>The area</returns>
		private static AreaRunner.Area AreaOf(Vector3 reference, bool player, bool server, List<KeyValuePair<Vector3, Vector3>> links)
		{
			List<Vector3> centers = LoadReach.Centers(reference, player, server, wards, links, MostReach, (Vector3 from, Vector3 point) => AreaRunner.InGameArea(ZoneSystem.GetZone(from), point));
			return(AreaRunner.Build(centers, new List<KeyValuePair<Vector3, float>>(), new List<KeyValuePair<Vector3, float>>()));
		}

		/// <summary>
		/// Writes to the log when how many wards this game runs the areas around changes (see AreaRunner.LocalChanged)
		/// </summary>
		/// <param name="before">The area it ran</param>
		/// <param name="area">The area it runs</param>
		private static void LogLocal(AreaRunner.Area before, AreaRunner.Area area)
		{
			if (area.Centers.Count != before.Centers.Count)
			{
				Plugin.Log.LogInfo("This game runs the area around " + area.Centers.Count + ((area.Centers.Count == 1) ? " ward" : " wards") + ((area.Centers.Count > 0) ? ", in " + area.Zones.Count + " zones" : ""));
			}
		}
	}
}
