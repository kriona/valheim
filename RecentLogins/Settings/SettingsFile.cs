using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using BepInEx.Logging;
using Kriona.Shared;

namespace RecentLogins.Settings
{
	/// <summary>
	/// The plugin's config file - BepInEx reads the settings from it, and the mod reads the name colors (see NameColors)
	/// and writes each setting changed in Configuration Manager on its own line
	/// </summary>
	/// <remarks>
	/// BepInEx never saves the file: it would write its own version, keeping only one of the Color lines, which all
	/// share a key, and none of the comments it didn't write. A setting the file is missing is added on its own line
	/// when the game starts, and the Name Colors section when the file doesn't have one
	/// </remarks>
	internal static class SettingsFile
	{
		/// <summary>
		/// The name colors the file gives
		/// </summary>
		public static NameColors Colors { get; private set; } = NameColors.None;

		/// <summary>
		/// Goes up each time the file is read, so the cards' text is written again with its colors
		/// </summary>
		public static int ColorsVersion { get; private set; }

		private static ConfigFile config;
		private static ManualLogSource log;
		private static ConfigWatcher watcher;

		/// <summary>
		/// Set while BepInEx reads the file, so the values it sets aren't written back
		/// </summary>
		private static bool reading;

		/// <summary>
		/// Stops BepInEx from saving the file - call it before binding any setting
		/// </summary>
		/// <param name="file">The plugin's config file</param>
		public static void Prepare(ConfigFile file)
		{
			config = file;
			config.SaveOnConfigSet = false;
		}

		/// <summary>
		/// Writes the file with every setting and the Name Colors section when it doesn't exist, adds what an existing
		/// one is missing, reads the name colors and watches the file for changes - call it once every setting is bound
		/// </summary>
		/// <param name="logSource">The plugin's log</param>
		/// <param name="pluginName">Name shown in a message on screen after each reload</param>
		public static void Start(ManualLogSource logSource, string pluginName)
		{
			log = logSource;
			string path = config.ConfigFilePath;
			try
			{
				if (!File.Exists(path))
				{
					config.Save();
				}
				string text = File.ReadAllText(path);
				List<string> lines = SettingLines.ToLines(text);
				bool changed = false;
				foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> entry in config)
				{
					if (SettingLines.Find(lines, entry.Key.Section, entry.Key.Key) < 0)
					{
						changed |= SettingLines.Set(lines, entry.Key.Section, entry.Key.Key, entry.Value.GetSerializedValue(), Description(entry.Value));
					}
				}
				if (!SettingLines.HasSection(lines, NameColors.Section))
				{
					SettingLines.Append(lines, NameColors.DefaultLines);
					changed = true;
				}
				if (changed)
				{
					File.WriteAllText(path, SettingLines.ToText(lines, SettingLines.LineBreak(text)));
				}
				ReadColors();
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				log.LogWarning("Couldn't read or write " + path + ": " + e.Message);
			}
			config.SettingChanged += OnSettingChanged;
			watcher = new ConfigWatcher(path, Reload, log, pluginName);
		}

		/// <summary>
		/// Reads the file again once it has been saved - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			watcher?.Update();
		}

		/// <summary>
		/// Stops watching the file and listening for changed settings
		/// </summary>
		public static void Stop()
		{
			if (config != null)
			{
				config.SettingChanged -= OnSettingChanged;
			}
			watcher?.Dispose();
			watcher = null;
		}

		/// <summary>
		/// Has BepInEx read the settings again, without writing them back, then reads the name colors
		/// </summary>
		/// <exception cref="IOException">The file couldn't be read, as when an editor has it open mid-save</exception>
		private static void Reload()
		{
			reading = true;
			try
			{
				config.Reload();
			}
			catch (ArgumentException e)
			{
				// BepInEx refuses a key with a quote, a bracket, a backslash or an =, leaving the settings it hadn't reached
				log.LogWarning("Couldn't read every setting in " + config.ConfigFilePath + ": " + e.Message);
			}
			finally
			{
				reading = false;
			}
			ReadColors();
		}

		/// <summary>
		/// Reads the name colors from the file, logging the Color lines that can't be read and keeping the colors it
		/// had when the file can't be read
		/// </summary>
		/// <exception cref="IOException">The file couldn't be read, as when an editor has it open mid-save</exception>
		private static void ReadColors()
		{
			string path = config.ConfigFilePath;
			List<string> problems = new List<string>();
			if (File.Exists(path))
			{
				Colors = NameColors.Parse(SettingLines.ToLines(File.ReadAllText(path)), problems);
			}
			ColorsVersion++;
			foreach (string problem in problems)
			{
				log.LogWarning(Path.GetFileName(path) + ": " + problem);
			}
		}

		/// <summary>
		/// Writes a setting changed outside the file, as in Configuration Manager, on its line in the file
		/// </summary>
		/// <param name="sender">The config file</param>
		/// <param name="args">The setting that changed</param>
		private static void OnSettingChanged(object sender, SettingChangedEventArgs args)
		{
			if (reading)
			{
				return;
			}
			ConfigEntryBase entry = args.ChangedSetting;
			string path = config.ConfigFilePath;
			try
			{
				string text = (File.Exists(path) ? File.ReadAllText(path) : "");
				List<string> lines = SettingLines.ToLines(text);
				if (SettingLines.Set(lines, entry.Definition.Section, entry.Definition.Key, entry.GetSerializedValue(), Description(entry)))
				{
					File.WriteAllText(path, SettingLines.ToText(lines, SettingLines.LineBreak(text)));
					watcher?.Remember();
				}
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				log.LogWarning("Couldn't write " + entry.Definition.Key + " to " + path + ": " + e.Message);
			}
		}

		/// <summary>
		/// The comment lines BepInEx writes before a setting - its description, type, default and the values it takes
		/// </summary>
		/// <param name="entry">The setting</param>
		/// <returns>The lines</returns>
		private static List<string> Description(ConfigEntryBase entry)
		{
			using (MemoryStream stream = new MemoryStream())
			{
				using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true))
				{
					entry.WriteDescription(writer);
				}
				return(SettingLines.ToLines(Encoding.UTF8.GetString(stream.ToArray())));
			}
		}
	}
}
