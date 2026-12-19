using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using CraftingSearch.Search;
using Kriona.Shared;
using UnityEngine;

namespace CraftingSearch
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.CraftingSearch";
		public const string PluginName = "Crafting Search";
		public const string PluginVersion = "1.0.0";

		internal static ManualLogSource Log;

		/// <summary>
		/// The key that puts the cursor in the search box while the inventory is open
		/// </summary>
		public static ConfigEntry<KeyboardShortcut> SearchKey;

		/// <summary>
		/// Whether a recipe also matches by the names of its materials
		/// </summary>
		public static ConfigEntry<bool> SearchMaterials;

		/// <summary>
		/// Whether the search stays in the box after the inventory closes
		/// </summary>
		public static ConfigEntry<bool> KeepSearch;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes, claims the search key and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			ModSwitch.Bind(Config);
			SearchKey = Config.Bind("General", "SearchKey", new KeyboardShortcut(KeyCode.F), "Key to press with the inventory open to start typing in the search box, like F in the build menu - a Unity KeyCode name, optionally with modifiers, e.g. F or LeftControl + F, and None turns the key off while keeping the search box");
			SearchMaterials = Config.Bind("General", "SearchMaterials", true, "Also list the recipes that use a material whose name holds the search text, like the build menu's search does - e.g. searching bronze lists the bronze items too");
			KeepSearch = Config.Bind("General", "KeepSearch", false, "Keep the search in the box when the inventory closes, rather than emptying it");
			Config.SettingChanged += OnSettingChanged;
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			KeyClaims.Add(() => SearchKey.Value.MainKey, KeyTaken);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Takes the search box away when the mod is turned off - Update makes it again once it's back on
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (!on)
			{
				SearchBox.Remove();
			}
		}

		/// <summary>
		/// Lists the recipes again when a setting changes, so a change to SearchMaterials shows in an open inventory
		/// </summary>
		/// <param name="sender">The config file</param>
		/// <param name="e">The setting that changed</param>
		private void OnSettingChanged(object sender, SettingChangedEventArgs e)
		{
			if (ModSwitch.IsOn)
			{
				SearchBox.Refresh();
			}
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and while the mod is on, makes the search box once the
		/// inventory has loaded and puts the cursor in it when the search key is pressed
		/// </summary>
		private void Update()
		{
			watcher.Update();
			if (!ModSwitch.IsOn)
			{
				return;
			}
			SearchBox.Update();
			if (KeyTaken())
			{
				SearchBox.Focus();
			}
		}

		/// <summary>
		/// Checks whether the search key puts the cursor in the search box this frame - it was just pressed, with all of
		/// its modifiers held, while the inventory is open - so the game leaves the press alone (see KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		private static bool KeyTaken()
		{
			return(SearchBox.CanFocus() && KeyClaims.Pressed(SearchKey.Value));
		}

		/// <summary>
		/// Takes the search box away, stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			Config.SettingChanged -= OnSettingChanged;
			SearchBox.Remove();
			watcher?.Dispose();
			ModSwitch.Stop();
		}
	}
}
