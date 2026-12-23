using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which barracks chest keeps the arrows a city's Smith crafts, and when they take them there (see CityArrows)
	/// </summary>
	public class CityArrowsTests
	{
		/// <summary>
		/// Checks that good arrows go to the barracks' arrow chest, practice arrows to its practice chest, and that
		/// silver arrows - crafted apart - and bolts have none of the Smith's
		/// </summary>
		[Fact]
		public void FindsBarracksChest()
		{
			Assert.Equal(CityDesigns.BarracksName + ":1", CityArrows.ChestFor("ArrowNeedle"));
			Assert.Equal(CityDesigns.BarracksName + ":2", CityArrows.ChestFor("ArrowFlint"));
			Assert.Equal(CityDesigns.BarracksName + ":2", CityArrows.ChestFor(CityArrows.AmmoSample));
			Assert.Null(CityArrows.ChestFor("BoltIron"));
			// The same answers once they've been looked up
			Assert.Equal(CityDesigns.BarracksName + ":1", CityArrows.ChestFor("ArrowNeedle"));
			Assert.Null(CityArrows.ChestFor("BoltIron"));
		}

		/// <summary>
		/// Checks that the Smith holds on to the arrows while there's more to craft, and what sends them to the barracks
		/// </summary>
		/// <param name="carried">How many arrows they carry</param>
		/// <param name="raid">Whether a raid is on</param>
		/// <param name="held">How many the barracks' chest holds</param>
		/// <param name="working">Whether it's their work time</param>
		/// <param name="room">How many more they can carry</param>
		/// <param name="craftingLeft">Whether there may be something left to craft</param>
		/// <param name="expected">What sends them off, by name</param>
		[Theory]
		[InlineData(40, false, 100, true, 500, true, "None")]
		[InlineData(40, false, -1, true, 500, true, "None")]
		[InlineData(40, false, 100, true, 20, true, "None")]
		[InlineData(40, false, 100, true, 500, false, "NothingLeft")]
		[InlineData(40, false, 100, false, 500, true, "WorkOver")]
		[InlineData(40, false, 100, true, 19, true, "Full")]
		[InlineData(40, false, 0, true, 500, true, "BarracksOut")]
		[InlineData(40, true, 100, true, 500, true, "Raid")]
		[InlineData(0, true, 0, false, 0, false, "None")]
		public void PicksWhenToDeliver(int carried, bool raid, int held, bool working, int room, bool craftingLeft, string expected)
		{
			Assert.Equal(expected, CityArrows.TripFor(carried, raid, held, working, room, 20, craftingLeft).ToString());
		}

		/// <summary>
		/// Checks that every kind of arrow bound for a chest counts as waiting for it, and nothing else does
		/// </summary>
		[Fact]
		public void CountsArrowsOnTheirWay()
		{
			Dictionary<string, int> carried = new Dictionary<string, int> { { "ArrowNeedle", 40 }, { "ArrowObsidian", 20 }, { "ArrowFlint", 60 }, { "Wood", 10 } };
			Assert.Equal(60, CityArrows.Waiting(CityDesigns.BarracksName + ":1", carried));
			Assert.Equal(60, CityArrows.Waiting(CityDesigns.BarracksName + ":2", carried));
			Assert.Equal(0, CityArrows.Waiting(CityDesigns.BarracksName + ":1", new Dictionary<string, int>()));
		}

		/// <summary>
		/// Checks that arrows on their way take up the chest's room, so no one crafts them twice, and that a chest that
		/// can't be seen wants none
		/// </summary>
		[Fact]
		public void LeavesRoomForArrowsOnTheirWay()
		{
			Assert.True(CityArrows.WantsBatch(100, 80, 20));
			Assert.False(CityArrows.WantsBatch(100, 81, 20));
			Assert.False(CityArrows.WantsBatch(int.MaxValue, 0, 20));
		}
	}
}
