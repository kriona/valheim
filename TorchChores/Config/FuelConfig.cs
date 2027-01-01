using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using Kriona.Shared;
using UnityEngine;

namespace TorchChores.Config
{
	/// <summary>
	/// The mod's config file - whether the mod is on (see ModSwitch), the fuel chest key, the interval, the range,
	/// whether filling shows a message and plays its effects, whether candles can be refilled and whether shield generators,
	/// ballistas and hot tubs are filled, then one "Prefab = true/false ## Name" line for each kind of fire that takes fuel, saying whether fuel
	/// chests fill it
	/// </summary>
	/// <remarks>
	/// BepInEx's config format can't hold a line per prefab with its name after it, so the mod keeps its own file. The
	/// file is read when the plugin starts, read and written back when a world's ZNetScene starts, adding every kind of
	/// fire the game knows about, including ones other mods add, and read again whenever it is saved. Lines for fires
	/// that aren't loaded are kept, with the name the file gives them, so their values survive a mod being removed
	/// for a while
	///
	/// Every setting and fire line is also mirrored as an entry in the plugin's BepInEx config, so Configuration
	/// Manager can list and change them, and a change made there is written to this file
	/// </remarks>
	internal static class FuelConfig
	{
		private const string FileName = Plugin.PluginGuid + ".cfg";
		private const string GeneralSection = "1 - General";
		private const string FiresSection = "2 - Fires";

		private const string FuelChestKeyKey = "Fuel Chest Key";
		private const string IntervalKey = "Interval";
		private const string RangeKey = "Range";
		private const string FillMessagesKey = "Fill Messages";
		private const string FillEffectsKey = "Fill Effects";
		private const string RefillCandlesKey = "Refill Candles";
		private const string FillShieldsKey = "Fill Shield Generators";
		private const string FillBallistasKey = "Fill Ballistas";
		private const string FillHotTubsKey = "Fill Hot Tubs";

		private const KeyCode DefaultFuelChestKey = KeyCode.U;
		private const float DefaultInterval = 10f;
		private const float MinInterval = 1f;
		private const float MaxInterval = 600f;
		private const float DefaultRange = 0f;
		private const float MaxRange = 1000f;
		private const bool DefaultFillMessages = true;
		private const bool DefaultFillEffects = true;
		private const bool DefaultRefillCandles = false;
		private const bool DefaultFillShields = false;
		private const bool DefaultFillBallistas = false;
		private const bool DefaultFillHotTubs = false;

		private static readonly string[] header =
		{
			"## " + Plugin.PluginName,
			"## Changes take effect as soon as this file is saved; you don't need to restart Valheim or rejoin the world",
			"",
		};

		private static readonly string[] fireHeader =
		{
			"",
			"## Each fire line is: Prefab = true/false ## Name in game",
			"## true lets fuel chests fill that kind of fire, and false leaves it alone",
			"",
		};

		private static readonly string fuelChestKeyNote = "Key to press while looking at a chest to make it a fuel chest or stop it being one, a Unity KeyCode name with any modifiers before it like LeftControl + U, None to turn the key off, default " + DefaultFuelChestKey;
		private static readonly string intervalNote = "Seconds between each round of filling, from " + MinInterval + " to " + MaxInterval + ", default " + DefaultInterval;
		private static readonly string rangeNote = "Meters from a fuel chest the fires it fills can be, from 0 (every fire loaded around you) to " + MaxRange + ", default " + DefaultRange;
		private static readonly string fillMessagesNote = "true shows a message in the top left each time a fire is filled from a fuel chest, default " + FormatBool(DefaultFillMessages);
		private static readonly string fillEffectsNote = "true plays the sound and flare of fuel going into a fire at each fire filled from a fuel chest, default " + FormatBool(DefaultFillEffects);
		private static readonly string refillCandlesNote = "true lets resin candles be refilled with resin, by hand and from fuel chests, which the game doesn't allow, default " + FormatBool(DefaultRefillCandles);
		private static readonly string fillShieldsNote = "true lets fuel chests fill shield generators with bone fragments or charred bones, default " + FormatBool(DefaultFillShields);
		private static readonly string fillBallistasNote = "true lets fuel chests fill ballistas players built with bolts - more of the kind already loaded, or for an empty one the kind it last held if there is any, default " + FormatBool(DefaultFillBallistas);
		private static readonly string fillHotTubsNote = "true lets fuel chests fill hot tubs with wood, default " + FormatBool(DefaultFillHotTubs);

		/// <summary>
		/// The key that makes a chest a fuel chest or stops it being one, KeyCode.None for none
		/// </summary>
		public static KeyCode FuelChestMainKey { get; private set; } = DefaultFuelChestKey;

		/// <summary>
		/// The keys held with FuelChestMainKey
		/// </summary>
		public static KeyCode[] FuelChestModifiers { get; private set; } = new KeyCode[0];

		/// <summary>
		/// Seconds between each round of filling
		/// </summary>
		public static float Interval { get; private set; } = DefaultInterval;

		/// <summary>
		/// Meters from a fuel chest the fires it fills can be, 0 for every loaded fire
		/// </summary>
		public static float Range { get; private set; } = DefaultRange;

		/// <summary>
		/// Whether a message in the top left shows each fire filled
		/// </summary>
		public static bool FillMessages { get; private set; } = DefaultFillMessages;

		/// <summary>
		/// Whether the sound and flare of fuel going in play at each fire filled
		/// </summary>
		public static bool FillEffects { get; private set; } = DefaultFillEffects;

		/// <summary>
		/// Whether candles and other lights the game doesn't let a player refill can be refilled (see Candles)
		/// </summary>
		public static bool RefillCandles { get; private set; } = DefaultRefillCandles;

		/// <summary>
		/// Whether fuel chests fill shield generators
		/// </summary>
		public static bool FillShields { get; private set; } = DefaultFillShields;

		/// <summary>
		/// Whether fuel chests fill the ballistas players built
		/// </summary>
		public static bool FillBallistas { get; private set; } = DefaultFillBallistas;

		/// <summary>
		/// Whether fuel chests fill hot tubs
		/// </summary>
		public static bool FillHotTubs { get; private set; } = DefaultFillHotTubs;

		/// <summary>
		/// Each fire line's value, by the hash of its prefab name as a fire's ZDO keeps it
		/// </summary>
		private static readonly Dictionary<int, bool> fireStates = new Dictionary<int, bool>();

		/// <summary>
		/// Display name by prefab name for every fire line, as last read
		/// </summary>
		private static SortedDictionary<string, string> fireNames = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// Each fire line's value by prefab name, as last read
		/// </summary>
		private static Dictionary<string, bool> fireLines = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

		private static ConfigMirror mirror;
		private static ConfigEntry<bool> enabledEntry;
		private static ConfigEntry<KeyboardShortcut> fuelChestKeyEntry;
		private static ConfigEntry<float> intervalEntry;
		private static ConfigEntry<float> rangeEntry;
		private static ConfigEntry<bool> fillMessagesEntry;
		private static ConfigEntry<bool> fillEffectsEntry;
		private static ConfigEntry<bool> refillCandlesEntry;
		private static ConfigEntry<bool> fillShieldsEntry;
		private static ConfigEntry<bool> fillBallistasEntry;
		private static ConfigEntry<bool> fillHotTubsEntry;

		/// <summary>
		/// The entry of each fire line, by prefab name
		/// </summary>
		private static readonly Dictionary<string, ConfigEntry<bool>> fireEntries = new Dictionary<string, ConfigEntry<bool>>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The config file's full path
		/// </summary>
		public static string FilePath => Path.Combine(Paths.ConfigPath, FileName);

		/// <summary>
		/// The fuel chest key as Configuration Manager and the hover text show it
		/// </summary>
		public static KeyboardShortcut FuelChestKey => new KeyboardShortcut(FuelChestMainKey, FuelChestModifiers);

		/// <summary>
		/// Starts mirroring the file as entries in the plugin's BepInEx config and reads it, without writing it - it's
		/// written once a world loads and the fires are known
		/// </summary>
		/// <param name="file">The plugin's BepInEx config</param>
		public static void Init(ConfigFile file)
		{
			mirror = new ConfigMirror(file, OnEntryChanged);
			int order = 100;
			enabledEntry = mirror.Bind(ModSwitch.Section, ModSwitch.Key, true, ModSwitch.Description, null, null, null);
			fuelChestKeyEntry = mirror.Bind(GeneralSection, FuelChestKeyKey, new KeyboardShortcut(DefaultFuelChestKey), fuelChestKeyNote, null, order--, null);
			intervalEntry = mirror.Bind(GeneralSection, IntervalKey, DefaultInterval, intervalNote, new AcceptableValueRange<float>(MinInterval, MaxInterval), order--, null);
			rangeEntry = mirror.Bind(GeneralSection, RangeKey, DefaultRange, rangeNote, new AcceptableValueRange<float>(0f, MaxRange), order--, null);
			fillMessagesEntry = mirror.Bind(GeneralSection, FillMessagesKey, DefaultFillMessages, fillMessagesNote, null, order--, null);
			fillEffectsEntry = mirror.Bind(GeneralSection, FillEffectsKey, DefaultFillEffects, fillEffectsNote, null, order--, null);
			refillCandlesEntry = mirror.Bind(GeneralSection, RefillCandlesKey, DefaultRefillCandles, refillCandlesNote, null, order--, null);
			fillShieldsEntry = mirror.Bind(GeneralSection, FillShieldsKey, DefaultFillShields, fillShieldsNote, null, order--, null);
			fillBallistasEntry = mirror.Bind(GeneralSection, FillBallistasKey, DefaultFillBallistas, fillBallistasNote, null, order--, null);
			fillHotTubsEntry = mirror.Bind(GeneralSection, FillHotTubsKey, DefaultFillHotTubs, fillHotTubsNote, null, order--, null);
			Reload();
		}

		/// <summary>
		/// Whether fuel chests fill a kind of fire
		/// </summary>
		/// <param name="prefabHash">The hash of the fire's prefab name, as its ZDO keeps it</param>
		/// <returns>The kind's line, or true when the file has no line for it</returns>
		public static bool ShouldFill(int prefabHash)
		{
			return(!fireStates.TryGetValue(prefabHash, out bool state) || state);
		}

		/// <summary>
		/// Reads the config file again once it has been saved, without writing it back
		/// </summary>
		/// <remarks>
		/// The file can be shared - by a dedicated server and the game whose config folder it links to, say - and a
		/// reload that wrote its own version back could have the other copy read it and write its own in turn, over and
		/// over. The file gets any new fires the next time a world loads
		/// </remarks>
		public static void Reload()
		{
			if (ZNetScene.instance != null)
			{
				Load(ZNetScene.instance, false);
			}
			else
			{
				Load(null, false);
			}
		}

		/// <summary>
		/// Reads the config file, adds a line for every kind of fire the scene's prefabs have that it doesn't list yet
		/// and writes it back
		/// </summary>
		/// <param name="scene">The scene holding the prefab list</param>
		public static void Load(ZNetScene scene)
		{
			Load(scene, true);
		}

		/// <summary>
		/// Reads the config file and the kinds of fire in the scene's prefabs, writing it back when asked
		/// </summary>
		/// <param name="scene">The scene holding the prefab list, or null to take the fire lines from the file alone</param>
		/// <param name="write">Whether to write the file back with what was added</param>
		private static void Load(ZNetScene scene, bool write)
		{
			Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, string> notes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			string path = FilePath;
			try
			{
				if (File.Exists(path))
				{
					ConfigText.Read(File.ReadAllLines(path), values, notes);
				}
			}
			catch (IOException e)
			{
				Plugin.Log.LogWarning("Couldn't read " + path + ": " + e.Message);
				return;
			}
			if (scene != null)
			{
				Fuel.Candles.Scan(scene);
			}
			LoadSettings(values);
			SortedDictionary<string, string> names = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			if (scene != null)
			{
				foreach (GameObject prefab in scene.m_prefabs)
				{
					string name = GetFireName(prefab);
					if (name != null)
					{
						names[prefab.name] = name;
					}
				}
			}
			foreach (string key in values.Keys)
			{
				if (!IsSettingKey(key) && !names.ContainsKey(key))
				{
					names[key] = (notes.TryGetValue(key, out string note) ? note : "");
				}
			}
			Dictionary<string, bool> lines = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
			foreach (string key in names.Keys)
			{
				lines[key] = GetFireLine(values, key);
			}
			SetFires(names, lines);
			if (write)
			{
				Write(ModSwitch.IsOn);
			}
			SyncEntries();
		}

		/// <summary>
		/// Takes whether the mod is on, the fuel chest key, the interval, the range, the message and effects settings,
		/// whether candles can be refilled and whether shield generators, ballistas and hot tubs are filled from the file,
		/// keeping the default of any that's missing or can't be read
		/// </summary>
		/// <param name="values">Value text by key, as read from the file</param>
		private static void LoadSettings(Dictionary<string, string> values)
		{
			KeyCode mainKey = DefaultFuelChestKey;
			KeyCode[] modifiers = new KeyCode[0];
			ModSwitch.Set(ReadBool(values, ModSwitch.Key, true));
			if (values.TryGetValue(FuelChestKeyKey, out string keyText) && !ConfigText.TryParseKey(keyText, out mainKey, out modifiers))
			{
				Plugin.Log.LogWarning("Couldn't read " + FuelChestKeyKey + " = " + keyText + ", using " + DefaultFuelChestKey);
				mainKey = DefaultFuelChestKey;
				modifiers = new KeyCode[0];
			}
			FuelChestMainKey = mainKey;
			FuelChestModifiers = modifiers;
			Interval = ReadFloat(values, IntervalKey, DefaultInterval, MinInterval, MaxInterval);
			Range = ReadFloat(values, RangeKey, DefaultRange, 0f, MaxRange);
			FillMessages = ReadBool(values, FillMessagesKey, DefaultFillMessages);
			FillEffects = ReadBool(values, FillEffectsKey, DefaultFillEffects);
			RefillCandles = ReadBool(values, RefillCandlesKey, DefaultRefillCandles);
			FillShields = ReadBool(values, FillShieldsKey, DefaultFillShields);
			FillBallistas = ReadBool(values, FillBallistasKey, DefaultFillBallistas);
			FillHotTubs = ReadBool(values, FillHotTubsKey, DefaultFillHotTubs);
			Fuel.Candles.Apply();
		}

		/// <summary>
		/// Reads a true or false setting
		/// </summary>
		/// <param name="values">Value text by key, as read from the file</param>
		/// <param name="key">The setting's key</param>
		/// <param name="defaultValue">The setting's default, used when it's missing or can't be read</param>
		/// <returns>The setting's value</returns>
		private static bool ReadBool(Dictionary<string, string> values, string key, bool defaultValue)
		{
			if (!values.TryGetValue(key, out string text))
			{
				return(defaultValue);
			}
			if (!ConfigText.TryParseBool(text, out bool value))
			{
				Plugin.Log.LogWarning("Couldn't read " + key + " = " + text + ", using " + FormatBool(defaultValue));
				return(defaultValue);
			}
			return(value);
		}

		/// <summary>
		/// Writes true or false the way the file holds it
		/// </summary>
		/// <param name="value">The value</param>
		/// <returns>"true" or "false"</returns>
		private static string FormatBool(bool value)
		{
			return(value ? "true" : "false");
		}

		/// <summary>
		/// Reads a number setting, keeping it within its range
		/// </summary>
		/// <param name="values">Value text by key, as read from the file</param>
		/// <param name="key">The setting's key</param>
		/// <param name="defaultValue">The setting's default, used when it's missing or can't be read</param>
		/// <param name="min">The lowest it can be</param>
		/// <param name="max">The highest it can be</param>
		/// <returns>The setting's value</returns>
		private static float ReadFloat(Dictionary<string, string> values, string key, float defaultValue, float min, float max)
		{
			if (!values.TryGetValue(key, out string text))
			{
				return(defaultValue);
			}
			if (!ConfigText.TryParseFloat(text, min, max, out float value))
			{
				Plugin.Log.LogWarning("Couldn't read " + key + " = " + text + ", using " + ConfigText.FormatFloat(defaultValue));
				return(defaultValue);
			}
			return(value);
		}

		/// <summary>
		/// The value of a fire's line, or true when the file has no line for it
		/// </summary>
		/// <param name="values">Value text by key, as read from the file</param>
		/// <param name="key">The fire's prefab name</param>
		/// <returns>Whether fuel chests fill it</returns>
		private static bool GetFireLine(Dictionary<string, string> values, string key)
		{
			if (!values.TryGetValue(key, out string text))
			{
				return(true);
			}
			if (!ConfigText.TryParseBool(text, out bool value))
			{
				Plugin.Log.LogWarning("Couldn't read " + key + " = " + text + ", using true");
				return(true);
			}
			return(value);
		}

		/// <summary>
		/// Whether a key in the file is one of the settings rather than a fire line
		/// </summary>
		/// <param name="key">The key</param>
		/// <returns>True for a setting's key</returns>
		private static bool IsSettingKey(string key)
		{
			return(key.Equals(ModSwitch.Key, StringComparison.OrdinalIgnoreCase) || key.Equals(FuelChestKeyKey, StringComparison.OrdinalIgnoreCase) || key.Equals(IntervalKey, StringComparison.OrdinalIgnoreCase) || key.Equals(RangeKey, StringComparison.OrdinalIgnoreCase) || key.Equals(FillMessagesKey, StringComparison.OrdinalIgnoreCase) || key.Equals(FillEffectsKey, StringComparison.OrdinalIgnoreCase) || key.Equals(RefillCandlesKey, StringComparison.OrdinalIgnoreCase) || key.Equals(FillShieldsKey, StringComparison.OrdinalIgnoreCase) || key.Equals(FillBallistasKey, StringComparison.OrdinalIgnoreCase) || key.Equals(FillHotTubsKey, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// The name in game of the fire on a prefab, when it's a fire that takes fuel - or a candle, which fuel chests fill
		/// while Refill Candles is on (see Candles)
		/// </summary>
		/// <param name="prefab">A prefab from the scene</param>
		/// <returns>The name, or null when the prefab has no fire that takes fuel</returns>
		private static string GetFireName(GameObject prefab)
		{
			if (prefab == null)
			{
				return(null);
			}
			Fireplace fire = prefab.GetComponentInChildren<Fireplace>(true);
			if (fire == null || (!Fuel.Refuel.TakesFuel(fire) && !Fuel.Candles.IsCandle(prefab.name)))
			{
				return(null);
			}
			Piece piece = prefab.GetComponent<Piece>();
			string token = ((piece != null) ? piece.m_name : fire.m_name);
			return(ConfigText.Clean((Localization.instance != null) ? Localization.instance.Localize(token) : token));
		}

		/// <summary>
		/// Takes the fire lines into the values used for filling
		/// </summary>
		/// <param name="names">Display name by prefab name</param>
		/// <param name="lines">Value by prefab name</param>
		private static void SetFires(SortedDictionary<string, string> names, Dictionary<string, bool> lines)
		{
			fireNames = names;
			fireLines = lines;
			fireStates.Clear();
			foreach (KeyValuePair<string, bool> line in lines)
			{
				fireStates[line.Key.GetStableHashCode()] = line.Value;
			}
		}

		/// <summary>
		/// Gives the entries the values just read, binding entries for new fire lines and removing those of lines that
		/// are gone, without writing the file
		/// </summary>
		private static void SyncEntries()
		{
			if (mirror == null)
			{
				return;
			}
			mirror.Sync(() =>
			{
				enabledEntry.Value = ModSwitch.IsOn;
				fuelChestKeyEntry.Value = FuelChestKey;
				intervalEntry.Value = Interval;
				rangeEntry.Value = Range;
				fillMessagesEntry.Value = FillMessages;
				fillEffectsEntry.Value = FillEffects;
				refillCandlesEntry.Value = RefillCandles;
				fillShieldsEntry.Value = FillShields;
				fillBallistasEntry.Value = FillBallistas;
				fillHotTubsEntry.Value = FillHotTubs;
				HashSet<string> listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (KeyValuePair<string, string> fire in fireNames)
				{
					if (SetFireEntry(fire.Key, fire.Value, fireLines[fire.Key]))
					{
						listed.Add(fire.Key);
					}
				}
				List<string> gone = new List<string>();
				foreach (KeyValuePair<string, ConfigEntry<bool>> entry in fireEntries)
				{
					if (!listed.Contains(entry.Key))
					{
						mirror.Remove(entry.Value);
						gone.Add(entry.Key);
					}
				}
				foreach (string key in gone)
				{
					fireEntries.Remove(key);
				}
			});
		}

		/// <summary>
		/// Gives a fire line's entry its value and name, binding it the first time
		/// </summary>
		/// <param name="key">The fire's prefab name</param>
		/// <param name="displayName">The name in game, or blank when it isn't known</param>
		/// <param name="value">The line's value</param>
		/// <returns>Whether the line has an entry</returns>
		private static bool SetFireEntry(string key, string displayName, bool value)
		{
			string entryName = StateEntries.GetEntryName(key, displayName);
			if (!fireEntries.TryGetValue(key, out ConfigEntry<bool> entry))
			{
				try
				{
					entry = mirror.Bind(FiresSection, key, true, "Prefab " + key + " - true lets fuel chests fill it, and false leaves it alone", null, null, entryName);
				}
				catch (ArgumentException)
				{
					// A modded prefab's name might hold a character BepInEx doesn't allow in a key
					return(false);
				}
				fireEntries[key] = entry;
			}
			else
			{
				ConfigMirror.SetDisplayName(entry, entryName);
			}
			entry.Value = value;
			return(true);
		}

		/// <summary>
		/// Takes the values of the entries after one is changed in Configuration Manager and writes them to the file
		/// </summary>
		private static void OnEntryChanged()
		{
			KeyboardShortcut shortcut = fuelChestKeyEntry.Value;
			FuelChestMainKey = shortcut.MainKey;
			FuelChestModifiers = new List<KeyCode>(shortcut.Modifiers).ToArray();
			Interval = Mathf.Clamp(intervalEntry.Value, MinInterval, MaxInterval);
			Range = Mathf.Clamp(rangeEntry.Value, 0f, MaxRange);
			FillMessages = fillMessagesEntry.Value;
			FillEffects = fillEffectsEntry.Value;
			RefillCandles = refillCandlesEntry.Value;
			FillShields = fillShieldsEntry.Value;
			FillBallistas = fillBallistasEntry.Value;
			FillHotTubs = fillHotTubsEntry.Value;
			Fuel.Candles.Apply();
			Dictionary<string, bool> lines = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
			foreach (string key in fireNames.Keys)
			{
				lines[key] = (fireEntries.TryGetValue(key, out ConfigEntry<bool> entry) ? entry.Value : fireLines[key]);
			}
			SetFires(fireNames, lines);
			bool on = enabledEntry.Value;
			Write(on);
			Plugin.Watcher?.Remember();
			ModSwitch.Set(on);
		}

		/// <summary>
		/// Writes the settings and one line per fire, leaving the file untouched when nothing has changed
		/// </summary>
		/// <param name="on">Whether the mod is to be on</param>
		private static void Write(bool on)
		{
			string path = FilePath;
			string contents = Build(on, ConfigText.FormatKey(FuelChestMainKey, FuelChestModifiers), Interval, Range, FillMessages, FillEffects, RefillCandles, FillShields, FillBallistas, FillHotTubs, fireNames, fireLines);
			try
			{
				if (File.Exists(path) && File.ReadAllText(path) == contents)
				{
					return;
				}
				File.WriteAllText(path, contents);
			}
			catch (IOException e)
			{
				Plugin.Log.LogWarning("Couldn't write " + path + ": " + e.Message);
			}
		}

		/// <summary>
		/// Builds the file's contents
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		/// <param name="keyText">The fuel chest key as the file writes it</param>
		/// <param name="interval">Seconds between each round of filling</param>
		/// <param name="range">Meters from a fuel chest the fires it fills can be</param>
		/// <param name="fillMessages">Whether a message shows each fire filled</param>
		/// <param name="fillEffects">Whether the sound and flare of fuel going in play at each fire filled</param>
		/// <param name="refillCandles">Whether candles can be refilled</param>
		/// <param name="fillShields">Whether fuel chests fill shield generators</param>
		/// <param name="fillBallistas">Whether fuel chests fill ballistas</param>
		/// <param name="fillHotTubs">Whether fuel chests fill hot tubs</param>
		/// <param name="names">Display name by prefab name, blank for a fire with no known name</param>
		/// <param name="lines">Value by prefab name</param>
		/// <returns>The contents, with CRLF line endings</returns>
		internal static string Build(bool on, string keyText, float interval, float range, bool fillMessages, bool fillEffects, bool refillCandles, bool fillShields, bool fillBallistas, bool fillHotTubs, SortedDictionary<string, string> names, Dictionary<string, bool> lines)
		{
			StringBuilder builder = new StringBuilder();
			AppendLines(builder, header);
			ConfigText.AppendLine(builder, ModSwitch.Key, FormatBool(on), ModSwitch.Description + ", default true");
			ConfigText.AppendLine(builder, FuelChestKeyKey, keyText, fuelChestKeyNote);
			ConfigText.AppendLine(builder, IntervalKey, ConfigText.FormatFloat(interval), intervalNote);
			ConfigText.AppendLine(builder, RangeKey, ConfigText.FormatFloat(range), rangeNote);
			ConfigText.AppendLine(builder, FillMessagesKey, FormatBool(fillMessages), fillMessagesNote);
			ConfigText.AppendLine(builder, FillEffectsKey, FormatBool(fillEffects), fillEffectsNote);
			ConfigText.AppendLine(builder, RefillCandlesKey, FormatBool(refillCandles), refillCandlesNote);
			ConfigText.AppendLine(builder, FillShieldsKey, FormatBool(fillShields), fillShieldsNote);
			ConfigText.AppendLine(builder, FillBallistasKey, FormatBool(fillBallistas), fillBallistasNote);
			ConfigText.AppendLine(builder, FillHotTubsKey, FormatBool(fillHotTubs), fillHotTubsNote);
			AppendLines(builder, fireHeader);
			foreach (KeyValuePair<string, string> fire in names)
			{
				ConfigText.AppendLine(builder, fire.Key, FormatBool(lines[fire.Key]), fire.Value);
			}
			return(builder.ToString());
		}

		/// <summary>
		/// Appends each line followed by CRLF
		/// </summary>
		/// <param name="builder">The file contents being built</param>
		/// <param name="lines">The lines to append</param>
		private static void AppendLines(StringBuilder builder, string[] lines)
		{
			foreach (string line in lines)
			{
				builder.Append(line).Append("\r\n");
			}
		}
	}
}
