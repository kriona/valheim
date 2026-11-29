using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_job console command, for testing the vikings' jobs - having the PC or NPC viking the player looks at
	/// drop what it's doing and take up a job at once (see VillageLife.Force), or listing the jobs with what it's doing
	/// now. Only a viking this client runs can be given a job - in single player, always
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
			new Terminal.ConsoleCommand(Command, "[job] - has the viking you look at take up a job at once, whatever it's doing, when there's that work for it now - with no job, lists them", Run, isCheat: true, optionsFetcher: VillageLife.ForcedJobNames);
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
			VillageLife life = Looked(player);
			if (life == null)
			{
				args.Context.AddString("Look at a PC or NPC Viking this client runs");
				if (name.Length == 0)
				{
					args.Context.AddString("Jobs: " + string.Join(", ", VillageLife.ForcedJobNames()));
				}
				return;
			}
			string who = life.LogName();
			if (name.Length == 0 || !VillageLife.ForcedJobNames().Exists((string each) => string.Equals(each, name, System.StringComparison.OrdinalIgnoreCase)))
			{
				string doing = life.DebugJob();
				args.Context.AddString(who + " is " + ((doing.Length > 0) ? "at: " + doing : "doing nothing"));
				args.Context.AddString("Jobs: " + string.Join(", ", VillageLife.ForcedJobNames()));
				return;
			}
			bool taken = life.Force(name, out string result);
			args.Context.AddString(taken ? who + " took up " + name + ": " + result : who + " didn't take up " + name + " - " + result);
		}

		/// <summary>
		/// Finds the village life of the PC or NPC viking the player looks at, when this client runs it
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>Its life, or null when they aren't looking at one</returns>
		private static VillageLife Looked(Player player)
		{
			GameObject hovered = player.GetHoverObject();
			Humanoid viking = ((hovered != null) ? hovered.GetComponentInParent<Humanoid>() : null);
			if (viking == null || viking.IsDead() || !VikingCore.IsPlayerLikeViking(viking) || viking.m_nview == null || !viking.m_nview.IsValid() || !viking.m_nview.IsOwner())
			{
				return(null);
			}
			return(viking.GetComponent<VillageLife>());
		}
	}
}
