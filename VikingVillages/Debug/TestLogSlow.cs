using System.Diagnostics;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.Profiling;

namespace VikingVillages
{
	/// <summary>
	/// Times the lists of objects the game updates (see MonoUpdatersExtra) while a test run is going, and each AI and
	/// fixed update in them, adding each to the run's PerfLog and writing any that takes SlowListTime or SlowObjectTime
	/// or longer, so a long frame names where it went (see TestLogAIListPatch and the patches beside it)
	/// </summary>
	internal static class TestLogSlow
	{
		/// <summary>
		/// How long a list and a single object's update take to be written, in seconds
		/// </summary>
		public const double SlowListTime = 0.05;
		public const double SlowObjectTime = 0.01;

		/// <summary>
		/// How long after writing a slow list or object no other is written, keeping the slowest of them for the next line
		/// instead, in seconds
		/// </summary>
		private const float SlowQuiet = 10f;

		/// <summary>
		/// Which slow lists and slow objects are written, by Time.unscaledTime (see SlowLines)
		/// </summary>
		private static readonly SlowLines slowLists = new SlowLines(SlowQuiet, "slow lists");
		private static readonly SlowLines slowObjects = new SlowLines(SlowQuiet, "slow updates");

		/// <summary>
		/// The Stopwatch time the game's updates of its pieces' wear and support took since TakeWearTime last took it (see
		/// TestLogWearPatch)
		/// </summary>
		private static long wearTicks;

		/// <summary>
		/// The garbage collections counted when the list being timed started (see StartList) - the game runs its lists
		/// one after another, never one inside another
		/// </summary>
		private static int listCollectionsAt;

		/// <summary>
		/// Adds the time an update of the pieces' wear and support took to what's taken for the frame
		/// </summary>
		/// <param name="start">When it started, from Start, or 0 when it wasn't timed</param>
		public static void EndWear(long start)
		{
			if (start > 0L)
			{
				long ticks = Stopwatch.GetTimestamp() - start;
				wearTicks += ticks;
				PerfLog.Add(PerfLog.GameGroup, "piece wear and support", ticks, PerfLog.AllocatedSince(start));
			}
		}

		/// <summary>
		/// Takes the time the game's updates of its pieces' wear and support took since it was last taken, starting again
		/// from nothing
		/// </summary>
		/// <returns>The time, in seconds</returns>
		public static double TakeWearTime()
		{
			double seconds = (double)wearTicks / Stopwatch.Frequency;
			wearTicks = 0L;
			return(seconds);
		}

		/// <summary>
		/// Gets the time to start timing from, or 0 when no run is going, so nothing is timed - noting the managed heap
		/// in use for what it allocates (see PerfLog.Start)
		/// </summary>
		/// <returns>The Stopwatch timestamp, or 0</returns>
		public static long Start()
		{
			return(PerfLog.Start());
		}

		/// <summary>
		/// Gets the time to start timing a list of objects the game updates from, or 0 when no run is going, noting the
		/// garbage collections so far so EndList can tell whether one fell in the list
		/// </summary>
		/// <returns>The Stopwatch timestamp, or 0</returns>
		public static long StartList()
		{
			long start = Start();
			if (start > 0L)
			{
				listCollectionsAt = System.GC.CollectionCount(0);
			}
			return(start);
		}

		/// <summary>
		/// Notes the garbage collections that fell in something slow, for the end of its line - none, one or how many
		/// </summary>
		/// <param name="collections">How many fell in it</param>
		/// <returns>The note, or nothing when none did</returns>
		internal static string CollectionNote(int collections)
		{
			if (collections <= 0)
			{
				return("");
			}
			return(" (" + ((collections == 1) ? "a garbage collection" : collections + " garbage collections") + " in that time)");
		}

		/// <summary>
		/// Notes the managed heap in use as something slow started and as it ended, for the end of its line - a drop shows
		/// a garbage collection finished in it, even one the collection count doesn't show yet
		/// </summary>
		/// <param name="before">The heap in use as it started, in bytes, or 0 when that wasn't noted</param>
		/// <param name="after">The heap in use as it ended, in bytes</param>
		/// <returns>The note, or nothing when the start wasn't noted</returns>
		internal static string HeapChangeNote(long before, long after)
		{
			if (before <= 0L)
			{
				return("");
			}
			return(", the managed heap in use going from " + PerfLog.Megabytes(before) + "MB to " + PerfLog.Megabytes(after) + "MB");
		}

		/// <summary>
		/// Works out whether something timed from a timestamp took a time or longer
		/// </summary>
		/// <param name="start">When it started, as a Stopwatch timestamp, or 0 when it wasn't timed</param>
		/// <param name="end">When it ended, as a Stopwatch timestamp</param>
		/// <param name="frequency">Stopwatch timestamps a second</param>
		/// <param name="limit">The time, in seconds - SlowListTime or SlowObjectTime</param>
		/// <param name="seconds">How long it took, in seconds</param>
		/// <returns>True when it was timed and took the time or longer</returns>
		internal static bool IsSlow(long start, long end, long frequency, double limit, out double seconds)
		{
			seconds = ((start > 0L && frequency > 0L) ? (double)(end - start) / frequency : 0.0);
			return(start > 0L && seconds >= limit);
		}

		/// <summary>
		/// Writes the slowest list and object kept since the last lines once SlowQuiet seconds have passed since them, or
		/// straight away as the run ends
		/// </summary>
		/// <param name="ending">Whether the run is ending</param>
		public static void WriteKept(bool ending)
		{
			string list = slowLists.Take(Time.unscaledTime, ending);
			if (list != null)
			{
				Plugin.Log.LogWarning(list);
			}
			string update = slowObjects.Take(Time.unscaledTime, ending);
			if (update != null)
			{
				Plugin.Log.LogWarning(update);
			}
		}

		/// <summary>
		/// Adds a list of objects the game updates to the run's PerfLog, and writes it when it took SlowListTime or longer
		/// - at once after a quiet stretch, or as the slowest of those in the SlowQuiet seconds after a line (see
		/// SlowLines) - noting a garbage collection that fell in it
		/// </summary>
		/// <param name="scope">The list's profile scope, like "MonoUpdaters.FixedUpdate.Character"</param>
		/// <param name="count">How many objects the list had</param>
		/// <param name="start">When the list started, from StartList</param>
		public static void EndList(string scope, int count, long start)
		{
			long end = Stopwatch.GetTimestamp();
			if (start > 0L)
			{
				PerfLog.Add(PerfLog.ListGroup, scope, end - start, PerfLog.AllocatedSince(start));
			}
			if (!IsSlow(start, end, Stopwatch.Frequency, SlowListTime, out double seconds))
			{
				return;
			}
			int collections = System.GC.CollectionCount(0) - listCollectionsAt;
			TestLog.Count("Slow updates", scope);
			if (collections > 0)
			{
				TestLog.Count("Slow updates with a garbage collection in them", scope);
			}
			SlowLines.Outcome outcome = slowLists.Note(seconds, Time.unscaledTime);
			if (outcome == SlowLines.Outcome.Count)
			{
				return;
			}
			string line = "Slow: " + scope + " took " + (seconds * 1000.0).ToString("F0") + "ms for " + count + " objects" + CollectionNote(collections);
			if (outcome == SlowLines.Outcome.Keep)
			{
				slowLists.Keep(seconds, line, "");
				return;
			}
			Plugin.Log.LogWarning(line);
		}

		/// <summary>
		/// Runs an AI's update in place of the game's call in MonoUpdatersExtra.UpdateAI, adding it to the run's PerfLog
		/// by its kind and writing it when it takes SlowObjectTime or longer
		/// </summary>
		/// <param name="item">The AI</param>
		/// <param name="deltaTime">Seconds since the AIs' last update</param>
		/// <returns>What the AI's update returns</returns>
		public static bool UpdateAI(IUpdateAI item, float deltaTime)
		{
			long start = Start();
			int collections = ((start > 0L) ? System.GC.CollectionCount(0) : 0);
			if (start > 0L)
			{
				PerfLog.BeginTrace();
			}
			try
			{
				return(item.UpdateAI(deltaTime));
			}
			finally
			{
				long end = EndObject("AI update", item, start, collections);
				if (start > 0L)
				{
					PerfLog.EndTrace();
					PerfLog.AddAI(item, end - start, PerfLog.AllocatedSince(start));
				}
			}
		}

		/// <summary>
		/// Runs an object's fixed update in place of the game's call in MonoUpdatersExtra.CustomFixedUpdate, adding it to
		/// the run's PerfLog by its kind and writing it when it takes SlowObjectTime or longer - except an EffectArea,
		/// which is only timed with its whole list (see EndList), since a village or city has hundreds and most do next
		/// to nothing, so timing each would cost more than they do
		/// </summary>
		/// <param name="item">The object</param>
		/// <param name="deltaTime">Seconds since the last fixed update</param>
		public static void FixedUpdate(IMonoUpdater item, float deltaTime)
		{
			if (item is EffectArea)
			{
				item.CustomFixedUpdate(deltaTime);
				return;
			}
			long start = Start();
			int collections = ((start > 0L) ? System.GC.CollectionCount(0) : 0);
			if (start > 0L)
			{
				PerfLog.BeginTrace();
			}
			try
			{
				item.CustomFixedUpdate(deltaTime);
			}
			finally
			{
				long end = EndObject("fixed update", item, start, collections);
				if (start > 0L)
				{
					PerfLog.EndTrace();
					PerfLog.Add(PerfLog.FixedGroup, ((item != null) ? item.GetType().Name : "destroyed"), end - start, PerfLog.AllocatedSince(start));
				}
			}
		}

		/// <summary>
		/// Writes a single object's update that took SlowObjectTime or longer, naming the object and the slowest timed
		/// parts of the update (see PerfLog.TraceNote) - at once after a quiet stretch, or as the slowest of those in the
		/// SlowQuiet seconds after a line (see SlowLines) - noting a garbage collection that fell in it and the managed
		/// heap in use as it started and ended (see HeapChangeNote)
		/// </summary>
		/// <param name="update">Which update it was, like "AI update"</param>
		/// <param name="item">The object updated</param>
		/// <param name="start">When its update started, from Start</param>
		/// <param name="collectionsAt">The garbage collections counted when its update started</param>
		/// <returns>When it ended, as a Stopwatch timestamp</returns>
		private static long EndObject(string update, object item, long start, int collectionsAt)
		{
			long end = Stopwatch.GetTimestamp();
			if (!IsSlow(start, end, Stopwatch.Frequency, SlowObjectTime, out double seconds))
			{
				return(end);
			}
			int collections = System.GC.CollectionCount(0) - collectionsAt;
			TestLog.Count("Slow updates", "single " + update + "s");
			if (collections > 0)
			{
				TestLog.Count("Slow updates with a garbage collection in them", "single " + update + "s");
			}
			SlowLines.Outcome outcome = slowObjects.Note(seconds, Time.unscaledTime);
			if (outcome == SlowLines.Outcome.Count)
			{
				return(end);
			}
			string head = "Slow: the " + update + " of " + Describe(item) + " took " + (seconds * 1000.0).ToString("F1") + "ms" + CollectionNote(collections) + HeapChangeNote(PerfLog.HeapAt(start), Profiler.GetMonoUsedSizeLong());
			string tail = PerfLog.TraceNote(PerfLog.Traced, Stopwatch.Frequency, PerfLog.TraceMost, PerfLog.TraceLeast);
			if (outcome == SlowLines.Outcome.Keep)
			{
				slowObjects.Keep(seconds, head, tail);
				return(end);
			}
			Plugin.Log.LogWarning(head + tail);
			return(end);
		}

		/// <summary>
		/// Names an object the game updates, for the log - a creature by TestLog.Name, with a village viking's job, and
		/// anything else by its prefab, kind and position
		/// </summary>
		/// <param name="item">The object</param>
		/// <returns>The description</returns>
		private static string Describe(object item)
		{
			Component component = item as Component;
			if (component == null)
			{
				return((item != null) ? "a destroyed " + item.GetType().Name : "nothing");
			}
			Character character = component.GetComponent<Character>();
			if (character != null)
			{
				VillageLife life = character.GetComponent<VillageLife>();
				return(TestLog.Name(character) + ((life != null) ? " - " + life.LogJob() : ""));
			}
			return(Utils.GetPrefabName(component.gameObject) + " (" + item.GetType().Name + ") at " + Coords.Of(component.transform.position));
		}
	}
}
