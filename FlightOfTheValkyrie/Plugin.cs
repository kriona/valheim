using BepInEx;
using BepInEx.Logging;
using Kriona.Shared;
using Kriona.Talk;
using Kriona.Vikings;

namespace FlightOfTheValkyrie
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.FlightOfTheValkyrie";
		public const string PluginName = "Flight of the Valkyrie";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// The plugin's log
		/// </summary>
		internal static ManualLogSource Log;

		private ConfigWatcher watcher;

		/// <summary>
		/// Sets up the shared code, binds the settings, watches the config file for changes, shares the server's
		/// settings and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			VikingMod.Init(PluginGuid, PluginName, PluginVersion, Logger);
			ModSwitch.Bind(Config, true);
			FastTravel.Init(Config);
			ValkyrieMarker.Init(Config);
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			ConfigSync.Init(Config, ValkyrieMarker.SettingName);
			KeyClaims.Add(ValkyriePackWindow.InventoryKey, ValkyriePackWindow.KeyTaken);
			KeyClaims.Add(ValkyrieJourney.JourneyKey, ValkyrieJourney.KeyTaken);
			ModSwitch.Start(PluginGuid, ValkyrieSwitch.Changed);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Reads the config file again once it has been saved and shares or puts back the server's settings after a
		/// change, and while the mod is on, opens and keeps up a valkyrie's pack (see ValkyriePackWindow), starts the
		/// journey to Valhalla (see ValkyrieJourney), marks the valkyrie from the end of the game on the map (see
		/// ValkyrieMarker) and flies a valkyrie across the main menu (see MenuFlyover)
		/// </summary>
		private void Update()
		{
			watcher.Update();
			ConfigSync.Update();
			if (!ModSwitch.IsOn)
			{
				return;
			}
			ValkyriePackWindow.Update();
			ValkyrieJourney.Update();
			ValkyrieMarker.Update();
			MenuFlyover.Update();
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			ModSwitch.Stop();
			HiddenPrefabs.Stop();
		}
	}
}
