using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log writes the game's time of day, names a run's file, tells one kind of exception from
	/// another, writes a part of a snapshot that throws, describes the pieces a village hasn't noted, times a frame and
	/// a snapshot, and measures how far a point is past the areas run around it
	/// </summary>
	public class TestLogTests
	{
		/// <summary>
		/// Checks that midnight, noon and a time in between are written as hours and minutes
		/// </summary>
		[Fact]
		public void ClockWritesHoursAndMinutes()
		{
			Assert.Equal("00:00", TestLog.Clock(0f));
			Assert.Equal("12:00", TestLog.Clock(0.5f));
			Assert.Equal("06:30", TestLog.Clock(6.5f / 24f));
		}

		/// <summary>
		/// Checks that a fraction at or past the end of the day wraps around to the next one
		/// </summary>
		[Fact]
		public void ClockWrapsPastMidnight()
		{
			Assert.Equal("00:00", TestLog.Clock(1f));
			Assert.Equal("23:59", TestLog.Clock(0.9999f));
			Assert.Equal("12:00", TestLog.Clock(1.5f));
		}

		/// <summary>
		/// Checks that a part that describes itself is written as it is, with nothing handed on as caught
		/// </summary>
		[Fact]
		public void DescribedKeepsThePartsText()
		{
			List<System.Exception> caught = new List<System.Exception>();
			Assert.Equal("Food: 40 meals\n", TestLog.Described(() => "Food: 40 meals\n", "food", caught.Add));
			Assert.Empty(caught);
		}

		/// <summary>
		/// Checks that a part that throws is written as one that couldn't be described, naming the exception's kind, and
		/// that its exception is handed on once
		/// </summary>
		[Fact]
		public void DescribedWritesAPartThatThrows()
		{
			List<System.Exception> caught = new List<System.Exception>();
			System.ArgumentNullException thrown = new System.ArgumentNullException("array");
			string text = TestLog.Described(() => throw thrown, "food", caught.Add);
			Assert.Equal("food: couldn't be described - ArgumentNullException\n", text);
			Assert.Single(caught);
			Assert.Same(thrown, caught[0]);
		}

		/// <summary>
		/// Checks that the key is the message and the first line of the stack trace, so the same exception thrown from
		/// the same place counts as one kind
		/// </summary>
		[Fact]
		public void ExceptionKeyKeepsMessageAndFirstFrame()
		{
			string key = TestLog.ExceptionKey("NullReferenceException: Object reference not set ", "VillageLife.Update ()\nUnityEngine.Something ()\n");
			Assert.Equal("NullReferenceException: Object reference not set @ VillageLife.Update ()", key);
		}

		/// <summary>
		/// Checks that the same message thrown from two places counts as two kinds
		/// </summary>
		[Fact]
		public void ExceptionKeyTellsPlacesApart()
		{
			string first = TestLog.ExceptionKey("Boom", "A.Run ()\nB.Run ()");
			string second = TestLog.ExceptionKey("Boom", "C.Run ()\nB.Run ()");
			Assert.NotEqual(first, second);
		}

		/// <summary>
		/// Checks that an exception thrown from UnityEngine's helpers, as one from a destroyed Unity object is, is keyed
		/// by the first place after them
		/// </summary>
		[Fact]
		public void ExceptionKeySkipsUnityFrames()
		{
			string trace = "UnityEngine.Bindings.ThrowHelper.ThrowNullReferenceException (System.Object obj) (at <f3cb>:0)\nUnityEngine.Component.get_gameObject () (at <f3cb>:0)\nVikingVillages.VillageLife+SmeltJob.Describe () (at <761a>:0)\nVikingVillages.VillageLife.Live (System.Single dt) (at <761a>:0)\n";
			string key = TestLog.ExceptionKey("NullReferenceException: Object reference not set to an instance of an object.", trace);
			Assert.Equal("NullReferenceException: Object reference not set to an instance of an object. @ VikingVillages.VillageLife+SmeltJob.Describe () (at <761a>:0)", key);
		}

		/// <summary>
		/// Checks that two exceptions thrown from the same UnityEngine helper, from different places in the mod, count as
		/// two kinds, and that a trace of nothing but UnityEngine's places is keyed by its first
		/// </summary>
		[Fact]
		public void ExceptionKeyTellsPlacesApartPastUnityFrames()
		{
			string first = TestLog.ExceptionKey("Boom", "UnityEngine.Bindings.ThrowHelper.Throw ()\nUnityEngine.Component.get_gameObject ()\nA.Run ()");
			string second = TestLog.ExceptionKey("Boom", "UnityEngine.Bindings.ThrowHelper.Throw ()\nUnityEngine.Component.get_gameObject ()\nC.Run ()");
			Assert.NotEqual(first, second);
			Assert.Equal("Boom @ UnityEngine.Bindings.ThrowHelper.Throw ()", TestLog.ExceptionKey("Boom", "UnityEngine.Bindings.ThrowHelper.Throw ()\nUnityEngine.Component.get_gameObject ()\n"));
		}

		/// <summary>
		/// Checks that a run's file is numbered from 1, skipping every number already taken
		/// </summary>
		[Fact]
		public void FreeFileNumbersPastTakenNames()
		{
			string folder = "runs";
			HashSet<string> taken = new HashSet<string>();
			string first = TestLog.FreeFile(folder, taken.Contains);
			Assert.Equal(System.IO.Path.Combine(folder, "testlog-1.log"), first);
			taken.Add(first);
			taken.Add(System.IO.Path.Combine(folder, "testlog-2.log"));
			Assert.Equal(System.IO.Path.Combine(folder, "testlog-3.log"), TestLog.FreeFile(folder, taken.Contains));
		}

		/// <summary>
		/// Checks that a line starting with the time the way Stamp writes it counts as stamped, and others don't, so
		/// the run's file stamps only the lines that came without one
		/// </summary>
		[Fact]
		public void IsStampedSpotsTheTime()
		{
			Assert.True(TestLog.IsStamped("[14:02:37 day 41 22:10] Death: Astrid"));
			Assert.False(TestLog.IsStamped("Skill: Astrid reached Run 12"));
			Assert.False(TestLog.IsStamped("[Info] something"));
			Assert.False(TestLog.IsStamped("[14:02] short"));
			Assert.False(TestLog.IsStamped(""));
			Assert.False(TestLog.IsStamped(null));
		}

		/// <summary>
		/// Checks that the simulated square reaches one zone at a near simulation distance of 1 and a zone and a half
		/// at any other, the way the game judges it
		/// </summary>
		[Fact]
		public void SquareReachFollowsNearDistance()
		{
			Assert.Equal(1f, TestLog.SquareReach(1));
			Assert.Equal(1.5f, TestLog.SquareReach(2));
			Assert.Equal(1.5f, TestLog.SquareReach(3));
		}

		/// <summary>
		/// Checks that the distance across the square is the farther of the two ways along the ground, leaving out height
		/// - the last Meadows run's frozen vikings stood just past 96m from the middle of the zone at (-320, -512)
		/// </summary>
		[Fact]
		public void SquareDistanceTakesTheFartherWay()
		{
			UnityEngine.Vector3 middle = new UnityEngine.Vector3(-320f, 0f, -512f);
			Assert.Equal(98f, TestLog.SquareDistance(middle, new UnityEngine.Vector3(-418f, 43f, -503f)));
			Assert.Equal(99f, TestLog.SquareDistance(middle, new UnityEngine.Vector3(-372f, 57f, -413f)));
			Assert.Equal(0f, TestLog.SquareDistance(middle, new UnityEngine.Vector3(-320f, 500f, -512f)));
		}

		/// <summary>
		/// Checks that an exception with no stack trace is keyed by its message alone
		/// </summary>
		[Fact]
		public void ExceptionKeyWithoutStackTrace()
		{
			Assert.Equal("Boom", TestLog.ExceptionKey("Boom", ""));
			Assert.Equal("Boom", TestLog.ExceptionKey("Boom", null));
		}

		/// <summary>
		/// Checks that a village with every piece noted adds nothing to the snapshot's pieces line
		/// </summary>
		[Fact]
		public void NothingUnnotedSaysNothing()
		{
			Assert.Equal("", TestLog.DescribeUnnoted(new List<KeyValuePair<string, Vector3>>()));
		}

		/// <summary>
		/// Checks that the pieces not noted are counted by prefab, the most first, with the spot most of them stand at
		/// when more than one does
		/// </summary>
		[Fact]
		public void UnnotedPiecesShowWhereTheyPileUp()
		{
			List<KeyValuePair<string, Vector3>> unnoted = new List<KeyValuePair<string, Vector3>>
			{
				new KeyValuePair<string, Vector3>("wood_fence", new Vector3(1294.8f, 46.3f, 899f)),
				new KeyValuePair<string, Vector3>("sapling_carrot", new Vector3(1330f, 51.7f, 844f)),
				new KeyValuePair<string, Vector3>("wood_fence", new Vector3(1294.8f, 46.3f, 899f)),
				new KeyValuePair<string, Vector3>("wood_fence", new Vector3(1294.82f, 46.31f, 899f)),
				new KeyValuePair<string, Vector3>("wood_fence", new Vector3(1300f, 45.5f, 905f))
			};
			Assert.Equal(", 5 of them not noted - wood_fence 4, 3 of them at (1294.8, 46.3, 899.0); sapling_carrot 1", TestLog.DescribeUnnoted(unnoted));
		}

		/// <summary>
		/// Checks that past UnnotedListed prefabs the rest are only counted
		/// </summary>
		[Fact]
		public void UnnotedListsTheMostCommonPrefabs()
		{
			List<KeyValuePair<string, Vector3>> unnoted = new List<KeyValuePair<string, Vector3>>();
			for (int i = 0; i < TestLog.UnnotedListed + 2; i++)
			{
				unnoted.Add(new KeyValuePair<string, Vector3>("piece_" + i, new Vector3(i, 0f, 0f)));
			}
			Assert.EndsWith("; 2 more kinds", TestLog.DescribeUnnoted(unnoted));
		}

		/// <summary>
		/// Checks that a frame is timed from the last call's timestamp to this one's, and takes the fallback before the
		/// first call
		/// </summary>
		[Fact]
		public void FrameSecondsCoversTheWindowBetweenCalls()
		{
			Assert.Equal(1.5f, TestLog.FrameSeconds(1000L, 2500L, 1000L, 0.02f), 4);
			Assert.Equal(0.02f, TestLog.FrameSeconds(0L, 2500L, 1000L, 0.02f));
			Assert.Equal(0.02f, TestLog.FrameSeconds(1000L, 2500L, 0L, 0.02f));
		}

		/// <summary>
		/// Checks that a hitch written at once has no time but its line's own, and the longest of those after it says when
		/// it came and how many it was the longest of, in the words the triage skill's overview.py reads
		/// </summary>
		[Fact]
		public void TheLongestHitchSaysWhenItCame()
		{
			Assert.Equal("Hitch: a frame took 306ms", TestLog.HitchHead(0.306f, null));
			SlowLines lines = new SlowLines(10f, "hitches");
			Assert.Equal(SlowLines.Outcome.Write, lines.Note(0.306, 0f));
			Assert.Equal(SlowLines.Outcome.Keep, lines.Note(1.77, 6f));
			lines.Keep(1.77, TestLog.HitchHead(1.77f, "23:52:52 day 2 11:32"), " - 40 vikings");
			Assert.Equal(SlowLines.Outcome.Count, lines.Note(0.344, 9f));
			Assert.Equal("Hitch: a frame took 1770ms at 23:52:52 day 2 11:32, the slowest of 2 hitches since the last line - 40 vikings", lines.Take(10f, false));
		}

		/// <summary>
		/// Checks that a snapshot's timing line gives the whole time and then each part's, by name and in order, in whole
		/// milliseconds
		/// </summary>
		[Fact]
		public void DescribesSnapshotTimeByPart()
		{
			long[] parts = new long[TestLog.SnapshotParts.Length];
			parts[0] = 2L;
			parts[3] = 2400L;
			parts[parts.Length - 1] = 130L;
			string text = TestLog.DescribeSnapshotTime(2532L, TestLog.SnapshotParts, parts, 1000L);
			Assert.StartsWith("2532ms - frames 2ms, perf report 0ms, exceptions 0ms, villages 2400ms, ", text);
			Assert.EndsWith(", writing out 130ms", text);
		}

		/// <summary>
		/// Checks that the timing lines of the snapshot's villages and vikings give their part's time and then each of
		/// their own parts', by the names the clock keeps them under
		/// </summary>
		[Fact]
		public void DescribesTheVillagesAndVikingsPartsByTheirOwnParts()
		{
			long[] villages = new long[SnapshotClock.VillageParts.Length];
			villages[SnapshotClock.VillageCityFields] = 14L;
			villages[SnapshotClock.VillageWriting] = 2L;
			string villageText = TestLog.DescribeSnapshotTime(77L, SnapshotClock.VillageParts, villages, 1000L);
			Assert.StartsWith("77ms - farm: plots 0ms, farm: city fields 14ms, farm: pens 0ms, summary: beds 0ms, ", villageText);
			Assert.EndsWith(", pieces 0ms, writing 2ms", villageText);
			long[] vikings = new long[SnapshotClock.VikingParts.Length];
			vikings[SnapshotClock.VikingSummaryLoot] = 30L;
			vikings[SnapshotClock.VikingWriting] = 60L;
			Assert.Equal("111ms - role 0ms, summary: beds 0ms, summary: loot 30ms, summary: the rest 0ms, gear 0ms, writing 60ms", TestLog.DescribeSnapshotTime(111L, SnapshotClock.VikingParts, vikings, 1000L));
		}

		/// <summary>
		/// Checks that each of the snapshot clock's places names the part it's kept under
		/// </summary>
		[Fact]
		public void SnapshotClockPlacesMatchTheirNames()
		{
			Assert.Equal("farm: city fields", SnapshotClock.VillageParts[SnapshotClock.VillageCityFields]);
			Assert.Equal("summary: beds", SnapshotClock.VillageParts[SnapshotClock.VillageSummaryBeds]);
			Assert.Equal("summary: the rest", SnapshotClock.VillageParts[SnapshotClock.VillageSummaryRest]);
			Assert.Equal("food", SnapshotClock.VillageParts[SnapshotClock.VillageFood]);
			Assert.Equal("pieces", SnapshotClock.VillageParts[SnapshotClock.VillagePieces]);
			Assert.Equal("writing", SnapshotClock.VillageParts[SnapshotClock.VillageParts.Length - 1]);
			Assert.Equal("writing", SnapshotClock.VillageParts[SnapshotClock.VillageWriting]);
			Assert.Equal("summary: beds", SnapshotClock.VikingParts[SnapshotClock.VikingSummaryBeds]);
			Assert.Equal("summary: the rest", SnapshotClock.VikingParts[SnapshotClock.VikingSummaryRest]);
			Assert.Equal("gear", SnapshotClock.VikingParts[SnapshotClock.VikingGear]);
			Assert.Equal("writing", SnapshotClock.VikingParts[SnapshotClock.VikingParts.Length - 1]);
			Assert.Equal("writing", SnapshotClock.VikingParts[SnapshotClock.VikingWriting]);
		}

		/// <summary>
		/// Checks that the snapshot clock gives the time between switches to the part switched from, so a part switched
		/// to inside another takes its time from that one, and that it counts nothing once it's ended
		/// </summary>
		[Fact]
		public void SnapshotClockGivesEachStretchToThePartSwitchedFrom()
		{
			long[] ticks = new long[3];
			SnapshotClock.Begin(ticks);
			Assert.Equal(-1, SnapshotClock.Switch(0));
			WaitTicks();
			int was = SnapshotClock.Switch(1);
			Assert.Equal(0, was);
			WaitTicks();
			Assert.Equal(1, SnapshotClock.Switch(was));
			WaitTicks();
			SnapshotClock.End();
			Assert.True(ticks[0] > 0L);
			Assert.True(ticks[1] > 0L);
			Assert.Equal(0L, ticks[2]);
			long[] ended = (long[])ticks.Clone();
			Assert.Equal(-1, SnapshotClock.Switch(2));
			WaitTicks();
			SnapshotClock.Switch(-1);
			Assert.Equal(ended, ticks);
		}

		/// <summary>
		/// Waits until the Stopwatch has moved on, so the stretch before the next switch takes some time
		/// </summary>
		private static void WaitTicks()
		{
			long until = System.Diagnostics.Stopwatch.GetTimestamp() + 10L;
			while (System.Diagnostics.Stopwatch.GetTimestamp() < until)
			{
			}
		}

		/// <summary>
		/// Checks that a point's distance past the nearest circle is measured from its edge, seen from above, less than 0
		/// inside one - the Meadows-8 run's frozen goblin stood just past the city's 160m circle
		/// </summary>
		[Fact]
		public void PastCirclesMeasuresFromTheNearestEdge()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>>
			{
				new KeyValuePair<Vector3, float>(new Vector3(0f, 0f, 0f), 50f),
				new KeyValuePair<Vector3, float>(new Vector3(200f, 0f, 0f), 20f)
			};
			Assert.Equal(10f, TestLog.PastCircles(circles, new Vector3(60f, 30f, 0f)), 3);
			Assert.Equal(-20f, TestLog.PastCircles(circles, new Vector3(0f, 0f, 30f)), 3);
			Assert.Equal(5f, TestLog.PastCircles(circles, new Vector3(175f, 0f, 0f)), 3);
			Assert.Equal(float.MaxValue, TestLog.PastCircles(new List<KeyValuePair<Vector3, float>>(), Vector3.zero));
			List<KeyValuePair<Vector3, float>> city = new List<KeyValuePair<Vector3, float>>
			{
				new KeyValuePair<Vector3, float>(new Vector3(-3100f, 35f, 3250f), 160f)
			};
			Assert.InRange(TestLog.PastCircles(city, new Vector3(-3067f, 35f, 3093f)), 0.1f, 1f);
		}

		/// <summary>
		/// Checks that a point's distance past the nearest square is measured across the square, the farther of the two
		/// ways along the ground, less than 0 inside one
		/// </summary>
		[Fact]
		public void PastSquaresMeasuresAcrossTheSquare()
		{
			List<Vector3> middles = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(256f, 0f, 0f) };
			Assert.Equal(4f, TestLog.PastSquares(middles, 96f, new Vector3(50f, 0f, -100f)), 3);
			Assert.Equal(-46f, TestLog.PastSquares(middles, 96f, new Vector3(50f, 0f, 10f)), 3);
			Assert.Equal(-96f, TestLog.PastSquares(middles, 96f, new Vector3(256f, 0f, 0f)), 3);
			Assert.Equal(float.MaxValue, TestLog.PastSquares(new List<Vector3>(), 96f, Vector3.zero));
		}

		/// <summary>
		/// Checks that a distance past an edge is written as past it, and one inside as inside it
		/// </summary>
		[Fact]
		public void PastOrInsideWritesTheSide()
		{
			Assert.Equal("12m past", TestLog.PastOrInside(12.2f));
			Assert.Equal("5m inside", TestLog.PastOrInside(-5f));
			Assert.Equal("0m inside", TestLog.PastOrInside(0f));
		}
	}
}
