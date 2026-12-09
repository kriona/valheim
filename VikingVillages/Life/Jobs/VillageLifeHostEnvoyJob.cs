using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Jarl and Merchant with a Dvergr envoy (see CITIES.md's Dvergr Envoy) - the Jarl waiting at the gate on
	/// the morning the envoy is expected, and both keeping to their house while the envoy's mages keep with them there
	/// (see HostEnvoyJob and AwaitEnvoyJob)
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
		/// Checks whether the viking is keeping to its house with an envoy's mages, free for them to talk with
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool HostsEnvoyNow()
		{
			return(job is HostEnvoyJob && nview.IsOwner());
		}

		/// <summary>
		/// How far behind the envoy's Ambassador gets before the Jarl walking with them stops to wait, in meters, and how
		/// near them the Jarl keeps seeing them off
		/// </summary>
		private const float EscortGap = 5f;
		private const float SeeOffReach = 2.5f;

		/// <summary>
		/// How long the Jarl walks the Ambassador out before giving up, in seconds
		/// </summary>
		private const float SeeOffGiveUp = 120f;

		/// <summary>
		/// Checks whether the viking is fighting something
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool InFight()
		{
			return(ai != null && ai.m_targetCreature != null);
		}

		/// <summary>
		/// Finds a city's Jarl's or Merchant's work with a Dvergr envoy - the Jarl seeing the envoy's Ambassador out to
		/// the gate as it leaves, keeping to their house while the envoy's mages keep with them there, the Jarl's spouse
		/// with them, and for the Jarl, up, waiting at the gate while the envoy is expected today or on its way in - in its
		/// work or free time, or getting up once the envoy is on its way in
		/// </summary>
		/// <param name="awaiting">Whether the Jarl's waiting at the gate is looked for too, or only the hosting</param>
		/// <returns>The job, or null for any other viking, or with no envoy</returns>
		private Job FindEnvoyHostWork(bool awaiting)
		{
			if (village == null || !village.IsCity() || ai.m_targetCreature != null)
			{
				return(null);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			if (profession != CityProfessions.Profession.Jarl && profession != CityProfessions.Profession.Merchant)
			{
				return(SpouseHostsEnvoy() ? new HostEnvoyJob(this, CityProfessions.Profession.Jarl, true) : null);
			}
			EnvoyLife leaving = ((profession == CityProfessions.Profession.Jarl) ? EnvoyLife.SeenOff(village) : null);
			if (leaving != null)
			{
				return(new SeeOffEnvoyJob(this, leaving));
			}
			if (EnvoyLife.Hosts(village, profession))
			{
				return(new HostEnvoyJob(this, profession, false));
			}
			if (!awaiting || profession != CityProfessions.Profession.Jarl)
			{
				return(null);
			}
			CitySchedule.Activity? activity = CityActivity();
			bool arriving = EnvoyLife.Arriving(village);
			bool up = (activity == CitySchedule.Activity.Work || activity == CitySchedule.Activity.Free || (activity == CitySchedule.Activity.WakeUp && arriving));
			if (up && (VillageEvents.Expected(village, EnvoyEvent.Event) || arriving))
			{
				return(new AwaitEnvoyJob(this));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether the viking sits with the Jarl and an envoy's mages in the Jarl's house - married or engaged to
		/// the Jarl while the mages keep with them, up and about and not on watch
		/// </summary>
		/// <returns>True when it does</returns>
		private bool SpouseHostsEnvoy()
		{
			if (!EnvoyLife.Hosts(village, CityProfessions.Profession.Jarl) || ZDOMan.instance == null)
			{
				return(false);
			}
			ZDOID id = nview.GetZDO().GetZDOID(CityMarriage.SpouseKey);
			ZDO spouse = ((id != ZDOID.None) ? ZDOMan.instance.GetZDO(id) : null);
			if (spouse == null || CityProfessions.Of(spouse) != CityProfessions.Profession.Jarl)
			{
				return(false);
			}
			CitySchedule.Activity? activity = CityActivity();
			return((activity == CitySchedule.Activity.Work || activity == CitySchedule.Activity.Free) && !CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role _));
		}

		/// <summary>
		/// Finds where a city's Jarl waits for an envoy, and sees its Ambassador off - inside the city's first gate
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when the city's plan has no gate</returns>
		internal static bool EnvoyGateSpot(Village village, out Vector3 spot)
		{
			spot = Vector3.zero;
			CityPlan plan = ((village != null && village.Zdo != null) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null || plan.Walls.Gates.Length == 0)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 inside = CityRaid.GatePoint(plan.Walls.Line, plan.Walls.Gates[0], 0f);
			spot = new Vector3(anchor.x + inside.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z + inside.y);
			return(true);
		}

		/// <summary>
		/// The city's Jarl or Merchant keeping to their house while an envoy's mages keep with them there, and the Jarl's
		/// spouse with the Jarl - the Jarl sitting on the throne and the spouse in their chair (see EnvoySeating) until the
		/// mages go, talking with them from there, and the Merchant, or one with no chair, walking to a spot on the
		/// house's floor and standing there, facing the nearest of the mages, for HostStay seconds, talking with them when
		/// they come to talk (see EnvoyLife.ChooseInCity). The Jarl walks the envoy's Ambassador in from the gate this
		/// way, waiting for them whenever they're more than EscortGap behind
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
			/// Finds the mage it's talking with
			/// </summary>
			/// <returns>The mage, or null</returns>
			public override Character Focus()
			{
				return((talk != null) ? talk.Envoy : null);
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
				// The Jarl gets up to see the Ambassador out as soon as they set off
				if (!EnvoyLife.Hosts(life.village, profession) || (profession == CityProfessions.Profession.Jarl && !spouse && EnvoyLife.SeenOff(life.village) != null))
				{
					return(true);
				}
				if (until < 0f)
				{
					if (hasSpot && Utils.DistanceXZ(life.transform.position, spot) > HostReach)
					{
						// Walking the Ambassador in from the gate, the Jarl waits for them when they fall behind
						EnvoyLife escorted = ((profession == CityProfessions.Profession.Jarl && !spouse) ? EnvoyLife.EscortedIn(life.village) : null);
						if (escorted != null && Utils.DistanceXZ(escorted.transform.position, life.transform.position) > EscortGap)
						{
							life.Face(escorted.transform.position);
							return(false);
						}
						life.Go(dt, spot, HostReach * 0.8f, false);
						if (!life.moveFailed)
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
			/// Ends its talk for both, when it's having one
			/// </summary>
			private void EndTalk()
			{
				if (talk == null)
				{
					return;
				}
				talk.End();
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
		/// The city's Jarl waiting inside the gate for an envoy expected today - walking there, saying once that the
		/// Dvergr are expected, and standing there for HostStay seconds
		/// </summary>
		private class AwaitEnvoyJob : Job
		{
			private Vector3 spot;
			private bool hasSpot;
			private float until = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Jarl's life</param>
			public AwaitEnvoyJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Picks its spot inside the gate
			/// </summary>
			public override void Begin()
			{
				hasSpot = EnvoyGateSpot(life.village, out spot);
			}

			/// <summary>
			/// Walks to the gate, says the envoy is expected once a morning, then stands there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood there HostStay seconds, the envoy has come to the city or its Ambassador
			/// has met the Jarl to walk in with them, or it can't get there</returns>
			public override bool Tick(float dt)
			{
				if (!hasSpot || EnvoyLife.Hosts(life.village, CityProfessions.Profession.Jarl))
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
					if (life.awaitSaidDay != today)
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
		/// The city's Jarl seeing the envoy's Ambassador out as the envoy leaves - walking beside them, within SeeOffReach,
		/// until they part inside the gate (see EnvoyLife.SeenOff), giving up after SeeOffGiveUp seconds
		/// </summary>
		private class SeeOffEnvoyJob : Job
		{
			private readonly EnvoyLife ambassador;
			private float giveUpAt;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Jarl's life</param>
			/// <param name="leaving">The Ambassador's life</param>
			public SeeOffEnvoyJob(VillageLife owner, EnvoyLife leaving) : base(owner)
			{
				ambassador = leaving;
			}

			/// <summary>
			/// Notes when it gives up
			/// </summary>
			public override void Begin()
			{
				giveUpAt = Time.time + SeeOffGiveUp;
			}

			/// <summary>
			/// Finds the Ambassador it sees out
			/// </summary>
			/// <returns>The Ambassador</returns>
			public override Character Focus()
			{
				return((ambassador != null) ? ambassador.Body() : null);
			}

			/// <summary>
			/// Walks beside the Ambassador until they part at the gate
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once they've parted, or it gave up or can't keep up</returns>
			public override bool Tick(float dt)
			{
				if (ambassador == null || EnvoyLife.SeenOff(life.village) != ambassador || Time.time >= giveUpAt)
				{
					return(true);
				}
				Vector3 at = ambassador.transform.position;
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
				return("See the Dvergr Ambassador out to the gate");
			}
		}
	}
}
