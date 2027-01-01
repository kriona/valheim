using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log tells a slow update from a quick one, how it adds up where the time goes (see PerfLog),
	/// how it notes the garbage collections and the managed heap, and how it times the steps of a city's build (see
	/// StepTimer)
	/// </summary>
	public class TestLogSlowTests
	{
		/// <summary>
		/// Checks that an update just under its limit isn't slow, and one at it or over is, with its length in seconds -
		/// a single object's limit far under a list's
		/// </summary>
		[Fact]
		public void SlowFromLimitOn()
		{
			Assert.False(TestLogSlow.IsSlow(1000L, 1009L, 1000L, TestLogSlow.SlowObjectTime, out double quick));
			Assert.Equal(0.009, quick, 6);
			Assert.True(TestLogSlow.IsSlow(1000L, 1010L, 1000L, TestLogSlow.SlowObjectTime, out double atLimit));
			Assert.Equal(0.01, atLimit, 6);
			Assert.False(TestLogSlow.IsSlow(1000L, 1010L, 1000L, TestLogSlow.SlowListTime, out double _));
			Assert.True(TestLogSlow.IsSlow(1000L, 119000L, 1000L, TestLogSlow.SlowListTime, out double stall));
			Assert.Equal(118.0, stall, 6);
			Assert.True(TestLogSlow.SlowObjectTime < TestLogSlow.SlowListTime);
		}

		/// <summary>
		/// Checks that the sections timed inside a traced update are noted, added up by section, an update traced inside
		/// it adding to its own, and nothing once the trace ends - and that the next trace starts again from nothing
		/// </summary>
		[Fact]
		public void TracesTheSectionsInsideAnUpdate()
		{
			PerfLog.BeginTrace();
			PerfLog.Add(PerfLog.TickGroup, "HuntJob", 300L, 0L);
			PerfLog.BeginTrace();
			PerfLog.Add(PerfLog.TickGroup, "HuntJob", 100L, 0L);
			PerfLog.EndTrace();
			PerfLog.Add(PerfLog.LifeGroup, "walk", 50L, 0L);
			PerfLog.EndTrace();
			PerfLog.Add(PerfLog.LifeGroup, "doors", 900L, 0L);
			Assert.Equal(2, PerfLog.Traced.Count);
			Assert.Equal((400L, 2), PerfLog.Traced[(PerfLog.TickGroup, "HuntJob")]);
			Assert.Equal((50L, 1), PerfLog.Traced[(PerfLog.LifeGroup, "walk")]);
			PerfLog.BeginTrace();
			Assert.Empty(PerfLog.Traced);
			PerfLog.EndTrace();
		}

		/// <summary>
		/// Checks that a slow update's line names its slowest sections first, with their milliseconds and how many times
		/// one ran more than once, up to how many it's given and down to the least time it's given, then counts the rest
		/// with the time they took in all - always naming the slowest, and giving nothing when none was timed
		/// </summary>
		[Fact]
		public void NamesTheSlowestSections()
		{
			Dictionary<(string Group, string Name), (long Ticks, int Calls)> traced = new Dictionary<(string Group, string Name), (long Ticks, int Calls)>
			{
				{ (PerfLog.LifeGroup, "walk"), (5L, 1) },
				{ (PerfLog.TickGroup, "HuntJob"), (18L, 3) },
				{ (PerfLog.LifeGroup, "doors"), (2L, 1) },
				{ (PerfLog.LifeGroup, "hops"), (1L, 4) }
			};
			string hunt = " - its slowest parts, which nest: " + PerfLog.TickGroup + ": HuntJob 18.00ms (3 times)";
			string walk = ", " + PerfLog.LifeGroup + ": walk 5.00ms";
			string doors = ", " + PerfLog.LifeGroup + ": doors 2.00ms";
			Assert.Equal(hunt + walk + ", and 2 more, 3.00ms in all", PerfLog.TraceNote(traced, 1000L, 2, 0.1));
			Assert.Equal(hunt + walk + doors + ", and 1 more, 1.00ms in all", PerfLog.TraceNote(traced, 1000L, 20, 2.0));
			Assert.Equal(hunt + walk + doors + ", " + PerfLog.LifeGroup + ": hops 1.00ms (4 times)", PerfLog.TraceNote(traced, 1000L, 4, 0.1));
			Assert.Equal(hunt + ", and 3 more, 8.00ms in all", PerfLog.TraceNote(traced, 1000L, 20, 50.0));
			Assert.Equal("", PerfLog.TraceNote(new Dictionary<(string Group, string Name), (long Ticks, int Calls)>(), 1000L, 6, 0.1));
		}

		/// <summary>
		/// Checks that an update that wasn't timed, started at 0 while no run was going, is never slow
		/// </summary>
		[Fact]
		public void UntimedNeverSlow()
		{
			Assert.False(TestLogSlow.IsSlow(0L, 5000000L, 1000L, TestLogSlow.SlowObjectTime, out double seconds));
			Assert.Equal(0.0, seconds);
		}

		/// <summary>
		/// Checks that the sections add up their calls, total and slowest call, and are described costliest first, in
		/// milliseconds a second, with those past the most described counted on a line of their own
		/// </summary>
		[Fact]
		public void DescribesWhereTimeGoes()
		{
			PerfLog.Sections.Clear();
			long megabyte = 1024L * 1024L;
			PerfLog.Add(PerfLog.TickGroup, "HuntJob", 300L, 3L * megabyte);
			PerfLog.Add(PerfLog.TickGroup, "HuntJob", 100L, megabyte);
			PerfLog.Add(PerfLog.LifeGroup, "walk", 600L, 0L);
			PerfLog.Add(PerfLog.ChoiceGroup, "IdleJob", 50L, 0L);
			PerfLog.Section hunt = PerfLog.Sections[(PerfLog.TickGroup, "HuntJob")];
			Assert.Equal(400L, hunt.Ticks);
			Assert.Equal(300L, hunt.Worst);
			Assert.Equal(2, hunt.Calls);
			Assert.Equal(4L * megabyte, hunt.Bytes);
			// 1000 ticks a second, added up over 2 seconds
			List<string> lines = PerfLog.Lines(PerfLog.Sections, 2.0, 1000L, 2);
			Assert.Equal(3, lines.Count);
			Assert.Equal(PerfLog.LifeGroup + ": walk - 300.00ms a second, 1 calls, 600.00ms on average, 600.00ms at most, allocating 0.00MB a second", lines[0]);
			Assert.Equal(PerfLog.TickGroup + ": HuntJob - 200.00ms a second, 2 calls, 200.00ms on average, 300.00ms at most, allocating 2.00MB a second", lines[1]);
			Assert.Equal("1 more sections, each 25.00ms a second or less", lines[2]);
			Assert.Equal(3, PerfLog.Lines(PerfLog.Sections, 2.0, 1000L, 10).Count);
			PerfLog.Sections.Clear();
		}

		/// <summary>
		/// Checks that every section of the group always described is, past the most described, in its place among the
		/// rest, with only the others counted on the last line
		/// </summary>
		[Fact]
		public void AlwaysDescribesTheBeforeAIParts()
		{
			PerfLog.Sections.Clear();
			PerfLog.Add(PerfLog.LifeGroup, "walk", 600L, 0L);
			PerfLog.Add(PerfLog.TickGroup, "HuntJob", 400L, 0L);
			PerfLog.Add(PerfLog.BeforeGroup, "fight: chase", 100L, 0L);
			PerfLog.Add(PerfLog.ChoiceGroup, "IdleJob", 50L, 0L);
			PerfLog.Add(PerfLog.BeforeGroup, "fight: kiting", 10L, 0L);
			List<string> lines = PerfLog.Lines(PerfLog.Sections, 2.0, 1000L, 1, PerfLog.BeforeGroup);
			Assert.Equal(4, lines.Count);
			Assert.StartsWith(PerfLog.LifeGroup + ": walk - ", lines[0]);
			Assert.StartsWith(PerfLog.BeforeGroup + ": fight: chase - 50.00ms a second", lines[1]);
			Assert.StartsWith(PerfLog.BeforeGroup + ": fight: kiting - 5.00ms a second", lines[2]);
			Assert.Equal("2 more sections, each 200.00ms a second or less", lines[3]);
			PerfLog.Sections.Clear();
		}

		/// <summary>
		/// Checks that the vikings' AI is described in milliseconds a frame on average and at most, and in milliseconds
		/// a second, which stays the same for the same work at a lower frame rate
		/// </summary>
		[Fact]
		public void DescribesTheVikingsAIAFrameAndASecond()
		{
			// 1000 ticks a second: 140 ticks over 20 frames in 1 second, its costliest frame 30 ticks
			Assert.Equal("the vikings' AI took 7.00ms a frame on average and 30.00ms at most, over 20 frames, 140.00ms a second", PerfLog.AILine(140L, 30L, 20, 1.0, 1000.0));
			Assert.Equal("the vikings' AI took 0.00ms a frame on average and 0.00ms at most, over 0 frames, 0.00ms a second", PerfLog.AILine(0L, 0L, 0, 0.0, 1000.0));
		}

		/// <summary>
		/// Checks that the sections that allocated the most are described most first, in megabytes a second and kilobytes
		/// a call, leaving out those that allocated nothing and counting those past the most described on a line of their
		/// own
		/// </summary>
		[Fact]
		public void DescribesWhatAllocates()
		{
			PerfLog.Sections.Clear();
			long megabyte = 1024L * 1024L;
			PerfLog.Add(PerfLog.TickGroup, "LootJob", 10L, 2L * megabyte);
			PerfLog.Add(PerfLog.TickGroup, "LootJob", 10L, 2L * megabyte);
			PerfLog.Add(PerfLog.LifeGroup, "walk", 10L, 6L * megabyte);
			PerfLog.Add(PerfLog.LifeGroup, "doors", 10L, megabyte);
			PerfLog.Add(PerfLog.ChoiceGroup, "IdleJob", 10L, 0L);
			List<string> lines = PerfLog.AllocationLines(PerfLog.Sections, 2.0, 2);
			Assert.Equal(3, lines.Count);
			Assert.Equal(PerfLog.LifeGroup + ": walk - 3.00MB a second, 6144.00KB a call on average", lines[0]);
			Assert.Equal(PerfLog.TickGroup + ": LootJob - 2.00MB a second, 2048.00KB a call on average", lines[1]);
			Assert.Equal("1 more sections, each under 2.00MB a second", lines[2]);
			Assert.Equal(3, PerfLog.AllocationLines(PerfLog.Sections, 2.0, 10).Count);
			PerfLog.Sections.Clear();
		}

		/// <summary>
		/// Checks that a slow line notes no garbage collection when none fell in it, and one or how many when they did
		/// </summary>
		[Fact]
		public void NotesCollections()
		{
			Assert.Equal("", TestLogSlow.CollectionNote(0));
			Assert.Equal("", TestLogSlow.CollectionNote(-1));
			Assert.Equal(" (a garbage collection in that time)", TestLogSlow.CollectionNote(1));
			Assert.Equal(" (3 garbage collections in that time)", TestLogSlow.CollectionNote(3));
		}

		/// <summary>
		/// Checks that a slow line notes the heap in use as it started and ended, a drop as well as growth, and nothing
		/// when its start wasn't noted
		/// </summary>
		[Fact]
		public void NotesHeapChange()
		{
			long megabyte = 1024L * 1024L;
			Assert.Equal("", TestLogSlow.HeapChangeNote(0L, 900L * megabyte));
			Assert.Equal(", the managed heap in use going from 1180MB to 850MB", TestLogSlow.HeapChangeNote(1180L * megabyte, 850L * megabyte));
			Assert.Equal(", the managed heap in use going from 1180MB to 1181MB", TestLogSlow.HeapChangeNote(1180L * megabyte, 1181L * megabyte));
		}

		/// <summary>
		/// Checks that the heap's growth leaves out a frame it shrank in and the first frame, and counts the rest
		/// </summary>
		[Fact]
		public void HeapGrowsOnlyUpward()
		{
			Assert.Equal(0L, PerfLog.HeapGrowth(0L, 5000L));
			Assert.Equal(2000L, PerfLog.HeapGrowth(3000L, 5000L));
			Assert.Equal(0L, PerfLog.HeapGrowth(5000L, 1000L));
			Assert.Equal(0L, PerfLog.HeapGrowth(5000L, 5000L));
		}

		/// <summary>
		/// Checks that the garbage collections are described with how often they came and how the heap grew, in
		/// megabytes, and with none, without how often
		/// </summary>
		[Fact]
		public void DescribesCollections()
		{
			long megabyte = 1024L * 1024L;
			Assert.Equal("4 garbage collections, one every 25.0s - the managed heap grew by 500MB in all, 5.00MB a second, and stands at 1800MB in use of 2400MB", PerfLog.CollectionsLine(4, 100.0, 500L * megabyte, 1800L * megabyte, 2400L * megabyte));
			Assert.Equal("1 garbage collection, one every 10.0s - the managed heap grew by 0MB in all, 0.00MB a second, and stands at 1MB in use of 2MB", PerfLog.CollectionsLine(1, 10.0, 0L, megabyte, 2L * megabyte));
			Assert.Equal("0 garbage collections - the managed heap grew by 0MB in all, 0.00MB a second, and stands at 0MB in use of 0MB", PerfLog.CollectionsLine(0, 0.0, 0L, 0L, 0L));
		}

		/// <summary>
		/// Checks that how the game collects garbage is described, with its slice in milliseconds when it's incremental
		/// </summary>
		[Fact]
		public void DescribesCollector()
		{
			Assert.Equal("the game collects garbage incrementally, in slices of up to 3.00ms a frame", PerfLog.CollectorLine(true, 3000000UL));
			Assert.Equal("the game collects garbage all at once, stopping the game while it does", PerfLog.CollectorLine(false, 3000000UL));
		}

		/// <summary>
		/// Checks that the vikings of each kind and the other creatures loaded are averaged over the times the game went
		/// through its list of them, and are none when it never did
		/// </summary>
		[Fact]
		public void DescribesLoaded()
		{
			PerfLog.Sections.Clear();
			Assert.Equal("loaded on average: 0.0 PC Vikings, 0.0 NPC Vikings, 0.0 Dvergr Vikings and 0.0 other creatures", PerfLog.LoadedLine(PerfLog.Sections));
			for (int pass = 0; pass < 2; pass++)
			{
				PerfLog.Add(PerfLog.ListGroup, PerfLog.AIList, 100L, 0L);
				PerfLog.Add(PerfLog.AIGroup, nameof(PCVikingAI), 10L, 0L);
				PerfLog.Add(PerfLog.AIGroup, nameof(PCVikingAI), 10L, 0L);
				PerfLog.Add(PerfLog.AIGroup, "MonsterAI", 10L, 0L);
				PerfLog.Add(PerfLog.AIGroup, "AnimalAI", 10L, 0L);
			}
			PerfLog.Add(PerfLog.AIGroup, nameof(NPCVikingAI), 10L, 0L);
			PerfLog.Add(PerfLog.FixedGroup, "Character", 10L, 0L);
			Assert.Equal("loaded on average: 2.0 PC Vikings, 0.5 NPC Vikings, 0.0 Dvergr Vikings and 2.0 other creatures", PerfLog.LoadedLine(PerfLog.Sections));
			PerfLog.Sections.Clear();
		}

		/// <summary>
		/// Checks that the Mod update sections are added up a second and a frame, and no other group's
		/// </summary>
		[Fact]
		public void DescribesModUpdate()
		{
			PerfLog.Sections.Clear();
			Assert.Equal("the 0 Mod update sections took 0.00ms a second in all, 0.00ms a frame", PerfLog.ModUpdateLine(PerfLog.Sections, 0.0, 0, 1000.0));
			PerfLog.Add(PerfLog.ModGroup, "CityGates", 30L, 0L);
			PerfLog.Add(PerfLog.ModGroup, "CityGates", 30L, 0L);
			PerfLog.Add(PerfLog.ModGroup, "CityHub", 40L, 0L);
			PerfLog.Add(PerfLog.LifeGroup, "walk", 500L, 0L);
			Assert.Equal("the 2 Mod update sections took 50.00ms a second in all, 5.00ms a frame", PerfLog.ModUpdateLine(PerfLog.Sections, 2.0, 20, 1000.0));
			PerfLog.Sections.Clear();
		}

		/// <summary>
		/// Checks that the managed heap is described in whole megabytes, in use of its size
		/// </summary>
		[Fact]
		public void DescribesHeap()
		{
			long megabyte = 1024L * 1024L;
			Assert.Equal("the managed heap at 1834MB in use of 2400MB", PerfLog.HeapNote(1834L * megabyte, 2400L * megabyte));
		}

		/// <summary>
		/// Checks that a look for doors that worked doors out again is timed in a section by how many it worked out
		/// </summary>
		[Fact]
		public void NamesDoorRefreshSections()
		{
			Assert.Equal("doors: finding doors, working out 1 door", VikingDoors.RefreshSection(1));
			Assert.Equal("doors: finding doors, working out 2-9 doors", VikingDoors.RefreshSection(2));
			Assert.Equal("doors: finding doors, working out 2-9 doors", VikingDoors.RefreshSection(9));
			Assert.Equal("doors: finding doors, working out 10-49 doors", VikingDoors.RefreshSection(10));
			Assert.Equal("doors: finding doors, working out 50 or more doors", VikingDoors.RefreshSection(50));
		}

		/// <summary>
		/// Checks that a step timer names each step with its milliseconds, then the whole
		/// </summary>
		[Fact]
		public void DescribesSteps()
		{
			StepTimer timer = new StepTimer();
			Assert.Equal("5ms in all", timer.Describe(5.2));
			timer.Add("clearing", 12.4);
			timer.Add("leveling", 340.6);
			Assert.Equal("clearing 12ms, leveling 341ms - 353ms in all", timer.Describe(353.0));
		}

		/// <summary>
		/// Checks that a step noted again, like one spread over frames, is named once with its time added up
		/// </summary>
		[Fact]
		public void AddsUpAStepNotedAgain()
		{
			StepTimer timer = new StepTimer();
			timer.Add("clearing", 1.0);
			timer.Add("finding the dock", 8.3);
			timer.Add("finding the dock", 8.4);
			timer.Add("clearing", 20.0);
			Assert.Equal("clearing 21ms, finding the dock 17ms - 38ms in all", timer.Describe(37.7));
		}
	}
}
