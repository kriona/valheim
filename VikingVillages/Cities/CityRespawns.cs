using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// When a city's dead vikings are replaced (see CITIES.md's Deaths) - one who died by day between 6:30 and 7:30 the
	/// next morning, and one who died overnight between 15:30 and 16:30 the next afternoon, never at night, and at most
	/// ArrivalsPerDay a game day
	/// </summary>
	internal static class CityRespawns
	{
		/// <summary>
		/// On a city's anchor, the game day its last new vikings came and how many came that day
		/// </summary>
		public static readonly int ArrivalDayKey = "kriona.VikingVillages.cityArrivalDay".GetStableHashCode();
		public static readonly int ArrivalCountKey = "kriona.VikingVillages.cityArrivalCount".GetStableHashCode();

		/// <summary>
		/// The most new vikings a city gets in a game day
		/// </summary>
		internal const int ArrivalsPerDay = 5;

		/// <summary>
		/// Where 6:00 and 18:00 fall in the game's own day, which runs its daylight from 0.15 to 0.85 of a day's seconds
		/// (see EnvMan.RescaleDayFraction)
		/// </summary>
		internal const double Dawn = 0.15;
		internal const double Dusk = 0.85;

		/// <summary>
		/// The hours a new viking's hour-long window to arrive in starts at - after a death by day the next morning, and
		/// after one overnight the next afternoon
		/// </summary>
		internal const double MorningHour = 6.5;
		internal const double AfternoonHour = 15.5;

		/// <summary>
		/// Works out where an hour of daylight falls in the game's own day
		/// </summary>
		/// <param name="hour">The hour, from 6 to 18</param>
		/// <returns>Its fraction of the day's seconds</returns>
		internal static double AtHour(double hour)
		{
			return(Dawn + (hour / 24.0 - 0.25) / 0.5 * (Dusk - Dawn));
		}

		/// <summary>
		/// Works out when a city's new viking is due for a death - at a time in the hour after MorningHour or
		/// AfternoonHour that the death's own time picks, so each death's stays the same however often it's worked out
		/// </summary>
		/// <param name="death">When the viking died, in game seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>When the new viking is due, in game seconds</returns>
		internal static double DueAt(double death, double dayLength)
		{
			double day = System.Math.Floor(death / dayLength);
			double fraction = death / dayLength - day;
			bool byDay = (fraction >= Dawn && fraction < Dusk);
			double hour = (byDay ? MorningHour : AfternoonHour) + Spread(death);
			return((day + ((byDay || fraction >= Dawn) ? 1.0 : 0.0) + AtHour(hour)) * dayLength);
		}

		/// <summary>
		/// Turns a death's time into a number from 0 up to 1 that looks random but is always the same for the same time
		/// </summary>
		/// <param name="death">When the viking died, in game seconds</param>
		/// <returns>The number</returns>
		internal static double Spread(double death)
		{
			ulong mixed = (ulong)System.BitConverter.DoubleToInt64Bits(death) + 0x9E3779B97F4A7C15UL;
			mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
			mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
			mixed ^= mixed >> 31;
			return((double)(mixed >> 11) / (1UL << 53));
		}

		/// <summary>
		/// Counts how many of a city's waiting deaths are due a new viking now - none at night, and no more than are left
		/// of the day's ArrivalsPerDay
		/// </summary>
		/// <param name="deaths">When each death happened, in game seconds, earliest first</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="now">The time now, in game seconds</param>
		/// <param name="most">The most to count</param>
		/// <param name="arrivedToday">How many new vikings have come today</param>
		/// <returns>How many are due</returns>
		internal static int DueCount(List<double> deaths, double dayLength, double now, int most, int arrivedToday)
		{
			double fraction = now / dayLength - System.Math.Floor(now / dayLength);
			if (fraction < Dawn || fraction >= Dusk)
			{
				return(0);
			}
			int limit = System.Math.Min(most, ArrivalsPerDay - arrivedToday);
			int count = 0;
			while (count < deaths.Count && count < limit && DueAt(deaths[count], dayLength) <= now)
			{
				count++;
			}
			return(count);
		}

		/// <summary>
		/// Counts how many new vikings have come to a city today
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <param name="today">The game's day</param>
		/// <returns>How many</returns>
		internal static int ArrivedOn(ZDO anchor, int today)
		{
			return((anchor.GetInt(ArrivalDayKey, -1) == today) ? anchor.GetInt(ArrivalCountKey) : 0);
		}

		/// <summary>
		/// Notes new vikings that came to a city today
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <param name="today">The game's day</param>
		/// <param name="came">How many came</param>
		internal static void NoteArrived(ZDO anchor, int today, int came)
		{
			anchor.Set(ArrivalCountKey, ArrivedOn(anchor, today) + came);
			anchor.Set(ArrivalDayKey, today);
		}

		/// <summary>
		/// Turns a death's time in ZNet time ticks into game seconds
		/// </summary>
		/// <param name="ticks">The ticks</param>
		/// <returns>The seconds</returns>
		internal static double Seconds(long ticks)
		{
			return((double)ticks / System.TimeSpan.TicksPerSecond);
		}
	}
}
