using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city sells as excess and how a Sell excess quest's Vikings share it (see CityExcess)
	/// </summary>
	public class CityExcessTests
	{
		/// <summary>
		/// Checks that stone, feathers and resin are sold past half a chest, and nothing else but wood, tar and linen thread
		/// </summary>
		[Fact]
		public void SellsGoodsPastHalfAChest()
		{
			Assert.Equal(600, CityExcess.Kept("Stone", 50, 2200));
			Assert.Equal(25, CityExcess.Excess("Stone", 625, 50, 2200));
			Assert.Equal(1, CityExcess.Excess("Feathers", 601, 50, 2200));
			Assert.Equal(0, CityExcess.Excess("FineWood", 5000, 50, 2200));
			Assert.Equal(int.MaxValue, CityExcess.Kept("Coins", 999, 2200));
		}

		/// <summary>
		/// Checks that wood is sold only past what the chests keeping it keep, and none while no such chest is loaded
		/// </summary>
		[Fact]
		public void SellsWoodPastFullChests()
		{
			Assert.Equal(0, CityExcess.Excess("Wood", 2200, 50, 2200));
			Assert.Equal(70, CityExcess.Excess("Wood", 2270, 50, 2200));
			Assert.Equal(0, CityExcess.Excess("Wood", 5000, 50, 0));
		}

		/// <summary>
		/// Checks that a city never sells wood while it goes on quests for it or its Merchant buys it
		/// </summary>
		[Fact]
		public void NeverSellsWoodItWants()
		{
			for (int held = 0; held <= 3000; held += 10)
			{
				if (CityExcess.Excess("Wood", held, 50, 2200) > 0)
				{
					CityLedger ledger = new CityLedger();
					ledger.Kept["Wood"] = 2200;
					ledger.Stored["Wood"] = held;
					Assert.False(CityNeeds.WantsWood(ledger));
					Assert.Equal(0, CityBuying.RoundOf("Wood", held, 2200, 50));
				}
			}
		}

		/// <summary>
		/// Checks that each Viking takes as much as their carry weight leaves room for, in turn and in order
		/// </summary>
		[Fact]
		public void SharesByCarryWeight()
		{
			List<KeyValuePair<string, int>> goods = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 120), new KeyValuePair<string, int>("Feathers", 30) };
			Dictionary<string, float> weights = new Dictionary<string, float> { { "Wood", 2f }, { "Feathers", 0.1f } };
			List<List<KeyValuePair<string, int>>> shares = CityExcess.Share(goods, weights, new List<float> { 100f, 200f });
			Assert.Equal(2, shares.Count);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 50) }, shares[0]);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 70), new KeyValuePair<string, int>("Feathers", 30) }, shares[1]);
		}

		/// <summary>
		/// Checks that a Viking with no room takes nothing
		/// </summary>
		[Fact]
		public void NoRoomTakesNothing()
		{
			List<KeyValuePair<string, int>> goods = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Stone", 10) };
			List<List<KeyValuePair<string, int>>> shares = CityExcess.Share(goods, new Dictionary<string, float> { { "Stone", 2f } }, new List<float> { -20f });
			Assert.Empty(shares[0]);
		}

		/// <summary>
		/// Checks that a city keeps 200 tar and sells the rest to a merchant, but never takes it on a Sell excess quest
		/// </summary>
		[Fact]
		public void SellsTarPastTwoHundred()
		{
			Assert.Equal(200, CityExcess.Kept("Tar", 100, 2200));
			Assert.Equal(200, CityExcess.Excess("Tar", 400, 100, 2200));
			Assert.Equal(0, CityExcess.Excess("Tar", 150, 100, 2200));
			Assert.False(CityExcess.IsGood("Tar"));
		}

		/// <summary>
		/// Checks that a city keeps 200 linen thread and sells a merchant the rest in whole stacks, but never takes it on a
		/// Sell excess quest
		/// </summary>
		[Fact]
		public void SellsLinenThreadPastTwoHundred()
		{
			Assert.Equal(0, CityExcess.Excess("LinenThread", 200, 50, 2200));
			Assert.Equal(60, CityExcess.Excess("LinenThread", 260, 50, 2200));
			Assert.Equal(50, CityTraderDeal.ExcessSale("LinenThread", 260, 50, 50, 2200));
			Assert.False(CityExcess.IsGood("LinenThread"));
		}

		/// <summary>
		/// Checks that the shop sells healing and stamina mead past half of what the Brewery's chest keeps, 55 of 110,
		/// never what the Merchant would buy, and no poison resistance mead
		/// </summary>
		[Fact]
		public void ShopSellsMeadPastHalfTheBrewerysChest()
		{
			CityChests.Kept[] keeps = CityChests.RoleFrom(CityDeliveries.MadeInto("MeadHealthMedium"));
			foreach (string mead in CityExcess.MeadsSold)
			{
				Assert.Equal(CityDeliveries.MadeInto("MeadHealthMedium"), CityDeliveries.MadeInto(mead));
				int capacity = CityChests.Limit(keeps, System.Array.Find(keeps, (CityChests.Kept kept) => kept.Item == mead), 24, 10);
				Assert.Equal(110, capacity);
				Assert.Equal(0, CityExcess.MeadExcess(mead, 55, capacity));
				Assert.Equal(1, CityExcess.MeadExcess(mead, 56, capacity));
				Assert.Equal(55, CityExcess.MeadExcess(mead, 110, capacity));
				Assert.Equal(0, CityExcess.MeadExcess(mead, 110, 0));
				for (int held = 0; held <= capacity; held++)
				{
					Assert.True(CityExcess.MeadExcess(mead, held, capacity) == 0 || CityBuying.Wanted(held, capacity) == 0);
				}
			}
			Assert.Equal(0, CityExcess.MeadExcess(CityBrewing.PoisonMead, 100, 20));
		}

		/// <summary>
		/// Checks that only a Plains city gathers tar, as much as it's short of 400
		/// </summary>
		[Fact]
		public void PlainsCitiesGatherTarUpToFourHundred()
		{
			Assert.Equal(400, VillageQuests.TarShort(true, ResourceBook.Plains, 0));
			Assert.Equal(150, VillageQuests.TarShort(true, ResourceBook.Plains, 250));
			Assert.Equal(0, VillageQuests.TarShort(true, ResourceBook.Plains, 450));
			Assert.Equal(0, VillageQuests.TarShort(false, ResourceBook.Plains, 0));
			Assert.Equal(0, VillageQuests.TarShort(true, ResourceBook.Mistlands, 0));
		}
	}
}
