using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Dvergr viking or Dvergr rogue of an envoy in a city sitting a while in one of its taverns - claiming a free chair
	/// there the way the city's vikings claim theirs (see VillageLife.ClaimFor), walking to it and sitting in it (see
	/// EnvoyLifeSeat)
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
		/// The tavern chair it claimed, and its object
		/// </summary>
		private Chair tavernSeat;
		private ZNetView tavernSeatView;

		/// <summary>
		/// Checks whether it goes and sits in the city's taverns now and then - a Dvergr viking or a Dvergr rogue
		/// </summary>
		/// <returns>True when it does</returns>
		private bool SitsInTaverns()
		{
			int role = Role();
			return(role == Envoy.VikingRole || role == Envoy.RogueRole);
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
			if (!seated)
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
				SitIn(tavernSeat);
				VillageLife.ClaimFor(tavernSeatView, nview.GetZDO().m_uid);
				until = Time.time + Random.Range(TavernSitMin, TavernSitMax);
				return;
			}
			ai.StopMoving();
			HoldInSeat();
			if (Time.time >= until)
			{
				SetDoing(Doing.Choose);
			}
		}
	}
}
