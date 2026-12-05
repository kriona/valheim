namespace VikingVillages
{
	/// <summary>
	/// A city viking's day, kept to its profession's schedule (see CitySchedule) - going to bed and getting up when the
	/// schedule says rather than at nightfall and dawn, and gathering at the plaza's fire for the evening at the tavern
	/// until the city has taverns. The rest of its day it does what a village's viking does, for now
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What the viking's schedule had it doing when last looked at, for the log
		/// </summary>
		private CitySchedule.Activity? lastCityActivity;

		/// <summary>
		/// Works out what the viking's schedule has it doing now, when it's one of a city's with a profession, writing a
		/// change to the log
		/// </summary>
		/// <returns>What it's doing, or null for a viking not on a city's schedule</returns>
		private CitySchedule.Activity? CityActivity()
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid() || !CitySchedule.Now(nview.GetZDO(), out CitySchedule.Activity activity))
			{
				return(null);
			}
			if (lastCityActivity != activity)
			{
				if (lastCityActivity.HasValue)
				{
					CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
					Plugin.Log.LogInfo("City: " + LogName() + ", " + CityProfessions.Name(profession) + ", goes from " + lastCityActivity.Value + " to " + activity + " at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F2"));
				}
				lastCityActivity = activity;
			}
			return(activity);
		}

		/// <summary>
		/// Checks whether it's time for the viking to be asleep - when its city's schedule says, or else at night
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool SleepTime()
		{
			CitySchedule.Activity? city = CityActivity();
			return(city.HasValue ? (city.Value == CitySchedule.Activity.Sleep) : IsNight());
		}

		/// <summary>
		/// Checks whether a city viking's schedule has it asleep now while a village's viking would be up - asleep by
		/// day, like the Watch between shifts
		/// </summary>
		/// <returns>True when it does</returns>
		private bool CitySleepsByDay()
		{
			return(!IsNight() && CityActivity() == CitySchedule.Activity.Sleep);
		}

		/// <summary>
		/// Checks whether it's time for the viking to go to bed at night - by its city's schedule, or else at Bedtime
		/// </summary>
		/// <returns>True when it is</returns>
		private bool NightBedtime()
		{
			CitySchedule.Activity? city = CityActivity();
			return(city.HasValue ? (city.Value == CitySchedule.Activity.Sleep) : Bedtime());
		}
	}
}
