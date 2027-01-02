using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city viking's day, kept to its profession's schedule (see CitySchedule) - going to bed and getting up when the
	/// schedule says rather than at nightfall and dawn, gathering inside a tavern for the evening at the tavern - or in
	/// its home while it can't get into any - and kissing its spouse when they're together as it goes to bed and as it
	/// leaves for work. The rest of its day it does what a village's viking does, for now
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The taverns the viking couldn't get into, by their middles, and until when it passes each over, in Time.time
		/// seconds, and how long it does for
		/// </summary>
		private readonly List<KeyValuePair<Vector3, float>> tavernsPassedOver = new List<KeyValuePair<Vector3, float>>();
		private const float TavernRetryTime = 120f;

		/// <summary>
		/// Lists the taverns a city viking can gather in for its schedule's evening at the tavern, the one it would rather
		/// be in first - the one its spouse is gathering in, the one it lives in, or else the one the fewest of the
		/// city's loaded vikings are gathering in, the nearest of those. A merchant's party goes by the tavern nearest the
		/// city's middle, the one it sleeps in (see GuestTavern). Leaves out one in ruins and one it couldn't get into
		/// lately (see PassOverTavern)
		/// </summary>
		/// <param name="keepsTo">Whether it keeps to the first even with no chair free there, to be with its spouse or the
		/// other of its merchant's party</param>
		/// <returns>The taverns, none when it can't gather in any</returns>
		private List<VillagePaths.House> EveningTaverns(out bool keepsTo)
		{
			tavernsPassedOver.RemoveAll((KeyValuePair<Vector3, float> passed) => Time.time >= passed.Value);
			List<VillagePaths.House> standing = VillageRecords.StandingCore(village);
			List<VillagePaths.House> taverns = new List<VillagePaths.House>();
			foreach (CityHomes.Place place in CityHomes.Places(village))
			{
				if (CityDesigns.Is(place.Design, CityDesigns.TavernName) && standing.Exists((VillagePaths.House other) => SameHouse(other, place.House.Center)) && !tavernsPassedOver.Exists((KeyValuePair<Vector3, float> passed) => SameHouse(place.House, passed.Key)))
				{
					taverns.Add(place.House);
				}
			}
			bool party = InMerchantParty();
			Vector3 from = (party ? village.Zdo.GetPosition() : transform.position);
			Vector3 home = nview.GetZDO().GetVec3(Village.HomeKey, Vector3.zero);
			GameObject found = (party ? null : CityMarriage.LoadedSpouseObject(nview.GetZDO()));
			VillageLife spouse = ((found != null) ? found.GetComponent<VillageLife>() : null);
			GatherJob together = ((spouse != null) ? spouse.job as GatherJob : null);
			int spouses = -1;
			int own = -1;
			int[] gathered = new int[taverns.Count];
			float[] distances = new float[taverns.Count];
			for (int i = 0; i < taverns.Count; i++)
			{
				if (together != null && together.InTavern(taverns[i]))
				{
					spouses = i;
				}
				if (!party && home != Vector3.zero && SameHouse(taverns[i], home))
				{
					own = i;
				}
				gathered[i] = (party ? 0 : TavernGatherers(taverns[i]));
				distances[i] = Utils.DistanceXZ(from, taverns[i].Center);
			}
			keepsTo = (party || spouses >= 0);
			return(TavernOrder(((spouses >= 0) ? spouses : own), gathered, distances).ConvertAll((int i) => taverns[i]));
		}

		/// <summary>
		/// Puts a city's taverns in the order a viking would rather gather in them - one it has a reason to be in first,
		/// then the one with the fewest gathered, the nearest of those with as many
		/// </summary>
		/// <param name="first">The one it has a reason to be in, or -1 for none</param>
		/// <param name="gathered">How many are gathered in each</param>
		/// <param name="distances">How far each is, in meters</param>
		/// <returns>The taverns' places in the lists, in order</returns>
		internal static List<int> TavernOrder(int first, int[] gathered, float[] distances)
		{
			List<int> order = new List<int>();
			for (int i = 0; i < gathered.Length; i++)
			{
				order.Add(i);
			}
			order.Sort((int a, int b) =>
			{
				if (a == first || b == first)
				{
					return((b == first).CompareTo(a == first));
				}
				return((gathered[a] != gathered[b]) ? gathered[a].CompareTo(gathered[b]) : distances[a].CompareTo(distances[b]));
			});
			return(order);
		}

		/// <summary>
		/// Checks whether a house is the one with its middle at a point
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="center">The point</param>
		/// <returns>True when it is</returns>
		private static bool SameHouse(VillagePaths.House house, Vector3 center)
		{
			return(Utils.DistanceXZ(house.Center, center) <= CityHomes.Match);
		}

		/// <summary>
		/// Notes that the viking couldn't get into a tavern, so it gathers elsewhere for TavernRetryTime
		/// </summary>
		/// <param name="tavern">The tavern</param>
		private void PassOverTavern(VillagePaths.House tavern)
		{
			tavernsPassedOver.Add(new KeyValuePair<Vector3, float>(tavern.Center, Time.time + TavernRetryTime));
			TestLog.Count("City", "Taverns a viking couldn't get into for the evening");
			Plugin.Log.LogInfo("City: " + LogName() + " couldn't get into the tavern at " + Coords.Of(tavern.Center) + " for the evening from " + Coords.Of(transform.position) + ", so they gather elsewhere");
		}

		/// <summary>
		/// Finds the house a city viking spends its evening in when it can't gather in any tavern - its home, or for one
		/// who lives in a tavern and a guest, the nearest standing house of the city that's neither a tavern nor the Player
		/// House
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>False when none stands</returns>
		private bool EveningHouse(out VillagePaths.House house)
		{
			house = default(VillagePaths.House);
			bool hasHome = (!IsTraveler() && Home(out house));
			Vector3 home = house.Center;
			List<VillagePaths.House> standing = VillageRecords.StandingCore(village);
			float nearest = float.MaxValue;
			bool found = false;
			foreach (CityHomes.Place place in CityHomes.Places(village))
			{
				if (CityDesigns.Is(place.Design, CityDesigns.TavernName) || CityDesigns.Is(place.Design, CityHomes.PlayerHouseName) || !standing.Exists((VillagePaths.House other) => SameHouse(other, place.House.Center)))
				{
					continue;
				}
				float distance = ((hasHome && SameHouse(place.House, home)) ? -1f : Utils.DistanceXZ(place.House.Center, transform.position));
				if (distance < nearest)
				{
					house = place.House;
					nearest = distance;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Finds the tavern a city's guest spends the night in - the nearest, or for a merchant's party, which keeps
		/// together, the plaza's - the nearest the city's middle
		/// </summary>
		/// <param name="tavern">The tavern</param>
		/// <returns>False for a viking that isn't a guest of a city, or a city with no tavern</returns>
		private bool GuestTavern(out VillagePaths.House tavern)
		{
			tavern = default(VillagePaths.House);
			if (!CityGuest())
			{
				return(false);
			}
			Vector3 from = (InMerchantParty() ? village.Zdo.GetPosition() : transform.position);
			float nearest = float.MaxValue;
			bool found = false;
			foreach (CityHomes.Place place in CityHomes.Places(village))
			{
				float distance = Utils.DistanceXZ(from, place.House.Center);
				if (CityDesigns.Is(place.Design, CityDesigns.TavernName) && distance < nearest)
				{
					tavern = place.House;
					nearest = distance;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Checks whether the viking is a city's guest - a traveler visiting a city
		/// </summary>
		/// <returns>True when it is</returns>
		private bool CityGuest()
		{
			return(village != null && village.IsCity() && IsTraveler());
		}

		/// <summary>
		/// Checks whether the viking's village is a city
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool OfCity()
		{
			return(village != null && village.IsCity());
		}

		/// <summary>
		/// Checks whether it's a city viking's evening at the tavern, by its schedule
		/// </summary>
		/// <returns>True when it is</returns>
		private bool TavernEvening()
		{
			return(CityActivity() == CitySchedule.Activity.Tavern);
		}

		/// <summary>
		/// Checks whether a city viking gathering outside the taverns would rather be in one - it's its evening at the
		/// tavern, and there's one it can gather in
		/// </summary>
		/// <returns>True when it would</returns>
		private bool TavernTime()
		{
			return(TavernEvening() && EveningTaverns(out bool _).Count > 0);
		}

		/// <summary>
		/// Counts the other loaded vikings of the village gathered or gathering in a tavern
		/// </summary>
		/// <param name="tavern">The tavern</param>
		/// <returns>How many</returns>
		private int TavernGatherers(VillagePaths.House tavern)
		{
			int count = 0;
			foreach (VillageLife other in All)
			{
				if (other != this && other != null && other.village == village && other.job is GatherJob gather && gather.InTavern(tavern))
				{
					count++;
				}
			}
			return(count);
		}
		/// <summary>
		/// What the viking's schedule had it doing when last looked at, for the log
		/// </summary>
		private CitySchedule.Activity? lastCityActivity;

		/// <summary>
		/// Whether the viking has done its wake-up jobs since its wake-up began, and whether its wake-up ended with them
		/// still to do - cut short by a fight or an alarm - so it does them before anything else (see FindWakeUpWork)
		/// </summary>
		private bool wakeUpDone;
		private bool wakeUpOwed;

		/// <summary>
		/// Whether a Watch viking that owed its wake-up jobs as its watch began still owes filling its quiver and
		/// restocking, which wait until its watch is over (see FindOwedWakeUpWork)
		/// </summary>
		private bool wakeUpAfterWatch;

		/// <summary>
		/// Works out what the viking's schedule has it doing now, when it's one of a city's with a profession - at work
		/// while it's working late (see LateActivity) - or a traveler visiting a city, which keeps a guest's day (see
		/// CitySchedule.GuestAt) - and on its city's Harvest Festival or wedding day what the celebration has it doing
		/// (see FestivalActivity), writing a change to the log
		/// </summary>
		/// <returns>What it's doing, or null for a viking not on a city's schedule</returns>
		private CitySchedule.Activity? CityActivity()
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid() || EnvMan.instance == null)
			{
				return(null);
			}
			CitySchedule.Activity activity;
			if (IsTraveler())
			{
				activity = CitySchedule.GuestAt(EnvMan.instance.GetDayFraction() * 24f, !InMerchantParty());
			}
			else if (CitySchedule.Now(nview.GetZDO(), out activity))
			{
				activity = LateActivity(activity);
			}
			else
			{
				return(null);
			}
			activity = FestivalActivity(activity);
			if (activity == CitySchedule.Activity.Sleep && IsTraveler() && IsDvergr() && !CityKind.Of(village).HasDvergr)
			{
				// Only a harbor's tavern has Dvergr's beds, so elsewhere a Dvergr sits the night out in one's chair
				activity = CitySchedule.Activity.Tavern;
			}
			if (lastCityActivity != activity)
			{
				if (lastCityActivity.HasValue)
				{
					CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
					Plugin.Log.LogInfo("City: " + LogName() + ", " + CityProfessions.Name(profession) + ", goes from " + lastCityActivity.Value + " to " + activity + " at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F2"));
					// Going to bed, a couple have a last chat and kiss when they're together, and leaving for work they kiss
					if (activity == CitySchedule.Activity.Sleep || (lastCityActivity.Value == CitySchedule.Activity.WakeUp && activity == CitySchedule.Activity.Work))
					{
						KissSpouse(activity == CitySchedule.Activity.Sleep);
					}
					if (lastCityActivity.Value == CitySchedule.Activity.WakeUp && !wakeUpDone && activity != CitySchedule.Activity.Sleep)
					{
						wakeUpOwed = true;
						Plugin.Log.LogInfo("City: " + LogName() + "'s wake-up was cut short, so it owes its wake-up jobs");
					}
				}
				// The farm tools kept through the workday go back as it ends, and as a viking that loaded with them is
				// first found off work
				if (activity != CitySchedule.Activity.Work && (!lastCityActivity.HasValue || lastCityActivity.Value == CitySchedule.Activity.Work))
				{
					PutAwayKeptFarmTools();
				}
				if (activity == CitySchedule.Activity.WakeUp)
				{
					wakeUpDone = false;
					wakeUpOwed = false;
					wakeUpAfterWatch = false;
				}
				else if (activity == CitySchedule.Activity.Sleep)
				{
					wakeUpOwed = false;
					wakeUpAfterWatch = false;
				}
				lastCityActivity = activity;
			}
			return(activity);
		}

		/// <summary>
		/// Works out what the viking does on its city's Harvest Festival or wedding day in place of what its schedule says
		/// (see CityFestival.ActivityAt and CityWedding.ActivityAt), the Jarl getting up ahead of a wedding's couple (see
		/// CityWedding.JarlMorning)
		/// </summary>
		/// <param name="scheduled">What its schedule has it doing</param>
		/// <returns>What it does</returns>
		private CitySchedule.Activity FestivalActivity(CitySchedule.Activity scheduled)
		{
			CityCelebration.Stage stage = CityCelebration.Of(village);
			if (!CityCelebration.Holiday(stage))
			{
				return(scheduled);
			}
			bool harvest = (stage == CityCelebration.Stage.Harvest);
			ZDO zdo = nview.GetZDO();
			float hour = EnvMan.instance.GetDayFraction() * 24f;
			CityProfessions.Profession profession = (IsTraveler() ? CityProfessions.Profession.None : CityProfessions.Of(zdo));
			// The Watch's roles are only looked up while some leave their posts, as it takes a look through the city's
			// vikings
			bool offPost = (harvest ? CityFestival.OffPost(hour) : CityWedding.OffPost(hour));
			bool leavesPost = (profession == CityProfessions.Profession.Watch && scheduled == CitySchedule.Activity.Work && offPost && CityWatch.RoleOf(village, zdo, out CityWatch.Role role) && CityFestival.LeavesPost(role));
			float gathers = (harvest ? CityFestival.PlazaHour : CityWedding.GatherHour);
			CitySchedule.Activity atGathering = (IsTraveler() ? CitySchedule.GuestAt(gathers, !InMerchantParty()) : CitySchedule.OnTime(profession, CityProfessions.ShiftOf(zdo), gathers));
			bool up = (atGathering != CitySchedule.Activity.Sleep);
			if (harvest)
			{
				return(CityFestival.ActivityAt(profession, scheduled, hour, leavesPost, up, FestivalFieldsLeft(profession, scheduled, hour) || FestivalHoneyLeft(profession, scheduled, hour)));
			}
			bool couple = CityCelebration.InCouple(village, zdo);
			if (profession == CityProfessions.Profession.Jarl && scheduled == CitySchedule.Activity.Sleep)
			{
				scheduled = CityWedding.JarlMorning(scheduled, hour, JarlWeddingWake());
			}
			return(CityWedding.ActivityAt(profession, scheduled, hour, leavesPost, up, couple));
		}

		/// <summary>
		/// Works out when the city's Jarl gets up on a wedding's day, ahead of the couple (see CityWedding.JarlWake)
		/// </summary>
		/// <returns>The hour, or -1 when neither it nor the couple get up that morning</returns>
		private float JarlWeddingWake()
		{
			CityCelebration.CoupleOf(village, out ZDO first, out ZDO second);
			float before = CityWedding.GatherHour;
			return(CityWedding.JarlWake(CitySchedule.WakeHourOf(nview.GetZDO(), before), CitySchedule.WakeHourOf(first, before), CitySchedule.WakeHourOf(second, before)));
		}

		/// <summary>
		/// Steps the viking in toward another until it's a distance from them or a time has passed - for a handshake,
		/// slowing as it nears so it doesn't carry on into them (see ClaspShape.StepPace)
		/// </summary>
		/// <param name="other">The one it steps toward</param>
		/// <param name="apart">How far from them it stops, in meters</param>
		/// <param name="until">When it stops anyway, in Time.time seconds</param>
		/// <param name="why">What it's stepping in for, for the debug hover</param>
		/// <param name="shake">True when it steps in to shake hands</param>
		/// <returns>True while it's stepping in</returns>
		private bool StepIn(Character other, float apart, float until, string why, bool shake = false)
		{
			Vector3 toward = other.transform.position - transform.position;
			toward.y = 0f;
			float pace = (shake ? ClaspShape.StepPace(toward.magnitude, apart) : ((toward.magnitude > apart) ? 1f : 0f));
			if (pace <= 0f || Time.time >= until)
			{
				return(false);
			}
			mover = why;
			walkedThisUpdate = true;
			ai.MoveTowards(toward, false);
			if (pace < 1f)
			{
				humanoid.SetMoveDir(humanoid.m_moveDir * pace);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether it's time for the viking to be asleep - when its city's schedule says, or else at night
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool SleepTime()
		{
			CitySchedule.Activity? city = CityActivity();
			return(city.HasValue ? (city.Value == CitySchedule.Activity.Sleep) : IsNight());
		}

		/// <summary>
		/// Checks whether a city viking's schedule has it free now, between its work and its evening at the tavern - when
		/// dusk and the dark don't send it to gather, since a city is lit through the night and gathers only in its
		/// taverns
		/// </summary>
		/// <returns>True when it does</returns>
		private bool CityFreeTime()
		{
			return(CityActivity() == CitySchedule.Activity.Free);
		}

		/// <summary>
		/// Checks whether a city viking's schedule has it asleep now while a village's viking would be up - asleep by
		/// day, like the Watch between shifts
		/// </summary>
		/// <returns>True when it does</returns>
		private bool CitySleepsByDay()
		{
			return(!IsNight() && CityActivity() == CitySchedule.Activity.Sleep);
		}

		/// <summary>
		/// Checks whether it's time for the viking to go to bed at night - by its city's schedule, or else at Bedtime
		/// </summary>
		/// <returns>True when it is</returns>
		private bool NightBedtime()
		{
			CitySchedule.Activity? city = CityActivity();
			return(city.HasValue ? (city.Value == CitySchedule.Activity.Sleep) : Bedtime());
		}

		/// <summary>
		/// Has a city's Watch viking on watch at a gate have that gate opened for a player who talks to it at night while
		/// it's closed (see CityGates)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>What it says, or null when it doesn't open it, always in a harbor, whose Gate has nothing to
		/// close</returns>
		private string CityGateAnswer(Player player)
		{
			if (village == null || !village.IsCity() || CityKind.IsHarbor(village) || CityActivity() != CitySchedule.Activity.Work || !CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role role) || role.Kind != CityWatch.Kind.Gate || !CityGates.ClosedNear(village, CityLateWork.GateOf(role.Index), transform.position))
			{
				return(null);
			}
			CityGates.Open(village, CityLateWork.GateOf(role.Index), player, CityBounds.Inside(village, player.transform.position));
			return(string.Format(LineMemory.ChooseFor(humanoid, CityGates.OpenAnswers), player.GetPlayerName()));
		}

		/// <summary>
		/// Whether the viking is carrying on its job right now, so its walks keep to the city's rules (see Go) - a fight,
		/// running from one or walking back home doesn't
		/// </summary>
		private bool tickingJob;

		/// <summary>
		/// How near a point along the roads the viking gets before walking on to the next, how far away a spot has to be
		/// for it to walk there by the roads, and how far a spot it walks to can move before it works out its way again,
		/// in meters
		/// </summary>
		private const float RoadWayReach = 1.5f;
		private const float RoadMin = 12f;
		private const float RouteKeep = 2f;

		/// <summary>
		/// The points along the roads the viking walks through to the spot it's walking to, none when it walks straight
		/// there, and the next of them it walks to
		/// </summary>
		private List<Vector3> roadRoute;
		private Vector3 roadTarget;
		private int roadStep;

		/// <summary>
		/// Where the viking stood when it last worked out its way along the roads, when, by Time.time, and how many
		/// stretches of that way it has given up on since, for the log (see DescribeRoad and DropRoute) - and when it next
		/// writes a stretch given up on to the log, so one viking writes at most one every RoadDropLogGap seconds
		/// </summary>
		private Vector3 roadPlannedFrom;
		private float roadPlannedAt = -1f;
		private int roadDrops;
		private float nextRoadDropLog;
		private const float RoadDropLogGap = 30f;

		/// <summary>
		/// Each city's road network, by its plan, worked out the first time one of its vikings walks along it
		/// </summary>
		private static readonly Dictionary<CityPlan, CityRoads> roadNetworks = new Dictionary<CityPlan, CityRoads>();

		/// <summary>
		/// Checks whether the viking is on the road to another village, where its city's rules don't hold
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Travelling()
		{
			return(road == Road.Travelling || road == Road.Waiting);
		}

		/// <summary>
		/// Checks whether a job takes a city viking wherever it goes, past where its profession keeps it - leaving on or
		/// coming home from a quest, coming to a player who waved it over, keeping guard or defending its city in a raid,
		/// which may take it out of the gates (see CityRaidJob), mourning the dead, picking up loot after a fight, like
		/// what an enemy it killed dropped, taking a farm tool out to a Farmhouse (see LootJob.DeliversFarmTool), going out
		/// with a Farmer working late (see EscortJob), bringing food to a player who respawned in the Player House (see
		/// RespawnAidJob), or going to the city's farm in the Meadows or home from it (see OutpostTripJob). Loot lying around is kept to where loot may take
		/// it (see LootRange)
		/// </summary>
		/// <param name="work">The job</param>
		/// <returns>True when it does</returns>
		private static bool CityFreeJob(Job work)
		{
			return(work is LeaveJob || work is PartyLeaveJob || work is PartyArriveJob || work is ComeJob || work is GuardJob || work is CityRaidJob || work is MournJob || work is PartnerMournJob || (work is LootJob looting && (looting.FightLoot() || looting.DeliversFarmTool())) || work is EscortJob || work is RespawnAidJob || work is OutpostTripJob);
		}

		/// <summary>
		/// Works out where loot lying around may take a city viking (see FindLoot) - for a PC viking wherever its jobs may
		/// take it, for an NPC Farmer, Baker or Maintenance Worker inside the walls and out on the farms, whose windmills
		/// and fields their work takes them to, and for any other NPC viking only inside the walls
		/// </summary>
		/// <param name="range">Where the viking's jobs may take it (see CityRangeNow)</param>
		/// <param name="npc">True for an NPC viking</param>
		/// <param name="profession">The profession it works as now (see RangeProfession)</param>
		/// <returns>The range</returns>
		internal static CityRange.Range LootRange(CityRange.Range range, bool npc, CityProfessions.Profession profession)
		{
			if (!npc)
			{
				return(range);
			}
			if (range == CityRange.Range.City || (profession != CityProfessions.Profession.Farmer && profession != CityProfessions.Profession.Baker && profession != CityProfessions.Profession.MaintenanceWorker))
			{
				return(CityRange.Range.City);
			}
			return(CityRange.Range.CityAndFarm);
		}

		/// <summary>
		/// The profession the city viking was last seen working at (see CityProfessions.Of), or null before it's looked at
		/// </summary>
		private CityProfessions.Profession? lastWorkProfession;

		/// <summary>
		/// Checks whether the profession a city viking works at has changed since it was last looked at - as it starts or
		/// stops standing in (see CityStandIns) or takes up a dead viking's place (see CitySuccession)
		/// </summary>
		/// <returns>True when it has, never the first time it's looked at</returns>
		private bool WorkProfessionChanged()
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid())
			{
				return(false);
			}
			CityProfessions.Profession now = CityProfessions.Of(nview.GetZDO());
			bool changed = (lastWorkProfession.HasValue && lastWorkProfession.Value != now);
			if (changed)
			{
				Plugin.Log.LogInfo("City: " + LogName() + " goes from working as " + CityProfessions.Name(lastWorkProfession.Value) + " to " + CityProfessions.Name(now));
			}
			lastWorkProfession = now;
			return(changed);
		}

		/// <summary>
		/// Checks whether the viking takes on a village chore - any outside a city, and in a city only its profession's,
		/// or the one it works at today (see DayProfession), in its work time (see CityChores) - and only the fields
		/// while it's working late (see CityLateWork.LateChore), none for a Farm Guard working late waiting for its Farmers
		/// to go back out (see GuardWaitsInside), and only the fields or the honey on the Harvest Festival's morning (see
		/// FestivalSkips) - timed for the test log's PerfLog, since it's asked of every chore as a viking looks for work
		/// </summary>
		/// <param name="chore">The chore</param>
		/// <returns>True when it does</returns>
		private bool CityLets(CityChores.Chore chore)
		{
			if (village == null || !village.IsCity())
			{
				return(true);
			}
			long start = PerfLog.Start();
			bool lets = CityLetsNow(chore);
			PerfLog.End(PerfLog.FindGroup, "whether the city lets it do a chore", start);
			return(lets);
		}

		/// <summary>
		/// Checks whether a city's viking takes on a chore now, for CityLets
		/// </summary>
		/// <param name="chore">The chore</param>
		/// <returns>True when it does</returns>
		private bool CityLetsNow(CityChores.Chore chore)
		{
			CitySchedule.Activity? activity = CityActivity();
			if (!activity.HasValue || (workingLate && (!CityLateWork.LateChore(CityProfessions.Of(nview.GetZDO()), chore) || GuardWaitsInside())) || FestivalSkips(chore))
			{
				return(false);
			}
			if (dayWorkTrial == CityProfessions.Profession.None && CityChores.TakesNow(CityProfessions.Of(nview.GetZDO()), activity.Value, chore))
			{
				return(true);
			}
			CityProfessions.Profession day = DayProfession();
			return(day != CityProfessions.Profession.None && CityChores.TakesNow(day, activity.Value, chore));
		}

		/// <summary>
		/// Checks whether the viking cooks a food at its stations - any outside a city, and in a city only its profession's
		/// foods (see CityFood.Makes), while its chest has room for more than what's on the way and on the stations (see
		/// CityWorkOrders.CookRoom), so what's waiting to be baked is still baked once the Make order has counted it
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>True when it cooks it</returns>
		private bool CityMakes(string food, List<Container> chests)
		{
			if (!CityOwnFood(food))
			{
				return(false);
			}
			return(village == null || !village.IsCity() || CityWorkOrders.CookRoom(CityLedger.Of(village), food, RoomPastCooked(food, chests)) > 0);
		}

		/// <summary>
		/// Works out how many more of a food a city's cook makes at its cauldron or food preparation table - what the chest
		/// it's put in takes past what's cooked, on the stations and waiting to be baked, up to what the city's Make order
		/// for it asks for (see CityWorkOrders.MakeRoom). What's under way is counted now as well as by the order, which
		/// misses what was made since the ledger was counted
		/// </summary>
		/// <param name="item">The food's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many, or int.MaxValue when it has no such chest, or the chest isn't loaded</returns>
		private int MakeRoom(string item, List<Container> chests)
		{
			int room = RoomPastCooked(item, chests);
			if (room != int.MaxValue)
			{
				foreach (KeyValuePair<string, string> unbaked in CityFood.Unbaked)
				{
					room -= ((unbaked.Value == item) ? Stored(unbaked.Key, chests) + CarriedLootOf(unbaked.Key) : 0);
				}
			}
			return(CityWorkOrders.MakeRoom(CityLedger.Of(village), item, room));
		}

		/// <summary>
		/// Works out how many more of a food the chest it's put in takes past what's on the city's stations and what the
		/// viking carries to put away
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many, below 0 when they don't all fit, or int.MaxValue when it has no such chest, or the chest isn't
		/// loaded</returns>
		private int RoomPastCooked(string food, List<Container> chests)
		{
			int room = SourceRoom(food, chests);
			return((room == int.MaxValue) ? room : room - CityLedger.Get(VillageCooking.FoodOnStations(village), food) - CarriedLootOf(food));
		}

		/// <summary>
		/// Checks whether a food is one the viking makes - any outside a city, and in a city only its profession's foods
		/// (see CityFood.Makes), however full their chests are
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		/// <returns>True when it is</returns>
		private bool CityOwnFood(string food)
		{
			if (village == null || !village.IsCity())
			{
				return(true);
			}
			return(CityFood.Makes(CityProfessions.Of(nview.GetZDO()), food, CityKind.BaseOf(village)));
		}

		/// <summary>
		/// Checks whether the viking's village wants its Hunters out hunting - always outside a city, and in a city only
		/// while it still needs lox meat (see CityFood.LoxMeatNeeded)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool CityHuntWanted()
		{
			return(village == null || !village.IsCity() || CityFood.LoxMeatNeeded(village));
		}

		/// <summary>
		/// Works out how many more of a food or mead the chest it's put in once made takes (see CityDeliveries.MadeInto)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many, or int.MaxValue when it has no such chest, or the chest isn't loaded</returns>
		private static int SourceRoom(string item, List<Container> chests)
		{
			string role = CityDeliveries.MadeInto(item);
			return((role != null) ? RoleRoom(role, item, chests) : int.MaxValue);
		}

		/// <summary>
		/// Works out how many more of an item the city's chest with a role takes
		/// </summary>
		/// <param name="role">The chest's role's name (see CityChests.RoleName)</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many, or int.MaxValue when the chest isn't loaded or the game has no such item</returns>
		private static int RoleRoom(string role, string item, List<Container> chests)
		{
			Container store = chests.Find((Container chest) => CityChests.RoleNameOf(chest) == role);
			ItemDrop.ItemData sample = ((store != null) ? RoomSample(item) : null);
			if (sample == null)
			{
				return(int.MaxValue);
			}
			return(CityChests.RoomIn(CityChests.KeepsOf(store), store, sample));
		}

		/// <summary>
		/// The items RoomSample made, by prefab name - a crafter weighs the room for what it crafts every update
		/// </summary>
		private static readonly Dictionary<string, ItemDrop.ItemData> roomSamples = new Dictionary<string, ItemDrop.ItemData>();

		/// <summary>
		/// Gets an item to weigh a chest's room for one of a prefab with - a copy of the prefab's own item data, which
		/// has no drop prefab set, with its drop prefab set, as the chest's rules go by it. It's only read, never stored
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The item, or null when the game has no such item</returns>
		private static ItemDrop.ItemData RoomSample(string item)
		{
			if (roomSamples.TryGetValue(item, out ItemDrop.ItemData sample) && sample.m_dropPrefab != null)
			{
				return(sample);
			}
			GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(item) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(null);
			}
			sample = drop.m_itemData.Clone();
			sample.m_dropPrefab = prefab;
			roomSamples[item] = sample;
			return(sample);
		}

		/// <summary>
		/// Checks whether a city viking is out past its city's walls and the ground up to its moat - in the fields, the
		/// wilds or on the road - where it runs rather than walks (see Go). A viking up on the walls or among the stakes
		/// inside the moat counts as in
		/// </summary>
		/// <returns>True when it is</returns>
		private bool OutsideCity()
		{
			if (village == null || !village.IsCity())
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			return(!plan.Walls.Line.Grow(plan.MoatFrom).Contains(new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z)));
		}

		/// <summary>
		/// Checks whether a city viking's profession keeps its jobs inside the walls, or to the city and its farms (see
		/// CityRange) - the wider of its own and the one it works at today (see RangeProfession)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool KeptToCity()
		{
			return(village != null && village.IsCity() && !Travelling() && CityRangeNow() != CityRange.Range.Anywhere);
		}

		/// <summary>
		/// Works out where a city viking's jobs may take it - by its profession and the one it works at today (see
		/// RangeProfession), or the city and its farms for a city's guest - but the city alone for a wandering merchant,
		/// which trades from the Merchant's shop
		/// </summary>
		/// <returns>The range</returns>
		private CityRange.Range CityRangeNow()
		{
			if (IsMerchant())
			{
				return(CityRange.Range.City);
			}
			return(IsTraveler() ? CityRange.Range.CityAndFarm : CityRange.Of(RangeProfession()));
		}

		/// <summary>
		/// Checks whether a city viking's job is walking it to a spot its profession keeps it from (see CityRange) - never
		/// for a job that takes it anywhere (see CityFreeJob)
		/// </summary>
		/// <param name="target">The spot</param>
		/// <returns>True when it may not go there</returns>
		private bool CityRefuses(Vector3 target)
		{
			return(job != null && !CityFreeJob(job) && !CityReaches(target));
		}

		/// <summary>
		/// Checks whether a viking's jobs may take it to a spot - always outside a city, on the road, or for a profession
		/// that goes anywhere, and otherwise only within where its profession keeps it (see CityRange), or for one at its
		/// city's farm in the Meadows, only there
		/// </summary>
		/// <param name="target">The spot</param>
		/// <returns>True when they may</returns>
		private bool CityReaches(Vector3 target)
		{
			if (AtOutpost())
			{
				return(CityOutpost.IsAt(outpostSite, target));
			}
			return(!KeptToCity() || CityRange.Allows(village, CityRangeNow(), target));
		}

		/// <summary>
		/// How far from work an enemy keeps the vikings from it (see AvoidsWorkAt), in meters, and how often one at that
		/// work looks again, in seconds
		/// </summary>
		private const float WorkEnemyReach = 20f;
		private const float WorkEnemyCheckInterval = 1f;

		/// <summary>
		/// Checks whether the viking keeps clear of work, like a piece to repair or build back, while an enemy is within
		/// WorkEnemyReach of it - in a city only an NPC viking, from a piece outside the walls, past the moat's near bank,
		/// for any enemy that fights back, and in any other village the enemies that keep the viking off work (see
		/// WorkEnemies). Livestock and a creature left alone (see QuietMonsters) don't count
		/// </summary>
		/// <param name="point">Where the work is</param>
		/// <returns>True when it does</returns>
		private bool AvoidsWorkAt(Vector3 point)
		{
			if (village == null)
			{
				return(false);
			}
			if (!village.IsCity())
			{
				return(WorkEnemies().Exists((Vector3 enemy) => Utils.DistanceSqr(enemy, point) < WorkEnemyReach * WorkEnemyReach));
			}
			if (!Peaceful() || CityRange.Allows(village, CityRange.Range.City, point))
			{
				return(false);
			}
			return(EnemyNear(point, WorkEnemyReach, (Character enemy) => FarmSpawns.IsLivestock(enemy) || !FightsBack(enemy) || QuietMonsters.LeftAlone(enemy)));
		}

		/// <summary>
		/// Where the enemies that keep the viking off work stand, and the frame they were looked for on - kept for the
		/// frame, as a viking looking for work checks every missing piece of the village against them
		/// </summary>
		private readonly List<Vector3> workEnemies = new List<Vector3>();
		private int workEnemiesFrame = -1;

		/// <summary>
		/// Finds where the enemies that keep the viking off work near them stand (see KeepsOffWork), looked for once a
		/// frame
		/// </summary>
		/// <returns>Where they stand</returns>
		private List<Vector3> WorkEnemies()
		{
			if (workEnemiesFrame == Time.frameCount)
			{
				return(workEnemies);
			}
			workEnemiesFrame = Time.frameCount;
			workEnemies.Clear();
			bool peaceful = Peaceful();
			foreach (Character enemy in Character.GetAllCharacters())
			{
				if (enemy == humanoid || enemy.IsDead() || !BaseAI.IsEnemy(humanoid, enemy) || FarmSpawns.IsLivestock(enemy))
				{
					continue;
				}
				BaseAI enemyAi = enemy.GetBaseAI();
				if (KeepsOffWork(peaceful, FightsBack(enemy), QuietMonsters.LeftAlone(enemy), enemyAi != null && enemyAi.IsAlerted(), InDeepWater(enemy)))
				{
					workEnemies.Add(enemy.transform.position);
				}
			}
			return(workEnemies);
		}

		/// <summary>
		/// Works out whether an enemy keeps a village's viking off work near it - an NPC viking any that fights back and
		/// isn't left alone, and a PC viking only one that's alerted too and not out in deep water, so an idle monster
		/// never holds up the village's work for good
		/// </summary>
		/// <param name="peaceful">Whether the viking is an NPC viking</param>
		/// <param name="fightsBack">Whether the enemy fights back (see FightsBack)</param>
		/// <param name="leftAlone">Whether it's left alone (see QuietMonsters.LeftAlone)</param>
		/// <param name="alerted">Whether it's alerted</param>
		/// <param name="deepWater">Whether it's out in water too deep to fight it in (see InDeepWater)</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsOffWork(bool peaceful, bool fightsBack, bool leftAlone, bool alerted, bool deepWater)
		{
			return(fightsBack && !leftAlone && (peaceful || (alerted && !deepWater)));
		}

		/// <summary>
		/// Checks, at most every WorkEnemyCheckInterval seconds, whether a viking at work, or on its way there, drops it
		/// for an enemy near it (see AvoidsWorkAt)
		/// </summary>
		/// <param name="point">Where the work is</param>
		/// <param name="nextCheck">When it next looks, updated here</param>
		/// <returns>True when it drops it</returns>
		private bool DropsWorkAt(Vector3 point, ref float nextCheck)
		{
			if (Time.time < nextCheck)
			{
				return(false);
			}
			nextCheck = Time.time + WorkEnemyCheckInterval;
			if (!AvoidsWorkAt(point))
			{
				return(false);
			}
			if (village.IsCity())
			{
				TestLog.Count("NPC vikings", "dropped work outside the city's walls for an enemy near it");
			}
			else
			{
				TestLog.Count("Work dropped for an enemy near it, by job", (Peaceful() ? "NPC viking" : "PC viking") + " - " + LogJobName());
			}
			return(true);
		}

		/// <summary>
		/// Whether a city viking found outside where its profession keeps it is walking back, where to, and when it next
		/// looks
		/// </summary>
		private bool cityReturning;
		private Vector3 cityReturnTo;
		private float nextCityRangeCheck;
		private const float CityRangeCheckInterval = 2f;

		/// <summary>
		/// When and where the viking set off on its walk back, and whether its walk back has been written to the log as
		/// a long one (see LogLongCityReturn)
		/// </summary>
		private float cityReturnSince;
		private Vector3 cityReturnFrom;
		private bool cityReturnNoted;

		/// <summary>
		/// How long a walk back goes on before it's written to the log, in seconds
		/// </summary>
		private const float CityReturnNoteAfter = 30f;

		/// <summary>
		/// How long a city viking that gave up its walk back waits before it looks again and sets off once more, in
		/// seconds, so one that can't find its way back gets on with its jobs in the meantime
		/// </summary>
		private const float CityReturnRetryWait = 10f;

		/// <summary>
		/// How recently a city viking's job has to have walked it toward a spot within its range for it to be crossing
		/// ground outside its range on the way there, in seconds (see JobCrossing)
		/// </summary>
		private const float JobWalkRecent = 1f;

		/// <summary>
		/// For the log, the job the viking was last let cross ground outside its range for, so each job is counted once
		/// (see JobCrossing), and what its job was doing as it was walked back (see LogLongCityReturn)
		/// </summary>
		private Job crossingCounted;
		private string cityReturnJobWalk;

		/// <summary>
		/// Checks whether a viking outside its range is only crossing that ground on its way somewhere within it - its job
		/// walked it toward the spot lately, and the spot is within its range
		/// </summary>
		/// <param name="walkedAgo">How long ago its job last walked it toward the spot, in seconds, or below 0 when it
		/// hasn't</param>
		/// <param name="targetAllowed">Whether the spot is within its range</param>
		/// <returns>True when it's crossing</returns>
		internal static bool CrossesOnItsWay(float walkedAgo, bool targetAllowed)
		{
			return(targetAllowed && walkedAgo >= 0f && walkedAgo <= JobWalkRecent);
		}

		/// <summary>
		/// Checks whether the viking's job is walking it toward a spot within its range (see CrossesOnItsWay), like a
		/// Farmer crossing from one of the city's farms to the other, so it isn't walked back - counting each job let
		/// across for the test log
		/// </summary>
		/// <returns>True when it is</returns>
		private bool JobCrossing()
		{
			if (job == null || jobWalkFor != job || !CrossesOnItsWay(Time.time - jobWalkAt, CityRange.Allows(village, CityRangeNow(), jobWalkTarget)))
			{
				return(false);
			}
			if (crossingCounted != job)
			{
				crossingCounted = job;
				TestLog.Count("Job walks let across ground outside where its profession keeps it, by job", LogJobName());
			}
			return(true);
		}

		/// <summary>
		/// Notes what the viking's job was doing as it's walked back - walking it toward a spot outside its range, or
		/// nowhere - counting it for the test log, and keeping it for the walk back's line (see LogLongCityReturn)
		/// </summary>
		private void NoteCityReturnJob()
		{
			cityReturnJobWalk = null;
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			bool walking = (job != null && jobWalkFor == job && Time.time - jobWalkAt <= JobWalkRecent);
			TestLog.Count("Walked back from outside where its profession keeps it, by job", LogJobName() + ((job == null) ? "" : (walking ? ", walking to a spot outside its range" : ", not walking")));
			if (job == null)
			{
				cityReturnJobWalk = "with no job";
				return;
			}
			cityReturnJobWalk = "from its job, " + job.Describe() + (walking ? ", which was walking it to " + Coords.Of(jobWalkTarget, "F1") + ", outside its range" : ", which wasn't walking it anywhere");
		}

		/// <summary>
		/// Walks a city viking back home once it finds itself outside where its profession keeps it - after a fight, or
		/// coming home from a quest - unless it's at a job that takes it anywhere (see CityFreeJob), or its job is only
		/// walking it across that ground to a spot within its range (see JobCrossing)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it walks back, so nothing else is done</returns>
		private bool UpdateCityReturn(float dt)
		{
			// One shaking hands or kissing a player walks back once it's done, and one at the city's farm in the Meadows comes
			// home through the portal
			if (Shaking() || AtOutpost())
			{
				return(false);
			}
			if (!cityReturning)
			{
				if (Time.time < nextCityRangeCheck || !KeptToCity() || (job != null && CityFreeJob(job)))
				{
					return(false);
				}
				nextCityRangeCheck = Time.time + CityRangeCheckInterval;
				if (CityRange.Allows(village, CityRangeNow(), transform.position) || JobCrossing())
				{
					return(false);
				}
				NoteCityReturnJob();
				Interrupt("outside where its profession keeps it");
				cityReturning = true;
				cityReturnTo = CityReturnSpot();
				cityReturnSince = Time.time;
				cityReturnFrom = transform.position;
				cityReturnNoted = false;
			}
			if (!KeptToCity() || CityRange.Allows(village, CityRangeNow(), transform.position))
			{
				cityReturning = false;
				return(false);
			}
			// Timed apart from the range check around it, which the city return section also holds
			long walkStart = PerfLog.Start();
			GoStraight(dt, cityReturnTo, 1f, OutsideCity());
			PerfLog.End(PerfLog.LifeGroup, "city return walk", walkStart);
			if (!cityReturnNoted && Time.time - cityReturnSince >= CityReturnNoteAfter)
			{
				cityReturnNoted = true;
				LogLongCityReturn();
			}
			if (moveFailed)
			{
				moveFailed = false;
				cityReturning = false;
				nextCityRangeCheck = Time.time + CityReturnRetryWait;
			}
			return(true);
		}

		/// <summary>
		/// Picks where a city viking walking back into its range heads - a doorstep of its home, or the middle of its
		/// home when it has no doors loaded, or the village's rally point when it has no home standing
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 CityReturnSpot()
		{
			if (!Home(out VillagePaths.House house))
			{
				return(village.RallyPoint());
			}
			List<Vector3> steps = Village.Doorsteps(house);
			return((steps.Count > 0) ? steps[0] : house.Center);
		}

		/// <summary>
		/// Picks the next point along the city's roads the viking walks to on its way to a spot, working the way out again
		/// when the spot moves (see CityRoads.Route) - none when the spot is near, neither it nor the viking is inside the
		/// walls, or both are up on the walls (see AlongWallTops), where the roads below would only take it down and back
		/// up
		/// </summary>
		/// <param name="target">The spot</param>
		/// <param name="way">The next point</param>
		/// <returns>False once it walks straight to the spot</returns>
		private bool CityRoadStep(Vector3 target, out Vector3 way)
		{
			way = target;
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, village.Zdo.GetPosition().y);
			if (AlongWallTops(transform.position.y, target.y, level))
			{
				return(false);
			}
			if (roadRoute == null || Utils.DistanceXZ(roadTarget, target) > RouteKeep)
			{
				roadTarget = target;
				roadStep = 0;
				roadPlannedFrom = transform.position;
				roadPlannedAt = Time.time;
				roadDrops = 0;
				long routeStart = PerfLog.Start();
				roadRoute = PlanRoute(target);
				PerfLog.End(PerfLog.LifeGroup, "city road routing", routeStart);
			}
			while (roadStep < roadRoute.Count && Utils.DistanceXZ(transform.position, roadRoute[roadStep]) <= RoadWayReach)
			{
				roadStep++;
			}
			if (roadStep >= roadRoute.Count)
			{
				return(false);
			}
			way = roadRoute[roadStep];
			return(true);
		}

		/// <summary>
		/// Checks whether a viking walks to a spot without the city's roads because both it and the spot are up on the
		/// walls (see CityWallTops.IsUpTop) - the roads all run on the ground, so they'd take it down the stairs to the road
		/// under the spot and back up, while its path keeps to the walkway
		/// </summary>
		/// <param name="from">The height the viking stands at</param>
		/// <param name="to">The spot's height</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <returns>True when it walks there without the roads</returns>
		internal static bool AlongWallTops(float from, float to, float level)
		{
			return(CityWallTops.IsUpTop(from, level) && CityWallTops.IsUpTop(to, level));
		}

		/// <summary>
		/// Has the viking walk straight to a spot from here on, once it finds no way along a stretch of road - writing to
		/// the log, at most once every RoadDropLogGap seconds, the point along the roads it gave up on and how its walk
		/// there stood (see DescribeRoad)
		/// </summary>
		/// <param name="target">The spot</param>
		/// <param name="way">The point along the roads it gave up on</param>
		private void DropRoute(Vector3 target, Vector3 way)
		{
			roadDrops++;
			if ((TestLog.On || Player.m_debugMode) && Time.time >= nextRoadDropLog)
			{
				nextRoadDropLog = Time.time + RoadDropLogGap;
				string corner = ((ai.m_path != null && ai.m_path.Count > 0) ? Coords.Of(ai.m_path[0], "F1") + ", " + Utils.DistanceXZ(transform.position, ai.m_path[0]).ToString("F1") + "m off, " + ai.m_path.Count + " corners left" : "none");
				Plugin.Log.LogInfo("Road: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") gives up the roads to " + Coords.Of(target, "F1") + ", " + Utils.DistanceXZ(transform.position, target).ToString("F1") + "m off, at the point along them at " + Coords.Of(way, "F1") + ", " + Utils.DistanceXZ(transform.position, way).ToString("F1") + "m off - " + DescribeRoad() + ", moved by " + mover + ", its path's next corner " + corner + ", the game AI's last search " + (ai.FoundPath() ? "found a path" : "found no path") + ", its count toward giving up started over " + (Time.time - stuckSince).ToString("F0") + "s ago, as " + StuckRestartNote());
			}
			EndRoute(target);
			TestLog.Count("City road walks given up, by job", LogJobName());
		}

		/// <summary>
		/// Describes for the log the viking's way along the city's roads - the point it walks to next and how far off it
		/// is, or that it walks straight to its spot, where it stood when it worked the way out and how long ago, and how
		/// many stretches of it it gave up on since
		/// </summary>
		/// <returns>The description, like "walking along the roads, point 1 of 4 at (...), 5.2m off, the way worked out
		/// from (...) 80s ago, 0 stretches given up on since"</returns>
		private string DescribeRoad()
		{
			if (roadPlannedAt < 0f)
			{
				return("no way along the roads worked out yet");
			}
			bool along = (roadRoute != null && roadStep < roadRoute.Count);
			string next = (along ? "walking along the roads, point " + (roadStep + 1) + " of " + roadRoute.Count + " at " + Coords.Of(roadRoute[roadStep], "F1") + ", " + Utils.DistanceXZ(transform.position, roadRoute[roadStep]).ToString("F1") + "m off" : "walking straight to its spot, off the roads");
			return(next + ", the way worked out from " + Coords.Of(roadPlannedFrom, "F1") + " " + (Time.time - roadPlannedAt).ToString("F0") + "s ago, " + roadDrops + " stretches given up on since");
		}

		/// <summary>
		/// Has the viking walk straight to a spot from here on, leaving the roads - as once it climbs toward a spot up on
		/// the walls, whose roads end below it, so a walk after the climb follows its path to the spot rather than turning
		/// back to the last point along the roads
		/// </summary>
		/// <param name="target">The spot</param>
		private void EndRoute(Vector3 target)
		{
			roadTarget = target;
			roadStep = 0;
			roadRoute = new List<Vector3>();
		}

		/// <summary>
		/// Works out the points along the city's roads the viking walks through on its way to a spot, leaving out the spot
		/// itself, which it walks straight to from the last of them - up on the walls or in a tower, the viking and the
		/// spot count as inside the walls (see CityRoads.WalkEnd)
		/// </summary>
		/// <param name="target">The spot</param>
		/// <returns>The points, none when it walks straight there</returns>
		private List<Vector3> PlanRoute(Vector3 target)
		{
			List<Vector3> points = new List<Vector3>();
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null || Utils.DistanceXZ(transform.position, target) < RoadMin)
			{
				return(points);
			}
			if (!roadNetworks.TryGetValue(plan, out CityRoads roads))
			{
				roads = CityRoads.Of(plan);
				roadNetworks[plan] = roads;
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 from = CityRoads.WalkEnd(plan.Walls.Line, plan.MoatFrom, new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z), transform.position.y - level);
			Vector2 to = CityRoads.WalkEnd(plan.Walls.Line, plan.MoatFrom, new Vector2(target.x - anchor.x, target.z - anchor.z), target.y - level);
			List<Vector2> route = roads.Route(from, to);
			if (route == null)
			{
				return(points);
			}
			for (int i = 0; i < route.Count - 1; i++)
			{
				Vector3 point = new Vector3(anchor.x + route[i].x, transform.position.y, anchor.z + route[i].y);
				if (ZoneSystem.instance != null)
				{
					point.y = ZoneSystem.instance.GetGroundHeight(point);
				}
				points.Add(point);
			}
			return(points);
		}
	}
}
