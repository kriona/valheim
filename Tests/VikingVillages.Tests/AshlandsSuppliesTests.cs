using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what an Ashlands city trades with the merchants from the Mistlands it lives on (see AshlandsSupplies and
	/// TraderStock.AshlandsSupply)
	/// </summary>
	public class AshlandsSuppliesTests
	{
		/// <summary>
		/// What the city uses a day of each supply (see ASHLANDS_CITIES.md's What the City Needs a Day)
		/// </summary>
		private static readonly Dictionary<string, int> UsedADay = new Dictionary<string, int> { { SapExtractors.Sap, 33 }, { QuestLoot.Magecap, 10 }, { QuestLoot.JotunPuffs, 4 } };

		/// <summary>
		/// Finds an item's line in what a Mistlands merchant trades at a kind of city
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The line, which there's only ever one of, or null</returns>
		private static TraderStock.Line Find(CityKind city, string prefab)
		{
			List<TraderStock.Line> found = TraderStock.CityLinesFor(TraderStock.Mistlands, false, city).FindAll((TraderStock.Line line) => line.Prefab == prefab);
			Assert.True(found.Count <= 1, prefab);
			return((found.Count > 0) ? found[0] : null);
		}

		/// <summary>
		/// Checks that each visit brings more of every supply than the city uses until the next, always all of it, in sets
		/// of 10
		/// </summary>
		[Fact]
		public void EachVisitBringsEnoughUntilTheNext()
		{
			foreach (KeyValuePair<string, int> supply in UsedADay)
			{
				TraderStock.Line line = Find(CityKind.Ashlands, supply.Key);
				Assert.False(line.BuyOnly);
				Assert.True(line.Full);
				Assert.Equal(8f, line.Price);
				Assert.Equal(10, TraderStock.SetSize(line, 50, false, false));
				Assert.True(TraderStock.StartCount(line, 50) >= supply.Value * Merchant.SupplierDays, supply.Key);
				Assert.InRange(AshlandsSupplies.Bought[supply.Key], 6 * supply.Value, 7 * supply.Value);
			}
			TraderStock.Line mead = Find(CityKind.Ashlands, CityBrewing.HarborHealingMead);
			Assert.Equal(5, TraderStock.StartCount(mead, 10));
			Assert.Equal(1, TraderStock.SetSize(mead, 10, false, false));
		}

		/// <summary>
		/// Checks that only an Ashlands city's merchants bring magecaps and buy asksvin hides, and that one from the
		/// Ashlands trades what one does in a village there
		/// </summary>
		[Fact]
		public void OnlyAnAshlandsCityIsSupplied()
		{
			Assert.True(Find(CityKind.Ashlands, AshlandsSupplies.AsksvinHide).BuyOnly);
			Assert.Null(Find(CityKind.Mistlands, AshlandsSupplies.AsksvinHide));
			Assert.True(Find(CityKind.Mistlands, QuestLoot.Magecap).BuyOnly);
			Assert.Equal(1, Find(CityKind.Mistlands, SapExtractors.Sap).Stacks);
			List<TraderStock.Line> own = TraderStock.CityLinesFor(TraderStock.Ashlands, false, CityKind.Ashlands);
			Assert.Contains(own, (TraderStock.Line line) => line.Prefab == AshlandsSupplies.AsksvinHide && line.BuyOnly);
			Assert.Contains(own, (TraderStock.Line line) => line.Prefab == CityFood.Vineberry && !line.BuyOnly);
		}

		/// <summary>
		/// Checks that the city tops up each supply to all it keeps, and buys nothing else this way
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="held">How many the city has</param>
		/// <param name="expected">How many it buys</param>
		[Theory]
		[InlineData(SapExtractors.Sap, 134, 66)]
		[InlineData(SapExtractors.Sap, 200, 0)]
		[InlineData(SapExtractors.Sap, 260, 0)]
		[InlineData(QuestLoot.Magecap, 40, 20)]
		[InlineData(QuestLoot.JotunPuffs, 0, 24)]
		[InlineData(CityFood.Fiddlehead, 0, 0)]
		public void TopsUpItsSupplies(string item, int held, int expected)
		{
			Assert.Equal(expected, AshlandsSupplies.ToBuy(item, held));
		}

		/// <summary>
		/// Checks that the city sells its asksvin hides past a stack and what its goal has set aside
		/// </summary>
		[Fact]
		public void SellsItsSpareHides()
		{
			Assert.Equal(118, AshlandsSupplies.HidesToSell(168, 0));
			Assert.Equal(108, AshlandsSupplies.HidesToSell(168, 10));
			Assert.Equal(0, AshlandsSupplies.HidesToSell(40, 0));
		}
	}
}
