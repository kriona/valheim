using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Kriona.Join;
using Kriona.Shared;

namespace BuildWater
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	[BepInDependency(WaterCategory.JotunnGuid, BepInDependency.DependencyFlags.SoftDependency)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.BuildWater";
		public const string PluginName = "Build Water";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// The plugin's log
		/// </summary>
		internal static ManualLogSource Log;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes, sets up the question asked when joining a server that
		/// requires the mod while it's off, and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			ConfigEntry<bool> enabled = ModSwitch.Bind(Config);
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			JoinChoice.Init(enabled, watcher);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Puts the water pieces on the hammer as the mod is turned on, and takes them off as it's turned off - the water
		/// already built is kept out of the world meanwhile (see HiddenPrefabs)
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (on)
			{
				WaterPieces.AddToHammer();
			}
			else
			{
				WaterPieces.RemoveFromHammer();
			}
			WaterPieces.Refresh();
		}

		/// <summary>
		/// Reads the config file again once it has been saved, takes down the joining question once its connection is
		/// gone, and runs the water while the mod is on
		/// </summary>
		private void Update()
		{
			watcher.Update();
			JoinPrompt.Update();
			if (ModSwitch.IsOn)
			{
				WaterBlock.Step();
			}
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			HiddenPrefabs.Stop();
			ModSwitch.Stop();
		}
	}
}
