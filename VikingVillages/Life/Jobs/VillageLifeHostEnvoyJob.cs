using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Jarl, the Jarl's spouse and the Merchant with a Dvergr envoy (see PLAINS_CITIES.md's Dvergr Envoy) - the Jarl
	/// and the spouse waiting at the gate on the morning the envoy is expected, each to walk in one of the mages keeping
	/// with the Jarl and see it out again, and all keeping to their house while the envoy's mages keep with them there
	/// (see HostEnvoyJob, AwaitEnvoyJob and SeeOffEnvoyJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long the Jarl or Merchant stands with the envoy's mages, or the Jarl at the gate, before looking again at
		/// what to do, in seconds
		/// </summary>
		private const float HostStay = 30f;

		/// <summary>
		/// How near its spot the Jarl or Merchant stands, in meters
		/// </summary>
		private const float HostReach = 1.5f;

		/// <summary>
		/// The day the Jarl last said the envoy is expected, so it says so once a morning
		/// </summary>
		private long awaitSaidDay = -1L;

		/// <summary>
		/// Finds a city's viking of a profession that this client runs
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="profession">The profession</param>
		/// <returns>Its life, or null when none is loaded here</returns>
		internal static VillageLife CityHost(Village city, CityProfessions.Profession profession)
		{
			foreach (VillageLife life in All)
			{
				if (life != null && life.active && life.village == city && life.nview != null && life.nview.IsValid() && life.nview.IsOwner() && !life.humanoid.IsDead() && CityProfessions.Of(life.nview.GetZDO()) == profession)
				{
					return(life);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the name a city's Jarl is called by, when the Jarl is loaded here, whichever client runs them
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>The Jarl's first name (see VikingNames.CallName), or "" when the Jarl isn't loaded</returns>
		internal static string CityJarlName(Village city)
		{
			return(CityProfessionName(city, CityProfessions.Profession.Jarl));
		}

		/// <summary>
		/// Finds the first name of a city's Viking of a profession, loaded on this client, whichever client runs them
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="profession">The profession</param>
		/// <returns>Their first name (see VikingNames.CallName), or "" when none is loaded</returns>
		internal static string CityProfessionName(Village city, CityProfessions.Profession profession)
		{
			foreach (VillageLife life in All)
			{
				if (life != null && life.village == city && life.nview != null && life.nview.IsValid() && !life.humanoid.IsDead() && CityProfessions.Of(life.nview.GetZDO()) == profession)
				{
					return(VikingNames.CallName(life.humanoid));
				}
			}
			return("");
		}

		/// <summary>
		/// Finds a city's Jarl's spouse that this client runs - married or engaged to the Jarl (see EnvoyLife.IsJarlSpouse)
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>Its life, or null when none is loaded here</returns>
		internal static VillageLife JarlSpouseIn(Village city)
		{
			foreach (VillageLife life in All)
			{
				if (life != null && life.active && life.village == city && life.nview != null && life.nview.IsValid() && life.nview.IsOwner() && !life.humanoid.IsDead() && EnvoyLife.IsJarlSpouse(city, life.nview.GetZDO()))
				{
					return(life);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether the viking is keeping to its house with an envoy's mages
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool HostsEnvoyNow()
		{
			return(job is HostEnvoyJob && nview.IsOwner());
		}

		/// <summary>
		/// Checks whether the viking is keeping to its house with an envoy's mages and has come to its place there (see
		/// HostEnvoyJob.Settled), free for them to talk with - so a talk never stops it on its way, in a doorway
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool HostsEnvoySettled()
		{
			return(job is HostEnvoyJob host && host.Settled() && nview.IsOwner());
		}

		/// <summary>
		/// Checks whether the Jarl's spouse is free to come and sit with the envoy's mages, and not there yet - up, in the
		/// city, with nothing to fight and no raid on, and not already in their place or given up getting there - so the
		/// Ambassador waits a while for them before its first talk (see EnvoyLife.WaitsForSpouse)
		/// </summary>
		/// <returns>True when they are</returns>
		internal bool ComingToEnvoy()
		{
			return(village != null && !HostsEnvoySettled() && !Asleep() && ai.m_targetCreature == null && !VillageRaids.On(village) && InVillage(transform.position));
		}

		/// <summary>
		/// Checks whether the viking is the Jarl or the Jarl's spouse walking an envoy's mages in or out - on its way in
		/// while either mage keeping with the Jarl is still walking in with its escort, or seeing its mage out to the gate -
		/// so it leaves the doors it opens for the mages and the others walking in behind it (see VikingDoors.Update)
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool EscortsEnvoy()
		{
			if (job is SeeOffEnvoyJob)
			{
				return(true);
			}
			return(job is HostEnvoyJob host && host.Escorting());
		}

		/// <summary>
		/// How far behind the mage it escorts gets before the Jarl or the Jarl's spouse walking with it stops to wait, in
		/// meters, and how near it they keep seeing it off
		/// </summary>
		private const float EscortGap = 5f;
		private const float SeeOffReach = 2.5f;

		/// <summary>
		/// How long the Jarl or the Jarl's spouse walks the mage they escort out before giving up, in seconds
		/// </summary>
		private const float SeeOffGiveUp = 120f;

		/// <summary>
		/// How far along the gate from the Jarl the Jarl's spouse waits for the envoy and sees their mage off, in meters
		/// </summary>
		private const float SpouseGateShift = 2.5f;

		/// <summary>
		/// Finds a city's Jarl's, Jarl's spouse's or Merchant's work with a Dvergr envoy - the Jarl and the spouse each
		/// seeing the mage they escort (see EnvoyLife.Escort) out to the gate as it leaves, all keeping to their house
		/// while the envoy's mages keep with them there, and for the Jarl and the spouse, up, waiting at the gate while the
		/// envoy is expected today or on its way in - in their work or free time, or getting up once the envoy is on its
		/// way in, and the spouse once it's on its way in whatever their schedule says, as they sit with the mages
		/// </summary>
		/// <param name="awaiting">Whether the waiting at the gate is looked for too, or only the hosting and seeing
		/// off</param>
		/// <returns>The job, or null for any other viking, with no envoy, or without the house to host it in - though a
		/// mage already leaving is still seen out</returns>
		private Job FindEnvoyHostWork(bool awaiting)
		{
			if (village == null || !village.IsCity() || ai.m_targetCreature != null)
			{
				return(null);
			}
			// Asked before whether it's the Jarl's spouse, since looking for a spouse who's away or dead goes through every
			// ZDO in the city
			if (EnvoyLife.All.Count == 0 && !(awaiting && VillageEvents.Expected(village, EnvoyEvent.Event)))
			{
				return(null);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			if (profession == CityProfessions.Profession.Merchant)
			{
				return((EnvoyLife.Hosts(village, profession) && CityHomes.HouseOf(village, profession, out VillagePaths.House _)) ? new HostEnvoyJob(this, profession, false) : null);
			}
			bool spouse = (profession != CityProfessions.Profession.Jarl);
			if (spouse && !EnvoyLife.IsJarlSpouse(village, nview.GetZDO()))
			{
				return(null);
			}
			EnvoyLife leaving = EnvoyLife.SeenOff(village, spouse);
			if (leaving != null)
			{
				return(new SeeOffEnvoyJob(this, leaving, spouse));
			}
			if (!CityHomes.HouseOf(village, CityProfessions.Profession.Jarl, out VillagePaths.House _))
			{
				return(null);
			}
			if (EnvoyLife.HostsWithJarl(village, spouse))
			{
				return(new HostEnvoyJob(this, CityProfessions.Profession.Jarl, spouse));
			}
			if (!awaiting)
			{
				return(null);
			}
			CitySchedule.Activity? activity = CityActivity();
			bool arriving = EnvoyLife.Arriving(village);
			bool up = (activity == CitySchedule.Activity.Work || activity == CitySchedule.Activity.Free || (activity == CitySchedule.Activity.WakeUp && arriving) || (spouse && arriving));
			if (up && (VillageEvents.Expected(village, EnvoyEvent.Event) || arriving))
			{
				return(new AwaitEnvoyJob(this, spouse));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether the viking is the Jarl's spouse - married or engaged to them (see EnvoyLife.IsJarlSpouse) - with
		/// an envoy to escort a mage of or sit with, whatever its schedule has it doing: once the envoy is on its way in,
		/// while the mages keep with the Jarl, and until the spouse has seen their mage out, so it's there for the whole
		/// visit. In a city without the Jarl's house, only seeing the mage out counts
		/// </summary>
		/// <returns>True when it is</returns>
		private bool SpouseWithEnvoy()
		{
			if (EnvoyLife.All.Count == 0 || !EnvoyLife.IsJarlSpouse(village, nview.GetZDO()))
			{
				return(false);
			}
			if (EnvoyLife.SeenOff(village, true) != null)
			{
				return(true);
			}
			return((EnvoyLife.Arriving(village) || EnvoyLife.HostsWithJarl(village, true)) && CityHomes.HouseOf(village, CityProfessions.Profession.Jarl, out VillagePaths.House _));
		}

		/// <summary>
		/// Finds where a city's Jarl, or the Jarl's spouse, waits for an envoy and sees the mage they escort off - inside
		/// the city's first gate, the spouse SpouseGateShift along it from the Jarl
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="spouse">Whether it's the spouse's spot, rather than the Jarl's</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when the city's plan has no gate</returns>
		internal static bool EnvoyGateSpot(Village village, bool spouse, out Vector3 spot)
		{
			spot = Vector3.zero;
			CityPlan plan = ((village != null && village.Zdo != null) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null || plan.Walls.Gates.Length == 0)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 inside = CityRaid.GatePoint(plan.Walls.Line, plan.Walls.Gates[0], (spouse ? SpouseGateShift : 0f));
			spot = new Vector3(anchor.x + inside.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z + inside.y);
			return(true);
		}

		/// <summary>
		/// The city's Jarl or Merchant keeping to their house while an envoy's mages keep with them there, and the Jarl's
		/// spouse with the Jarl - the Jarl sitting on the throne and the spouse in their chair (see EnvoySeating) until the
		/// mages go, talking with them from there, and the Merchant, or one with no chair, walking to a spot on the
		/// house's floor and standing there, facing the nearest of the mages, for HostStay seconds, talking with them when
		/// they come to talk (see EnvoyLife.ChooseInCity). The Jarl walks the envoy's Ambassador in from the gate this
		/// way, and the spouse the other mage keeping with the Jarl, waiting for it whenever it's more than EscortGap
		/// behind
		/// </summary>
		private class HostEnvoyJob : Job
		{
			private readonly CityProfessions.Profession profession;
			private readonly bool spouse;
			private Vector3 spot;
			private bool hasSpot;
			private float until = -1f;

			/// <summary>
			/// Its chair, its ZDO, whether it's sitting in it and when it renews its claim on it, in Time.time seconds
			/// </summary>
			private Chair chair;
			private ZNetView chairView;
			private bool seated;
			private float nextRenew;

			/// <summary>
			/// The talk with one of the mages it's having from its chair, and how its head moves in it
			/// </summary>
			private EnvoyTalk talk;
			private VikingPoses.TalkMode mode = VikingPoses.TalkMode.None;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="host">The profession of the one the mages keep with - the Jarl or the Merchant</param>
			/// <param name="hostSpouse">Whether the viking is the Jarl's spouse, rather than the Jarl or Merchant</param>
			public HostEnvoyJob(VillageLife owner, CityProfessions.Profession host, bool hostSpouse) : base(owner)
			{
				profession = host;
				spouse = hostSpouse;
			}

			/// <summary>
			/// Checks whether it's sitting in its chair
			/// </summary>
			/// <returns>True while it is</returns>
			public override bool Sitting()
			{
				return(seated);
			}

			/// <summary>
			/// Checks whether it has come to its place - sitting in its chair or standing at its spot, or given up getting
			/// there and staying where it is - rather than still on its way
			/// </summary>
			/// <returns>True once it has</returns>
			public bool Settled()
			{
				return(until >= 0f);
			}

			/// <summary>
			/// Checks whether it's the Jarl or the Jarl's spouse while either mage keeping with the Jarl is still walking in
			/// with its escort (see EnvoyLife.EscortedIn)
			/// </summary>
			/// <returns>True while one is</returns>
			public bool Escorting()
			{
				return(profession == CityProfessions.Profession.Jarl && (EnvoyLife.EscortedIn(life.village, false) != null || EnvoyLife.EscortedIn(life.village, true) != null));
			}

			/// <summary>
			/// Finds who it looks at in its talk - whoever spoke last (see EnvoyTalk.LookAt)
			/// </summary>
			/// <returns>Who it looks at, or null with no talk</returns>
			public override Character Focus()
			{
				return((talk != null) ? talk.LookAt(life.humanoid) : null);
			}

			/// <summary>
			/// Takes a talk one of the mages starts with it, when it's sitting, so it talks from its chair
			/// </summary>
			/// <param name="session">The talk</param>
			/// <returns>False when it's not sitting, for the talk to take over from the job</returns>
			public bool TakeTalk(EnvoyTalk session)
			{
				if (!seated)
				{
					return(false);
				}
				EndTalk();
				talk = session;
				return(true);
			}

			/// <summary>
			/// Eats the food it has of its own, since it doesn't leave to eat from a chest while the mages are there, and
			/// picks its chair in the Jarl's house, or else its spot in its house - the Jarl's or the Merchant's shop
			/// </summary>
			public override void Begin()
			{
				life.EatOwnInCity();
				if (profession == CityProfessions.Profession.Jarl)
				{
					Chair seat = EnvoySeating.SeatOf(life.village, spouse ? EnvoySeating.Guest.Spouse : EnvoySeating.Guest.Jarl);
					ZNetView view = ((seat != null) ? seat.GetComponentInParent<ZNetView>() : null);
					if (view != null && life.IsFree(view) && life.ClaimObject(view))
					{
						chair = seat;
						chairView = view;
						spot = seat.m_attachPoint.position;
						hasSpot = true;
						return;
					}
				}
				string design = CityHomes.DesignFor(profession, life.Peaceful());
				CityHomes.Place place = CityHomes.Places(life.village).Find((CityHomes.Place candidate) => CityDesigns.Is(candidate.Design, design));
				if (place.Design != null)
				{
					spot = FloorSpot(place.House);
					hasSpot = true;
				}
			}

			/// <summary>
			/// Walks to its chair and sits in it until the mages go, or to its spot and stands there facing the nearest of
			/// them
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the mages have gone, its chair is broken, or standing, it has stood there HostStay
			/// seconds or can't get there</returns>
			public override bool Tick(float dt)
			{
				// The Jarl and the spouse get up to see the mage they escort out as soon as it sets off
				bool jarls = (profession == CityProfessions.Profession.Jarl);
				bool hosts = (jarls ? EnvoyLife.HostsWithJarl(life.village, spouse) : EnvoyLife.Hosts(life.village, profession));
				if (!hosts || (jarls && EnvoyLife.SeenOff(life.village, spouse) != null))
				{
					return(true);
				}
				if (until < 0f)
				{
					if (hasSpot && Utils.DistanceXZ(life.transform.position, spot) > HostReach)
					{
						// Walking the mage it escorts in from the gate, the Jarl or the spouse waits for it when it falls behind
						EnvoyLife escorted = (jarls ? EnvoyLife.EscortedIn(life.village, spouse) : null);
						if (escorted != null && Utils.DistanceXZ(escorted.transform.position, life.transform.position) > EscortGap)
						{
							life.Face(escorted.transform.position);
							return(false);
						}
						bool there = life.Go(dt, ((chair != null) ? life.SeatFloor(chair) : spot), HostReach * 0.8f, false);
						// On the floor beside its chair it can still stand farther than HostReach from the seat itself
						if (!life.moveFailed && !(there && chair != null))
						{
							return(false);
						}
						life.moveFailed = false;
					}
					until = Time.time + HostStay;
					if (chair != null && Utils.DistanceXZ(life.transform.position, spot) <= HostReach * 2f)
					{
						life.ai.StopMoving();
						life.Attach(chair.m_attachPoint, chair.gameObject);
						VikingPoses.SetChair(life.humanoid, true);
						seated = true;
						nextRenew = Time.time + ClaimRenew;
					}
				}
				life.ai.StopMoving();
				if (seated)
				{
					if (chair == null)
					{
						return(true);
					}
					if (Time.time >= nextRenew)
					{
						nextRenew = Time.time + ClaimRenew;
						life.ClaimObject(chairView);
					}
					TickTalk();
					return(false);
				}
				List<EnvoyLife> mages = EnvoyLife.KeepingWith(life.village, (profession == CityProfessions.Profession.Merchant) ? Envoy.CityMerchant : Envoy.CityJarl);
				EnvoyLife nearest = null;
				foreach (EnvoyLife mage in mages)
				{
					if (nearest == null || Vector3.Distance(mage.transform.position, life.transform.position) < Vector3.Distance(nearest.transform.position, life.transform.position))
					{
						nearest = mage;
					}
				}
				if (nearest != null)
				{
					life.Face(nearest.transform.position);
					if (profession == CityProfessions.Profession.Merchant)
					{
						life.StrikeEnvoyDeal(nearest);
					}
				}
				return(Time.time >= until);
			}

			/// <summary>
			/// Speaks or listens in its talk from its chair, once the mage has started it, and lets it go once it's over
			/// </summary>
			private void TickTalk()
			{
				if (talk == null)
				{
					return;
				}
				if (talk.Over || talk.Broken() || Time.time > talk.Until)
				{
					EndTalk();
					return;
				}
				if (talk.Met)
				{
					SetMode((talk.Speaker() == life.humanoid) ? VikingPoses.TalkMode.Speaking : VikingPoses.TalkMode.Listening);
				}
			}

			/// <summary>
			/// Sets how the viking's head moves as it talks, when it has changed
			/// </summary>
			/// <param name="next">Speaking, listening or neither</param>
			private void SetMode(VikingPoses.TalkMode next)
			{
				if (next != mode)
				{
					mode = next;
					VikingPoses.SetTalk(life.humanoid, mode);
				}
			}

			/// <summary>
			/// Leaves its talk, when it's having one - ending it for the mage it's with, or going on without it when it only
			/// joined in (see EnvoyTalk.Leave)
			/// </summary>
			private void EndTalk()
			{
				if (talk == null)
				{
					return;
				}
				talk.Leave(life.humanoid);
				talk = null;
				SetMode(VikingPoses.TalkMode.None);
			}

			/// <summary>
			/// Ends its talk, gets up out of its chair and lets go of it
			/// </summary>
			public override void End()
			{
				EndTalk();
				if (seated)
				{
					VikingPoses.SetChair(life.humanoid, false);
				}
				if (chairView != null)
				{
					life.ReleaseObject(chairView);
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				string who = (spouse ? "Sit with the Jarl and the Dvergr envoy" : "Host the Dvergr envoy");
				return(who + ((until < 0f) ? ", on the way" : (seated ? ", seated" : "")));
			}
		}

		/// <summary>
		/// The city's Jarl, or the Jarl's spouse beside them, waiting inside the gate for an envoy expected today - walking
		/// there, the Jarl saying once that the Dvergr are expected, and standing there for HostStay seconds
		/// </summary>
		private class AwaitEnvoyJob : Job
		{
			private readonly bool spouse;
			private Vector3 spot;
			private bool hasSpot;
			private float until = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="jarlSpouse">Whether the viking is the Jarl's spouse, rather than the Jarl</param>
			public AwaitEnvoyJob(VillageLife owner, bool jarlSpouse) : base(owner)
			{
				spouse = jarlSpouse;
			}

			/// <summary>
			/// Picks its spot inside the gate
			/// </summary>
			public override void Begin()
			{
				hasSpot = EnvoyGateSpot(life.village, spouse, out spot);
			}

			/// <summary>
			/// Walks to the gate, the Jarl saying the envoy is expected once a morning, then stands there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood there HostStay seconds, the mage it escorts has come to the city or met it
			/// to walk in with it, or it can't get there</returns>
			public override bool Tick(float dt)
			{
				if (!hasSpot || EnvoyLife.HostsWithJarl(life.village, spouse))
				{
					return(true);
				}
				if (until < 0f)
				{
					if (Utils.DistanceXZ(life.transform.position, spot) > HostReach * 2f)
					{
						life.Go(dt, spot, HostReach * 1.5f, false);
						if (!life.moveFailed)
						{
							return(false);
						}
						life.moveFailed = false;
					}
					until = Time.time + HostStay;
					long today = EnvMan.instance.GetDay();
					if (!spouse && life.awaitSaidDay != today)
					{
						life.awaitSaidDay = today;
						VikingSpeech.Say(life.humanoid, LineMemory.Choose(new List<string>(EnvoySpeech.JarlAwaits)), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
					}
				}
				life.ai.StopMoving();
				return(Time.time >= until);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Wait at the gate for the Dvergr envoy" + ((until < 0f) ? ", on the way" : ""));
			}
		}

		/// <summary>
		/// The city's Jarl seeing the envoy's Ambassador out as the envoy leaves, or the Jarl's spouse the other mage
		/// keeping with the Jarl - walking beside it, within SeeOffReach, until they part inside the gate (see
		/// EnvoyLife.SeenOff), giving up after SeeOffGiveUp seconds
		/// </summary>
		private class SeeOffEnvoyJob : Job
		{
			private readonly EnvoyLife mage;
			private readonly bool spouse;
			private float giveUpAt;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="leaving">The mage's life</param>
			/// <param name="jarlSpouse">Whether the viking is the Jarl's spouse, rather than the Jarl</param>
			public SeeOffEnvoyJob(VillageLife owner, EnvoyLife leaving, bool jarlSpouse) : base(owner)
			{
				mage = leaving;
				spouse = jarlSpouse;
			}

			/// <summary>
			/// Notes when it gives up
			/// </summary>
			public override void Begin()
			{
				giveUpAt = Time.time + SeeOffGiveUp;
			}

			/// <summary>
			/// Finds the mage it sees out
			/// </summary>
			/// <returns>The mage</returns>
			public override Character Focus()
			{
				return((mage != null) ? mage.Body() : null);
			}

			/// <summary>
			/// Walks beside the mage until they part at the gate
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once they've parted, or it gave up or can't keep up</returns>
			public override bool Tick(float dt)
			{
				if (mage == null || EnvoyLife.SeenOff(life.village, spouse) != mage || Time.time >= giveUpAt)
				{
					return(true);
				}
				Vector3 at = mage.transform.position;
				if (Utils.DistanceXZ(at, life.transform.position) > SeeOffReach)
				{
					life.Go(dt, at, SeeOffReach - 0.5f, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
					return(false);
				}
				life.Face(at);
				return(false);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return(spouse ? "See the Ambassador's fellow mage out to the gate" : "See the Dvergr Ambassador out to the gate");
			}
		}
	}
}
