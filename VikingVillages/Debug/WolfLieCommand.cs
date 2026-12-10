using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_wolflie console command, for trying out the wolf's faked lying down (see WolfLiePose) - laying the wolf
	/// nearest the player down and holding it there, its AI paused, or getting it up again when it's held already
	/// </summary>
	internal static class WolfLieCommand
	{
		/// <summary>
		/// The command's name, and the wolf's prefab
		/// </summary>
		private const string Command = "kri_vv_wolflie";
		private const string WolfPrefab = "Wolf";

		/// <summary>
		/// How far from the player the wolf is looked for, in meters
		/// </summary>
		private const float Reach = 30f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[height] - lays the wolf nearest you down and holds it there, its pelvis height meters above the ground (" + WolfLiePose.PelvisHeight.ToString(CultureInfo.InvariantCulture) + "), or gets it up when it's held and no height is given", Run, isCheat: true);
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
			Character wolf = NearestWolf(player.transform.position);
			if (wolf == null)
			{
				args.Context.AddString("No wolf within " + Reach.ToString("F0") + " meters");
				return;
			}
			bool tuned = (args.Args.Length > 1);
			if (!tuned && WolfLiePose.Release(wolf))
			{
				args.Context.AddString(wolf.GetHoverName() + " got up");
				return;
			}
			float height = WolfLiePose.PelvisHeight;
			if (tuned && !float.TryParse(args.Args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out height))
			{
				args.Context.AddString("The height has to be a number, like " + WolfLiePose.PelvisHeight.ToString(CultureInfo.InvariantCulture));
				return;
			}
			// Its AI runs on its owner, which has to be this client to hold it still
			wolf.m_nview.ClaimOwnership();
			if (WolfLiePose.Hold(wolf, height) == null)
			{
				args.Context.AddString(wolf.GetHoverName() + " doesn't have a wolf's skeleton");
				return;
			}
			args.Context.AddString(wolf.GetHoverName() + " lay down, pelvis " + height.ToString("F2", CultureInfo.InvariantCulture) + " m up - run it again with no height to get it up");
		}

		/// <summary>
		/// Finds the living wolf nearest a point, within Reach
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>The wolf, or null when there's none</returns>
		private static Character NearestWolf(Vector3 at)
		{
			Character best = null;
			float nearest = Reach;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || Utils.GetPrefabName(character.gameObject) != WolfPrefab)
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
