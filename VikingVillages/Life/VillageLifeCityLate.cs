using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Farmer or Farm Guard working late to finish the day's plots, and its Chef or Baker working late to cook
	/// while the city is low on food (see CityLateWork), and the gate guards and Farm Guards using Yagluth's power for
	/// the Farmers
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Whether the viking is working late, and when it next looks at whether its work is done, in Time.time seconds
		/// </summary>
		private bool workingLate;
		private float nextLateCheck;

		/// <summary>
		/// When the viking started working late, in the world's seconds, or below 0 while it isn't
		/// </summary>
		private double lateSince = -1.0;

		/// <summary>
		/// Whether the viking stopped working late tonight by running in from a fight outside the walls, so it doesn't
		/// start again until its schedule has it waking up or at work (see CityLateWork.StopEnds)
		/// </summary>
		private bool lateStoppedTonight;

		/// <summary>
		/// The Farmers a Farm Guard working late last wrote it works beside (see LogGuardBeside), or "" for none yet
		/// </summary>
		private string guardBeside = "";

		/// <summary>
		/// When a Farm Guard off work next looks at whether a Farmer of its farm works late, to join them (see
		/// CityLateWork.GuardJoinsLate), in Time.time seconds
		/// </summary>
		private float nextGuardJoinCheck;

		/// <summary>
		/// When a city's cook was last seen at its kitchen's work, in Time.time seconds (see CityLateWork.KitchenWorkLeft)
		/// </summary>
		private float kitchenWorkAt = -1000f;

		/// <summary>
		/// How long a viking working late after dark with nothing to do just now stands about before looking again, in
		/// seconds
		/// </summary>
		private const float LateWorkPause = 5f;

		/// <summary>
		/// Works out what a city viking does now, its schedule aside - keeping at work while it's working late, which a
		/// Farmer, Farm Guard, Chef or Baker starts as its work time ends with its work not done (see LateWorkLeft), and
		/// stops once it is or its schedule has it waking up or at work again - or for the night once it runs in from a
		/// fight outside the walls (see RanInAtNight). A Farm Guard off work also joins the Farmers of its farm whenever
		/// one works late (see CityLateWork.GuardJoinsLate). One in the fields stops to eat along the way (see
		/// EatWhileLate)
		/// </summary>
		/// <param name="scheduled">What its schedule has it doing</param>
		/// <returns>What it does</returns>
		private CitySchedule.Activity LateActivity(CitySchedule.Activity scheduled)
		{
			ZDO zdo = nview.GetZDO();
			if (AtKitchenWork())
			{
				kitchenWorkAt = Time.time;
			}
			if (workingLate)
			{
				if (Time.time >= nextLateCheck)
				{
					nextLateCheck = Time.time + CityLateWork.CheckInterval;
					bool workLeft = LateWorkLeft(CityProfessions.Of(zdo));
					if (!CityLateWork.KeepsLate(scheduled, workLeft))
					{
						SetWorkingLate(false);
						LogLateEnd(CityProfessions.Of(zdo), workLeft);
					}
					else
					{
						LogGuardBeside();
						EatWhileLate();
					}
				}
				return(workingLate ? CitySchedule.Activity.Work : scheduled);
			}
			if (lateStoppedTonight && CityLateWork.StopEnds(scheduled))
			{
				lateStoppedTonight = false;
			}
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			if (zdo.GetBool(CityLateWork.WorkingLateKey))
			{
				zdo.Set(CityLateWork.WorkingLateKey, false);
				TestLog.Count("City vikings' late work, by profession and how it ended", CityProfessions.Name(profession) + ", ended unseen");
			}
			if (lastCityActivity == CitySchedule.Activity.Work && scheduled != CitySchedule.Activity.Work && CityLateWork.WorksLate(profession) && CityLateWork.StartsLate(profession, CitySchedule.Activity.Work, scheduled, LateWorkLeft(profession), lateStoppedTonight))
			{
				StartLate(profession);
				Plugin.Log.LogInfo("City: " + LogName() + (CityLateWork.CooksLate(profession) ? " works late to cook while the city is low on food" : " works late to finish the day's plots"));
				LogGuardBeside();
				return(CitySchedule.Activity.Work);
			}
			if (profession != CityProfessions.Profession.FarmGuard || lateStoppedTonight || Time.time < nextGuardJoinCheck)
			{
				return(scheduled);
			}
			nextGuardJoinCheck = Time.time + CityLateWork.GuardJoinInterval;
			if (!CityLateWork.GuardJoinsLate(scheduled, LateFarmersOfFarm(HomeFarm(), out int _).Count > 0))
			{
				return(scheduled);
			}
			StartLate(profession);
			Plugin.Log.LogInfo("City: " + LogName() + " joins the Farmers of its farm working late at " + TestLog.Clock(DayClock.Now()) + ", after its work time ended, from " + scheduled);
			TestLog.Count("Farm Guards joining the Farmers of their farm working late after their work time, by what they left", scheduled.ToString());
			LogGuardBeside();
			return(CitySchedule.Activity.Work);
		}

		/// <summary>
		/// Starts the viking working late, noting when and counting it by profession
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		private void StartLate(CityProfessions.Profession profession)
		{
			SetWorkingLate(true);
			lateSince = ((ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : -1.0);
			nextLateCheck = Time.time + CityLateWork.CheckInterval;
			guardBeside = "";
			TestLog.Count("City vikings working late, by profession", CityProfessions.Name(profession));
		}

		/// <summary>
		/// Writes a Farm Guard working late working beside the Farmers of its farm working late (see LateFarmersOfFarm),
		/// whenever they're others than it last wrote, and counts each time it works late beside them
		/// </summary>
		private void LogGuardBeside()
		{
			if (CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.FarmGuard)
			{
				return;
			}
			List<Character> farmers = LateFarmersOfFarm(HomeFarm(), out int _);
			string beside = string.Join(" and ", farmers.ConvertAll((Character farmer) => TestLog.Name(farmer.m_nview.GetZDO())));
			if (farmers.Count == 0 || beside == guardBeside)
			{
				return;
			}
			if (guardBeside.Length == 0)
			{
				TestLog.Count("Farm Guards working late beside the Farmers of their farm, by how many Farmers", farmers.Count.ToString());
			}
			guardBeside = beside;
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("City: " + LogName() + " works late beside the " + ((farmers.Count == 1) ? "Farmer " : "Farmers ") + beside);
			}
		}

		/// <summary>
		/// Has a viking working late in the fields eat as it would at night while picking a job (see FindNightEatWork),
		/// since its one job in the fields can last the night - first the food it has of its own, where it stands, and
		/// then, wounded with a chest to eat from or with foods that won't last until dawn and food enough to go around,
		/// stopping the job so its next one takes it to the chest, before it goes back out
		/// </summary>
		private void EatWhileLate()
		{
			if (!(job is FarmJob farm) || Time.time < eatAgainAt || EatOwnInCity())
			{
				return;
			}
			bool wounded = (Wounded() && FindFoodChest(false) != null);
			if (!wounded && FindTopUpChest() == null)
			{
				return;
			}
			farm.FinishToEat();
			string why = (wounded ? "wounded" : "foods won't last until dawn");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Farm: " + TestLog.Name(humanoid, "F1") + " stops tending the fields to eat while working late - " + why);
			}
			TestLog.Count("Farm work stopped to eat while working late, by profession and why", CityProfessions.Name(CityProfessions.Of(nview.GetZDO())) + ", " + why);
		}

		/// <summary>
		/// Checks whether a city viking still has the work it works late for - a cook its kitchen's work while the city
		/// is low on food (see CityLateWork.KitchenWorkLeft), a Farmer today's quarter of the fields but for the flax (see
		/// PlantsAnyQuarter and FieldWork), and a Farm Guard the Farmers of its farm working late, or else that quarter (see
		/// CityLateWork.GuardStartsLate and GuardKeepsLate)
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <returns>True when it has</returns>
		private bool LateWorkLeft(CityProfessions.Profession profession)
		{
			if (CityLateWork.CooksLate(profession))
			{
				bool makeOpen = CityWorkOrders.Open(CityWorkOrders.Of(village), profession, CityWorkOrders.Kind.Make);
				return(CityLateWork.KitchenWorkLeft(CityFood.Of(village), makeOpen, Time.time - kitchenWorkAt, AtKitchenWork()));
			}
			if (profession == CityProfessions.Profession.FarmGuard)
			{
				bool farmersLate = (LateFarmersOfFarm(HomeFarm(), out int farmers).Count > 0);
				// Its own work counts only where the Farmers' doesn't decide it
				bool ownWork = ((workingLate ? (farmers == 0) : !farmersLate) && FarmWorkHere(out string _, true));
				return(workingLate ? CityLateWork.GuardKeepsLate(farmers, farmersLate, ownWork) : CityLateWork.GuardStartsLate(farmersLate, ownWork));
			}
			return(FarmWorkHere(out string _, true));
		}

		/// <summary>
		/// Checks whether the viking is at a kitchen's work - cooking, making a meal or fueling an oven
		/// </summary>
		/// <returns>True when it is</returns>
		private bool AtKitchenWork()
		{
			return(job is CookJob || job is MealJob || job is OvenFuelJob);
		}

		/// <summary>
		/// Checks whether the day's over for work at the kitchens and the Plains stations - at dusk and night, unless the
		/// viking is working late
		/// </summary>
		/// <returns>True when it is</returns>
		private bool KitchenDayOver()
		{
			return((IsDusk() || IsNight()) && !workingLate);
		}

		/// <summary>
		/// Works out how fast a city viking goes about its job in the city - running when it got up late (see
		/// CitySchedule.RunsLate), hurrying as its work time ends or it works late (see CityLateWork.HurryPace), and
		/// jogging at a job that has it jog (see Job.Jogs)
		/// </summary>
		/// <returns>The pace</returns>
		private WalkPace CityPace()
		{
			ZDO zdo = nview.GetZDO();
			if (CitySchedule.RunsLateNow(zdo))
			{
				return(WalkPace.Run);
			}
			CitySchedule.Activity? activity = CityActivity();
			WalkPace pace = (activity.HasValue ? CityLateWork.HurryPace(CityProfessions.Of(zdo), workingLate, activity.Value, CitySchedule.UntilPartEndNow(zdo)) : WalkPace.Walk);
			if (pace == WalkPace.Walk && job != null && job.Jogs())
			{
				return(WalkPace.Jog);
			}
			return(pace);
		}

		/// <summary>
		/// Checks whether a city viking has a Farmer within its power's reach (see VikingPowers.Reach) without Yagluth's
		/// power who wants it for work that raises their Farming skill, so the viking uses it for them - a gate guard on
		/// watch for one waiting at a gate for it to open in the morning, so they set out under it, and a Farm Guard for
		/// one tending the fields, whose power has worn off before their work is done
		/// </summary>
		/// <returns>True when it has</returns>
		private bool FarmerWantsPower()
		{
			if (village == null || !village.IsCity())
			{
				return(false);
			}
			bool farmGuard = (CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.FarmGuard);
			if (!farmGuard && !IsGateGuard())
			{
				return(false);
			}
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == humanoid || other.IsDead() || other.m_nview == null || !other.m_nview.IsValid() || Vector3.Distance(other.transform.position, transform.position) > VikingPowers.Reach)
				{
					continue;
				}
				VillageLife farmer = other.GetComponent<VillageLife>();
				if (farmer == null || CityProfessions.Of(other.m_nview.GetZDO()) != CityProfessions.Profession.Farmer || VikingPowers.Under(other, VikingPowers.Yagluth))
				{
					continue;
				}
				if (farmGuard ? (farmer.job is FarmJob) : (farmer.job is GateWaitJob wait && wait.ForOpening))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Starts or stops the viking working late, noting it on its ZDO for the gates and the gate guards
		/// </summary>
		/// <param name="late">True to start</param>
		private void SetWorkingLate(bool late)
		{
			workingLate = late;
			nview.GetZDO().Set(CityLateWork.WorkingLateKey, late);
		}

		/// <summary>
		/// Writes the viking's working late ending - when, after how many game hours and whether its work got done - and
		/// counts it and its hours by profession
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="workLeft">Whether its work wasn't done</param>
		private void LogLateEnd(CityProfessions.Profession profession, bool workLeft)
		{
			string name = CityProfessions.Name(profession);
			string how = CityLateWork.EndName(workLeft);
			string after = "";
			if (lateSince >= 0.0 && ZNet.instance != null)
			{
				double hours = (ZNet.instance.GetTimeSeconds() - lateSince) / System.Math.Max(1L, EnvMan.instance.m_dayLengthSec) * 24.0;
				after = " after " + TestTotals.Format(hours) + " game hours";
				TestLog.Count("Game hours working late, by profession", name, hours);
			}
			lateSince = -1.0;
			Plugin.Log.LogInfo("City: " + LogName() + " stopped working late at " + TestLog.Clock(DayClock.Now()) + after + ", " + how);
			TestLog.Count("City vikings' late work, by profession and how it ended", name + ", " + how);
		}
	}
}
