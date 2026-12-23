namespace VikingVillages
{
	/// <summary>
	/// A city's vikings getting up at 5:00 for a day, as the Farmers do, for a quest leaving that morning through a
	/// portal inside the walls (see CITIES.md's Schedules) - noted on each while the quest waits for the morning (see
	/// VillageQuests.NoteEarlyRise), and kept by its schedule that day (see CitySchedule.KeptBy)
	/// </summary>
	internal static class CityEarlyRise
	{
		/// <summary>
		/// The ZDO key of the game's day a viking gets up early on
		/// </summary>
		internal static readonly int DayKey = "kriona.VikingVillages.cityEarlyRiseDay".GetStableHashCode();

		/// <summary>
		/// Works out the day whose morning a quest waiting to set out leaves in, while those going can still get up early
		/// for it - today before QuestRules.PortalEarliest, and tomorrow once it's too late to set out today
		/// </summary>
		/// <param name="day">The game's day</param>
		/// <param name="dayFraction">How far through the day it is, from 0 at midnight</param>
		/// <returns>The day, or -1 in between, when nobody's morning changes - so a quest picked then wakes no one, and
		/// those already up for one that has left stay up</returns>
		internal static int Morning(int day, float dayFraction)
		{
			if (dayFraction < QuestRules.PortalEarliest)
			{
				return(day);
			}
			return((dayFraction >= QuestRules.StartCutoff) ? day + 1 : -1);
		}

		/// <summary>
		/// Checks whether a viking gets up early on a day
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="day">The game's day</param>
		/// <returns>True when it does</returns>
		internal static bool On(ZDO zdo, int day)
		{
			return(zdo != null && zdo.GetInt(DayKey, -1) == day);
		}

		/// <summary>
		/// Notes whether a viking gets up early on a day, leaving one noted for another day alone when it doesn't
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="day">The game's day</param>
		/// <param name="early">Whether it does</param>
		/// <returns>True when that changed</returns>
		internal static bool Set(ZDO zdo, int day, bool early)
		{
			if (zdo == null || On(zdo, day) == early)
			{
				return(false);
			}
			zdo.Set(DayKey, early ? day : -1);
			return(true);
		}
	}
}
