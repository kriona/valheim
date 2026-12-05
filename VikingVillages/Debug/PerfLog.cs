using System.Collections.Generic;
using System.Diagnostics;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Adds up where the time goes while a test run is going, by section - the game's update lists, each kind of AI's
	/// update and fixed update, navmesh paths and the pieces' wear and support, and the parts of a village viking's AI
	/// (before and after the game's AI and their parts, its village life and its parts, checking the fire and for work,
	/// picking a job and each job's tick by job, walking, and the city's range checks, roads and road routing), the
	/// finders a job is picked by and what they work out, like the village's missing and damaged pieces - and writes it
	/// with each snapshot as a table, the costliest first, along with how much of each frame went on the vikings' AI
	/// (see TestLog.Snapshot and TestLog.TimeFrame)
	/// </summary>
	/// <remarks>
	/// A section can sit inside another - a job's tick inside the viking's village life, inside its AI update, inside the
	/// game's AI list - so their times overlap rather than adding up. Nothing is timed while no run is going: Start gives
	/// 0 and End does nothing with it
	/// </remarks>
	internal static class PerfLog
	{
		/// <summary>
		/// The groups the sections are in
		/// </summary>
		internal const string ListGroup = "Game list";
		internal const string AIGroup = "AI update";
		internal const string FixedGroup = "Fixed update";
		internal const string GameGroup = "Game";
		internal const string LifeGroup = "Viking";
		internal const string ChoiceGroup = "Pick job";
		internal const string TickGroup = "Job tick";
		internal const string FindGroup = "Find work";

		/// <summary>
		/// How many sections a snapshot writes at most, the costliest
		/// </summary>
		private const int ReportMost = 30;

		/// <summary>
		/// The time spent in one section since the last snapshot - in all, in its slowest call, and how many calls
		/// </summary>
		internal class Section
		{
			public long Ticks;
			public long Worst;
			public int Calls;
		}

		private static readonly Dictionary<(string Group, string Name), Section> sections = new Dictionary<(string Group, string Name), Section>();

		/// <summary>
		/// The Stopwatch time the vikings' AI updates took this frame, and since the last snapshot - in all, in the frame
		/// they took longest in, and how many frames
		/// </summary>
		private static long vikingFrameTicks;
		private static long vikingTicks;
		private static long vikingWorstFrame;
		private static int vikingFrames;

		/// <summary>
		/// When the sections started adding up, as a Stopwatch timestamp
		/// </summary>
		private static long since;

		/// <summary>
		/// Gets the time to start timing a section from, or 0 when no run is going, so nothing is timed
		/// </summary>
		/// <returns>The Stopwatch timestamp, or 0</returns>
		public static long Start()
		{
			return(TestLog.On ? Stopwatch.GetTimestamp() : 0L);
		}

		/// <summary>
		/// Adds the time since a start to a section
		/// </summary>
		/// <param name="group">The section's group, like TickGroup</param>
		/// <param name="name">The section's name, like a job's</param>
		/// <param name="start">When it started, from Start, or 0 when it wasn't timed</param>
		public static void End(string group, string name, long start)
		{
			if (start != 0L)
			{
				Add(group, name, Stopwatch.GetTimestamp() - start);
			}
		}

		/// <summary>
		/// Adds the time since a start to a section, and starts timing the next section from now - for a run of sections
		/// one after another, like the finders a viking looks for work with
		/// </summary>
		/// <param name="group">The section's group, like FindGroup</param>
		/// <param name="name">The section's name</param>
		/// <param name="start">When it started, from Start, or 0 when it wasn't timed</param>
		/// <returns>The time to start timing the next section from, or 0 when no run is going</returns>
		public static long Next(string group, string name, long start)
		{
			End(group, name, start);
			return(Start());
		}

		/// <summary>
		/// Adds the time since a start to a section named after an object's class, like a job's - working the name out
		/// only when it was timed
		/// </summary>
		/// <param name="group">The section's group, like TickGroup</param>
		/// <param name="named">The object, or null</param>
		/// <param name="start">When it started, from Start, or 0 when it wasn't timed</param>
		public static void EndOf(string group, object named, long start)
		{
			if (start != 0L)
			{
				Add(group, ((named != null) ? named.GetType().Name : "none"), Stopwatch.GetTimestamp() - start);
			}
		}

		/// <summary>
		/// Adds a call's time to a section
		/// </summary>
		/// <param name="group">The section's group</param>
		/// <param name="name">The section's name</param>
		/// <param name="ticks">How long the call took, in Stopwatch ticks</param>
		internal static void Add(string group, string name, long ticks)
		{
			if (!sections.TryGetValue((group, name), out Section section))
			{
				section = new Section();
				sections[(group, name)] = section;
			}
			section.Ticks += ticks;
			section.Calls++;
			if (ticks > section.Worst)
			{
				section.Worst = ticks;
			}
		}

		/// <summary>
		/// Adds an AI's update to its kind's section - a village viking's counting toward the frame's viking AI too
		/// </summary>
		/// <param name="item">The AI</param>
		/// <param name="ticks">How long its update took, in Stopwatch ticks</param>
		public static void AddAI(IUpdateAI item, long ticks)
		{
			Add(AIGroup, ((item != null) ? item.GetType().Name : "destroyed"), ticks);
			if (item is VikingAI)
			{
				vikingFrameTicks += ticks;
			}
		}

		/// <summary>
		/// Ends the frame's viking AI, adding it to the snapshot's
		/// </summary>
		/// <returns>How long the vikings' AI updates took this frame, in seconds</returns>
		public static double EndFrame()
		{
			long ticks = vikingFrameTicks;
			vikingFrameTicks = 0L;
			vikingTicks += ticks;
			vikingFrames++;
			if (ticks > vikingWorstFrame)
			{
				vikingWorstFrame = ticks;
			}
			return((double)ticks / Stopwatch.Frequency);
		}

		/// <summary>
		/// Starts adding up from nothing, as a run starts
		/// </summary>
		public static void Clear()
		{
			sections.Clear();
			vikingFrameTicks = 0L;
			vikingTicks = 0L;
			vikingWorstFrame = 0L;
			vikingFrames = 0;
			since = Stopwatch.GetTimestamp();
		}

		/// <summary>
		/// Writes the time since the last snapshot - how much of each frame went on the vikings' AI, and then the
		/// costliest sections - and starts adding up from nothing again
		/// </summary>
		public static void Report()
		{
			long now = Stopwatch.GetTimestamp();
			double seconds = (double)(now - since) / Stopwatch.Frequency;
			double frequency = Stopwatch.Frequency;
			double average = ((vikingFrames > 0) ? vikingTicks / frequency / vikingFrames : 0.0);
			Plugin.Log.LogInfo("Perf: the vikings' AI took " + Milliseconds(average) + "ms a frame on average and " + Milliseconds(vikingWorstFrame / frequency) + "ms at most, over " + vikingFrames + " frames");
			foreach (string line in Lines(sections, seconds, Stopwatch.Frequency, ReportMost))
			{
				Plugin.Log.LogInfo("Perf: " + line);
			}
			Clear();
			since = now;
		}

		/// <summary>
		/// Describes the costliest sections, one a line - how many milliseconds a second each took, how many calls and how
		/// long they took on average and at most
		/// </summary>
		/// <param name="all">The sections, by group and name</param>
		/// <param name="seconds">How long they were added up over, in seconds</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <param name="most">How many sections to describe at most, leaving out the rest with a line counting them</param>
		/// <returns>The lines, the costliest first</returns>
		internal static List<string> Lines(Dictionary<(string Group, string Name), Section> all, double seconds, long frequency, int most)
		{
			List<KeyValuePair<(string Group, string Name), Section>> sorted = new List<KeyValuePair<(string Group, string Name), Section>>(all);
			sorted.Sort((KeyValuePair<(string Group, string Name), Section> a, KeyValuePair<(string Group, string Name), Section> b) => b.Value.Ticks.CompareTo(a.Value.Ticks));
			List<string> lines = new List<string>();
			double perSecond = ((seconds > 0.0) ? 1.0 / seconds : 0.0);
			for (int i = 0; i < sorted.Count && i < most; i++)
			{
				Section section = sorted[i].Value;
				double total = (double)section.Ticks / frequency;
				double average = ((section.Calls > 0) ? total / section.Calls : 0.0);
				lines.Add(sorted[i].Key.Group + ": " + sorted[i].Key.Name + " - " + Milliseconds(total * perSecond) + "ms a second, " + section.Calls + " calls, " + Milliseconds(average) + "ms on average, " + Milliseconds((double)section.Worst / frequency) + "ms at most");
			}
			if (most > 0 && sorted.Count > most)
			{
				lines.Add((sorted.Count - most) + " more sections, each under " + Milliseconds((double)sorted[most - 1].Value.Ticks / frequency * perSecond) + "ms a second");
			}
			return(lines);
		}

		/// <summary>
		/// Writes a time in seconds as milliseconds, to a hundredth of one
		/// </summary>
		/// <param name="seconds">The time, in seconds</param>
		/// <returns>The milliseconds</returns>
		internal static string Milliseconds(double seconds)
		{
			return((seconds * 1000.0).ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Gives the sections added up so far, for the tests
		/// </summary>
		internal static Dictionary<(string Group, string Name), Section> Sections => sections;
	}
}
