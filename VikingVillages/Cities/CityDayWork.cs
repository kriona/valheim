using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// A city's PC vikings taking up a needed profession for the day (see CITIES.md's Free Time) - one whose own work
	/// has run out tries the professions the city may need, those it has work orders open for first (see
	/// CityWorkOrders), in an order of its own each day, and keeps the first with
	/// work for it until the day ends, beside its own. When food is very low, an Adventurer takes up only Hunter or
	/// Farmer
	/// </summary>
	internal static class CityDayWork
	{
		/// <summary>
		/// The ZDO keys a viking's day profession is kept in - the profession plus one, and the day it was taken up
		/// </summary>
		internal static readonly int ProfessionKey = "kriona.VikingVillages.cityDayProfession".GetStableHashCode();
		internal static readonly int DayKey = "kriona.VikingVillages.cityDayProfessionDay".GetStableHashCode();

		/// <summary>
		/// The PC professions whose work comes and goes, so a viking of one may take up another for the day
		/// </summary>
		private static readonly CityProfessions.Profession[] Takers =
		{
			CityProfessions.Profession.Adventurer,
			CityProfessions.Profession.Hunter,
			CityProfessions.Profession.Woodcutter,
			CityProfessions.Profession.Forager
		};

		/// <summary>
		/// The professions a viking may take up for the day, and those an Adventurer takes up when food is very low, which a
		/// Forager or Woodcutter tries first then
		/// </summary>
		private static readonly CityProfessions.Profession[] Needed =
		{
			CityProfessions.Profession.Hunter,
			CityProfessions.Profession.Forager,
			CityProfessions.Profession.Farmer,
			CityProfessions.Profession.Woodcutter,
			CityProfessions.Profession.MaintenanceWorker
		};
		private static readonly CityProfessions.Profession[] FoodFirst =
		{
			CityProfessions.Profession.Hunter,
			CityProfessions.Profession.Farmer
		};

		/// <summary>
		/// Lists the professions a viking tries taking up for the day, in the order it tries them - none for an NPC
		/// viking or a profession whose work doesn't come and go, only Hunter then Farmer for an Adventurer when food is
		/// very low, and otherwise every needed profession but its own, in an order of its own that day, with Hunter then
		/// Farmer first for a Forager or Woodcutter when food is very low
		/// </summary>
		/// <param name="own">The viking's own profession</param>
		/// <param name="npc">True for an NPC viking</param>
		/// <param name="veryLow">True when the city's food is very low</param>
		/// <param name="seed">A number of the viking's own</param>
		/// <param name="day">The day</param>
		/// <returns>The professions</returns>
		internal static CityProfessions.Profession[] Candidates(CityProfessions.Profession own, bool npc, bool veryLow, int seed, int day)
		{
			if (npc || System.Array.IndexOf(Takers, own) < 0)
			{
				return(new CityProfessions.Profession[0]);
			}
			if (veryLow && own == CityProfessions.Profession.Adventurer)
			{
				return((CityProfessions.Profession[])FoodFirst.Clone());
			}
			CityProfessions.Profession[] order = System.Array.FindAll(Needed, (CityProfessions.Profession profession) => profession != own);
			uint hash = (uint)seed * 2654435761u ^ (uint)day * 2246822519u;
			for (int i = order.Length - 1; i > 0; i--)
			{
				hash ^= hash >> 15;
				hash *= 2246822519u;
				hash ^= hash >> 13;
				int j = (int)(hash % (uint)(i + 1));
				CityProfessions.Profession swap = order[i];
				order[i] = order[j];
				order[j] = swap;
			}
			if (veryLow && (own == CityProfessions.Profession.Forager || own == CityProfessions.Profession.Woodcutter))
			{
				List<CityProfessions.Profession> food = new List<CityProfessions.Profession>(FoodFirst);
				food.AddRange(System.Array.FindAll(order, (CityProfessions.Profession profession) => System.Array.IndexOf(FoodFirst, profession) < 0));
				return(food.ToArray());
			}
			return(order);
		}

		/// <summary>
		/// Puts the professions the city has work orders open for first (see CityWorkOrders), keeping the order of each
		/// group, so a viking takes up the work the city needs done before the rest
		/// </summary>
		/// <param name="order">The professions in the order the viking tries them (see Candidates)</param>
		/// <param name="ordered">Checks whether the city has an order open for a profession</param>
		/// <returns>The professions, in their new order</returns>
		internal static CityProfessions.Profession[] OrdersFirst(CityProfessions.Profession[] order, System.Predicate<CityProfessions.Profession> ordered)
		{
			List<CityProfessions.Profession> first = new List<CityProfessions.Profession>();
			List<CityProfessions.Profession> rest = new List<CityProfessions.Profession>();
			foreach (CityProfessions.Profession profession in order)
			{
				(ordered(profession) ? first : rest).Add(profession);
			}
			first.AddRange(rest);
			return(first.ToArray());
		}

		/// <summary>
		/// Reads the profession a viking took up for a day
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="day">The day</param>
		/// <returns>The profession, or None when it took none up that day</returns>
		internal static CityProfessions.Profession Of(ZDO zdo, int day)
		{
			int kept = ((zdo != null && zdo.GetInt(DayKey, -1) == day) ? zdo.GetInt(ProfessionKey, 0) : 0);
			return((kept > 0) ? (CityProfessions.Profession)(kept - 1) : CityProfessions.Profession.None);
		}

		/// <summary>
		/// Keeps the profession a viking took up for a day
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="profession">The profession</param>
		/// <param name="day">The day</param>
		internal static void Set(ZDO zdo, CityProfessions.Profession profession, int day)
		{
			zdo.Set(ProfessionKey, (int)profession + 1);
			zdo.Set(DayKey, day);
		}

		/// <summary>
		/// Picks the wider of two professions' ranges (see CityRange), so a viking working at another profession for the
		/// day goes where either takes it
		/// </summary>
		/// <param name="own">The viking's own profession</param>
		/// <param name="day">The profession it took up for the day, or None</param>
		/// <returns>The profession whose range is wider, its own on a tie</returns>
		internal static CityProfessions.Profession RangeOf(CityProfessions.Profession own, CityProfessions.Profession day)
		{
			if (day == CityProfessions.Profession.None)
			{
				return(own);
			}
			return((CityRange.Of(day) > CityRange.Of(own)) ? day : own);
		}
	}
}
