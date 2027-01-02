using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a Deep North city trades with the merchants from the Deep North when its farm falls short (see
	/// DeepNorthSupplies and TraderStock.DeepNorthSupply)
	/// </summary>
	public class DeepNorthSuppliesTests
	{
		/// <summary>
		/// What the city uses a day of each crop (see DEEP_NORTH_CITIES.md's What the City Needs a Day)
		/// </summary>
		private static readonly Dictionary<string, int> UsedADay = new Dictionary<string, int> { { CityFood.Poteitr, 32 }, { CityFood.Oat, 24 }, { CityFood.Kale, 20 } };

		/// <summary>
		/// Finds an item's line in what a Deep North merchant trades at a kind of city
		/// </summary>
		/// <param name="city">The kind of city, or null for a village</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The line, which there's only ever one of, or null</returns>
		private static TraderStock.Line Find(CityKind city, string prefab)
		{
			List<TraderStock.Line> found = TraderStock.LinesFor(TraderStock.DeepNorth, false, city).FindAll((TraderStock.Line line) => line.Prefab == prefab);
			Assert.True(found.Count <= 1, prefab);
			return((found.Count > 0) ? found[0] : null);
		}

		/// <summary>
		/// Makes the ledger of a city with all the crops it keeps
		/// </summary>
		/// <returns>The ledger</returns>
		private static CityLedger Full()
		{
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.DeepNorthFeast };
			ledger.Stored[CityFood.Poteitr] = DeepNorthSupplies.PoteitrKept;
			ledger.Stored[CityFood.OatFlour] = 100;
			ledger.Stored[CityFood.Oat] = DeepNorthSupplies.OatsKept - 100;
			ledger.Stored[CityFood.Kale] = DeepNorthSupplies.KaleKept;
			return(ledger);
		}

		/// <summary>
		/// Checks that each visit brings 3 days or more of every crop, always all of it, in sets of 10, and that a village's
		/// merchants bring none
		/// </summary>
		[Fact]
		public void EachVisitBringsThreeDaysOfEveryCrop()
		{
			foreach (KeyValuePair<string, int> crop in UsedADay)
			{
				Assert.Equal(3 * crop.Value, DeepNorthSupplies.Low[crop.Key]);
				TraderStock.Line line = Find(CityKind.DeepNorth, crop.Key);
				Assert.False(line.BuyOnly);
				Assert.True(line.Full);
				Assert.Equal(8f, line.Price);
				Assert.Equal(10, TraderStock.SetSize(line, 50, false, false));
				Assert.True(TraderStock.StartCount(line, 50) >= 3 * crop.Value, crop.Key);
				Assert.Null(Find(null, crop.Key));
			}
		}

		/// <summary>
		/// Checks that a Deep North merchant at a city there trades the rest of what one does in a village, buying its hides
		/// and sinew and selling the charred bones its shield generators burn
		/// </summary>
		[Fact]
		public void TradesTheDeepNorthsGoods()
		{
			foreach (string prefab in new[] { DeepNorthSupplies.MooseHide, DeepNorthSupplies.MooseSinew, DeepNorthSupplies.SealPelt })
			{
				Assert.True(DeepNorthSupplies.Sells(prefab));
				Assert.True(Find(CityKind.DeepNorth, prefab).BuyOnly);
			}
			Assert.False(DeepNorthSupplies.Sells(CityFood.MooseMeat));
			Assert.False(Find(CityKind.DeepNorth, CityFood.Lingonberry).BuyOnly);
			Assert.False(Find(CityKind.DeepNorth, CityShields.Fuel).BuyOnly);
		}

		/// <summary>
		/// Checks that the city buys a crop only with under 3 days of it, and then up to all it keeps
		/// </summary>
		/// <param name="crop">The crop's prefab name</param>
		/// <param name="held">How many the city has</param>
		/// <param name="expected">How many it buys</param>
		[Theory]
		[InlineData(CityFood.Poteitr, 96, 0)]
		[InlineData(CityFood.Poteitr, 95, 105)]
		[InlineData(CityFood.Oat, 71, 79)]
		[InlineData(CityFood.Kale, 0, 120)]
		[InlineData(CityFood.Kale, 130, 0)]
		[InlineData(CityFood.Lingonberry, 0, 0)]
		public void BuysACropOnceItIsShort(string crop, int held, int expected)
		{
			Assert.Equal(expected, DeepNorthSupplies.ToBuy(crop, held));
		}

		/// <summary>
		/// Checks that running short of any one crop makes the city short, with the oats ground into flour counted as oats
		/// and what's on its way home as the city's
		/// </summary>
		[Fact]
		public void ShortOfAnyCrop()
		{
			CityLedger ledger = Full();
			Assert.False(DeepNorthSupplies.Short(ledger));
			ledger.Stored[CityFood.Oat] = 0;
			Assert.Equal(100, DeepNorthSupplies.Held(ledger, CityFood.Oat));
			Assert.False(DeepNorthSupplies.Short(ledger));
			ledger.Stored[CityFood.OatFlour] = 71;
			Assert.True(DeepNorthSupplies.Short(ledger));
			ledger.OnTheWay[CityFood.Oat] = 1;
			Assert.False(DeepNorthSupplies.Short(ledger));
			ledger = Full();
			ledger.Stored[CityFood.Kale] = 59;
			Assert.True(DeepNorthSupplies.Short(ledger));
		}
	}
}
