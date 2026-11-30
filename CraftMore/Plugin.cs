using BepInEx;
using Kriona.Shared;

namespace CraftMore
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.CraftMore";
		public const string PluginName = "Craft More";
		public const string PluginVersion = "1.0.2";

		/// <summary>
		/// Watches the config file, which Configuration Manager changes also write
		/// </summary>
		internal static ConfigWatcher Watcher;

		/// <summary>
		/// Mirrors the settings for Configuration Manager, reads the config file, watches it for changes and applies
		/// the patches
		/// </summary>
		private void Awake()
		{
			CraftConfig.Init(Config);
			CraftConfig.Start();
			Watcher = new ConfigWatcher(CraftConfig.FilePath, CraftConfig.Load, Logger, PluginName);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Takes the hints off the crafting panel and gives the game back its own multi-craft amount when the mod is
		/// turned off
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (!on)
			{
				CraftHint.Remove();
				Craft.Stop();
			}
		}

		/// <summary>
		/// Reads the config file again once it has been saved
		/// </summary>
		private void Update()
		{
			Watcher.Update();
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
