using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Kriona.Shared;
using Kriona.Vikings;
using RecentLogins.Logins;
using RecentLogins.Menu;
using RecentLogins.Settings;

namespace RecentLogins
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.RecentLogins";
		public const string PluginName = "Recent Logins";
		public const string PluginVersion = "1.0.0";

		internal static ManualLogSource Log;

		/// <summary>
		/// Whether the game skips its logos and intro cinematic, fading the main menu in once it's loaded
		/// </summary>
		internal static ConfigEntry<bool> QuickStart;

		private ConfigEntry<int> count;
		private ConfigEntry<Corner> corner;
		private ConfigEntry<int> fontSize;
		private ConfigEntry<int> margin;
		private BossBorders borders;
		private readonly LoginMenu menu = new LoginMenu();

		/// <summary>
		/// Binds the settings, reads the name colors, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			VikingMod.Init(PluginGuid, PluginName, PluginVersion, Logger);
			SettingsFile.Prepare(Config);
			ModSwitch.Bind(Config);
			count = Config.Bind("General", "Count", 4, new ConfigDescription("Number of recent logins to show - each is a character and the world they played, on a server or your own", new AcceptableValueRange<int>(1, 20)));
			QuickStart = Config.Bind("General", "QuickStart", false, "Skip the logos and the intro cinematic when Valheim starts, so the main menu fades in as soon as the game has loaded");
			corner = Config.Bind("Display", "Position", Corner.TopRight, "Corner of the main menu the list sits in - it runs down from a top corner and up from a bottom one, most recent first");
			fontSize = Config.Bind("Display", "FontSize", 20, new ConfigDescription("Size of the text on each login's card - the title takes the size of the main menu's buttons", new AcceptableValueRange<int>(8, 60)));
			margin = Config.Bind("Display", "Margin", 20, new ConfigDescription("Gap between the list and the edges of the screen", new AcceptableValueRange<int>(0, 500)));
			borders = new BossBorders(Config);
			SettingsFile.Start(Logger, PluginName);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Removes the list from the main menu and stops waiting to start dev mode and no spawn again when the mod is
		/// turned off
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private void OnSwitched(bool on)
		{
			if (!on)
			{
				menu.Destroy();
				DevMode.StopWaiting();
			}
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and starts dev mode and no spawn again once cheats are
		/// allowed for a login that had them on (see DevMode)
		/// </summary>
		private void Update()
		{
			SettingsFile.Update();
			if (ModSwitch.IsOn)
			{
				DevMode.Update();
			}
		}

		/// <summary>
		/// Shows or hides the list on the main menu after the menu has updated, while the mod is on
		/// </summary>
		private void LateUpdate()
		{
			if (!ModSwitch.IsOn)
			{
				return;
			}
			menu.Update(count.Value, corner.Value, fontSize.Value, margin.Value, borders);
		}

		/// <summary>
		/// Removes the list, stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			menu.Destroy();
			SettingsFile.Stop();
			ModSwitch.Stop();
		}
	}
}
