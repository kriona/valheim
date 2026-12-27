using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a Dvergr envoy sitting in a chair - its mages keeping with a city's Jarl in the Jarl's house (see
	/// EnvoySeating), the Ambassador across from the Jarl's throne and the other mage beside it, sitting at their spot and
	/// talking with the Jarl from there, and getting up for anything else, and the rest in the city's taverns (see
	/// EnvoyLifeTavern) - in the player's chair pose, held on the seat the way a city viking is (see
	/// VillageLife.HoldAttached)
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
		/// Whether it sits in a chair, where it's held while it does, and the chair's colliders it ignores meanwhile
		/// </summary>
		private bool seated;
		private Transform seatPoint;
		private Collider[] seatColliders;

		/// <summary>
		/// Finds its chair in the Jarl's house - the Ambassador's, or the other mage's for the rest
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
				hostSeat = EnvoySeating.SeatOf(village, (IsAmbassador() ? EnvoySeating.Guest.Ambassador : EnvoySeating.Guest.Second));
			}
			return(hostSeat);
		}

		/// <summary>
		/// Checks whether it's sitting in a chair - in the Jarl's house or a tavern
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool Seated()
		{
			return(seated);
		}

		/// <summary>
		/// Checks whether it stays in its chair through what it's doing - keeping with the Jarl, at its spot, talking or
		/// picking what to do next, or sitting in a tavern or talking from its chair there
		/// </summary>
		/// <returns>True when it does</returns>
		private bool KeepsSeat()
		{
			return((CityTask() == Envoy.CityJarl && (doing == Doing.Spot || doing == Doing.Talk || doing == Doing.Choose)) || doing == Doing.TavernSit || (seated && doing == Doing.Talk));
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
				SitIn(seat);
			}
			return(true);
		}

		/// <summary>
		/// Sits it in a chair in the player's chair pose, ignoring the chair's colliders while it's there
		/// </summary>
		/// <param name="seat">The chair</param>
		private void SitIn(Chair seat)
		{
			ai.StopMoving();
			seatPoint = seat.m_attachPoint;
			ZNetView view = seat.GetComponentInParent<ZNetView>();
			seatColliders = ((view != null) ? view.gameObject : seat.gameObject).GetComponentsInChildren<Collider>();
			foreach (Collider collider in seatColliders)
			{
				Physics.IgnoreCollision(character.m_collider, collider, true);
			}
			if (character is LivingVikingBody living)
			{
				living.SetSeated(true);
			}
			VikingPoses.SetChair(character, true);
			seated = true;
			HoldInSeat();
		}

		/// <summary>
		/// Holds it on its chair, still and facing the way the chair does, with its gravity off, which the game's own
		/// motion update turns back on every physics update (see VillageLife.HoldAttached)
		/// </summary>
		private void HoldInSeat()
		{
			if (!seated || seatPoint == null || character.m_body == null)
			{
				return;
			}
			transform.position = seatPoint.position;
			transform.rotation = seatPoint.rotation;
			character.m_body.position = seatPoint.position;
			character.m_body.rotation = seatPoint.rotation;
			character.m_body.useGravity = false;
			character.m_body.linearVelocity = Vector3.zero;
			character.m_body.angularVelocity = Vector3.zero;
			character.m_maxAirAltitude = seatPoint.position.y;
			character.m_lastGroundTouch = 0f;
			character.m_currentVel = Vector3.zero;
			character.SetMoveDir(Vector3.zero);
		}

		/// <summary>
		/// Holds it on its chair right after the game's motion update has moved it, so the physics that follows has
		/// nothing to move
		/// </summary>
		public void AfterMotion()
		{
			if (seated && nview != null && nview.IsValid() && nview.IsOwner())
			{
				long timed = PerfLog.Start();
				HoldInSeat();
				PerfLog.End(PerfLog.EnvoyGroup, "holding it in its chair", timed);
			}
		}

		/// <summary>
		/// Gets it up out of its chair when it's sitting, beside it when there's room (see ChairStand) and otherwise a
		/// little above where it sat, and lets go of a tavern chair it claimed
		/// </summary>
		private void LeaveSeat()
		{
			if (seated)
			{
				seated = false;
				StandUp();
			}
			seatPoint = null;
			seatColliders = null;
			if (tavernSeatView != null && nview != null && nview.IsValid())
			{
				VillageLife.ReleaseFor(tavernSeatView, nview.GetZDO().m_uid);
			}
			tavernSeat = null;
			tavernSeatView = null;
		}

		/// <summary>
		/// Ends its chair pose and stands it on the floor (see LeaveSeat)
		/// </summary>
		private void StandUp()
		{
			VikingPoses.SetChair(character, false);
			if (character is LivingVikingBody living)
			{
				living.SetSeated(false);
			}
			if (seatColliders != null)
			{
				foreach (Collider collider in seatColliders)
				{
					if (collider != null && character.m_collider != null)
					{
						Physics.IgnoreCollision(character.m_collider, collider, false);
					}
				}
			}
			Vector3 standing = ((seatPoint != null) ? seatPoint.position + Vector3.up * 0.5f : transform.position);
			if (seatPoint != null && ChairStand.FindSpot(seatPoint, character.m_collider, out Vector3 beside))
			{
				standing = beside;
			}
			if (character.m_body != null)
			{
				character.m_body.useGravity = true;
				character.m_body.linearVelocity = Vector3.zero;
				character.m_body.angularVelocity = Vector3.zero;
				character.m_body.position = standing;
			}
			transform.position = standing;
			// Put back on the character layer at once, as a city viking getting up is, so it can't fall through the
			// floor before the game's next character update (see VillageLife.DetachTo)
			Collider body = character.m_collider;
			if (body != null && body.gameObject.layer == Character.s_characterNetLayer && !character.IsAttached())
			{
				body.gameObject.layer = Character.s_characterLayer;
			}
		}
	}
}
