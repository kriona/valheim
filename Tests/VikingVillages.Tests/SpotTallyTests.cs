using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what the log says ruled out the spots for a field, pen, windmill or sitting log
	/// </summary>
	public class SpotTallyTests
	{
		/// <summary>
		/// The most common reason comes first, with how near the ground came to being even enough
		/// </summary>
		[Fact]
		public void DescribesTheMostCommonFirst()
		{
			SpotTally tally = new SpotTally();
			tally.Add(SpotRefusal.Uneven, 5.2f);
			tally.Add(SpotRefusal.House, 0f);
			tally.Add(SpotRefusal.Uneven, 3.4f);
			tally.Add(SpotRefusal.TooLow, 1f);
			tally.Add(SpotRefusal.House);
			tally.Add(SpotRefusal.House);
			Assert.Equal(6, tally.Total);
			Assert.Equal("in 6 spots - 3 crowding a house, 2 on uneven ground, the flattest rising and falling 3.4m, 1 too low", tally.Describe());
		}

		/// <summary>
		/// Ground too low for a sitting log says how near the nearest came to being high enough
		/// </summary>
		[Fact]
		public void DescribesHowNearTheLowGroundCame()
		{
			SpotTally tally = new SpotTally();
			tally.Add(SpotRefusal.TooLow, 0.1f, 0.3f);
			tally.Add(SpotRefusal.TooLow, 0.2f, 0.04f);
			tally.Add(SpotRefusal.Path, 0f, 0.01f);
			Assert.Equal("in 3 spots - 2 too low, the nearest by 0.04m, 1 on a path", tally.Describe());
		}

		/// <summary>
		/// A farm the crop doesn't grow anywhere on is told from one that only lacks room
		/// </summary>
		[Fact]
		public void TellsNothingGrowingFromNoRoom()
		{
			SpotTally tally = new SpotTally();
			Assert.False(tally.OnlyNothingGrows);
			Assert.Equal("in 0 spots", tally.Describe());
			tally.Add(SpotRefusal.NothingGrows);
			Assert.True(tally.OnlyNothingGrows);
			tally.Add(SpotRefusal.House);
			Assert.False(tally.OnlyNothingGrows);
		}
	}
}
