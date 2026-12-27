using HarmonyLib;
using Kriona.Shared;

namespace RecentLogins.Logins
{
	/// <summary>
	/// Notes the server the player chose to join, since the game only keeps its address once connecting
	/// </summary>
	[HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.JoinServer))]
	internal static class JoinServerPatch
	{
		/// <summary>
		/// Notes the server about to be joined
		/// </summary>
		/// <param name="__instance">The main menu</param>
		private static void Prefix(FejdStartup __instance)
		{
			JoiningServer.Set(__instance.m_joinServer);
		}
	}

	/// <summary>
	/// Records a login each time the local player spawns - the first time in a world shows the login worked, and
	/// spawning again after dying keeps the same login first
	/// </summary>
	[HarmonyPatch(typeof(Game), nameof(Game.SpawnPlayer))]
	internal static class SpawnPlayerPatch
	{
		/// <summary>
		/// Records the character and the world they spawned in, with the server it's on when it isn't the player's own
		/// </summary>
		/// <param name="__instance">The game</param>
		private static void Postfix(Game __instance)
		{
			Login login = CurrentLogin.Make(__instance);
			if (login == null)
			{
				return;
			}
			LoginStore.Record(login);
			DevMode.Spawned(login);
		}
	}

	/// <summary>
	/// Turns natural spawning off for a login that had it off, as the world around the character starts loading (see
	/// DevMode.Loading)
	/// </summary>
	[HarmonyPatch(typeof(Game), nameof(Game._RequestRespawn))]
	internal static class RequestRespawnPatch
	{
		/// <summary>
		/// Turns it off once the game is connected and knows its world, which is before the character first spawns
		/// </summary>
		/// <param name="__instance">The game</param>
		private static void Postfix(Game __instance)
		{
			Login login = CurrentLogin.Make(__instance);
			if (login != null)
			{
				DevMode.Loading(login);
			}
		}
	}

	/// <summary>
	/// Notes each command run in the console or chat, so a game where Kriona Dev Tools' zz_dev was run is known (see
	/// DevMode)
	/// </summary>
	[HarmonyPatch(typeof(Terminal), nameof(Terminal.TryRunCommand))]
	internal static class TryRunCommandPatch
	{
		/// <summary>
		/// Notes the command
		/// </summary>
		/// <param name="text">The command line</param>
		private static void Prefix(string text)
		{
			DevMode.Noted(text);
		}
	}

	/// <summary>
	/// Marks the login being played as played now each time the game saves the character, so a game that crashes
	/// still shows about when it was last played, and notes a later boss they've killed since and whether they're in
	/// dev mode or have natural spawning off
	/// </summary>
	[HarmonyPatch(typeof(Game), nameof(Game.SavePlayerProfile))]
	internal static class SavePlayerProfilePatch
	{
		/// <summary>
		/// Marks the login played now, with the latest boss the character has killed and whether they're in dev mode or
		/// have natural spawning off
		/// </summary>
		/// <param name="__instance">The game</param>
		private static void Postfix(Game __instance)
		{
			LoginStore.StillPlaying(false, BossReader.Killed(__instance.GetPlayerProfile()), DevMode.On, DevMode.NoSpawn);
		}
	}

	/// <summary>
	/// Marks the login being played as played now when the player logs off - logging out, quitting or losing the
	/// connection to the server, which all shut the game down
	/// </summary>
	[HarmonyPatch(typeof(Game), nameof(Game.Shutdown))]
	internal static class ShutdownPatch
	{
		/// <summary>
		/// Marks the login played now, with the latest boss the character has killed and whether they're in dev mode or
		/// have natural spawning off, and ends it, the first time the game shuts down
		/// </summary>
		/// <param name="__instance">The game</param>
		private static void Prefix(Game __instance)
		{
			if (!__instance.m_shuttingDown)
			{
				LoginStore.StillPlaying(true, BossReader.Killed(__instance.GetPlayerProfile()), DevMode.On, DevMode.NoSpawn);
				DevMode.Ended();
			}
		}
	}

	/// <summary>
	/// Takes a deleted world's or character's logins out of the list, whether deleted from the world or character
	/// screen or from Manage Saves - kept while the mod is off so the list never names a save that's gone
	/// </summary>
	[KeepPatched]
	[HarmonyPatch(typeof(SaveSystem), nameof(SaveSystem.Delete))]
	internal static class SaveDeletePatch
	{
		/// <summary>
		/// Forgets the save's logins once its last main file is gone, leaving them when only a backup was deleted or
		/// the save was moved between local and cloud storage
		/// </summary>
		/// <param name="file">The file deleted</param>
		/// <param name="__result">Whether every one of its files was deleted</param>
		private static void Postfix(SaveFile file, bool __result)
		{
			SaveWithBackups save = file?.ParentSaveWithBackups;
			if (!__result || save == null || !save.IsDeleted)
			{
				return;
			}
			LoginStore.Forget(save.ParentSaveCollection.m_dataType, save.Name);
		}
	}
}
