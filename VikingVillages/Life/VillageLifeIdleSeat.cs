using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sitting at a spot a sign marks to stand idle at (see CityPlan.IdleSign) - a viking minding its shop or keeping
	/// watch at one takes a free seat near it instead of standing (see IdleSeat)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near the floor beside a seat a viking gets before it sits down, in meters
		/// </summary>
		private const float IdleSeatBeside = 0.75f;

		/// <summary>
		/// The seat near a marked spot that the viking last found no way to, and when, which it passes over for
		/// IdleMissWait seconds
		/// </summary>
		private Chair idleSeatMissed;
		private float idleSeatMissedAt = float.NegativeInfinity;

		/// <summary>
		/// Finds the seat a viking takes at a spot a sign marks and claims it - the nearest one near the spot (see
		/// CityMarks.SeatNear), in the same house as it or outside with it, that no player or other viking has
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The seat, or null when there's none</returns>
		private IdleSeat FindIdleSeat(Vector3 spot)
		{
			bool housed = village.HouseAround(spot, 0f, out VillagePaths.House house);
			Chair best = null;
			ZNetView bestView = null;
			float bestDistance = float.MaxValue;
			List<Chair> seats = LoadedObjects.Chairs.Loaded();
			List<ZNetView> views = LoadedObjects.Chairs.Views();
			for (int i = 0; i < seats.Count; i++)
			{
				Chair candidate = seats[i];
				if (candidate.m_attachPoint == null || candidate.m_inShip)
				{
					continue;
				}
				Vector3 at = candidate.m_attachPoint.position;
				float distance = Utils.DistanceXZ(at, spot);
				if (distance >= bestDistance || !CityMarks.SeatNear(spot, at) || !IsFree(views[i]) || PlayerSits(candidate))
				{
					continue;
				}
				if (candidate == idleSeatMissed && Time.time - idleSeatMissedAt < IdleMissWait)
				{
					continue;
				}
				bool seatHoused = village.HouseAround(at, 0f, out VillagePaths.House seatHouse);
				if (seatHoused != housed || (housed && Utils.DistanceXZ(seatHouse.Center, house.Center) > CityHomes.Match))
				{
					continue;
				}
				best = candidate;
				bestView = views[i];
				bestDistance = distance;
			}
			return((best != null && ClaimObject(bestView)) ? new IdleSeat(this, best, bestView) : null);
		}

		/// <summary>
		/// Checks whether a player sits on a seat
		/// </summary>
		/// <param name="chair">The seat</param>
		/// <returns>True when one does</returns>
		private static bool PlayerSits(Chair chair)
		{
			return(Player.IsPlayerInRange(chair.m_attachPoint.position, GatherSeatTaken));
		}

		/// <summary>
		/// Finds where the viking walks to sit on a seat near a marked spot - the floor beside the seat's piece (see
		/// SeatFloor), or for a piece much wider than its seat, like a bear rug with its seat on the head, the floor
		/// beside the seat itself, so it doesn't slide over to the seat from the piece's far side
		/// </summary>
		/// <param name="seat">The seat</param>
		/// <returns>Where it walks to, or the seat itself with no floor beside it</returns>
		private Vector3 IdleSeatFloor(Chair seat)
		{
			Transform point = seat.m_attachPoint;
			Vector3 beside = SeatFloor(seat);
			if (Utils.DistanceXZ(beside, point.position) <= GatherSeatReach)
			{
				return(beside);
			}
			foreach (Vector3 candidate in ChairStand.Spots(point.position, point.right, point.forward))
			{
				if (StandFloor(candidate, StandRise, out Vector3 floor) && JoinsFloorOf(floor, point.position))
				{
					return(floor);
				}
			}
			return(point.position);
		}

		/// <summary>
		/// A seat a viking has claimed near a marked spot - where it walks to sit on it, and sitting on it and getting up
		/// </summary>
		private class IdleSeat
		{
			private readonly VillageLife life;
			private readonly Chair chair;
			private readonly ZNetView view;
			private float nextRenew;

			/// <summary>
			/// Where the viking walks to sit down, and how near it has to get, in meters
			/// </summary>
			public readonly Vector3 WalkTo;
			public readonly float Reach;

			/// <summary>
			/// Gets whether the viking sits on it
			/// </summary>
			public bool Seated { get; private set; }

			/// <summary>
			/// Notes a seat the viking has just claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="chair">The seat</param>
			/// <param name="view">The piece it's part of</param>
			public IdleSeat(VillageLife owner, Chair chair, ZNetView view)
			{
				life = owner;
				this.chair = chair;
				this.view = view;
				nextRenew = Time.time + ClaimRenew;
				WalkTo = owner.IdleSeatFloor(chair);
				Reach = ((WalkTo == chair.m_attachPoint.position) ? GatherSeatReach : IdleSeatBeside);
			}

			/// <summary>
			/// Keeps the seat claimed while the viking walks to it or sits on it
			/// </summary>
			/// <returns>False once the seat is broken, another viking has it, or a player sat on it first</returns>
			public bool Keep()
			{
				if (chair == null || view == null || !view.IsValid() || (Seated && life.attachPoint == null) || (!Seated && PlayerSits(chair)))
				{
					return(false);
				}
				if (Time.time < nextRenew)
				{
					return(true);
				}
				nextRenew = Time.time + ClaimRenew;
				return(life.ClaimObject(view));
			}

			/// <summary>
			/// Sits the viking down on the seat
			/// </summary>
			public void Sit()
			{
				life.ai.StopMoving();
				life.Attach(chair.m_attachPoint, view.gameObject);
				VikingPoses.SetChair(life.humanoid, true);
				Seated = true;
				TestLog.Count("City", "Sat down at a marked spot");
			}

			/// <summary>
			/// Has the viking pass over the seat for a while, after it found no way to it
			/// </summary>
			public void NoteMissed()
			{
				life.idleSeatMissed = chair;
				life.idleSeatMissedAt = Time.time;
			}

			/// <summary>
			/// Lets go of the seat, getting up first when the viking sits on it
			/// </summary>
			public void Leave()
			{
				if (Seated)
				{
					VikingPoses.SetChair(life.humanoid, false);
					life.Detach();
					Seated = false;
				}
				life.ReleaseObject(view);
			}
		}
	}
}
