using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using Kriona.Shared;

namespace DvergrWood
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.DvergrWood";
		public const string PluginName = "Dvergr Wood";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// The plugin's log
		/// </summary>
		internal static ManualLogSource Log;

		/// <summary>
		/// The ID a mod that comes with this one names in a soft dependency to have BuildableByPlayer start false, as
		/// Viking Villages does - no plugin has it, so BepInEx passes over the dependency
		/// </summary>
		public const string NotBuildableByPlayerGuid = "kriona.DvergrWood.NotBuildableByPlayer";

		/// <summary>
		/// Whether players can build the Dvergr wood pieces with the hammer
		/// </summary>
		internal static ConfigEntry<bool> BuildableByPlayer;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			ModSwitch.Bind(Config);
			BuildableByPlayer = Config.Bind("General", "BuildableByPlayer", !AskedNotBuildable(), "Puts the Dvergr wood pieces on the hammer for players to build - false leaves them off, while those already built stay Dvergr wood. Starts false when a mod that comes with this one asks it to, like Viking Villages");
			BuildableByPlayer.SettingChanged += (sender, args) => OnBuildableChanged();
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Puts the Dvergr wood pieces on the hammer and dresses those loaded meanwhile as the mod is turned on, and takes
		/// them off the hammer and puts every loaded one back to a wood piece as it's turned off
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (on)
			{
				DvergrPieces.AddToHammer();
				DvergrPieces.DressLoaded();
			}
			else
			{
				DvergrPieces.RemoveFromHammer();
				DvergrPieces.UndressAll();
			}
		}

		/// <summary>
		/// Whether any installed mod has a dependency on NotBuildableByPlayerGuid - every plugin's dependencies are read
		/// before any of them wakes, so it's found whichever loads first
		/// </summary>
		/// <returns>True when a mod asks for the pieces to start off the hammer</returns>
		private static bool AskedNotBuildable()
		{
			foreach (PluginInfo info in Chainloader.PluginInfos.Values)
			{
				foreach (BepInDependency dependency in info.Dependencies)
				{
					if (dependency.DependencyGUID == NotBuildableByPlayerGuid)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Puts the Dvergr wood pieces on the hammer or takes them off as BuildableByPlayer changes, while the mod is on
		/// </summary>
		private static void OnBuildableChanged()
		{
			if (!ModSwitch.IsOn)
			{
				return;
			}
			if (BuildableByPlayer.Value)
			{
				DvergrPieces.AddToHammer();
			}
			else
			{
				DvergrPieces.RemoveFromHammer();
			}
		}

		/// <summary>
		/// Reads the config file again once it has been saved
		/// </summary>
		private void Update()
		{
			watcher.Update();
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			ModSwitch.Stop();
		}
	}
}
