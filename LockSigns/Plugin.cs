using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Kriona.Shared;
using LockSigns.Locking;
using UnityEngine;

namespace LockSigns
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.LockSigns";
		public const string PluginName = "Lock Signs";
		public const string PluginVersion = "1.0.0";

		public static ConfigEntry<KeyboardShortcut> LockKey;

		private Harmony harmony;
		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			LockKey = Config.Bind("General", "LockKey", new KeyboardShortcut(KeyCode.K), "Key to press while looking at a sign to lock or unlock it - a Unity KeyCode name, optionally with modifiers, e.g. K or LeftControl + K, and None turns the key off while keeping locked signs locked");
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			harmony = new Harmony(PluginGuid);
			harmony.PatchAll();
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and locks or unlocks the sign being looked at when the
		/// key is pressed
		/// </summary>
		private void Update()
		{
			watcher.Update();
			if (!IsLockKeyDown())
			{
				return;
			}
			Player player = Player.m_localPlayer;
			if (player == null || !player.TakeInput())
			{
				return;
			}
			GameObject hover = player.GetHoverObject();
			if (hover == null)
			{
				return;
			}
			Sign sign = hover.GetComponentInParent<Sign>();
			if (sign != null)
			{
				SignLock.Toggle(sign, player);
			}
		}

		/// <summary>
		/// Whether the lock key was pressed this frame with all of its modifiers held
		/// </summary>
		/// <returns>True when the shortcut was pressed</returns>
		private static bool IsLockKeyDown()
		{
			KeyboardShortcut shortcut = LockKey.Value;
			if (shortcut.MainKey == KeyCode.None || !ZInput.GetKeyDown(shortcut.MainKey, false))
			{
				return(false);
			}
			foreach (KeyCode modifier in shortcut.Modifiers)
			{
				if (!ZInput.GetKey(modifier, false))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			harmony?.UnpatchSelf();
		}
	}
}
