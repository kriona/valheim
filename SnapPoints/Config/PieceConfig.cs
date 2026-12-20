using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using Kriona.Shared;
using UnityEngine;

namespace SnapPoints
{
	/// <summary>
	/// The mod's config file - whether the mod is on (see ModSwitch), then one "Prefab = true/false/inherit ## Name"
	/// line per build piece, grouped by the tool that builds it, deciding which pieces get snap points
	/// </summary>
	/// <remarks>
	/// BepInEx's config format spends several lines on every entry, so the mod keeps its own file. The file is read
	/// and rewritten when a world's ZNetScene starts, which adds every build piece the game knows about, including ones
	/// added by other mods, while keeping the values already set, and read again whenever it is saved. Lines for
	/// pieces that are no longer loaded are kept so their values survive a mod being removed for a while
	///
	/// The Enabled line is mirrored as an entry in the plugin's BepInEx config from the start, and every piece line
	/// once a world loads, under its tool's name, so Configuration Manager can list and change them, and a change made
	/// there is written to this file
	/// </remarks>
	internal static class PieceConfig
	{
		private const string FileName = Plugin.PluginGuid + ".cfg";
		private const string Comment = "##";
		private const string Inherit = StateEntries.Inherit;
		private const string NotLoadedGroup = "Not loaded";

		/// <summary>
		/// The hammer's item prefab, whose group Dvergr Build Pieces' pieces are listed in
		/// </summary>
		private const string HammerPrefab = "Hammer";

		private static readonly string[] header =
		{
			"## " + Plugin.PluginName,
			"## Changes take effect as soon as this file is saved; you don't need to restart Valheim or rejoin the world",
			"",
			"## Each line is: Prefab = true/false/inherit ## Name in game",
			"## - true adds a snap point at each corner of the piece, keeping any it has from the game",
			"## - false takes away all of the piece's snap points, so it never snaps",
			"## - inherit leaves the piece's snap points as the game has them",
			"",
			"## Chests, resource stacks and piles, tables, benches, banners, armor stands, item stands, portals and the Dvergr Wood Beam start as true, and everything else starts as inherit",
		};

		/// <summary>
		/// Containers, resource stacks, tables, benches, banners, armor stands, item stands and portals - pieces that are built in rows and stacks - and the
		/// Dvergr wood beam that Dvergr Build Pieces and More Vanilla Build Prefabs make buildable, whose only snap points are at its ends, set to true until the file
		/// says otherwise. The Dvergr props are named by the game's prefabs, which a piece placing them takes its default from (see PlacedPrefabs)
		/// </summary>
		private static readonly HashSet<string> defaultOn = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"piece_chest_wood", "piece_chest", "piece_chest_private", "piece_chest_blackmetal", "piece_chest_barrel", "piece_chest_grausten", "piece_chest_warderobe",
			"wood_stack", "wood_fine_stack", "wood_core_stack", "wood_frost_stack", "wood_yggdrasil_stack", "blackwood_stack", "stone_pile", "coal_pile", "flint_pile", "obsidian_pile", "grausten_pile", "blackmarble_pile", "bone_stack", "skull_pile",
			"bar_copper_stack", "bar_tin_stack", "bar_bronze_stack", "bar_iron_stack", "bar_silver_stack", "bar_blackmetal_stack", "bar_flametal_stack", "bar_gold_stack",
			"piece_table", "piece_table_oak", "piece_blackmarble_table", "piece_table_runed", "piece_table_runed_small",
			"piece_bench01", "piece_blackwood_bench", "piece_blackwood_bench01", "piece_blackmarble_bench", "piece_bench_runed", "piece_logbench01",
			"piece_banner01", "piece_banner02", "piece_banner03", "piece_banner04", "piece_banner05", "piece_banner06", "piece_banner07", "piece_banner08", "piece_banner09", "piece_banner10", "piece_banner11",
			"ArmorStand", "ArmorStand_Female", "ArmorStand_Male",
			"itemstand", "itemstandh",
			"portal_wood", "portal_stone", "portal",
			"dvergrprops_wood_beam", "TreasureChest_dvergrtower", "TreasureChest_dvergrtown", "dvergrprops_crate", "dvergrprops_table", "dvergrprops_banner",
		};

		/// <summary>
		/// The true or false set on piece lines, by prefab name, leaving out the ones set to inherit
		/// </summary>
		private static readonly Dictionary<string, bool> states = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The same states by the stable hash of the prefab name, as a piece's ZDO stores its prefab, so the snap point
		/// search can look a piece up without building its name
		/// </summary>
		private static readonly Dictionary<int, bool> statesByHash = new Dictionary<int, bool>();

		/// <summary>
		/// Mirrors the Enabled line and the piece lines as entries for Configuration Manager
		/// </summary>
		private static ConfigMirror mirror;

		/// <summary>
		/// The entry of the Enabled line
		/// </summary>
		private static ConfigEntry<bool> enabledEntry;

		/// <summary>
		/// The scene the build piece list was last read from, so turning the mod on in a world that loaded while it was
		/// off reads the list for that world
		/// </summary>
		private static ZNetScene loadedScene;

		/// <summary>
		/// The entries of the piece lines
		/// </summary>
		private static StateEntries pieceEntries;

		/// <summary>
		/// Display name by prefab name, by tool name, as last written
		/// </summary>
		private static SortedDictionary<string, SortedDictionary<string, string>> lastGroups;

		/// <summary>
		/// Prefab names in the file that no tool builds, as last written
		/// </summary>
		private static SortedDictionary<string, string> lastNotLoaded;

		/// <summary>
		/// Whether any piece is set to false, so the snap point search can skip the lookup when none is
		/// </summary>
		public static bool AnyOff { get; private set; }

		/// <summary>
		/// The config file's full path
		/// </summary>
		public static string FilePath => Path.Combine(Paths.ConfigPath, FileName);

		/// <summary>
		/// Starts mirroring the file as entries in the plugin's BepInEx config for Configuration Manager and reads its
		/// Enabled line - the piece entries are bound once a world loads and the pieces are known
		/// </summary>
		/// <param name="file">The plugin's BepInEx config</param>
		public static void Init(ConfigFile file)
		{
			mirror = new ConfigMirror(file, OnEntryChanged);
			enabledEntry = mirror.Bind(ModSwitch.Section, ModSwitch.Key, true, ModSwitch.Description, null, null, null);
			pieceEntries = new StateEntries(mirror, "true adds a snap point at each corner, false takes away all of its snap points, inherit leaves them as the game has them");
			LoadEnabled();
		}

		/// <summary>
		/// Whether the build piece list was read from a scene
		/// </summary>
		/// <param name="scene">The scene</param>
		/// <returns>True when the piece lines were last read with that scene's prefabs</returns>
		public static bool IsLoaded(ZNetScene scene)
		{
			return(loadedScene != null && loadedScene == scene);
		}

		/// <summary>
		/// The value set for a piece
		/// </summary>
		/// <param name="prefabName">The piece's prefab name</param>
		/// <returns>True or false as set, or null for inherit</returns>
		public static bool? GetState(string prefabName)
		{
			if (states.TryGetValue(prefabName, out bool value))
			{
				return(value);
			}
			return(null);
		}

		/// <summary>
		/// The value set for a piece, by its prefab hash
		/// </summary>
		/// <param name="prefabHash">The stable hash of the piece's prefab name, as its ZDO stores it</param>
		/// <returns>True or false as set, or null for inherit</returns>
		public static bool? GetState(int prefabHash)
		{
			if (statesByHash.TryGetValue(prefabHash, out bool value))
			{
				return(value);
			}
			return(null);
		}

		/// <summary>
		/// Reads the config file again once it has been saved and updates the snap points when a world is loaded,
		/// without writing it back - without a world, only the Enabled line is read, and the piece lines are read when
		/// the next world loads
		/// </summary>
		/// <remarks>
		/// The file can be shared - by a dedicated server and the game whose config folder it links to, say - and each
		/// writes the pieces it knows, so a reload that wrote its own list back could have the other read it and write
		/// its own in turn, over and over. The file gets any new pieces the next time a world loads
		/// </remarks>
		public static void Reload()
		{
			if (ZNetScene.instance == null)
			{
				LoadEnabled();
				return;
			}
			Load(ZNetScene.instance, false);
			Snapping.ApplyAll();
		}

		/// <summary>
		/// Reads the file's Enabled line alone, turning the mod on or off to match
		/// </summary>
		private static void LoadEnabled()
		{
			string path = FilePath;
			Dictionary<string, string> values;
			try
			{
				values = Read(path);
			}
			catch (IOException e)
			{
				Plugin.Log.LogWarning("Couldn't read " + path + ": " + e.Message);
				return;
			}
			SetEnabled(ReadEnabled(values));
		}

		/// <summary>
		/// Gives the Enabled entry a value read from the file and turns the mod on or off to match
		/// </summary>
		/// <param name="on">Whether the mod is to be on</param>
		private static void SetEnabled(bool on)
		{
			mirror?.Sync(() => enabledEntry.Value = on);
			ModSwitch.Set(on);
		}

		/// <summary>
		/// The value of the Enabled line, or true when the file has none or it can't be read
		/// </summary>
		/// <param name="values">Value text by key, as read from the file</param>
		/// <returns>Whether the mod is to be on</returns>
		internal static bool ReadEnabled(Dictionary<string, string> values)
		{
			if (!values.TryGetValue(ModSwitch.Key, out string text))
			{
				return(true);
			}
			if (bool.TryParse(text, out bool value))
			{
				return(value);
			}
			Plugin.Log.LogWarning("Couldn't read " + ModSwitch.Key + " = " + text + ", using true");
			return(true);
		}

		/// <summary>
		/// Reads the config file, adds any build pieces it doesn't list yet and writes it back
		/// </summary>
		/// <param name="scene">The scene holding the prefab list</param>
		public static void Load(ZNetScene scene)
		{
			Load(scene, true);
		}

		/// <summary>
		/// Reads the config file and adds any build pieces it doesn't list yet, writing it back when asked, then turns
		/// the mod on or off to match its Enabled line
		/// </summary>
		/// <param name="scene">The scene holding the prefab list</param>
		/// <param name="write">Whether to write the file back with what was added</param>
		private static void Load(ZNetScene scene, bool write)
		{
			string path = FilePath;
			Dictionary<string, string> values;
			try
			{
				values = Read(path);
			}
			catch (IOException e)
			{
				Plugin.Log.LogWarning("Couldn't read " + path + ": " + e.Message);
				return;
			}
			SortedDictionary<string, SortedDictionary<string, string>> groups = GetBuildPieces(scene);
			HashSet<string> listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (SortedDictionary<string, string> group in groups.Values)
			{
				listed.UnionWith(group.Keys);
			}
			SortedDictionary<string, string> notLoaded = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (string key in values.Keys)
			{
				if (!listed.Contains(key) && !key.Equals(ModSwitch.Key, StringComparison.OrdinalIgnoreCase))
				{
					notLoaded[key] = "";
				}
			}
			bool on = ReadEnabled(values);
			Dictionary<string, bool?> lineStates = new Dictionary<string, bool?>(StringComparer.OrdinalIgnoreCase);
			foreach (SortedDictionary<string, string> group in groups.Values)
			{
				foreach (string key in group.Keys)
				{
					lineStates[key] = GetLineState(values, key);
				}
			}
			foreach (string key in notLoaded.Keys)
			{
				lineStates[key] = GetLineState(values, key);
			}
			SetStates(lineStates);
			lastGroups = groups;
			lastNotLoaded = notLoaded;
			loadedScene = scene;
			if (write)
			{
				Write(path, on, groups, notLoaded, lineStates);
			}
			SyncEntries(lineStates);
			SetEnabled(on);
		}

		/// <summary>
		/// Takes the true or false lines into the states used for snapping - a prefab placed by another mod's piece taking
		/// the piece's when its own line is inherit or it has none (see PlacedPrefabs)
		/// </summary>
		/// <param name="lineStates">Value by prefab name, null for inherit</param>
		private static void SetStates(Dictionary<string, bool?> lineStates)
		{
			states.Clear();
			statesByHash.Clear();
			foreach (KeyValuePair<string, bool?> line in lineStates)
			{
				if (line.Value.HasValue)
				{
					states[line.Key] = line.Value.Value;
					statesByHash[line.Key.GetStableHashCode()] = line.Value.Value;
				}
			}
			foreach (KeyValuePair<string, string> piece in PlacedPrefabs.Placing)
			{
				if (!states.ContainsKey(piece.Value) && lineStates.TryGetValue(piece.Key, out bool? value) && value.HasValue)
				{
					states[piece.Value] = value.Value;
					statesByHash[piece.Value.GetStableHashCode()] = value.Value;
				}
			}
			AnyOff = states.ContainsValue(false);
		}

		/// <summary>
		/// Gives the entries the values just read, binding entries for new piece lines and removing those of lines that
		/// are gone, without writing the file
		/// </summary>
		/// <param name="lineStates">Value by prefab name, null for inherit</param>
		private static void SyncEntries(Dictionary<string, bool?> lineStates)
		{
			if (mirror == null)
			{
				return;
			}
			mirror.Sync(() =>
			{
				foreach (KeyValuePair<string, SortedDictionary<string, string>> group in lastGroups)
				{
					foreach (KeyValuePair<string, string> piece in group.Value)
					{
						pieceEntries.Set(group.Key, piece.Key, piece.Value, lineStates[piece.Key]);
					}
				}
				foreach (string key in lastNotLoaded.Keys)
				{
					pieceEntries.Set(NotLoadedGroup, key, "", lineStates[key]);
				}
				pieceEntries.RemoveUnset();
			});
		}

		/// <summary>
		/// Takes the values of the entries after one is changed in Configuration Manager, writes them to the file, turns
		/// the mod on or off and updates the snap points
		/// </summary>
		/// <remarks>
		/// Before a world has loaded the piece list isn't known, so only the file's Enabled line is changed
		/// </remarks>
		private static void OnEntryChanged()
		{
			bool on = enabledEntry.Value;
			if (lastGroups == null)
			{
				WriteEnabled(FilePath, on);
				Plugin.Watcher?.Remember();
				ModSwitch.Set(on);
				return;
			}
			Dictionary<string, bool?> lineStates = new Dictionary<string, bool?>(StringComparer.OrdinalIgnoreCase);
			foreach (SortedDictionary<string, string> group in lastGroups.Values)
			{
				foreach (string key in group.Keys)
				{
					lineStates[key] = GetEntryState(key);
				}
			}
			foreach (string key in lastNotLoaded.Keys)
			{
				lineStates[key] = GetEntryState(key);
			}
			SetStates(lineStates);
			Write(FilePath, on, lastGroups, lastNotLoaded, lineStates);
			Plugin.Watcher?.Remember();
			ModSwitch.Set(on);
			Snapping.ApplyAll();
		}

		/// <summary>
		/// The value of a piece line's entry, or the value already in use when it has none
		/// </summary>
		/// <param name="key">The piece's prefab name</param>
		/// <returns>True or false, or null for inherit</returns>
		private static bool? GetEntryState(string key)
		{
			if (pieceEntries.TryGetState(key, out bool? state))
			{
				return(state);
			}
			return(GetState(key));
		}

		/// <summary>
		/// The build pieces of every tool, leaving out terrain tools like paths and leveling that have no shape to snap
		/// </summary>
		/// <remarks>
		/// A piece that more than one tool builds is listed under the first tool by name. Dvergr Build Pieces' pieces are
		/// listed under the hammer even while they're off it, since they can be put on it at any time (see
		/// PlacedPrefabs.DvergrPieces)
		/// </remarks>
		/// <param name="scene">The scene holding the prefab list</param>
		/// <returns>Display name by prefab name, by tool name, both sorted</returns>
		private static SortedDictionary<string, SortedDictionary<string, string>> GetBuildPieces(ZNetScene scene)
		{
			SortedDictionary<string, PieceTable> tables = new SortedDictionary<string, PieceTable>(StringComparer.OrdinalIgnoreCase);
			string hammerTool = null;
			foreach (GameObject prefab in scene.m_prefabs)
			{
				ItemDrop item = (prefab == null ? null : prefab.GetComponent<ItemDrop>());
				PieceTable table = item?.m_itemData?.m_shared?.m_buildPieces;
				if (table == null)
				{
					continue;
				}
				string toolName = Clean(Localize(item.m_itemData.m_shared.m_name));
				if (tables.ContainsKey(toolName))
				{
					toolName += " (" + prefab.name + ")";
				}
				tables[toolName] = table;
				if (prefab.name == HammerPrefab)
				{
					hammerTool = toolName;
				}
			}
			SortedDictionary<string, SortedDictionary<string, string>> groups = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			PlacedPrefabs.Clear();
			foreach (KeyValuePair<string, PieceTable> table in tables)
			{
				SortedDictionary<string, string> group = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				foreach (GameObject prefab in table.Value.m_pieces)
				{
					if (prefab == null || prefab.GetComponent<TerrainModifier>() != null || prefab.GetComponent<TerrainOp>() != null)
					{
						continue;
					}
					Piece piece = prefab.GetComponent<Piece>();
					if (piece == null || !seen.Add(prefab.name))
					{
						continue;
					}
					PlacedPrefabs.Note(scene, prefab);
					group[prefab.name] = Clean(Localize(piece.m_name));
				}
				if (group.Count > 0)
				{
					groups[table.Key] = group;
				}
			}
			if (hammerTool != null)
			{
				foreach (GameObject prefab in PlacedPrefabs.DvergrPieces())
				{
					Piece piece = ((prefab != null) ? prefab.GetComponent<Piece>() : null);
					if (piece == null || !seen.Add(prefab.name))
					{
						continue;
					}
					if (!groups.TryGetValue(hammerTool, out SortedDictionary<string, string> group))
					{
						group = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
						groups[hammerTool] = group;
					}
					PlacedPrefabs.Note(scene, prefab);
					group[prefab.name] = Clean(Localize(piece.m_name));
				}
			}
			return(groups);
		}

		/// <summary>
		/// The value of a piece's line, or its default when the file has no line for it - true for a piece set to true
		/// by default or placing a prefab that is
		/// </summary>
		/// <param name="values">Value text by key, as read from the file</param>
		/// <param name="key">The piece's prefab name</param>
		/// <returns>True or false, or null for inherit</returns>
		private static bool? GetLineState(Dictionary<string, string> values, string key)
		{
			if (!values.TryGetValue(key, out string text))
			{
				return(((defaultOn.Contains(key) || defaultOn.Contains(PlacedPrefabs.Shape(key))) ? true : (bool?)null));
			}
			if (bool.TryParse(text, out bool value))
			{
				return(value);
			}
			if (!text.Equals(Inherit, StringComparison.OrdinalIgnoreCase))
			{
				Plugin.Log.LogWarning("Couldn't read " + key + " = " + text + ", using inherit");
			}
			return(null);
		}

		/// <summary>
		/// Reads the key and value text of every "Key = value" line of the file
		/// </summary>
		/// <param name="path">Path of the config file</param>
		/// <returns>Value text by key, empty when the file doesn't exist</returns>
		private static Dictionary<string, string> Read(string path)
		{
			if (!File.Exists(path))
			{
				return(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
			}
			return(ReadLines(File.ReadAllLines(path)));
		}

		/// <summary>
		/// Reads the key and value text of every "Key = value" line, ignoring blank lines and anything after ##
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <returns>Value text by key</returns>
		internal static Dictionary<string, string> ReadLines(IEnumerable<string> lines)
		{
			Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (string line in lines)
			{
				if (TryParseLine(line, out string key, out string value))
				{
					values[key] = value;
				}
			}
			return(values);
		}

		/// <summary>
		/// Splits a "Key = value" line into its key and value, ignoring anything after ##
		/// </summary>
		/// <param name="line">A line of the file</param>
		/// <param name="key">Set to the key</param>
		/// <param name="value">Set to the value text</param>
		/// <returns>False for a blank line, a comment or a line with no key</returns>
		private static bool TryParseLine(string line, out string key, out string value)
		{
			key = null;
			value = null;
			string text = line;
			int comment = text.IndexOf(Comment, StringComparison.Ordinal);
			if (comment >= 0)
			{
				text = text.Substring(0, comment);
			}
			int equals = text.IndexOf('=');
			if (equals <= 0)
			{
				return(false);
			}
			key = text.Substring(0, equals).Trim();
			value = text.Substring(equals + 1).Trim();
			return(key.Length > 0);
		}

		/// <summary>
		/// Writes the header, the Enabled line and one line per piece under a heading for each tool, leaving the file
		/// untouched when nothing has changed
		/// </summary>
		/// <param name="path">Path of the config file</param>
		/// <param name="on">Whether the mod is on</param>
		/// <param name="groups">Display name by prefab name, by tool name</param>
		/// <param name="notLoaded">Prefab names in the file that no tool builds, each with a blank display name</param>
		/// <param name="lineStates">Value by prefab name, null for inherit</param>
		private static void Write(string path, bool on, SortedDictionary<string, SortedDictionary<string, string>> groups, SortedDictionary<string, string> notLoaded, Dictionary<string, bool?> lineStates)
		{
			WriteContents(path, Build(on, groups, notLoaded, lineStates));
		}

		/// <summary>
		/// Changes the Enabled line of the file as it is, adding the line when the file has none, for when the piece list
		/// isn't known yet
		/// </summary>
		/// <param name="path">Path of the config file</param>
		/// <param name="on">Whether the mod is on</param>
		private static void WriteEnabled(string path, bool on)
		{
			string contents;
			try
			{
				contents = (File.Exists(path) ? File.ReadAllText(path) : "");
			}
			catch (IOException e)
			{
				Plugin.Log.LogWarning("Couldn't read " + path + ": " + e.Message);
				return;
			}
			WriteContents(path, SetEnabledLine(contents, on));
		}

		/// <summary>
		/// Writes the file, leaving it untouched when it already holds the contents
		/// </summary>
		/// <param name="path">Path of the config file</param>
		/// <param name="contents">The file's contents</param>
		private static void WriteContents(string path, string contents)
		{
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
		/// Builds the file's contents - the header, a blank line, the Enabled line, then the groups of piece lines
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		/// <param name="groups">Display name by prefab name, by tool name</param>
		/// <param name="notLoaded">Prefab names in the file that no tool builds, each with a blank display name</param>
		/// <param name="lineStates">Value by prefab name, null for inherit</param>
		/// <returns>The contents, with CRLF line endings</returns>
		internal static string Build(bool on, SortedDictionary<string, SortedDictionary<string, string>> groups, SortedDictionary<string, string> notLoaded, Dictionary<string, bool?> lineStates)
		{
			StringBuilder builder = new StringBuilder();
			foreach (string line in header)
			{
				builder.Append(line).Append("\r\n");
			}
			builder.Append("\r\n").Append(FormatEnabledLine(on)).Append("\r\n");
			foreach (KeyValuePair<string, SortedDictionary<string, string>> group in groups)
			{
				AppendGroup(builder, group.Key, group.Value, lineStates);
			}
			if (notLoaded.Count > 0)
			{
				AppendGroup(builder, NotLoadedGroup, notLoaded, lineStates);
			}
			return(builder.ToString());
		}

		/// <summary>
		/// Sets the Enabled line in a file's contents, keeping every other line as it is - a file with no Enabled line
		/// gets one after the header, the way Build places it, and an empty file gets the header and the line
		/// </summary>
		/// <param name="contents">The file's contents</param>
		/// <param name="on">Whether the mod is on</param>
		/// <returns>The contents, with CRLF line endings</returns>
		internal static string SetEnabledLine(string contents, bool on)
		{
			List<string> lines = new List<string>(contents.Replace("\r\n", "\n").Split('\n'));
			if (lines[lines.Count - 1].Length == 0)
			{
				lines.RemoveAt(lines.Count - 1);
			}
			string enabledLine = FormatEnabledLine(on);
			bool found = false;
			for (int i = 0; i < lines.Count; i++)
			{
				if (TryParseLine(lines[i], out string key, out _) && key.Equals(ModSwitch.Key, StringComparison.OrdinalIgnoreCase))
				{
					lines[i] = enabledLine;
					found = true;
				}
			}
			if (!found)
			{
				if (lines.Count == 0)
				{
					lines.AddRange(header);
				}
				int at = (StartsWithHeader(lines) ? header.Length : 0);
				lines.Insert(at, enabledLine);
				if (at > 0)
				{
					lines.Insert(at, "");
				}
			}
			StringBuilder builder = new StringBuilder();
			foreach (string line in lines)
			{
				builder.Append(line).Append("\r\n");
			}
			return(builder.ToString());
		}

		/// <summary>
		/// Whether a file's lines start with the header Build writes
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <returns>True when the first lines are the header's</returns>
		private static bool StartsWithHeader(List<string> lines)
		{
			if (lines.Count < header.Length)
			{
				return(false);
			}
			for (int i = 0; i < header.Length; i++)
			{
				if (lines[i] != header[i])
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// The Enabled line as the file writes it
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		/// <returns>"Enabled = true/false ## " followed by what the setting does and its default</returns>
		private static string FormatEnabledLine(bool on)
		{
			return(ModSwitch.Key + " = " + (on ? "true" : "false") + " " + Comment + " " + ModSwitch.Description + ", default true");
		}

		/// <summary>
		/// Appends a blank line, a heading and a "Prefab = value ## Name" line per piece, leaving off the name when it
		/// is blank
		/// </summary>
		/// <param name="builder">The file contents being built</param>
		/// <param name="heading">The tool name or other heading</param>
		/// <param name="pieces">Display name by prefab name</param>
		/// <param name="lineStates">Value by prefab name, null for inherit</param>
		private static void AppendGroup(StringBuilder builder, string heading, SortedDictionary<string, string> pieces, Dictionary<string, bool?> lineStates)
		{
			builder.Append("\r\n").Append(Comment).Append(" ").Append(heading).Append("\r\n");
			foreach (KeyValuePair<string, string> piece in pieces)
			{
				builder.Append(piece.Key).Append(" = ").Append(StateEntries.Format(lineStates[piece.Key]));
				if (piece.Value.Length > 0)
				{
					builder.Append(" ").Append(Comment).Append(" ").Append(piece.Value);
				}
				builder.Append("\r\n");
			}
		}

		/// <summary>
		/// A name token in the current language, or the token itself before the language is loaded
		/// </summary>
		/// <param name="token">A name token like $piece_chestwood</param>
		/// <returns>The translated name</returns>
		private static string Localize(string token)
		{
			if (Localization.instance == null)
			{
				return(token);
			}
			return(Localization.instance.Localize(token));
		}

		/// <summary>
		/// Strips what would break a line of the file from a name
		/// </summary>
		/// <param name="name">A display name</param>
		/// <returns>The name on one line without #</returns>
		private static string Clean(string name)
		{
			// A line break or # would split the name across lines or into the comment parser
			return(name.Replace("\r", "").Replace("\n", " ").Replace("#", "").Trim());
		}
	}
}
