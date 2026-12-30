using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city viking does at each hour of the game's day, by its profession and, for the Watch, its shift (see
	/// CITIES.md's Schedules) - with a viking whose wake-up time isn't fixed getting up a little late each day, which
	/// pushes its morning back but not its evening, unless it gets up early for a quest (see CityEarlyRise)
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
			Tavern,
			Celebrate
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
		/// The day of most professions - waking at 6:00, working 7:00-17:00, at the tavern until 22:00 and then asleep
		/// </summary>
		private static readonly Part[] Usual = { new Part(0f, Activity.Sleep), new Part(6f, Activity.WakeUp), new Part(7f, Activity.Work), new Part(17f, Activity.Tavern), new Part(22f, Activity.Sleep) };

		/// <summary>
		/// The day of the Baker, the Chef, the Farmers and the Weaver, who wake at 5:00 - the Farmers and the Weaver to be
		/// out at the fields as the gates open at 6:00 (see CityGateWait)
		/// </summary>
		private static readonly Part[] Early = { new Part(0f, Activity.Sleep), new Part(5f, Activity.WakeUp), new Part(6f, Activity.Work), new Part(17f, Activity.Tavern), new Part(22f, Activity.Sleep) };

		/// <summary>
		/// When the Tavernkeepers start work, an hour ahead of the evening's gathering so they're in their taverns as it
		/// starts, and how long into a gathering they wait for its crowd (see TavernkeeperWaits), in hours
		/// </summary>
		internal const float TavernOpens = 16f;
		private const float CrowdWait = 1f;

		/// <summary>
		/// The Tavernkeepers' day, working the tavern from TavernOpens to 2:00
		/// </summary>
		private static readonly Part[] Tavernkeeper = { new Part(0f, Activity.Work), new Part(2f, Activity.Sleep), new Part(10f, Activity.WakeUp), new Part(11f, Activity.Free), new Part(TavernOpens, Activity.Work) };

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
				case CityProfessions.Profession.Weaver:
					return(Early);
				default:
					return(RisesEarly(profession) ? Early : Usual);
			}
		}

		/// <summary>
		/// Checks whether an added profession's mod has it up at 5:00
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True when it does, false for one of the city's own</returns>
		private static bool RisesEarly(CityProfessions.Profession profession)
		{
			AddedProfessions.Entry added = AddedProfessions.All.Of(profession);
			return(added != null && added.RisesEarly);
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
				case CityProfessions.Profession.Weaver:
					return(0f);
				case CityProfessions.Profession.Watch:
					return(WatchLateMost);
				default:
					return(RisesEarly(profession) ? 0f : LateMost);
			}
		}

		/// <summary>
		/// Checks whether a profession is up by 5:00 on a day its vikings get up early (see CityEarlyRise) - those of the
		/// usual day, and those who wake at 5:00 every day, but not the Watch or the Tavernkeepers, who sleep by their
		/// own clocks
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True when it is</returns>
		internal static bool CanRiseEarly(CityProfessions.Profession profession)
		{
			Part[] day = DayOf(profession, CityProfessions.Shift.Morning);
			return(day == Usual || day == Early);
		}

		/// <summary>
		/// Works out the profession whose day a viking keeps - the Farmer's, up at 5:00 on the dot, working from 6:00 and
		/// in bed at 22:00, for one of the usual day getting up early, and otherwise its own
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="early">Whether it gets up early that day (see CityEarlyRise)</param>
		/// <returns>The profession</returns>
		internal static CityProfessions.Profession DayKept(CityProfessions.Profession profession, bool early)
		{
			return((early && profession != CityProfessions.Profession.None && CanRiseEarly(profession)) ? CityProfessions.Profession.Farmer : profession);
		}

		/// <summary>
		/// Works out the profession whose day a city viking keeps today (see DayKept)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The profession, or None for a viking with none</returns>
		internal static CityProfessions.Profession KeptBy(ZDO zdo)
		{
			return(DayKept(CityProfessions.Of(zdo), EnvMan.instance != null && CityEarlyRise.On(zdo, EnvMan.instance.GetDay())));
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
		/// Checks whether a city gathers in its taverns at an hour - through the evening most professions spend there (see
		/// Usual), but not while a celebration has everyone in the plaza
		/// </summary>
		/// <param name="stage">Where the city's celebrations stand that day</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True when it does</returns>
		internal static bool GathersInTaverns(CityCelebration.Stage stage, float hour)
		{
			if (OnTime(CityProfessions.Profession.None, CityProfessions.Shift.Morning, hour) != Activity.Tavern)
			{
				return(false);
			}
			if (stage == CityCelebration.Stage.Harvest)
			{
				return(hour < CityFestival.PlazaHour);
			}
			return(stage != CityCelebration.Stage.Wedding || hour >= CityWedding.EndHour);
		}

		/// <summary>
		/// Checks whether a Tavernkeeper at work waits at its music spot for the evening's crowd, rather than crafting or
		/// minding its tavern - from TavernOpens until CrowdWait into the gathering, which starts again once a wedding is
		/// over
		/// </summary>
		/// <param name="stage">Where the city's celebrations stand that day</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True when it does</returns>
		internal static bool TavernkeeperWaits(CityCelebration.Stage stage, float hour)
		{
			if (hour < TavernOpens)
			{
				return(false);
			}
			return(!GathersInTaverns(stage, hour - CrowdWait) && (hour < TavernOpens + CrowdWait || GathersInTaverns(stage, hour)));
		}

		/// <summary>
		/// Works out what a viking does at an hour, getting up late by so much - its sleep and getting up run late, and the
		/// rest of its morning with them, but the tavern and bedtime keep to the clock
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
		/// Works out when a viking gets up from its night's sleep - where the first part of its day after sleep starts,
		/// pushed back by how late it gets up - when that's before an hour of the day
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="late">How late it gets up today, in hours</param>
		/// <param name="before">The hour it has to be up before</param>
		/// <returns>The hour, or -1 for a viking that doesn't get up from sleep between midnight and before</returns>
		internal static float WakeHour(CityProfessions.Profession profession, CityProfessions.Shift shift, float late, float before)
		{
			Part[] day = DayOf(profession, shift);
			for (int i = 0; i < day.Length; i++)
			{
				Activity previous = day[(i + day.Length - 1) % day.Length].Activity;
				float wake = day[i].From + Mathf.Max(0f, late);
				if (previous == Activity.Sleep && day[i].Activity != Activity.Sleep && wake < before)
				{
					return(wake);
				}
			}
			return(-1f);
		}

		/// <summary>
		/// Checks whether a profession gets up from sleep, on time, within some hours after an hour of the day - any
		/// time a part of its day after sleep starts in that stretch, and always for a stretch of a whole day or more
		/// for a day with sleep in it
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="fromHour">The hour of the day the stretch starts, 0 to 24</param>
		/// <param name="hours">How long the stretch is, in hours</param>
		/// <returns>True when it does</returns>
		internal static bool WakesWithin(CityProfessions.Profession profession, CityProfessions.Shift shift, float fromHour, float hours)
		{
			if (hours <= 0f)
			{
				return(false);
			}
			Part[] day = DayOf(profession, shift);
			for (int i = 0; i < day.Length; i++)
			{
				Activity previous = day[(i + day.Length - 1) % day.Length].Activity;
				if (previous != Activity.Sleep || day[i].Activity == Activity.Sleep)
				{
					continue;
				}
				float until = Mathf.Repeat(day[i].From - fromHour, 24f);
				if (hours >= 24f || (until > 0f && until <= hours))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out when a city viking gets up from its night's sleep today (see WakeHour)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="before">The hour it has to be up before</param>
		/// <returns>The hour, or -1 for a viking with no profession, one that doesn't get up before then, or before the
		/// game's clock is there</returns>
		internal static float WakeHourOf(ZDO zdo, float before)
		{
			CityProfessions.Profession profession = ((zdo != null) ? KeptBy(zdo) : CityProfessions.Profession.None);
			if (profession == CityProfessions.Profession.None || EnvMan.instance == null)
			{
				return(-1f);
			}
			float late = Late(zdo.m_uid.GetHashCode(), EnvMan.instance.GetDay(), LateMostOf(profession));
			return(WakeHour(profession, CityProfessions.ShiftOf(zdo), late, before));
		}

		/// <summary>
		/// How long a viking that got up late runs for once its work starts, making up the time, in hours
		/// </summary>
		internal const float RunLateFor = 0.5f;

		/// <summary>
		/// Checks whether a viking that got up late runs - for the first RunLateFor hours of its work, by its own late
		/// clock, the time it walks to its work or to relieve someone on watch
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="late">How late it got up today, in hours</param>
		/// <returns>True when it runs</returns>
		internal static bool RunsLate(CityProfessions.Profession profession, CityProfessions.Shift shift, float hour, float late)
		{
			if (late <= 0f || At(profession, shift, hour, late) != Activity.Work)
			{
				return(false);
			}
			return(At(profession, shift, hour - RunLateFor, late) != Activity.Work);
		}

		/// <summary>
		/// Works out how long ago the part of a profession's day it's in at an hour started, on time
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>How long ago, in hours</returns>
		internal static float SincePartStart(CityProfessions.Profession profession, CityProfessions.Shift shift, float hour)
		{
			Part[] day = DayOf(profession, shift);
			hour = Mathf.Repeat(hour, 24f);
			int current = 0;
			for (int i = 0; i < day.Length; i++)
			{
				if (hour >= day[i].From)
				{
					current = i;
				}
			}
			float start = day[current].From;
			// A part running over midnight began with the day's last part, the evening before
			if (current == 0 && day.Length > 1 && day[day.Length - 1].Activity == day[0].Activity)
			{
				start = day[day.Length - 1].From - 24f;
			}
			return(hour - start);
		}

		/// <summary>
		/// Works out how long until the part of a profession's day it's in at an hour ends, on time - when the next part
		/// doing something else starts
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>How long, in hours, or 24 for a day of one part</returns>
		internal static float UntilPartEnd(CityProfessions.Profession profession, CityProfessions.Shift shift, float hour)
		{
			Part[] day = DayOf(profession, shift);
			hour = Mathf.Repeat(hour, 24f);
			Activity now = OnTime(profession, shift, hour);
			for (int pass = 0; pass < 2; pass++)
			{
				foreach (Part part in day)
				{
					float from = part.From + 24f * pass;
					if (from > hour && part.Activity != now)
					{
						return(from - hour);
					}
				}
			}
			return(24f);
		}

		/// <summary>
		/// Checks whether the part of a profession's day that comes next is its work and starts within some hours, on time
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="hours">Within how many hours</param>
		/// <returns>True when it does, false while it's at work</returns>
		internal static bool WorkStartsWithin(CityProfessions.Profession profession, CityProfessions.Shift shift, float hour, float hours)
		{
			float until = UntilPartEnd(profession, shift, hour);
			return(until <= hours && OnTime(profession, shift, hour) != Activity.Work && OnTime(profession, shift, hour + until) == Activity.Work);
		}

		/// <summary>
		/// Checks whether what a city viking's schedule has it doing ends its training on a dummy - its bedtime, or for one
		/// of the Watch, its watch. Any other viking trains in its work time too, when there's no work for it
		/// </summary>
		/// <param name="activity">What its schedule has it doing, or null for a viking not on a city's schedule</param>
		/// <param name="watch">Whether it's one of the Watch</param>
		/// <returns>True when it does</returns>
		internal static bool EndsTraining(Activity? activity, bool watch)
		{
			return(activity == Activity.Sleep || (watch && activity == Activity.Work));
		}

		/// <summary>
		/// Works out the most of some vikings asleep at once, on time, at any point of a stretch of the day - so the Watch's
		/// shifts, which sleep in turn, count together only while their sleep overlaps
		/// </summary>
		/// <param name="vikings">Each viking's profession and, for the Watch, its shift</param>
		/// <param name="fromHour">The hour of the day the stretch starts, 0 to 24</param>
		/// <param name="hours">How long the stretch is, in hours</param>
		/// <returns>How many</returns>
		internal static int MostAsleep(List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>> vikings, float fromHour, float hours)
		{
			// The number asleep only grows where someone's sleep starts, so those hours and the first are all there is to count
			HashSet<float> starts = new HashSet<float> { fromHour };
			foreach (KeyValuePair<CityProfessions.Profession, CityProfessions.Shift> viking in vikings)
			{
				foreach (Part part in DayOf(viking.Key, viking.Value))
				{
					if (part.Activity == Activity.Sleep && Mathf.Repeat(part.From - fromHour, 24f) < hours)
					{
						starts.Add(part.From);
					}
				}
			}
			int most = 0;
			foreach (float hour in starts)
			{
				int asleep = 0;
				foreach (KeyValuePair<CityProfessions.Profession, CityProfessions.Shift> viking in vikings)
				{
					if (OnTime(viking.Key, viking.Value, hour) == Activity.Sleep)
					{
						asleep++;
					}
				}
				most = Mathf.Max(most, asleep);
			}
			return(most);
		}

		/// <summary>
		/// Checks whether a profession's work time is at least half over at an hour, on time - true outside its work time
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <returns>True when it is</returns>
		internal static bool WorkHalfOver(CityProfessions.Profession profession, CityProfessions.Shift shift, float hour)
		{
			if (OnTime(profession, shift, hour) != Activity.Work)
			{
				return(true);
			}
			return(SincePartStart(profession, shift, hour) >= UntilPartEnd(profession, shift, hour));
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
		/// The day of a city's guests - its travelers - who keep the city's evening: up at 6:00, free all day, in a tavern
		/// from 20:00 and in bed at 22:00
		/// </summary>
		private static readonly Part[] Guest = { new Part(0f, Activity.Sleep), new Part(6f, Activity.WakeUp), new Part(7f, Activity.Free), new Part(20f, Activity.Tavern), new Part(22f, Activity.Sleep) };

		/// <summary>
		/// How long after a group of guests a guest alone leaves the tavern's gathering for bed, in game hours, so a group,
		/// like a merchant and their guards, claims its tavern beds first
		/// </summary>
		internal const float AloneBedLater = 0.25f;

		/// <summary>
		/// Works out what a city's guest does at an hour (see Guest) - a guest alone staying at the tavern's gathering
		/// AloneBedLater longer
		/// </summary>
		/// <param name="hour">The hour of the day, 0 to 24</param>
		/// <param name="alone">Whether it's a guest alone rather than one of a group</param>
		/// <returns>What it does</returns>
		internal static Activity GuestAt(float hour, bool alone = false)
		{
			hour = Mathf.Repeat(hour, 24f);
			if (alone && hour >= 22f && hour < 22f + AloneBedLater)
			{
				return(Activity.Tavern);
			}
			Activity activity = Guest[0].Activity;
			foreach (Part part in Guest)
			{
				if (hour >= part.From)
				{
					activity = part.Activity;
				}
			}
			return(activity);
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
			CityProfessions.Profession profession = KeptBy(zdo);
			if (profession == CityProfessions.Profession.None || EnvMan.instance == null)
			{
				return(false);
			}
			float hour = DayClock.Now() * 24f;
			float late = Late(zdo.m_uid.GetHashCode(), EnvMan.instance.GetDay(), LateMostOf(profession));
			activity = At(profession, CityProfessions.ShiftOf(zdo), hour, late);
			return(true);
		}

		/// <summary>
		/// Works out how long until the part of a city viking's day it's in now ends, on time (see UntilPartEnd)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>How long, in hours, or 24 for a viking with no profession or before the game's clock is there</returns>
		internal static float UntilPartEndNow(ZDO zdo)
		{
			CityProfessions.Profession profession = KeptBy(zdo);
			if (profession == CityProfessions.Profession.None || EnvMan.instance == null)
			{
				return(24f);
			}
			return(UntilPartEnd(profession, CityProfessions.ShiftOf(zdo), DayClock.Now() * 24f));
		}

		/// <summary>
		/// Checks whether a city viking runs now for having got up late (see RunsLate)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it does</returns>
		internal static bool RunsLateNow(ZDO zdo)
		{
			CityProfessions.Profession profession = KeptBy(zdo);
			if (profession == CityProfessions.Profession.None || EnvMan.instance == null)
			{
				return(false);
			}
			float late = Late(zdo.m_uid.GetHashCode(), EnvMan.instance.GetDay(), LateMostOf(profession));
			return(RunsLate(profession, CityProfessions.ShiftOf(zdo), DayClock.Now() * 24f, late));
		}
	}
}
