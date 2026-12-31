using HarmonyLib;
using UnityEngine.UI;
using Valheim.SettingsGui;

namespace Subtitles
{
	/// <summary>
	/// Adds the subtitles' option to the audio settings
	/// </summary>
	[HarmonyPatch(typeof(AudioSettings), nameof(AudioSettings.Initialize))]
	internal static class AudioSettingsInitializePatch
	{
		/// <summary>
		/// Puts it below continuous music
		/// </summary>
		/// <param name="__instance">The audio settings</param>
		private static void Postfix(AudioSettings __instance)
		{
			Plugin.Toggles.AddAudio(__instance.m_continousMusic);
		}
	}

	/// <summary>
	/// Lets a gamepad reach the subtitles' option in the audio settings
	/// </summary>
	[HarmonyPatch(typeof(AudioSettings), nameof(AudioSettings.OnTabOpen))]
	internal static class AudioSettingsOnTabOpenPatch
	{
		/// <summary>
		/// Links it to the options around it
		/// </summary>
		/// <param name="__instance">The audio settings</param>
		/// <param name="backButton">The settings' Back button</param>
		/// <param name="okButton">The settings' OK button</param>
		private static void Postfix(AudioSettings __instance, Button backButton, Button okButton)
		{
			Toggle toggle = Plugin.Toggles.Audio;
			if (toggle != null)
			{
				GuiUtils.SetNavigationVertical(__instance.m_continousMusic, toggle);
				GuiUtils.SetNavigationVertical(toggle, backButton);
				GuiUtils.SetNavigationUp(okButton, toggle);
			}
		}
	}

	/// <summary>
	/// Saves the subtitles' option along with the audio settings
	/// </summary>
	[HarmonyPatch(typeof(AudioSettings), nameof(AudioSettings.OnOkAsync))]
	internal static class AudioSettingsOnOkAsyncPatch
	{
		/// <summary>
		/// Turns the subtitles on or off, before the settings may close
		/// </summary>
		private static void Prefix()
		{
			Plugin.Toggles.Save(Plugin.Toggles.Audio);
		}
	}

	/// <summary>
	/// Adds the subtitles' option to the accessibility settings
	/// </summary>
	[HarmonyPatch(typeof(AccessibilitySettings), nameof(AccessibilitySettings.Initialize))]
	internal static class AccessibilitySettingsInitializePatch
	{
		/// <summary>
		/// Puts it in the empty place right of depth of field
		/// </summary>
		/// <param name="__instance">The accessibility settings</param>
		private static void Postfix(AccessibilitySettings __instance)
		{
			Plugin.Toggles.AddAccessibility(__instance.m_depthOfFieldToggle);
		}
	}

	/// <summary>
	/// Lets a gamepad reach the subtitles' option in the accessibility settings
	/// </summary>
	[HarmonyPatch(typeof(AccessibilitySettings), nameof(AccessibilitySettings.OnTabOpen))]
	internal static class AccessibilitySettingsOnTabOpenPatch
	{
		/// <summary>
		/// Links it to the options around it
		/// </summary>
		/// <param name="__instance">The accessibility settings</param>
		/// <param name="okButton">The settings' OK button</param>
		private static void Postfix(AccessibilitySettings __instance, Button okButton)
		{
			Toggle toggle = Plugin.Toggles.Accessibility;
			if (toggle != null)
			{
				GuiUtils.SetNavigationHorizontal(__instance.m_depthOfFieldToggle, toggle);
				GuiUtils.SetNavigationRight(toggle, null);
				GuiUtils.SetNavigationVertical(__instance.m_toggleBlockToggle, toggle);
				GuiUtils.SetNavigationVertical(toggle, okButton);
			}
		}
	}
}
