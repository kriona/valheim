using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_trydvergr console command, for seeing how a PC Dvergr looks at each thing the vikings do (see PCDvergrLook) -
	/// has the PC Dvergr nearest the player do one over and over, until it's told to stop
	/// </summary>
	internal static class TryDvergrCommand
	{
		/// <summary>
		/// The command's name and the word that ends it
		/// </summary>
		private const string Command = "vv_trydvergr";
		private const string StopWord = "stop";

		/// <summary>
		/// How far from the player the PC Dvergr, the chair and the bed are looked for, and how far it walks, runs or swims
		/// the way the player looks before turning back, in meters
		/// </summary>
		private const float Reach = 30f;
		private const float Stretch = 15f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "<" + string.Join("|", Words()) + "> - has the PC Dvergr nearest you do it over and over, until " + StopWord + " - spawn one with vv_spawnviking mistlands dvergr", Run, isCheat: true, optionsFetcher: Words);
		}

		/// <summary>
		/// Lists the words the command takes
		/// </summary>
		/// <returns>What it can do, and the word that ends it</returns>
		internal static List<string> Words()
		{
			List<string> words = new List<string>();
			foreach (TryOut what in System.Enum.GetValues(typeof(TryOut)))
			{
				if (what != TryOut.None)
				{
					words.Add(what.ToString().ToLowerInvariant());
				}
			}
			words.Add(StopWord);
			return(words);
		}

		/// <summary>
		/// Finds what a word asks for, whatever its case
		/// </summary>
		/// <param name="word">The word</param>
		/// <param name="what">Set to what it asks for, None to stop</param>
		/// <returns>False when it isn't one of the command's words</returns>
		internal static bool Parse(string word, out TryOut what)
		{
			what = TryOut.None;
			string plain = (word ?? "").ToLowerInvariant();
			if (plain == StopWord)
			{
				return(true);
			}
			return(Words().Contains(plain) && System.Enum.TryParse(plain, true, out what));
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			if (!Parse(((args.Args.Length > 1) ? args.Args[1] : ""), out TryOut what))
			{
				args.Context.AddString("Usage: " + Command + " <" + string.Join("|", Words()) + ">");
				return;
			}
			VillageLife life = Nearest(VillageLife.All, player);
			if (life == null)
			{
				args.Context.AddString("No PC Dvergr within " + Reach.ToString("F0") + " meters - spawn one with vv_spawnviking mistlands dvergr");
				return;
			}
			Component seat = null;
			if (what == TryOut.Sit)
			{
				seat = Nearest(System.Array.FindAll(Object.FindObjectsByType<Chair>(FindObjectsSortMode.None), (Chair chair) => !chair.m_inShip && chair.m_attachPoint != null), player);
			}
			else if (what == TryOut.Sleep)
			{
				seat = Nearest(System.Array.FindAll(Object.FindObjectsByType<Bed>(FindObjectsSortMode.None), (Bed bed) => bed.m_spawnPoint != null), player);
			}
			if (seat == null && (what == TryOut.Sit || what == TryOut.Sleep))
			{
				args.Context.AddString("No " + ((what == TryOut.Sit) ? "chair" : "bed") + " within " + Reach.ToString("F0") + " meters");
				return;
			}
			Vector3 ahead = player.GetLookDir();
			ahead.y = 0f;
			life.GetComponent<ZNetView>().ClaimOwnership();
			life.StartTryOut(what, life.transform.position + ahead.normalized * Stretch, seat);
			args.Context.AddString(life.LogName() + ((what == TryOut.None) ? " stopped" : " is trying out: " + what.ToString().ToLowerInvariant()));
		}

		/// <summary>
		/// Finds the one of some components nearest the player, within Reach - of the vikings, only the PC Dvergr
		/// </summary>
		/// <typeparam name="T">The kind of component</typeparam>
		/// <param name="all">The components</param>
		/// <param name="player">The player</param>
		/// <returns>The nearest, or null when there's none</returns>
		private static T Nearest<T>(IEnumerable<T> all, Player player) where T : Component
		{
			T best = null;
			float nearest = Reach;
			foreach (T each in all)
			{
				if (each == null || (each is VillageLife && !PCDvergr.Is(each.GetComponent<ZNetView>().GetZDO())))
				{
					continue;
				}
				float distance = Vector3.Distance(each.transform.position, player.transform.position);
				if (distance < nearest)
				{
					nearest = distance;
					best = each;
				}
			}
			return(best);
		}
	}
}
