using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's vikings in the plaza on the evening of the Harvest Festival (see CityFestival) - each standing at a spot
	/// of its own about the plaza's fire, then mingling, moving to another spot now and then (see CelebrateJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The nearest a viking stands to the plaza's fire, and how far past the plaza's edge, onto the road around it,
		/// its spot can be, in meters
		/// </summary>
		private const float CelebrateFireClear = 5f;
		private const float CelebratePastPlaza = 2f;

		/// <summary>
		/// How near its spot a viking stands, in meters, and the least and most it stays at a spot before mingling on,
		/// in seconds
		/// </summary>
		private const float CelebrateReach = 1f;
		private const float MingleMin = 40f;
		private const float MingleMax = 90f;

		/// <summary>
		/// How many spots a viking tries before it settles for the middle of the plaza's edge nearest it
		/// </summary>
		private const int CelebrateSpotTries = 12;

		/// <summary>
		/// Finds a city viking's place in the plaza while its schedule has it celebrating
		/// </summary>
		/// <returns>The job, or null when it isn't celebrating, or its city has no plan</returns>
		private Job FindCelebrateWork()
		{
			if (CityActivity() != CitySchedule.Activity.Celebrate || CityBuilder.PlanOf(village.Zdo) == null)
			{
				return(null);
			}
			return(new CelebrateJob(this));
		}

		/// <summary>
		/// Finds where the plaza's fire burns - the village's own fire, or else the plaza's middle
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 PlazaFireSpot()
		{
			Fireplace fire = village.Fire();
			if (fire != null)
			{
				return(fire.transform.position);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			return(new Vector3(anchor.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z));
		}

		/// <summary>
		/// Picks a spot in the plaza to celebrate at - anywhere on it or the road around it, CelebrateFireClear from the
		/// fire
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 CelebrateSpot()
		{
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector3 fire = PlazaFireSpot();
			CityLayout.Box plaza = plan.Layout.Plaza.Grow(CelebratePastPlaza);
			for (int i = 0; i < CelebrateSpotTries; i++)
			{
				Vector2 local = new Vector2(Random.Range(plaza.Min.x, plaza.Max.x), Random.Range(plaza.Min.y, plaza.Max.y));
				Vector3 spot = new Vector3(anchor.x + local.x, level, anchor.z + local.y);
				if (Utils.DistanceXZ(spot, fire) >= CelebrateFireClear)
				{
					return(spot);
				}
			}
			Vector3 away = transform.position - fire;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f)
			{
				away = Vector3.forward;
			}
			return(fire + away.normalized * CelebrateFireClear);
		}

		/// <summary>
		/// Celebrating in the plaza - walking to a spot about the fire, standing there facing it, and mingling on to
		/// another spot after a while, until its schedule has it doing something else
		/// </summary>
		private class CelebrateJob : Job
		{
			private Vector3 spot;
			private bool settled;
			private float mingleAt;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public CelebrateJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Picks its first spot
			/// </summary>
			public override void Begin()
			{
				spot = life.CelebrateSpot();
				Plugin.Log.LogInfo("City: " + life.LogName() + " goes to the plaza to celebrate");
				TestLog.Count("City celebrations", "went to the plaza");
			}

			/// <summary>
			/// Walks to its spot, then stands facing the fire until it's time to mingle on
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once its schedule has it doing something else</returns>
			public override bool Tick(float dt)
			{
				if (life.CityActivity() != CitySchedule.Activity.Celebrate)
				{
					return(true);
				}
				if (!settled)
				{
					if (Utils.DistanceXZ(life.transform.position, spot) > CelebrateReach)
					{
						life.Go(dt, spot, CelebrateReach * 0.8f, false);
						if (!life.moveFailed)
						{
							return(false);
						}
						life.moveFailed = false;
					}
					settled = true;
					mingleAt = Time.time + Random.Range(MingleMin, MingleMax);
				}
				life.ai.StopMoving();
				life.Face(life.PlazaFireSpot());
				if (Time.time >= mingleAt)
				{
					spot = life.CelebrateSpot();
					settled = false;
				}
				return(false);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Celebrate in the plaza" + (settled ? "" : ", on the way"));
			}
		}
	}
}
