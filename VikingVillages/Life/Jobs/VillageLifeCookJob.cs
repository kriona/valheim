using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Cooking at the village's cooking stations (see CookJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether a cook sets off for a chest for more raw food - only with nothing on its stations done or still
		/// cooking, since done food burns once it has been on as long again as it took to cook, and a trip to a chest
		/// can take longer while the stations it holds are left to no other viking - with room on a lit station, carrying
		/// none, not having tried a chest since it last took food off, and not from dusk on unless it's working late
		/// </summary>
		/// <param name="done">Whether done food is on its stations</param>
		/// <param name="carries">Whether it carries raw food a station with room cooks</param>
		/// <param name="cooking">Whether food is still cooking on its lit stations</param>
		/// <param name="room">Whether a lit station of its has room</param>
		/// <param name="tried">Whether it has tried a chest since it last took food off</param>
		/// <param name="evening">Whether it's dusk or night and it isn't working late</param>
		/// <returns>True when it does</returns>
		internal static bool FetchesRaw(bool done, bool carries, bool cooking, bool room, bool tried, bool evening)
		{
			return(!done && !carries && !cooking && room && !tried && !evening);
		}

		/// <summary>
		/// For the test log, how a cook's job ended that couldn't get to any station with work for it
		/// </summary>
		internal const string NoStationReached = "couldn't get to a station";

		/// <summary>
		/// For the test log, says why a cook's job ended with nothing done, cooking or to put on its stations - a station
		/// it couldn't get to, dusk or night, no lit station with room, or what went wrong on its last trip for raw food
		/// </summary>
		/// <param name="cutOff">Whether it gave up on a station and did nothing at any other</param>
		/// <param name="evening">Whether it's dusk or night and it isn't working late</param>
		/// <param name="room">Whether a lit station of its has room</param>
		/// <param name="fetchMiss">What went wrong on its last trip for raw food, or null when nothing did</param>
		/// <returns>Why</returns>
		internal static string CookEnding(bool cutOff, bool evening, bool room, string fetchMiss)
		{
			if (cutOff)
			{
				return(NoStationReached);
			}
			if (evening)
			{
				return("its stations empty at dusk or night");
			}
			if (!room)
			{
				return("no lit station with room");
			}
			return(fetchMiss ?? "nothing more to cook");
		}

		/// <summary>
		/// How far from a city cook's stations the chests lie that it makes a meal from while its food cooks, and puts
		/// what it carries in between rounds, in meters - far enough for every chest of its own building, from whichever
		/// station it starts at, so it's never far when food is done
		/// </summary>
		internal const float CookChestReach = 15f;

		/// <summary>
		/// Checks whether a cook works on a meal at the cauldron or food preparation table rather than see to its
		/// stations - with nothing done on them and nothing to put on, starting one only while food cooks on them, and
		/// going on with one under way
		/// </summary>
		/// <param name="done">Whether done food is on its stations</param>
		/// <param name="raw">Whether it carries raw food a station with room cooks</param>
		/// <param name="cooking">Whether food is still cooking on its lit stations</param>
		/// <param name="underWay">Whether it has a meal under way</param>
		/// <param name="makesMeals">Whether it makes meals while its food cooks - a city's cook whose profession makes
		/// them, in its work time</param>
		/// <returns>True when it does</returns>
		internal static bool WorksOnSideMeal(bool done, bool raw, bool cooking, bool underWay, bool makesMeals)
		{
			return(!done && !raw && (underWay || (cooking && makesMeals)));
		}

		/// <summary>
		/// How many pieces a city's cook carries for the chests by its stations before it puts them away partway through
		/// a round, so it isn't at the chests for every piece
		/// </summary>
		internal const int StowMidRoundLeast = 10;

		/// <summary>
		/// Checks whether a city's cook puts what it carries away while its food cooks, before it looks for another meal
		/// to make - in a round that goes on past one load of its stations, as the Baker's does while the dough it makes
		/// keeps the ovens full, and with enough to put away. What it baked is then in the chests for its next meal
		/// </summary>
		/// <param name="putOn">How many pieces it has put on its stations this round</param>
		/// <param name="slots">How many pieces its stations hold</param>
		/// <param name="stowable">How many pieces it carries that the chests by its stations have room for</param>
		/// <returns>True when it does</returns>
		internal static bool StowsMidRound(int putOn, int slots, int stowable)
		{
			return(putOn > slots && stowable >= StowMidRoundLeast);
		}

		/// <summary>
		/// How long a trip to put food away partway through a round goes on with done food on the stations, in seconds -
		/// well under the time food takes to burn once it's done
		/// </summary>
		internal const float StowTripMost = 10f;

		/// <summary>
		/// Checks whether a cook leaves a trip to put food away for the done food on its stations - only partway through a
		/// round, and only a trip that has taken long, so food coming off a piece at a time doesn't keep turning it back
		/// </summary>
		/// <param name="midRound">Whether it's partway through a round</param>
		/// <param name="done">Whether done food is on its stations</param>
		/// <param name="seconds">How long it has been on the trip, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesStow(bool midRound, bool done, float seconds)
		{
			return(midRound && done && seconds >= StowTripMost);
		}

		/// <summary>
		/// Checks whether a city's cook that has emptied its stations lets the look for work hand it a delivery, a fetch
		/// from the farm or an oven to fuel before it fetches more raw food (see FindCookBreakWork) - once a round, after
		/// taking food off, and after each meal made ahead of cooking, and not with a meal under way
		/// </summary>
		/// <param name="takenOff">How many pieces it has taken off its stations in this job</param>
		/// <param name="mealsAhead">How many meals it has made ahead of cooking in this job (see MealAheadOfCooking)</param>
		/// <param name="mealUnderWay">Whether it has a meal under way at the cauldron or food preparation table</param>
		/// <param name="asked">Whether it has let the look for work in since it last took food off or made such a meal</param>
		/// <returns>True when it does</returns>
		internal static bool CookBreaksRound(int takenOff, int mealsAhead, bool mealUnderWay, bool asked)
		{
			return((takenOff > 0 || mealsAhead > 0) && !mealUnderWay && !asked);
		}

		/// <summary>
		/// Finds the work a city's cook between rounds on its stations takes up first (see CookJob.BetweenRounds) - a
		/// delivery that has come due (see FindDeliveryWork), a fetch from the farm for a chest of its building's that
		/// has run short (see FindFetchWork), or for the Baker an oven down to half its fuel (see FindOvenFuelWork),
		/// since its other chores wait while there's food to bake
		/// </summary>
		/// <returns>The job, or null when none is due</returns>
		private Job FindCookBreakWork()
		{
			Job deliver = (CityLets(CityChores.Chore.Deliver) ? FindDeliveryWork() : null);
			Job work = deliver ?? (CityLets(CityChores.Chore.Fetch) ? FindFetchWork(true) : null);
			return(work ?? (CityLets(CityChores.Chore.Mill) ? FindOvenFuelWork() : null));
		}

		/// <summary>
		/// Checks whether the viking makes a meal at the cauldron or food preparation table while its food cooks - a
		/// city's cook whose profession makes meals, in its work time, by day or while working late the way meals are made
		/// (see FindMealWork)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool MakesMealsWhileCooking()
		{
			return(village != null && village.IsCity() && !KitchenDayOver() && CityLets(CityChores.Chore.Meal));
		}

		/// <summary>
		/// Lists the village's chests the viking may use within CookChestReach of a point, like a cook's station
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>The chests</returns>
		private List<Container> CookChestsNear(Vector3 at)
		{
			return(UsableChests().FindAll((Container chest) => Vector3.Distance(chest.transform.position, at) <= CookChestReach));
		}

		/// <summary>
		/// Describes what a cook did since it took its stations on, for the line written as it takes burnt food off them
		/// - its last trip to a chest, how long ago it set off, how far from its stations it got and when it turned back,
		/// or that it made none
		/// </summary>
		/// <param name="held">How long it has held its stations, in seconds</param>
		/// <param name="sinceLeft">How long since it last set off for a chest, in seconds, or below 0 when it hasn't</param>
		/// <param name="chestOff">How far the chest was from its stations, in meters</param>
		/// <param name="farthest">How far from its stations it got, in meters</param>
		/// <param name="turnedAfter">How long after setting off it turned back, in seconds, or below 0 while it's still on its
		/// way</param>
		/// <returns>The description</returns>
		internal static string DescribeCookTrip(float held, float sinceLeft, float chestOff, float farthest, float turnedAfter)
		{
			string holding = "holding them for " + held.ToString("F0") + "s";
			if (sinceLeft < 0f)
			{
				return("it hasn't left its stations for a chest, " + holding);
			}
			string back = ((turnedAfter < 0f) ? "still on its way" : "turning back after " + turnedAfter.ToString("F0") + "s");
			return("it last left its stations for a chest " + chestOff.ToString("F1") + "m off " + sinceLeft.ToString("F0") + "s ago, getting " + farthest.ToString("F1") + "m from them and " + back + ", " + holding);
		}

		/// <summary>
		/// The parts of a city cook's round on its stations, for the line written as each round ends (see
		/// DescribeCookRound) - fetching raw food, walking to its stations, putting food on and taking it off, waiting by
		/// them while the food cooks, making a meal while it cooks, putting food away, letting the look for work in
		/// between rounds, and making meals ahead of cooking
		/// </summary>
		internal enum CookRoundPart
		{
			Fetch,
			Walk,
			Load,
			Idle,
			Meal,
			Stow,
			Break,
			MealAhead
		}

		/// <summary>
		/// What each part of a cook's round is called in the log, in CookRoundPart's order
		/// </summary>
		private static readonly string[] CookRoundPartNames = { "fetch", "walk", "load", "idle", "meal", "stow", "break", "meal ahead of cooking" };

		/// <summary>
		/// Describes a city cook's round on its stations for the log - how long it took, the seconds each part that took
		/// any took, and how many pieces it put on and took off
		/// </summary>
		/// <param name="seconds">The seconds each part took, in CookRoundPart's order</param>
		/// <param name="putOn">How many pieces it put on its stations</param>
		/// <param name="takenOff">How many pieces it took off them</param>
		/// <returns>Like "155s: fetch 20s, load 12s, idle 80s; put on 10, took off 10"</returns>
		internal static string DescribeCookRound(float[] seconds, int putOn, int takenOff)
		{
			float total = 0f;
			List<string> parts = new List<string>();
			for (int i = 0; i < seconds.Length && i < CookRoundPartNames.Length; i++)
			{
				total += seconds[i];
				if (seconds[i] >= 0.5f)
				{
					parts.Add(CookRoundPartNames[i] + " " + seconds[i].ToString("F0") + "s");
				}
			}
			return(total.ToString("F0") + "s: " + ((parts.Count > 0) ? string.Join(", ", parts) : "nothing timed") + "; put on " + putOn + ", took off " + takenOff);
		}

		/// <summary>
		/// Cooking at the village's cooking stations - at the one it set out for and the others at the same fire no other
		/// viking is at, so it cooks all it can at once - putting the raw food it carries on, fetching more from the
		/// village's chests while they have room once nothing on them is cooking, waiting by them while it cooks, and
		/// taking off what's done, coal included, to put away - or only taking off what's done, for a viking pulled off
		/// other work. A city's cook makes a meal at the cauldron or food preparation table while its food cooks, from
		/// the chests by its stations, puts what it carries in those chests between rounds or partway through a long one
		/// (see StowsMidRound), and between rounds lets a delivery, a fetch from the farm or an oven to fuel that has come
		/// due take over (see BetweenRounds). While the city is short of the meal next to what it cooks, it makes the meal
		/// ahead of cooking more (see StartMealAhead)
		/// </summary>
		private class CookJob : Job
		{
			/// <summary>
			/// For the log of a cook giving up on getting to where it cooks at a station (see LogGiveUp) - how near the spot
			/// counts as stopping short of it, how far from it the navmesh is looked for and how far from it what stands
			/// beside it is listed, in meters
			/// </summary>
			private const float GiveUpNear = 3f;
			private const float GiveUpMeshRange = 3f;
			private const float GiveUpBeside = 1.5f;

			/// <summary>
			/// The layers what stands beside a cook's spot is looked for on (see LogGiveUp)
			/// </summary>
			private static int besideMask;

			/// <summary>
			/// The stations it cooks at, each claimed, and all of those at the fire it reaches past - the same ones and those
			/// it leaves alone because it couldn't get to them, which can still stand between it and one it cooks at (see
			/// InReach)
			/// </summary>
			private readonly List<CookingStation> stations = new List<CookingStation>();
			private readonly List<CookingStation> reachedPast = new List<CookingStation>();

			/// <summary>
			/// Whether it has given up on getting to a station in this job (see DropStation)
			/// </summary>
			private bool droppedStation;
			private Container chest;
			private CookingStation fetchFor;
			private bool chestTried;

			/// <summary>
			/// Taking raw food no chest holds from another viking of the village who carries it, or null while it isn't (see
			/// RawHandOver)
			/// </summary>
			private HandOver giving;

			/// <summary>
			/// For the test log, how the job ended, or null while it hasn't (see End), and what went wrong on its last trip
			/// for raw food, or null when nothing did (see CookEnding)
			/// </summary>
			private string ending;
			private string fetchMiss;

			/// <summary>
			/// The meal a city's cook makes while its food cooks (see WorksOnSideMeal), or null, and whether it's paused
			/// while the cook sees to its stations
			/// </summary>
			private MealJob sideMeal;
			private bool sidePaused;

			/// <summary>
			/// For a city's cook making meals ahead of cooking more raw food (see StartMealAhead) - whether the meal under
			/// way is one of those, whether it goes on with them until the city has caught up, whether one couldn't be made
			/// since it last took food off, so it cooks instead of looking again, and how many it has made
			/// </summary>
			private bool mealAhead;
			private bool catchingUp;
			private bool mealAheadMissed;
			private int mealsAhead;

			/// <summary>
			/// The chest a city's cook takes something it carries to and the item (see StartStow), whether it has looked for
			/// one since it last took food off, and whether it has let the look for work in since then (see CookBreaksRound)
			/// </summary>
			private Container stowChest;
			private ItemDrop.ItemData stowItem;
			private bool stowLooked;
			private bool breakAsked;

			/// <summary>
			/// Whether a city's cook is putting what it carries away partway through a round (see StowMidRound), when it set
			/// off for the chest it's going to, and when it may next start after leaving a trip for done food (see
			/// LeavesStow), by Time.time
			/// </summary>
			private bool stowsMidRound;
			private float stowFrom;
			private float nextStowMidRound;

			/// <summary>
			/// Whether a city's cook is between rounds on its stations, for the look for work to hand it a delivery, a
			/// fetch from the farm or an oven to fuel (see FindCookBreakWork)
			/// </summary>
			public bool BetweenRounds { get; private set; }
			private float actAt = -1f;
			private float nextRenew;
			private float nextHeldTake;

			/// <summary>
			/// Its last trip to a chest, for the log as it takes burnt food off (see DescribeCookTrip) - when it set off, in
			/// Time.time seconds or below 0 before it has, how far the chest was from the station it fetched for and how far
			/// from it the viking got, in meters, and when it turned back, below 0 while it's still on its way
			/// </summary>
			private float tripFrom = -1f;
			private float tripChest;
			private float tripFarthest;
			private float tripTurned = -1f;

			/// <summary>
			/// What it's doing at its stations, for the debug hover text
			/// </summary>
			private string doing = "starting";

			/// <summary>
			/// How many pieces it has put on its stations and taken off them in this job, for the debug hover text
			/// </summary>
			private int putOn;
			private int takenOff;

			/// <summary>
			/// For the log of a city cook's rounds (see EndRound) - the seconds each part of the round under way has taken,
			/// in CookRoundPart's order, the part it's on, and how many pieces it had put on and taken off as the round began
			/// </summary>
			private readonly float[] roundSeconds = new float[CookRoundPartNames.Length];
			private CookRoundPart roundPart = CookRoundPart.Walk;
			private int roundPutOn;
			private int roundTakenOff;

			/// <summary>
			/// Whether it only takes off done food before it burns, and leaves cooking more to others - for a viking pulled
			/// off other work, or keeping guard through a raid
			/// </summary>
			private readonly bool takeOffOnly;

			/// <summary>
			/// Makes the job, with the station already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="cooker">The cooking station</param>
			/// <param name="takeOff">True to only take off done food (see takeOffOnly)</param>
			public CookJob(VillageLife owner, CookingStation cooker, bool takeOff = false) : base(owner)
			{
				stations.Add(cooker);
				reachedPast.Add(cooker);
				nextRenew = Time.time + ClaimRenew;
				takeOffOnly = takeOff;
			}

			/// <summary>
			/// Claims the other stations at the same fire as the one it set out for (see CookTogether) that no other viking
			/// is at, and in a city that are its own (see CooksAt), to cook at them too - but for one it couldn't get to
			/// lately (see Avoided), which it only reaches past
			/// </summary>
			public override void Begin()
			{
				CookingStation first = stations[0];
				if (first == null)
				{
					return;
				}
				foreach (CookingStation other in VillageCooking.Stations(life.village, first.transform.position))
				{
					ZNetView view = ((other != null) ? other.GetComponent<ZNetView>() : null);
					if (other == first || view == null || Utils.DistanceXZ(other.transform.position, first.transform.position) > CookTogether || !life.CooksAt(other))
					{
						continue;
					}
					if (!life.IsFree(view))
					{
						continue;
					}
					reachedPast.Add(other);
					if (!life.Avoided(view.GetZDO().m_uid) && life.ClaimObject(view))
					{
						stations.Add(other);
					}
				}
			}

			/// <summary>
			/// Leaves a station it couldn't get to alone for a while and lets go of it, so another viking can see to the food
			/// on it, and cooks on at its other stations - which the raw food it carries goes on, or into a chest once the
			/// job ends when none of them cooks it (see FindLootWork)
			/// </summary>
			/// <param name="target">The station</param>
			/// <param name="spot">Where it cooks at the station from (see CookStand)</param>
			private void DropStation(CookingStation target, Vector3 spot)
			{
				LogGiveUp(target, spot);
				NoteStandFailed(target.m_nview, StandKind.Cook);
				life.Avoid(target.m_nview);
				stations.Remove(target);
				life.ReleaseObject(target.m_nview);
				droppedStation = true;
				// The spot for the next station can be the same one or beside it, so its walk counts from the start
				life.ResetStuck();
			}

			/// <summary>
			/// Claims the stations at its fire it left alone again, once it no longer does (see Avoided) and when no other
			/// viking is at them - asked between rounds, since a city's cook can go on with one job all day. They come after
			/// its others, which it fills first
			/// </summary>
			/// <returns>True when it took any back</returns>
			private bool TakeBackStations()
			{
				bool took = false;
				foreach (CookingStation cooker in reachedPast)
				{
					if (cooker == null || cooker.m_nview == null || !cooker.m_nview.IsValid() || stations.Contains(cooker) || life.Avoided(cooker.m_nview.GetZDO().m_uid))
					{
						continue;
					}
					if (life.ClaimObject(cooker.m_nview))
					{
						stations.Add(cooker);
						took = true;
					}
				}
				return(took);
			}

			/// <summary>
			/// Checks whether it gave up on a station and did nothing at any other, for how the job ended (see CookEnding)
			/// </summary>
			/// <returns>True when it did</returns>
			private bool CutOff()
			{
				return(droppedStation && putOn == 0 && takenOff == 0);
			}

			/// <summary>
			/// Fetches raw food from a chest when it carries none and nothing on its stations is cooking (see FetchesRaw), as
			/// much as its stations have room for, puts it on them a piece at a time, waits while it cooks and takes off
			/// what's done - done food first, before it burns. A city's cook makes a meal while its food cooks (see
			/// WorkOnSideMeal), and between rounds, or partway through a long one, puts what it carries in a chest by its
			/// stations (see StartStow and StowMidRound). Between rounds it also lets a delivery, a fetch from the farm or an
			/// oven to fuel take over (see CookBreaksRound), then makes a meal the city is short of ahead of fetching more
			/// (see StartMealAhead). A station it can't get to it leaves alone for a while, cooking on at the others (see
			/// DropStation)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once nothing is left to cook or take off and no meal is under way, or it can't get to any of
			/// its stations</returns>
			public override bool Tick(float dt)
			{
				stations.RemoveAll((CookingStation cooker) => cooker == null || cooker.m_nview == null || !cooker.m_nview.IsValid());
				if (stations.Count == 0)
				{
					ending = "its stations gone";
					return(true);
				}
				// The time since the last update went to the part of the round it was on then
				roundSeconds[(int)roundPart] += dt;
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					foreach (CookingStation cooker in stations)
					{
						life.ClaimObject(cooker.m_nview);
					}
				}
				BetweenRounds = false;
				if (chest != null)
				{
					roundPart = CookRoundPart.Fetch;
					PauseSideMeal("fetching raw food");
					return(Fetch(dt));
				}
				if (giving != null)
				{
					roundPart = CookRoundPart.Fetch;
					PauseSideMeal("fetching raw food");
					if (giving.Tick(dt))
					{
						giving = null;
					}
					return(false);
				}
				if (stowChest != null)
				{
					roundPart = CookRoundPart.Stow;
					PauseSideMeal("putting food away");
					return(Stow(dt));
				}
				CookingStation done = stations.Find((CookingStation cooker) => cooker.HaveDoneItem());
				if (takeOffOnly && done == null)
				{
					ending = (CutOff() ? NoStationReached : "took the done food off");
					return(true);
				}
				int room = 0;
				CookingStation roomy = null;
				foreach (CookingStation cooker in stations)
				{
					int free = (VillageCooking.IsLit(cooker) ? VillageCooking.FreeSlots(cooker) : 0);
					room += free;
					if (free > 0 && roomy == null)
					{
						roomy = cooker;
					}
				}
				ItemDrop.ItemData raw = ((roomy != null) ? life.CarriedRaw(roomy) : null);
				// Food over a fire that has gone out - burned down, or put out by the rain - would never cook, so it isn't
				// waited on, and is left for when the fire is lit again (see FindTendStation)
				CookingStation cooking = stations.Find((CookingStation cooker) => cooker.HaveUncookedItem() && VillageCooking.IsLit(cooker));
				// A meal made ahead of cooking holds off the next trip for raw food until it's made. Food on the stations,
				// like a player's, still comes first
				if (mealAhead && WorksOnSideMeal(done != null, raw != null, cooking != null, sideMeal != null, false))
				{
					roundPart = CookRoundPart.MealAhead;
					WorkOnMealAhead(dt);
					return(false);
				}
				// From dusk on it only finishes what's on the stations, rather than fetching more to cook into the night,
				// unless it's working late
				if (FetchesRaw(done != null, raw != null, cooking != null, roomy != null, chestTried, life.KitchenDayOver()))
				{
					if (life.village != null && life.village.IsCity())
					{
						// Between rounds, a city's cook first puts what it carries in the chests by its stations, so the
						// deliveries and the room its foods' chests have count it
						stowsMidRound = false;
						if (StartStow())
						{
							roundPart = CookRoundPart.Stow;
							PauseSideMeal("putting food away");
							return(false);
						}
						// Then the look for work, brought forward to the next update, may hand it a delivery, a fetch from the
						// farm or an oven to fuel that has come due, which ends this job
						if (CookBreaksRound(takenOff, mealsAhead, sideMeal != null, breakAsked))
						{
							roundPart = CookRoundPart.Break;
							breakAsked = true;
							BetweenRounds = true;
							life.nextWorkCheck = 0f;
							return(false);
						}
					}
					if (TakeBackStations())
					{
						return(false);
					}
					EndRound();
					roundPart = CookRoundPart.Fetch;
					chestTried = true;
					fetchMiss = null;
					List<Container> chests = life.UsableChests();
					chest = life.Nearest(life.RawChests(roomy, chests));
					if (chest == null)
					{
						// With no chest holding any, another viking of the village who carries some may hand it over
						giving = life.RawHandOver(roomy, chests, room);
						if (giving != null)
						{
							PauseSideMeal("fetching raw food");
							return(false);
						}
						fetchMiss = "no chest held raw food it cooks";
						LogNoRawChest(roomy, chests);
					}
					else if (StartMealAhead(roomy, chest, chests))
					{
						roundPart = CookRoundPart.MealAhead;
						chest = null;
						chestTried = false;
						return(false);
					}
					else
					{
						PauseSideMeal("fetching raw food");
						fetchFor = roomy;
						actAt = -1f;
						tripFrom = Time.time;
						tripChest = Utils.DistanceXZ(chest.transform.position, roomy.transform.position);
						tripFarthest = 0f;
						tripTurned = -1f;
						return(false);
					}
				}
				// While its food cooks, a city's cook makes a meal rather than stand by its stations, and finishes one under
				// way before the job ends
				if (WorksOnSideMeal(done != null, raw != null, cooking != null, sideMeal != null, !takeOffOnly && life.MakesMealsWhileCooking()) && WorkOnSideMeal(dt))
				{
					roundPart = CookRoundPart.Meal;
					return(false);
				}
				if (done == null && raw == null && cooking == null)
				{
					ending = CookEnding(CutOff(), life.KitchenDayOver(), roomy != null, fetchMiss);
					return(true);
				}
				PauseSideMeal((done != null) ? "done food" : "raw food to put on");
				CookingStation target = done ?? ((raw != null) ? roomy : cooking);
				if (!InReach(target))
				{
					life.CookStand(target.m_nview, CookReach, reachedPast, out Vector3 spot, out float within);
					doing = "walking to a station, " + Utils.DistanceXZ(spot, life.transform.position).ToString("F1") + "m off";
					roundPart = CookRoundPart.Walk;
					bool there = life.Go(dt, spot, within, false);
					if (there && !life.moveFailed && life.StepOnTo(target.gameObject, spot))
					{
						return(false);
					}
					// A walk that ends by the station with something in the way still leaves it out of reach
					if (there && !life.moveFailed)
					{
						life.ai.StopMoving();
						life.moveFailed = true;
						TestLog.Count("Walks ended out of reach of what they use, by job", life.LogJobName());
					}
					if (life.moveFailed)
					{
						life.moveFailed = false;
						DropStation(target, spot);
						if (stations.Count == 0)
						{
							ending = NoStationReached;
							return(true);
						}
					}
					return(false);
				}
				life.ai.StopMoving();
				life.Face(target.transform.position);
				if (done == null && raw == null)
				{
					// What's on the stations is still cooking
					doing = "waiting for the food to cook";
					roundPart = CookRoundPart.Idle;
					return(false);
				}
				doing = ((done != null) ? "taking off done food" : "putting food on");
				roundPart = CookRoundPart.Load;
				if (actAt < 0f)
				{
					VikingPoses.Interact(life.humanoid);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				if (done != null)
				{
					TakeOff(done);
				}
				else
				{
					long start = PerfLog.Start();
					VillageCooking.Add(roomy, raw.m_dropPrefab.name);
					TestLog.Count("Put on to cook", TestLog.ItemName(raw));
					FoodLedger.Out(life.village, "put on to cook", raw, 1);
					life.UseCarried(raw, 1);
					life.RaiseSkill(StationSkill(roomy.m_skill), CookAddSkill);
					putOn++;
					Worked();
					PerfLog.End(PerfLog.LifeGroup, "cook: put food on", start);
				}
				return(false);
			}

			/// <summary>
			/// Takes what's done off a station and carries it (see TakeCooked), counting the pieces and writing what burnt
			/// to the log
			/// </summary>
			/// <param name="done">The station, with done food on it</param>
			private void TakeOff(CookingStation done)
			{
				long start = PerfLog.Start();
				int freeBefore = VillageCooking.FreeSlots(done);
				LogBurnt(done, life.TakeCooked(done));
				takenOff += VillageCooking.FreeSlots(done) - freeBefore;
				chestTried = false;
				stowLooked = false;
				breakAsked = false;
				mealAheadMissed = false;
				Worked();
				life.NoteWorkDone(EmoteSpeech.CookWork);
				PerfLog.End(PerfLog.LifeGroup, "cook: take food off", start);
			}

			/// <summary>
			/// Starts a city's cook with empty stations on a meal ahead of fetching more raw food, while the city is short of
			/// the meal next to what it would cook (see MealAheadOfCooking) - going on with the one it has under way, or
			/// looking for one it can make from the chests by its stations, or in a harbor, whose Chef's meals take what the
			/// Storage Hall and Bakery keep, from any of the village's. With none it can make, it cooks instead until it has
			/// next taken food off
			/// </summary>
			/// <param name="station">The station it would fetch raw food for</param>
			/// <param name="rawChest">The chest it would fetch raw food from</param>
			/// <param name="chests">The village's chests the viking may use</param>
			/// <returns>True when it has a meal to make first</returns>
			private bool StartMealAhead(CookingStation station, Container rawChest, List<Container> chests)
			{
				if (mealAheadMissed || takeOffOnly || !life.MakesMealsWhileCooking())
				{
					return(false);
				}
				bool ahead = life.MealAheadOfCooking(station, rawChest, chests, catchingUp, out string days);
				if (!ahead)
				{
					if (catchingUp)
					{
						EndCatchUp("cooks again - " + (days ?? "the city's food isn't counted"));
					}
					return(false);
				}
				if (sideMeal == null)
				{
					// With its stations empty, there's no food to stay near
					sideMeal = life.FindMealWork((CityKind.BaseOf(life.village) != CityKind.Plains) ? null : life.CookChestsNear(stations[0].transform.position));
					if (sideMeal == null)
					{
						mealAheadMissed = true;
						TestLog.Count("Meals ahead of cooking, by how they went", "none it could make");
						EndCatchUp("cooks though a meal is short, with none it can make" + ((TestLog.On && life.lastMealMiss != null) ? " (" + life.lastMealMiss + ")" : "") + " - " + days);
						return(false);
					}
					sideMeal.Begin();
				}
				sideMeal.AheadOfCooking = true;
				if (!catchingUp && (TestLog.On || Player.m_debugMode))
				{
					Plugin.Log.LogInfo("Meal ahead: " + TestLog.Name(life.humanoid) + " (" + sideMeal.Describe() + ") makes meals ahead of cooking - " + days);
				}
				mealAhead = true;
				catchingUp = true;
				return(true);
			}

			/// <summary>
			/// Works on the meal a city's cook makes ahead of cooking (see StartMealAhead). Once it's made, the cook puts it
			/// away, lets the look for work in and compares the city's food again. When it couldn't be made, or its
			/// ingredients are in a chest another has open, the cook goes back to cooking
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			private void WorkOnMealAhead(float dt)
			{
				MealJob meal = sideMeal;
				bool underWay = WorkOnSideMeal(dt);
				if (underWay && !meal.WaitsForChest)
				{
					return;
				}
				mealAhead = false;
				if (!underWay && meal.MadeAny)
				{
					mealsAhead++;
					stowLooked = false;
					breakAsked = false;
					Worked();
					TestLog.Count("Meals ahead of cooking, by how they went", "made");
					return;
				}
				mealAheadMissed = true;
				string why = (underWay ? "its ingredients in a chest another has open" : "it couldn't be made");
				TestLog.Count("Meals ahead of cooking, by how they went", why);
				EndCatchUp("cooks though a meal is short - " + why);
			}

			/// <summary>
			/// Has a city's cook go back to cooking after meals made ahead of it (see StartMealAhead), writing why in a test
			/// run or debug mode, with how many it has made in this job
			/// </summary>
			/// <param name="why">What it does and why, like "cooks again - the city has ..."</param>
			private void EndCatchUp(string why)
			{
				catchingUp = false;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Meal ahead: " + TestLog.Name(life.humanoid) + " " + why + ", " + mealsAhead + ((mealsAhead == 1) ? " batch" : " batches") + " made ahead of cooking in this job");
				}
			}

			/// <summary>
			/// Works on the meal a city's cook makes while its food cooks, looking for one when it has none (see
			/// FindMealWork), at the station and from the chests by its stations, which keep it near them for when the food
			/// is done. In a long round it first puts away what it carries, so the look counts it (see StowMidRound)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True while a meal is under way or it sets off to put food away, false when it found no meal or the
			/// meal is done</returns>
			private bool WorkOnSideMeal(float dt)
			{
				if (sideMeal == null)
				{
					// The look for a meal goes through every recipe and chest, so it waits out the time between looks
					if (!stowsMidRound && Time.time < life.nextMealCheck)
					{
						return(false);
					}
					if (StowMidRound())
					{
						return(true);
					}
					sideMeal = life.FindMealWork(life.CookChestsNear(stations[0].transform.position));
					if (sideMeal == null)
					{
						return(false);
					}
					sideMeal.Begin();
				}
				sidePaused = false;
				if (sideMeal.Tick(dt))
				{
					sideMeal.End();
					sideMeal = null;
					// A meal that gave up its walk ends with the walk marked failed, which ending a job clears (see
					// StopJob) - cleared here too, so the cook's next walk, or the next meal's, isn't taken for failed
					life.moveFailed = false;
					return(false);
				}
				return(true);
			}

			/// <summary>
			/// Pauses the meal a city's cook makes while its food cooks, while it sees to its stations, counting why for
			/// the test log
			/// </summary>
			/// <param name="why">Why, like "done food"</param>
			private void PauseSideMeal(string why)
			{
				if (sideMeal == null || sidePaused)
				{
					return;
				}
				sidePaused = true;
				sideMeal.Pause();
				TestLog.Count("Meals paused while food cooked, by why", why);
			}

			/// <summary>
			/// Has a city's cook put away what it carries partway through a long round (see StowsMidRound), a stack at a
			/// time until the chests by its stations take no more of it, seeing to done food between stacks
			/// </summary>
			/// <returns>True when it sets off for a chest</returns>
			private bool StowMidRound()
			{
				if (life.village == null || !life.village.IsCity())
				{
					return(false);
				}
				if (!stowsMidRound)
				{
					int slots = 0;
					foreach (CookingStation cooker in stations)
					{
						slots += cooker.m_slots.Length;
					}
					int loaded = putOn - roundPutOn;
					if (Time.time < nextStowMidRound || loaded <= slots || !StowsMidRound(loaded, slots, Stowable()))
					{
						return(false);
					}
					stowsMidRound = true;
					stowLooked = false;
				}
				if (StartStow())
				{
					return(true);
				}
				TestLog.Count("Food put away partway through a cook's round, by how it went", "put away what the chests took");
				// Between rounds it looks afresh, for the raw food left out here too
				stowsMidRound = false;
				stowLooked = false;
				return(false);
			}

			/// <summary>
			/// Finds the chest by its stations a city's cook puts something it carries in - none for what isn't loot, and
			/// partway through a round none for raw food, which goes on its stations next
			/// </summary>
			/// <param name="item">The item it carries</param>
			/// <param name="midRound">Whether it's partway through a round</param>
			/// <returns>The chest, or null when none by its stations takes any of it</returns>
			private Container StowChestFor(ItemDrop.ItemData item, bool midRound)
			{
				if (!IsCarriedFor(item, CarryLoot) || (midRound && TakesElsewhere(item)))
				{
					return(null);
				}
				Container to = life.FindChestFor(item);
				return((to != null && Vector3.Distance(to.transform.position, stations[0].transform.position) <= CookChestReach) ? to : null);
			}

			/// <summary>
			/// Counts the pieces a city's cook carries that the chests by its stations have room for, leaving out raw food
			/// </summary>
			/// <returns>How many</returns>
			private int Stowable()
			{
				List<Container> chests = life.UsableChests();
				Dictionary<string, int> carried = new Dictionary<string, int>();
				Dictionary<string, int> room = new Dictionary<string, int>();
				foreach (ItemDrop.ItemData item in life.humanoid.GetInventory().GetAllItems())
				{
					string name = PrefabNames.Of(item);
					if (name == null)
					{
						continue;
					}
					if (!room.ContainsKey(name))
					{
						Container to = StowChestFor(item, true);
						if (to == null)
						{
							continue;
						}
						room[name] = ChestRoom(to, item, chests);
					}
					if (IsCarriedFor(item, CarryLoot))
					{
						CityLedger.Add(carried, name, item.m_stack);
					}
				}
				int total = 0;
				foreach (KeyValuePair<string, int> entry in carried)
				{
					total += Mathf.Min(entry.Value, room[entry.Key]);
				}
				return(total);
			}

			/// <summary>
			/// Looks for something a city's cook carries as loot that a chest by its stations takes - the cooked food it took
			/// off, the meals it made, coal - and sets off to put it there, once until it next takes food off or puts
			/// something away. Partway through a round it keeps the raw food for its stations (see StowMidRound)
			/// </summary>
			/// <returns>True when it sets off</returns>
			private bool StartStow()
			{
				if (stowLooked)
				{
					return(false);
				}
				stowLooked = true;
				foreach (ItemDrop.ItemData item in life.humanoid.GetInventory().GetAllItems())
				{
					Container to = StowChestFor(item, stowsMidRound);
					if (to != null)
					{
						stowChest = to;
						stowItem = item;
						stowFrom = Time.time;
						actAt = -1f;
						return(true);
					}
				}
				return(false);
			}

			/// <summary>
			/// Walks to the chest it puts what it carries in (see StartStow), opens it and puts it in, then looks again for
			/// more to put away - leaving a chest it can't get to alone, and partway through a round leaving a long trip for
			/// the done food on its stations (see LeavesStow)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>False, so the job goes on</returns>
			private bool Stow(float dt)
			{
				if (LeavesStow(stowsMidRound, stations.Exists((CookingStation cooker) => cooker.HaveDoneItem()), Time.time - stowFrom))
				{
					stowChest = null;
					stowsMidRound = false;
					stowLooked = false;
					actAt = -1f;
					nextStowMidRound = Time.time + MealCheckInterval;
					TestLog.Count("Food put away partway through a cook's round, by how it went", "left a long trip for done food");
					return(false);
				}
				if (!life.Usable(stowChest) || !life.humanoid.GetInventory().ContainsItem(stowItem))
				{
					stowChest = null;
					return(false);
				}
				doing = "putting food away";
				if (!life.AtChest(stowChest))
				{
					life.GoToChest(dt, stowChest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(stowChest.m_nview);
						stowChest = null;
					}
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(stowChest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(stowChest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				if (life.PutLoot(stowChest, stowItem))
				{
					stowLooked = false;
				}
				stowChest = null;
				return(false);
			}

			/// <summary>
			/// Checks whether loot it carries is raw food, which goes on its stations
			/// </summary>
			/// <param name="item">The loot</param>
			/// <returns>True when it is</returns>
			public override bool TakesElsewhere(ItemDrop.ItemData item)
			{
				return(VillageCooking.IsRaw(item));
			}

			/// <summary>
			/// Describes the job for the debug hover text - fetching raw food from a chest, putting food away, the meal it
			/// makes while its food cooks, or what it's doing at its stations - with how many stations it has and how
			/// many pieces it has put on and taken off
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				string counts = ", " + putOn + " put on, " + takenOff + " taken off";
				if (chest != null)
				{
					return("Cook, fetching raw food from a chest " + Utils.DistanceXZ(chest.transform.position, life.transform.position).ToString("F1") + "m off" + counts);
				}
				string at = ", at " + stations.Count + ((stations.Count == 1) ? " station" : " stations");
				if (sideMeal != null && !sidePaused)
				{
					return("Cook, " + (mealAhead ? "ahead of more raw food" : "while the food cooks") + " - " + sideMeal.Describe() + at + counts);
				}
				return("Cook, " + doing + at + counts);
			}

			/// <summary>
			/// Lists the city's Make orders for what's on its stations, cooking or done, and for the meal it makes while its
			/// food cooks
			/// </summary>
			/// <param name="orders">The orders, added to</param>
			public override void AddOrders(List<CityWorkOrders.Order> orders)
			{
				if (sideMeal != null && !sidePaused)
				{
					sideMeal.AddOrders(orders);
				}
				foreach (CookingStation station in stations)
				{
					foreach (string food in VillageCooking.FoodOn(station))
					{
						orders.Add(new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Make, Item = food });
					}
				}
			}

			/// <summary>
			/// Checks whether the viking reaches a station to cook at it from where it stands, the way a player does (see
			/// Reaches) - looking past its other stations and those it leaves alone, since two stations side by side on a
			/// hearth share one spot to cook from, where the nearer stands between it and the farther
			/// </summary>
			/// <param name="cooker">The station</param>
			/// <returns>True when it does</returns>
			private bool InReach(CookingStation cooker)
			{
				return(life.Reaches(cooker.gameObject, reachedPast));
			}

			/// <summary>
			/// Keeps done food on the viking's stations from burning while a player holds it - with its inventory open, or
			/// naming it - taking it off a station within its reach where it stands
			/// </summary>
			/// <returns>True when done food is on a station out of its reach, so it leaves the player to take it off</returns>
			public bool TendWhileHeld()
			{
				CookingStation done = stations.Find((CookingStation cooker) => cooker != null && cooker.m_nview != null && cooker.m_nview.IsValid() && cooker.HaveDoneItem());
				if (done == null)
				{
					return(false);
				}
				if (!InReach(done))
				{
					return(true);
				}
				if (Time.time >= nextHeldTake)
				{
					nextHeldTake = Time.time + ReachTime;
					VikingPoses.Interact(life.humanoid);
					TakeOff(done);
				}
				return(false);
			}

			/// <summary>
			/// Counts the viking giving up on getting to where it cooks at a station, by whether it got within GiveUpNear of
			/// the spot, and in a test run or debug mode writes it - where the spot is and how far off the viking stopped,
			/// the navmesh point nearest the spot and how far that is from it, and what stands within GiveUpBeside of the
			/// spot, each with how far its bounds are from it, and how far its eyes were from the station and what its reach
			/// ray met first (see DescribeReach)
			/// </summary>
			/// <param name="target">The station</param>
			/// <param name="spot">Where it cooks at the station from (see CookStand)</param>
			private void LogGiveUp(CookingStation target, Vector3 spot)
			{
				float off = Utils.DistanceXZ(spot, life.transform.position);
				TestLog.Count("Cook spots given up on, by how near the cook got", ((off <= GiveUpNear) ? "within " + GiveUpNear.ToString("F0") + "m" : "farther"));
				if (!TestLog.On && !Player.m_debugMode)
				{
					return;
				}
				string mesh = "no navmesh within " + GiveUpMeshRange.ToString("F0") + "m of it";
				if (NavmeshPoints.FindValidPoint(out Vector3 point, spot, GiveUpMeshRange, Pathfinding.AgentType.Humanoid))
				{
					mesh = "the navmesh nearest it at " + Coords.Of(point, "F1") + ", " + Utils.DistanceXZ(point, spot).ToString("F2") + "m from it";
				}
				Vector3 center = spot + (life.humanoid.GetCenterPoint() - life.transform.position);
				if (besideMask == 0)
				{
					besideMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "blocker", "vehicle", "character", "character_net");
				}
				List<string> beside = new List<string>();
				foreach (Collider collider in Physics.OverlapSphere(center, GiveUpBeside, besideMask, QueryTriggerInteraction.Ignore))
				{
					ZNetView view = collider.GetComponentInParent<ZNetView>();
					if (view != null && view == life.nview)
					{
						continue;
					}
					string name = ((view != null) ? Utils.GetPrefabName(view.gameObject) : collider.gameObject.name) + " (" + collider.gameObject.name + ")";
					beside.Add(name + " " + Utils.DistanceXZ(collider.bounds.ClosestPoint(center), center).ToString("F2") + "m");
				}
				string around = ((beside.Count > 0) ? "beside it " + string.Join(", ", beside) : "nothing within " + GiveUpBeside.ToString("F1") + "m of it");
				Plugin.Log.LogInfo("Cook: " + TestLog.Name(life.humanoid, "F1") + " (" + Describe() + ") leaves " + Utils.GetPrefabName(target.gameObject) + " at " + Coords.Of(target.transform.position, "F1") + " alone for " + AvoidTime.ToString("F0") + "s - its walk there ended out of its reach, stopping " + off.ToString("F2") + "m from where it cooks from at " + Coords.Of(spot, "F1") + ", " + mesh + ", " + around + "; " + life.DescribeReach());
			}

			/// <summary>
			/// Writes the burnt food it took off a station with its last trip to a chest (see DescribeCookTrip), and the meal
			/// it had under way while the food cooked
			/// </summary>
			/// <param name="cooker">The station</param>
			/// <param name="burnt">How many burnt pieces came off</param>
			private void LogBurnt(CookingStation cooker, int burnt)
			{
				if (burnt <= 0)
				{
					return;
				}
				float sinceLeft = ((tripFrom >= 0f) ? Time.time - tripFrom : -1f);
				float turnedAfter = ((tripFrom >= 0f && tripTurned >= 0f) ? tripTurned - tripFrom : -1f);
				string meal = ((sideMeal != null) ? ", with " + sideMeal.Describe() + " under way while the food cooked" : "");
				life.LogBurnt(cooker, burnt, tripFrom >= 0f, DescribeCookTrip(Time.time - StartedAt, sinceLeft, tripChest, tripFarthest, turnedAfter) + meal);
			}

			/// <summary>
			/// Lets go of the chest it was fetching from, noting when it turned back for the log (see DescribeCookTrip)
			/// </summary>
			private void EndTrip()
			{
				chest = null;
				tripTurned = Time.time;
			}

			/// <summary>
			/// Walks to the chest, opens it and takes as much raw food as its stations have room for - leaving a chest it
			/// can't get to alone, and going back for done food on its stations, like food a player put on, before it burns
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>False, so the job goes on</returns>
			private bool Fetch(float dt)
			{
				if (fetchFor != null)
				{
					tripFarthest = Mathf.Max(tripFarthest, Utils.DistanceXZ(life.transform.position, fetchFor.transform.position));
				}
				if (!life.Usable(chest))
				{
					fetchMiss = "the chest it went to became unusable";
					EndTrip();
					return(false);
				}
				if (stations.Exists((CookingStation cooker) => cooker.HaveDoneItem()))
				{
					EndTrip();
					actAt = -1f;
					chestTried = false;
					return(false);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						fetchMiss = "couldn't get to the chest";
						EndTrip();
					}
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				int room = 0;
				foreach (CookingStation cooker in stations)
				{
					room += ((cooker != null && VillageCooking.IsLit(cooker)) ? VillageCooking.FreeSlots(cooker) : 0);
				}
				if (fetchFor != null && life.TakeRaw(chest, fetchFor, room) <= 0)
				{
					fetchMiss = "took no raw food from the chest it went to";
				}
				EndTrip();
				return(false);
			}

			/// <summary>
			/// Writes a city's cook finding no chest to fetch raw food from for a station, in a test run or debug mode - for
			/// each raw food the station cooks that the village's chests hold, how many they hold, how many of those are in
			/// chests it may use and no viking failed to reach lately (see ChestOutOfReach), how many the chests hold back
			/// for meals (see MealHeld) and how much room the chest the cooked food is delivered from has (see SourceRoom)
			/// </summary>
			/// <param name="station">The station it would fetch for</param>
			/// <param name="chests">The village's chests it may use</param>
			private void LogNoRawChest(CookingStation station, List<Container> chests)
			{
				if (station == null || life.village == null || !life.village.IsCity() || (!TestLog.On && !Player.m_debugMode))
				{
					return;
				}
				List<Container> all = VillageChests(life.village);
				List<Container> reachable = chests.FindAll((Container candidate) => !ChestOutOfReach(candidate));
				List<string> foods = new List<string>();
				foreach (CookingStation.ItemConversion conversion in station.m_conversion)
				{
					if (conversion.m_from == null || conversion.m_to == null)
					{
						continue;
					}
					string name = conversion.m_from.gameObject.name;
					int held = Stored(name, all);
					if (held <= 0)
					{
						continue;
					}
					string made = conversion.m_to.gameObject.name;
					int room = SourceRoom(made, chests);
					string roomText = ((room == int.MaxValue) ? "has no chest of its own loaded" : "has room for " + room + " in its chest");
					foods.Add(name + " " + held + ", " + Stored(name, reachable) + " of them in chests it may use and reach, " + life.MealHeld(name) + " held back for meals" + life.MealsHeldFor(name) + ", " + made + " " + roomText);
				}
				string what = ((foods.Count > 0) ? string.Join("; ", foods) : "the village's chests hold no raw food it cooks");
				Plugin.Log.LogInfo("Cook: " + TestLog.Name(life.humanoid) + " (" + Describe() + ") finds no chest to fetch raw food from for " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " - " + what);
			}

			/// <summary>
			/// Ends a city cook's round on its stations as it sets off for more raw food or the job ends - once it has put
			/// food on or taken some off since the round began, so the time of a trip that brought nothing goes on into the
			/// next round. In a test run or debug mode it writes the round (see DescribeCookRound) and counts its seconds by
			/// part
			/// </summary>
			private void EndRound()
			{
				if (putOn == roundPutOn && takenOff == roundTakenOff)
				{
					return;
				}
				if (!takeOffOnly && life.village != null && life.village.IsCity() && (TestLog.On || Player.m_debugMode))
				{
					string who = CityProfessions.Name(CityProfessions.Of(life.nview.GetZDO()));
					for (int i = 0; i < roundSeconds.Length; i++)
					{
						TestLog.Count("Cook round seconds, by profession and part", who + ": " + CookRoundPartNames[i], roundSeconds[i]);
					}
					TestLog.Count("Cook rounds, by profession", who);
					CookingStation first = stations.Find((CookingStation cooker) => cooker != null);
					string at = ((first != null) ? " at " + stations.Count + ((stations.Count == 1) ? " station" : " stations") + ", " + stations.FindAll(VillageCooking.IsLit).Count + " lit, by " + Coords.Of(first.transform.position) : "");
					Plugin.Log.LogInfo("Cook: " + TestLog.Name(life.humanoid) + " (" + who + ") ends a round" + at + " - " + DescribeCookRound(roundSeconds, putOn - roundPutOn, takenOff - roundTakenOff));
				}
				System.Array.Clear(roundSeconds, 0, roundSeconds.Length);
				roundPutOn = putOn;
				roundTakenOff = takenOff;
			}

			/// <summary>
			/// Lets go of its stations, ends the meal it was making while its food cooked, and counts for the test log how
			/// the job ended
			/// </summary>
			public override void End()
			{
				EndRound();
				if (TestLog.On)
				{
					string who = ((life.village != null && life.village.IsCity()) ? CityProfessions.Name(CityProfessions.Of(life.nview.GetZDO())) + ": " : "");
					string how = ending ?? ("stopped for " + (life.stoppingFor ?? "other work"));
					TestLog.Count("Cook jobs, by how they ended", who + (takeOffOnly ? "taking food off only, " : "") + how);
				}
				if (sideMeal != null)
				{
					sideMeal.End();
					sideMeal = null;
				}
				if (giving != null)
				{
					giving.End();
				}
				foreach (CookingStation cooker in stations)
				{
					if (cooker != null)
					{
						life.ReleaseObject(cooker.m_nview);
					}
				}
			}
		}
	}
}
