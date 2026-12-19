using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's PC viking taking up a needed profession for the day once its own work has run out (see CityDayWork)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between a viking's looks for a profession to take up while there's none it's needed in
		/// </summary>
		private const float DayWorkInterval = 60f;

		/// <summary>
		/// When the viking next looks for a profession to take up, in Time.time seconds, and the profession it's trying
		/// while it looks, or None
		/// </summary>
		private float nextDayWorkLook;
		private CityProfessions.Profession dayWorkTrial = CityProfessions.Profession.None;

		/// <summary>
		/// Finds work for a city's PC viking whose own work has run out, in its work time - the work of the profession it
		/// took up for the day, or, until it has one, of the first in its list (see CityDayWork.Candidates), those the
		/// city has work orders open for first, and while its food is low those its hunts and forages need (see
		/// CityDayWork.OrdersFirst and CityNeeds.QuestWork), with one of its
		/// chores for it now, which it then keeps until the day ends. Its own work found none a moment before, so only the
		/// profession's chores are looked for while it tries one (see FindOwnWork)
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job FindDayWork()
		{
			if (village == null || !village.IsCity() || dayWorkTrial != CityProfessions.Profession.None || EnvMan.instance == null || Peaceful())
			{
				return(null);
			}
			CitySchedule.Activity? activity = CityActivity();
			if (!activity.HasValue || activity.Value != CitySchedule.Activity.Work)
			{
				return(null);
			}
			ZDO zdo = nview.GetZDO();
			int day = EnvMan.instance.GetDay();
			if (CityDayWork.Of(zdo, day) != CityProfessions.Profession.None || Time.time < nextDayWorkLook)
			{
				return(null);
			}
			nextDayWorkLook = Time.time + DayWorkInterval;
			bool veryLow = (CityFood.Of(village) == CityFood.Level.VeryLow);
			CityLedger ledger = CityLedger.Of(village);
			List<CityWorkOrders.Order> orders = ((ledger != null) ? ledger.Orders() : new List<CityWorkOrders.Order>());
			CityProfessions.Profession[] candidates = CityDayWork.Candidates(CityProfessions.Of(zdo), Peaceful(), veryLow, zdo.m_uid.GetHashCode(), day);
			candidates = CityDayWork.OrdersFirst(candidates, (CityProfessions.Profession profession) => CityWorkOrders.Open(orders, profession, null) || CityNeeds.QuestWork(ledger, profession));
			foreach (CityProfessions.Profession profession in candidates)
			{
				dayWorkTrial = profession;
				Job work;
				long start = PerfLog.Start();
				try
				{
					work = FindOwnWork();
				}
				finally
				{
					dayWorkTrial = CityProfessions.Profession.None;
				}
				// The section's name is only worked out while a run times it
				if (start != 0L)
				{
					PerfLog.End(PerfLog.FindGroup, "day work tried: " + CityProfessions.Name(profession), start);
				}
				if (work != null)
				{
					CityDayWork.Set(zdo, profession, day);
					Plugin.Log.LogInfo("City: " + LogName() + ", " + CityProfessions.NameWithArticle(CityProfessions.Of(zdo)) +", took up " + CityProfessions.Name(profession) + " for day " + day);
					TestLog.Count("City professions taken up for the day", CityProfessions.Name(profession));
					return(work);
				}
			}
			return(null);
		}

		/// <summary>
		/// Gets the profession the viking works at beside its own today - the one it's trying while it looks for one to
		/// take up, or the one it took up for the day
		/// </summary>
		/// <returns>The profession, or None</returns>
		private CityProfessions.Profession DayProfession()
		{
			if (dayWorkTrial != CityProfessions.Profession.None)
			{
				return(dayWorkTrial);
			}
			return((EnvMan.instance != null) ? CityDayWork.Of(nview.GetZDO(), EnvMan.instance.GetDay()) : CityProfessions.Profession.None);
		}

		/// <summary>
		/// Gets the profession whose range keeps the viking's jobs (see CityRange) - the wider of its own and the one it
		/// works at today (see CityDayWork.RangeOf)
		/// </summary>
		/// <returns>The profession</returns>
		private CityProfessions.Profession RangeProfession()
		{
			return(CityDayWork.RangeOf(CityProfessions.Of(nview.GetZDO()), DayProfession()));
		}
	}
}
