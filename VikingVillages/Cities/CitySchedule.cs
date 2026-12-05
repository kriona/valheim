using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city viking does at each hour of the game's day, by its profession and, for the Watch, its shift (see
	/// CITIES.md's Schedules) - with a viking whose wake-up time isn't fixed getting up a little late each day, which
	/// pushes its morning back but not its evening
	/// </summary>
	internal static class CitySchedule
	{
		/// <summary>
		/// What a city viking does at an hour
		/// </summary>
		internal enum Activity
		{
			Sleep,
			WakeUp,
			Work,
			Free,
			Tavern
		}

		/// <summary>
		/// One part of a day's schedule, from an hour up to the next part's
		/// </summary>
		private struct Part
		{
			public float From;
			public Activity Activity;

			/// <summary>
			/// Makes a part
			/// </summary>
			/// <param name="from">The hour it starts</param>
			/// <param name="activity">What's done in it</param>
			public Part(float from, Activity activity)
			{
				From = from;
				Activity = activity;
			}
		}

		/// <summary>
		/// The day of most professions - waking at 6:00, working 7:00-17:00, free until the tavern at 20:00 and asleep
		/// at 22:00
		/// </summary>
		private static readonly Part[] Usual = { new Part(0f, Activity.Sleep), new Part(6f, Activity.WakeUp), new Part(7f, Activity.Work), new Part(17f, Activity.Free), new Part(20f, Activity.Tavern), new Part(22f, Activity.Sleep) };

		/// <summary>
		/// The day of the Baker, the Chef and the Farmers, who wake at 5:00
		/// </summary>
		private static readonly Part[] Early = { new Part(0f, Activity.Sleep), new Part(5f, Activity.WakeUp), new Part(6f, Activity.Work), new Part(17f, Activity.Free), new Part(20f, Activity.Tavern), new Part(22f, Activity.Sleep) };

		/// <summary>
		/// The Tavernkeepers' day, working the tavern from 17:00 to 2:00
		/// </summary>
		private static readonly Part[] Tavernkeeper = { new Part(0f, Activity.Work), new Part(2f, Activity.Sleep), new Part(10f, Activity.WakeUp), new Part(11f, Activity.Free), new Part(17f, Activity.Work) };

		/// <summary>
		/// The days of the four watch shifts, by Shift
		/// </summary>
		private static readonly Part[][] Watch =
		{
			new[] { new Part(0f, Activity.Work), new Part(12f, Activity.Free), new Part(15.5f, Activity.Sleep), new Part(23.5f, Activity.WakeUp) },
			new[] { new Part(0f, Activity.Sleep), new Part(5.5f, Activity.WakeUp), new Part(6f, Activity.Work), new Part(18f, Activity.Free), new Part(21.5f, Activity.Sleep) },
			new[] { new Part(0f, Activity.Sleep), new Part(8f, Activity.Free), new Part(12f, Activity.Work) },
			new[] { new Part(0f, Activity.Work), new Part(6f, Activity.Free), new Part(9.5f, Activity.Sleep), new Part(17.5f, Activity.WakeUp), new Part(18f, Activity.Work) }
		};

		/// <summary>
		/// The most a viking whose wake-up time isn't fixed gets up late, and the most a Watch viking does, in hours
		/// </summary>
		internal const float LateMost = 0.5f;
		internal const float WatchLateMost = 1f / 6f;

		/// <summary>
		/// Picks a profession's day
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <returns>Its parts</returns>
		private static Part[] DayOf(CityProfessions.Profession profession, CityProfessions.Shift shift)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Watch:
					return(Watch[Mathf.Clamp((int)shift, 0, Watch.Length - 1)]);
				case CityProfessions.Profession.Tavernkeeper:
					return(Tavernkeeper);
				case CityProfessions.Profession.Baker:
				case CityProfessions.Profession.Chef:
				case CityProfessions.Profession.Farmer:
					return(Early);
				default:
					return(Usual);
			}
		}

		/// <summary>
		/// Works out the most a profession gets up late - none for those who wake at a fixed time
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>The most, in hours</returns>
		internal static float LateMostOf(CityProfessions.Profession profession)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Baker:
				case CityProfessions.Profession.Chef:
				case CityProfessions.Profession.Farmer:
					return(0f);
				case CityProfessions.Profession.Watch:
					return(WatchLateMost);
				default:
					return(LateMost);
			}
		}

		/// <summary>
		/// Works out what a profession does at an hour, on time
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>What it does</returns>
		internal static Activity OnTime(CityProfessions.Profession profession, CityProfessions.Shift shift, float hour)
		{
			Part[] day = DayOf(profession, shift);
			hour = Mathf.Repeat(hour, 24f);
			Activity activity = day[0].Activity;
			foreach (Part part in day)
			{
				if (hour >= part.From)
				{
					activity = part.Activity;
				}
			}
			return(activity);
		}

		/// <summary>
		/// Works out what a viking does at an hour, getting up late by so much - its sleep and getting up run late, and the
		/// rest of its morning with them, but the tavern and bedtime keep to the clock, its free time ending early
		/// instead
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="late">How late it got up today, in hours</param>
		/// <returns>What it does</returns>
		internal static Activity At(CityProfessions.Profession profession, CityProfessions.Shift shift, float hour, float late)
		{
			Activity now = OnTime(profession, shift, hour);
			if (late <= 0f || now == Activity.Tavern)
			{
				return(now);
			}
			Activity behind = OnTime(profession, shift, hour - late);
			return((behind == Activity.Sleep || behind == Activity.WakeUp) ? behind : now);
		}

		/// <summary>
		/// Works out how late a viking gets up on a day - the same all day, and different each day
		/// </summary>
		/// <param name="seed">A number of the viking's own</param>
		/// <param name="day">The game's day</param>
		/// <param name="most">The most it can be, in hours</param>
		/// <returns>How late, in hours</returns>
		internal static float Late(int seed, int day, float most)
		{
			unchecked
			{
				uint hash = (uint)seed * 2654435761u ^ (uint)day * 2246822519u;
				hash ^= hash >> 15;
				hash *= 2246822519u;
				hash ^= hash >> 13;
				return((hash % 10000u) / 10000f * most);
			}
		}

		/// <summary>
		/// Works out what a city viking does now
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="activity">What it does</param>
		/// <returns>False for a viking with no profession, or before the game's clock is there</returns>
		internal static bool Now(ZDO zdo, out Activity activity)
		{
			activity = Activity.Free;
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			if (profession == CityProfessions.Profession.None || EnvMan.instance == null)
			{
				return(false);
			}
			float hour = EnvMan.instance.GetDayFraction() * 24f;
			float late = Late(zdo.m_uid.GetHashCode(), EnvMan.instance.GetDay(), LateMostOf(profession));
			activity = At(profession, CityProfessions.ShiftOf(zdo), hour, late);
			return(true);
		}
	}
}
