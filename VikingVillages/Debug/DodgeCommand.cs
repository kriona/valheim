using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_dodge console command, which has the viking the player looks at roll (see VikingRoll), for trying out how
	/// it looks, how far it goes and whether hits pass it by
	/// </summary>
	internal static class DodgeCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_dodge";

		/// <summary>
		/// The ways the viking can be told to roll, as the player sees them, and how far each turns from the way the player
		/// looks, in degrees
		/// </summary>
		private static readonly string[] names = { "left", "right", "away", "toward" };
		private static readonly float[] turns = { -90f, 90f, 0f, 180f };

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[left/right/away/toward] - has the Viking you're looking at roll that way, as you see it, or to whichever side is clear", Run, isCheat: true, optionsFetcher: () => new System.Collections.Generic.List<string>(names));
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			LivingVikingBody viking = ((player != null) ? player.GetHoverCreature() as LivingVikingBody : null);
			if (viking == null)
			{
				args.Context.AddString("Look at a Viking first");
				return;
			}
			if (!viking.Dodges())
			{
				args.Context.AddString(viking.GetHoverName() + " runs from fights, so they never learned to roll");
				return;
			}
			if (!viking.IsOwner())
			{
				args.Context.AddString("Another player's game runs " + viking.GetHoverName());
				return;
			}
			Vector3[] ways = Ways(player.transform.forward, (args.Length > 1) ? args[1].ToLowerInvariant() : "");
			if (ways == null)
			{
				args.Context.AddString("They can roll " + string.Join(", ", names));
				return;
			}
			string why = viking.Roll.WhyNot();
			if (why == null && RollGround.Find(viking, ways, out Vector3 heading, out why))
			{
				viking.Roll.Start(heading);
				args.Context.AddString(viking.GetHoverName() + " rolls, with " + viking.Stamina().ToString("F0") + " of " + viking.MaxStamina().ToString("F0") + " stamina left");
				return;
			}
			args.Context.AddString(viking.GetHoverName() + " can't roll - " + why);
		}

		/// <summary>
		/// Finds the ways a word has the viking roll
		/// </summary>
		/// <param name="forward">The way the player looks</param>
		/// <param name="word">The word, or "" for either side</param>
		/// <returns>The ways, best first, or null when it isn't one of the words</returns>
		internal static Vector3[] Ways(Vector3 forward, string word)
		{
			forward.y = 0f;
			forward.Normalize();
			if (word.Length == 0)
			{
				return(new Vector3[] { Ledges.Turn(forward, turns[0]), Ledges.Turn(forward, turns[1]) });
			}
			int index = System.Array.IndexOf(names, word);
			return((index >= 0) ? new Vector3[] { Ledges.Turn(forward, turns[index]) } : null);
		}
	}
}
