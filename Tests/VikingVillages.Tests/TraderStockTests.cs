using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which lists a wandering merchant's stock comes from, how its items are merged, the sets they're traded in,
	/// what a set costs and how the stock is saved
	/// </summary>
	public class TraderStockTests
	{
		/// <summary>
		/// Finds an item's line in what a merchant at a village of a biome trades, in a world without Zombie Apocalypse
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The line, or null</returns>
		private static TraderStock.Line Find(int biome, string prefab)
		{
			return(Find(biome, prefab, false));
		}

		/// <summary>
		/// Finds an item's line in what a merchant at a village of a biome trades
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="zombies">Whether Zombie Apocalypse runs in the world</param>
		/// <returns>The line, or null</returns>
		private static TraderStock.Line Find(int biome, string prefab, bool zombies)
		{
			return(TraderStock.LinesFor(biome, zombies).Find((TraderStock.Line line) => line.Prefab == prefab));
		}

		/// <summary>
		/// Checks that every village gets the list for every biome
		/// </summary>
		[Fact]
		public void EveryBiomeGetsTheEverydayList()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				Assert.NotNull(Find(biome, "Stone"));
				Assert.NotNull(Find(biome, "Ruby"));
			}
		}

		/// <summary>
		/// Checks that a biome's own list is only for that biome, so a Swamp merchant doesn't sell the Meadows' raspberries,
		/// though it buys them
		/// </summary>
		[Fact]
		public void ABiomesOwnListIsOnlyForIt()
		{
			Assert.False(Find(TraderStock.Meadows, "Raspberry").BuyOnly);
			Assert.True(Find(TraderStock.Swamp, "Raspberry").BuyOnly);
			Assert.Null(Find(TraderStock.BlackForest, "HardAntler"));
		}

		/// <summary>
		/// Checks that a merchant buys every trophy one of its biome or an easier one buys, once each and at the same price,
		/// and none that only a merchant of a harder biome does
		/// </summary>
		[Fact]
		public void TrophiesOfEveryEasierBiomeAreBought()
		{
			Dictionary<string, float> expected = new Dictionary<string, float>();
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				foreach (TraderStock.StockList list in TraderStock.Lists.Where((TraderStock.StockList list) => list.Reach == TraderStock.Reach.Only && list.Biome == biome))
				{
					foreach (TraderStock.Line line in list.Lines.Where((TraderStock.Line line) => TraderStock.IsTrophy(line.Prefab)))
					{
						Assert.True(!expected.TryGetValue(line.Prefab, out float price) || price == line.Price, line.Prefab + " has two prices");
						expected[line.Prefab] = line.Price;
					}
				}
				List<TraderStock.Line> trophies = TraderStock.LinesFor(biome, false).FindAll((TraderStock.Line line) => TraderStock.IsTrophy(line.Prefab));
				Assert.All(trophies, (TraderStock.Line line) => Assert.True(line.BuyOnly));
				Assert.Equal(expected.Count, trophies.Count);
				Assert.Equal(expected, trophies.ToDictionary((TraderStock.Line line) => line.Prefab, (TraderStock.Line line) => line.Price));
			}
		}

		/// <summary>
		/// Checks that a merchant buys what a merchant of an easier biome sells, in the same set and at the price of the
		/// nearest easier biome selling it, but nothing an easier merchant only buys besides trophies and boss items, nor
		/// what a harder one sells
		/// </summary>
		[Fact]
		public void EasierBiomesWaresAreBought()
		{
			TraderStock.Line copper = Find(TraderStock.Plains, "Copper");
			Assert.True(copper.BuyOnly);
			Assert.Equal(10, copper.Count);
			Assert.Equal(10f, copper.Price);
			Assert.Equal(0, TraderStock.StartCount(copper, 30));
			Assert.True(Find(TraderStock.DeepNorth, "AxeStone").BuyOnly);
			Assert.Equal(12f, Find(TraderStock.Mistlands, "MeadStaminaMinor").Price);
			Assert.Null(Find(TraderStock.Swamp, "HardAntler"));
			Assert.Null(Find(TraderStock.Meadows, "Copper"));
			Assert.False(Find(TraderStock.Mountains, "Iron").BuyOnly);
		}

		/// <summary>
		/// Checks that boss items are bought from their own biome on, at the same price in each, and never in an easier one
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="from">The biome whose merchants buy it first</param>
		/// <param name="price">What each is worth</param>
		[Theory]
		[InlineData("AncientSeed", TraderStock.BlackForest, 15f)]
		[InlineData("WitheredBone", TraderStock.Swamp, 20f)]
		[InlineData("CryptKey", TraderStock.Swamp, 50f)]
		[InlineData("DragonEgg", TraderStock.Mountains, 100f)]
		[InlineData("Wishbone", TraderStock.Mountains, 300f)]
		[InlineData("GoblinTotem", TraderStock.Plains, 100f)]
		[InlineData("DvergrKey", TraderStock.Mistlands, 200f)]
		public void BossItemsAreBoughtFromTheirBiomeOn(string item, int from, float price)
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				TraderStock.Line line = Find(biome, item);
				if (biome < from)
				{
					Assert.Null(line);
					continue;
				}
				Assert.True(line.BuyOnly);
				Assert.Equal(price, line.Price);
			}
		}

		/// <summary>
		/// Checks that a merchant buys the protection and battle idols of its biome's tier and every easier one, one at a
		/// time, never selling them or buying a harder tier's
		/// </summary>
		[Fact]
		public void IdolsAreBoughtUpToTheBiomesTier()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				for (int tier = TraderStock.Meadows; tier <= TraderStock.DeepNorth; tier++)
				{
					foreach (string kind in new[] { "Armor", "Weapon" })
					{
						TraderStock.Line idol = Find(biome, "Upgrader" + tier + kind);
						if (tier > biome)
						{
							Assert.Null(idol);
							continue;
						}
						Assert.True(idol.BuyOnly);
						Assert.Equal(TraderStock.IdolPrice * (tier + 1), idol.Price);
						Assert.Equal(1, TraderStock.SetSize(idol, 20, false, false));
					}
				}
			}
		}

		/// <summary>
		/// Checks that an "and harder" list is for its own biome and every harder one, never an easier one
		/// </summary>
		[Fact]
		public void AndHarderListsReachUp()
		{
			Assert.Null(Find(TraderStock.Meadows, "HelmetDverger"));
			Assert.NotNull(Find(TraderStock.BlackForest, "HelmetDverger"));
			Assert.NotNull(Find(TraderStock.DeepNorth, "HelmetDverger"));
			Assert.Null(Find(TraderStock.Plains, "BlackMarble"));
			Assert.NotNull(Find(TraderStock.Mistlands, "BlackMarble"));
		}

		/// <summary>
		/// Checks that an item on two lists for the same village keeps the larger amount - the Mountains' 20 iron
		/// </summary>
		[Fact]
		public void TwoListsKeepTheLargerAmount()
		{
			Assert.Equal(10, Find(TraderStock.Swamp, "Iron").Count);
			Assert.Equal(20, Find(TraderStock.Mountains, "Iron").Count);
			Assert.Equal(20, Find(TraderStock.DeepNorth, "Iron").Count);
		}

		/// <summary>
		/// Checks that thistle is sold in the Black Forest, where it grows, and only bought in the Swamp
		/// </summary>
		[Fact]
		public void ThistleIsBlackForestStock()
		{
			Assert.False(Find(TraderStock.BlackForest, "Thistle").BuyOnly);
			Assert.True(Find(TraderStock.Swamp, "Thistle").BuyOnly);
		}

		/// <summary>
		/// Checks that dandelions and honey are sold in the Meadows and only bought in harder biomes, and that needles are
		/// sold in the Plains and only bought in the Mistlands
		/// </summary>
		[Fact]
		public void DandelionsHoneyAndNeedlesAreSold()
		{
			Assert.False(Find(TraderStock.Meadows, "Dandelion").BuyOnly);
			Assert.False(Find(TraderStock.Meadows, "Honey").BuyOnly);
			Assert.Equal(1, Find(TraderStock.Meadows, "Honey").Stacks);
			Assert.True(Find(TraderStock.Plains, "Dandelion").BuyOnly);
			Assert.True(Find(TraderStock.Plains, "Honey").BuyOnly);
			Assert.False(Find(TraderStock.Plains, "Needle").BuyOnly);
			Assert.Equal(1, Find(TraderStock.Plains, "Needle").Stacks);
			Assert.True(Find(TraderStock.Mistlands, "Needle").BuyOnly);
		}

		/// <summary>
		/// Checks that silver arrows are sold from the Mountains on only while Zombie Apocalypse runs, and not at all
		/// without it
		/// </summary>
		[Fact]
		public void SilverArrowsComeWithZombies()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				Assert.Null(Find(biome, "ArrowSilver", false));
				TraderStock.Line arrows = Find(biome, "ArrowSilver", true);
				if (biome < TraderStock.Mountains)
				{
					Assert.Null(arrows);
					continue;
				}
				Assert.False(arrows.BuyOnly);
				Assert.Equal(2, arrows.Stacks);
			}
		}

		/// <summary>
		/// Checks that only a Meadows merchant sells queen bees, 2 at 200 each, and neither sells nor buys meads
		/// </summary>
		[Fact]
		public void MeadowsSellsQueenBeesAndNoMead()
		{
			TraderStock.Line bees = Find(TraderStock.Meadows, "QueenBee");
			Assert.False(bees.BuyOnly);
			Assert.Equal(2, bees.Count);
			Assert.Equal(200f, bees.Price);
			Assert.True(Find(TraderStock.Swamp, "QueenBee").BuyOnly);
			Assert.Null(Find(TraderStock.Meadows, "MeadHealthMinor"));
			Assert.Null(Find(TraderStock.Meadows, "MeadStaminaMinor"));
			Assert.False(Find(TraderStock.BlackForest, "MeadHealthMinor").BuyOnly);
		}

		/// <summary>
		/// Checks that frost resistance mead is sold from the Swamp on, and nowhere easier
		/// </summary>
		[Fact]
		public void FrostMeadFromTheSwampOn()
		{
			Assert.Null(Find(TraderStock.BlackForest, "MeadFrostResist"));
			for (int biome = TraderStock.Swamp; biome <= TraderStock.DeepNorth; biome++)
			{
				Assert.False(Find(biome, "MeadFrostResist").BuyOnly);
			}
		}

		/// <summary>
		/// Checks the Plains merchant only buys cloudberries, at 2 each, buys fuling totems one at a time and buys torn
		/// spirits, which the Mistlands merchant leaves
		/// </summary>
		[Fact]
		public void PlainsBuysCloudberriesTotemsAndTornSpirits()
		{
			TraderStock.Line berries = Find(TraderStock.Plains, "Cloudberry");
			Assert.True(berries.BuyOnly);
			Assert.Equal(2f, berries.Price);
			TraderStock.Line totem = Find(TraderStock.Plains, "GoblinTotem");
			Assert.True(totem.BuyOnly);
			Assert.Equal(100f, totem.Price);
			Assert.Equal(1, TraderStock.SetSize(totem, 30, false, false));
			Assert.True(Find(TraderStock.Plains, "YagluthDrop").BuyOnly);
			Assert.Null(Find(TraderStock.Mistlands, "YagluthDrop"));
		}

		/// <summary>
		/// Checks that only a Mistlands merchant buys what a harbor's hunts, mine raids and Fishers bring home to spare, and
		/// pays less for raw meat than for cooked
		/// </summary>
		/// <param name="prefab">The item's prefab - blood clots are GiantBloodSack</param>
		/// <param name="price">What each is worth</param>
		[Theory]
		[InlineData("BlackCore", 30f)]
		[InlineData("GiantBloodSack", 6f)]
		[InlineData("Hook", 30f)]
		[InlineData("Bilebag", 20f)]
		[InlineData("BugMeat", 12f)]
		[InlineData("HareMeat", 10f)]
		[InlineData("FishRaw", 1f)]
		public void MistlandsBuysAHarborsSpareFinds(string prefab, float price)
		{
			TraderStock.Line line = Find(TraderStock.Mistlands, prefab);
			Assert.True(line.BuyOnly);
			Assert.Equal(price, line.Price);
			Assert.Null(Find(TraderStock.Plains, prefab));
			Assert.Null(Find(TraderStock.Ashlands, prefab));
			TraderStock.Line cooked = Find(TraderStock.Mistlands, "Cooked" + prefab);
			Assert.True(cooked == null || cooked.Price > price);
		}

		/// <summary>
		/// Checks that what was only bought and is now sold starts with the amount asked for
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many the merchant starts with</param>
		[Theory]
		[InlineData(TraderStock.Meadows, "DeerHide", 20)]
		[InlineData(TraderStock.BlackForest, "BjornHide", 10)]
		[InlineData(TraderStock.BlackForest, "TrollHide", 10)]
		[InlineData(TraderStock.BlackForest, "MushroomYellow", 50)]
		[InlineData(TraderStock.Swamp, "Root", 10)]
		[InlineData(TraderStock.Mountains, "FreezeGland", 10)]
		[InlineData(TraderStock.Mountains, "WolfPelt", 10)]
		public void SoldInTheAmountsAsked(int biome, string prefab, int count)
		{
			TraderStock.Line line = Find(biome, prefab);
			Assert.False(line.BuyOnly);
			Assert.Equal(count, TraderStock.StartCount(line, 50));
		}

		/// <summary>
		/// Checks that no list names an item twice, and every price is above nothing
		/// </summary>
		[Fact]
		public void ListsAreTidy()
		{
			foreach (TraderStock.StockList list in TraderStock.Lists)
			{
				HashSet<string> seen = new HashSet<string>();
				foreach (TraderStock.Line line in list.Lines)
				{
					Assert.True(seen.Add(line.Prefab), line.Prefab + " is on a list twice");
					Assert.True(line.Price > 0f, line.Prefab + " has no price");
					Assert.True(line.BuyOnly || line.Stacks > 0 || line.Count > 0, line.Prefab + " sells none");
				}
			}
		}

		/// <summary>
		/// Checks that what's only bought starts with none in stock, and the rest with its stacks or count
		/// </summary>
		[Fact]
		public void StockStartsFromTheLists()
		{
			Assert.Equal(0, TraderStock.StartCount(Find(TraderStock.Meadows, "TrophyDeer"), 20));
			Assert.Equal(100, TraderStock.StartCount(Find(TraderStock.Meadows, "Stone"), 50));
			Assert.Equal(10, TraderStock.StartCount(Find(TraderStock.Meadows, "Ruby"), 20));
			Assert.Equal(40, TraderStock.StartCount(Find(TraderStock.BlackForest, "FishingBait"), 100));
		}

		/// <summary>
		/// Checks that a merchant comes with at least three quarters of a full start, rounded up, and at least one of
		/// anything it sells
		/// </summary>
		/// <param name="full">The full start</param>
		/// <param name="least">The least it comes with</param>
		[Theory]
		[InlineData(0, 0)]
		[InlineData(1, 1)]
		[InlineData(2, 2)]
		[InlineData(3, 3)]
		[InlineData(4, 3)]
		[InlineData(10, 8)]
		[InlineData(100, 75)]
		public void StartsWithAtLeastThreeQuarters(int full, int least)
		{
			Assert.Equal(least, TraderStock.StartLeast(full));
		}

		/// <summary>
		/// Checks the sets things are traded in - one for gear, trophies and treasure, 20 for bait, the count when it's less
		/// than a stack, and otherwise a stack
		/// </summary>
		[Fact]
		public void SetsFollowWhatTheItemIs()
		{
			Assert.Equal(1, TraderStock.SetSize(Find(TraderStock.Meadows, "AxeStone"), 1, false, false));
			Assert.Equal(1, TraderStock.SetSize(Find(TraderStock.Meadows, "TrophyDeer"), 20, true, false));
			Assert.Equal(1, TraderStock.SetSize(Find(TraderStock.Meadows, "Ruby"), 20, true, false));
			Assert.Equal(20, TraderStock.SetSize(Find(TraderStock.BlackForest, "FishingBait"), 100, false, true));
			Assert.Equal(10, TraderStock.SetSize(Find(TraderStock.BlackForest, "Copper"), 30, false, false));
			Assert.Equal(50, TraderStock.SetSize(Find(TraderStock.Meadows, "Stone"), 50, false, false));
			Assert.Equal(50, TraderStock.SetSize(Find(TraderStock.Meadows, "Honey"), 50, false, false));
		}

		/// <summary>
		/// Checks that a set costs what one does times the set, rounded, and never less than a coin
		/// </summary>
		[Fact]
		public void SetPricesRound()
		{
			Assert.Equal(10, TraderStock.SetPrice(Find(TraderStock.BlackForest, "FishingBait"), 20));
			Assert.Equal(217, TraderStock.SetPrice(Find(TraderStock.Swamp, "VineGreenSeeds"), 10));
			Assert.Equal(1, TraderStock.SetPrice(new TraderStock.Line { Price = 0.1f }, 1));
		}

		/// <summary>
		/// Checks that Haldor's prices are kept for what he sells too
		/// </summary>
		[Fact]
		public void HaldorsPricesAreKept()
		{
			Assert.Equal(620f, Find(TraderStock.BlackForest, "HelmetDverger").Price);
			Assert.Equal(950f, Find(TraderStock.BlackForest, "BeltStrength").Price);
			Assert.Equal(350f, Find(TraderStock.BlackForest, "FishingRod").Price);
		}

		/// <summary>
		/// Checks that treasure is priced at what the game says it's worth wherever it's on a list
		/// </summary>
		[Fact]
		public void TreasureGoesAtItsWorth()
		{
			foreach (KeyValuePair<string, int> treasure in TraderStock.Treasure)
			{
				TraderStock.Line line = Find(TraderStock.Meadows, treasure.Key);
				Assert.NotNull(line);
				Assert.Equal((float)treasure.Value, line.Price);
			}
		}

		/// <summary>
		/// Checks that the stock reads back the way it was written, leaving out lines it can't read
		/// </summary>
		[Fact]
		public void StockRoundTrips()
		{
			Dictionary<string, int> stock = new Dictionary<string, int> { { "Stone", 100 }, { "TrophyDeer", 0 }, { "Ruby", 7 } };
			Dictionary<string, int> read = TraderStock.Read(TraderStock.Write(stock));
			Assert.Equal(stock, read);
			Assert.Single(TraderStock.Read("Wood=5\nbad line\n=3\nResin=x\n"));
		}

		/// <summary>
		/// Checks that a Plains merchant coming to a city has twice the Plains food and only buys the easier biomes' goods,
		/// as a Plains village's merchant does
		/// </summary>
		[Fact]
		public void CityMerchantsStockTheCity()
		{
			List<TraderStock.Line> city = TraderStock.CityLinesFor(TraderStock.Plains, false);
			TraderStock.Line bread = city.Find((TraderStock.Line line) => line.Prefab == "Bread");
			Assert.Equal(2 * Find(TraderStock.Plains, "Bread").Stacks, bread.Stacks);
			Assert.Equal(2 * Find(TraderStock.Plains, "Barley").Count, city.Find((TraderStock.Line line) => line.Prefab == "Barley").Count);
			TraderStock.Line cloudberries = city.Find((TraderStock.Line line) => line.Prefab == "Cloudberry");
			Assert.False(cloudberries.BuyOnly);
			Assert.Equal(2, cloudberries.Stacks);
			foreach (string easier in new[] { "Raspberry", "Dandelion", "Honey", "DeerHide", "Copper", "Tin", "Onion", "OnionSeeds", "Silver", "OnionSoup" })
			{
				TraderStock.Line line = city.Find((TraderStock.Line found) => found.Prefab == easier);
				Assert.NotNull(line);
				Assert.True(line.BuyOnly);
				Assert.Equal(0, TraderStock.StartCount(line, 50));
			}
			Assert.Equal(1, Find(TraderStock.Plains, "Bread").Stacks);
		}

		/// <summary>
		/// Checks that a merchant from a biome easier than the Plains coming to a city trades what its own biome's
		/// merchants do, with none of the city's extra Plains food, only buying the city's foods and wood it doesn't trade
		/// </summary>
		[Fact]
		public void EasierCityMerchantsTradeTheirOwnBiome()
		{
			List<TraderStock.Line> city = TraderStock.CityLinesFor(TraderStock.Meadows, false);
			List<TraderStock.Line> village = TraderStock.LinesFor(TraderStock.Meadows, false);
			Assert.Equal(village.ConvertAll((TraderStock.Line line) => line.Prefab), city.GetRange(0, village.Count).ConvertAll((TraderStock.Line line) => line.Prefab));
			foreach (TraderStock.Line added in city.GetRange(village.Count, city.Count - village.Count))
			{
				Assert.Contains(added.Prefab, TraderStock.CityFoodBought.Concat(TraderStock.CityWoodBought));
				Assert.True(added.BuyOnly);
			}
			TraderStock.Line raspberries = city.Find((TraderStock.Line line) => line.Prefab == "Raspberry");
			Assert.False(raspberries.BuyOnly);
			Assert.Equal(0, TraderStock.StartCount(city.Find((TraderStock.Line line) => line.Prefab == "Bread"), 10));
			Assert.False(TraderStock.CityLinesFor(TraderStock.Mountains, false).Find((TraderStock.Line line) => line.Prefab == "Silver").BuyOnly);
			Assert.False(TraderStock.CityLinesFor(TraderStock.Mountains, false).Find((TraderStock.Line line) => line.Prefab == "OnionSoup").BuyOnly);
		}

		/// <summary>
		/// Checks that a merchant of every biome coming to a city buys each of the city's foods, in the set and at the
		/// price of the merchant that sells it
		/// </summary>
		[Fact]
		public void EveryCityMerchantBuysTheCitysFood()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				List<TraderStock.Line> city = TraderStock.CityLinesFor(biome, false);
				foreach (string food in TraderStock.CityFoodBought)
				{
					Assert.Single(city.FindAll((TraderStock.Line line) => line.Prefab == food));
				}
			}
			TraderStock.Line barley = TraderStock.CityLinesFor(TraderStock.Meadows, false).Find((TraderStock.Line line) => line.Prefab == "Barley");
			Assert.Equal(Find(TraderStock.Plains, "Barley").Count, barley.Count);
			Assert.Equal(Find(TraderStock.Plains, "Barley").Price, barley.Price);
			Assert.Equal(30f, TraderStock.CityLinesFor(TraderStock.Plains, false).Find((TraderStock.Line line) => line.Prefab == "LoxPie").Price);
		}

		/// <summary>
		/// Checks that a merchant of every biome coming to a city trades fine wood, core wood and plain wood once each, a
		/// stack at a time at the envoy's price, and that a Meadows merchant only buys the first two, and only at a city
		/// </summary>
		[Fact]
		public void EveryCityMerchantBuysTheCitysWood()
		{
			foreach (string wood in TraderStock.CityWoodBought.Concat(new[] { "Wood" }))
			{
				int price = System.Array.Find(CityEnvoyTrade.Bought, (CityEnvoyTrade.Ware ware) => ware.Prefab == wood).Price;
				for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
				{
					TraderStock.Line line = Assert.Single(TraderStock.CityLinesFor(biome, false).FindAll((TraderStock.Line found) => found.Prefab == wood));
					Assert.Equal((float)price, line.Price);
					Assert.Equal(50, TraderStock.SetSize(line, 50, false, false));
				}
			}
			foreach (string wood in TraderStock.CityWoodBought)
			{
				Assert.True(TraderStock.CityLinesFor(TraderStock.Meadows, false).Find((TraderStock.Line line) => line.Prefab == wood).BuyOnly);
				Assert.Null(TraderStock.LinesFor(TraderStock.Meadows, false).Find((TraderStock.Line line) => line.Prefab == wood));
			}
		}

		/// <summary>
		/// Checks that the city's food covers the meals it makes and what they're made from, but not the deer meat it
		/// stockpiles or the Dvergr foods, and has a line for each
		/// </summary>
		[Fact]
		public void CityFoodCoversTheMeals()
		{
			foreach (string meal in CityFood.DeerDiet.Where((string food) => food != CityFood.CookedDeerMeat).Concat(CityFood.NPCMeals(CityFood.Diet.Deer)).Concat(new[] { "Barley", "Onion" }))
			{
				Assert.Contains(meal, TraderStock.CityFoodBought);
			}
			Assert.DoesNotContain(CityFood.CookedDeerMeat, TraderStock.CityFoodBought);
			foreach (string dvergr in CityFood.DvergrFoods)
			{
				Assert.DoesNotContain(dvergr, TraderStock.CityFoodBought);
			}
			foreach (string food in TraderStock.CityFoodBought)
			{
				Assert.NotNull(TraderStock.CityFoodLine(food));
			}
			Assert.Null(TraderStock.CityFoodLine("Wood"));
		}
	}
}
