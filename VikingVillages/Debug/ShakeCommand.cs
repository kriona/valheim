using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_shake console command, for trying out the handshake (see HandshakePose) - taking the two vikings or
	/// Dvergr nearest the player over, whatever they're doing, and having them walk to a spot with room around it and
	/// shake hands (see ForcedShake). The one who leads is a viking when either is, since only vikings have a handshake;
	/// with two of the game's Dvergr, the nearer is given one on this client
	/// </summary>
	internal static class ShakeCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_shake";

		/// <summary>
		/// How far from the player the two are looked for, in meters
		/// </summary>
		private const float Reach = 30f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- takes the two Vikings or Dvergr nearest you, within " + Reach.ToString("F0") + " meters, off whatever they're doing to walk to a spot with room around it and shake hands", Run, isCheat: true);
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
			List<Character> near = Nearby(player.transform.position);
			List<bool> leads = near.ConvertAll((Character character) => character.GetComponent<HandshakePose>() != null);
			if (!PickPair(leads, out int first, out int second))
			{
				args.Context.AddString("There aren't two Vikings or Dvergr within " + Reach.ToString("F0") + " meters");
				return;
			}
			Character starter = near[first];
			Character partner = near[second];
			// Only a viking has a handshake, so one of the game's Dvergr leading is given one on this client only
			if (starter.GetComponent<HandshakePose>() == null)
			{
				starter.gameObject.AddComponent<HandshakePose>();
			}
			TakeOver(starter);
			TakeOver(partner);
			ForcedShake.Start(starter, partner, out string where);
			args.Context.AddString(TestLog.Name(starter) + " and " + TestLog.Name(partner) + ", " + Utils.DistanceXZ(starter.transform.position, partner.transform.position).ToString("F1") + "m apart, drop everything to shake hands, meeting " + where);
		}

		/// <summary>
		/// Picks the two who shake hands from those near the player, nearest first - the nearest two, the nearer of them
		/// leading when either can lead, or else the nearest who can, going to the nearest of all - or the nearest two
		/// when none can, the nearer leading
		/// </summary>
		/// <param name="leads">Whether each can lead, nearest first</param>
		/// <param name="starter">Which leads</param>
		/// <param name="partner">Whose hand they shake</param>
		/// <returns>False when there aren't two</returns>
		internal static bool PickPair(IList<bool> leads, out int starter, out int partner)
		{
			starter = -1;
			partner = -1;
			if (leads.Count < 2)
			{
				return(false);
			}
			starter = 0;
			partner = 1;
			for (int i = 0; i < leads.Count; i++)
			{
				if (leads[i])
				{
					starter = i;
					partner = ((i == 0) ? 1 : 0);
					break;
				}
			}
			return(true);
		}

		/// <summary>
		/// Takes a viking or Dvergr off whatever it's doing - running it on this client, ending its poses and emotes,
		/// standing a Dvergr up from its chair, and dropping the village life of a viking with one (see
		/// VillageLife.DropEverything)
		/// </summary>
		/// <param name="character">The viking or Dvergr</param>
		private static void TakeOver(Character character)
		{
			character.m_nview.ClaimOwnership();
			if (VikingCore.IsLivingViking(character))
			{
				VikingPoses.StopAll(character);
			}
			VillageLife life = character.GetComponent<VillageLife>();
			if (life != null)
			{
				life.DropEverything("a handshake on command");
			}
			if (DvergrSitPose.SeatOf(character) != ZDOID.None)
			{
				DvergrSitPose.SetSeat(character, null, DvergrSitPose.DefaultLift, DvergrSitPose.DefaultBack);
			}
			BaseAI ai = character.GetBaseAI();
			if (ai != null)
			{
				ai.StopMoving();
				ai.SetAlerted(false);
			}
		}

		/// <summary>
		/// Lists the living vikings and Dvergr within Reach of a point, nearest first - PC, NPC and Dvergr vikings, and the
		/// game's Dvergr
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>Them</returns>
		private static List<Character> Nearby(Vector3 at)
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(at, Reach, near);
			near.RemoveAll((Character character) => character == null || character.IsDead() || character.IsPlayer() || character.m_nview == null || !character.m_nview.IsValid() || !(VikingCore.IsPlayerLikeViking(character) || VikingCore.IsDvergrViking(character) || DvergrSheathe.IsFor(character)));
			near.Sort((Character a, Character b) => Utils.DistanceXZ(a.transform.position, at).CompareTo(Utils.DistanceXZ(b.transform.position, at)));
			return(near);
		}
	}
}
