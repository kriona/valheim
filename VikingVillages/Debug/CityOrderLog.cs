using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// For the test log, each city's work orders over a game day (see CityWorkOrders) - the profession each order is
	/// for, the most it asked for at once, how much of it its Vikings did, how often it opened and closed and how long it
	/// stayed open, and whether it was still open as its profession's work ended - written as the next game day begins,
	/// so the daily summary can set what the planner wanted, and when, against what got done
	/// </summary>
	internal static class CityOrderLog
	{
		/// <summary>
		/// An order's day - its kind, item and profession, the most it asked for at once, how much was done, how often it
		/// opened and closed and how long it stayed open, in game hours
		/// </summary>
		internal class Tally
		{
			public CityWorkOrders.Kind Kind;
			public string Item;
			public CityProfessions.Profession Profession;
			public int Wanted;
			public int Done;

			/// <summary>
			/// How many times it opened on the day, one still open from the day before counting as one, and how many of
			/// those it closed - no longer asked for, its need met or nothing left to meet it with
			/// </summary>
			public int Opened;
			public int Closed;

			/// <summary>
			/// The longest it stayed open at once, in game hours, and when it last opened, in game hours of the world's
			/// time (see WorldHours), or below 0 while it's closed
			/// </summary>
			public double Longest;
			public double OpenSince = -1.0;

			/// <summary>
			/// Whether it was open as its profession's work time ended (see WorkEnds)
			/// </summary>
			public bool OpenAsWorkEnded;
		}

		/// <summary>
		/// A city's day of orders - how it's named in the log, each order's tally by its key, when it was last sampled in
		/// game hours of the world's time and on the clock, and the game hours it went unsampled, not loaded here
		/// </summary>
		internal class Books
		{
			public string Label;
			public readonly Dictionary<string, Tally> Orders = new Dictionary<string, Tally>();
			public double SampledAt = -1.0;
			public float SampledHour = -1f;
			public double Unloaded;
		}

		/// <summary>
		/// The longest stretch between two samples of a city that still counts as it being loaded throughout, in game
		/// hours - a longer one had it unloaded here, and its open orders' time open leaves it out
		/// </summary>
		internal const double GapHours = 0.5;

		/// <summary>
		/// Each city's books, by where its farm stands on the ground, rounded to the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, Books> books = new Dictionary<Vector2Int, Books>();

		/// <summary>
		/// The game day the books are for, or below 0 before it's known
		/// </summary>
		private static int day = -1;

		/// <summary>
		/// Notes work done toward a city's order, while the test log is on - only what Makes lists for a Make order, and
		/// only the city's meals for a Buy order, counted under CityWorkOrders.Meals
		/// </summary>
		/// <param name="village">The viking's village</param>
		/// <param name="kind">The order's kind</param>
		/// <param name="item">The item's prefab name, "" for a Farm order</param>
		/// <param name="amount">How much was done</param>
		internal static void Done(Village village, CityWorkOrders.Kind kind, string item, int amount)
		{
			if (!TestLog.On || village == null || !village.IsCity() || amount <= 0 || item == null)
			{
				return;
			}
			if (kind == CityWorkOrders.Kind.Buy)
			{
				if (!CityFood.CityMeal(item))
				{
					return;
				}
				item = CityWorkOrders.Meals;
			}
			if (kind == CityWorkOrders.Kind.Make && !CityWorkOrders.Made(item))
			{
				return;
			}
			TallyOf(BooksOf(village).Orders, kind, item).Done += amount;
		}

		/// <summary>
		/// Notes what each loaded city's orders ask for now and which are open, and writes the day just ended once a new
		/// game day begins (see CheckDay) - a city whose orders throw costs only its own sample (see TestLog.Caught)
		/// </summary>
		internal static void Check()
		{
			if (!TestLog.On || EnvMan.instance == null || ZNet.instance == null)
			{
				return;
			}
			CheckDay();
			double now = WorldHours();
			float hour = DayClock.Now() * 24f;
			foreach (Village village in Village.Loaded())
			{
				try
				{
					if (!village.IsCity() || CityLedger.Of(village) == null)
					{
						continue;
					}
					Sample(BooksOf(village), CityWorkOrders.Of(village), now, hour);
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
			}
		}

		/// <summary>
		/// Works out the world's time in game hours, 24 to a game day, without the clock's rescaling for the sun
		/// </summary>
		/// <returns>The hours. Needs EnvMan.instance and ZNet.instance</returns>
		private static double WorldHours()
		{
			return(ZNet.instance.GetTimeSeconds() / Math.Max(1L, EnvMan.instance.m_dayLengthSec) * 24.0);
		}

		/// <summary>
		/// Samples a city's orders - leaving the time since its last sample out of its open orders' time open when it's
		/// longer than GapHours, which had it unloaded here (see Sample)
		/// </summary>
		/// <param name="found">The city's books, changed</param>
		/// <param name="orders">Its orders now</param>
		/// <param name="now">The world's time, in game hours</param>
		/// <param name="hour">The hour on the clock, 0 to 24</param>
		internal static void Sample(Books found, List<CityWorkOrders.Order> orders, double now, float hour)
		{
			float hourBefore = found.SampledHour;
			if (found.SampledAt >= 0.0 && now - found.SampledAt > GapHours)
			{
				double gap = now - found.SampledAt;
				found.Unloaded += gap;
				foreach (Tally tally in found.Orders.Values)
				{
					if (tally.OpenSince >= 0.0)
					{
						tally.OpenSince += gap;
					}
				}
				hourBefore = -1f;
			}
			Sample(found.Orders, orders, now, hourBefore, hour);
			found.SampledAt = now;
			found.SampledHour = hour;
		}

		/// <summary>
		/// Keeps the most each order asks for at once and its profession, opens those not open before and closes those
		/// no longer asked for, and marks those open as their profession's work time ended since the sample before
		/// </summary>
		/// <param name="tallies">A city's tallies by order key, changed</param>
		/// <param name="orders">Its orders now</param>
		/// <param name="now">The world's time, in game hours</param>
		/// <param name="hourBefore">The hour on the clock at the sample before, or below 0 when there's none to go by</param>
		/// <param name="hour">The hour on the clock now, 0 to 24</param>
		internal static void Sample(Dictionary<string, Tally> tallies, List<CityWorkOrders.Order> orders, double now, float hourBefore, float hour)
		{
			HashSet<string> open = new HashSet<string>();
			foreach (CityWorkOrders.Order order in orders)
			{
				open.Add(order.Key());
				Tally tally = TallyOf(tallies, order.Kind, order.Item);
				tally.Wanted = Mathf.Max(tally.Wanted, order.Amount);
				tally.Profession = order.Profession;
				if (tally.OpenSince < 0.0)
				{
					tally.OpenSince = now;
					tally.Opened++;
				}
				if (hourBefore >= 0f && WorkEnds(order.Profession, hourBefore, hour))
				{
					tally.OpenAsWorkEnded = true;
				}
			}
			foreach (KeyValuePair<string, Tally> entry in tallies)
			{
				Tally tally = entry.Value;
				if (tally.OpenSince >= 0.0 && !open.Contains(entry.Key))
				{
					tally.Closed++;
					tally.Longest = Math.Max(tally.Longest, now - tally.OpenSince);
					tally.OpenSince = -1.0;
				}
			}
		}

		/// <summary>
		/// Checks whether a profession's work time ends between two hours on the clock, by its schedule on time (see
		/// CitySchedule.OnTime), working late aside
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="hourBefore">The hour before, 0 to 24</param>
		/// <param name="hour">The hour now, 0 to 24</param>
		/// <returns>True when it was at work then and isn't now</returns>
		internal static bool WorkEnds(CityProfessions.Profession profession, float hourBefore, float hour)
		{
			if (profession == CityProfessions.Profession.None)
			{
				return(false);
			}
			return(CitySchedule.OnTime(profession, CityProfessions.Shift.Morning, hourBefore) == CitySchedule.Activity.Work && CitySchedule.OnTime(profession, CityProfessions.Shift.Morning, hour) != CitySchedule.Activity.Work);
		}

		/// <summary>
		/// Writes each city's orders over the day just ended, once a new game day begins, and starts the new day's with
		/// the orders still open - each day written once, and a city whose line throws costing only its own (see
		/// TestLog.Caught)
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
			double now = WorldHours();
			foreach (Books found in books.Values)
			{
				try
				{
					if (found.Orders.Count > 0)
					{
						Plugin.Log.LogInfo("Orders day: " + DayHeading(found, ended) + " - " + Describe(found.Orders, now));
					}
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
				finally
				{
					CarryOver(found);
				}
			}
		}

		/// <summary>
		/// Names a city's day for its line, with the game hours it went unsampled when there were any
		/// </summary>
		/// <param name="found">The city's books</param>
		/// <param name="ended">The game day</param>
		/// <returns>Like "Karlsby at (5238 1639 31) on day 41 (not loaded for 3.5 hours)"</returns>
		internal static string DayHeading(Books found, int ended)
		{
			string unloaded = ((found.Unloaded > 0.0) ? " (not loaded for " + HoursText(found.Unloaded) + ")" : "");
			return(found.Label + " on day " + ended + unloaded);
		}

		/// <summary>
		/// Starts a city's next day of orders, keeping those still open as opened once, from when they opened
		/// </summary>
		/// <param name="found">The city's books, changed</param>
		internal static void CarryOver(Books found)
		{
			List<Tally> open = new List<Tally>(found.Orders.Values).FindAll((Tally tally) => tally.OpenSince >= 0.0);
			found.Orders.Clear();
			found.Unloaded = 0.0;
			foreach (Tally tally in open)
			{
				Tally carried = TallyOf(found.Orders, tally.Kind, tally.Item);
				carried.Profession = tally.Profession;
				carried.OpenSince = tally.OpenSince;
				carried.Opened = 1;
			}
		}

		/// <summary>
		/// Describes a city's orders over a day for the log, in the order of Kind and then by item - each with its
		/// profession, the most it asked for at once and how much was done, then how often it closed of the times it
		/// opened, the longest it stayed open, whether it was open as its profession's work ended, and how long it had
		/// been open when it's still open
		/// </summary>
		/// <param name="tallies">Its tallies by order key</param>
		/// <param name="now">The world's time as the day is written, in game hours</param>
		/// <returns>Like "Make Bread (Baker) wanted 120, done 80, closed 2 of 3 times, open 5.2 hours at most, open as work
		/// ended, still open after 7.1 hours; Farm (Farmer) wanted 30, done 30, closed 1 of 1 time, open 2 hours at
		/// most"</returns>
		internal static string Describe(Dictionary<string, Tally> tallies, double now)
		{
			List<Tally> sorted = new List<Tally>(tallies.Values);
			sorted.Sort((Tally a, Tally b) => ((a.Kind != b.Kind) ? a.Kind.CompareTo(b.Kind) : string.CompareOrdinal(a.Item, b.Item)));
			List<string> parts = new List<string>();
			foreach (Tally tally in sorted)
			{
				string profession = ((tally.Profession != CityProfessions.Profession.None) ? " (" + CityProfessions.Name(tally.Profession) + ")" : "");
				string text = tally.Kind + ((tally.Item.Length > 0) ? " " + tally.Item : "") + profession + " wanted " + tally.Wanted + ", done " + tally.Done;
				if (tally.Opened > 0)
				{
					double openNow = ((tally.OpenSince >= 0.0) ? Math.Max(0.0, now - tally.OpenSince) : 0.0);
					text += ", closed " + tally.Closed + " of " + tally.Opened + ((tally.Opened == 1) ? " time" : " times") + ", open " + HoursText(Math.Max(tally.Longest, openNow)) + " at most";
					if (tally.OpenAsWorkEnded)
					{
						text += ", open as work ended";
					}
					if (tally.OpenSince >= 0.0)
					{
						text += ", still open after " + HoursText(openNow);
					}
				}
				parts.Add(text);
			}
			return(string.Join("; ", parts));
		}

		/// <summary>
		/// Writes a number of game hours for the log
		/// </summary>
		/// <param name="hours">The hours</param>
		/// <returns>Like "1 hour" or "2.5 hours"</returns>
		internal static string HoursText(double hours)
		{
			string amount = TestTotals.Format(hours);
			return(amount + ((amount == "1") ? " hour" : " hours"));
		}

		/// <summary>
		/// Finds an order's tally, adding it when there's none yet
		/// </summary>
		/// <param name="tallies">A city's tallies by order key, changed</param>
		/// <param name="kind">The order's kind</param>
		/// <param name="item">The order's item</param>
		/// <returns>The tally</returns>
		private static Tally TallyOf(Dictionary<string, Tally> tallies, CityWorkOrders.Kind kind, string item)
		{
			string key = new CityWorkOrders.Order { Kind = kind, Item = item }.Key();
			if (!tallies.TryGetValue(key, out Tally tally))
			{
				tally = new Tally { Kind = kind, Item = item };
				tallies[key] = tally;
			}
			return(tally);
		}

		/// <summary>
		/// Finds a city's books, adding them when there are none yet
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Its books</returns>
		private static Books BooksOf(Village village)
		{
			Vector2Int key = new Vector2Int(Mathf.RoundToInt(village.Farm.x), Mathf.RoundToInt(village.Farm.z));
			if (!books.TryGetValue(key, out Books found))
			{
				found = new Books { Label = TestLog.VillageLabel(village) };
				books[key] = found;
			}
			return(found);
		}

		/// <summary>
		/// Forgets every city's books, as a run starts
		/// </summary>
		internal static void Clear()
		{
			books.Clear();
			day = ((EnvMan.instance != null) ? EnvMan.instance.GetDay() : -1);
		}
	}
}
