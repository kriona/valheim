using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_repairbuild console command, which repairs every damaged building piece loaded around the local
	/// player, or those within a given distance
	/// </summary>
	/// <remarks>
	/// Each piece is repaired the way the hammer repairs one, through WearNTear.Repair, which asks the piece's owner to
	/// set it to full health - so it works on a server, and full health takes in the world level as the game's does
	/// </remarks>
	internal static class RepairBuildCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_repairbuild";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[meters] - repairs every damaged building piece loaded around you, or those within that many meters of you", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNetScene.instance == null)
			{
				args.Context.AddString("Load into a world first");
				return;
			}
			List<string> words = new List<string>();
			for (int i = 1; i < args.Length; i++)
			{
				words.Add(args[i]);
			}
			if (!TryParseReach(words, out float reach))
			{
				args.Context.AddString("Give how many meters out from you to repair, like " + Command + " 50, or nothing to repair every piece loaded around you");
				return;
			}
			Vector3 center = player.transform.position;
			int repaired = 0;
			int checkedPieces = 0;
			foreach (WearNTear piece in WearNTear.GetAllInstances())
			{
				if (piece == null || (reach > 0f && Vector3.Distance(center, piece.transform.position) > reach))
				{
					continue;
				}
				checkedPieces++;
				if (piece.Repair())
				{
					repaired++;
				}
			}
			string where = ((reach > 0f) ? "within " + reach.ToString("0.#", CultureInfo.InvariantCulture) + " meters of you" : "loaded around you");
			args.Context.AddString("Repaired " + repaired + " of the " + checkedPieces + " building pieces " + where);
		}

		/// <summary>
		/// Reads the command's words - nothing, or how many meters out from the player to repair
		/// </summary>
		/// <param name="words">The words after the command</param>
		/// <param name="reach">How far out to repair, in meters, or 0 for every piece loaded</param>
		/// <returns>True when the words could be read</returns>
		internal static bool TryParseReach(List<string> words, out float reach)
		{
			reach = 0f;
			if (words.Count == 0)
			{
				return(true);
			}
			if (words.Count > 1)
			{
				return(false);
			}
			if (!float.TryParse(words[0], NumberStyles.Float, CultureInfo.InvariantCulture, out reach) || float.IsNaN(reach) || float.IsInfinity(reach) || reach <= 0f)
			{
				reach = 0f;
				return(false);
			}
			return(true);
		}
	}
}
