using BepInEx;
using BepInEx.Logging;
using Kriona.Shared;
using Kriona.Vikings;

namespace KrionaDevTools
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	[BepInDependency(PlanBuildReload.Guid, BepInDependency.DependencyFlags.SoftDependency)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.KrionaDevTools";
		public const string PluginName = "Kriona Dev Tools";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// The plugin's log
		/// </summary>
		internal static ManualLogSource Log;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			VikingMod.Init(PluginGuid, PluginName, PluginVersion, Logger);
			AllowedCharacters.Bind(Config);
			BuildSmoke.Bind(Config);
			MapTeleportPatch.CloseMap = Config.Bind("Map", "CloseMapAfterTeleport", true, "Close the map after Ctrl + middle-click on it teleports you");
			PlanBuildReload.Enabled = Config.Bind("PlanBuild", PlanBuildReload.SettingName, true, "With PlanBuild installed, keeps its blueprints in step with the files in its search directory while the game runs - a blueprint file added there is loaded onto the Blueprint Rune, one changed, or whose thumbnail changed, is loaded again and one deleted is removed");
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			LookTeleport.ClaimKeys();
			MenuFlight.ClaimKeys();
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Reads the config file again once it has been saved, turns the mod on or off for the character being played (see
		/// AllowedCharacters), and while the mod is on, teleports the player to where they look when they ask (see
		/// LookTeleport), draws the navmesh around them when it's shown (see NavmeshView), loads PlanBuild's blueprints
		/// again as their files change when that's turned on (see PlanBuildReload), takes away the colors of the rocks
		/// PlanBuild's circle showed it would capture (see PetrifiedPieces) and starts and ends flying around the main
		/// menu's scene (see MenuFlight)
		/// </summary>
		private void Update()
		{
			watcher.Update();
			AllowedCharacters.Update();
			if (!ModSwitch.IsOn)
			{
				return;
			}
			LookTeleport.Update();
			NavmeshView.Update();
			PlanBuildReload.Update();
			PetrifiedPieces.Update();
			MenuFlight.Update();
		}

		/// <summary>
		/// As the mod is turned off, takes the navmesh away, shows the fog and mist again, stops watching PlanBuild's
		/// blueprints, stops it selecting petrified gammeltrolls (see PetrifiedPieces) and ends a flight around the main
		/// menu's scene - and as it's turned on, lets PlanBuild select the gammeltrolls already loaded
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (on)
			{
				PetrifiedPieces.AddAll();
			}
			else
			{
				NavmeshView.Stop();
				MistCommand.Show();
				PlanBuildReload.Stop();
				PetrifiedPieces.RemoveAll();
				MenuFlight.Stop();
			}
		}

		/// <summary>
		/// Stops watching the config file and PlanBuild's blueprints and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			PlanBuildReload.Stop();
			ModSwitch.Stop();
		}
	}
}
