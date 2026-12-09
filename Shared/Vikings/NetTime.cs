using System;

namespace Kriona.Vikings
{
	/// <summary>
	/// The network time every client shares, which the times both mods save in ZDOs are measured in
	/// </summary>
	internal static class NetTime
	{
		/// <summary>
		/// The network time all clients share
		/// </summary>
		/// <returns>The time in ticks, or 0 outside a world</returns>
		public static long Now()
		{
			return((ZNet.instance != null) ? ZNet.instance.GetTime().Ticks : 0L);
		}

		/// <summary>
		/// Converts seconds to ticks
		/// </summary>
		/// <param name="seconds">The seconds</param>
		/// <returns>The ticks</returns>
		public static long Ticks(float seconds)
		{
			return((long)(seconds * TimeSpan.TicksPerSecond));
		}

		/// <summary>
		/// Works out a time some seconds before another, kept at 1 tick or later - the game turns the times it saves in
		/// ZDOs into a DateTime, which throws on a time before 0, and Plant and Fermenter read a time of 0 as unset, so
		/// when the clock hasn't run that long it comes out at the clock's start
		/// </summary>
		/// <param name="now">The time to count back from, in ticks</param>
		/// <param name="seconds">How many seconds before it</param>
		/// <returns>The time in ticks, at least 1</returns>
		public static long Before(long now, float seconds)
		{
			return(Math.Max(1L, now - Ticks(seconds)));
		}
	}
}
