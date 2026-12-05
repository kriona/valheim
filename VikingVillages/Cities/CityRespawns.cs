using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// When a city's dead vikings are replaced (see CITIES.md's Deaths) - one who died by day at 6:00 the next morning,
	/// as the gates open, and one who died overnight at the next 16:00, never at night, and at most ArrivalsPerDay a
	/// game day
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
		/// Where 6:00, 16:00 and 18:00 fall in the game's own day, which runs its daylight from 0.15 to 0.85 of a day's
		/// seconds (see EnvMan.RescaleDayFraction)
		/// </summary>
		internal const double Dawn = 0.15;
		internal const double Afternoon = 0.15 + (16.0 / 24.0 - 0.25) / 0.5 * 0.7;
		internal const double Dusk = 0.85;

		/// <summary>
		/// Works out when a city's new viking is due for a death
		/// </summary>
		/// <param name="death">When the viking died, in game seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>When the new viking is due, in game seconds</returns>
		internal static double DueAt(double death, double dayLength)
		{
			double day = System.Math.Floor(death / dayLength);
			double fraction = death / dayLength - day;
			if (fraction >= Dawn && fraction < Dusk)
			{
				return((day + 1.0 + Dawn) * dayLength);
			}
			return((day + ((fraction < Dawn) ? 0.0 : 1.0) + Afternoon) * dayLength);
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
