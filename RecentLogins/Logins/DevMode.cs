using UnityEngine;

namespace RecentLogins.Logins
{
	/// <summary>
	/// Kriona Dev Tools' dev mode - its zz_dev command, which turns on god mode, ghost mode, debug mode and no build cost
	/// for testing, and turns them off again when given with god mode on. A login played in it starts it again when the
	/// character first spawns
	/// </summary>
	/// <remarks>
	/// The command is found by its name in the game's console, so this does nothing without Kriona Dev Tools, and it's
	/// left alone for a character Kriona Dev Tools doesn't let use it (see DevTools). The game allows cheats only in a world the player hosts, but a mod like Server Devcommands
	/// allows them to a server's admins, so on a server dev mode is started once cheats are allowed
	/// </remarks>
	internal static class DevMode
	{
		/// <summary>
		/// Kriona Dev Tools' command, and the game's command that turns on the cheats it needs
		/// </summary>
		private const string Command = "zz_dev";
		private const string CheatsCommand = "devcommands";

		/// <summary>
		/// How long after the character spawns dev mode waits for cheats to be allowed, in seconds - a server's admin
		/// may get them a moment later
		/// </summary>
		private const float CheatsWait = 10f;

		/// <summary>
		/// Whether zz_dev has been run in this game, and whether the character has spawned in it yet
		/// </summary>
		private static bool ran;
		private static bool spawned;

		/// <summary>
		/// Whether dev mode is waiting to start again, and until when, by the unscaled clock
		/// </summary>
		private static bool pending;
		private static float pendingUntil;

		/// <summary>
		/// Whether the character is in dev mode - zz_dev was run in this game and god mode is on
		/// </summary>
		public static bool On => (ran && Player.m_localPlayer != null && Player.m_localPlayer.InGodMode());

		/// <summary>
		/// Notes a command run in the console or chat, so a game where zz_dev was run by a character who can use it is
		/// known
		/// </summary>
		/// <param name="text">The command line</param>
		public static void Noted(string text)
		{
			if (IsCommand(text) && Game.instance != null && DevTools.Allows(Game.instance.GetPlayerProfile()?.GetName()))
			{
				ran = true;
			}
		}

		/// <summary>
		/// Checks whether a command line runs zz_dev
		/// </summary>
		/// <param name="text">The command line, or null</param>
		/// <returns>True when its first word is zz_dev, in any case</returns>
		internal static bool IsCommand(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return(false);
			}
			string first = text.Trim().Split(' ')[0];
			return(string.Equals(first, Command, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Starts dev mode again the first time the character spawns in a game, when their login was in it and Kriona Dev
		/// Tools lets them use it - turning on
		/// the game's dev commands first when they're off, as the player did before running zz_dev, then running it as
		/// soon as cheats are allowed (see Update). Respawning after dying leaves it as it is
		/// </summary>
		/// <param name="login">The login just recorded</param>
		public static void Spawned(Login login)
		{
			if (spawned)
			{
				return;
			}
			spawned = true;
			if (!login.DevMode || !DevTools.Allows(login.CharacterName) || Console.instance == null || !Terminal.commands.ContainsKey(Command) || Player.m_localPlayer == null || Player.m_localPlayer.InGodMode())
			{
				return;
			}
			if (!Terminal.m_cheat)
			{
				Console.instance.TryRunCommand(CheatsCommand);
			}
			pending = true;
			pendingUntil = Time.unscaledTime + CheatsWait;
			Update();
		}

		/// <summary>
		/// Runs zz_dev once cheats are allowed, while dev mode is waiting to start again, giving up after CheatsWait
		/// seconds - when the player isn't a server's admin, or no mod allows a server's admins cheats
		/// </summary>
		public static void Update()
		{
			if (!pending)
			{
				return;
			}
			if (Console.instance == null || Player.m_localPlayer == null || Player.m_localPlayer.InGodMode())
			{
				pending = false;
				return;
			}
			if (Console.instance.IsCheatsEnabled())
			{
				pending = false;
				Console.instance.TryRunCommand(Command);
				return;
			}
			if (Time.unscaledTime > pendingUntil)
			{
				pending = false;
				Plugin.Log.LogWarning("Couldn't start Kriona Dev Tools' dev mode again, since cheats aren't allowed here");
			}
		}

		/// <summary>
		/// Forgets the game being left, so the next starts with zz_dev not run, the character not spawned and dev mode not
		/// waiting to start
		/// </summary>
		public static void Ended()
		{
			ran = false;
			spawned = false;
			pending = false;
		}
	}
}
