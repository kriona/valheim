using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

namespace LightColor
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	[BepInDependency(PortalPreviewPatches.PortalPreviewGuid, BepInDependency.DependencyFlags.SoftDependency)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.LightColor";
		public const string PluginName = "Light Color";
		public const string PluginVersion = "1.5.2";

		public static ConfigEntry<KeyboardShortcut> ColorKey;
		public static ConfigEntry<string> Helmet;
		public static ConfigEntry<bool> AdminOnly;
		public static ConfigEntry<bool> AdminOnlyHelmet;

		/// <summary>
		/// Applies the one patch a dedicated server needs, in place of ModSwitch's patches
		/// </summary>
		private Harmony harmony;

		/// <summary>
		/// Applies the hand-made patches into PortalPreview while the mod is on
		/// </summary>
		private Harmony portalPreviewHarmony;

		/// <summary>
		/// Whether the game is a dedicated server, which has no player or screen and only sends its settings to players
		/// </summary>
		private bool dedicated;

		/// <summary>
		/// Reads the config file again once it has been saved - settings whose value changed fire their change events,
		/// which checks a new Helmet setting so it is stored on the player
		/// </summary>
		private ConfigWatcher watcher;

		/// <summary>
		/// The Helmet setting once checked, blank when it is blank, "default" or can't be read
		/// </summary>
		private string helmetText = "";

		/// <summary>
		/// The player and text last stored, so the player's ZDO is only written when one of them changes
		/// </summary>
		private Player storedPlayer;
		private string storedText;

		/// <summary>
		/// Whether the Helmet setting was left out of the last write because only admins can use it, so the player is
		/// only told once
		/// </summary>
		private bool helmetDenied;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			ModSwitch.Bind(Config).SettingChanged += (sender, args) => AdminSync.SendToAll();
			ColorKey = Config.Bind("General", "ColorKey", new KeyboardShortcut(KeyCode.L), "Key to press while looking at a light to type its color - a Unity KeyCode name, optionally with modifiers, e.g. L or LeftControl + L");
			Helmet = Config.Bind("General", "Helmet", "", "Color, brightness and range for the light on your equipped helmet, like the Dverger circlet, typed the same way as on a light, e.g. blue 150% 20m - other players with the mod see it too, and blank keeps the helmet's own light");
			Helmet.SettingChanged += (sender, args) => CheckHelmetText();
			CheckHelmetText();
			AdminOnly = Config.Bind("Server", "AdminOnly", false, "Only admins in the server's adminlist.txt can change colors and text glow");
			AdminOnly.SettingChanged += (sender, args) => AdminSync.SendToAll();
			AdminOnlyHelmet = Config.Bind("Server", "AdminOnlyHelmet", false, "Only admins in the server's adminlist.txt can color their equipped helmet with the Helmet setting");
			AdminOnlyHelmet.SettingChanged += (sender, args) => AdminSync.SendToAll();
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			dedicated = Application.isBatchMode;
			if (dedicated)
			{
				// A server only sends its settings, which the patch skips while the mod is off
				harmony = new Harmony(PluginGuid);
				harmony.CreateClassProcessor(typeof(ZNetPeerInfoPatch)).Patch();
			}
			else
			{
				portalPreviewHarmony = new Harmony(PluginGuid + ".portalpreview");
				KeyClaims.Add(() => ColorKey.Value.MainKey, KeyTaken);
				ModSwitch.Start(PluginGuid, OnSwitched);
				if (ModSwitch.IsOn)
				{
					PortalPreviewPatches.Apply(portalPreviewHarmony);
				}
			}
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Puts back the game's own colors on everything the mod colored and blanks the Helmet setting stored on the
		/// local player when the mod is turned off, and colors everything already loaded again when it's turned on
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private void OnSwitched(bool on)
		{
			if (on)
			{
				PortalPreviewPatches.Apply(portalPreviewHarmony);
				TintSwitch.AddAll();
				return;
			}
			portalPreviewHarmony.UnpatchSelf();
			TintSwitch.RemoveAll();
			Player player = Player.m_localPlayer;
			if (player != null && player.m_nview != null && player.m_nview.IsValid() && !string.IsNullOrEmpty(storedText))
			{
				player.m_nview.GetZDO().Set(HelmetTint.SettingsHash, "");
			}
			storedPlayer = null;
			storedText = null;
			helmetDenied = false;
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and while the mod is on, stores the Helmet setting on the
		/// local player and opens the color input for the light being looked at when the key is pressed
		/// </summary>
		private void Update()
		{
			watcher.Update();
			if (dedicated || !ModSwitch.IsOn)
			{
				return;
			}
			StoreHelmetSettings();
			if (!KeyTarget(out Player player, out LightTint tint))
			{
				return;
			}
			if (!AdminSync.CanChangeColors)
			{
				player.Message(MessageHud.MessageType.Center, AdminSync.DeniedMessage);
				return;
			}
			if (PrivateArea.CheckAccess(tint.transform.position))
			{
				tint.RequestColor();
			}
		}

		/// <summary>
		/// Reads the Helmet setting, logging and ignoring it when it can't be read
		/// </summary>
		private void CheckHelmetText()
		{
			string text = Helmet.Value.Trim();
			if (!LightSettings.TryParse(text, out LightSettings settings, out string error))
			{
				Logger.LogWarning("Couldn't read the Helmet setting \"" + text + "\": " + error);
				text = "";
			}
			else if (settings.Styles != TextStyle.None)
			{
				Logger.LogWarning("Halo, lit and outline in the Helmet setting \"" + text + "\" only work on signs, so they're ignored");
			}
			else if (settings.IsDefault())
			{
				text = "";
			}
			helmetText = text;
		}

		/// <summary>
		/// Writes the Helmet setting to the local player's ZDO when the player or the setting has changed since the last
		/// write, writing blank instead when the server lets only admins use it and the player isn't one
		/// </summary>
		private void StoreHelmetSettings()
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			bool denied = (helmetText.Length > 0 && !AdminSync.CanUseHelmet);
			string text = (denied ? "" : helmetText);
			if (player == storedPlayer && text == storedText)
			{
				return;
			}
			ZNetView nview = player.m_nview;
			if (nview == null || !nview.IsValid())
			{
				return;
			}
			nview.GetZDO().Set(HelmetTint.SettingsHash, text);
			storedPlayer = player;
			storedText = text;
			if (denied && !helmetDenied)
			{
				player.Message(MessageHud.MessageType.TopLeft, "Only admins can use the Helmet setting on this server");
			}
			helmetDenied = denied;
		}

		/// <summary>
		/// Checks whether the color key opens a light's color input this frame, or says why it can't, so the game leaves
		/// the press alone (see KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		private static bool KeyTaken()
		{
			return(KeyTarget(out Player _, out LightTint _));
		}

		/// <summary>
		/// Finds the light the color key opens the color input for this frame - none unless it was just pressed, with all
		/// of its modifiers held, while the player takes input and looks at a light with effects to color
		/// </summary>
		/// <param name="player">The local player, or null</param>
		/// <param name="tint">The light's tint, or null</param>
		/// <returns>True when there's one</returns>
		private static bool KeyTarget(out Player player, out LightTint tint)
		{
			player = Player.m_localPlayer;
			tint = null;
			if (!KeyClaims.Pressed(ColorKey.Value) || player == null || !player.TakeInput())
			{
				return(false);
			}
			GameObject hover = player.GetHoverObject();
			tint = ((hover != null) ? hover.GetComponentInParent<LightTint>() : null);
			return(tint != null && tint.HasEffects);
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			harmony?.UnpatchSelf();
			portalPreviewHarmony?.UnpatchSelf();
			ModSwitch.Stop();
		}
	}
}
