using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Farmer working late to finish the day's plots (see CityLateWork), and the Farm Guards using Yagluth's
	/// power for the Farmers tending the fields
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Whether the viking is working late, and when it next looks at whether the plots are done, in Time.time seconds
		/// </summary>
		private bool workingLate;
		private float nextLateCheck;

		/// <summary>
		/// Works out what a city viking does now, its schedule aside - keeping at work while it's working late, which a
		/// Farmer starts as its work time ends with the day's plots not done, and stops once they are or its schedule has
		/// it waking up or at work again
		/// </summary>
		/// <param name="scheduled">What its schedule has it doing</param>
		/// <returns>What it does</returns>
		private CitySchedule.Activity LateActivity(CitySchedule.Activity scheduled)
		{
			ZDO zdo = nview.GetZDO();
			if (workingLate)
			{
				if (Time.time >= nextLateCheck)
				{
					nextLateCheck = Time.time + CityLateWork.CheckInterval;
					if (!CityLateWork.KeepsLate(scheduled, FarmWorkHere(out string _)))
					{
						SetWorkingLate(false);
						Plugin.Log.LogInfo("City: " + LogName() + " stopped working late at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F2"));
					}
				}
				return(workingLate ? CitySchedule.Activity.Work : scheduled);
			}
			if (zdo.GetBool(CityLateWork.WorkingLateKey))
			{
				zdo.Set(CityLateWork.WorkingLateKey, false);
			}
			if (lastCityActivity != CitySchedule.Activity.Work || scheduled == CitySchedule.Activity.Work || CityProfessions.Of(zdo) != CityProfessions.Profession.Farmer)
			{
				return(scheduled);
			}
			if (!CityLateWork.StartsLate(CityProfessions.Of(zdo), CitySchedule.Activity.Work, scheduled, FarmWorkHere(out string _)))
			{
				return(scheduled);
			}
			SetWorkingLate(true);
			nextLateCheck = Time.time + CityLateWork.CheckInterval;
			Plugin.Log.LogInfo("City: " + LogName() + " works late to finish the day's plots");
			TestLog.Count("City Farmers working late", "started");
			return(CitySchedule.Activity.Work);
		}

		/// <summary>
		/// Checks whether a city's Farm Guard has a Farmer within its power's reach (see VikingPowers.Reach) tending the
		/// fields - work that raises their Farming skill - without Yagluth's power, so the Farm Guard uses it for them
		/// </summary>
		/// <returns>True when it has</returns>
		private bool FarmerWantsPower()
		{
			if (village == null || !village.IsCity() || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.FarmGuard)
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
				if (farmer != null && farmer.job is FarmJob && CityProfessions.Of(other.m_nview.GetZDO()) == CityProfessions.Profession.Farmer && !VikingPowers.Under(other, VikingPowers.Yagluth))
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
	}
}
