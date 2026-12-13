using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a city viking did over one of its workdays, for the test log's Workday line (see
	/// VillageLife.LogWorkdayTick) - the time it spent on each part of its schedule, the time at work on each job and how
	/// much of that had it with no work, the jobs it finished and stopped at work, what it made and brought in, by the
	/// test log's totals it counted (see Outputs), and the creatures it killed
	/// </summary>
	internal class WorkdayTally
	{
		/// <summary>
		/// The schedule's part that's work, as CitySchedule.Activity names it
		/// </summary>
		internal const string Work = "Work";

		/// <summary>
		/// The jobs a viking picks when it has no work to do, named as the test log names jobs, with "no job" for none
		/// </summary>
		internal static readonly string[] NoWorkJobs = { "no job", "Idle", "Stroll", "Sit", "Pet", "Talk", "Dance" };

		/// <summary>
		/// The test log's totals that count what a viking made or brought in, each with the label its Workday line gives
		/// it, in the order the line lists them
		/// </summary>
		internal static readonly KeyValuePair<string, string>[] Outputs =
		{
			new KeyValuePair<string, string>("Put in chests", "put in chests"),
			new KeyValuePair<string, string>("Crafted", "crafted"),
			new KeyValuePair<string, string>("Put on to cook", "put on to cook"),
			new KeyValuePair<string, string>("Cooked", "cooked"),
			new KeyValuePair<string, string>("Made at the cauldron and food preparation table", "made at the cauldron"),
			new KeyValuePair<string, string>("Fermenters set", "fermenters set"),
			new KeyValuePair<string, string>("Fermenters tapped", "fermenters tapped"),
			new KeyValuePair<string, string>("Planted in the fields", "planted"),
			new KeyValuePair<string, string>("Field spots tilled again", "tilled"),
			new KeyValuePair<string, string>("Harvested from the fields", "harvested"),
			new KeyValuePair<string, string>("Fed to the hens", "fed to the hens"),
			new KeyValuePair<string, string>("Gathered", "gathered"),
			new KeyValuePair<string, string>("Hunted", "hunted"),
			new KeyValuePair<string, string>("Slaughtered", "slaughtered"),
			new KeyValuePair<string, string>("Looted", "looted"),
			new KeyValuePair<string, string>("Work done", "work done"),
			new KeyValuePair<string, string>("Smith orders put away in a chest", "smith orders put away"),
			new KeyValuePair<string, string>("Smith orders handed over", "smith orders handed over"),
			new KeyValuePair<string, string>("Gear upgraded", "gear upgraded"),
			new KeyValuePair<string, string>("Gear silver-lined", "gear silver-lined"),
			new KeyValuePair<string, string>("Restocked from home", "restocked"),
			new KeyValuePair<string, string>("Sold to players", "sold to players"),
			new KeyValuePair<string, string>("Sold to traders", "sold to traders")
		};

		/// <summary>
		/// The game day the workday started on, -1 before it has, and the time of day it started at
		/// </summary>
		public int Day = -1;
		public string From = "";

		/// <summary>
		/// The profession the viking took up beside its own during the workday, or "" for none
		/// </summary>
		public string DayProfession = "";

		/// <summary>
		/// The seconds spent on each part of the schedule, and at work on each job
		/// </summary>
		private readonly Dictionary<string, double> activities = new Dictionary<string, double>();
		private readonly Dictionary<string, double> jobs = new Dictionary<string, double>();

		/// <summary>
		/// The seconds at work spent with no work (see NoWorkJobs)
		/// </summary>
		private double noWork;

		/// <summary>
		/// The jobs finished and stopped before finishing at work, by job
		/// </summary>
		private readonly Dictionary<string, double> finished = new Dictionary<string, double>();
		private readonly Dictionary<string, double> stopped = new Dictionary<string, double>();

		/// <summary>
		/// What the viking made or brought in, by the label of its total (see Outputs) and by what's counted, and the
		/// creatures it killed, by prefab
		/// </summary>
		private readonly Dictionary<string, Dictionary<string, double>> outputs = new Dictionary<string, Dictionary<string, double>>();
		private readonly Dictionary<string, double> kills = new Dictionary<string, double>();

		/// <summary>
		/// Whether the workday has started
		/// </summary>
		public bool Started
		{
			get
			{
				return(Day >= 0);
			}
		}

		/// <summary>
		/// The seconds spent at work
		/// </summary>
		public double WorkSeconds
		{
			get
			{
				activities.TryGetValue(Work, out double seconds);
				return(seconds);
			}
		}

		/// <summary>
		/// The seconds at work spent with no work (see NoWorkJobs)
		/// </summary>
		public double NoWorkSeconds
		{
			get
			{
				return(noWork);
			}
		}

		/// <summary>
		/// Starts the workday
		/// </summary>
		/// <param name="day">The game day</param>
		/// <param name="clock">The time of day, like "06:00"</param>
		public void Begin(int day, string clock)
		{
			Day = day;
			From = clock;
		}

		/// <summary>
		/// Forgets the workday, for the next one to start from nothing
		/// </summary>
		public void Clear()
		{
			Day = -1;
			From = "";
			DayProfession = "";
			activities.Clear();
			jobs.Clear();
			noWork = 0.0;
			finished.Clear();
			stopped.Clear();
			outputs.Clear();
			kills.Clear();
		}

		/// <summary>
		/// Checks whether a job is one a viking picks when it has no work to do
		/// </summary>
		/// <param name="job">The job, as the test log names it</param>
		/// <returns>True when it is</returns>
		internal static bool IsNoWork(string job)
		{
			return(System.Array.IndexOf(NoWorkJobs, job) >= 0);
		}

		/// <summary>
		/// Gets the label a Workday line gives one of the test log's totals that counts what a viking made or brought in
		/// </summary>
		/// <param name="category">The total's category, like "Put in chests"</param>
		/// <returns>The label, or null for a total that isn't one of those</returns>
		internal static string OutputLabel(string category)
		{
			foreach (KeyValuePair<string, string> output in Outputs)
			{
				if (output.Key == category)
				{
					return(output.Value);
				}
			}
			return(null);
		}

		/// <summary>
		/// Adds time spent on a part of the schedule, and while at work, on a job
		/// </summary>
		/// <param name="activity">The part of the schedule, like "Work"</param>
		/// <param name="job">The job, as the test log names it</param>
		/// <param name="seconds">How long</param>
		public void AddTime(string activity, string job, double seconds)
		{
			Add(activities, activity, seconds);
			if (activity != Work)
			{
				return;
			}
			Add(jobs, job, seconds);
			if (IsNoWork(job))
			{
				noWork += seconds;
			}
		}

		/// <summary>
		/// Adds a job ended at work
		/// </summary>
		/// <param name="job">The job, as the test log names it</param>
		/// <param name="done">Whether it finished</param>
		public void AddEnded(string job, bool done)
		{
			Add(done ? finished : stopped, job, 1.0);
		}

		/// <summary>
		/// Adds to what the viking made or brought in, when a total counted is one of those (see Outputs)
		/// </summary>
		/// <param name="category">The total's category</param>
		/// <param name="key">What's counted in it, like the item</param>
		/// <param name="amount">How much</param>
		/// <returns>False when the total isn't one of those, and nothing was added</returns>
		public bool AddOutput(string category, string key, double amount)
		{
			string label = OutputLabel(category);
			if (label == null)
			{
				return(false);
			}
			if (!outputs.TryGetValue(label, out Dictionary<string, double> counts))
			{
				counts = new Dictionary<string, double>();
				outputs[label] = counts;
			}
			Add(counts, key, amount);
			return(true);
		}

		/// <summary>
		/// Adds a creature the viking killed
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		public void AddKill(string prefab)
		{
			Add(kills, prefab, 1.0);
		}

		/// <summary>
		/// Describes the workday for its line - the minutes at work and how many of them had the viking with no work,
		/// the minutes on each job at work, the jobs finished and stopped, what it made and brought in by total, the
		/// creatures it killed, and the minutes on the rest of its schedule
		/// </summary>
		/// <returns>Like "12.5 minutes at work, 3 of them with no work; at work: Hunt 6, Idle 3; finished: Hunt 2;
		/// hunted: Deer 2; other time: Free 4, Tavern 3"</returns>
		public string Describe()
		{
			List<string> parts = new List<string>();
			parts.Add(TestTotals.Format(WorkSeconds / 60.0) + " minutes at work, " + TestTotals.Format(noWork / 60.0) + " of them with no work");
			parts.Add("at work: " + ((jobs.Count > 0) ? Listed(jobs, 1.0 / 60.0) : "nothing"));
			if (finished.Count > 0)
			{
				parts.Add("finished: " + Listed(finished, 1.0));
			}
			if (stopped.Count > 0)
			{
				parts.Add("stopped: " + Listed(stopped, 1.0));
			}
			foreach (KeyValuePair<string, string> output in Outputs)
			{
				if (outputs.TryGetValue(output.Value, out Dictionary<string, double> counts))
				{
					parts.Add(output.Value + ": " + Listed(counts, 1.0));
				}
			}
			if (kills.Count > 0)
			{
				parts.Add("killed: " + Listed(kills, 1.0));
			}
			Dictionary<string, double> other = new Dictionary<string, double>(activities);
			other.Remove(Work);
			if (other.Count > 0)
			{
				parts.Add("other time: " + Listed(other, 1.0 / 60.0));
			}
			return(string.Join("; ", parts));
		}

		/// <summary>
		/// Lists amounts, the largest first and alphabetically among equals
		/// </summary>
		/// <param name="counts">The amounts, by what's counted</param>
		/// <param name="scale">What each amount is multiplied by as it's written, like 1/60 for seconds as minutes</param>
		/// <returns>Like "Hunt 6, Idle 3.5"</returns>
		private static string Listed(Dictionary<string, double> counts, double scale)
		{
			List<KeyValuePair<string, double>> order = new List<KeyValuePair<string, double>>(counts);
			order.Sort((KeyValuePair<string, double> a, KeyValuePair<string, double> b) => ((a.Value != b.Value) ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key)));
			List<string> parts = new List<string>();
			foreach (KeyValuePair<string, double> count in order)
			{
				parts.Add(count.Key + " " + TestTotals.Format(count.Value * scale));
			}
			return(string.Join(", ", parts));
		}

		/// <summary>
		/// Adds an amount to what's counted
		/// </summary>
		/// <param name="counts">The amounts, by what's counted</param>
		/// <param name="key">What's counted</param>
		/// <param name="amount">How much to add</param>
		private static void Add(Dictionary<string, double> counts, string key, double amount)
		{
			counts.TryGetValue(key, out double total);
			counts[key] = total + amount;
		}
	}
}
