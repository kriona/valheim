using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where someone getting up from a chair stands - on a floor or the ground with room for their body, rather than on
	/// the seat or the table in front of it. Vikings stand beside it, to its right or left, or else behind it (see
	/// VillageLife.Detach). Players stand the way they're heading, or else on whichever other side has room, while
	/// StandBeside is on (see ChairStandPlayerPatch)
	/// </summary>
	internal static class ChairStand
	{
		/// <summary>
		/// The setting's key in the config file, which ConfigSync leaves as each player has it
		/// </summary>
		public const string SettingName = "StandBesideChairs";

		/// <summary>
		/// Whether a player getting up from a chair stands on the floor around it when there's room, rather than where the
		/// game puts them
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
		/// How far from the seat the spots in front of it and the very way a player is heading are, in meters - past the
		/// front of a throne, and never far enough to be across a table
		/// </summary>
		private const float InFront = 0.9f;

		/// <summary>
		/// How closely a side of the seat faces the way a player is heading to be tried before the others - the cosine of
		/// a little over 45 degrees, so one always does
		/// </summary>
		private const float SameWay = 0.7f;

		/// <summary>
		/// How high above the seat's floor walls are looked for on the way to a farther spot, in meters - above the arms
		/// of a throne and the back of a chair beside it
		/// </summary>
		private const float WallLook = 1.5f;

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
		/// Works out the way a player is heading as they get up - where their movement keys take them with their camera
		/// turned as it is, or the way the camera faces when they get up without moving, like with jump
		/// </summary>
		/// <param name="look">The camera's turn, level</param>
		/// <param name="move">Their movement keys - x to the right and z forward, zero when none is held</param>
		/// <returns>The way they're heading, one meter long</returns>
		internal static Vector3 Heading(Quaternion look, Vector3 move)
		{
			return((look * ((move == Vector3.zero) ? Vector3.forward : move)).normalized);
		}

		/// <summary>
		/// Lists the spots around a seat for a player to try, in order - the very way they're heading, then the sides of
		/// the seat facing about that way, nearer first, then the other sides, nearer first and those nearest their
		/// heading before the rest - level with the seat. Unlike Spots, the front of the seat is one of them
		/// </summary>
		/// <param name="seat">Where the seat's sitter is held</param>
		/// <param name="right">The sitter's right, level</param>
		/// <param name="forward">The way the sitter faces, level</param>
		/// <param name="heading">The way they're heading, level (see Heading)</param>
		/// <returns>The spots</returns>
		internal static List<Vector3> SpotsToward(Vector3 seat, Vector3 right, Vector3 forward, Vector3 heading)
		{
			List<Vector3> sides = Spots(seat, right, forward);
			sides.Add(seat + forward * InFront);
			List<Vector3> spots = new List<Vector3> { seat + heading * InFront };
			spots.AddRange(sides
				.OrderByDescending(side => Vector3.Dot((side - seat).normalized, heading) > SameWay)
				.ThenBy(side => IsFar(side - seat))
				.ThenByDescending(side => Vector3.Dot((side - seat).normalized, heading)));
			return(spots);
		}

		/// <summary>
		/// Checks whether a spot is one of the farther ones, past the next seat of a bench
		/// </summary>
		/// <param name="offset">Where it is from the seat</param>
		/// <returns>True when it is</returns>
		private static bool IsFar(Vector3 offset)
		{
			return(offset.magnitude > (SideNear + SideFar) / 2f);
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
			if (!LevelAxes(seat, out Vector3 right, out Vector3 forward))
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
		/// Finds where a player getting up from a chair stands, the way they're heading first (see SpotsToward) - on a
		/// floor that fits with room for their body (see StandsAt), out of any fire's flames and not past a wall
		/// </summary>
		/// <param name="seat">Where they're held on the chair, facing the way they sit</param>
		/// <param name="body">Their body's collider</param>
		/// <param name="heading">The way they're heading, level (see Heading)</param>
		/// <param name="spot">Set to where their feet go</param>
		/// <returns>False when no spot has room</returns>
		public static bool FindSpotToward(Transform seat, CapsuleCollider body, Vector3 heading, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (seat == null || body == null || !LevelAxes(seat, out Vector3 right, out Vector3 forward))
			{
				return(false);
			}
			foreach (Vector3 candidate in SpotsToward(seat.position, right, forward, heading))
			{
				if (StandsAt(candidate, seat.position.y, body, out spot) && !FireSafety.ByFire(spot, body.radius) && !PastWall(seat.position, candidate))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out which ways are the sitter's right and forward, level
		/// </summary>
		/// <param name="seat">Where they're held on the chair, facing the way they sit</param>
		/// <param name="right">Set to their right</param>
		/// <param name="forward">Set to the way they face</param>
		/// <returns>False when the chair is tipped too far over to tell</returns>
		private static bool LevelAxes(Transform seat, out Vector3 right, out Vector3 forward)
		{
			right = Vector3.ProjectOnPlane(seat.right, Vector3.up).normalized;
			forward = Vector3.ProjectOnPlane(seat.forward, Vector3.up).normalized;
			return(right.sqrMagnitude >= 0.5f && forward.sqrMagnitude >= 0.5f);
		}

		/// <summary>
		/// Checks whether a farther spot is on the other side of a wall from the seat, looking across at WallLook. A wall
		/// between the seat and a nearer spot leaves no room for the body there, so those aren't looked at, which keeps a
		/// throne's own high back from counting
		/// </summary>
		/// <param name="seat">Where the seat's sitter is held</param>
		/// <param name="candidate">The spot, level with the seat</param>
		/// <returns>True when it is</returns>
		private static bool PastWall(Vector3 seat, Vector3 candidate)
		{
			Vector3 up = Vector3.up * WallLook;
			return(IsFar(candidate - seat) && Physics.Linecast(seat + up, candidate + up, roomMask, QueryTriggerInteraction.Ignore));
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
