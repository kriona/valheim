using System.Collections.Generic;
using System.Text;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The events villages have - each day a village rolls for each of the events its biome has that are off their
	/// cooldown, each on its own, so it can have several or none, and each it lands on starts at a time of day within
	/// the event's window (see EVENTS.md)
	/// </summary>
	/// <remarks>
	/// The client that runs a village rolls for it the first time it checks the village on a day, by the world's clock,
	/// and keeps the rolls in memory - so a village no player is near has no events, and one left before an event
	/// starts misses it. The day an event starts is noted on the village's generator, where its cooldown is counted
	/// from, so an event that was missed doesn't count toward its cooldown. A village is only rolled for once it has
	/// living vikings loaded and isn't being disbanded
	/// </remarks>
	internal static class VillageEvents
	{
		/// <summary>
		/// Every event a village can have, in the order they're rolled for
		/// </summary>
		public static readonly List<VillageEvent> All = new List<VillageEvent> { TravelerEvent.Event, MerchantEvent.Event, EnvoyEvent.Event, HarvestEvent.Event };

		/// <summary>
		/// How often the villages this client runs are checked, in seconds
		/// </summary>
		private const float CheckInterval = 2f;

		/// <summary>
		/// Where one of a village's events stands today
		/// </summary>
		private enum State
		{
			Waiting,
			Started,
			Missed
		}

		/// <summary>
		/// One of the events a village has today - the event, the time of day it starts and where it stands
		/// </summary>
		private class Entry
		{
			public VillageEvent Event;
			public float At;
			public State State;
			public bool Forced;

			/// <summary>
			/// The time of day the event's window closes at the village, from 0 at midnight to 1 (see
			/// VillageEvent.WindowEndAt)
			/// </summary>
			public float WindowEnd;

			/// <summary>
			/// What starts the event in place of its own start, as set from the console, or null
			/// </summary>
			public System.Func<Village, bool> Starter;
		}

		/// <summary>
		/// A village's rolls for a day - the events they landed on, and what they were for the debug text
		/// </summary>
		private class Plan
		{
			public long Day;
			public List<Entry> Entries = new List<Entry>();

			/// <summary>
			/// The time of day the last of its events started, or -1 before one has
			/// </summary>
			public float LastStart = -1f;
			public string Rolled = "";
		}

		/// <summary>
		/// Each village's roll for today, by its farm, for the world they were made in
		/// </summary>
		private static readonly Dictionary<Vector3, Plan> plans = new Dictionary<Vector3, Plan>();
		private static ZNet plansWorld;

		/// <summary>
		/// When the villages are next checked, in Time.time seconds
		/// </summary>
		private static float nextCheck;

		/// <summary>
		/// Rolls for the day's events of each village this client runs and starts each when it's due, noting on each city
		/// whether its envoy is awaited (see EnvoyRoad) - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck || ZNet.instance == null || EnvMan.instance == null || !ServerCheck.Active)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			ForgetOtherWorlds();
			long today = EnvMan.instance.GetDay();
			float now = DayClock.Now();
			foreach (Village village in Village.Loaded())
			{
				if (village.IsOwner())
				{
					Run(village, today, now);
					if (village.IsCity())
					{
						EnvoyRoad.Note(village);
					}
				}
			}
		}

		/// <summary>
		/// Forgets the rolls made in a world that has been left
		/// </summary>
		private static void ForgetOtherWorlds()
		{
			if (plansWorld != ZNet.instance)
			{
				plans.Clear();
				plansWorld = ZNet.instance;
			}
		}

		/// <summary>
		/// Rolls for a village's events the first time it's checked today, and starts each once its time has come, or
		/// notes it missed once its window has closed
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="today">Today, by the world's clock</param>
		/// <param name="now">The time of day, from 0 at midnight to 1</param>
		private static void Run(Village village, long today, float now)
		{
			if (village.IsCity())
			{
				CityCelebration.Update(village, today, now);
			}
			if (!plans.TryGetValue(village.Farm, out Plan plan) || plan.Day != today)
			{
				if (!CanHost(village))
				{
					return;
				}
				plan = Roll(village, today, now);
				plans[village.Farm] = plan;
			}
			foreach (Entry entry in plan.Entries)
			{
				if (entry.State != State.Waiting)
				{
					continue;
				}
				// A city's guests arrive apart, never two at once (see EventRules.Staggered)
				bool staggered = (entry.Forced || !village.IsCity() || EventRules.Staggered(plan.LastStart, now, EventRules.ArrivalGap));
				// Tried before its window is checked, so an event whose time comes after the window's last check still
				// gets a try at the first check after it
				if (staggered && EventRules.Due(now, entry.At, entry.Forced) && CanHost(village) && entry.Event.CanStart(village))
				{
					Begin(village, entry, today, now);
					if (entry.State == State.Started)
					{
						plan.LastStart = now;
						continue;
					}
				}
				if (!entry.Forced && now >= entry.WindowEnd)
				{
					entry.State = State.Missed;
					if (TestLog.On)
					{
						Plugin.Log.LogInfo("Event missed at " + VillageNames.Get(village) + ": " + entry.Event.Name + " couldn't start by " + EventRules.Clock(entry.WindowEnd));
					}
				}
			}
		}

		/// <summary>
		/// Checks whether an event is still to start at a village today, by this client's rolls for it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="happening">The event</param>
		/// <returns>True when it is</returns>
		internal static bool Expected(Village village, VillageEvent happening)
		{
			if (EnvMan.instance == null || !plans.TryGetValue(village.Farm, out Plan plan) || plan.Day != EnvMan.instance.GetDay())
			{
				return(false);
			}
			return(plan.Entries.Exists((Entry entry) => entry.Event == happening && entry.State == State.Waiting));
		}

		/// <summary>
		/// Checks whether an event happens at a village today, by this client's rolls for it - still to start, or started
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="happening">The event</param>
		/// <returns>True when it does</returns>
		internal static bool Today(Village village, VillageEvent happening)
		{
			if (EnvMan.instance == null || !plans.TryGetValue(village.Farm, out Plan plan) || plan.Day != EnvMan.instance.GetDay())
			{
				return(false);
			}
			return(plan.Entries.Exists((Entry entry) => entry.Event == happening && entry.State != State.Missed));
		}

		/// <summary>
		/// Checks whether a village can have an event now - it has living vikings loaded, and isn't being disbanded
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it can</returns>
		private static bool CanHost(Village village)
		{
			Fireplace fire = village.Fire();
			ZDO fireZdo = ((fire != null && fire.m_nview != null && fire.m_nview.IsValid()) ? fire.m_nview.GetZDO() : null);
			return(!VillageDisband.Gathers(fireZdo) && village.Vikings().Count > 0);
		}

		/// <summary>
		/// Rolls for each of a village's events today that its biome has and that's off its cooldown, each on its own,
		/// and picks the time of day each it lands on starts - leaving out one whose window has already closed
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="today">Today, by the world's clock</param>
		/// <param name="now">The time of day, from 0 at midnight to 1</param>
		/// <returns>The day's plan</returns>
		private static Plan Roll(Village village, long today, float now)
		{
			int biome = VillageCooking.BiomeAt(village.Farm);
			List<VillageEvent> open = All.FindAll((VillageEvent happening) => happening.HappensAt(village, biome) && EventRules.OffCooldown(happening.LastDay(village), happening.CooldownAt(village), today));
			Plan plan = new Plan { Day = today };
			List<string> rolls = new List<string>();
			foreach (VillageEvent happening in open)
			{
				float chance = happening.ChanceAt(village);
				for (int i = 0; i < happening.RollsAt(village); i++)
				{
					float roll = Random.value;
					string rolled = EventRules.DescribeRoll(happening.Name, chance, roll);
					if (EventRules.Happens(chance, roll))
					{
						float windowEnd = happening.WindowEndAt(village);
						float at = EventRules.StartAt(now, happening.WindowStartAt(village), windowEnd, Random.value);
						if (at >= 0f)
						{
							plan.Entries.Add(new Entry { Event = happening, At = at, State = State.Waiting, WindowEnd = windowEnd });
						}
						else
						{
							rolled += ", but too late in the day for it";
						}
					}
					rolls.Add(rolled);
				}
			}
			plan.Rolled = ((open.Count == 0) ? "no event can happen here today" : "rolled " + string.Join(", ", rolls));
			if (TestLog.On)
			{
				Plugin.Log.LogInfo("Event roll at " + VillageNames.Get(village) + " for day " + today + ": " + ((plan.Entries.Count > 0) ? string.Join(", ", plan.Entries.ConvertAll((Entry entry) => entry.Event.Name + " at " + EventRules.Clock(entry.At))) : "none") + " (" + plan.Rolled + ")");
			}
			return(plan);
		}

		/// <summary>
		/// Starts one of a village's events, noting the day on the village's generator for its cooldown - or leaves it
		/// waiting when it couldn't start yet, to try again at the next check
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="entry">The event in its plan for today</param>
		/// <param name="today">Today, by the world's clock</param>
		/// <param name="now">The time of day, from 0 at midnight to 1</param>
		private static void Begin(Village village, Entry entry, long today, float now)
		{
			bool started = ((entry.Starter != null) ? entry.Starter(village) : entry.Event.Start(village));
			if (!started)
			{
				return;
			}
			entry.State = State.Started;
			entry.At = now;
			village.Zdo.Set(entry.Event.LastDayKey, today);
			Plugin.Log.LogInfo("Event at " + VillageNames.Get(village) + ": " + entry.Event.Name + " started at " + EventRules.Clock(now) + " on day " + today);
		}

		/// <summary>
		/// Sets a village's events for today from the console - adding an event to start at once, whatever its chance,
		/// cooldown, biome and window, beside those it already has, in place of the same event's roll - or clearing them
		/// all for none
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="happening">The event, or null for none</param>
		/// <param name="starter">What starts it in place of its own start, or null</param>
		public static void Force(Village village, VillageEvent happening, System.Func<Village, bool> starter = null)
		{
			if (ZNet.instance == null || EnvMan.instance == null)
			{
				return;
			}
			ForgetOtherWorlds();
			long today = EnvMan.instance.GetDay();
			if (happening == null || !plans.TryGetValue(village.Farm, out Plan plan) || plan.Day != today)
			{
				plan = new Plan { Day = today, Rolled = "set from the console" };
				plans[village.Farm] = plan;
			}
			if (happening != null)
			{
				plan.Entries.RemoveAll((Entry entry) => entry.Event == happening);
				plan.Entries.Add(new Entry { Event = happening, At = DayClock.Now(), State = State.Waiting, Forced = true, Starter = starter, WindowEnd = happening.WindowEndAt(village) });
			}
			nextCheck = 0f;
		}

		/// <summary>
		/// Finds an event by its ID
		/// </summary>
		/// <param name="id">The ID, in any case</param>
		/// <returns>The event, or null when there's none</returns>
		public static VillageEvent ById(string id)
		{
			return(All.Find((VillageEvent happening) => string.Equals(happening.Id, id, System.StringComparison.OrdinalIgnoreCase)));
		}

		/// <summary>
		/// Describes a village's events today, the events still on their cooldown, and the traveler, merchant and Dvergr
		/// envoy visiting or that visited lately - what each of the envoy loaded here is doing - for the debug text of its
		/// fire
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The lines, ending in a line break</returns>
		public static string Describe(Village village)
		{
			StringBuilder text = new StringBuilder();
			text.Append("Events today: " + DescribeToday(village) + "\n");
			if (EnvMan.instance == null || ZNet.instance == null)
			{
				return(text.ToString());
			}
			long today = EnvMan.instance.GetDay();
			List<string> cooling = new List<string>();
			foreach (VillageEvent happening in All)
			{
				long last = happening.LastDay(village);
				int cooldown = happening.CooldownAt(village);
				if (!EventRules.OffCooldown(last, cooldown, today))
				{
					cooling.Add(happening.Name + " until day " + (last + cooldown) + ", started day " + last);
				}
			}
			if (cooling.Count > 0)
			{
				text.Append("Event cooldowns: " + string.Join(", ", cooling) + " - today is day " + today + "\n");
			}
			if (village.IsCity())
			{
				text.Append(CityCelebration.DescribeFor(village));
			}
			Traveler.Visit visit = Traveler.VisitOf(village);
			if (visit != null)
			{
				text.Append("Traveler: " + visit.Name + (visit.Dvergr ? ", one of the Dvergr," : "") + " of " + visit.Home + ", from " + visit.From + " to " + visit.To + (visit.Here ? ", visiting" : ", left - talked about for a while yet") + "\n");
				foreach (EnvoyLife dvergr in EnvoyLife.All)
				{
					if (dvergr.IsTraveler() && dvergr.Visits(village) && !dvergr.Gone())
					{
						text.Append("  " + dvergr.LogName() + ": " + dvergr.Describe() + "\n");
					}
				}
			}
			Merchant.Visit merchant = Merchant.VisitOf(village);
			if (merchant != null)
			{
				text.Append("Trader: " + merchant.Name + " of " + merchant.Home + ((merchant.Guard.Length > 0) ? ", guarded by " + merchant.Guard : "") + (merchant.Here ? ", trading" : ", left - talked about for a while yet") + "\n");
			}
			Envoy.Visit envoy = Envoy.VisitOf(village);
			if (envoy != null)
			{
				text.Append("Dvergr envoy: " + ((envoy.Vikings.Count > 0) ? "with " + string.Join(", ", envoy.Vikings) : "no Dvergr vikings named yet") + (envoy.Here ? ", visiting" : ", left - talked about for a while yet") + "\n");
				foreach (EnvoyLife member in EnvoyLife.All)
				{
					if (member.Visits(village) && !member.Gone() && !member.IsTraveler())
					{
						text.Append("  " + member.LogName() + ": " + member.Describe() + "\n");
					}
				}
			}
			return(text.ToString());
		}

		/// <summary>
		/// Describes a village's events today - each and where it stands, then what the rolls were
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The description</returns>
		private static string DescribeToday(Village village)
		{
			if (!village.IsOwner())
			{
				return("rolled by the client that runs the village");
			}
			if (EnvMan.instance == null || ZNet.instance == null || plansWorld != ZNet.instance || !plans.TryGetValue(village.Farm, out Plan plan) || plan.Day != EnvMan.instance.GetDay())
			{
				return("not rolled yet - waiting for living vikings, and not while the village is being disbanded");
			}
			string events = ((plan.Entries.Count > 0) ? string.Join("; ", plan.Entries.ConvertAll(DescribeEntry)) : "none");
			return(events + " (" + plan.Rolled + ")");
		}

		/// <summary>
		/// Describes one of a village's events today and where it stands
		/// </summary>
		/// <param name="entry">The event in its plan for today</param>
		/// <returns>The description</returns>
		private static string DescribeEntry(Entry entry)
		{
			switch (entry.State)
			{
				case State.Started:
				{
					return(entry.Event.Name + ", started at " + EventRules.Clock(entry.At));
				}
				case State.Missed:
				{
					return(entry.Event.Name + ", missed - it couldn't start by " + EventRules.Clock(entry.WindowEnd));
				}
				default:
				{
					return(entry.Event.Name + (entry.Forced ? " as soon as it can start" : " at " + EventRules.Clock(entry.At) + ", or as soon after as it can start until " + EventRules.Clock(entry.WindowEnd)));
				}
			}
		}
	}
}
