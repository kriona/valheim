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
		/// Needs EnvMan.instance
		/// </summary>
		/// <returns>The time of day, from 0 at midnight to 1</returns>
		public static float Now()
		{
			if (ZNet.instance == null)
			{
				return(EnvMan.instance.GetDayFraction());
			}
			return(EnvMan.instance.RescaleDayFraction(Fraction(ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec)));
		}
	}
}
