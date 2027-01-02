using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Kriona.Shared;
using Loadstone.Wards;
using UnityEngine;

namespace Loadstone
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.Loadstone";
		public const string PluginName = "Loadstone";
		public const string PluginVersion = "1.1.0";

		/// <summary>
		/// The key that cycles what the ward looked at keeps loaded
		/// </summary>
		public static ConfigEntry<KeyboardShortcut> CycleKey;

		/// <summary>
		/// Whether a ward you build lets in the players of the wards around it that you can use
		/// </summary>
		public static ConfigEntry<bool> ShareAccess;

		internal static ManualLogSource Log;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes, claims the key and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			ModSwitch.Bind(Config);
			CycleKey = Config.Bind("General", "CycleKey", new KeyboardShortcut(KeyCode.J), "Key to press while looking at a ward you built or that lets you in to change what it keeps loaded - not kept loaded, loaded when a player is near, loaded through a portal, or always loaded - a Unity KeyCode name, optionally with modifiers, e.g. J or LeftControl + J, and None turns the key off while keeping what each ward keeps loaded");
			ShareAccess = Config.Bind("General", "ShareAccess", true, "true has a ward you build let in the players of the wards its circle overlaps that you can use yourself - the player who built each and the players added to it - so they don't have to be online to be added, while false leaves it letting in only you, as the game does");
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			KeyClaims.Add(() => CycleKey.Value.MainKey, WardKey.KeyTaken);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Forgets the wards found and the areas run once the mod is turned off, so the world around them unloads as the
		/// game unloads what a player leaves behind - and once it's back on, the server finds them again
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			LoadstoneWards.Forget();
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and while the mod is on, changes the ward looked at when
		/// the key is pressed and keeps the wards' areas running
		/// </summary>
		private void Update()
		{
			watcher.Update();
			if (!ModSwitch.IsOn)
			{
				return;
			}
			WardKey.Update();
			LoadstoneWards.Update();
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
