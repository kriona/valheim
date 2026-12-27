using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a PC Dvergr's model follows the hidden viking's body under it (see PCDvergrLook) - which bone of the player's
	/// skeleton each of a Dvergr's follows, and the math of carrying a pose from one skeleton to the other
	/// </summary>
	/// <remarks>
	/// The player's skeleton rests with its arms lowered and a Dvergr's with its arms out to its sides, so each limb is
	/// first turned to point the way the player's does at rest, and from then on turns with it. The two torsos are about
	/// the same size, while a Dvergr's legs are a little over half as long
	/// </remarks>
	internal static class PCDvergrBones
	{
		/// <summary>
		/// The bones the hips are placed by - the tops of the thighs, left then right - those of the feet that touch the
		/// ground, each a heel then its toes, and the Dvergr's shins between them, left then right
		/// </summary>
		internal static readonly string[] PlayerThighs = { "LeftUpLeg", "RightUpLeg" };
		internal static readonly string[] DvergrThighs = { "l.upperleg", "r.upperleg" };
		internal static readonly string[] DvergrShins = { "l.lowerleg", "r.lowerleg" };
		internal static readonly string[] PlayerFeet = { "LeftFoot", "LeftToeBase", "RightFoot", "RightToeBase" };
		internal static readonly string[] DvergrFeet = { "l.foot", "l.footfront", "r.foot", "r.footfront" };
		internal const string PlayerHip = "Hips";
		internal const string DvergrHip = "hip";

		/// <summary>
		/// The turn from facing backward to facing ahead, half around
		/// </summary>
		internal static readonly Quaternion HalfTurn = new Quaternion(0f, 1f, 0f, 0f);

		/// <summary>
		/// The most the hips are moved up or down to set the feet on the ground, in meters
		/// </summary>
		internal const float MostFootShift = 0.15f;

		/// <summary>
		/// The most a foot is lifted out of the ground, in meters (see FootLift)
		/// </summary>
		internal const float MostFootLift = 0.3f;

		/// <summary>
		/// The fingers, as each skeleton names them
		/// </summary>
		private static readonly string[] PlayerFingers = { "Index", "Middle", "Ring", "Pinky", "Thumb" };
		private static readonly string[] DvergrFingers = { "index", "middle", "ring", "little", "thumb" };

		/// <summary>
		/// A bone of the Dvergr's and the player's bone it follows, with the two bones of each skeleton that tell which way
		/// it points at rest - null for a bone that keeps its own resting turn, like the spine's and the feet
		/// </summary>
		internal class Pair
		{
			public string Player;
			public string Dvergr;
			public string PlayerFrom;
			public string PlayerTo;
			public string DvergrFrom;
			public string DvergrTo;
		}

		/// <summary>
		/// Pairs every bone of a Dvergr's that follows one of the player's, parents before their children
		/// </summary>
		/// <returns>The pairs</returns>
		internal static List<Pair> Pairs()
		{
			List<Pair> pairs = new List<Pair>
			{
				new Pair { Player = PlayerHip, Dvergr = DvergrHip },
				new Pair { Player = "Spine", Dvergr = "spine1" },
				new Pair { Player = "Spine1", Dvergr = "spine2" },
				new Pair { Player = "Spine2", Dvergr = "spine3" },
				new Pair { Player = "Neck", Dvergr = "neck" },
				new Pair { Player = "Head", Dvergr = "head" },
				new Pair { Player = "Jaw", Dvergr = "jaw" }
			};
			foreach (string side in new[] { "Left", "Right" })
			{
				string dvergr = ((side == "Left") ? "l." : "r.");
				string hand = side + "Hand";
				pairs.Add(new Pair { Player = side + "Shoulder", Dvergr = dvergr + "shoulder" });
				AddLimb(pairs, side + "Arm", side + "ForeArm", dvergr + "upperarm", dvergr + "lowerarm");
				AddLimb(pairs, side + "ForeArm", hand, dvergr + "lowerarm", dvergr + "hand");
				AddLimb(pairs, hand, hand + "Middle1", dvergr + "hand", dvergr + "middle1");
				for (int f = 0; f < PlayerFingers.Length; f++)
				{
					string from = hand + PlayerFingers[f];
					string to = dvergr + DvergrFingers[f];
					AddLimb(pairs, from + "1", from + "2", to + "1", to + "2");
					AddLimb(pairs, from + "2", from + "3", to + "2", to + "3");
					// A Dvergr's fingers have nothing past their last joint to point toward, so it turns as the one before it
					pairs.Add(new Pair { Player = from + "3", Dvergr = to + "3", PlayerFrom = from + "2", PlayerTo = from + "3", DvergrFrom = to + "2", DvergrTo = to + "3" });
				}
				AddLimb(pairs, side + "UpLeg", side + "Leg", dvergr + "upperleg", dvergr + "lowerleg");
				AddLimb(pairs, side + "Leg", side + "Foot", dvergr + "lowerleg", dvergr + "foot");
				pairs.Add(new Pair { Player = side + "Foot", Dvergr = dvergr + "foot" });
				pairs.Add(new Pair { Player = side + "ToeBase", Dvergr = dvergr + "footfront" });
			}
			return(pairs);
		}

		/// <summary>
		/// Adds a pair of bones that each point toward the next one along
		/// </summary>
		/// <param name="pairs">The pairs, added to</param>
		/// <param name="player">The player's bone</param>
		/// <param name="playerNext">The player's bone it points toward</param>
		/// <param name="dvergr">The Dvergr's bone</param>
		/// <param name="dvergrNext">The Dvergr's bone it points toward</param>
		private static void AddLimb(List<Pair> pairs, string player, string playerNext, string dvergr, string dvergrNext)
		{
			pairs.Add(new Pair { Player = player, Dvergr = dvergr, PlayerFrom = player, PlayerTo = playerNext, DvergrFrom = dvergr, DvergrTo = dvergrNext });
		}

		/// <summary>
		/// Works out the shortest turn from one direction to another
		/// </summary>
		/// <param name="from">The direction to turn from, of any length</param>
		/// <param name="to">The direction to turn to, of any length</param>
		/// <returns>The turn - none when either has no length</returns>
		internal static Quaternion Turn(Vector3 from, Vector3 to)
		{
			Vector3 a = from.normalized;
			Vector3 b = to.normalized;
			if (a == Vector3.zero || b == Vector3.zero)
			{
				return(Quaternion.identity);
			}
			float w = 1f + Vector3.Dot(a, b);
			Vector3 axis = Vector3.Cross(a, b);
			if (w < 0.0001f)
			{
				// Turned right around, about anything square to it
				axis = Vector3.Cross(a, ((Mathf.Abs(a.x) < 0.9f) ? Vector3.right : Vector3.up));
				w = 0f;
			}
			float length = Mathf.Sqrt(axis.sqrMagnitude + w * w);
			return(new Quaternion(axis.x / length, axis.y / length, axis.z / length, w / length));
		}

		/// <summary>
		/// Gets the turn that undoes another
		/// </summary>
		/// <param name="turn">The turn, of length 1</param>
		/// <returns>Its opposite</returns>
		internal static Quaternion Undo(Quaternion turn)
		{
			return(new Quaternion(-turn.x, -turn.y, -turn.z, turn.w));
		}

		/// <summary>
		/// Works out where the middle of a Dvergr's thighs goes, from where the player's is - on its feet, as much lower as
		/// its legs are shorter, and off them, sitting, lying or swimming, in the same place, so it stays on its seat, bed
		/// or the water's surface
		/// </summary>
		/// <param name="player">Where the middle of the player's thighs is, from where the character stands</param>
		/// <param name="scale">How high a Dvergr's thighs are at rest, as a share of the player's</param>
		/// <param name="offFeet">How far it's off its feet, from 0 to 1</param>
		/// <returns>Where the middle of the Dvergr's goes, from where the character stands</returns>
		internal static Vector3 HipSpot(Vector3 player, float scale, float offFeet)
		{
			return(Vector3.Lerp(player * scale, player, offFeet));
		}

		/// <summary>
		/// Works out how far up the hips move for the lower foot to be as far off the ground as the player's is, to scale
		/// </summary>
		/// <param name="playerSole">How far the player's lowest heel or toes are above where they rest, in meters</param>
		/// <param name="dvergrSole">How far the Dvergr's are, in meters</param>
		/// <param name="scale">How high a Dvergr's thighs are at rest, as a share of the player's</param>
		/// <param name="offFeet">How far it's off its feet, from 0 to 1, where the hips are left alone</param>
		/// <returns>How far up, in meters, negative for down, never more than MostFootShift</returns>
		internal static float FootShift(float playerSole, float dvergrSole, float scale, float offFeet)
		{
			return(Mathf.Clamp(playerSole * scale - dvergrSole, -MostFootShift, MostFootShift) * (1f - Mathf.Clamp01(offFeet)));
		}

		/// <summary>
		/// Works out how far a foot is lifted out of the ground
		/// </summary>
		/// <param name="sunk">How far its lowest part is under the ground, in meters, negative for over it</param>
		/// <param name="offFeet">How far it's off its feet, from 0 to 1, where the feet are left alone</param>
		/// <returns>How far up, in meters - none for a foot over the ground, or so far under that it's something beside the
		/// foot rather than the ground it stands on</returns>
		internal static float FootLift(float sunk, float offFeet)
		{
			return((sunk > 0f && sunk <= MostFootLift) ? sunk * (1f - Mathf.Clamp01(offFeet)) : 0f);
		}

		/// <summary>
		/// Works out where a leg's knee goes for its foot to reach a spot, bent the way it already is
		/// </summary>
		/// <param name="thigh">Where the top of the thigh is</param>
		/// <param name="knee">Where the knee is</param>
		/// <param name="foot">Where the foot is</param>
		/// <param name="target">Where the foot goes</param>
		/// <param name="ahead">The way the knee bends when the leg is straight out</param>
		/// <returns>Where the knee goes</returns>
		internal static Vector3 Knee(Vector3 thigh, Vector3 knee, Vector3 foot, Vector3 target, Vector3 ahead)
		{
			float upper = Vector3.Distance(thigh, knee);
			float lower = Vector3.Distance(knee, foot);
			Vector3 way = (target - thigh).normalized;
			float reach = Mathf.Clamp(Vector3.Distance(thigh, target), Mathf.Abs(upper - lower) + 0.001f, upper + lower - 0.001f);
			Vector3 bend = Outward(knee - thigh, (foot - thigh).normalized);
			if (bend.sqrMagnitude < 0.0001f)
			{
				bend = ahead;
			}
			bend = Outward(bend, way).normalized;
			float along = (upper * upper - lower * lower + reach * reach) / (2f * reach);
			return(thigh + way * along + bend * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along)));
		}

		/// <summary>
		/// Takes the part of a direction that points along another out of it
		/// </summary>
		/// <param name="direction">The direction</param>
		/// <param name="along">The other, of length 1</param>
		/// <returns>What's left, square to the other</returns>
		private static Vector3 Outward(Vector3 direction, Vector3 along)
		{
			return(direction - along * Vector3.Dot(direction, along));
		}
	}
}
