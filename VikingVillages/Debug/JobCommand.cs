using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_job console command, for testing the vikings' jobs - having the PC or NPC viking the player looks at,
	/// or else the nearest one near them that can, drop what it's doing and take up a job at once (see VillageLife.Force),
	/// or listing the jobs with what the viking looked at is doing now. Only a viking this client runs can be given a job
	/// - in single player, always
	/// </summary>
	internal static class JobCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_job";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[job] - has the viking you look at, or else the nearest one that can, take up a job at once, whatever it's doing, when there's that work for it now - with no job, lists them", Run, isCheat: true, optionsFetcher: VillageLife.ForcedJobNames);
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
			string name = ((args.Args.Length > 1) ? args.Args[1] : "");
			bool known = VillageLife.ForcedJobNames().Exists((string each) => string.Equals(each, name, System.StringComparison.OrdinalIgnoreCase));
			VillageLife life = Looked(player);
			if (life != null && !known)
			{
				string doing = life.DebugJob();
				args.Context.AddString(life.LogName() + " is " + ((doing.Length > 0) ? "at: " + doing : "doing nothing"));
				args.Context.AddString("Jobs: " + string.Join(", ", VillageLife.ForcedJobNames()));
				return;
			}
			if (!known)
			{
				args.Context.AddString(((name.Length > 0) ? "There's no job called " + name + ". " : "") + "Jobs: " + string.Join(", ", VillageLife.ForcedJobNames()));
				return;
			}
			if (life != null)
			{
				bool taken = life.Force(name, out string result);
				args.Context.AddString(taken ? life.LogName() + " took up " + name + ": " + result : life.LogName() + " didn't take up " + name + " - " + result);
				return;
			}
			ForceNearest(args, player, name);
		}

		/// <summary>
		/// Gives a job to the nearest viking near the player who can take it up (see Nearby), trying each in turn from
		/// the nearest - each keeping its job until it finds the work, so those with none for it carry on as they were
		/// </summary>
		/// <param name="args">The command line, which the result is written to</param>
		/// <param name="player">The player</param>
		/// <param name="name">The job's name</param>
		private static void ForceNearest(Terminal.ConsoleEventArgs args, Player player, string name)
		{
			List<VillageLife> nearby = Nearby(player);
			if (nearby.Count == 0)
			{
				args.Context.AddString("Look at a PC or NPC Viking this client runs, or stand within " + PickReach.ToString("F0") + " meters of one");
				return;
			}
			List<string> refusals = new List<string>();
			foreach (VillageLife life in nearby)
			{
				if (life.Force(name, out string result, true))
				{
					args.Context.AddString(life.LogName() + ", " + Utils.DistanceXZ(life.transform.position, player.transform.position).ToString("F0") + "m away, took up " + name + ": " + result);
					return;
				}
				refusals.Add(life.LogName() + " - " + result);
			}
			args.Context.AddString("None of the " + nearby.Count + " Vikings within " + PickReach.ToString("F0") + " meters took up " + name + ":");
			for (int i = 0; i < refusals.Count && i < RefusalsShown; i++)
			{
				args.Context.AddString("  " + refusals[i]);
			}
			if (refusals.Count > RefusalsShown)
			{
				args.Context.AddString("  and " + (refusals.Count - RefusalsShown) + " more");
			}
		}

		/// <summary>
		/// How far from the player a viking can be to be given a job when they look at none, in meters, and how many of
		/// those who wouldn't take it up are named
		/// </summary>
		private const float PickReach = 50f;
		private const int RefusalsShown = 5;

		/// <summary>
		/// Finds the village life of the PC or NPC viking the player looks at, when it can be given a job (see Givable)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>Its life, or null when they aren't looking at one</returns>
		private static VillageLife Looked(Player player)
		{
			GameObject hovered = player.GetHoverObject();
			Humanoid viking = ((hovered != null) ? hovered.GetComponentInParent<Humanoid>() : null);
			return(Givable(viking) ? viking.GetComponent<VillageLife>() : null);
		}

		/// <summary>
		/// Lists the vikings within PickReach of the player that can be given a job (see Givable) and aren't visitors or
		/// out on a quest, nearest first
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>Their village lives</returns>
		private static List<VillageLife> Nearby(Player player)
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(player.transform.position, PickReach, near);
			near.Sort((Character a, Character b) => Utils.DistanceXZ(a.transform.position, player.transform.position).CompareTo(Utils.DistanceXZ(b.transform.position, player.transform.position)));
			List<VillageLife> lives = new List<VillageLife>();
			foreach (Character character in near)
			{
				Humanoid viking = (character as Humanoid);
				if (!Givable(viking) || Traveler.Is(viking) || viking.m_nview.GetZDO().GetString(VillageQuests.QuestIdKey, "").Length > 0)
				{
					continue;
				}
				VillageLife life = viking.GetComponent<VillageLife>();
				if (life != null && life.IsActive())
				{
					lives.Add(life);
				}
			}
			return(lives);
		}

		/// <summary>
		/// Checks whether a viking can be given a job - a PC or NPC viking, alive, that this client runs
		/// </summary>
		/// <param name="viking">The viking, or null</param>
		/// <returns>True when it can</returns>
		private static bool Givable(Humanoid viking)
		{
			return(viking != null && !viking.IsDead() && VikingCore.IsPlayerLikeViking(viking) && viking.m_nview != null && viking.m_nview.IsValid() && viking.m_nview.IsOwner() && viking.GetComponent<VillageLife>() != null);
		}
	}
}
