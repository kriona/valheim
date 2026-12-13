using System.Collections;
using HarmonyLib;

namespace RecentLogins.Startup
{
	/// <summary>
	/// Mutes the button click the main menu makes as it sets up - turning its world screen on for a moment wakes a
	/// toggle that sets itself, which its sound component takes for a click
	/// </summary>
	[HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.Awake))]
	internal static class MenuAwakePatch
	{
		/// <summary>
		/// Whether button sounds are muted while the menu sets up
		/// </summary>
		public static bool Muted { get; private set; }

		/// <summary>
		/// Mutes button sounds with QuickStart on
		/// </summary>
		private static void Prefix()
		{
			Muted = Plugin.QuickStart.Value;
		}

		/// <summary>
		/// Turns button sounds back on once the menu has set up, even when setting up failed
		/// </summary>
		private static void Finalizer()
		{
			Muted = false;
		}
	}

	/// <summary>
	/// Keeps buttons and toggles silent while the main menu sets up
	/// </summary>
	[HarmonyPatch(typeof(ButtonSfx), "PlaySfx")]
	internal static class ButtonSfxPatch
	{
		/// <summary>
		/// Skips the sound while the menu is setting up with button sounds muted
		/// </summary>
		/// <returns>False while muted</returns>
		private static bool Prefix()
		{
			return(!MenuAwakePatch.Muted);
		}
	}

	/// <summary>
	/// Skips the logos and notices the game shows while it loads, leaving only its loading screen
	/// </summary>
	[HarmonyPatch(typeof(SceneLoader), nameof(SceneLoader.Awake))]
	internal static class SceneLoaderAwakePatch
	{
		/// <summary>
		/// Turns the logos and notices off with QuickStart on
		/// </summary>
		/// <param name="__instance">The loading screen</param>
		private static void Postfix(SceneLoader __instance)
		{
			if (!Plugin.QuickStart.Value)
			{
				return;
			}
			__instance._showLogos = false;
			__instance._showHealthWarning = false;
			__instance._showSaveNotification = false;
		}
	}

	/// <summary>
	/// Skips the intro cinematic, fading the main menu in right away
	/// </summary>
	[HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.TryPlayIntroCinematic))]
	internal static class IntroCinematicPatch
	{
		/// <summary>
		/// Fades the menu in at once in place of the cinematic with QuickStart on, leaving the game's own way when it's
		/// joining a server from an invite or the command line, where the menu stays hidden
		/// </summary>
		/// <param name="__instance">The main menu</param>
		/// <param name="__result">The coroutine the menu runs</param>
		/// <returns>False when the menu is shown here</returns>
		private static bool Prefix(FejdStartup __instance, ref IEnumerator __result)
		{
			if (!Plugin.QuickStart.Value || __instance.m_queuedJoinServer != ServerJoinData.None || MatchmakingManager.HasPendingInvite())
			{
				return(true);
			}
			__result = ShowMenu(__instance);
			return(false);
		}

		/// <summary>
		/// Fades the menu in as the game does when its Skip Intro Cinematic setting is on
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <returns>The coroutine, which ends at once</returns>
		private static IEnumerator ShowMenu(FejdStartup menu)
		{
			menu.m_menuAnimator.SetTrigger("FadeIn");
			yield break;
		}
	}
}
