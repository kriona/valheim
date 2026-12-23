using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's beehives on the Harvest Festival's morning (see CityFestival) - its Brewer, or its first Forager while no
	/// one works as Brewer, takes their honey in one round before joining the others, so no hive fills up before the next
	/// day's round
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The festival's day the viking last looked at the beehives, whether they still have a round for it to make,
		/// whether it has made it, and when it next looks, in Time.time seconds
		/// </summary>
		private int festivalHoneyDay = -1;
		private bool festivalHoneyLeft;
		private bool festivalHoneyDone;
		private float nextFestivalHoneyCheck;

		/// <summary>
		/// Checks whether today is the Harvest Festival in the viking's city - never in a village
		/// </summary>
		/// <returns>True when it is</returns>
		private bool FestivalToday()
		{
			return(CityCelebration.Of(village) == CityCelebration.Stage.Harvest);
		}

		/// <summary>
		/// Checks whether the viking has the city's beehives to go round on the Harvest Festival's morning - in its work
		/// time before CityFestival.FieldsEndHour, until its round is over, while one is due and there's honey it can take,
		/// which it looks at every CityLateWork.CheckInterval seconds
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="scheduled">What its schedule has it doing</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True while it has</returns>
		private bool FestivalHoneyLeft(CityProfessions.Profession profession, CitySchedule.Activity scheduled, float hour)
		{
			if (scheduled != CitySchedule.Activity.Work || hour >= CityFestival.FieldsEndHour || EnvMan.instance == null || (profession != CityProfessions.Profession.Brewer && profession != CityProfessions.Profession.Forager))
			{
				return(false);
			}
			int day = EnvMan.instance.GetDay();
			if (festivalHoneyDay != day)
			{
				festivalHoneyDay = day;
				festivalHoneyLeft = false;
				festivalHoneyDone = false;
				nextFestivalHoneyCheck = 0f;
			}
			if (!festivalHoneyDone && Time.time >= nextFestivalHoneyCheck)
			{
				nextFestivalHoneyCheck = Time.time + CityLateWork.CheckInterval;
				festivalHoneyLeft = (job is HoneyJob || (job is ForageJob forage && forage.TakesHoney) || FestivalHoneyDue(profession));
			}
			return(festivalHoneyLeft);
		}

		/// <summary>
		/// Checks whether a round of the city's beehives is due on the Harvest Festival's morning, with honey the viking
		/// can take - for the Brewer, or for the first Forager while no one works as Brewer
		/// </summary>
		/// <param name="profession">Its profession, Brewer or Forager</param>
		/// <returns>True when it is</returns>
		private bool FestivalHoneyDue(CityProfessions.Profession profession)
		{
			if (profession == CityProfessions.Profession.Forager)
			{
				return(!LeavesHoneyToBrewer() && FirstForager() && FindHive(true) != null);
			}
			CheckHoneyRound();
			return(honeyDue != HoneyDue.None && FindHive() != null);
		}

		/// <summary>
		/// Checks whether the viking is the first of its city's Foragers at home, in the order of their ZDOs, leaving out
		/// any leaving on a quest
		/// </summary>
		/// <returns>True when it is</returns>
		private bool FirstForager()
		{
			List<Character> foragers = new List<Character>();
			foreach (Character other in village.Vikings())
			{
				VillageLife life = other.GetComponent<VillageLife>();
				if (CityProfessions.Of(other.m_nview.GetZDO()) == CityProfessions.Profession.Forager && (other == humanoid || life == null || !(life.job is QuestLeaveJob)))
				{
					foragers.Add(other);
				}
			}
			foragers.Sort(CompareByZDO);
			return(foragers.Count > 0 && foragers[0] == humanoid);
		}

		/// <summary>
		/// Checks whether the viking is at work only for the city's beehives, taking on no other chore, on the Harvest
		/// Festival's morning
		/// </summary>
		/// <returns>True when it is</returns>
		private bool FestivalHoneyOnly()
		{
			return(festivalHoneyLeft && EnvMan.instance != null && festivalHoneyDay == EnvMan.instance.GetDay() && FestivalToday());
		}

		/// <summary>
		/// Gives the viking the rest of the Harvest Festival's day off once its round of the beehives has no more honey it
		/// can take, even with some left in a hive it couldn't get to or had no chest for - but not while it only has to
		/// put away what it carries to take more
		/// </summary>
		private void EndFestivalHoney()
		{
			if (!FestivalHoneyOnly())
			{
				return;
			}
			List<PassedHive> passed = new List<PassedHive>();
			FindHive(false, passed);
			if (passed.Exists((PassedHive hive) => hive.PackFull))
			{
				return;
			}
			festivalHoneyLeft = false;
			festivalHoneyDone = true;
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Honey: " + TestLog.Name(humanoid) + " is done with the beehives for the Harvest Festival at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F2"));
			}
			TestLog.Count("City Harvest Festival honey rounds", CityProfessions.Name(CityProfessions.Of(nview.GetZDO())));
		}

		/// <summary>
		/// Checks whether the viking leaves a chore alone on the Harvest Festival's morning - all but the fields for those
		/// working them (see FestivalCropsOnly), and all but the honey for the one going round the beehives
		/// </summary>
		/// <param name="chore">The chore</param>
		/// <returns>True when it does</returns>
		private bool FestivalSkips(CityChores.Chore chore)
		{
			if (FestivalCropsOnly())
			{
				return(chore != CityChores.Chore.Farm);
			}
			return(FestivalHoneyOnly() && chore != CityChores.Chore.Honey && chore != CityChores.Chore.Forage);
		}
	}
}
