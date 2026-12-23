using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log counts a village's resources each day, against the day before and apart from what players
	/// moved
	/// </summary>
	public class ResourceTallyTests
	{
		/// <summary>
		/// Makes a count of items from pairs of names and amounts
		/// </summary>
		/// <param name="pairs">Each item's prefab name, then how many</param>
		/// <returns>The count</returns>
		private static Dictionary<string, int> Counts(params object[] pairs)
		{
			Dictionary<string, int> counts = new Dictionary<string, int>();
			for (int i = 0; i < pairs.Length; i += 2)
			{
				counts[(string)pairs[i]] = (int)pairs[i + 1];
			}
			return(counts);
		}

		/// <summary>
		/// Checks that the first count lists every item in name order with no changes
		/// </summary>
		[Fact]
		public void TheFirstCountListsEveryItemInNameOrder()
		{
			ResourceTally tally = new ResourceTally();
			Assert.Equal("day 41 06:00, the first count - 125 items of 3 kinds - Resin 5, Stone 20, Wood 100", tally.Count(Counts("Wood", 100, "Stone", 20, "Resin", 5), Counts(), "day 41 06:00", 41));
			Assert.Equal(41, tally.Day);
		}

		/// <summary>
		/// Checks that a later count gives each item's change, those run out of at 0 and new ones, and the change in all
		/// </summary>
		[Fact]
		public void ALaterCountGivesEachChange()
		{
			ResourceTally tally = new ResourceTally();
			tally.Count(Counts("Wood", 100, "Stone", 20, "Resin", 5), Counts(), "day 41 06:00", 41);
			string text = tally.Count(Counts("Wood", 115, "Stone", 20, "Flint", 3), Counts(), "day 42 06:01", 42);
			Assert.Equal("day 42 06:01, since day 41 06:00 - 138 items of 3 kinds, +13, +13 without players' moves - Flint 3 (+3), Resin 0 (-5), Stone 20, Wood 115 (+15)", text);
		}

		/// <summary>
		/// Checks that what players moved shows on its own and is left out of the village's own change, with moves one
		/// way and back netting out
		/// </summary>
		[Fact]
		public void PlayersMovesAreLeftOutOfTheVillagesOwnChange()
		{
			ResourceTally tally = new ResourceTally();
			tally.Count(Counts("Wood", 100, "Stone", 20), Counts(), "day 41 06:00", 41);
			tally.PlayerMoved("Wood", 30);
			tally.PlayerMoved("Stone", -4);
			tally.PlayerMoved("Resin", 2);
			tally.PlayerMoved("Resin", -2);
			string text = tally.Count(Counts("Wood", 140, "Stone", 10), Counts(), "day 42 06:00", 42);
			Assert.Equal("day 42 06:00, since day 41 06:00 - 150 items of 2 kinds, +30, +4 without players' moves - Stone 10 (-10), Wood 140 (+40); players put in Wood 30; players took Stone 4", text);
		}

		/// <summary>
		/// Checks that moves before the first count aren't noted, and that each count starts the moves over
		/// </summary>
		[Fact]
		public void MovesStartOverWithEachCount()
		{
			ResourceTally tally = new ResourceTally();
			tally.PlayerMoved("Wood", 50);
			tally.Count(Counts("Wood", 100), Counts(), "day 41 06:00", 41);
			tally.PlayerMoved("Wood", 10);
			tally.Count(Counts("Wood", 110), Counts(), "day 42 06:00", 42);
			Assert.Equal("day 43 06:00, since day 42 06:00 - 110 items of 1 kinds, 0, 0 without players' moves - Wood 110", tally.Count(Counts("Wood", 110), Counts(), "day 43 06:00", 43));
		}

		/// <summary>
		/// Checks that what's still in the stations is listed last, in name order, without changing the counts it's part of
		/// </summary>
		[Fact]
		public void WhatIsStillInTheStationsIsListedLast()
		{
			ResourceTally tally = new ResourceTally();
			Assert.Equal("day 15 00:00, the first count - 565 items of 2 kinds - BarleyFlour 555, Copper 10; still in stations BarleyFlour 487, Copper 3", tally.Count(Counts("BarleyFlour", 555, "Copper", 10), Counts("Copper", 3, "BarleyFlour", 487), "day 15 00:00", 15));
			tally.PlayerMoved("BarleyFlour", 5);
			Assert.Equal("day 16 00:00, since day 15 00:00 - 433 items of 2 kinds, -132, -137 without players' moves - BarleyFlour 423 (-132), Copper 10; players put in BarleyFlour 5; still in stations BarleyFlour 422", tally.Count(Counts("BarleyFlour", 423, "Copper", 10), Counts("BarleyFlour", 422), "day 16 00:00", 16));
		}

		/// <summary>
		/// Checks that a village with nothing says so
		/// </summary>
		[Fact]
		public void AnEmptyVillageSaysSo()
		{
			Assert.Equal("0 items of 0 kinds - nothing", ResourceTally.Describe(null, Counts(), Counts(), Counts()));
		}
	}
}
