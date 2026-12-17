using System.Collections.Generic;
using System.Globalization;
using Kriona.Areas;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts a Home pin with a village's name on the local player's map, where its farm or anchor stands, once the village
	/// has a name and is loaded around them - moved over to the new name when it's renamed, and taken off when its name
	/// is taken away or it's disbanded. A village run on their game from afar, like one a portal leads to set up in the
	/// background while they're at the portal's other end, isn't pinned until they go there themselves (see AroundPlayer).
	/// A city's pin has the city's icon in place of the house (see CityMapIcon)
	/// </summary>
	/// <remarks>
	/// The pins put down, and those of cities whose maps the player bought, are noted in the player's own data for each
	/// world, by where the village stands and its name, along with which are cities', since the game loads a pin back
	/// with only its type's icon. The player can't take a noted pin off themselves (see
	/// VillageMapPinRemovePatch), so a village disbanded by another player has its pin taken off once the ground where
	/// it stood has loaded without it (see TakeOffGone)
	/// </remarks>
	internal static class VillageMapPins
	{
		/// <summary>
		/// The start of the key in the player's data that notes the pins put down in a world, followed by the world's ID
		/// </summary>
		private const string RecordPrefix = "kriona_VikingVillages_villagePins_";

		/// <summary>
		/// The start of the key in the player's data that notes the pins taken off a world's map as the mod was turned
		/// off, followed by the world's ID
		/// </summary>
		private const string HiddenPrefix = "kriona_VikingVillages_hiddenVillagePins_";

		/// <summary>
		/// The start of the key in the player's data that notes which of the pins put down in a world are cities', which
		/// get the city's icon (see CityMapIcon), followed by the world's ID
		/// </summary>
		private const string CityRecordPrefix = "kriona_VikingVillages_cityPins_";

		/// <summary>
		/// Seconds between looks at the loaded villages' names
		/// </summary>
		private const float CheckInterval = 2f;

		/// <summary>
		/// How far from where a village stands a pin can be and still be its, in meters
		/// </summary>
		private const float PinMatch = 1f;

		/// <summary>
		/// Seconds the ground where a pinned village stood has to stay loaded without its anchor before its pin is taken
		/// off, leaving time for the server to send what's there
		/// </summary>
		private const float GoneDelay = 30f;

		private static float nextCheck;

		/// <summary>
		/// The map, how many pins it had and the cities noted when the cities' pins were last given their icon
		/// </summary>
		private static Minimap restyledMap;
		private static int restyledCount;
		private static string restyledRecord;

		/// <summary>
		/// When the ground where each pinned village stood was first seen loaded without its anchor, by its village's key
		/// </summary>
		private static readonly Dictionary<string, float> missingSince = new Dictionary<string, float>();

		/// <summary>
		/// Gives the cities' pins their icon whenever the map's pins change, then every CheckInterval seconds puts back
		/// the pins taken off while the mod was off (see HideAll), then puts down, moves over or takes off the pins of the
		/// loaded villages whose names have changed since they were last pinned - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			Player player = Player.m_localPlayer;
			if (player == null || Minimap.instance == null || ZNet.instance == null || !ServerCheck.Active)
			{
				return;
			}
			RestyleCities(player);
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			PutBack(player);
			Dictionary<string, int> pinned = Read(player);
			HashSet<string> cities = ReadCities(player);
			bool citiesChanged = false;
			Vector3 at = player.transform.position;
			bool changed = false;
			foreach (Village village in Village.Loaded())
			{
				string key = Key(village.Farm);
				string name = VillageNames.Get(village);
				bool had = pinned.TryGetValue(key, out int was);
				if (village.IsCity() && cities.Add(key))
				{
					citiesChanged = true;
				}
				if (!had && !AroundPlayer(village, at))
				{
					continue;
				}
				if (name.Length == 0)
				{
					if (had)
					{
						TakeOff(village.Farm, was);
						pinned.Remove(key);
						changed = true;
					}
					continue;
				}
				int hash = name.GetStableHashCode();
				if (had && was == hash)
				{
					continue;
				}
				if (had)
				{
					TakeOff(village.Farm, was);
				}
				// A city's or village's map from a merchant pins it the same way, which is kept rather than doubled
				if (Find(key, hash) == null)
				{
					Minimap.PinData pin = Minimap.instance.AddPin(village.Farm, Minimap.PinType.Icon1, name, true, false);
					if (village.IsCity())
					{
						CityMapIcon.Apply(pin);
					}
				}
				pinned[key] = hash;
				changed = true;
			}
			if (TakeOffGone(pinned))
			{
				changed = true;
			}
			if (changed)
			{
				Write(player, pinned);
			}
			if (citiesChanged)
			{
				WriteCities(player, cities);
			}
		}

		/// <summary>
		/// Gives the Home pins of the cities noted in the player's data the city's icon (see CityMapIcon) - looking only
		/// when the map's pins or the cities noted have changed, so the pins the game loads from the player's map, or puts
		/// back after the mod was off, get it as soon as they're there
		/// </summary>
		/// <param name="player">The local player</param>
		private static void RestyleCities(Player player)
		{
			Minimap map = Minimap.instance;
			string record = (player.m_customData.TryGetValue(CityRecordKey(), out string value) ? value : "");
			if (map == restyledMap && map.m_pins.Count == restyledCount && record == restyledRecord)
			{
				return;
			}
			restyledMap = map;
			restyledCount = map.m_pins.Count;
			restyledRecord = record;
			HashSet<string> cities = ParseCities(record);
			if (cities.Count == 0)
			{
				return;
			}
			foreach (Minimap.PinData pin in map.m_pins)
			{
				if (pin.m_type == Minimap.PinType.Icon1 && cities.Contains(Key(pin.m_pos)))
				{
					CityMapIcon.Apply(pin);
				}
			}
		}

		/// <summary>
		/// Reads the keys of the pins noted in this world that are cities' from the player's data
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>The cities' keys (see Key)</returns>
		private static HashSet<string> ReadCities(Player player)
		{
			return(ParseCities(player.m_customData.TryGetValue(CityRecordKey(), out string value) ? value : ""));
		}

		/// <summary>
		/// Writes the keys of the pins noted in this world that are cities' to the player's data
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="cities">The cities' keys (see Key)</param>
		private static void WriteCities(Player player, HashSet<string> cities)
		{
			string value = FormatCities(cities);
			if (value.Length == 0)
			{
				player.m_customData.Remove(CityRecordKey());
				return;
			}
			player.m_customData[CityRecordKey()] = value;
		}

		/// <summary>
		/// Reads the cities' keys from how they're noted in the player's data - split by ";", leaving out empty ones
		/// </summary>
		/// <param name="value">The note (see FormatCities)</param>
		/// <returns>The cities' keys</returns>
		internal static HashSet<string> ParseCities(string value)
		{
			HashSet<string> cities = new HashSet<string>();
			foreach (string key in value.Split(';'))
			{
				if (key.Length > 0)
				{
					cities.Add(key);
				}
			}
			return(cities);
		}

		/// <summary>
		/// Writes the cities' keys the way they're noted in the player's data, in order so the note doesn't change while
		/// they don't
		/// </summary>
		/// <param name="cities">The cities' keys</param>
		/// <returns>The note, or "" when there are none</returns>
		internal static string FormatCities(HashSet<string> cities)
		{
			List<string> keys = new List<string>(cities);
			keys.Sort(System.StringComparer.Ordinal);
			return(string.Join(";", keys));
		}

		/// <summary>
		/// Makes the key in the player's data that notes which of the pins put down in this world are cities'
		/// </summary>
		/// <returns>The key</returns>
		private static string CityRecordKey()
		{
			return(CityRecordPrefix + ZNet.instance.GetWorldUID());
		}

		/// <summary>
		/// Checks whether a village is loaded around the player themselves - its farm or anchor in the zones the game keeps
		/// active around them, or them inside it - rather than run on their game from afar, like a portal's village set up
		/// in the background while they're at the portal's other end (see PortalVillageQueue). The game's own area is
		/// measured, since the areas run around other points count as the player's too (see AreaRunner.ExtendsArea)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="at">Where the player stands</param>
		/// <returns>True when it is</returns>
		private static bool AroundPlayer(Village village, Vector3 at)
		{
			return(AreaRunner.InGameArea(ZoneSystem.GetZone(at), village.Farm) || village.Contains(at));
		}

		/// <summary>
		/// Takes off the pins of villages that are gone - disbanded while this player was away - once the ground where one
		/// stood has stayed loaded with no anchor there for GoneDelay seconds
		/// </summary>
		/// <param name="pinned">The hash of the name each pin was put down with, by its village's key</param>
		/// <returns>True when any was taken off</returns>
		private static bool TakeOffGone(Dictionary<string, int> pinned)
		{
			if (ZNetScene.instance == null)
			{
				return(false);
			}
			HashSet<string> anchors = new HashSet<string>();
			foreach (ZDO zdo in ZNetScene.instance.m_instances.Keys)
			{
				if (zdo != null && Village.IsAnchorPrefab(zdo.GetPrefab()))
				{
					anchors.Add(Key(zdo.GetPosition()));
				}
			}
			List<string> gone = new List<string>();
			foreach (KeyValuePair<string, int> entry in pinned)
			{
				if (anchors.Contains(entry.Key) || !Spot(entry.Key, out Vector3 spot) || !ZNetScene.instance.IsAreaReady(spot))
				{
					missingSince.Remove(entry.Key);
					continue;
				}
				if (!missingSince.TryGetValue(entry.Key, out float since))
				{
					missingSince[entry.Key] = Time.time;
				}
				else if (Time.time - since >= GoneDelay)
				{
					gone.Add(entry.Key);
				}
			}
			foreach (string key in gone)
			{
				Minimap.PinData pin = Find(key, pinned[key]);
				if (pin != null)
				{
					Minimap.instance.RemovePin(pin);
				}
				pinned.Remove(key);
				missingSince.Remove(key);
			}
			return(gone.Count > 0);
		}

		/// <summary>
		/// Notes the pin put down for a village or city from its map the player bought, so it's kept on their map the way
		/// one put down as it loads is, with the city's icon for a city
		/// </summary>
		/// <param name="place">Where the village's farm or the city's anchor stands</param>
		/// <param name="name">The pin's name</param>
		/// <param name="city">Whether it's a city's</param>
		public static void Note(Vector3 place, string name, bool city)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null)
			{
				return;
			}
			Dictionary<string, int> pinned = Read(player);
			pinned[Key(place)] = name.GetStableHashCode();
			Write(player, pinned);
			if (!city)
			{
				return;
			}
			HashSet<string> cities = ReadCities(player);
			if (cities.Add(Key(place)))
			{
				WriteCities(player, cities);
			}
		}

		/// <summary>
		/// Checks whether a pin on the local player's map is one put down for a village or city, which the player can't
		/// take off themselves
		/// </summary>
		/// <param name="pin">The pin</param>
		/// <returns>True when it is</returns>
		public static bool Keeps(Minimap.PinData pin)
		{
			Player player = Player.m_localPlayer;
			if (pin == null || player == null || ZNet.instance == null)
			{
				return(false);
			}
			return(Keeps(pin, Read(player)));
		}

		/// <summary>
		/// Checks whether a pin is one noted as put down for a village or city
		/// </summary>
		/// <param name="pin">The pin</param>
		/// <param name="pinned">The hash of the name each pin was put down with, by its village's key</param>
		/// <returns>True when it is</returns>
		private static bool Keeps(Minimap.PinData pin, Dictionary<string, int> pinned)
		{
			return(pin.m_type == Minimap.PinType.Icon1 && pinned.TryGetValue(Key(pin.m_pos), out int name) && name == pin.m_name.GetStableHashCode());
		}

		/// <summary>
		/// Finds the pin the player would take off at a point leaving out those put down for villages and cities - the
		/// nearest one shown on the map, the way Minimap.GetClosestPin finds it
		/// </summary>
		/// <param name="map">The map</param>
		/// <param name="pos">The point</param>
		/// <param name="radius">How far from it the pin can be</param>
		/// <returns>The pin, or null when there's none</returns>
		public static Minimap.PinData ClosestRemovable(Minimap map, Vector3 pos, float radius)
		{
			Player player = Player.m_localPlayer;
			Dictionary<string, int> pinned = ((player != null && ZNet.instance != null) ? Read(player) : new Dictionary<string, int>());
			Minimap.PinData closest = null;
			float closestDistance = float.MaxValue;
			foreach (Minimap.PinData pin in map.m_pins)
			{
				if (!pin.m_save || pin.m_uiElement == null || !pin.m_uiElement.gameObject.activeInHierarchy || Keeps(pin, pinned))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(pos, pin.m_pos);
				if (distance < radius && distance < closestDistance)
				{
					closest = pin;
					closestDistance = distance;
				}
			}
			return(closest);
		}

		/// <summary>
		/// Takes the pins put down for villages off the local player's map, for when the mod is turned off or the player
		/// joins a world while it's off - noting each in the player's data for the world, so it's put back once the mod
		/// is on again (see PutBack), even after the game was closed meanwhile
		/// </summary>
		public static void HideAll()
		{
			Player player = Player.m_localPlayer;
			if (player == null || Minimap.instance == null || ZNet.instance == null)
			{
				return;
			}
			List<KeyValuePair<Vector3, string>> hidden = ParseHidden(player.m_customData.TryGetValue(HiddenKey(), out string value) ? value : "");
			bool changed = false;
			foreach (KeyValuePair<string, int> entry in Read(player))
			{
				Minimap.PinData pin = Find(entry.Key, entry.Value);
				if (pin != null)
				{
					hidden.Add(new KeyValuePair<Vector3, string>(pin.m_pos, pin.m_name));
					Minimap.instance.RemovePin(pin);
					changed = true;
				}
			}
			if (changed)
			{
				player.m_customData[HiddenKey()] = FormatHidden(hidden);
			}
		}

		/// <summary>
		/// Puts the pins taken off as the mod was turned off back on the local player's map
		/// </summary>
		/// <param name="player">The local player</param>
		private static void PutBack(Player player)
		{
			if (!player.m_customData.TryGetValue(HiddenKey(), out string value))
			{
				return;
			}
			player.m_customData.Remove(HiddenKey());
			foreach (KeyValuePair<Vector3, string> pin in ParseHidden(value))
			{
				if (!Minimap.instance.m_pins.Exists((Minimap.PinData candidate) => candidate.m_type == Minimap.PinType.Icon1 && Utils.DistanceXZ(candidate.m_pos, pin.Key) <= PinMatch && candidate.m_name == pin.Value))
				{
					Minimap.instance.AddPin(pin.Key, Minimap.PinType.Icon1, pin.Value, true, false);
				}
			}
		}

		/// <summary>
		/// Finds the Home pin put down for a village on the map, by its key and the hash of its name
		/// </summary>
		/// <param name="key">The village's key (see Key)</param>
		/// <param name="name">The hash of the name it was put down with</param>
		/// <returns>The pin, or null when it's not there</returns>
		private static Minimap.PinData Find(string key, int name)
		{
			return(Minimap.instance.m_pins.Find((Minimap.PinData candidate) => candidate.m_type == Minimap.PinType.Icon1 && Key(candidate.m_pos) == key && candidate.m_name.GetStableHashCode() == name));
		}

		/// <summary>
		/// Reads the pins taken off as the mod was turned off from how they're noted in the player's data - one a line,
		/// its x, y and z split by ";" and then its name, which may hold anything but a line break - leaving out any line
		/// that doesn't read
		/// </summary>
		/// <param name="value">The note (see FormatHidden)</param>
		/// <returns>Where each pin stood and its name</returns>
		internal static List<KeyValuePair<Vector3, string>> ParseHidden(string value)
		{
			List<KeyValuePair<Vector3, string>> pins = new List<KeyValuePair<Vector3, string>>();
			foreach (string line in value.Split('\n'))
			{
				string[] parts = line.Split(new[] { ';' }, 4);
				if (parts.Length == 4 && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) && float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z) && parts[3].Length > 0)
				{
					pins.Add(new KeyValuePair<Vector3, string>(new Vector3(x, y, z), parts[3]));
				}
			}
			return(pins);
		}

		/// <summary>
		/// Writes the pins taken off as the mod was turned off the way they're noted in the player's data
		/// </summary>
		/// <param name="pins">Where each pin stood and its name</param>
		/// <returns>The note</returns>
		internal static string FormatHidden(List<KeyValuePair<Vector3, string>> pins)
		{
			List<string> lines = new List<string>();
			foreach (KeyValuePair<Vector3, string> pin in pins)
			{
				string name = pin.Value.Replace("\r", " ").Replace("\n", " ");
				lines.Add(pin.Key.x.ToString("R", CultureInfo.InvariantCulture) + ";" + pin.Key.y.ToString("R", CultureInfo.InvariantCulture) + ";" + pin.Key.z.ToString("R", CultureInfo.InvariantCulture) + ";" + name);
			}
			return(string.Join("\n", lines));
		}

		/// <summary>
		/// Makes the key in the player's data that notes the pins taken off in this world as the mod was turned off
		/// </summary>
		/// <returns>The key</returns>
		private static string HiddenKey()
		{
			return(HiddenPrefix + ZNet.instance.GetWorldUID());
		}

		/// <summary>
		/// Takes a village's pin off the local player's map as it's disbanded
		/// </summary>
		/// <param name="village">The village</param>
		public static void Forget(Village village)
		{
			Player player = Player.m_localPlayer;
			if (player == null || Minimap.instance == null || ZNet.instance == null)
			{
				return;
			}
			Dictionary<string, int> pinned = Read(player);
			string key = Key(village.Farm);
			if (!pinned.TryGetValue(key, out int was))
			{
				return;
			}
			TakeOff(village.Farm, was);
			pinned.Remove(key);
			Write(player, pinned);
		}

		/// <summary>
		/// Takes the Home pin put down for a village off the map, when it's still there
		/// </summary>
		/// <param name="farm">Where the village stands</param>
		/// <param name="name">The hash of the name it was put down with</param>
		private static void TakeOff(Vector3 farm, int name)
		{
			Minimap.PinData pin = Minimap.instance.m_pins.Find((Minimap.PinData candidate) => candidate.m_type == Minimap.PinType.Icon1 && Utils.DistanceXZ(candidate.m_pos, farm) <= PinMatch && candidate.m_name.GetStableHashCode() == name);
			if (pin != null)
			{
				Minimap.instance.RemovePin(pin);
			}
		}

		/// <summary>
		/// Makes the key a village's pin is noted by - where it stands, to the meter
		/// </summary>
		/// <param name="farm">Where the village stands</param>
		/// <returns>The key</returns>
		internal static string Key(Vector3 farm)
		{
			return(Mathf.RoundToInt(farm.x) + "," + Mathf.RoundToInt(farm.z));
		}

		/// <summary>
		/// Reads where a village stands back from the key its pin is noted by, to the meter and at height 0
		/// </summary>
		/// <param name="key">The key (see Key)</param>
		/// <param name="spot">Where the village stands</param>
		/// <returns>True when the key reads</returns>
		internal static bool Spot(string key, out Vector3 spot)
		{
			spot = Vector3.zero;
			string[] parts = key.Split(',');
			if (parts.Length != 2 || !int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int z))
			{
				return(false);
			}
			spot = new Vector3(x, 0f, z);
			return(true);
		}

		/// <summary>
		/// Reads the pins put down in this world from the player's data
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>The hash of the name each was put down with, by its village's key</returns>
		private static Dictionary<string, int> Read(Player player)
		{
			if (!player.m_customData.TryGetValue(RecordKey(), out string value))
			{
				return(new Dictionary<string, int>());
			}
			return(Parse(value));
		}

		/// <summary>
		/// Writes the pins put down in this world to the player's data
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="pinned">The hash of the name each was put down with, by its village's key</param>
		private static void Write(Player player, Dictionary<string, int> pinned)
		{
			string value = Format(pinned);
			if (value.Length == 0)
			{
				player.m_customData.Remove(RecordKey());
				return;
			}
			player.m_customData[RecordKey()] = value;
		}

		/// <summary>
		/// Reads the pins put down from how they're noted in the player's data - "key=hash" entries split by ";",
		/// leaving out any entry with no key or no hash, the last of the same key kept
		/// </summary>
		/// <param name="value">The note (see Format)</param>
		/// <returns>The hash of the name each was put down with, by its village's key</returns>
		internal static Dictionary<string, int> Parse(string value)
		{
			Dictionary<string, int> pinned = new Dictionary<string, int>();
			foreach (string entry in value.Split(';'))
			{
				int split = entry.LastIndexOf('=');
				if (split > 0 && int.TryParse(entry.Substring(split + 1), out int hash))
				{
					pinned[entry.Substring(0, split)] = hash;
				}
			}
			return(pinned);
		}

		/// <summary>
		/// Writes the pins put down the way they're noted in the player's data
		/// </summary>
		/// <param name="pinned">The hash of the name each was put down with, by its village's key</param>
		/// <returns>The note, or "" when there are none</returns>
		internal static string Format(Dictionary<string, int> pinned)
		{
			List<string> entries = new List<string>();
			foreach (KeyValuePair<string, int> entry in pinned)
			{
				entries.Add(entry.Key + "=" + entry.Value);
			}
			return(string.Join(";", entries));
		}

		/// <summary>
		/// Makes the key in the player's data that notes the pins put down in this world
		/// </summary>
		/// <returns>The key</returns>
		private static string RecordKey()
		{
			return(RecordPrefix + ZNet.instance.GetWorldUID());
		}
	}
}
