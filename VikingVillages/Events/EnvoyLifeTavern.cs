using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Dvergr viking or Dvergr rogue of an envoy in a city sitting a while in one of its taverns - claiming a free chair
	/// there the way the city's vikings claim theirs (see VillageLife.ClaimFor) and walking to it - a Dvergr viking sitting
	/// in the player's chair pose, held on the seat the way a city viking is (see VillageLife.HoldAttached), and a rogue,
	/// whose animations have no sitting, posed sitting by bending its bones as the mages are in the Jarl's house (see
	/// DvergrSitPose)
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// How likely a Dvergr viking or rogue strolling a city is to go and sit in one of its taverns, when it picks what
		/// to do
		/// </summary>
		private const float TavernWeight = 25f;

		/// <summary>
		/// How long it sits in the tavern at least and at most, in seconds - inside the time a claim on its chair lasts
		/// from when it sits (see VillageLife.ClaimTime)
		/// </summary>
		private const float TavernSitMin = 40f;
		private const float TavernSitMax = 80f;

		/// <summary>
		/// How near a chair's seat a player has to be to count as sitting in it, in meters
		/// </summary>
		private const float TavernSeatTaken = 0.5f;

		/// <summary>
		/// The tavern chair it claimed and its object, where it's held while it sits, the chair's colliders it ignores
		/// meanwhile, and whether it sits in it
		/// </summary>
		private Chair tavernSeat;
		private ZNetView tavernSeatView;
		private Transform tavernPoint;
		private Collider[] tavernColliders;
		private bool inTavernChair;

		/// <summary>
		/// Checks whether it goes and sits in the city's taverns now and then - a Dvergr viking or a Dvergr rogue, or a
		/// Dvergr traveler, mage or rogue
		/// </summary>
		/// <returns>True when it does</returns>
		private bool SitsInTaverns()
		{
			int role = Role();
			return(role == Envoy.VikingRole || role == Envoy.RogueRole || IsTraveler());
		}

		/// <summary>
		/// Checks whether it sits in the player's chair pose, rather than posed sitting by bending its bones - a Dvergr
		/// viking, whose body moves like a player's
		/// </summary>
		/// <returns>True when it does</returns>
		private bool SitsLikePlayer()
		{
			return(character is LivingVikingBody);
		}

		/// <summary>
		/// Picks a free chair in one of the city's taverns, at random, and claims it - one no viking holds and no player
		/// or viking sits in
		/// </summary>
		/// <returns>False when there's none</returns>
		private bool PickTavernSeat()
		{
			List<VillagePaths.House> taverns = new List<VillagePaths.House>();
			foreach (CityHomes.Place place in CityHomes.Places(village))
			{
				if (CityDesigns.Is(place.Design, CityDesigns.TavernName))
				{
					taverns.Add(place.House);
				}
			}
			if (taverns.Count == 0 || ZNetScene.instance == null)
			{
				return(false);
			}
			ZDOID me = nview.GetZDO().m_uid;
			List<Chair> free = new List<Chair>();
			List<ZNetView> views = new List<ZNetView>();
			List<Chair> seats = LoadedObjects.Chairs.Loaded();
			List<ZNetView> seatViews = LoadedObjects.Chairs.Views();
			for (int i = 0; i < seats.Count; i++)
			{
				ZNetView view = seatViews[i];
				Vector3 at = view.transform.position;
				if (!taverns.Exists((VillagePaths.House house) => Village.InHouse(house, at, 0.5f)))
				{
					continue;
				}
				Chair candidate = seats[i];
				if (candidate.m_attachPoint == null || candidate.m_inShip || !VillageLife.FreeFor(view, me))
				{
					continue;
				}
				Vector3 point = candidate.m_attachPoint.position;
				if (Player.IsPlayerInRange(point, TavernSeatTaken) || VillageLife.VikingOn(point))
				{
					continue;
				}
				free.Add(candidate);
				views.Add(view);
			}
			while (free.Count > 0)
			{
				int pick = Random.Range(0, free.Count);
				if (VillageLife.ClaimFor(views[pick], me))
				{
					tavernSeat = free[pick];
					tavernSeatView = views[pick];
					return(true);
				}
				free.RemoveAt(pick);
				views.RemoveAt(pick);
			}
			return(false);
		}

		/// <summary>
		/// Walks to its tavern chair and sits in it a while, then picks what to do next - giving up on it when it can't
		/// get there, or a player sat in it first
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunTavernSit(float dt)
		{
			if (tavernSeat == null || tavernSeatView == null || !tavernSeatView.IsValid())
			{
				SetDoing(Doing.Choose);
				return;
			}
			if (!inTavernChair)
			{
				Vector3 at = tavernSeat.m_attachPoint.position;
				if (Player.IsPlayerInRange(at, TavernSeatTaken))
				{
					SetDoing(Doing.Choose);
					return;
				}
				if (!Walk(dt, at, SeatReach))
				{
					return;
				}
				if (Utils.DistanceXZ(transform.position, at) > SeatJump)
				{
					SetDoing(Doing.Choose);
					return;
				}
				SitInTavernChair();
				VillageLife.ClaimFor(tavernSeatView, nview.GetZDO().m_uid);
				until = Time.time + Random.Range(TavernSitMin, TavernSitMax);
				return;
			}
			ai.StopMoving();
			HoldInTavernChair();
			if (Time.time >= until)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Sits it in its tavern chair - a Dvergr viking in the player's chair pose, ignoring the chair's colliders while
		/// it's there, and a rogue posed sitting by bending its bones (see DvergrSitPose), which holds it on the seat
		/// </summary>
		private void SitInTavernChair()
		{
			ai.StopMoving();
			if (!SitsLikePlayer())
			{
				DvergrSitPose.SetSeat(character, tavernSeat, DvergrSitPose.DefaultLift, DvergrSitPose.DefaultBack);
				inTavernChair = true;
				return;
			}
			tavernPoint = tavernSeat.m_attachPoint;
			tavernColliders = tavernSeatView.GetComponentsInChildren<Collider>();
			foreach (Collider collider in tavernColliders)
			{
				Physics.IgnoreCollision(character.m_collider, collider, true);
			}
			if (character is LivingVikingBody living)
			{
				living.SetSeated(true);
			}
			VikingPoses.SetChair(character, true);
			inTavernChair = true;
			HoldInTavernChair();
		}

		/// <summary>
		/// Holds it on its tavern chair, still and facing the way the chair does, with its gravity off, which the game's
		/// own motion update turns back on every physics update (see VillageLife.HoldAttached)
		/// </summary>
		private void HoldInTavernChair()
		{
			if (!inTavernChair || tavernPoint == null || character.m_body == null)
			{
				return;
			}
			transform.position = tavernPoint.position;
			transform.rotation = tavernPoint.rotation;
			character.m_body.position = tavernPoint.position;
			character.m_body.rotation = tavernPoint.rotation;
			character.m_body.useGravity = false;
			character.m_body.linearVelocity = Vector3.zero;
			character.m_body.angularVelocity = Vector3.zero;
			character.m_maxAirAltitude = tavernPoint.position.y;
			character.m_lastGroundTouch = 0f;
			character.m_currentVel = Vector3.zero;
			character.SetMoveDir(Vector3.zero);
		}

		/// <summary>
		/// Holds it on its tavern chair right after the game's motion update has moved it, so the physics that follows
		/// has nothing to move
		/// </summary>
		public void AfterMotion()
		{
			if (inTavernChair && nview != null && nview.IsValid() && nview.IsOwner())
			{
				long timed = PerfLog.Start();
				HoldInTavernChair();
				PerfLog.End(PerfLog.EnvoyGroup, "holding it in its tavern chair", timed);
			}
		}

		/// <summary>
		/// Gets it up out of its tavern chair, a Dvergr viking beside it when there's room (see ChairStand) and otherwise
		/// a little above where it sat, and a rogue standing up from its bent pose (see DvergrSitPose), and lets go of its
		/// claim on the chair
		/// </summary>
		private void LeaveTavernSeat()
		{
			if (inTavernChair && !SitsLikePlayer())
			{
				inTavernChair = false;
				if (DvergrSitPose.SeatOf(character) != ZDOID.None)
				{
					DvergrSitPose.SetSeat(character, null, DvergrSitPose.DefaultLift, DvergrSitPose.DefaultBack);
				}
			}
			if (inTavernChair)
			{
				inTavernChair = false;
				VikingPoses.SetChair(character, false);
				if (character is LivingVikingBody living)
				{
					living.SetSeated(false);
				}
				if (tavernColliders != null)
				{
					foreach (Collider collider in tavernColliders)
					{
						if (collider != null && character.m_collider != null)
						{
							Physics.IgnoreCollision(character.m_collider, collider, false);
						}
					}
				}
				Vector3 standing = ((tavernPoint != null) ? tavernPoint.position + Vector3.up * 0.5f : transform.position);
				if (tavernPoint != null && ChairStand.FindSpot(tavernPoint, character.m_collider, out Vector3 beside))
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
			tavernPoint = null;
			tavernColliders = null;
			if (tavernSeatView != null && nview != null && nview.IsValid())
			{
				VillageLife.ReleaseFor(tavernSeatView, nview.GetZDO().m_uid);
			}
			tavernSeat = null;
			tavernSeatView = null;
		}
	}
}
