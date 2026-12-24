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
		/// The profession whose chores the viking helps with while it waits for a hunt to set out (see
		/// CityDayWork.HelpsWaiting), or None, and the last one the log noted it helping at since it took up Hunter
		/// </summary>
		private CityProfessions.Profession waitingWork = CityProfessions.Profession.None;
		private CityProfessions.Profession waitingWorkNoted = CityProfessions.Profession.None;

		/// <summary>
		/// Finds work for a city's PC viking whose own work has run out, in its work time - the work of the profession it
		/// took up for the day, or, until it has one, of the first in its list (see CityDayWork.Candidates), while the
		/// city's food is low those its hunts and forages need first, then those it has work orders open for (see
		/// CityDayWork.OrdersFirst and CityNeeds.QuestWork), with one of its
		/// chores for it now, which it then keeps until the day ends. Its own work found none a moment before, so only the
		/// profession's chores are looked for while it tries one (see FindOwnWork). An Adventurer takes up Hunter with no
		/// chore for it when food is very low and the city needs a hunt (see CityDayWork.TakesUpHunt), and helps with
		/// other chores until the hunt sets out (see FindWaitingWork). A Woodcutter takes up none while the city's next
		/// quest for wood can still go that day (see CityDayWork.WaitsForTrees), and a Forager taking the honey on the
		/// Harvest Festival's morning none (see FestivalHoneyOnly)
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job FindDayWork()
		{
			if (village == null || !village.IsCity() || dayWorkTrial != CityProfessions.Profession.None || EnvMan.instance == null || Peaceful() || FestivalHoneyOnly())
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
			CityProfessions.Profession own = CityProfessions.Of(zdo);
			CityProfessions.Profession taken = CityDayWork.Of(zdo, day);
			CityProfessions.Profession[] helps = CityDayWork.HelpsWaiting(own, taken);
			if ((taken != CityProfessions.Profession.None && helps.Length == 0) || Time.time < nextDayWorkLook)
			{
				return(null);
			}
			nextDayWorkLook = Time.time + DayWorkInterval;
			if (helps.Length > 0)
			{
				return(FindWaitingWork(helps));
			}
			bool veryLow = (CityFood.Of(village) == CityFood.Level.VeryLow);
			CityLedger ledger = CityLedger.Of(village);
			if (CityDayWork.WaitsForTrees(own, CityNeeds.WantsWood(ledger), EnvMan.instance.GetDayFraction()))
			{
				return(null);
			}
			List<CityWorkOrders.Order> orders = ((ledger != null) ? ledger.Orders() : new List<CityWorkOrders.Order>());
			CityProfessions.Profession[] candidates = CityDayWork.Candidates(own, Peaceful(), veryLow, zdo.m_uid.GetHashCode(), day, CityNeeds.FarmFirst(ledger));
			// One putting food first goes by what the city is shortest of instead
			if (!CityDayWork.PutsFoodFirst(own, veryLow))
			{
				candidates = CityDayWork.OrdersFirst(candidates, (CityProfessions.Profession profession) => CityNeeds.QuestWork(ledger, profession), (CityProfessions.Profession profession) => CityWorkOrders.Open(orders, profession, null));
			}
			foreach (CityProfessions.Profession profession in candidates)
			{
				bool hunts = CityDayWork.TakesUpHunt(own, profession, veryLow, CityNeeds.HuntMeat(ledger));
				Job work = (hunts ? null : TryDayWork(profession));
				if (hunts || work != null)
				{
					CityDayWork.Set(zdo, profession, day);
					Plugin.Log.LogInfo("City: " + LogName() + ", " + CityProfessions.NameWithArticle(own) + ", took up " + CityProfessions.Name(profession) + " for day " + day + (hunts ? ", to go on the city's hunts" : ""));
					TestLog.Count("City professions taken up for the day", CityProfessions.Name(profession));
					waitingWorkNoted = CityProfessions.Profession.None;
					return(hunts ? FindWaitingWork(CityDayWork.HelpsWaiting(own, profession)) : work);
				}
			}
			return(null);
		}

		/// <summary>
		/// Looks for one of a profession's chores for the viking, as if it worked at that profession today
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>The job, or null when it has none for it now</returns>
		private Job TryDayWork(CityProfessions.Profession profession)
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
			return(work);
		}

		/// <summary>
		/// Finds work for a viking waiting for a hunt to set out - one of the chores of the first profession it helps at
		/// that has any for it now, which it goes on with until they run out, it looks again (see LookAgainWaiting) or the
		/// hunt calls it away
		/// </summary>
		/// <param name="helps">The professions it helps at, in the order it tries them (see CityDayWork.HelpsWaiting)</param>
		/// <returns>The job, or null when none of them has any</returns>
		private Job FindWaitingWork(CityProfessions.Profession[] helps)
		{
			waitingWork = CityProfessions.Profession.None;
			foreach (CityProfessions.Profession profession in helps)
			{
				Job work = TryDayWork(profession);
				if (work != null)
				{
					waitingWork = profession;
					if (profession != waitingWorkNoted)
					{
						waitingWorkNoted = profession;
						Plugin.Log.LogInfo("City: " + LogName() + " helps as " + CityProfessions.NameWithArticle(profession) + " while waiting for a hunt");
						TestLog.Count("City professions helped at while waiting for a hunt", CityProfessions.Name(profession));
					}
					return(work);
				}
			}
			return(null);
		}

		/// <summary>
		/// Has a viking helping out while it waits for a hunt pick what it helps at again every DayWorkInterval seconds,
		/// between jobs - the Maintenance Worker's chores seldom run out, and the fields come first once they have work
		/// for it
		/// </summary>
		private void LookAgainWaiting()
		{
			if (waitingWork != CityProfessions.Profession.None && Time.time >= nextDayWorkLook)
			{
				waitingWork = CityProfessions.Profession.None;
			}
		}

		/// <summary>
		/// Gets the profession the viking works at beside its own today - the one it's trying while it looks for one to
		/// take up, or the one it took up for the day, or while it waits for a hunt the one it helps at (see
		/// FindWaitingWork)
		/// </summary>
		/// <returns>The profession, or None</returns>
		private CityProfessions.Profession DayProfession()
		{
			if (dayWorkTrial != CityProfessions.Profession.None)
			{
				return(dayWorkTrial);
			}
			CityProfessions.Profession taken = ((EnvMan.instance != null) ? CityDayWork.Of(nview.GetZDO(), EnvMan.instance.GetDay()) : CityProfessions.Profession.None);
			return((taken == CityProfessions.Profession.Hunter && waitingWork != CityProfessions.Profession.None) ? waitingWork : taken);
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
