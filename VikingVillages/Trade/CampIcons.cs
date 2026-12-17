using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a trader's camp off every player's map until a player has come as near it as the game lays out the ground
	/// around them, or has bought its map (see TraderMapSearch.PlaceCamp) - so a camp placed as the mod laid out ground
	/// out of sight, for a city built in the background, a portal's village or the area around a Viking ward, is still
	/// there to be found. The game shows a camp's icon to everyone once it's placed (see ZoneSystem.GetLocationIcons),
	/// and the server leaves out the camps not found yet (see CampIconsPatch)
	/// </summary>
	/// <remarks>
	/// Covers every location the game shows once it's placed (m_iconPlaced) - Haldor's, Hildir's and the Bog Witch's
	/// camps. The server keeps the zones of the camps found in a record of its own saved with the world, a ZDO far past
	/// the edge of the world, where no player ever loads it. A world without the record yet, one the mod is new to, counts
	/// every camp already placed as found, as the game showed them all
	/// </remarks>
	internal static class CampIcons
	{
		/// <summary>
		/// The prefab hash of the record the server keeps the camps found in - one no prefab has - where it stands, and
		/// the key they're written to
		/// </summary>
		private const string RecordPrefab = "kriona.VikingVillages.campsFoundRecord";
		private static readonly Vector3 RecordPosition = new Vector3(-15000f, -1000f, -15100f);
		private static readonly int FoundKey = "kriona.VikingVillages.campsFound".GetStableHashCode();

		/// <summary>
		/// How often the server looks for camps a player has come near, in seconds
		/// </summary>
		private const float CheckInterval = 1f;

		/// <summary>
		/// On the server, the zones of the camps found
		/// </summary>
		private static readonly HashSet<Vector2s> found = new HashSet<Vector2s>();

		/// <summary>
		/// On the server, the record the camps found are kept in, once found or made, and when it next looks for camps a
		/// player has come near, in Time.time seconds
		/// </summary>
		private static ZDO record;
		private static float nextCheck;

		/// <summary>
		/// Forgets the camps found in the world being left
		/// </summary>
		public static void Forget()
		{
			found.Clear();
			record = null;
			nextCheck = 0f;
		}

		/// <summary>
		/// Notes the camps a player has come near on the server, every CheckInterval seconds, and sends every player the
		/// icons again when there are some - call it once a frame, also while the mod is off, so a camp found meanwhile
		/// stays found
		/// </summary>
		public static void Track()
		{
			if (Time.time < nextCheck || !Ready())
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			bool loaded = (record == null);
			if (loaded)
			{
				Load();
			}
			if (NoteNear() || loaded)
			{
				Resend();
			}
		}

		/// <summary>
		/// Leaves out of the icons the server shows and sends the camps no player has found yet, noting those a player has
		/// just come near first, since the game sends the icons as soon as a camp is placed - all of them while the record
		/// isn't loaded yet, until Track loads it and sends them again
		/// </summary>
		/// <param name="icons">The icons, by where each location stands</param>
		public static void Filter(Dictionary<Vector3, string> icons)
		{
			ZoneSystem zones = ZoneSystem.instance;
			if (zones == null || ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			if (record != null)
			{
				NoteNear();
			}
			foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> instance in zones.m_locationInstances)
			{
				if (instance.Value.m_placed && ShowsWhenPlaced(instance.Value.m_location) && (record == null || !found.Contains(instance.Key)))
				{
					icons.Remove(instance.Value.m_position);
				}
			}
		}

		/// <summary>
		/// Counts the camp at a place as found, on the server, and sends every player the icons again - for a camp whose
		/// map a player bought
		/// </summary>
		/// <param name="place">Where the camp stands</param>
		public static void Reveal(Vector3 place)
		{
			ZoneSystem zones = ZoneSystem.instance;
			if (zones == null || !Ready())
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			Vector2s zone = ZoneSystem.GetZone(place);
			if (!zones.m_locationInstances.TryGetValue(zone, out ZoneSystem.LocationInstance instance) || !ShowsWhenPlaced(instance.m_location) || !found.Add(zone))
			{
				return;
			}
			Plugin.Log.LogInfo("Camp icons: " + instance.m_location.m_prefabName + " at " + Coords.Of(instance.m_position) + " is found, as its map was bought");
			Save();
			Resend();
		}

		/// <summary>
		/// Sends every player the server's icons again, on the server - for when the mod is turned on or off, which
		/// changes the camps it leaves out
		/// </summary>
		public static void Resend()
		{
			if (ZoneSystem.instance != null && ZRoutedRpc.instance != null && ZNet.instance != null && ZNet.instance.IsServer())
			{
				ZoneSystem.instance.SendLocationIcons(0L);
			}
		}

		/// <summary>
		/// Checks whether the server can load the record - once the world's objects have loaded, which on a game that
		/// hosts the world is once its player is in it
		/// </summary>
		/// <returns>True when it can</returns>
		private static bool Ready()
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			return(ZNet.instance.IsDedicated() || Player.m_localPlayer != null);
		}

		/// <summary>
		/// Checks whether the game shows a location's icon only once it's placed, as it does a trader's camp
		/// </summary>
		/// <param name="location">The location, or null</param>
		/// <returns>True when it does</returns>
		private static bool ShowsWhenPlaced(ZoneSystem.ZoneLocation location)
		{
			return(location != null && location.m_iconPlaced && !location.m_iconAlways);
		}

		/// <summary>
		/// Loads the camps found from the server's record, or makes the record when the world has none yet, counting
		/// every camp already placed as found
		/// </summary>
		private static void Load()
		{
			List<ZDO> records = new List<ZDO>();
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(RecordPrefab, records, ref index))
			{
			}
			foreach (ZDO zdo in records)
			{
				if (record == null || zdo.GetString(FoundKey, "").Length > 0)
				{
					record = zdo;
				}
			}
			if (record != null)
			{
				found.UnionWith(Parse(record.GetString(FoundKey, "")));
				record.SetOwner(ZDOMan.GetSessionID());
				Plugin.Log.LogInfo("Camp icons: loaded " + found.Count + " camps found");
				return;
			}
			int prefab = RecordPrefab.GetStableHashCode();
			record = ZDOMan.instance.CreateNewZDO(RecordPosition, prefab);
			record.SetPrefab(prefab);
			record.Persistent = true;
			record.SetOwner(ZDOMan.GetSessionID());
			foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> instance in ZoneSystem.instance.m_locationInstances)
			{
				if (instance.Value.m_placed && ShowsWhenPlaced(instance.Value.m_location))
				{
					found.Add(instance.Key);
				}
			}
			Save();
			Plugin.Log.LogInfo("Camp icons: started the record with the " + found.Count + " camps already placed");
		}

		/// <summary>
		/// Saves the camps found in the server's record
		/// </summary>
		private static void Save()
		{
			if (record != null)
			{
				record.Set(FoundKey, Format(found));
			}
		}

		/// <summary>
		/// Notes as found every placed camp that a player has come as near as the game lays out the ground around them,
		/// saving the record when there's one
		/// </summary>
		/// <returns>True when any was noted</returns>
		private static bool NoteNear()
		{
			ZoneSystem zones = ZoneSystem.instance;
			List<Vector2s> players = PlayerZones();
			if (players.Count == 0)
			{
				return(false);
			}
			SimulationDistance distance = zones.m_simulationDistance;
			bool noted = false;
			foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> instance in zones.m_locationInstances)
			{
				if (!instance.Value.m_placed || !ShowsWhenPlaced(instance.Value.m_location) || found.Contains(instance.Key))
				{
					continue;
				}
				if (players.Exists((Vector2s player) => InReach(player, instance.Key, distance.TotalSimulationDistance, distance.IsClassic, zones.m_zoneSize)))
				{
					found.Add(instance.Key);
					noted = true;
					Plugin.Log.LogInfo("Camp icons: " + instance.Value.m_location.m_prefabName + " at " + Coords.Of(instance.Value.m_position) + " is found, as a player came near it");
				}
			}
			if (noted)
			{
				Save();
			}
			return(noted);
		}

		/// <summary>
		/// Gets the zones of the points the game lays out the ground around for each player, as ZoneSystem.Update does -
		/// the host's own, and every peer's
		/// </summary>
		/// <returns>The zones</returns>
		private static List<Vector2s> PlayerZones()
		{
			List<Vector2s> zones = new List<Vector2s>();
			if (!ZNet.instance.IsDedicated())
			{
				zones.Add(ZoneSystem.GetZone(ZNet.instance.GetReferencePosition()));
			}
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				zones.Add(ZoneSystem.GetZone(peer.GetRefPos()));
			}
			return(zones);
		}

		/// <summary>
		/// Checks whether a zone is among those the game lays out the ground of around a player, the way
		/// ZoneSystem.CreateGhostZones picks them - a square in the classic simulation distance, and a circle otherwise
		/// </summary>
		/// <param name="player">The player's zone</param>
		/// <param name="zone">The zone</param>
		/// <param name="zones">How many zones out the game lays out the ground - its total simulation distance</param>
		/// <param name="classic">Whether the simulation distance is the classic square</param>
		/// <param name="zoneSize">How wide a zone is, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool InReach(Vector2s player, Vector2s zone, int zones, bool classic, float zoneSize)
		{
			int dx = zone.x - player.x;
			int dy = zone.y - player.y;
			if (Mathf.Abs(dx) > zones || Mathf.Abs(dy) > zones)
			{
				return(false);
			}
			if (classic)
			{
				return(true);
			}
			float reach = zones * zoneSize + zoneSize * 0.8f;
			return((dx * dx + dy * dy) * zoneSize * zoneSize < reach * reach);
		}

		/// <summary>
		/// Writes the zones of the camps found as they're kept in the record, in order
		/// </summary>
		/// <param name="zones">The zones</param>
		/// <returns>The zones, like "-12,40;7,-3"</returns>
		internal static string Format(IEnumerable<Vector2s> zones)
		{
			List<Vector2s> sorted = new List<Vector2s>(zones);
			sorted.Sort((Vector2s a, Vector2s b) => ((a.x != b.x) ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y)));
			return(string.Join(";", sorted.ConvertAll((Vector2s zone) => zone.x + "," + zone.y)));
		}

		/// <summary>
		/// Reads the zones of the camps found as they're kept in the record, skipping anything that isn't a zone
		/// </summary>
		/// <param name="text">The zones, like "-12,40;7,-3", or ""</param>
		/// <returns>The zones</returns>
		internal static List<Vector2s> Parse(string text)
		{
			List<Vector2s> zones = new List<Vector2s>();
			if (string.IsNullOrEmpty(text))
			{
				return(zones);
			}
			foreach (string entry in text.Split(';'))
			{
				string[] parts = entry.Split(',');
				if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
				{
					zones.Add(new Vector2s(x, y));
				}
			}
			return(zones);
		}
	}
}
