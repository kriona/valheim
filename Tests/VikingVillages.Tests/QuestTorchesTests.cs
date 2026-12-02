using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how long a viking holds a torch out on a quest and what's left of its torches after
	/// </summary>
	public class QuestTorchesTests
	{
		[Fact]
		public void NightIsTheEndsOfEachDay()
		{
			Assert.Equal(300f, QuestTorches.NightSeconds(0.0, 1000.0, 1000f), 3);
		}

		[Fact]
		public void NightRunsOverMidnight()
		{
			Assert.Equal(300f, QuestTorches.NightSeconds(800.0, 1200.0, 1000f), 3);
		}

		[Fact]
		public void TheDayHasNoNight()
		{
			Assert.Equal(0f, QuestTorches.NightSeconds(200.0, 800.0, 1000f), 3);
		}

		[Fact]
		public void NoDayLengthHasNoNight()
		{
			Assert.Equal(0f, QuestTorches.NightSeconds(0.0, 5000.0, 0f), 3);
		}

		[Fact]
		public void UndergroundTheTorchBurnsAllThroughTheWork()
		{
			// Gone from 200 to 800, before night falls at 850
			Assert.Equal(200f, QuestTorches.BurnSeconds(200.0, 600f, 200f, true, 1000f), 3);
		}

		[Fact]
		public void AboveGroundByDayNoTorchBurns()
		{
			Assert.Equal(0f, QuestTorches.BurnSeconds(200.0, 600f, 200f, false, 1000f), 3);
		}

		[Fact]
		public void TheRoadAtNightBurnsATorch()
		{
			Assert.Equal(250f, QuestTorches.BurnSeconds(700.0, 400f, 0f, false, 1000f), 3);
		}

		[Fact]
		public void UndergroundWorkAtNightIsNotCountedTwice()
		{
			// Gone from 800 to 1200, working underground from 900 to 1100, with night from 850 to 1150
			Assert.Equal(50f + 200f + 50f, QuestTorches.BurnSeconds(800.0, 400f, 200f, true, 1000f), 3);
		}

		[Fact]
		public void TorchesLastBetweenThem()
		{
			Assert.Equal(20f, QuestTorches.Lasts(new List<float> { 20f, 10f }, new List<float> { 2f, 1f }), 3);
			Assert.Equal(float.MaxValue, QuestTorches.Lasts(new List<float> { 20f }, new List<float> { 0f }));
		}

		[Fact]
		public void TheMostBurntTorchBurnsFirst()
		{
			List<float> left = QuestTorches.Burn(new List<float> { 20f, 5f }, new List<float> { 1f, 1f }, 10f, out float unlit);
			Assert.Equal(15f, left[0], 3);
			Assert.Equal(0f, left[1], 3);
			Assert.Equal(0f, unlit, 3);
		}

		[Fact]
		public void TorchesThatAllBurnOutLeaveItUnlit()
		{
			List<float> left = QuestTorches.Burn(new List<float> { 5f, 5f }, new List<float> { 1f, 1f }, 20f, out float unlit);
			Assert.Equal(0f, left[0], 3);
			Assert.Equal(0f, left[1], 3);
			Assert.Equal(10f, unlit, 3);
		}
	}
}
