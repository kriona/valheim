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
		/// fight outside the walls (see RanInAtNight). One in the fields stops to eat along the way (see EatWhileLate)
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
			if (lastCityActivity != CitySchedule.Activity.Work || scheduled == CitySchedule.Activity.Work || !CityLateWork.WorksLate(profession))
			{
				return(scheduled);
			}
			if (!CityLateWork.StartsLate(profession, CitySchedule.Activity.Work, scheduled, LateWorkLeft(profession), lateStoppedTonight))
			{
				return(scheduled);
			}
			SetWorkingLate(true);
			lateSince = ((ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : -1.0);
			nextLateCheck = Time.time + CityLateWork.CheckInterval;
			Plugin.Log.LogInfo("City: " + LogName() + (CityLateWork.CooksLate(profession) ? " works late to cook while the city is low on food" : " works late to finish the day's plots"));
			TestLog.Count("City vikings working late, by profession", CityProfessions.Name(profession));
			return(CitySchedule.Activity.Work);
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
		/// is low on food (see CityLateWork.KitchenWorkLeft), and a Farmer or Farm Guard today's quarter of the fields
		/// (see PlantsAnyQuarter)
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
		/// Checks whether a city viking hurries through its work, running everywhere (see CityLateWork.Hurries)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool HurriesAtWork()
		{
			CitySchedule.Activity? activity = CityActivity();
			if (!activity.HasValue)
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			return(CityLateWork.Hurries(CityProfessions.Of(zdo), workingLate, activity.Value, CitySchedule.UntilPartEndNow(zdo)));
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
