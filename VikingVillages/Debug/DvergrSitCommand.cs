using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_dvergrsit console command, for trying out the Dvergr's faked sitting (see DvergrSitPose) - seating the
	/// Dvergr nearest the player in the chair nearest them, or standing it up again when it's already sitting
	/// </summary>
	internal static class DvergrSitCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_dvergrsit";

		/// <summary>
		/// How far from the player the Dvergr and the chair are looked for, in meters
		/// </summary>
		internal const float Reach = 30f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[lift] [back] - seats the Dvergr nearest you in the chair nearest you, its hips lift meters above the seat (" + DvergrSitPose.DefaultLift.ToString(CultureInfo.InvariantCulture) + ") and back meters behind it (" + DvergrSitPose.DefaultBack.ToString(CultureInfo.InvariantCulture) + "), or stands it up when it's sitting and no numbers are given", Run, isCheat: true);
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
			Vector3 at = player.transform.position;
			Character dvergr = NearestDvergr(at);
			if (dvergr == null)
			{
				args.Context.AddString("No Dvergr within " + Reach.ToString("F0") + " meters");
				return;
			}
			if (DvergrSheathe.Of(dvergr) == null)
			{
				args.Context.AddString(dvergr.GetHoverName() + " doesn't have a Dvergr's skeleton");
				return;
			}
			// Where it sits is written to its ZDO, which only its owner may change
			dvergr.m_nview.ClaimOwnership();
			bool tuned = (args.Args.Length > 1);
			if (!tuned && DvergrSitPose.SeatOf(dvergr) != ZDOID.None)
			{
				DvergrSitPose.SetSeat(dvergr, null, DvergrSitPose.DefaultLift, DvergrSitPose.DefaultBack);
				args.Context.AddString(dvergr.GetHoverName() + " stood up");
				return;
			}
			float lift = ReadNumber(args, 1, DvergrSitPose.DefaultLift);
			float back = ReadNumber(args, 2, DvergrSitPose.DefaultBack);
			Chair chair = NearestChair(at);
			if (chair == null)
			{
				args.Context.AddString("No chair within " + Reach.ToString("F0") + " meters");
				return;
			}
			if (!DvergrSitPose.SetSeat(dvergr, chair, lift, back))
			{
				args.Context.AddString("The " + Localization.instance.Localize(chair.m_name) + " isn't saved in the world, so a Dvergr can't be seated in it");
				return;
			}
			args.Context.AddString(dvergr.GetHoverName() + " sat down in the " + Localization.instance.Localize(chair.m_name) + ", hips " + lift.ToString("F2", CultureInfo.InvariantCulture) + " m up and " + back.ToString("F2", CultureInfo.InvariantCulture) + " m back - run it again with no numbers to stand them up");
		}

		/// <summary>
		/// Reads a number from the command line
		/// </summary>
		/// <param name="args">The command line</param>
		/// <param name="index">Which word it is</param>
		/// <param name="fallback">The number when it's missing or isn't one</param>
		/// <returns>The number</returns>
		private static float ReadNumber(Terminal.ConsoleEventArgs args, int index, float fallback)
		{
			if (args.Args.Length > index && float.TryParse(args.Args[index], NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
			{
				return(number);
			}
			return(fallback);
		}

		/// <summary>
		/// Finds every living Dvergr within Reach of a point - Dvergr of the game's, rather than Dvergr Vikings
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>The Dvergr</returns>
		internal static List<Character> DvergrNear(Vector3 at)
		{
			return(Character.GetAllCharacters().FindAll((Character character) => character != null && !character.IsDead() && DvergrSheathe.IsFor(character) && Vector3.Distance(character.transform.position, at) < Reach));
		}

		/// <summary>
		/// Finds the living Dvergr nearest a point, within Reach - a Dvergr of the game's, rather than a Dvergr Viking
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>The Dvergr, or null when there's none</returns>
		internal static Character NearestDvergr(Vector3 at)
		{
			Character best = null;
			float nearest = Reach;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || !DvergrSheathe.IsFor(character))
				{
					continue;
				}
				float distance = Vector3.Distance(character.transform.position, at);
				if (distance < nearest)
				{
					nearest = distance;
					best = character;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds the chair nearest a point, within Reach, leaving out those on ships
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>The chair, or null when there's none</returns>
		private static Chair NearestChair(Vector3 at)
		{
			Chair best = null;
			float nearest = Reach;
			foreach (Chair chair in Object.FindObjectsByType<Chair>(FindObjectsSortMode.None))
			{
				if (chair.m_inShip)
				{
					continue;
				}
				float distance = Vector3.Distance(chair.transform.position, at);
				if (distance < nearest)
				{
					nearest = distance;
					best = chair;
				}
			}
			return(best);
		}
	}
}
