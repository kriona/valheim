using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Jarl delivering food for the Chef and Baker in up to half of their idle time at work (see
	/// FindJarlDelivery and DeliverJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often the Jarl's time is counted and a trip is checked for having to end, in seconds, and the longest time
		/// between two counts that still goes to the job they're at - past it they were in a fight or the like
		/// </summary>
		private const float JarlCheckInterval = 1f;
		private const float JarlCheckGap = 3f;

		/// <summary>
		/// When the Jarl's time was last counted, by Time.time, or below 0 before it has been (see UpdateJarlDelivery)
		/// </summary>
		private float jarlCheckedAt = -1f;

		/// <summary>
		/// How the Jarl has shared today's idle time between idling and delivering
		/// </summary>
		private readonly CityIdleShare jarlShare = new CityIdleShare();

		/// <summary>
		/// What's left to deliver of the trip the Jarl is on, or of one something broke into that they go on with later
		/// (see PauseJarlDelivery), or null for none
		/// </summary>
		private List<DeliveryStop> jarlDrops;

		/// <summary>
		/// Checks whether the viking is a city's Jarl on a delivery trip in their idle time, which all of their own work
		/// breaks into
		/// </summary>
		/// <returns>True when it is</returns>
		private bool DeliversInIdleTime()
		{
			return(job is DeliverJob delivery && delivery.IdleTime);
		}

		/// <summary>
		/// Checks whether an item is food the Jarl carries for a trip they're on or go on with later, so it isn't put away
		/// or handed over meanwhile, on the game running them (see CarriesForTrip for any other)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it is</returns>
		private bool HoldsDelivery(string item)
		{
			return(jarlDrops != null && nview != null && nview.IsValid() && nview.IsOwner() && jarlDrops.Exists((DeliveryStop drop) => drop.Item == item));
		}

		/// <summary>
		/// Checks whether an item is food the Jarl carries for a trip, whichever game runs them - by the trip itself on
		/// the game running them (see HoldsDelivery), and on any other by the note on their ZDO (see CityJarlTrip)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it is</returns>
		private bool CarriesForTrip(string item)
		{
			if (nview == null || !nview.IsValid())
			{
				return(false);
			}
			return(nview.IsOwner() ? HoldsDelivery(item) : CityJarlTrip.Bringing(CityJarlTrip.Of(nview.GetZDO()), NetTime.Now()).Exists((CityJarlTrip.Stop stop) => stop.Item == item));
		}

		/// <summary>
		/// Lists what the city's Jarl is bringing to its chests, on a trip they're on or go on with later, by the note on
		/// their ZDO (see CityJarlTrip), so it's the same on every game
		/// </summary>
		/// <returns>The deliveries, only read</returns>
		private List<CityJarlTrip.Stop> JarlBringing()
		{
			List<CityJarlTrip.Stop> bringing = new List<CityJarlTrip.Stop>();
			long now = NetTime.Now();
			foreach (VillageLife life in All)
			{
				if (life == null || life.nview == null || !life.nview.IsValid())
				{
					continue;
				}
				ZDO zdo = life.nview.GetZDO();
				List<CityJarlTrip.Stop> stops = CityJarlTrip.Bringing(CityJarlTrip.Of(zdo), now);
				if (stops.Count > 0 && Village.Of(zdo) is Village home && home.Zdo.m_uid == village.Zdo.m_uid)
				{
					bringing.AddRange(stops);
				}
			}
			return(bringing);
		}

		/// <summary>
		/// Counts how much food the city's Jarl is bringing to a chest's building, so another trip doesn't bring it too -
		/// they give the city's Deliver order back once they've picked the food up
		/// </summary>
		/// <param name="to">The chest</param>
		/// <param name="counts">Whether an item counts, by its prefab name</param>
		/// <param name="bringing">What the Jarl is bringing (see JarlBringing)</param>
		/// <returns>How many</returns>
		private int JarlBrings(Container to, System.Predicate<string> counts, List<CityJarlTrip.Stop> bringing)
		{
			if (bringing.Count == 0)
			{
				return(0);
			}
			bool inHouse = BuildingOf(to, out VillagePaths.House home);
			int brings = 0;
			foreach (CityJarlTrip.Stop stop in bringing)
			{
				if (counts(stop.Item) && (CityJarlTrip.GoesTo(stop, to.transform.position) || (inHouse && Village.InHouse(home, stop.At, DeliveryHousePadding))))
				{
					brings += stop.Count;
				}
			}
			return(brings);
		}

		/// <summary>
		/// Lists what's left of the Jarl's trip for the note on their ZDO, leaving out any chest that's gone
		/// </summary>
		/// <returns>The deliveries, none without a trip</returns>
		private List<CityJarlTrip.Stop> JarlTripStops()
		{
			List<CityJarlTrip.Stop> stops = new List<CityJarlTrip.Stop>();
			if (jarlDrops == null)
			{
				return(stops);
			}
			foreach (DeliveryStop drop in jarlDrops)
			{
				if (drop.Chest != null)
				{
					stops.Add(new CityJarlTrip.Stop { At = drop.Chest.transform.position, Item = drop.Item, Count = drop.Count });
				}
			}
			return(stops);
		}

		/// <summary>
		/// Notes what's left of the Jarl's trip on their ZDO for every game to count, or clears the note without one,
		/// writing it only when it's due (see CityJarlTrip.Note)
		/// </summary>
		private void NoteJarlTrip()
		{
			if (nview != null && nview.IsValid())
			{
				CityJarlTrip.Note(nview.GetZDO(), JarlTripStops());
			}
		}

		/// <summary>
		/// Checks whether another game ran the Jarl since their trip was last noted and gave the trip up (see
		/// CityJarlTrip.TakenOver) - it had no trip to go on with, so the food was loot like any other there
		/// </summary>
		/// <returns>True when one did</returns>
		private bool JarlTripTakenOver()
		{
			return(CityJarlTrip.TakenOver(CityJarlTrip.Of(nview.GetZDO()), JarlTripStops()));
		}

		/// <summary>
		/// Works out why the viking may make no deliveries as its city's Jarl now - only in their work time by day while
		/// they work as the Jarl, never from the morning a Dvergr envoy is expected until it's seen out, nor while leaving
		/// on a quest
		/// </summary>
		/// <returns>Why, for the test log, or null when they may</returns>
		private string JarlDeliveryBlock()
		{
			if (!CityLets(CityChores.Chore.IdleDeliver))
			{
				return("not their work time, or they stand in for another");
			}
			if (IsNight() || IsDusk())
			{
				return("it's getting dark");
			}
			if (SettingOutOnQuest() || Travelling())
			{
				return("leaving on a quest");
			}
			return(EnvoyLife.KeepsHome(village, nview.GetZDO()) ? "a Dvergr envoy's visit" : null);
		}

		/// <summary>
		/// Counts the time a city's Jarl spends idle and delivering at work, every JarlCheckInterval seconds, and ends the
		/// trip they're on or go on with later once they may make no more deliveries (see JarlDeliveryBlock) - the food
		/// they still carry is then loot like any other, which goes back to the chest it's delivered from. It keeps the note
		/// of the trip from running out, and clears one left by another game that ran the Jarl
		/// </summary>
		private void UpdateJarlDelivery()
		{
			float since = Time.time - jarlCheckedAt;
			if (jarlCheckedAt >= 0f && since < JarlCheckInterval)
			{
				return;
			}
			bool counted = (jarlCheckedAt >= 0f && since <= JarlCheckGap);
			jarlCheckedAt = Time.time;
			if (jarlDrops == null)
			{
				NoteJarlTrip();
				if (!IsCityJarl())
				{
					return;
				}
			}
			if (counted && EnvMan.instance != null && CityActivity() == CitySchedule.Activity.Work)
			{
				jarlShare.Add(EnvMan.instance.GetDay(), WorkdayTally.IsNoWork(JobName(job)), DeliversInIdleTime(), since);
			}
			if (jarlDrops == null)
			{
				return;
			}
			string block = (JarlTripTakenOver() ? "another player's game ran them meanwhile" : JarlDeliveryBlock());
			if (block == null)
			{
				NoteJarlTrip();
				return;
			}
			if (DeliversInIdleTime())
			{
				Interrupt("no more deliveries by the Jarl, " + block);
			}
			EndJarlDelivery(block);
		}

		/// <summary>
		/// Gives up what's left of the Jarl's trip, when there is any, so the food they carry for it is loot like any
		/// other, and clears its note
		/// </summary>
		/// <param name="why">Why, for the test log</param>
		private void EndJarlDelivery(string why)
		{
			if (jarlDrops != null)
			{
				TestLog.Count("Jarl's delivery trips given up with food left to put back, by why", why);
				jarlDrops = null;
				NoteJarlTrip();
			}
		}

		/// <summary>
		/// Keeps what's left of the Jarl's trip as it ends, for the food they carry, so they go on with it once what broke
		/// into it is done (see FindJarlDelivery) - nothing once every chest has had its delivery, or before they've picked
		/// any food up
		/// </summary>
		private void PauseJarlDelivery()
		{
			if (jarlDrops == null)
			{
				return;
			}
			jarlDrops.RemoveAll((DeliveryStop drop) => drop.Chest == null || CarriedLootOf(drop.Item) <= 0);
			if (stoppingFor != null)
			{
				TestLog.Count("Jarl's delivery trips broken into, by why", stoppingFor + ((jarlDrops.Count > 0) ? ", with food to deliver" : ", with no food picked up"));
			}
			if (jarlDrops.Count == 0)
			{
				jarlDrops = null;
			}
			NoteJarlTrip();
		}

		/// <summary>
		/// Goes on with a trip of the Jarl's something broke into, delivering the food they still carry for it - with no
		/// claim on the city's Deliver orders, since the other trips count what they bring (see JarlBrings)
		/// </summary>
		/// <returns>The job, or null when they have no trip to go on with</returns>
		private Job ResumeJarlDelivery()
		{
			if (jarlDrops == null || JarlDeliveryBlock() != null)
			{
				return(null);
			}
			TestLog.Count("City", "Jarl's delivery trips gone on with");
			return(new DeliverJob(this, new List<DeliveryStop>(), jarlDrops, new List<string>(), true));
		}

		/// <summary>
		/// Finds a short delivery trip for a city's Jarl to make in place of idling - of the Chef's or Baker's food the
		/// households are short of (an open Deliver order, see CityWorkOrders), to the CityDeliveries.JarlPlaces buildings
		/// most in need of it, while they've spent less of their work time today delivering than idling (see
		/// CityIdleShare). A cook whose food a household is out of comes first, then the one furthest behind on their
		/// orders. It leaves out a food another viking is delivering, and carries none of the city's backup food. It looks
		/// at most every DeliveryLookInterval seconds
		/// </summary>
		/// <returns>The job, or null for any other viking, or with nothing to deliver now</returns>
		private Job FindJarlDelivery()
		{
			if (Time.time < nextDeliveryLook || !IsCityJarl() || EnvMan.instance == null)
			{
				return(null);
			}
			nextDeliveryLook = Time.time + DeliveryLookInterval;
			long start = PerfLog.Start();
			Job delivery = JarlDeliveryNow(out string why);
			PerfLog.End(PerfLog.FindGroup, "a delivery for the Jarl", start);
			if (delivery == null)
			{
				TestLog.Count("Jarl's idle looks with no delivery, by why", why);
			}
			return(delivery);
		}

		/// <summary>
		/// Plans the Jarl's delivery trip, for FindJarlDelivery
		/// </summary>
		/// <param name="why">Set to why there's none, for the test log, or null when there's one</param>
		/// <returns>The job, or null when there's none</returns>
		private Job JarlDeliveryNow(out string why)
		{
			why = JarlDeliveryBlock();
			if (why != null)
			{
				return(null);
			}
			if (!jarlShare.Allows(EnvMan.instance.GetDay()))
			{
				why = "they've delivered for as long as they've idled today";
				return(null);
			}
			if (CitySchedule.UntilPartEndNow(nview.GetZDO()) <= CityDeliveries.JarlLastStart)
			{
				why = "too near the end of their work";
				return(null);
			}
			List<CityWorkOrders.Order> orders = CityWorkOrders.Of(village);
			List<CityProfessions.Profession> cooks = new List<CityProfessions.Profession>(CityWorkOrders.MostBehind(orders, CityDeliveries.Helped));
			List<CityProfessions.Profession> urgent = cooks.FindAll((CityProfessions.Profession cook) => orders.Exists((CityWorkOrders.Order order) => order.Kind == CityWorkOrders.Kind.Deliver && order.Urgent && order.Profession == cook));
			cooks.RemoveAll((CityProfessions.Profession cook) => urgent.Contains(cook));
			cooks.InsertRange(0, urgent);
			CityFood.Diet diet = CityFood.DietOf(village);
			List<Container> chests = null;
			foreach (CityProfessions.Profession cook in cooks)
			{
				List<string> going = new List<string>();
				int outOf = 0;
				foreach (string item in CityDeliveries.Delivers(cook, CityKind.IsHarbor(village)))
				{
					CityWorkOrders.Order order = CityWorkOrders.Find(orders, CityWorkOrders.Kind.Deliver, item);
					if (order == null || !CityDeliveries.GoesOut(item, diet))
					{
						continue;
					}
					// What a household is out of is planned first, so it's the first to fill what they can carry
					going.Insert((order.Urgent ? outOf : going.Count), item);
					outOf += (order.Urgent ? 1 : 0);
				}
				if (going.Count == 0)
				{
					continue;
				}
				chests = (chests ?? UsableChests());
				List<string> held = PlanClaimed(cook, going, chests, false, CityDeliveries.JarlPlaces, out List<DeliveryStop> pickups, out List<DeliveryStop> drops);
				if (drops.Count > 0)
				{
					bool outOfOne = held.Exists((string item) => going.IndexOf(item) < outOf);
					TestLog.Count("Delivery trips, by why", "by the Jarl in their idle time, for the " + CityProfessions.Name(cook) + ", " + (outOfOne ? "a household out of it" : "households short of it"));
					return(new DeliverJob(this, pickups, drops, held, true));
				}
			}
			why = ((chests == null) ? "no household short of food" : "another viking delivering what the households are short of, or none they can use or carry");
			return(null);
		}
	}
}
