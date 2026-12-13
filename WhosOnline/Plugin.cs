using BepInEx;
using BepInEx.Configuration;
using Kriona.Shared;

namespace WhosOnline
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.WhosOnline";
		public const string PluginName = "Who's Online";
		public const string PluginVersion = "1.1.0";

		/// <summary>
		/// How long the popup stays on screen, in seconds
		/// </summary>
		public static ConfigEntry<float> PopupSeconds;

		/// <summary>
		/// How long the chat window stays open with the list, in seconds
		/// </summary>
		public static ConfigEntry<float> ChatSeconds;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			ModSwitch.Bind(Config);
			PopupSeconds = Config.Bind("Display", "PopupSeconds", 10f, new ConfigDescription("How long the popup listing who's online stays on screen, in seconds - the game's own popups for new recipes stay about 5", new AcceptableValueRange<float>(1f, 120f)));
			ChatSeconds = Config.Bind("Display", "ChatSeconds", 10f, new ConfigDescription("How long the chat window stays open with the list, in seconds, unless a newer message or opening the chat changes it", new AcceptableValueRange<float>(1f, 120f)));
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
