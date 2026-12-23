using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules a village's events go by - whether an event's roll for a day has it happen, when one is off its cooldown, the time of day
	/// it starts at, and the biomes it happens in (see VillageEvents)
	/// </summary>
	internal static class EventRules
	{
		/// <summary>
		/// Checks whether an event's own roll for a day lands within its chance, so it happens that day
		/// </summary>
		/// <param name="chance">The event's chance, from 0 to 1</param>
		/// <param name="roll">A random number from 0 to 1, rolled for that event alone</param>
		/// <returns>True when it happens</returns>
		internal static bool Happens(float chance, float roll)
		{
			return(roll < chance);
		}

		/// <summary>
		/// Words an event's roll for the debug text and the log - the roll and the chance it had to come in under, both
		/// as percentages, the roll to a tenth so one just past the chance doesn't read as the same number
		/// </summary>
		/// <param name="name">The event's name</param>
		/// <param name="chance">The event's chance, from 0 to 1</param>
		/// <param name="roll">The roll, from 0 to 1</param>
		/// <returns>The words, like "Traveling Viking 47.0% (needed under 10%)"</returns>
		internal static string DescribeRoll(string name, float chance, float roll)
		{
			return(name + " " + (roll * 100f).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "% (needed under " + (chance * 100f).ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + "%)");
		}

		/// <summary>
		/// Checks whether an event is off its cooldown on a day - it has never started, or its cooldown has run since the
		/// day it last did
		/// </summary>
		/// <param name="lastDay">The day it last started, or -1 when it never has</param>
		/// <param name="cooldownDays">How many days its cooldown lasts, counting the day it starts</param>
		/// <param name="today">The day</param>
		/// <returns>True when it can happen that day</returns>
		internal static bool OffCooldown(long lastDay, int cooldownDays, long today)
		{
			return(lastDay < 0L || today - lastDay >= cooldownDays);
		}

		/// <summary>
		/// Picks the time of day an event starts at - at random from the start of its window, or from now when that has
		/// passed, to the window's end
		/// </summary>
		/// <param name="now">The time of day now, from 0 at midnight to 1</param>
		/// <param name="windowStart">The time of day its window opens</param>
		/// <param name="windowEnd">The time of day its window closes</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The time of day, or -1 when the window has closed</returns>
		internal static float StartAt(float now, float windowStart, float windowEnd, float roll)
		{
			float from = Mathf.Max(now, windowStart);
			if (from >= windowEnd)
			{
				return(-1f);
			}
			return(Mathf.Lerp(from, windowEnd, roll));
		}

		/// <summary>
		/// Checks whether an event is due to start at a check - its time has come, or it was set from the console to
		/// start at once. A time StartAt picks is never past its window's end, so an event is always due at the first
		/// check after its window closes, and gets a try then before it's missed
		/// </summary>
		/// <param name="now">The time of day now, from 0 at midnight to 1</param>
		/// <param name="at">The time of day it starts at</param>
		/// <param name="forced">Whether it was set from the console</param>
		/// <returns>True when it's due</returns>
		internal static bool Due(float now, float at, bool forced)
		{
			return(forced || now >= at);
		}

		/// <summary>
		/// Works out when visitors arriving at a time leave - at a time of the day they arrive, or some game hours after
		/// they arrive when that's later
		/// </summary>
		/// <param name="now">When they arrive, in world seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="leaveFraction">The time of day on the clock they leave, from 0 at midnight to 1</param>
		/// <param name="stayAtLeastHours">How many game hours they stay at least</param>
		/// <returns>When they leave, in world seconds</returns>
		internal static double LeaveAt(double now, long dayLength, float leaveFraction, float stayAtLeastHours)
		{
			if (dayLength <= 0)
			{
				return(now);
			}
			double leave = (System.Math.Floor(now / dayLength) + DayClock.Unscaled(leaveFraction)) * dayLength;
			return(System.Math.Max(leave, DayClock.Later(now, stayAtLeastHours, dayLength)));
		}

		/// <summary>
		/// How far apart a city's guests arrive, and leave, at least - half a game hour, as a fraction of the day
		/// </summary>
		internal const float ArrivalGap = 0.5f / 24f;

		/// <summary>
		/// Checks whether an event can start now without arriving with the last one - none has started yet today, or the
		/// last started at least a gap ago
		/// </summary>
		/// <param name="lastStart">The time of day the last started, or -1 when none has</param>
		/// <param name="now">The time of day now, from 0 at midnight to 1</param>
		/// <param name="gap">The gap, as a fraction of the day</param>
		/// <returns>True when it can</returns>
		internal static bool Staggered(float lastStart, float now, float gap)
		{
			return(lastStart < 0f || now - lastStart >= gap);
		}

		/// <summary>
		/// Moves a guest's time to leave later until it's at least a gap from every other guest's of the same place, so
		/// none leave together
		/// </summary>
		/// <param name="leaveAt">When it would leave, in ticks</param>
		/// <param name="others">When the others leave, in ticks</param>
		/// <param name="gap">The gap, in ticks</param>
		/// <returns>When it leaves, in ticks</returns>
		internal static long StaggerLeave(long leaveAt, List<long> others, long gap)
		{
			List<long> sorted = new List<long>(others);
			sorted.Sort();
			foreach (long other in sorted)
			{
				if (leaveAt > other - gap && leaveAt < other + gap)
				{
					leaveAt = other + gap;
				}
			}
			return(leaveAt);
		}

		/// <summary>
		/// Checks whether a village's biome is one an event happens in
		/// </summary>
		/// <param name="biome">The village's biome, by its index in VikingGear's tables</param>
		/// <param name="easiest">The easiest biome it happens in</param>
		/// <param name="hardest">The hardest biome it happens in</param>
		/// <returns>True when it is</returns>
		internal static bool InBiomes(int biome, int easiest, int hardest)
		{
			return(biome >= easiest && biome <= hardest);
		}

		/// <summary>
		/// Gets the biome a visitor's event picked for them to come from on an earlier try today, kept for every try until
		/// they come, so one held back on the road doesn't pick again and come through a city's portal instead - picking
		/// again on each try would favor whichever way in is clear
		/// </summary>
		/// <param name="origin">The biome kept, by its index in VikingGear's tables, or -1 for none</param>
		/// <param name="day">The day it was picked on</param>
		/// <param name="today">Today</param>
		/// <returns>The biome, or -1 when none was picked today</returns>
		internal static int HeldOrigin(int origin, long day, long today)
		{
			return((origin >= 0 && day == today) ? origin : -1);
		}

		/// <summary>
		/// Writes a time of day the way a clock shows it, for the debug text
		/// </summary>
		/// <param name="fraction">The time of day, from 0 at midnight to 1</param>
		/// <returns>The hours and minutes, like "14:05"</returns>
		internal static string Clock(float fraction)
		{
			int minutes = Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(fraction, 1f) * 24f * 60f), 0, 24 * 60 - 1);
			return((minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00"));
		}
	}
}
