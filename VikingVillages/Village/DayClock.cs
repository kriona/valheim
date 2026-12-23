using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The time of day on the same clock as EnvMan.GetDay - the game's EnvMan.GetDayFraction eases toward the world's
	/// time over about a hundred frames, so for some seconds after midnight it still reads the day before while GetDay
	/// already has the new day
	/// </summary>
	internal static class DayClock
	{
		/// <summary>
		/// Works out how far through its day a moment of the world's time is, before the game rescales it for the sun -
		/// following EnvMan.FixedUpdate
		/// </summary>
		/// <param name="seconds">The world's time, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>How far through the day it is, from 0 at midnight to 1</returns>
		internal static float Fraction(double seconds, long dayLength)
		{
			if (dayLength <= 0L)
			{
				return(0f);
			}
			return(Mathf.Clamp01((float)(seconds * 1000.0 % (dayLength * 1000.0) / 1000.0) / dayLength));
		}

		/// <summary>
		/// Gets the time of day now, rescaled for the sun as EnvMan.GetDayFraction is, but without its easing, so it
		/// starts each day at 0 as EnvMan.GetDay ticks over - or the game's own while there's no world's time to go by.
		/// While the game's tod command holds the time of day, it's that time, so a city's schedule keeps to the sky
		/// shown. Needs EnvMan.instance
		/// </summary>
		/// <returns>The time of day, from 0 at midnight to 1</returns>
		public static float Now()
		{
			if (EnvMan.instance.m_debugTimeOfDay)
			{
				return(EnvMan.instance.m_debugTime);
			}
			if (ZNet.instance == null)
			{
				return(EnvMan.instance.GetDayFraction());
			}
			return(EnvMan.instance.RescaleDayFraction(Fraction(ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec)));
		}

		/// <summary>
		/// Works out how far through its day the world's time is at a time of day on the clock - undoing the game's
		/// rescaling for the sun (see EnvMan.RescaleDayFraction), which gives the clock's 6:00-18:00 the world's middle
		/// 70% of the day and the night hours the rest
		/// </summary>
		/// <param name="clock">The time of day on the clock, from 0 at midnight to 1</param>
		/// <returns>How far through the day the world's time is, from 0 at midnight to 1</returns>
		internal static float Unscaled(float clock)
		{
			if (clock >= 0.25f && clock <= 0.75f)
			{
				return(0.15f + (clock - 0.25f) / 0.5f * 0.7f);
			}
			if (clock < 0.25f)
			{
				return(clock / 0.25f * 0.15f);
			}
			return(0.85f + (clock - 0.75f) / 0.25f * 0.15f);
		}

		/// <summary>
		/// Works out the time of day on the clock from how far through its day the world's time is, as
		/// EnvMan.RescaleDayFraction does - the other way around from Unscaled
		/// </summary>
		/// <param name="world">How far through the day the world's time is, from 0 at midnight to 1</param>
		/// <returns>The time of day on the clock, from 0 at midnight to 1</returns>
		internal static float Scaled(float world)
		{
			if (world >= 0.15f && world <= 0.85f)
			{
				return(0.25f + (world - 0.15f) / 0.7f * 0.5f);
			}
			if (world < 0.15f)
			{
				return(world / 0.15f * 0.25f);
			}
			return(0.75f + (world - 0.85f) / 0.15f * 0.25f);
		}

		/// <summary>
		/// Works out the world's time a number of the clock's hours after a moment (see SecondsUntil)
		/// </summary>
		/// <param name="seconds">The moment, in the world's time in seconds</param>
		/// <param name="hours">How many of the clock's hours later</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>The world's time then, in seconds</returns>
		internal static double Later(double seconds, float hours, long dayLength)
		{
			return(seconds + SecondsUntil(Scaled(Fraction(seconds, dayLength)) * 24f, hours, dayLength));
		}

		/// <summary>
		/// Works out how many seconds pass from an hour on the clock until a number of the clock's hours later - longer
		/// for an hour by day than one by night (see Unscaled)
		/// </summary>
		/// <param name="fromHour">The hour on the clock, from 0 to 24</param>
		/// <param name="hours">How many of the clock's hours later</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>The seconds</returns>
		internal static float SecondsUntil(float fromHour, float hours, float dayLength)
		{
			float from = Mathf.Repeat(fromHour, 24f);
			float to = from + Mathf.Max(0f, hours);
			float days = Mathf.Floor(to / 24f);
			float start = Unscaled(from / 24f);
			float end = days + Unscaled((to - days * 24f) / 24f);
			return((end - start) * dayLength);
		}
	}
}
