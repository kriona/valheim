using BepInEx;
using Kriona.Shared;

namespace WhosOnline
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.WhosOnline";
		public const string PluginName = "Who's Online";
		public const string PluginVersion = "1.0.1";

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the Enabled setting, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			ModSwitch.Bind(Config);
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// When the mod is turned on, counts the list as shown for a connection whose player has already spawned, so it
		/// shows on the next connection rather than on a respawn after death
		/// </summary>
		/// <remarks>
		/// The patch that clears the flag on each connection is removed while the mod is off, so the flag is set again
		/// here from whether a player is in the world
		/// </remarks>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (on)
			{
				Online.Shown = (Player.m_localPlayer != null);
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
