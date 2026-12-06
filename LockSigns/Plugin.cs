using BepInEx;
using BepInEx.Configuration;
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

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			ModSwitch.Bind(Config);
			LockKey = Config.Bind("General", "LockKey", new KeyboardShortcut(KeyCode.K), "Key to press while looking at a sign to lock or unlock it - a Unity KeyCode name, optionally with modifiers, e.g. K or LeftControl + K, and None turns the key off while keeping locked signs locked");
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			KeyClaims.Add(() => LockKey.Value.MainKey, KeyTaken);
			ModSwitch.Start(PluginGuid, null);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and while the mod is on, locks or unlocks the sign being
		/// looked at when the key is pressed
		/// </summary>
		private void Update()
		{
			watcher.Update();
			if (ModSwitch.IsOn && KeyTarget(out Player player, out Sign sign))
			{
				SignLock.Toggle(sign, player);
			}
		}

		/// <summary>
		/// Checks whether the lock key locks or unlocks a sign this frame, so the game leaves the press alone (see
		/// KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		private static bool KeyTaken()
		{
			return(KeyTarget(out Player _, out Sign _));
		}

		/// <summary>
		/// Finds the sign the lock key locks or unlocks this frame - none unless it was just pressed, with all of its
		/// modifiers held, while the player takes input and looks at a sign
		/// </summary>
		/// <param name="player">The local player, or null</param>
		/// <param name="sign">The sign, or null</param>
		/// <returns>True when there's one</returns>
		private static bool KeyTarget(out Player player, out Sign sign)
		{
			player = Player.m_localPlayer;
			sign = null;
			if (!KeyClaims.Pressed(LockKey.Value) || player == null || !player.TakeInput())
			{
				return(false);
			}
			GameObject hover = player.GetHoverObject();
			sign = ((hover != null) ? hover.GetComponentInParent<Sign>() : null);
			return(sign != null);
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
