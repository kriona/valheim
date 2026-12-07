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
		/// Finds a city's Jarl's or Merchant's work with a Dvergr envoy - keeping to their house while the envoy's mages
		/// keep with them there, and for the Jarl, up and about, waiting at the gate while the envoy is expected today or
		/// on its way in
		/// </summary>
		/// <returns>The job, or null for any other viking, or with no envoy</returns>
		private Job FindEnvoyHostWork()
		{
			if (village == null || !village.IsCity() || ai.m_targetCreature != null)
			{
				return(null);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			if (profession != CityProfessions.Profession.Jarl && profession != CityProfessions.Profession.Merchant)
			{
				return(null);
			}
			if (EnvoyLife.Hosts(village, profession))
			{
				return(new HostEnvoyJob(this, profession));
			}
			CitySchedule.Activity? activity = CityActivity();
			bool up = (activity == CitySchedule.Activity.Work || activity == CitySchedule.Activity.Free);
			if (profession == CityProfessions.Profession.Jarl && up && (VillageEvents.Expected(village, EnvoyEvent.Event) || EnvoyLife.Arriving(village)))
			{
				return(new AwaitEnvoyJob(this));
			}
			return(null);
		}

		/// <summary>
		/// Finds where the Jarl waits for an envoy - inside the city's first gate
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>False when the city's plan has no gate</returns>
		private bool EnvoyGateSpot(out Vector3 spot)
		{
			spot = Vector3.zero;
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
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
		/// The city's Jarl or Merchant keeping to their house while an envoy's mages keep with them there - walking to a
		/// spot on its floor and standing there, facing the nearest of the mages, for HostStay seconds, talking with them
		/// when they come to talk (see EnvoyLife.ChooseInCity)
		/// </summary>
		private class HostEnvoyJob : Job
		{
			private readonly CityProfessions.Profession profession;
			private Vector3 spot;
			private bool hasSpot;
			private float until = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="host">Its profession - the Jarl or the Merchant</param>
			public HostEnvoyJob(VillageLife owner, CityProfessions.Profession host) : base(owner)
			{
				profession = host;
			}

			/// <summary>
			/// Picks its spot in its house - the Jarl's or the Merchant's shop
			/// </summary>
			public override void Begin()
			{
				string design = CityHomes.DesignFor(profession, life.Peaceful());
				CityHomes.Place place = CityHomes.Places(life.village).Find((CityHomes.Place candidate) => CityDesigns.Is(candidate.Design, design));
				if (place.Design != null)
				{
					spot = FloorSpot(place.House);
					hasSpot = true;
				}
			}

			/// <summary>
			/// Walks to its spot, then stands there facing the nearest of the mages
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood there HostStay seconds, the mages have gone, or it can't get there</returns>
			public override bool Tick(float dt)
			{
				if (!EnvoyLife.Hosts(life.village, profession))
				{
					return(true);
				}
				if (until < 0f)
				{
					if (hasSpot && Utils.DistanceXZ(life.transform.position, spot) > HostReach)
					{
						life.Go(dt, spot, HostReach * 0.8f, false);
						if (!life.moveFailed)
						{
							return(false);
						}
						life.moveFailed = false;
					}
					until = Time.time + HostStay;
				}
				life.ai.StopMoving();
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
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Host the Dvergr envoy" + ((until < 0f) ? ", on the way" : ""));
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
				hasSpot = life.EnvoyGateSpot(out spot);
			}

			/// <summary>
			/// Walks to the gate, says the envoy is expected once a morning, then stands there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood there HostStay seconds, the envoy has come to the city, or it can't get
			/// there</returns>
			public override bool Tick(float dt)
			{
				if (!hasSpot || EnvoyLife.Keeping(life.village, Envoy.CityJarl))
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
	}
}
