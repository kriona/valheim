using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_dvergrride console command, for watching a Dvergr ride (see DvergrSitPose) - having the Dvergr traveler
	/// nearest the player ride in again from out past the village's edge, or set off at once (see EnvoyLife.RideInAgain
	/// and LeaveNow), holding the Dvergr nearest them in the saddle of the saddled animal nearest them, and trying out
	/// other saddle shapes
	/// </summary>
	internal static class DvergrRideCommand
	{
		/// <summary>
		/// The command's name and the words for its parts
		/// </summary>
		private const string Command = "vv_dvergrride";
		private const string OutWord = "out";
		private const string HoldWord = "hold";
		private const string PoseWord = "pose";

		/// <summary>
		/// How far past the village's edge a traveler starts riding in, in meters, unless given - and the least and most
		/// it can be given
		/// </summary>
		private const float DefaultMeters = 60f;
		private const float MinMeters = 10f;
		private const float MaxMeters = 300f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[meters|" + OutWord + "|" + HoldWord + "|" + PoseWord + " [" + string.Join("] [", DvergrRideShape.Names) + "]] - has the Dvergr traveler nearest you ride in again from meters (" + DefaultMeters.ToString("F0") + ") past the village's edge on your side, or set off at once with " + OutWord + ", riding on while you follow. " + HoldWord + " holds the Dvergr nearest you in the saddle of the saddled animal nearest you until it's run again, and " + PoseWord + " sets the saddle shape riding Dvergr take in your game, putting back their own with no numbers", Run, isCheat: true);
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
			string word = ((args.Args.Length > 1) ? args.Args[1].ToLowerInvariant() : "");
			if (word == PoseWord)
			{
				Pose(args);
				return;
			}
			if (word == HoldWord)
			{
				Hold(args, player.transform.position);
				return;
			}
			EnvoyLife traveler = NearestTraveler(player.transform.position);
			if (traveler == null)
			{
				args.Context.AddString("No Dvergr traveler is loaded - send one with vv_event traveler <Mistlands|Ashlands> dvergr pet");
				return;
			}
			if (word == OutWord)
			{
				string refused = traveler.LeaveNow();
				args.Context.AddString(refused ?? traveler.LogName() + " sets off - follow them to keep them riding, as they're gone once no player is within " + VillageDeparted.GoneReach.ToString("F0") + " meters, or " + TravelerPets.FlownGoneReach.ToString("F0") + " flying");
				return;
			}
			float meters = DefaultMeters;
			if (word.Length > 0 && !float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out meters))
			{
				args.Context.AddString("Give how many meters past the village's edge to start, " + OutWord + ", " + HoldWord + " or " + PoseWord);
				return;
			}
			meters = Mathf.Clamp(meters, MinMeters, MaxMeters);
			string why = traveler.RideInAgain(player.transform.position, meters);
			args.Context.AddString(why ?? traveler.LogName() + " rides in again from " + meters.ToString("F0") + " meters past the village's edge");
		}

		/// <summary>
		/// Holds the Dvergr nearest a point in the saddle of the saddled animal nearest it, or lets it go when it's held -
		/// a Dvergr traveler with its day waiting meanwhile, and one of the game's out in the world with its AI paused (see
		/// DvergrSitPose). One of a Dvergr envoy is left alone, its day not waiting for it
		/// </summary>
		/// <param name="args">The command line</param>
		/// <param name="at">The point</param>
		private static void Hold(Terminal.ConsoleEventArgs args, Vector3 at)
		{
			Character dvergr = DvergrSitCommand.NearestDvergr(at);
			if (dvergr == null)
			{
				args.Context.AddString("No Dvergr within " + DvergrSitCommand.Reach.ToString("F0") + " meters");
				return;
			}
			EnvoyLife life = dvergr.GetComponent<EnvoyLife>();
			if (life != null && !life.IsTraveler())
			{
				args.Context.AddString(life.LogName() + " is one of an envoy - try a Dvergr traveler, or one of the game's out in the world");
				return;
			}
			if (life != null && life.Held())
			{
				life.LetGoOfHold(true);
				args.Context.AddString(life.LogName() + " got off");
				return;
			}
			// Which animal it rides is written to its ZDO, which only its owner may change
			dvergr.m_nview.ClaimOwnership();
			if (life == null && DvergrSitPose.MountOf(dvergr) != ZDOID.None)
			{
				DvergrSitPose.SetMount(dvergr, null);
				args.Context.AddString(dvergr.GetHoverName() + " got off");
				return;
			}
			Character mount = NearestSaddled(at, dvergr);
			if (mount == null)
			{
				args.Context.AddString("No saddled animal within " + DvergrSitCommand.Reach.ToString("F0") + " meters");
				return;
			}
			if (life != null)
			{
				string why = life.HoldOn(mount);
				args.Context.AddString(why ?? life.LogName() + " got on the " + mount.GetHoverName() + " - run it again to get them off");
				return;
			}
			if (!DvergrSitPose.SetMount(dvergr, mount))
			{
				args.Context.AddString("The " + mount.GetHoverName() + " isn't saved in the world, so a Dvergr can't ride it");
				return;
			}
			args.Context.AddString(dvergr.GetHoverName() + " got on the " + mount.GetHoverName() + " - run it again to get them off");
		}

		/// <summary>
		/// Sets numbers of the saddle shape riding Dvergr take in this game in place of their animal's own, keeping those
		/// not given or not numbers, or puts back their own with none given, and says the shape (see DvergrRideShape)
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Pose(Terminal.ConsoleEventArgs args)
		{
			if (args.Args.Length <= 2)
			{
				DvergrRideShape.Clear();
				DvergrSitPose.PoseRidersAgain();
				args.Context.AddString("Riding Dvergr take their own saddle shape: " + DvergrRideShape.Describe());
				return;
			}
			float?[] numbers = new float?[DvergrRideShape.Count];
			List<string> unread = new List<string>();
			for (int i = 0; i < DvergrRideShape.Count && i + 2 < args.Args.Length; i++)
			{
				if (float.TryParse(args.Args[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
				{
					numbers[i] = number;
				}
				else
				{
					unread.Add(DvergrRideShape.Names[i]);
				}
			}
			DvergrRideShape.Tune(numbers);
			DvergrSitPose.PoseRidersAgain();
			args.Context.AddString("Riding Dvergr take this saddle shape in your game: " + DvergrRideShape.Describe() + ((unread.Count > 0) ? " - kept " + string.Join(", ", unread) + ", which weren't numbers" : "") + ". Run it with no numbers to put back their own");
		}

		/// <summary>
		/// Finds the Dvergr traveler loaded nearest a point, run by this client or any other
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>Its life, or null when none is loaded</returns>
		private static EnvoyLife NearestTraveler(Vector3 at)
		{
			EnvoyLife best = null;
			float nearest = float.MaxValue;
			foreach (EnvoyLife life in EnvoyLife.All)
			{
				if (life == null || life.Gone() || !life.IsTraveler())
				{
					continue;
				}
				float distance = Vector3.Distance(life.transform.position, at);
				if (distance < nearest)
				{
					nearest = distance;
					best = life;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds the living animal with a saddle on nearest a point, within DvergrSitCommand.Reach
		/// </summary>
		/// <param name="at">The point</param>
		/// <param name="not">A creature to leave out</param>
		/// <returns>The animal, or null when there's none</returns>
		private static Character NearestSaddled(Vector3 at, Character not)
		{
			Character best = null;
			float nearest = DvergrSitCommand.Reach;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == not || character.IsDead() || character.IsPlayer() || DvergrSitPose.SaddleOf(character.gameObject) == null)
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
	}
}
