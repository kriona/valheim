using System.Collections.Generic;
using Kriona.Ground;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log tells a beehive whose honey has stopped building up, and how it lists what covers one
	/// </summary>
	public class HiveWatchTests
	{
		/// <summary>
		/// Checks that a hive has stalled only when it isn't full and neither its honey nor how far its next honey has got
		/// has moved since the last check - not when its next honey moved on, it gained honey, a viking took its honey,
		/// or it's full
		/// </summary>
		/// <param name="lastLevel">Its honey at the last check</param>
		/// <param name="lastProduct">How far its next honey had got then</param>
		/// <param name="level">Its honey now</param>
		/// <param name="product">How far its next honey has got now</param>
		/// <param name="stalled">Whether it has stalled</param>
		[Theory]
		[InlineData(1, 300f, 1, 300f, true)]
		[InlineData(0, 0f, 0, 0f, true)]
		[InlineData(1, 300f, 1, 360f, false)]
		[InlineData(1, 1190f, 2, 0f, false)]
		[InlineData(3, 500f, 0, 500f, false)]
		[InlineData(4, 200f, 4, 200f, false)]
		public void StallsOnlyWhenNothingMoved(int lastLevel, float lastProduct, int level, float product, bool stalled)
		{
			Assert.Equal(stalled, HiveWatch.Stalled(lastLevel, lastProduct, level, product, 4));
		}

		/// <summary>
		/// Checks that what covers a hive is listed the most first, ties by name, with the rest counted together
		/// </summary>
		[Fact]
		public void ListsWhatCoversItTheMostFirst()
		{
			Dictionary<string, int> hits = new Dictionary<string, int>
			{
				{ "the ground", 4 },
				{ "wood_roof", 9 },
				{ "stone_wall_4x2", 4 },
				{ "wood_beam", 1 },
				{ "wood_pole", 2 }
			};
			Assert.Equal("wood_roof 9, stone_wall_4x2 4, the ground 4, 3 more", CoverRays.ListHits(hits, 3));
			Assert.Equal("wood_roof 9", CoverRays.ListHits(new Dictionary<string, int> { { "wood_roof", 9 } }, 3));
			Assert.Equal("nothing", CoverRays.ListHits(new Dictionary<string, int>(), 3));
		}

		/// <summary>
		/// Checks that a stretch of the network time is put in game hours by the day's length
		/// </summary>
		[Fact]
		public void PutsTimeInGameHours()
		{
			Assert.Equal("8.0 game hours", HiveWatch.GameHours(600.0, 1800.0));
			Assert.Equal("1.0 game hour", HiveWatch.GameHours(75.0, 1800.0));
			Assert.Equal("64.0 game hours", HiveWatch.GameHours(4800.0, 1800.0));
			Assert.Equal("0.0 game hours", HiveWatch.GameHours(0.0, 1800.0));
		}
	}
}
