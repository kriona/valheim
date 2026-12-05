using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log tells a slow update from a quick one, how it adds up where the time goes (see PerfLog)
	/// and how it times the steps of a city's build (see StepTimer)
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
			PerfLog.Add(PerfLog.TickGroup, "HuntJob", 300L);
			PerfLog.Add(PerfLog.TickGroup, "HuntJob", 100L);
			PerfLog.Add(PerfLog.LifeGroup, "walk", 600L);
			PerfLog.Add(PerfLog.ChoiceGroup, "IdleJob", 50L);
			PerfLog.Section hunt = PerfLog.Sections[(PerfLog.TickGroup, "HuntJob")];
			Assert.Equal(400L, hunt.Ticks);
			Assert.Equal(300L, hunt.Worst);
			Assert.Equal(2, hunt.Calls);
			// 1000 ticks a second, added up over 2 seconds
			List<string> lines = PerfLog.Lines(PerfLog.Sections, 2.0, 1000L, 2);
			Assert.Equal(3, lines.Count);
			Assert.Equal(PerfLog.LifeGroup + ": walk - 300.00ms a second, 1 calls, 600.00ms on average, 600.00ms at most", lines[0]);
			Assert.Equal(PerfLog.TickGroup + ": HuntJob - 200.00ms a second, 2 calls, 200.00ms on average, 300.00ms at most", lines[1]);
			Assert.Equal("1 more sections, each under 200.00ms a second", lines[2]);
			Assert.Equal(3, PerfLog.Lines(PerfLog.Sections, 2.0, 1000L, 10).Count);
			PerfLog.Sections.Clear();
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
	}
}
