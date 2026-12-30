using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The shape of the room the harbor's refinery stands in and the rules the vikings keep in it, worked out from
	/// positions in the refinery's own frame - its origin at the refinery's, z the way the refinery faces, with the room's
	/// gate behind it (see RefineryRooms for the rooms loaded)
	/// </summary>
	internal static class RefineryRoom
	{
		/// <summary>
		/// How far the room reaches to either side of the refinery, behind and ahead of it, and below and above its base,
		/// in meters - the inside of the walls of Refinery.blueprint
		/// </summary>
		private const float HalfWidth = 4f;
		private const float Behind = 4f;
		private const float Ahead = 2f;
		private const float Below = 0.5f;
		private const float Above = 5f;

		/// <summary>
		/// Where the gate stands behind the refinery, how far above its base, and how far off that a gate can stand and
		/// still be the room's, in meters
		/// </summary>
		private const float GateBehind = 4.5f;
		private const float GateUp = 0.93f;
		private const float GateSlack = 0.75f;

		/// <summary>
		/// Where a viking stands outside the gate to shut it, clear of its doorway
		/// </summary>
		internal static readonly Vector3 GateStand = new Vector3(0f, -0.07f, -6.5f);

		/// <summary>
		/// The wood in the room's fire at which it's fed though the refinery is running
		/// </summary>
		internal const float FireWoodLow = 2f;

		/// <summary>
		/// The share of its health a viking has to be above to shrug off the refinery's sparks
		/// </summary>
		internal const float ShrugShare = 0.5f;

		/// <summary>
		/// How long after a spark last hit a viking its poison is still taken for the spark's, in seconds
		/// </summary>
		internal const float PoisonLasts = 20f;

		/// <summary>
		/// How long the gate stands open with nobody inside before it's shut, in seconds
		/// </summary>
		internal const float GateOpenTime = 20f;

		/// <summary>
		/// Checks whether a point is inside the room
		/// </summary>
		/// <param name="local">The point, in the refinery's frame</param>
		/// <returns>True when it is</returns>
		internal static bool Contains(Vector3 local)
		{
			return(Mathf.Abs(local.x) <= HalfWidth && local.z >= -Behind && local.z <= Ahead && local.y >= -Below && local.y <= Above);
		}

		/// <summary>
		/// Checks whether a gate stands where the room's does
		/// </summary>
		/// <param name="local">The gate's position, in the refinery's frame</param>
		/// <returns>True when it does</returns>
		internal static bool IsGate(Vector3 local)
		{
			return(Vector3.Distance(local, new Vector3(0f, GateUp, -GateBehind)) <= GateSlack);
		}

		/// <summary>
		/// Checks whether the vikings leave the room's fire for now - while the refinery runs, unless the fire is down to
		/// FireWoodLow
		/// </summary>
		/// <param name="running">Whether the refinery is running</param>
		/// <param name="wood">The wood in the fire</param>
		/// <returns>True when they do</returns>
		internal static bool LeavesFire(bool running, float wood)
		{
			return(running && wood > FireWoodLow);
		}

		/// <summary>
		/// Checks whether a viking hurt by nobody shrugs it off as the refinery's sparks - inside the room, or by the
		/// poison a spark left in it once it's out, while above ShrugShare of its health
		/// </summary>
		/// <param name="inside">Whether it's inside the room</param>
		/// <param name="poisoned">Whether it was poison that hurt it</param>
		/// <param name="sinceInside">Seconds since it was last hurt inside the room</param>
		/// <param name="health">The share of its health it has left</param>
		/// <returns>True when it does</returns>
		internal static bool ShrugsOff(bool inside, bool poisoned, float sinceInside, float health)
		{
			return(health > ShrugShare && (inside || (poisoned && sinceInside <= PoisonLasts)));
		}

		/// <summary>
		/// Works out since when the gate has stood open with nobody inside
		/// </summary>
		/// <param name="open">Whether it's open</param>
		/// <param name="occupied">Whether anyone is inside</param>
		/// <param name="since">Since when it had the last time this was worked out, or below 0 when it hadn't</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>Since when, or -1 when it's shut or someone is inside</returns>
		internal static float OpenSince(bool open, bool occupied, float since, float now)
		{
			if (!open || occupied)
			{
				return(-1f);
			}
			return((since >= 0f) ? since : now);
		}

		/// <summary>
		/// Checks whether the gate has stood open with nobody inside for long enough to be shut
		/// </summary>
		/// <param name="since">Since when it has (see OpenSince)</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it has</returns>
		internal static bool LeftOpen(float since, float now)
		{
			return(since >= 0f && now - since >= GateOpenTime);
		}
	}
}
