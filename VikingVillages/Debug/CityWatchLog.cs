using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// For the test log, how well each city's watch shifts kept their posts over a game day - while a shift's watch is
	/// on by its schedule, how many of its Watch vikings were on watch on average against how many it should have,
	/// the fewest at once, the share of the time it had fewer, and how many were at work at all - written as the next game
	/// day begins. It sees only the vikings whose lives this client runs, so another player running some of them makes a
	/// shift look short
	/// </summary>
	internal static class CityWatchLog
	{
		/// <summary>
		/// The jobs that keep the watch, named as the test log names jobs - at a post or on a round, holding a place
		/// through a raid, working the gates and guarding a Farmer outside them
		/// </summary>
		internal static readonly string[] OnWatchJobs = { "WatchPost", "CityRaid", "GateWork", "Guard" };

		/// <summary>
		/// The longest stretch between two checks that's counted, in seconds - a longer one had the game paused or the city
		/// unloaded in between
		/// </summary>
		private const float CheckGapMax = 3f;

		/// <summary>
		/// A shift's day - the seconds its watch was on by its schedule while the city was loaded, the vikings on watch and
		/// at work over them, added up second by second, the seconds it was short of its count on watch, the fewest on
		/// watch at once, and the vikings of the shift seen at work
		/// </summary>
		internal class ShiftTally
		{
			public double Seconds;
			public double OnWatch;
			public double AtWork;
			public double Short;
			public int Fewest = int.MaxValue;
			public readonly HashSet<string> Vikings = new HashSet<string>();
		}

		/// <summary>
		/// A shift's Watch vikings at work in one check - how many were on watch and at work, and their names
		/// </summary>
		private class Sighting
		{
			public int OnWatch;
			public int AtWork;
			public readonly List<string> Vikings = new List<string>();
		}

		/// <summary>
		/// A city's day of watch - how it's named in the log, how many each shift should have on watch, and each shift's
		/// tally, by CityProfessions.Shift
		/// </summary>
		private class Books
		{
			public string Label;
			public int PerShift;
			public ShiftTally[] Shifts = NewShifts();
		}

		/// <summary>
		/// Each city's books, by where its farm stands on the ground, rounded to the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, Books> books = new Dictionary<Vector2Int, Books>();

		/// <summary>
		/// The game day the books are for, or below 0 before it's known, and when the last check ran, in Time.time
		/// seconds, or below 0 before one has
		/// </summary>
		private static int day = -1;
		private static float checkedAt = -1f;

		/// <summary>
		/// Counts, for each loaded city and each shift whose watch is on by its schedule, the shift's Watch vikings on
		/// watch and at work since the last check, and writes the day just ended once a new game day begins - a city whose
		/// count throws costing only its own (see TestLog.Caught)
		/// </summary>
		internal static void Check()
		{
			if (!TestLog.On || EnvMan.instance == null)
			{
				return;
			}
			CheckDay();
			float since = Time.time - checkedAt;
			bool counted = (checkedAt >= 0f && since > 0f && since <= CheckGapMax);
			checkedAt = Time.time;
			if (!counted)
			{
				return;
			}
			Dictionary<Vector2Int, Sighting[]> sightings = new Dictionary<Vector2Int, Sighting[]>();
			foreach (VillageLife life in VillageLife.All)
			{
				if (life == null || !life.LogWatchState(out Village city, out CityProfessions.Shift shift, out string job, out string name))
				{
					continue;
				}
				Vector2Int key = KeyOf(city);
				if (!sightings.TryGetValue(key, out Sighting[] cityShifts))
				{
					cityShifts = new Sighting[CityProfessions.Shifts];
					for (int i = 0; i < cityShifts.Length; i++)
					{
						cityShifts[i] = new Sighting();
					}
					sightings[key] = cityShifts;
				}
				Sighting sighting = cityShifts[(int)shift];
				sighting.AtWork++;
				if (OnWatch(job))
				{
					sighting.OnWatch++;
				}
				sighting.Vikings.Add(name);
			}
			float hour = DayClock.Now() * 24f;
			foreach (Village village in Village.Loaded())
			{
				try
				{
					if (!village.IsCity())
					{
						continue;
					}
					Books found = BooksOf(village);
					sightings.TryGetValue(KeyOf(village), out Sighting[] cityShifts);
					for (int i = 0; i < CityProfessions.Shifts; i++)
					{
						if (!OnDuty((CityProfessions.Shift)i, hour))
						{
							continue;
						}
						Sighting sighting = ((cityShifts != null) ? cityShifts[i] : new Sighting());
						Add(found.Shifts[i], found.PerShift, sighting.OnWatch, sighting.AtWork, since);
						found.Shifts[i].Vikings.UnionWith(sighting.Vikings);
					}
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
			}
		}

		/// <summary>
		/// Checks whether a job keeps the watch (see OnWatchJobs)
		/// </summary>
		/// <param name="job">The job, as the test log names it</param>
		/// <returns>True when it does</returns>
		internal static bool OnWatch(string job)
		{
			return(Array.IndexOf(OnWatchJobs, job) >= 0);
		}

		/// <summary>
		/// Checks whether a shift's watch is on at an hour, by its schedule on time
		/// </summary>
		/// <param name="shift">The shift</param>
		/// <param name="hour">The hour on the clock, 0 to 24</param>
		/// <returns>True when it is</returns>
		internal static bool OnDuty(CityProfessions.Shift shift, float hour)
		{
			return(CitySchedule.OnTime(CityProfessions.Profession.Watch, shift, hour) == CitySchedule.Activity.Work);
		}

		/// <summary>
		/// Adds a stretch of a shift's watch to its tally
		/// </summary>
		/// <param name="tally">The shift's tally, changed</param>
		/// <param name="perShift">How many of its vikings should be on watch</param>
		/// <param name="onWatch">How many of its vikings were on watch</param>
		/// <param name="atWork">How many were at work, on watch or not</param>
		/// <param name="seconds">How long</param>
		internal static void Add(ShiftTally tally, int perShift, int onWatch, int atWork, double seconds)
		{
			tally.Seconds += seconds;
			tally.OnWatch += onWatch * seconds;
			tally.AtWork += atWork * seconds;
			if (onWatch < perShift)
			{
				tally.Short += seconds;
			}
			tally.Fewest = Mathf.Min(tally.Fewest, onWatch);
		}

		/// <summary>
		/// Describes a city's watch over a day for the log - each shift whose watch was on while the city was loaded, with
		/// how many were on watch on average of perShift, the fewest at once, the share of the time with fewer, how many
		/// were at work on average and how many of the shift's vikings were seen at work
		/// </summary>
		/// <param name="perShift">How many of its Watch vikings keep each shift</param>
		/// <param name="shifts">Its shifts' tallies, by CityProfessions.Shift</param>
		/// <returns>Like "Morning shift 4.2 of 6 on watch on average, 3 at the fewest, short 60% of the time, 5.1 at work,
		/// 6 vikings seen; Day shift ...", or "" when no shift's watch was on</returns>
		internal static string Describe(int perShift, ShiftTally[] shifts)
		{
			List<string> parts = new List<string>();
			for (int i = 0; i < shifts.Length; i++)
			{
				ShiftTally tally = shifts[i];
				if (tally.Seconds <= 0.0)
				{
					continue;
				}
				parts.Add((CityProfessions.Shift)i + " shift " + TestTotals.Format(tally.OnWatch / tally.Seconds) + " of " + perShift + " on watch on average, " + tally.Fewest + " at the fewest, short " + Math.Round(100.0 * tally.Short / tally.Seconds) + "% of the time, " + TestTotals.Format(tally.AtWork / tally.Seconds) + " at work, " + tally.Vikings.Count + ((tally.Vikings.Count == 1) ? " viking" : " vikings") + " seen");
			}
			return(string.Join("; ", parts));
		}

		/// <summary>
		/// Writes each city's watch over the day just ended, once a new game day begins, and starts the new day's from
		/// nothing - a city whose line throws costing only its own (see TestLog.Caught)
		/// </summary>
		private static void CheckDay()
		{
			int today = EnvMan.instance.GetDay();
			if (day < 0)
			{
				day = today;
			}
			if (today == day)
			{
				return;
			}
			int ended = day;
			day = today;
			foreach (Books found in books.Values)
			{
				try
				{
					string text = Describe(found.PerShift, found.Shifts);
					if (text.Length > 0)
					{
						Plugin.Log.LogInfo("Watch day: " + found.Label + " on day " + ended + " - " + text);
					}
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
				finally
				{
					found.Shifts = NewShifts();
				}
			}
		}

		/// <summary>
		/// Makes a tally for each shift
		/// </summary>
		/// <returns>The tallies, by CityProfessions.Shift</returns>
		private static ShiftTally[] NewShifts()
		{
			ShiftTally[] shifts = new ShiftTally[CityProfessions.Shifts];
			for (int i = 0; i < shifts.Length; i++)
			{
				shifts[i] = new ShiftTally();
			}
			return(shifts);
		}

		/// <summary>
		/// Finds a city's books, adding them when there are none yet
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Its books</returns>
		private static Books BooksOf(Village village)
		{
			Vector2Int key = KeyOf(village);
			if (!books.TryGetValue(key, out Books found))
			{
				found = new Books { Label = TestLog.VillageLabel(village), PerShift = CityKind.Of(village).PerShift };
				books[key] = found;
			}
			return(found);
		}

		/// <summary>
		/// Gets what a city's books are kept by - where its farm stands on the ground, rounded to the meter
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The key</returns>
		private static Vector2Int KeyOf(Village village)
		{
			return(new Vector2Int(Mathf.RoundToInt(village.Farm.x), Mathf.RoundToInt(village.Farm.z)));
		}

		/// <summary>
		/// Forgets every city's books, as a run starts
		/// </summary>
		internal static void Clear()
		{
			books.Clear();
			day = ((EnvMan.instance != null) ? EnvMan.instance.GetDay() : -1);
			checkedAt = -1f;
		}
	}
}
