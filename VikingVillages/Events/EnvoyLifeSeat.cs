using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The envoy's mages keeping with a city's Jarl sitting in the Jarl's house (see EnvoySeating) - the Ambassador across
	/// from the Jarl's throne and the other mage beside it, sitting at their spot and talking with the Jarl from there, and
	/// getting up for anything else
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// How near its chair one walks before sitting, and how far from it it still sits when it can't get nearer, in
		/// meters
		/// </summary>
		private const float SeatReach = 1.5f;
		private const float SeatJump = 3f;

		/// <summary>
		/// How often one with no chair found looks again, in seconds
		/// </summary>
		private const float SeatLook = 10f;

		/// <summary>
		/// Its chair in the Jarl's house, once found, and when it looks again when none was
		/// </summary>
		private Chair hostSeat;
		private float nextSeatLook;

		/// <summary>
		/// Finds its chair in the Jarl's house - the Ambassador's for the 2-star mage, the other mage's for the rest
		/// </summary>
		/// <returns>The chair, or null for one not keeping with the Jarl, or when the house has none for it</returns>
		private Chair HostSeat()
		{
			if (CityTask() != Envoy.CityJarl)
			{
				return(null);
			}
			if (hostSeat == null && Time.time >= nextSeatLook)
			{
				nextSeatLook = Time.time + SeatLook;
				hostSeat = EnvoySeating.SeatOf(village, (character.GetLevel() == Envoy.TwoStarLevel) ? EnvoySeating.Guest.Ambassador : EnvoySeating.Guest.Second);
			}
			return(hostSeat);
		}

		/// <summary>
		/// Checks whether it's sitting in a chair - in the Jarl's house or a tavern
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool Seated()
		{
			return(DvergrSitPose.SeatOf(character) != ZDOID.None || inTavernChair);
		}

		/// <summary>
		/// Checks whether it stays in its chair through what it's doing - keeping with the Jarl, at its spot, talking or
		/// picking what to do next, or sitting in a tavern or talking from its chair there, or a traveler sitting by the
		/// fire or in a tavern for the night (see EnvoyLifeTraveler) or talking from its seat there
		/// </summary>
		/// <returns>True when it does</returns>
		private bool KeepsSeat()
		{
			if (doing == Doing.Fireside || doing == Doing.TavernNight || ((fireSeat != null || inTavernChair) && doing == Doing.Talk))
			{
				return(true);
			}
			return((CityTask() == Envoy.CityJarl && (doing == Doing.Spot || doing == Doing.Talk || doing == Doing.Choose)) || doing == Doing.TavernSit || (inTavernChair && doing == Doing.Talk));
		}

		/// <summary>
		/// Walks to its chair and sits in it - or, when it can't get near, stands where it got to
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="seat">The chair</param>
		/// <returns>True once it's sitting or has given up walking</returns>
		private bool SitDown(float dt, Chair seat)
		{
			Vector3 at = seat.m_attachPoint.position;
			if (!Walk(dt, at, SeatReach))
			{
				return(false);
			}
			if (Utils.DistanceXZ(transform.position, at) <= SeatJump)
			{
				ai.StopMoving();
				DvergrSitPose.SetSeat(character, seat, DvergrSitPose.DefaultLift, DvergrSitPose.DefaultBack);
			}
			return(true);
		}

		/// <summary>
		/// Gets up out of its chair, when it's sitting, and lets go of a tavern chair or seat by the fire it claimed
		/// </summary>
		private void LeaveSeat()
		{
			if (fireSeat != null || fireSeatView != null)
			{
				ReleaseFireSeat();
			}
			if (DvergrSitPose.SeatOf(character) != ZDOID.None)
			{
				DvergrSitPose.SetSeat(character, null, DvergrSitPose.DefaultLift, DvergrSitPose.DefaultBack);
			}
			if (inTavernChair || tavernSeatView != null)
			{
				LeaveTavernSeat();
			}
		}
	}
}
