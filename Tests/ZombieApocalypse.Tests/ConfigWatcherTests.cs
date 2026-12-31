using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using Kriona.Shared;

namespace ZombieApocalypse.Tests
{
	/// <summary>
	/// Tests how a BepInEx config file's values are read from its lines to check them against the settings, the way
	/// BepInEx reads them
	/// </summary>
	public class ConfigWatcherTests
	{
		/// <summary>
		/// Checks that settings are read by their section and key, with their values trimmed
		/// </summary>
		[Fact]
		public void ReadsSettingsBySection()
		{
			Dictionary<ConfigDefinition, string> values = ConfigWatcher.ReadValues(new[]
			{
				"[Zombies]",
				"ZombieFlies = true",
				"  ZombieHazeStrength   =   50  ",
				"",
				"[Vikings]",
				"VikingVillages=false"
			});
			Assert.Equal(3, values.Count);
			Assert.Equal("true", values[new ConfigDefinition("Zombies", "ZombieFlies")]);
			Assert.Equal("50", values[new ConfigDefinition("Zombies", "ZombieHazeStrength")]);
			Assert.Equal("false", values[new ConfigDefinition("Vikings", "VikingVillages")]);
		}

		/// <summary>
		/// Checks that comments are skipped, even ones that look like settings or follow spaces
		/// </summary>
		[Fact]
		public void SkipsComments()
		{
			Dictionary<ConfigDefinition, string> values = ConfigWatcher.ReadValues(new[]
			{
				"## Settings file was created by plugin",
				"[General]",
				"# Setting type: Boolean",
				"   # Default = true",
				"Enabled = false"
			});
			Assert.Single(values);
			Assert.Equal("false", values[new ConfigDefinition("General", "Enabled")]);
		}

		/// <summary>
		/// Checks that a value holding "=" keeps everything after the first one
		/// </summary>
		[Fact]
		public void SplitsAtTheFirstEquals()
		{
			Dictionary<ConfigDefinition, string> values = ConfigWatcher.ReadValues(new[] { "[General]", "Key = a=b = c" });
			Assert.Equal("a=b = c", values[new ConfigDefinition("General", "Key")]);
		}

		/// <summary>
		/// Checks that a setting before any section header is read in the section "", and an empty value as ""
		/// </summary>
		[Fact]
		public void ReadsSettingsBeforeAnySection()
		{
			Dictionary<ConfigDefinition, string> values = ConfigWatcher.ReadValues(new[] { "Loose = 1", "Empty =", "[General]", "Loose = 2" });
			Assert.Equal(3, values.Count);
			Assert.Equal("1", values[new ConfigDefinition("", "Loose")]);
			Assert.Equal("", values[new ConfigDefinition("", "Empty")]);
			Assert.Equal("2", values[new ConfigDefinition("General", "Loose")]);
		}

		/// <summary>
		/// Checks that a header with spaces around it starts its section, lines with no "=" are skipped, and a setting
		/// written twice keeps its last value
		/// </summary>
		[Fact]
		public void TrimsHeadersAndKeepsTheLastValue()
		{
			Dictionary<ConfigDefinition, string> values = ConfigWatcher.ReadValues(new[] { "   [General]   ", "not a setting", "Count = 1", "Count = 3" });
			Assert.Single(values);
			Assert.Equal("3", values[new ConfigDefinition("General", "Count")]);
		}

		/// <summary>
		/// Checks that a file with no lines has no values
		/// </summary>
		[Fact]
		public void ReadsNothingFromNoLines()
		{
			Assert.Empty(ConfigWatcher.ReadValues(new string[0]));
		}

		/// <summary>
		/// Binds settings in a config file the way a plugin does as the game starts, and saves it when it needs it
		/// </summary>
		/// <param name="path">The config file's path</param>
		/// <param name="version">The plugin's version</param>
		/// <param name="description">The description of one of the settings</param>
		/// <returns>Whether the file was saved</returns>
		private static bool StartPlugin(string path, string version, string description)
		{
			ConfigFile config = new ConfigFile(path, false, new BepInPlugin("kriona.Test", "Test", version));
			ConfigWatcher.HoldSaves(config);
			config.Bind("Zombies", "Health", 100, new ConfigDescription(description, new AcceptableValueRange<int>(10, 1000)));
			config.Bind("0 - Mod", "Enabled", true, "false turns off the mod");
			config.Bind("Zombies", "Name", "Zombie", "Two\nlines");
			config.Bind("Zombies", "Speed", 0.5f, "");
			bool saved = ConfigWatcher.SaveBound(config);
			Assert.True(config.SaveOnConfigSet);
			return(saved);
		}

		/// <summary>
		/// Checks that starting a plugin writes its config file only when it's missing or would say something else - a new
		/// description, a value out of range or a setting it lacks - and not for a new version, or a setting left in the file
		/// that nothing binds
		/// </summary>
		[Fact]
		public void SavesOnlyWhatChanged()
		{
			string folder = Path.Combine(Path.GetTempPath(), "ConfigWatcherTests-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(folder);
			try
			{
				// ConfigFile opens BepInEx's own file as it's first used, from the game's folder
				typeof(Paths).GetProperty("BepInExConfigPath").GetSetMethod(true).Invoke(null, new object[] { Path.Combine(folder, "BepInEx.cfg") });
				string path = Path.Combine(folder, "test.cfg");
				Assert.True(StartPlugin(path, "1.0.0", "Health"));
				Assert.False(StartPlugin(path, "1.0.0", "Health"));
				Assert.False(StartPlugin(path, "1.0.1", "Health"));

				Assert.True(StartPlugin(path, "1.0.1", "Percent of the creature's"));
				Assert.False(StartPlugin(path, "1.0.1", "Percent of the creature's"));

				File.WriteAllText(path, File.ReadAllText(path).Replace("Health = 100", "Health = 250"));
				Assert.False(StartPlugin(path, "1.0.1", "Percent of the creature's"));
				Assert.Contains("Health = 250", File.ReadAllText(path));

				File.WriteAllText(path, File.ReadAllText(path).Replace("Health = 250", "Health = 5"));
				Assert.True(StartPlugin(path, "1.0.1", "Percent of the creature's"));
				Assert.Contains("Health = 10", File.ReadAllText(path));

				File.WriteAllText(path, File.ReadAllText(path).Replace("Name = Zombie", ""));
				Assert.True(StartPlugin(path, "1.0.1", "Percent of the creature's"));
				Assert.Contains("Name = Zombie", File.ReadAllText(path));

				File.AppendAllText(path, "[Old]\nGone = 1\n[Zombies]\nAlsoGone = a = b\n");
				Assert.True(StartPlugin(path, "1.0.1", "Percent of the creature's"));
				Assert.False(StartPlugin(path, "1.0.1", "Percent of the creature's"));
				Assert.Contains("AlsoGone = a = b", File.ReadAllText(path));
			}
			finally
			{
				Directory.Delete(folder, true);
			}
		}
	}
}
