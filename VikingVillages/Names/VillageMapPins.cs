using System.Collections.Generic;
using System.Globalization;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts a Home pin with a village's name on the local player's map, where its farm or anchor stands, once the village
	/// has a name and is loaded around them - moved over to the new name when it's renamed, and taken off when its name
	/// is taken away or it's disbanded
	/// </summary>
	/// <remarks>
	/// The pins put down are noted in the player's own data for each world, by where the village stands and its name,
	/// so a pin the player takes off themselves stays off until the village is renamed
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
		/// Seconds between looks at the loaded villages' names
		/// </summary>
		private const float CheckInterval = 2f;

		/// <summary>
		/// How far from where a village stands a pin can be and still be its, in meters
		/// </summary>
		private const float PinMatch = 1f;

		private static float nextCheck;

		/// <summary>
		/// Puts back the pins taken off while the mod was off (see HideAll), then puts down, moves over or takes off the
		/// pins of the loaded villages whose names have changed since they were last pinned - call it from the plugin's
		/// Update
		/// </summary>
		public static void Update()
		{
			Player player = Player.m_localPlayer;
			if (Time.time < nextCheck || player == null || Minimap.instance == null || ZNet.instance == null || !ServerCheck.Active)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			PutBack(player);
			Dictionary<string, int> pinned = Read(player);
			bool changed = false;
			foreach (Village village in Village.Loaded())
			{
				string key = Key(village.Farm);
				string name = VillageNames.Get(village);
				bool had = pinned.TryGetValue(key, out int was);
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
				// A city's map from a merchant pins it the same way, which is kept rather than doubled
				if (Find(key, hash) == null)
				{
					Minimap.instance.AddPin(village.Farm, Minimap.PinType.Icon1, name, true, false);
				}
				pinned[key] = hash;
				changed = true;
			}
			if (changed)
			{
				Write(player, pinned);
			}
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
