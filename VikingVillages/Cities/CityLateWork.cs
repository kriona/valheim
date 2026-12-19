namespace VikingVillages
{
	/// <summary>
	/// A city's Farmers and Farm Guards working late to finish the day's plots (see CITIES.md's Farmer) - one whose work
	/// time ends with the day's quarter of the fields still to harvest or plant keeps at work, skipping free time, the
	/// tavern and sleep, until it's done. At night the gates open for them only as they pass through, as for any viking
	/// (see CityGates.PassingKey), and a guard of the gate nearest a Farmer goes out and keeps guard by them until
	/// they're back in - a Farm Guard guards itself
	/// </summary>
	internal static class CityLateWork
	{
		/// <summary>
		/// On a viking's ZDO, whether it's working late, for the gates and the gate guards
		/// </summary>
		internal static readonly int WorkingLateKey = "kriona.VikingVillages.cityWorkingLate".GetStableHashCode();

		/// <summary>
		/// Seconds between a viking working late's looks at whether the plots are done
		/// </summary>
		internal const float CheckInterval = 30f;

		/// <summary>
		/// Checks whether a viking of a profession works late when the day's plots aren't done - a Farmer or a Farm Guard
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <returns>True when it does</returns>
		internal static bool WorksLate(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.Farmer || profession == CityProfessions.Profession.FarmGuard);
		}

		/// <summary>
		/// Checks whether a viking starts working late, as its schedule takes it off work - one who works late (see
		/// WorksLate) whose plots aren't done, going to free time, the tavern or sleep
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="was">What its schedule had it doing</param>
		/// <param name="now">What its schedule has it doing now</param>
		/// <param name="plotsLeft">Whether the day's plots still have work left</param>
		/// <returns>True when it does</returns>
		internal static bool StartsLate(CityProfessions.Profession profession, CitySchedule.Activity was, CitySchedule.Activity now, bool plotsLeft)
		{
			return(WorksLate(profession) && was == CitySchedule.Activity.Work && OffWork(now) && plotsLeft);
		}

		/// <summary>
		/// Checks whether a viking working late keeps at it - until the plots are done, or its schedule has it waking up
		/// or at work again
		/// </summary>
		/// <param name="now">What its schedule has it doing now</param>
		/// <param name="plotsLeft">Whether the day's plots still have work left</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsLate(CitySchedule.Activity now, bool plotsLeft)
		{
			return(OffWork(now) && plotsLeft);
		}

		/// <summary>
		/// Checks whether a viking working late takes on a chore - only the fields, and taking in the farm's drops
		/// </summary>
		/// <param name="chore">The chore</param>
		/// <returns>True when it does</returns>
		internal static bool LateChore(CityChores.Chore chore)
		{
			return(chore == CityChores.Chore.Farm || chore == CityChores.Chore.FarmDrops);
		}

		/// <summary>
		/// Finds the gate a gate guard's role is at (see CityWatch) - each gate has 2 places
		/// </summary>
		/// <param name="roleIndex">The role's index</param>
		/// <returns>The gate's index</returns>
		internal static int GateOf(int roleIndex)
		{
			return(roleIndex / 2);
		}

		/// <summary>
		/// Checks whether a schedule's part is time off work - free time, the tavern or sleep
		/// </summary>
		/// <param name="activity">The part</param>
		/// <returns>True when it is</returns>
		private static bool OffWork(CitySchedule.Activity activity)
		{
			return(activity == CitySchedule.Activity.Free || activity == CitySchedule.Activity.Tavern || activity == CitySchedule.Activity.Sleep);
		}
	}
}
