using UnityEngine;

namespace RecentLogins.Logins
{
	/// <summary>
	/// Kriona Dev Tools' dev mode - its zz_dev command, which turns on god mode, ghost mode, debug mode and no build cost
	/// for testing, and turns them off again when given with god mode on - and the game's nospawn command, which stops
	/// creatures from spawning naturally. A login played with either on starts it again when the character first spawns
	/// </summary>
	/// <remarks>
	/// Kriona Dev Tools is found by its command's name in the game's console, so this does nothing without it, and it's
	/// left alone for a character Kriona Dev Tools doesn't let use it (see DevTools). The game allows cheats only in a
	/// world the player hosts, but a mod like Server Devcommands allows them to a server's admins, so on a server each is
	/// started once cheats are allowed. Server Devcommands only asks the server after the character spawns, while the
	/// creature spawners around them start within seconds, so natural spawning is held off from when the world loads
	/// until then
	/// </remarks>
	internal static class DevMode
	{
		/// <summary>
		/// Kriona Dev Tools' command, and the game's commands that turn off natural spawning and turn on the cheats both
		/// need
		/// </summary>
		private const string Command = "zz_dev";
		private const string NoSpawnCommand = "nospawn on";
		private const string CheatsCommand = "devcommands";

		/// <summary>
		/// How long after the character spawns dev mode and no spawn wait for cheats to be allowed, in seconds - a
		/// server's admin may get them a moment later
		/// </summary>
		private const float CheatsWait = 10f;

		/// <summary>
		/// Whether zz_dev has been run in this game, and whether the character has spawned in it yet
		/// </summary>
		private static bool ran;
		private static bool spawned;

		/// <summary>
		/// Whether dev mode and no spawn are waiting to start again, and until when, by the unscaled clock
		/// </summary>
		private static bool pendingDev;
		private static bool pendingNoSpawn;
		private static float pendingUntil;

		/// <summary>
		/// Whether natural spawning is held off until the nospawn command can run (see Loading)
		/// </summary>
		private static bool holding;

		/// <summary>
		/// Whether the character is in dev mode - zz_dev was run in this game and god mode is on
		/// </summary>
		public static bool On => (ran && Player.m_localPlayer != null && Player.m_localPlayer.InGodMode());

		/// <summary>
		/// Whether natural spawning is off, for a character who can use Kriona Dev Tools
		/// </summary>
		public static bool NoSpawn => (SpawnSystem.m_nospawn && Game.instance != null && CanUse(Game.instance.GetPlayerProfile()?.GetName()));

		/// <summary>
		/// Checks whether Kriona Dev Tools is installed and lets a character use it
		/// </summary>
		/// <param name="characterName">The character's name</param>
		/// <returns>True when its command is in the console and it lets the character use it</returns>
		private static bool CanUse(string characterName)
		{
			return(Terminal.commands.ContainsKey(Command) && DevTools.Allows(characterName));
		}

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
		/// Holds natural spawning off while the world loads, before the character first spawns in it, when their login had
		/// it off and Kriona Dev Tools lets them use it. It's let go when cheats turn out not to be allowed (see Update)
		/// </summary>
		/// <param name="login">A login of the character and the world loading</param>
		public static void Loading(Login login)
		{
			if (spawned || SpawnSystem.m_nospawn || !CanUse(login.CharacterName) || !LoginStore.WasNoSpawn(login))
			{
				return;
			}
			SpawnSystem.m_nospawn = true;
			holding = true;
		}

		/// <summary>
		/// Starts dev mode and no spawn again the first time the character spawns in a game, when their login had them on
		/// and Kriona Dev Tools lets them use it - turning on the game's dev commands first when they're off, then running
		/// each command as soon as cheats are allowed (see Update). Respawning after dying leaves them as they are
		/// </summary>
		/// <param name="login">The login just recorded</param>
		public static void Spawned(Login login)
		{
			if (spawned)
			{
				return;
			}
			spawned = true;
			if (Console.instance == null || Player.m_localPlayer == null || !CanUse(login.CharacterName))
			{
				StopWaiting();
				return;
			}
			pendingDev = (login.DevMode && !Player.m_localPlayer.InGodMode());
			pendingNoSpawn = (login.NoSpawn && (holding || !SpawnSystem.m_nospawn));
			if (!pendingDev && !pendingNoSpawn)
			{
				StopWaiting();
				return;
			}
			if (!Terminal.m_cheat)
			{
				Console.instance.TryRunCommand(CheatsCommand);
			}
			pendingUntil = Time.unscaledTime + CheatsWait;
			Update();
		}

		/// <summary>
		/// Runs zz_dev and nospawn once cheats are allowed, while they're waiting to start again, giving up after
		/// CheatsWait seconds - when the player isn't a server's admin, or no mod allows a server's admins cheats
		/// </summary>
		public static void Update()
		{
			if (!pendingDev && !pendingNoSpawn)
			{
				return;
			}
			if (Console.instance == null || Player.m_localPlayer == null)
			{
				StopWaiting();
				return;
			}
			if (Console.instance.IsCheatsEnabled())
			{
				// zz_dev turns dev mode off when god mode is already on
				bool startDev = (pendingDev && !Player.m_localPlayer.InGodMode());
				bool startNoSpawn = pendingNoSpawn;
				StopWaiting();
				if (startDev)
				{
					Console.instance.TryRunCommand(Command);
				}
				if (startNoSpawn)
				{
					Console.instance.TryRunCommand(NoSpawnCommand);
				}
				return;
			}
			if (Time.unscaledTime > pendingUntil)
			{
				StopWaiting();
				Plugin.Log.LogWarning("Couldn't start dev mode or no spawn again, since cheats aren't allowed here");
			}
		}

		/// <summary>
		/// Stops waiting to start dev mode and no spawn again, and lets natural spawning go when it's held off
		/// </summary>
		public static void StopWaiting()
		{
			pendingDev = false;
			pendingNoSpawn = false;
			if (holding)
			{
				SpawnSystem.m_nospawn = false;
				holding = false;
			}
		}

		/// <summary>
		/// Forgets the game being left, so the next starts with zz_dev not run, the character not spawned and nothing
		/// waiting to start. The game keeps nospawn on until Valheim closes, so it's turned off here, after the login has
		/// noted it, to keep it from carrying over to other logins
		/// </summary>
		public static void Ended()
		{
			if (NoSpawn)
			{
				SpawnSystem.m_nospawn = false;
			}
			ran = false;
			spawned = false;
			StopWaiting();
		}
	}
}
