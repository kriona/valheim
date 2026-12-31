using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace Kriona.Shared
{
	/// <summary>
	/// Watches a config file and calls back on the main thread once it has been saved, so changes take effect while the
	/// game is running
	/// </summary>
	/// <remarks>
	/// Compiled into every plugin from Directory.Build.props, so each plugin has its own copy and nothing extra has to be
	/// installed. The watcher's events arrive on another thread and only set a flag - the plugin calls Update from its
	/// own Update, which waits for the file to stop changing and then calls back. The file's contents are compared
	/// with the last ones read, so a write that leaves them the same - including the plugin's own write during the
	/// callback - doesn't call back again
	/// </remarks>
	internal class ConfigWatcher : IDisposable
	{
		/// <summary>
		/// Seconds to wait after the file last changed before calling back, since editors often write a file in
		/// several steps
		/// </summary>
		private const float ReloadDelay = 0.5f;

		private readonly string path;
		private readonly Action reload;
		private readonly ManualLogSource log;
		private readonly string pluginName;
		private readonly FileSystemWatcher watcher;

		/// <summary>
		/// The file's contents when it was last read, or null when it couldn't be read
		/// </summary>
		private string knownContents;

		/// <summary>
		/// Set from the watcher's thread when the file changes
		/// </summary>
		private volatile bool fileChanged;

		/// <summary>
		/// When to call back, as a Time.realtimeSinceStartup value, or negative when no call is waiting
		/// </summary>
		private float reloadTime = -1f;

		/// <summary>
		/// Starts watching a config file, logging a warning when it can't be watched
		/// </summary>
		/// <param name="path">The config file's full path</param>
		/// <param name="reload">Reads the file again, called on the main thread</param>
		/// <param name="log">The plugin's log</param>
		/// <param name="pluginName">Name shown in a message on screen after each reload, or null to show none</param>
		public ConfigWatcher(string path, Action reload, ManualLogSource log, string pluginName)
		{
			this.path = path;
			this.reload = reload;
			this.log = log;
			this.pluginName = pluginName;
			Remember();
			try
			{
				watcher = new FileSystemWatcher(Path.GetDirectoryName(path), Path.GetFileName(path));
				watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size;
				watcher.Changed += (sender, args) => fileChanged = true;
				watcher.Created += (sender, args) => fileChanged = true;
				watcher.Renamed += (sender, args) => fileChanged = true;
				watcher.EnableRaisingEvents = true;
			}
			catch (Exception e)
			{
				watcher = null;
				log.LogWarning("Couldn't watch " + path + " for changes, so changes made to it while Valheim is running aren't read: " + e.Message);
			}
		}

		/// <summary>
		/// Starts watching a BepInEx config file, reading it again with ReloadConfig once it has been saved - create it once
		/// every setting is bound, since it ends the hold ModSwitch.Bind put on saving (see HoldSaves)
		/// </summary>
		/// <param name="config">The plugin's config file</param>
		/// <param name="log">The plugin's log</param>
		/// <param name="pluginName">Name shown in a message on screen after each reload</param>
		public ConfigWatcher(ConfigFile config, ManualLogSource log, string pluginName) : this(config.ConfigFilePath, () => ReloadConfig(config), log, pluginName)
		{
			try
			{
				SaveBound(config);
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				log.LogWarning("Couldn't write " + config.ConfigFilePath + ": " + e.Message);
			}
			Remember();
		}

		/// <summary>
		/// Stops a BepInEx config file from being saved while the plugin binds its settings, until SaveBound
		/// </summary>
		/// <remarks>
		/// ConfigFile.Bind saves the whole file for every setting bound, which makes an editor that has it open report that
		/// it was changed by another program each time the game starts
		/// </remarks>
		/// <param name="config">The plugin's config file</param>
		public static void HoldSaves(ConfigFile config)
		{
			config.SaveOnConfigSet = false;
		}

		/// <summary>
		/// Has a BepInEx config file save each change from here on, and saves it now when it doesn't exist or the settings
		/// bound since HoldSaves would change what it says
		/// </summary>
		/// <param name="config">The config file, with every setting bound</param>
		/// <returns>True when it was saved</returns>
		/// <exception cref="IOException">The file couldn't be read or written</exception>
		internal static bool SaveBound(ConfigFile config)
		{
			config.SaveOnConfigSet = true;
			if (File.Exists(config.ConfigFilePath))
			{
				string[] lines = File.ReadAllLines(config.ConfigFilePath);
				if (SettingText(lines).SequenceEqual(SavedText(config, ReadValues(lines))))
				{
					return(false);
				}
			}
			config.Save();
			return(true);
		}

		/// <summary>
		/// Lists a BepInEx config file's lines from its first section on, trimmed and without the blank ones - so leaving
		/// out the header, which names the plugin's version
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <returns>The lines that say something about the settings</returns>
		private static IEnumerable<string> SettingText(IEnumerable<string> lines)
		{
			return(lines.Select((string line) => line.Trim()).SkipWhile((string line) => !line.StartsWith("[")).Where((string line) => line.Length > 0));
		}

		/// <summary>
		/// Lists the lines ConfigFile.Save would write, as SettingText gives them - the sections by name, each with its bound
		/// settings and their descriptions, then the settings the file has that nothing bound
		/// </summary>
		/// <param name="config">The config file</param>
		/// <param name="values">The values in the file, by section and key</param>
		/// <returns>The lines</returns>
		private static IEnumerable<string> SavedText(ConfigFile config, Dictionary<ConfigDefinition, string> values)
		{
			List<KeyValuePair<ConfigDefinition, ConfigEntryBase>> settings = new List<KeyValuePair<ConfigDefinition, ConfigEntryBase>>(config);
			foreach (ConfigDefinition key in values.Keys)
			{
				if (!config.ContainsKey(key))
				{
					settings.Add(new KeyValuePair<ConfigDefinition, ConfigEntryBase>(key, null));
				}
			}
			using (MemoryStream stream = new MemoryStream())
			{
				using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true))
				{
					foreach (IGrouping<string, KeyValuePair<ConfigDefinition, ConfigEntryBase>> section in settings.GroupBy((KeyValuePair<ConfigDefinition, ConfigEntryBase> setting) => setting.Key.Section).OrderBy((IGrouping<string, KeyValuePair<ConfigDefinition, ConfigEntryBase>> group) => group.Key))
					{
						writer.WriteLine("[" + section.Key + "]");
						foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> setting in section)
						{
							setting.Value?.WriteDescription(writer);
							writer.WriteLine(setting.Key.Key + " = " + ((setting.Value != null) ? setting.Value.GetSerializedValue() : values[setting.Key]));
						}
					}
				}
				return(SettingText(Encoding.UTF8.GetString(stream.ToArray()).Split('\n')));
			}
		}

		/// <summary>
		/// Reads a BepInEx config file again, only writing it back when a setting's value differs from the file's -
		/// one that was out of range, couldn't be read or is missing
		/// </summary>
		/// <remarks>
		/// ConfigFile.Reload saves the whole file each time a setting changes, which makes an editor that has it open
		/// report that it was changed by another program
		/// </remarks>
		/// <param name="config">The config file to read</param>
		private static void ReloadConfig(ConfigFile config)
		{
			bool saveOnConfigSet = config.SaveOnConfigSet;
			config.SaveOnConfigSet = false;
			try
			{
				config.Reload();
			}
			finally
			{
				config.SaveOnConfigSet = saveOnConfigSet;
			}
			if (saveOnConfigSet && !MatchesFile(config))
			{
				config.Save();
			}
		}

		/// <summary>
		/// Whether every setting is in the file with the value it holds
		/// </summary>
		/// <param name="config">The config file to check</param>
		/// <returns>True when saving would write the same values</returns>
		/// <exception cref="IOException">The file couldn't be read, as when an editor has it open mid-save</exception>
		private static bool MatchesFile(ConfigFile config)
		{
			Dictionary<ConfigDefinition, string> values = ReadValues(File.ReadAllLines(config.ConfigFilePath));
			foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> entry in config)
			{
				if (!values.TryGetValue(entry.Key, out string text))
				{
					return(false);
				}
				try
				{
					if (!Equals(TomlTypeConverter.ConvertToValue(text, entry.Value.SettingType), entry.Value.BoxedValue))
					{
						return(false);
					}
				}
				catch (Exception)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Reads a BepInEx config file's values from its lines, the same way as ConfigFile.Reload - comments skipped, each
		/// "[Section]" line starting a section, and each "Key = Value" line split at its first "=", trimmed
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <returns>The values, by section and key - those before any section in the section ""</returns>
		/// <exception cref="ArgumentException">A section or key holds a character BepInEx doesn't allow, which
		/// ConfigFile.Reload throws for too</exception>
		internal static Dictionary<ConfigDefinition, string> ReadValues(string[] lines)
		{
			Dictionary<ConfigDefinition, string> values = new Dictionary<ConfigDefinition, string>();
			string section = string.Empty;
			foreach (string line in lines)
			{
				string text = line.Trim();
				if (text.StartsWith("#"))
				{
					continue;
				}
				if (text.StartsWith("[") && text.EndsWith("]"))
				{
					section = text.Substring(1, text.Length - 2);
					continue;
				}
				string[] parts = text.Split(new char[] { '=' }, 2);
				if (parts.Length == 2)
				{
					values[new ConfigDefinition(section, parts[0].Trim())] = parts[1].Trim();
				}
			}
			return(values);
		}

		/// <summary>
		/// Calls back once the file has stopped changing with different contents, logging the reload and showing a
		/// message on screen when the watcher has a plugin name - call it from the plugin's Update
		/// </summary>
		public void Update()
		{
			if (fileChanged)
			{
				fileChanged = false;
				reloadTime = Time.realtimeSinceStartup + ReloadDelay;
			}
			if (reloadTime < 0f || Time.realtimeSinceStartup < reloadTime)
			{
				return;
			}
			reloadTime = -1f;
			string contents;
			try
			{
				contents = File.ReadAllText(path);
			}
			catch (FileNotFoundException)
			{
				return;
			}
			catch (IOException)
			{
				// The editor may still have the file open, so try again shortly
				reloadTime = Time.realtimeSinceStartup + ReloadDelay;
				return;
			}
			if (contents == knownContents)
			{
				return;
			}
			try
			{
				reload();
			}
			catch (IOException)
			{
				// The file was locked again between being read here and in the callback, so it's all read again shortly
				reloadTime = Time.realtimeSinceStartup + ReloadDelay;
				return;
			}
			Remember();
			if (pluginName != null)
			{
				log.LogInfo("Reloaded " + Path.GetFileName(path));
				MessageHud.instance?.ShowMessage(MessageHud.MessageType.TopLeft, pluginName + ": config reloaded");
			}
		}

		/// <summary>
		/// Takes the file's current contents as already read, so a write the plugin makes itself doesn't call back -
		/// call it after the plugin writes the file outside the callback
		/// </summary>
		public void Remember()
		{
			try
			{
				knownContents = File.ReadAllText(path);
			}
			catch (IOException)
			{
				knownContents = null;
			}
		}

		/// <summary>
		/// Stops watching the file
		/// </summary>
		public void Dispose()
		{
			watcher?.Dispose();
		}
	}
}
