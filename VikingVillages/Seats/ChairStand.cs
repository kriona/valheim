using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where someone getting up from a chair stands - beside it, to its right or left, or else behind it, on a floor or
	/// the ground with room for their body, rather than on the seat or the table in front of it. Vikings stand there
	/// whenever there's room (see VillageLife.Detach), and players do too while StandBeside is on (see
	/// ChairStandPlayerPatch)
	/// </summary>
	internal static class ChairStand
	{
		/// <summary>
		/// The setting's key in the config file, which ConfigSync leaves as each player has it
		/// </summary>
		public const string SettingName = "StandBesideChairs";

		/// <summary>
		/// Whether a player getting up from a chair stands beside it when there's room, rather than where the game puts
		/// them
		/// </summary>
		public static ConfigEntry<bool> StandBeside;

		/// <summary>
		/// How far beside the seat the spots are, the nearer first, and how far behind it the last is, in meters - past
		/// a chair, or past the next seat of a bench, which from the middle seat of a three-seat bench takes the farther
		/// spot to clear its end with room for a body half a meter wide each way
		/// </summary>
		private const float SideNear = 0.9f;
		private const float SideFar = 1.75f;
		private const float Behind = 0.9f;

		/// <summary>
		/// How far above where the sitter is held the floor is looked for from, and how far above and below that it can
		/// be, in meters. Every seat holds its sitter at its feet, level with the floor it stands on, and lowers them onto
		/// the seat with the sitting animation - so the floor beside it is about level with where they're held, while a
		/// bench seat beside it is half a meter higher and doesn't count. The floor is looked for from above that, so a
		/// bench seat is found and turned down rather than looked through
		/// </summary>
		private const float FloorLookAbove = 0.5f;
		private const float FloorHighest = 0.25f;
		private const float FloorDeepest = 1f;

		/// <summary>
		/// How far above the floor the room for the body is checked from, so the floor itself doesn't count, and how much
		/// narrower than the body it is, so what it only brushes against doesn't either, in meters
		/// </summary>
		private const float BodyLift = 0.3f;
		private const float BodyShrink = 0.05f;

		/// <summary>
		/// The layers the floor can be, and those of what's built and placed that a body can't stand in
		/// </summary>
		private static int floorMask;
		private static int roomMask;

		/// <summary>
		/// Lists the spots beside and behind a seat to try, in order - right, left, farther right, farther left, then
		/// behind - level with the seat
		/// </summary>
		/// <param name="seat">Where the seat's sitter is held</param>
		/// <param name="right">The sitter's right, level</param>
		/// <param name="forward">The way the sitter faces, level</param>
		/// <returns>The spots</returns>
		internal static List<Vector3> Spots(Vector3 seat, Vector3 right, Vector3 forward)
		{
			return(new List<Vector3>
			{
				seat + right * SideNear,
				seat - right * SideNear,
				seat + right * SideFar,
				seat - right * SideFar,
				seat - forward * Behind
			});
		}

		/// <summary>
		/// Checks whether the floor found under a spot is about level with where the sitter is held - not as high as a
		/// bench seat beside it, nor so far down that it's off a drop
		/// </summary>
		/// <param name="heldHeight">How high the seat holds its sitter, at their feet</param>
		/// <param name="floorHeight">How high the floor is</param>
		/// <returns>True when it can be stood on</returns>
		internal static bool FloorFits(float heldHeight, float floorHeight)
		{
			float above = floorHeight - heldHeight;
			return(above <= FloorHighest && above >= -FloorDeepest);
		}

		/// <summary>
		/// Finds where someone getting up from a chair stands (see Spots), on a floor that fits (see FloorFits) with room
		/// for their body
		/// </summary>
		/// <param name="seat">Where they're held on the chair, facing the way they sit</param>
		/// <param name="body">Their body's collider</param>
		/// <param name="spot">Set to where their feet go</param>
		/// <returns>False when no spot has room</returns>
		public static bool FindSpot(Transform seat, CapsuleCollider body, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (seat == null || body == null)
			{
				return(false);
			}
			Vector3 right = Vector3.ProjectOnPlane(seat.right, Vector3.up).normalized;
			Vector3 forward = Vector3.ProjectOnPlane(seat.forward, Vector3.up).normalized;
			if (right.sqrMagnitude < 0.5f || forward.sqrMagnitude < 0.5f)
			{
				return(false);
			}
			foreach (Vector3 candidate in Spots(seat.position, right, forward))
			{
				if (StandsAt(candidate, seat.position.y, body, out spot))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether someone getting up can stand at a spot - on a floor under it that fits (see FloorFits) with room
		/// for their body - the way they stand beside a chair, and beside a bed (see VillageLife.BedSideSpot)
		/// </summary>
		/// <param name="candidate">The spot, about level with the floor they get up onto</param>
		/// <param name="heldHeight">How high they're held where they sit or lie, at their feet, or the floor's height</param>
		/// <param name="body">Their body's collider</param>
		/// <param name="spot">Set to where their feet go</param>
		/// <returns>False when the spot has no such floor or no room</returns>
		public static bool StandsAt(Vector3 candidate, float heldHeight, CapsuleCollider body, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (body == null)
			{
				return(false);
			}
			if (floorMask == 0)
			{
				floorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
				roomMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle");
			}
			Vector3 from = candidate + Vector3.up * FloorLookAbove;
			if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, FloorLookAbove + FloorDeepest, floorMask, QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			if (!FloorFits(heldHeight, hit.point.y) || !HasRoom(hit.point, body))
			{
				return(false);
			}
			spot = hit.point;
			return(true);
		}

		/// <summary>
		/// Checks whether a body standing at a spot is clear of what's built and placed - checked a little narrower than
		/// the body, from a little above its feet
		/// </summary>
		/// <param name="feet">Where its feet would be</param>
		/// <param name="body">Its collider</param>
		/// <returns>True when it is</returns>
		private static bool HasRoom(Vector3 feet, CapsuleCollider body)
		{
			float radius = Mathf.Max(0.05f, body.radius - BodyShrink);
			Vector3 bottom = feet + Vector3.up * (BodyLift + radius);
			Vector3 top = feet + Vector3.up * Mathf.Max(BodyLift + radius, body.height - radius);
			return(!Physics.CheckCapsule(bottom, top, radius, roomMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Checks whether a seat is a chair's, rather than a bed's, a ship's or anything else that holds someone in place
		/// </summary>
		/// <param name="seat">Where they're held</param>
		/// <returns>True when it is</returns>
		public static bool IsChair(Transform seat)
		{
			return(seat != null && seat.GetComponentInParent<Chair>() != null);
		}
	}
}
