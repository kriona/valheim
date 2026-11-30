using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using Kriona.Join;
using Kriona.Shared;

namespace TweakStats
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.TweakStats";
		public const string PluginName = "Tweak Stats";
		public const string PluginVersion = "1.0.1";

		public static ManualLogSource Log;

		/// <summary>
		/// The tweaks config file, which shares its name with the file BepInEx would create for the plugin so it sits
		/// with the other kriona mods - the plugin's only BepInEx setting mirrors Enabled for Configuration Manager with
		/// saving turned off, so BepInEx never writes to it
		/// </summary>
		public static string ConfigPath;

		/// <summary>
		/// Watches the config file, which Configuration Manager's Enabled also writes
		/// </summary>
		internal static ConfigWatcher Watcher;

		/// <summary>
		/// Writes the default config file when there isn't one, reads it, watches it for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			ConfigPath = Path.Combine(Paths.ConfigPath, PluginGuid + ".cfg");
			if (!File.Exists(ConfigPath))
			{
				WriteDefaultConfig();
			}
			Tweaks.Init(Config);
			Tweaks.Load();
			ModSwitch.Set(Tweaks.Enabled);
			Watcher = new ConfigWatcher(ConfigPath, Tweaks.Reload, Logger, null);
			JoinChoice.Init();
			ModSwitch.Start(PluginGuid, Tweaks.Switched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Reads the config file again once it has been saved, takes down the question asked as the player joined a
		/// server once that connection has gone, and while the mod is on, shows any message waiting for the player
		/// </summary>
		private void Update()
		{
			Watcher.Update();
			JoinPrompt.Update();
			if (!ModSwitch.IsOn)
			{
				return;
			}
			Tweaks.ShowPendingMessage();
		}

		/// <summary>
		/// Copies the default config file, with its explanation and examples, out of the plugin
		/// </summary>
		private void WriteDefaultConfig()
		{
			try
			{
				using (Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream("DefaultConfig.cfg"))
				using (StreamReader reader = new StreamReader(stream))
				{
					File.WriteAllText(ConfigPath, reader.ReadToEnd());
				}
			}
			catch (Exception e)
			{
				Logger.LogError("Couldn't write " + ConfigPath + ": " + e.Message);
			}
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			Watcher?.Dispose();
			ModSwitch.Stop();
		}
	}
}
