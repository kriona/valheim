namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a village waiting for the objects around it to load goes on
	/// </summary>
	public class AreaWaitTests
	{
		/// <summary>
		/// Looks once a second over a stretch of time, checking that the village waits at every look
		/// </summary>
		/// <param name="wait">The wait</param>
		/// <param name="missing">How many objects are missing</param>
		/// <param name="making">Whether the game is loading objects</param>
		/// <param name="from">The first look's time, in seconds</param>
		/// <param name="to">The last look's time, in seconds</param>
		private static void Waits(AreaWait wait, int missing, bool making, int from, int to)
		{
			for (int now = from; now <= to; now++)
			{
				Assert.False(wait.Look(missing, making, now), "went on at " + now + "s");
			}
		}

		/// <summary>
		/// Checks that a village with everything loaded goes on at the first look
		/// </summary>
		[Fact]
		public void GoesOnAtOnceWithNothingMissing()
		{
			AreaWait wait = new AreaWait();
			Assert.True(wait.Look(0, true, 100f));
			Assert.False(wait.GaveUp);
		}

		/// <summary>
		/// Checks that an object that never loads holds the village up for StallMax seconds and no longer, and that it
		/// isn't held up again after
		/// </summary>
		[Fact]
		public void GivesUpOnAnObjectThatNeverLoads()
		{
			AreaWait wait = new AreaWait();
			int end = 100 + (int)AreaWait.StallMax;
			Waits(wait, 1, true, 100, end - 1);
			Assert.True(wait.Look(1, true, end));
			Assert.True(wait.GaveUp);
			Assert.True(wait.Look(1, true, end + 1));
		}

		/// <summary>
		/// Checks that the wait goes on for as long as objects keep loading
		/// </summary>
		[Fact]
		public void KeepsWaitingWhileObjectsLoad()
		{
			AreaWait wait = new AreaWait();
			for (int i = 0; i < 100; i++)
			{
				Assert.False(wait.Look(100 - i, true, 100f + i));
			}
			Assert.True(wait.Look(0, true, 200f));
			Assert.False(wait.GaveUp);
		}

		/// <summary>
		/// Checks that a count going up and down, as with creatures coming and going, doesn't draw the wait out
		/// </summary>
		[Fact]
		public void ComingAndGoingIsNoProgress()
		{
			AreaWait wait = new AreaWait();
			int end = 100 + (int)AreaWait.StallMax;
			for (int now = 100; now < end; now++)
			{
				Assert.False(wait.Look(1 + now % 2, true, now));
			}
			Assert.True(wait.Look(1, true, end));
		}

		/// <summary>
		/// Checks that the time the game isn't loading objects, as while ground loads around the player, isn't counted
		/// </summary>
		[Fact]
		public void DoesNotCountTimeTheGameLoadsNothing()
		{
			AreaWait wait = new AreaWait();
			Waits(wait, 5, false, 100, 200);
			int end = 200 + (int)AreaWait.StallMax;
			Waits(wait, 5, true, 201, end - 1);
			Assert.True(wait.Look(5, true, end));
		}

		/// <summary>
		/// Checks that the wait starts over after a gap in the looks, given up or not, as when the player comes back
		/// </summary>
		[Fact]
		public void StartsOverAfterAGap()
		{
			AreaWait wait = new AreaWait();
			int end = 100 + (int)AreaWait.StallMax;
			Waits(wait, 1, true, 100, end - 1);
			Assert.True(wait.Look(1, true, end));
			int back = end + (int)AreaWait.LookGapMax + 1;
			Assert.False(wait.Look(800, true, back));
			Assert.False(wait.GaveUp);
			Waits(wait, 800, true, back + 1, back + (int)AreaWait.StallMax - 1);
		}
	}
}
