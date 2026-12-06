using BepInEx;
using BepInEx.Configuration;
using Kriona.Shared;
using UnityEngine;

namespace SwapGear
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.SwapGear";
		public const string PluginName = "Swap Gear";
		public const string PluginVersion = "1.2.2";

		public static ConfigEntry<KeyboardShortcut> SwapKey;
		public static ConfigEntry<float> PickupTimeout;
		public static ConfigEntry<bool> InstantEquip;

		private Coroutine swap;
		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			ModSwitch.Bind(Config);
			SwapKey = Config.Bind("General", "SwapKey", new KeyboardShortcut(KeyCode.Y), "Key to press while looking at an armor stand to swap your gear with what's on it - a Unity KeyCode name, optionally with modifiers, e.g. Y or LeftControl + Y");
			PickupTimeout = Config.Bind("General", "PickupTimeout", 10f, "Seconds to wait for the armor stand's items to be picked up before giving up on equipping them");
			InstantEquip = Config.Bind("General", "InstantEquip", false, "Unequip and equip gear instantly instead of taking as long as it does from the inventory");
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			KeyClaims.Add(() => SwapKey.Value.MainKey, KeyTaken);
			ModSwitch.Start(PluginGuid, null);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and while the mod is on, starts a swap when the key is
		/// pressed while looking at an armor stand with items on it
		/// </summary>
		private void Update()
		{
			watcher.Update();
			if (ModSwitch.IsOn && KeyTarget(out Player player, out ArmorStand stand))
			{
				swap = StartCoroutine(Swap.Run(player, stand));
			}
		}

		/// <summary>
		/// Checks whether the swap key starts a swap this frame, so the game leaves the press alone (see KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		private static bool KeyTaken()
		{
			return(KeyTarget(out Player _, out ArmorStand _));
		}

		/// <summary>
		/// Finds the armor stand the swap key swaps gear with this frame - none unless no swap is running and it was just
		/// pressed, with all of its modifiers held, while the player takes input and looks at an armor stand with items on
		/// it
		/// </summary>
		/// <param name="player">The local player, or null</param>
		/// <param name="stand">The armor stand, or null</param>
		/// <returns>True when there's one</returns>
		private static bool KeyTarget(out Player player, out ArmorStand stand)
		{
			player = Player.m_localPlayer;
			stand = null;
			if (Swap.Running || !KeyClaims.Pressed(SwapKey.Value) || player == null || !player.TakeInput())
			{
				return(false);
			}
			stand = Swap.GetHoveredStand(player);
			return(stand != null);
		}

		/// <summary>
		/// Stops a running swap, stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			if (swap != null)
			{
				StopCoroutine(swap);
				Swap.Running = false;
			}
			watcher?.Dispose();
			ModSwitch.Stop();
		}
	}
}
