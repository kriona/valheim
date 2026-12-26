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
			Assert.Equal("day 41 06:00, the first count - 125 items of 3 kinds - Resin 5, Stone 20, Wood 100", tally.Count(Counts("Wood", 100, "Stone", 20, "Resin", 5), Counts(), Counts(), "day 41 06:00", 41));
			Assert.Equal(41, tally.Day);
		}

		/// <summary>
		/// Checks that a later count gives each item's change, those run out of at 0 and new ones, and the change in all
		/// </summary>
		[Fact]
		public void ALaterCountGivesEachChange()
		{
			ResourceTally tally = new ResourceTally();
			tally.Count(Counts("Wood", 100, "Stone", 20, "Resin", 5), Counts(), Counts(), "day 41 06:00", 41);
			string text = tally.Count(Counts("Wood", 115, "Stone", 20, "Flint", 3), Counts(), Counts(), "day 42 06:01", 42);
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
			tally.Count(Counts("Wood", 100, "Stone", 20), Counts(), Counts(), "day 41 06:00", 41);
			tally.PlayerMoved("Wood", 30);
			tally.PlayerMoved("Stone", -4);
			tally.PlayerMoved("Resin", 2);
			tally.PlayerMoved("Resin", -2);
			string text = tally.Count(Counts("Wood", 140, "Stone", 10), Counts(), Counts(), "day 42 06:00", 42);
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
			tally.Count(Counts("Wood", 100), Counts(), Counts(), "day 41 06:00", 41);
			tally.PlayerMoved("Wood", 10);
			tally.Count(Counts("Wood", 110), Counts(), Counts(), "day 42 06:00", 42);
			Assert.Equal("day 43 06:00, since day 42 06:00 - 110 items of 1 kinds, 0, 0 without players' moves - Wood 110", tally.Count(Counts("Wood", 110), Counts(), Counts(), "day 43 06:00", 43));
		}

		/// <summary>
		/// Checks that what's queued in the stations and what they've finished are listed last, apart and in name order,
		/// without changing the counts they're part of
		/// </summary>
		[Fact]
		public void WhatIsInTheStationsIsListedLast()
		{
			ResourceTally tally = new ResourceTally();
			Assert.Equal("day 15 00:00, the first count - 565 items of 3 kinds - Barley 455, BarleyFlour 100, CopperOre 10; queued in stations Barley 450, CopperOre 3; finished in stations BarleyFlour 37", tally.Count(Counts("BarleyFlour", 100, "Barley", 455, "CopperOre", 10), Counts("CopperOre", 3, "Barley", 450), Counts("BarleyFlour", 37), "day 15 00:00", 15));
			tally.PlayerMoved("BarleyFlour", 5);
			Assert.Equal("day 16 00:00, since day 15 00:00 - 433 items of 2 kinds, -132, -137 without players' moves - Barley 0 (-455), BarleyFlour 423 (+323), CopperOre 10; players put in BarleyFlour 5; finished in stations BarleyFlour 422", tally.Count(Counts("BarleyFlour", 423, "CopperOre", 10), Counts(), Counts("BarleyFlour", 422), "day 16 00:00", 16));
		}

		/// <summary>
		/// Checks that what's queued counts as what it still is rather than what it will be, adding to what the village
		/// already has of it and leaving out what it then has none of, and that the counts given aren't changed
		/// </summary>
		[Fact]
		public void WhatIsQueuedCountsAsWhatItStillIs()
		{
			Dictionary<string, int> counts = Counts("Barley", 900, "BarleyFlour", 487, "Copper", 3, "Wood", 10);
			Dictionary<string, int> turned = ResourceTally.CountedAsQueued(counts, Counts("Barley", 450, "CopperOre", 3), Counts("BarleyFlour", 450, "Copper", 3));
			Assert.Equal(Counts("Barley", 1350, "BarleyFlour", 37, "CopperOre", 3, "Wood", 10), turned);
			Assert.Equal(Counts("Barley", 900, "BarleyFlour", 487, "Copper", 3, "Wood", 10), counts);
		}

		/// <summary>
		/// Checks that a village with nothing says so
		/// </summary>
		[Fact]
		public void AnEmptyVillageSaysSo()
		{
			Assert.Equal("0 items of 0 kinds - nothing", ResourceTally.Describe(null, Counts(), Counts(), Counts(), Counts()));
		}
	}
}
