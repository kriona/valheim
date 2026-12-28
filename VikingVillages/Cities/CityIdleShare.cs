namespace VikingVillages
{
	/// <summary>
	/// How a city's Jarl has shared their work time with no work today between idling and delivering food (see
	/// VillageLife.FindJarlDelivery), so deliveries take up no more than half of it. Each game day starts it over
	/// </summary>
	internal class CityIdleShare
	{
		/// <summary>
		/// The game day the time is counted for, -1 before any is
		/// </summary>
		private int countedDay = -1;

		/// <summary>
		/// The seconds spent today with no work (see WorkdayTally.IsNoWork)
		/// </summary>
		internal double Idle { get; private set; }

		/// <summary>
		/// The seconds spent today delivering food in time that would otherwise be idle
		/// </summary>
		internal double Delivering { get; private set; }

		/// <summary>
		/// Counts time at work, starting over on a new day - time on any other work counts as neither
		/// </summary>
		/// <param name="day">The game day</param>
		/// <param name="noWork">Whether the time had no work</param>
		/// <param name="delivering">Whether it was spent on a delivery made in idle time</param>
		/// <param name="seconds">How long it was, in seconds</param>
		internal void Add(int day, bool noWork, bool delivering, double seconds)
		{
			if (day != countedDay)
			{
				countedDay = day;
				Idle = 0;
				Delivering = 0;
			}
			if (delivering)
			{
				Delivering += seconds;
			}
			else if (noWork)
			{
				Idle += seconds;
			}
		}

		/// <summary>
		/// Checks whether another delivery may start - while less time has gone to deliveries today than to idling, so a
		/// trip may run a little over and the next waits until idling has caught up
		/// </summary>
		/// <param name="day">The game day</param>
		/// <returns>True when it may, false on a day with no time idled yet</returns>
		internal bool Allows(int day)
		{
			return(day == countedDay && Delivering < Idle);
		}
	}
}
