using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Farmers in the fields on the Harvest Festival's morning (see CityFestival), harvesting and planting the
	/// onions and barley with one of the city's Adventurers helping each, who takes up Farmer for the day (see
	/// CityDayWork)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The festival's day the viking last looked at whether it works the fields, whether it does - a Farmer or one of
		/// the Adventurers helping them - whether the onions and barley still have work left, and when it next looks, in
		/// Time.time seconds
		/// </summary>
		private int festivalFieldsDay = -1;
		private bool festivalHand;
		private bool festivalFieldsLeft;
		private float nextFestivalFieldsCheck;

		/// <summary>
		/// Checks whether the viking is at work in the fields on the Harvest Festival's morning - a Farmer, or an
		/// Adventurer helping one, in its work time before CityFestival.FieldsEndHour, while today's onions and barley
		/// still have work left, which it looks at every CityLateWork.CheckInterval seconds
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="scheduled">What its schedule has it doing</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True while it is</returns>
		private bool FestivalFieldsLeft(CityProfessions.Profession profession, CitySchedule.Activity scheduled, float hour)
		{
			if (scheduled != CitySchedule.Activity.Work || hour >= CityFestival.FieldsEndHour || EnvMan.instance == null)
			{
				return(false);
			}
			int day = EnvMan.instance.GetDay();
			if (festivalFieldsDay != day)
			{
				festivalFieldsDay = day;
				festivalHand = FestivalHand(profession, day);
				festivalFieldsLeft = festivalHand;
				nextFestivalFieldsCheck = 0f;
			}
			if (!festivalHand)
			{
				return(false);
			}
			if (Time.time >= nextFestivalFieldsCheck)
			{
				nextFestivalFieldsCheck = Time.time + CityLateWork.CheckInterval;
				bool left = FarmWorkHere(out string _);
				if (festivalFieldsLeft && !left)
				{
					Plugin.Log.LogInfo("City: " + LogName() + " is done in the fields for the Harvest Festival at " + hour.ToString("F2"));
					TestLog.Count("City Harvest Festival field hands", "done before " + CityFestival.FieldsEndHour.ToString("F0") + ":00");
				}
				festivalFieldsLeft = left;
			}
			return(festivalFieldsLeft);
		}

		/// <summary>
		/// Checks whether the viking works the fields on the Harvest Festival's morning - every Farmer, and the first
		/// CityFestival.HelpersPerFarmer of the city's Adventurers for each Farmer, in the order of their ZDOs, leaving out
		/// any leaving on a quest. A helping Adventurer takes up Farmer for the day, so it takes on the fields
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="day">The festival's day</param>
		/// <returns>True when it does</returns>
		private bool FestivalHand(CityProfessions.Profession profession, int day)
		{
			if (profession == CityProfessions.Profession.Farmer)
			{
				return(true);
			}
			if (profession != CityProfessions.Profession.Adventurer)
			{
				return(false);
			}
			List<Character> farmers = new List<Character>();
			List<Character> adventurers = new List<Character>();
			foreach (Character other in village.Vikings())
			{
				CityProfessions.Profession otherProfession = CityProfessions.Of(other.m_nview.GetZDO());
				if (otherProfession == CityProfessions.Profession.Farmer)
				{
					farmers.Add(other);
				}
				else if (otherProfession == CityProfessions.Profession.Adventurer)
				{
					VillageLife life = other.GetComponent<VillageLife>();
					if (other == humanoid || life == null || !(life.job is QuestLeaveJob))
					{
						adventurers.Add(other);
					}
				}
			}
			farmers.Sort(CompareByZDO);
			adventurers.Sort(CompareByZDO);
			int helped = CityFestival.FarmerHelped(adventurers.IndexOf(humanoid), farmers.Count);
			if (helped < 0)
			{
				return(false);
			}
			CityDayWork.Set(nview.GetZDO(), CityProfessions.Profession.Farmer, day);
			VillageLife farmer = farmers[helped].GetComponent<VillageLife>();
			Plugin.Log.LogInfo("City: " + LogName() + ", an Adventurer, helps " + ((farmer != null) ? farmer.LogName() : farmers[helped].GetHoverName()) + " in the fields on the Harvest Festival's morning");
			TestLog.Count("City Harvest Festival field hands", "Adventurers helping");
			return(true);
		}

		/// <summary>
		/// Orders two vikings by their ZDOs, so every client puts a city's vikings in the same order
		/// </summary>
		/// <param name="a">The first</param>
		/// <param name="b">The second</param>
		/// <returns>Less than 0 when the first comes first, more than 0 when the second does, 0 for the same ZDO</returns>
		private static int CompareByZDO(Character a, Character b)
		{
			ZDOID first = a.m_nview.GetZDO().m_uid;
			ZDOID second = b.m_nview.GetZDO().m_uid;
			int byUser = first.UserID.CompareTo(second.UserID);
			return((byUser != 0) ? byUser : first.ID.CompareTo(second.ID));
		}

		/// <summary>
		/// Checks whether the viking works only the onions and barley in the fields today, taking on no other chore - a
		/// Farmer, or an Adventurer helping one, on the Harvest Festival's day
		/// </summary>
		/// <returns>True when it does</returns>
		private bool FestivalCropsOnly()
		{
			return(festivalHand && EnvMan.instance != null && festivalFieldsDay == EnvMan.instance.GetDay() && CityCelebration.Of(village) == CityCelebration.Stage.Harvest);
		}

		/// <summary>
		/// Checks whether the viking leaves a spot of the fields alone on the Harvest Festival's morning - one outside the
		/// onion and barley fields (see CityFestival.WorksCrop)
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when it does</returns>
		private bool FestivalLeaves(Vector3 point)
		{
			return(FestivalCropsOnly() && !CityFestival.WorksCrop(CityFields.CropAt(village, point)));
		}
	}
}
