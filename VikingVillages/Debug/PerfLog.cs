using System.Collections.Generic;
using System.Diagnostics;
using Kriona.Vikings;
using UnityEngine.Profiling;
using UnityEngine.Scripting;

namespace VikingVillages
{
	/// <summary>
	/// Adds up where the time goes while a test run is going, by section - the game's update lists, each kind of AI's
	/// update and fixed update, navmesh paths and the pieces' wear and support, and the parts of a village viking's AI
	/// (before and after the game's AI and their parts, its village life and its parts, checking the fire and for work,
	/// picking a job and each job's tick by job, walking, and the city's range checks, roads and road routing), the
	/// finders a job is picked by and what they work out, like the village's missing and damaged pieces, and the parts of
	/// a Dvergr envoy's day - and writes it
	/// with each snapshot as a table, the costliest first, then the sections that allocated the most on the managed
	/// heap (see AllocatedSince), the costliest of the frame's steps (see FrameLog) and the scripts' own updates (see
	/// ScriptLog), along with how much of each frame went on the vikings' AI, how many garbage collections there were and
	/// how much the managed heap grew (see TestLog.Snapshot and TestLog.TimeFrame)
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
		internal const string BeforeGroup = "Before the AI";
		internal const string ChoiceGroup = "Pick job";
		internal const string BeginGroup = "Begin job";
		internal const string TickGroup = "Job tick";
		internal const string FindGroup = "Find work";
		internal const string ModGroup = "Mod update";
		internal const string EnvoyGroup = "Envoy";
		internal const string FrameGroup = "Frame";

		/// <summary>
		/// The section of the game's list of creatures' AI, which it goes through at a fixed rate (see MonoUpdaters)
		/// </summary>
		internal const string AIList = "MonoUpdaters.FixedUpdate.BaseAI";

		/// <summary>
		/// How many sections a snapshot writes at most, the costliest - and those of BeforeGroup, the parts of a viking's
		/// update before its AI, whatever their cost (see Lines)
		/// </summary>
		private const int ReportMost = 30;

		/// <summary>
		/// How many sections a snapshot writes at most in its table of what allocated the most
		/// </summary>
		private const int ReportAllocatingMost = 20;

		/// <summary>
		/// How many of the frame's steps a snapshot writes at most, the costliest (see FrameLog)
		/// </summary>
		private const int ReportFrameMost = 15;

		/// <summary>
		/// The time spent in one section since the last snapshot - in all, in its slowest call, and how many calls - and
		/// about how much it allocated on the managed heap, in bytes (see AllocatedSince)
		/// </summary>
		internal class Section
		{
			public long Ticks;
			public long Worst;
			public int Calls;
			public long Bytes;
		}

		private static readonly Dictionary<(string Group, string Name), Section> sections = new Dictionary<(string Group, string Name), Section>();

		/// <summary>
		/// How many sections a slow update's line names at most, the slowest, and the least time one of them takes to be
		/// named, in milliseconds - the rest are only counted (see TraceNote)
		/// </summary>
		internal const int TraceMost = 20;
		internal const double TraceLeast = 0.1;

		/// <summary>
		/// The time each section took, and how many times it ran, inside the one object's update being traced (see
		/// BeginTrace), and how many traces are open - an update traced inside another adds to the outer one's
		/// </summary>
		private static readonly Dictionary<(string Group, string Name), (long Ticks, int Calls)> traced = new Dictionary<(string Group, string Name), (long Ticks, int Calls)>();
		private static int traceDepth;

		/// <summary>
		/// Starts noting the time each section takes inside one object's update, for the line written when it's slow
		/// (see TraceNote) - forgetting the last update's, unless this one runs inside it
		/// </summary>
		public static void BeginTrace()
		{
			if (traceDepth == 0)
			{
				traced.Clear();
			}
			traceDepth++;
		}

		/// <summary>
		/// Stops noting the sections' time for the update BeginTrace started
		/// </summary>
		public static void EndTrace()
		{
			if (traceDepth > 0)
			{
				traceDepth--;
			}
		}

		/// <summary>
		/// Gets the sections noted inside the update being traced, by group and name
		/// </summary>
		internal static Dictionary<(string Group, string Name), (long Ticks, int Calls)> Traced => traced;

		/// <summary>
		/// Describes the slowest sections an update took its time in, for its slow line - each with its milliseconds and,
		/// when it ran more than once, how many times - then how many more there were and the time they took in all, so
		/// many small ones adding up show. A section can sit inside another, so their times overlap
		/// </summary>
		/// <param name="all">The sections noted inside the update, by group and name</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <param name="most">How many sections to name at most</param>
		/// <param name="least">The least time a section takes to be named, in milliseconds - the slowest is named
		/// whatever it took</param>
		/// <returns>The words, starting with " - ", or nothing when no section was noted</returns>
		internal static string TraceNote(Dictionary<(string Group, string Name), (long Ticks, int Calls)> all, long frequency, int most, double least)
		{
			if (all.Count == 0 || most <= 0)
			{
				return("");
			}
			List<KeyValuePair<(string Group, string Name), (long Ticks, int Calls)>> sorted = new List<KeyValuePair<(string Group, string Name), (long Ticks, int Calls)>>(all);
			sorted.Sort((KeyValuePair<(string Group, string Name), (long Ticks, int Calls)> a, KeyValuePair<(string Group, string Name), (long Ticks, int Calls)> b) => b.Value.Ticks.CompareTo(a.Value.Ticks));
			List<string> parts = new List<string>();
			long restTicks = 0L;
			int rest = 0;
			for (int i = 0; i < sorted.Count; i++)
			{
				(long ticks, int calls) = sorted[i].Value;
				if (i >= most || (i > 0 && ticks * 1000.0 / frequency < least))
				{
					restTicks += ticks;
					rest++;
					continue;
				}
				parts.Add(sorted[i].Key.Group + ": " + sorted[i].Key.Name + " " + Milliseconds((double)ticks / frequency) + "ms" + ((calls > 1) ? " (" + calls + " times)" : ""));
			}
			if (rest > 0)
			{
				parts.Add("and " + rest + " more, " + Milliseconds((double)restTicks / frequency) + "ms in all");
			}
			return(" - its slowest parts, which nest: " + string.Join(", ", parts));
		}

		/// <summary>
		/// The managed thread the game runs on, as noted when a run starts (see Clear) - the sections are only added up
		/// there, so code that can also run on another thread, like the plugin's log, checks OnMainThread first
		/// </summary>
		private static int mainThread = -1;

		/// <summary>
		/// Checks whether the calling code runs on the game's own thread, where the sections can be timed
		/// </summary>
		public static bool OnMainThread => (System.Threading.Thread.CurrentThread.ManagedThreadId == mainThread);

		/// <summary>
		/// The managed heap in use when each section timed this frame started, by its Start timestamp, for how much it
		/// allocated (see AllocatedSince) - emptied as each frame ends, since a section that ends early, like the parts of
		/// a viking's update it returns from partway, never takes its entry out
		/// </summary>
		private static readonly Dictionary<long, long> heapAtStart = new Dictionary<long, long>();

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
		/// The garbage collections counted when the last frame ended and when the sections started adding up, and how
		/// many fell in the last frame
		/// </summary>
		private static int collectionsAtFrame;
		private static int collectionsSince;
		private static int frameCollections;

		/// <summary>
		/// The managed heap in use when the last frame ended, and how much it grew over the frames since the sections
		/// started adding up, leaving out the frames it shrank in, in bytes - about what was allocated in that time, short
		/// of what was allocated in the frames a garbage collection fell in
		/// </summary>
		private static long heapUsedAt;
		private static long heapGrowth;

		/// <summary>
		/// How many garbage collections fell in the last frame EndFrame ended
		/// </summary>
		internal static int FrameCollections => frameCollections;

		/// <summary>
		/// Gets the time to start timing a section from, or 0 when no run is going, so nothing is timed - noting the
		/// managed heap in use then, for how much the section allocates (see AllocatedSince)
		/// </summary>
		/// <returns>The Stopwatch timestamp, or 0</returns>
		public static long Start()
		{
			if (!TestLog.On)
			{
				return(0L);
			}
			long start = Stopwatch.GetTimestamp();
			heapAtStart[start] = Profiler.GetMonoUsedSizeLong();
			return(start);
		}

		/// <summary>
		/// Works out about how much was allocated on the managed heap since a section started - how much the heap in use
		/// grew, which the collector counts a block at a time, so it adds up only over many calls, and which leaves out a
		/// call a garbage collection fell in, as the heap shrank in it
		/// </summary>
		/// <param name="start">When the section started, from Start, or 0 when it wasn't timed</param>
		/// <returns>The bytes, or 0 when it wasn't timed or started in an earlier frame</returns>
		public static long AllocatedSince(long start)
		{
			if (start == 0L || !heapAtStart.TryGetValue(start, out long before))
			{
				return(0L);
			}
			return(HeapGrowth(before, Profiler.GetMonoUsedSizeLong()));
		}

		/// <summary>
		/// Gets the managed heap in use when a section timed this frame started (see Start)
		/// </summary>
		/// <param name="start">When the section started, from Start, or 0 when it wasn't timed</param>
		/// <returns>The bytes, or 0 when it wasn't timed or started in an earlier frame</returns>
		public static long HeapAt(long start)
		{
			if (start == 0L || !heapAtStart.TryGetValue(start, out long used))
			{
				return(0L);
			}
			return(used);
		}

		/// <summary>
		/// Adds the time since a start to a section, with what it allocated
		/// </summary>
		/// <param name="group">The section's group, like TickGroup</param>
		/// <param name="name">The section's name, like a job's</param>
		/// <param name="start">When it started, from Start, or 0 when it wasn't timed</param>
		public static void End(string group, string name, long start)
		{
			if (start != 0L)
			{
				Add(group, name, Stopwatch.GetTimestamp() - start, AllocatedSince(start));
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
				Add(group, ((named != null) ? named.GetType().Name : "none"), Stopwatch.GetTimestamp() - start, AllocatedSince(start));
			}
		}

		/// <summary>
		/// Adds a call's time to a section, with what it allocated
		/// </summary>
		/// <param name="group">The section's group</param>
		/// <param name="name">The section's name</param>
		/// <param name="ticks">How long the call took, in Stopwatch ticks</param>
		/// <param name="bytes">About how much it allocated on the managed heap, in bytes (see AllocatedSince)</param>
		internal static void Add(string group, string name, long ticks, long bytes)
		{
			if (!sections.TryGetValue((group, name), out Section section))
			{
				section = new Section();
				sections[(group, name)] = section;
			}
			section.Ticks += ticks;
			section.Bytes += bytes;
			section.Calls++;
			if (ticks > section.Worst)
			{
				section.Worst = ticks;
			}
			if (traceDepth > 0)
			{
				traced.TryGetValue((group, name), out (long Ticks, int Calls) had);
				traced[(group, name)] = (had.Ticks + ticks, had.Calls + 1);
			}
		}

		/// <summary>
		/// Adds an AI's update to its kind's section - a village viking's counting toward the frame's viking AI too
		/// </summary>
		/// <param name="item">The AI</param>
		/// <param name="ticks">How long its update took, in Stopwatch ticks</param>
		/// <param name="bytes">About how much it allocated on the managed heap, in bytes (see AllocatedSince)</param>
		public static void AddAI(IUpdateAI item, long ticks, long bytes)
		{
			Add(AIGroup, ((item != null) ? item.GetType().Name : "destroyed"), ticks, bytes);
			if (item is VikingAI)
			{
				vikingFrameTicks += ticks;
			}
		}

		/// <summary>
		/// Ends the frame's viking AI, adding it to the snapshot's, and notes the garbage collections that fell in the
		/// frame and how much the managed heap grew in it
		/// </summary>
		/// <returns>How long the vikings' AI updates took this frame, in seconds</returns>
		public static double EndFrame()
		{
			int collections = System.GC.CollectionCount(0);
			frameCollections = collections - collectionsAtFrame;
			collectionsAtFrame = collections;
			long used = Profiler.GetMonoUsedSizeLong();
			heapGrowth += HeapGrowth(heapUsedAt, used);
			heapUsedAt = used;
			heapAtStart.Clear();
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
		/// Starts adding up from nothing, as a run starts on the game's own thread
		/// </summary>
		public static void Clear()
		{
			mainThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
			sections.Clear();
			heapAtStart.Clear();
			traced.Clear();
			traceDepth = 0;
			vikingFrameTicks = 0L;
			vikingTicks = 0L;
			vikingWorstFrame = 0L;
			vikingFrames = 0;
			since = Stopwatch.GetTimestamp();
			collectionsSince = System.GC.CollectionCount(0);
			collectionsAtFrame = collectionsSince;
			frameCollections = 0;
			heapUsedAt = Profiler.GetMonoUsedSizeLong();
			heapGrowth = 0L;
		}

		/// <summary>
		/// Writes how the game collects garbage, once as a run starts - incrementally, a slice of time a frame, or all at
		/// once, stopping the game while it does
		/// </summary>
		public static void ReportCollector()
		{
			Plugin.Log.LogInfo("Perf: " + CollectorLine(GarbageCollector.isIncremental, GarbageCollector.incrementalTimeSliceNanoseconds));
		}

		/// <summary>
		/// Describes how the game collects garbage
		/// </summary>
		/// <param name="incremental">Whether it collects incrementally</param>
		/// <param name="sliceNanoseconds">The longest it collects for in a frame when it does, in nanoseconds</param>
		/// <returns>The description</returns>
		internal static string CollectorLine(bool incremental, ulong sliceNanoseconds)
		{
			if (!incremental)
			{
				return("the game collects garbage all at once, stopping the game while it does");
			}
			return("the game collects garbage incrementally, in slices of up to " + Milliseconds(sliceNanoseconds / 1000000000.0) + "ms a frame");
		}

		/// <summary>
		/// Describes the garbage collections since the sections started adding up and how the managed heap grew in that
		/// time
		/// </summary>
		/// <param name="collections">How many garbage collections there were</param>
		/// <param name="seconds">How long they were counted over, in seconds</param>
		/// <param name="growth">How much the managed heap grew over the frames it didn't shrink in, in bytes</param>
		/// <param name="used">The managed heap in use now, in bytes</param>
		/// <param name="heap">The managed heap's size now, in bytes</param>
		/// <returns>The description</returns>
		internal static string CollectionsLine(int collections, double seconds, long growth, long used, long heap)
		{
			string count = ((collections == 1) ? "1 garbage collection" : collections + " garbage collections");
			string every = ((collections > 0 && seconds > 0.0) ? ", one every " + (seconds / collections).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "s" : "");
			double perSecond = ((seconds > 0.0) ? growth / seconds : 0.0);
			return(count + every + " - the managed heap grew by " + Megabytes(growth) + "MB in all, " + (perSecond / Megabyte).ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "MB a second, and stands at " + Megabytes(used) + "MB in use of " + Megabytes(heap) + "MB");
		}

		/// <summary>
		/// Describes the managed heap - how much of it is in use, of its size
		/// </summary>
		/// <param name="used">The managed heap in use, in bytes</param>
		/// <param name="heap">The managed heap's size, in bytes</param>
		/// <returns>The description</returns>
		internal static string HeapNote(long used, long heap)
		{
			return("the managed heap at " + Megabytes(used) + "MB in use of " + Megabytes(heap) + "MB");
		}

		/// <summary>
		/// Describes the managed heap as it is now (see HeapNote)
		/// </summary>
		/// <returns>The description</returns>
		public static string HeapNow()
		{
			return(HeapNote(Profiler.GetMonoUsedSizeLong(), Profiler.GetMonoHeapSizeLong()));
		}

		/// <summary>
		/// Works out how much the managed heap grew from one frame to the next, leaving out a frame it shrank in, as a
		/// garbage collection fell in it, and the first frame, with nothing before it
		/// </summary>
		/// <param name="before">The heap in use when the last frame ended, in bytes, or 0 before the first</param>
		/// <param name="after">The heap in use now, in bytes</param>
		/// <returns>How much it grew, in bytes, or 0</returns>
		internal static long HeapGrowth(long before, long after)
		{
			return((before > 0L && after > before) ? after - before : 0L);
		}

		/// <summary>
		/// Bytes in a megabyte
		/// </summary>
		private const double Megabyte = 1024.0 * 1024.0;

		/// <summary>
		/// Writes a number of bytes as whole megabytes
		/// </summary>
		/// <param name="bytes">The bytes</param>
		/// <returns>The megabytes</returns>
		internal static string Megabytes(long bytes)
		{
			return((bytes / Megabyte).ToString("F0", System.Globalization.CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Writes the time since the last snapshot - how much of each frame and each second went on the vikings' AI, then
		/// the costliest sections, those that allocated the most, the costliest of the frame's steps (see FrameLog), the
		/// scripts' own updates (see ScriptLog), the creatures loaded and the Mod update sections in all - to the run's
		/// file alone (see TestLog.WriteInfo), and starts adding up from nothing again
		/// </summary>
		public static void Report()
		{
			long now = Stopwatch.GetTimestamp();
			double seconds = (double)(now - since) / Stopwatch.Frequency;
			TestLog.WriteInfo("Perf: " + AILine(vikingTicks, vikingWorstFrame, vikingFrames, seconds, Stopwatch.Frequency));
			TestLog.WriteInfo("Perf: " + CollectionsLine(System.GC.CollectionCount(0) - collectionsSince, seconds, heapGrowth, Profiler.GetMonoUsedSizeLong(), Profiler.GetMonoHeapSizeLong()));
			foreach (string line in Lines(sections, seconds, Stopwatch.Frequency, ReportMost, BeforeGroup))
			{
				TestLog.WriteInfo("Perf: " + line);
			}
			foreach (string line in AllocationLines(sections, seconds, ReportAllocatingMost))
			{
				TestLog.WriteInfo("Perf: allocated by " + line);
			}
			Dictionary<(string Group, string Name), Section> steps = FrameLog.Take();
			foreach (string line in Lines(steps, seconds, Stopwatch.Frequency, ReportFrameMost))
			{
				TestLog.WriteInfo("Perf: " + line);
			}
			foreach (string line in ScriptLog.Take(steps, seconds, vikingFrames))
			{
				TestLog.WriteInfo("Perf: " + line);
			}
			TestLog.WriteInfo("Perf: " + LoadedLine(sections));
			TestLog.WriteInfo("Perf: " + ModUpdateLine(sections, seconds, vikingFrames, Stopwatch.Frequency));
			Clear();
			since = now;
			ScriptLog.FindLoaded();
		}

		/// <summary>
		/// Leaves a time out of what the sections are added up over, like the time taking the scripts' timing off takes as
		/// a run ends (see ScriptLog.Stop)
		/// </summary>
		/// <param name="ticks">The time, in Stopwatch ticks</param>
		public static void LeaveOut(long ticks)
		{
			since += ticks;
		}

		/// <summary>
		/// Describes how many vikings of each kind and other creatures were loaded on average - how many of each kind of AI
		/// was updated each time the game went through its list of them
		/// </summary>
		/// <param name="all">The sections, by group and name</param>
		/// <returns>The line, without its "Perf: "</returns>
		internal static string LoadedLine(Dictionary<(string Group, string Name), Section> all)
		{
			int passes = (all.TryGetValue((ListGroup, AIList), out Section list) ? list.Calls : 0);
			int pc = 0;
			int npc = 0;
			int dvergr = 0;
			int others = 0;
			foreach (KeyValuePair<(string Group, string Name), Section> entry in all)
			{
				if (entry.Key.Group != AIGroup)
				{
					continue;
				}
				if (entry.Key.Name == nameof(PCVikingAI))
				{
					pc += entry.Value.Calls;
				}
				else if (entry.Key.Name == nameof(NPCVikingAI))
				{
					npc += entry.Value.Calls;
				}
				else if (entry.Key.Name == nameof(DvergrVikingAI))
				{
					dvergr += entry.Value.Calls;
				}
				else
				{
					others += entry.Value.Calls;
				}
			}
			return("loaded on average: " + Average(pc, passes) + " PC Vikings, " + Average(npc, passes) + " NPC Vikings, " + Average(dvergr, passes) + " Dvergr Vikings and " + Average(others, passes) + " other creatures");
		}

		/// <summary>
		/// Writes a count over a number of times as an average, to a tenth
		/// </summary>
		/// <param name="count">The count</param>
		/// <param name="times">How many times it's over</param>
		/// <returns>The average, or 0.0 over none</returns>
		private static string Average(int count, int times)
		{
			return(((times > 0) ? (double)count / times : 0.0).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Describes what the sections of ModGroup, most of them the parts of the plugin's own update, took in all, since
		/// each can be too cheap to be among the sections written - a section inside another counts in both
		/// </summary>
		/// <param name="all">The sections, by group and name</param>
		/// <param name="seconds">How long they were added up over, in seconds</param>
		/// <param name="frames">How many frames that was</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <returns>The line, without its "Perf: "</returns>
		internal static string ModUpdateLine(Dictionary<(string Group, string Name), Section> all, double seconds, int frames, double frequency)
		{
			long ticks = 0L;
			int parts = 0;
			foreach (KeyValuePair<(string Group, string Name), Section> entry in all)
			{
				if (entry.Key.Group == ModGroup)
				{
					ticks += entry.Value.Ticks;
					parts++;
				}
			}
			double total = ticks / frequency;
			return("the " + parts + " " + ModGroup + " sections took " + Milliseconds((seconds > 0.0) ? total / seconds : 0.0) + "ms a second in all, " + Milliseconds((frames > 0) ? total / frames : 0.0) + "ms a frame");
		}

		/// <summary>
		/// Describes how much the vikings' AI took - milliseconds a frame on average and in the costliest frame, and
		/// milliseconds a second, which holds steady when the frame rate falls with the same work, since the AI updates at
		/// a fixed rate
		/// </summary>
		/// <param name="ticks">Stopwatch ticks the vikings' AI took in all</param>
		/// <param name="worst">Stopwatch ticks it took in its costliest frame</param>
		/// <param name="frames">How many frames it was timed over</param>
		/// <param name="seconds">How long it was timed over, in seconds</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <returns>The line, without its "Perf: "</returns>
		internal static string AILine(long ticks, long worst, int frames, double seconds, double frequency)
		{
			double total = ticks / frequency;
			double average = ((frames > 0) ? total / frames : 0.0);
			double perSecond = ((seconds > 0.0) ? total / seconds : 0.0);
			return("the vikings' AI took " + Milliseconds(average) + "ms a frame on average and " + Milliseconds(worst / frequency) + "ms at most, over " + frames + " frames, " + Milliseconds(perSecond) + "ms a second");
		}

		/// <summary>
		/// Describes the costliest sections, one a line - how many milliseconds a second each took, how many calls and how
		/// long they took on average and at most - and every section of a group that's always described, whatever its
		/// cost, in its place among the rest
		/// </summary>
		/// <param name="all">The sections, by group and name</param>
		/// <param name="seconds">How long they were added up over, in seconds</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <param name="most">How many sections to describe at most, leaving out the rest with a line counting them</param>
		/// <param name="always">The group whose sections are all described, or null</param>
		/// <returns>The lines, the costliest first</returns>
		internal static List<string> Lines(Dictionary<(string Group, string Name), Section> all, double seconds, long frequency, int most, string always = null)
		{
			List<KeyValuePair<(string Group, string Name), Section>> sorted = new List<KeyValuePair<(string Group, string Name), Section>>(all);
			sorted.Sort((KeyValuePair<(string Group, string Name), Section> a, KeyValuePair<(string Group, string Name), Section> b) => b.Value.Ticks.CompareTo(a.Value.Ticks));
			List<string> lines = new List<string>();
			double perSecond = ((seconds > 0.0) ? 1.0 / seconds : 0.0);
			int left = 0;
			long leftMost = 0L;
			for (int i = 0; i < sorted.Count; i++)
			{
				if (i >= most && sorted[i].Key.Group != always)
				{
					left++;
					leftMost = System.Math.Max(leftMost, sorted[i].Value.Ticks);
					continue;
				}
				Section section = sorted[i].Value;
				double total = (double)section.Ticks / frequency;
				double average = ((section.Calls > 0) ? total / section.Calls : 0.0);
				lines.Add(sorted[i].Key.Group + ": " + sorted[i].Key.Name + " - " + Milliseconds(total * perSecond) + "ms a second, " + section.Calls + " calls, " + Milliseconds(average) + "ms on average, " + Milliseconds((double)section.Worst / frequency) + "ms at most, allocating " + MegabytesFine(section.Bytes * perSecond) + "MB a second");
			}
			if (left > 0)
			{
				lines.Add(left + " more sections, each " + Milliseconds((double)leftMost / frequency * perSecond) + "ms a second or less");
			}
			return(lines);
		}

		/// <summary>
		/// Describes the sections that allocated the most on the managed heap, one a line - how many megabytes a second
		/// each allocated and how many kilobytes a call on average - leaving out those that allocated nothing
		/// </summary>
		/// <param name="all">The sections, by group and name</param>
		/// <param name="seconds">How long they were added up over, in seconds</param>
		/// <param name="most">How many sections to describe at most, leaving out the rest with a line counting them</param>
		/// <returns>The lines, the most allocating first</returns>
		internal static List<string> AllocationLines(Dictionary<(string Group, string Name), Section> all, double seconds, int most)
		{
			List<KeyValuePair<(string Group, string Name), Section>> sorted = new List<KeyValuePair<(string Group, string Name), Section>>();
			foreach (KeyValuePair<(string Group, string Name), Section> entry in all)
			{
				if (entry.Value.Bytes > 0L)
				{
					sorted.Add(entry);
				}
			}
			sorted.Sort((KeyValuePair<(string Group, string Name), Section> a, KeyValuePair<(string Group, string Name), Section> b) => b.Value.Bytes.CompareTo(a.Value.Bytes));
			List<string> lines = new List<string>();
			double perSecond = ((seconds > 0.0) ? 1.0 / seconds : 0.0);
			for (int i = 0; i < sorted.Count && i < most; i++)
			{
				Section section = sorted[i].Value;
				double perCall = ((section.Calls > 0) ? (double)section.Bytes / section.Calls / 1024.0 : 0.0);
				lines.Add(sorted[i].Key.Group + ": " + sorted[i].Key.Name + " - " + MegabytesFine(section.Bytes * perSecond) + "MB a second, " + perCall.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "KB a call on average");
			}
			if (most > 0 && sorted.Count > most)
			{
				lines.Add((sorted.Count - most) + " more sections, each under " + MegabytesFine(sorted[most - 1].Value.Bytes * perSecond) + "MB a second");
			}
			return(lines);
		}

		/// <summary>
		/// Writes a number of bytes as megabytes, to a hundredth of one
		/// </summary>
		/// <param name="bytes">The bytes</param>
		/// <returns>The megabytes</returns>
		internal static string MegabytesFine(double bytes)
		{
			return((bytes / Megabyte).ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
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
