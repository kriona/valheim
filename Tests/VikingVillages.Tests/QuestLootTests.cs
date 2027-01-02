using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that no boss's trophy is among what quests bring home
	/// </summary>
	public class QuestTrophyTests
	{
		[Fact]
		public void EveryBossTrophyIsLeftBehind()
		{
			Assert.Contains("TrophyEikthyr", QuestLoot.BossTrophies);
			Assert.Equal(7, QuestLoot.BossTrophies.Length);
			Assert.Null(ResourceBookTrophySource());
		}

		/// <summary>
		/// Finds a quest that brings back a boss's trophy in the quests' list of what they bring back
		/// </summary>
		/// <returns>The trophy, or null when no quest brings one back</returns>
		private static string ResourceBookTrophySource()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			foreach (string trophy in QuestLoot.BossTrophies)
			{
				if (book.SourcesOf(trophy).Count > 0)
				{
					return(trophy);
				}
			}
			return(null);
		}
	}

	/// <summary>
	/// Tests what each quest brings back - what it kills, opens and picks, what trading with Haldor gets, and the skill
	/// what's found goes by
	/// </summary>
	public class QuestLootTests
	{
		[Fact]
		public void SellingTreasureBringsItsWorthInCoins()
		{
			List<KeyValuePair<string, int>> loot = QuestLoot.Trade(QuestKind.SellTreasure, 5, 120, 620, out bool spends);
			Assert.True(spends);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.Coins, 125) }, loot);
		}

		[Fact]
		public void SellingNothingSpendsNothing()
		{
			Assert.Empty(QuestLoot.Trade(QuestKind.SellTreasure, 50, 0, 620, out bool spends));
			Assert.False(spends);
		}

		[Fact]
		public void ACircletIsBoughtWithCoinsAndTreasureAndTheRestComesBack()
		{
			List<KeyValuePair<string, int>> loot = QuestLoot.Trade(QuestKind.BuyCirclet, 500, 200, 620, out bool spends);
			Assert.True(spends);
			Assert.Contains(new KeyValuePair<string, int>(ResourceBook.Circlet, 1), loot);
			Assert.Contains(new KeyValuePair<string, int>(ResourceBook.Coins, 80), loot);
		}

		[Fact]
		public void ACircletTooDearIsNotBought()
		{
			Assert.Empty(QuestLoot.Trade(QuestKind.BuyCirclet, 500, 100, 620, out bool spends));
			Assert.False(spends);
		}

		[Fact]
		public void ACircletPaidExactlyLeavesNoCoins()
		{
			List<KeyValuePair<string, int>> loot = QuestLoot.Trade(QuestKind.BuyCirclet, 620, 0, 620, out bool _);
			Assert.Single(loot);
		}

		[Theory]
		[InlineData((int)QuestKind.BuyBelt, ResourceBook.Belt, 950)]
		[InlineData((int)QuestKind.BuyWiderPockets, ResourceBook.WiderPockets, 1000)]
		[InlineData((int)QuestKind.BuyDeeperPockets, ResourceBook.DeeperPockets, 2000)]
		public void EachPurchaseBringsHomeWhatItBuys(int kind, string bought, int price)
		{
			List<KeyValuePair<string, int>> loot = QuestLoot.Trade((QuestKind)kind, price, 50, price, out bool spends);
			Assert.True(spends);
			Assert.Contains(new KeyValuePair<string, int>(bought, 1), loot);
			Assert.Contains(new KeyValuePair<string, int>(ResourceBook.Coins, 50), loot);
			Assert.Empty(QuestLoot.Trade((QuestKind)kind, price - 1, 0, price, out bool tooDear));
			Assert.False(tooDear);
		}

		[Fact]
		public void PocketsAreBoughtButNotCarriedHome()
		{
			Assert.Equal(ResourceBook.Belt, ResourceBook.BoughtItem(QuestKind.BuyBelt));
			Assert.Equal(ResourceBook.Circlet, ResourceBook.BoughtItem(QuestKind.BuyCirclet));
			Assert.Null(ResourceBook.BoughtItem(QuestKind.BuyWiderPockets));
			Assert.Null(ResourceBook.BoughtItem(QuestKind.BuyDeeperPockets));
			Assert.Null(ResourceBook.Bought(QuestKind.SellTreasure));
			Assert.True(ResourceBook.IsTrade(QuestKind.SellTreasure));
			Assert.False(ResourceBook.IsPurchase(QuestKind.SellTreasure));
			Assert.False(ResourceBook.IsTrade(QuestKind.Hunt));
		}

		[Fact]
		public void EachPurchaseStartsInItsOwnBiome()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Equal(ResourceBook.BlackForest, book.RuleOf(QuestKind.BuyCirclet).MinBiome);
			Assert.Equal(ResourceBook.BlackForest, book.SourcesOf(ResourceBook.Circlet)[0].MinBiome);
			Assert.Equal(ResourceBook.BlackForest, book.RuleOf(QuestKind.BuyBelt).MinBiome);
			Assert.Equal(ResourceBook.Mountain, book.RuleOf(QuestKind.BuyWiderPockets).MinBiome);
			Assert.Equal(ResourceBook.Mistlands, book.RuleOf(QuestKind.BuyDeeperPockets).MinBiome);
			foreach (QuestKind kind in ResourceBook.Purchases)
			{
				Assert.Equal(2, book.RuleOf(kind).VikingsFor(ResourceBook.DeepNorth));
				if (kind == QuestKind.BuyFireworks || CitySpice.IsTrip(kind))
				{
					continue;
				}
				Assert.Equal("vendor_blackforest", QuestTargets.LocationOf(kind));
				Assert.Equal(ResourceBook.BlackForest, QuestTargets.BiomeOf(kind, "", ResourceBook.DeepNorth));
				// Haldor's camp is as dangerous as the road there, not the village's biome
				Assert.Equal(ResourceBook.BlackForest, QuestGame.QuestBiomeOf(kind, "", ResourceBook.DeepNorth, ResourceBook.BlackForest, book.RuleOf(kind).MinBiome));
			}
			// Fireworks come from Hildir, whose camps are in the Meadows
			Assert.Equal("hildir_camp", QuestTargets.LocationOf(QuestKind.BuyFireworks));
			Assert.Equal(ResourceBook.Meadows, QuestTargets.BiomeOf(QuestKind.BuyFireworks, "", ResourceBook.Plains));
			Assert.Equal(ResourceBook.Meadows, QuestGame.QuestBiomeOf(QuestKind.BuyFireworks, "", ResourceBook.Plains, ResourceBook.Meadows, book.RuleOf(QuestKind.BuyFireworks).MinBiome));
			// Spice comes from the Bog Witch, whose camp is in the Swamp, for a Plains city
			Assert.Equal(ResourceBook.Plains, book.RuleOf(QuestKind.BuySpice).MinBiome);
			Assert.Equal("bogwitch_camp", QuestTargets.LocationOf(QuestKind.BuySpice));
			Assert.Equal(ResourceBook.Swamp, QuestTargets.BiomeOf(QuestKind.BuySpice, "", ResourceBook.Plains));
			Assert.Equal(ResourceBook.Swamp, QuestGame.QuestBiomeOf(QuestKind.BuySpice, "", ResourceBook.Plains, ResourceBook.Swamp, book.RuleOf(QuestKind.BuySpice).MinBiome));
			// A harbor's comes from her too
			Assert.Equal(ResourceBook.Mistlands, book.RuleOf(QuestKind.BuyMistlandsSpice).MinBiome);
			Assert.Equal("bogwitch_camp", QuestTargets.LocationOf(QuestKind.BuyMistlandsSpice));
			Assert.Equal(ResourceBook.Swamp, QuestTargets.BiomeOf(QuestKind.BuyMistlandsSpice, "", ResourceBook.Mistlands));
			// And an Ashlands city's
			Assert.Equal(ResourceBook.AshLands, book.RuleOf(QuestKind.BuyAshlandsSpice).MinBiome);
			Assert.Equal("bogwitch_camp", QuestTargets.LocationOf(QuestKind.BuyAshlandsSpice));
			Assert.Equal(ResourceBook.Swamp, QuestTargets.BiomeOf(QuestKind.BuyAshlandsSpice, "", ResourceBook.AshLands));
			// And a Deep North city's
			Assert.Equal(ResourceBook.DeepNorth, book.RuleOf(QuestKind.BuyDeepNorthSpice).MinBiome);
			Assert.Equal("bogwitch_camp", QuestTargets.LocationOf(QuestKind.BuyDeepNorthSpice));
			Assert.Equal(ResourceBook.Swamp, QuestTargets.BiomeOf(QuestKind.BuyDeepNorthSpice, "", ResourceBook.DeepNorth));
		}

		[Theory]
		[InlineData(2f, 2, 1, 2)]
		[InlineData(2f, 2, 3, 6)]
		[InlineData(0.5f, 1, 1, 1)]
		[InlineData(0.5f, 1, 4, 2)]
		[InlineData(0f, 1, 5, 1)]
		public void MoreVikingsKillAndOpenMore(float each, int least, int vikings, int expected)
		{
			Assert.Equal(expected, new QuestLoot.LootSource("X", each, least, true).CountFor(vikings));
		}

		[Fact]
		public void RaidsHaveChestsAndEnemies()
		{
			Assert.Contains(QuestLoot.Sources(QuestKind.RaidBurialChambers), (QuestLoot.LootSource source) => !source.Kill);
			Assert.Contains(QuestLoot.Sources(QuestKind.RaidBurialChambers), (QuestLoot.LootSource source) => source.Kill);
			Assert.Contains(QuestLoot.Sources(QuestKind.RaidCrypts), (QuestLoot.LootSource source) => source.Prefab == "TreasureChest_sunkencrypt");
			Assert.Single(QuestLoot.Sources(QuestKind.KillEikthyr));
			Assert.Empty(QuestLoot.Sources(QuestKind.MineCopper));
		}

		/// <summary>
		/// Checks that burial chamber and sunken crypt raids pick the yellow mushrooms growing there, rather than killing
		/// them
		/// </summary>
		[Fact]
		public void RaidsPickYellowMushrooms()
		{
			Assert.Contains(QuestLoot.Sources(QuestKind.RaidBurialChambers), (QuestLoot.LootSource source) => source.Prefab == "Pickable_Mushroom_yellow" && !source.Kill);
			Assert.Contains(QuestLoot.Sources(QuestKind.RaidCrypts), (QuestLoot.LootSource source) => source.Prefab == "Pickable_Mushroom_yellow" && !source.Kill);
		}

		/// <summary>
		/// Checks that each viking on a burial chamber raid picks 10 yellow mushrooms, or all 20 alone, and on a sunken
		/// crypt raid 2, however many go, for its Farming skill
		/// </summary>
		/// <param name="vikings">How many went</param>
		/// <param name="inChambers">How many each picks in burial chambers</param>
		[Theory]
		[InlineData(1, 20)]
		[InlineData(2, 10)]
		[InlineData(3, 10)]
		public void EachRaiderPicksTheirMushrooms(int vikings, int inChambers)
		{
			for (int i = 0; i < vikings; i++)
			{
				Assert.Equal(inChambers, QuestLoot.PlantsPicked(QuestKind.RaidBurialChambers, vikings, i));
				Assert.Equal(2, QuestLoot.PlantsPicked(QuestKind.RaidCrypts, vikings, i));
			}
		}

		/// <summary>
		/// Checks that a raid on a fuling village picks its wild barley once, however many go - the first viking picking
		/// it, for its Farming skill
		/// </summary>
		/// <param name="vikings">How many went</param>
		[Theory]
		[InlineData(1)]
		[InlineData(3)]
		[InlineData(5)]
		public void FulingRaidPicksBarleyOnce(int vikings)
		{
			int picked = 0;
			for (int i = 0; i < vikings; i++)
			{
				picked += QuestLoot.PlantsPicked(QuestKind.HuntGoblins, vikings, i);
			}
			Assert.Equal(1, picked);
			Assert.Equal(1, QuestLoot.PlantsPicked(QuestKind.HuntGoblins, vikings, 0));
		}

		/// <summary>
		/// Checks that a troll hunt's 3 vikings pick the troll cave's 12 yellow mushrooms between them
		/// </summary>
		[Fact]
		public void TrollHuntPicksYellowMushrooms()
		{
			for (int i = 0; i < 3; i++)
			{
				Assert.Equal(4, QuestLoot.PlantsPicked(QuestKind.HuntTrolls, 3, i));
			}
		}

		/// <summary>
		/// Checks that a quest with no plants to pick besides foraging, or a viking who isn't on the quest, picks none
		/// </summary>
		[Fact]
		public void PicksNoneWithoutPlantsOrAPlace()
		{
			Assert.Equal(0, QuestLoot.PlantsPicked(QuestKind.HuntGhosts, 3, 0));
			Assert.Equal(0, QuestLoot.PlantsPicked(QuestKind.Forage, 2, 0));
			Assert.Equal(0, QuestLoot.PlantsPicked(QuestKind.RaidBurialChambers, 2, -1));
			Assert.Equal(0, QuestLoot.PlantsPicked(QuestKind.RaidBurialChambers, 0, 0));
		}

		/// <summary>
		/// Counts how many of a prey a hunter takes in its time, the way a hunt does
		/// </summary>
		/// <param name="prey">The prey's prefab name</param>
		/// <param name="most">The most prey's time the hunter spends</param>
		/// <returns>How many it takes</returns>
		private static int TakenInTime(string prey, int most)
		{
			float spent = 0f;
			int taken = 0;
			while (spent < most - 0.01f && QuestLoot.HasTimeFor(spent, QuestLoot.EffortOf(prey), most, taken))
			{
				spent += QuestLoot.EffortOf(prey);
				taken++;
			}
			return(taken);
		}

		[Theory]
		[InlineData("Boar", 8, 12)]
		[InlineData("Deer", 3, 4)]
		[InlineData("Crow", 8, 8)]
		[InlineData("Wolf", 8, 8)]
		[InlineData("Lox", 8, 3)]
		[InlineData("Lox", 3, 1)]
		[InlineData("Moose", 8, 4)]
		[InlineData("Seal", 3, 1)]
		public void SomePreyAreTakenMoreOrLessOften(string prey, int most, int expected)
		{
			Assert.Equal(expected, TakenInTime(prey, most));
		}

		/// <summary>
		/// Checks whether an item is meat, for the tests' made-up drops
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it ends in "Meat"</returns>
		private static bool IsMeat(string item)
		{
			return(item.EndsWith("Meat"));
		}

		/// <summary>
		/// Checks that an Ashlands city's hunt takes each prey as often as it takes to fill what the city is short of its
		/// meat, and goes by the food they drop when it's short of none of it
		/// </summary>
		/// <param name="tails">The asksvin tails the city is short of</param>
		/// <param name="volture">The volture meat it's short of</param>
		/// <param name="asksvins">How often asksvin are taken, or -1 to go by their food</param>
		/// <param name="voltures">How often voltures are taken</param>
		[Theory]
		[InlineData(59, 30, 23.6f, 30f)]
		[InlineData(100, 0, 40f, 0f)]
		[InlineData(0, 20, 0f, 20f)]
		[InlineData(0, 0, -1f, -1f)]
		public void AnAshlandsHuntTakesWhatTheCityIsShortOf(int tails, int volture, float asksvins, float voltures)
		{
			LootTable asksvin = new LootTable { Drops = new List<LootDrop> { new LootDrop { Item = CityFood.AsksvinTail, Min = 2, Max = 3 }, new LootDrop { Item = AshlandsSupplies.AsksvinHide, Min = 2, Max = 3 } } };
			LootTable bird = new LootTable { Drops = new List<LootDrop> { new LootDrop { Item = CityFood.VoltureMeat, Min = 1, Max = 1 } } };
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.AshlandsFeast };
			ledger.Kept[CityFood.AsksvinTail] = 480;
			ledger.Kept[CityFood.VoltureMeat] = 260;
			ledger.Stored[CityFood.AsksvinTail] = 470 - tails;
			ledger.OnTheWay[CityFood.AsksvinTail] = 10;
			ledger.Stored[CityFood.VoltureMeat] = 260 - volture;
			List<float> weights = QuestLoot.KillsToFill(new List<LootTable> { asksvin, bird }, CityNeeds.HuntedShort(ledger));
			if (asksvins < 0f)
			{
				Assert.Null(weights);
				return;
			}
			Assert.Equal(asksvins, weights[0], 3);
			Assert.Equal(voltures, weights[1], 3);
		}

		/// <summary>
		/// Checks that a Deep North city's hunt takes moose and seals as often as it takes to fill what the city is short of
		/// their meat and blubber
		/// </summary>
		/// <param name="meat">The moose meat the city is short of</param>
		/// <param name="blubber">The seal blubber it's short of</param>
		/// <param name="moose">How often moose are taken</param>
		/// <param name="seals">How often seals are taken</param>
		[Theory]
		[InlineData(100, 25, 20f, 10f)]
		[InlineData(0, 25, 0f, 10f)]
		[InlineData(50, 0, 10f, 0f)]
		public void ADeepNorthHuntTakesWhatTheCityIsShortOf(int meat, int blubber, float moose, float seals)
		{
			LootTable mooseTable = new LootTable { Drops = new List<LootDrop> { new LootDrop { Item = CityFood.MooseMeat, Min = 4, Max = 6 }, new LootDrop { Item = DeepNorthSupplies.MooseHide, Min = 2, Max = 3 } } };
			LootTable sealTable = new LootTable { Drops = new List<LootDrop> { new LootDrop { Item = CityFood.SealBlubber, Min = 2, Max = 3 } } };
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.DeepNorthFeast };
			ledger.Kept[CityFood.MooseMeat] = 480;
			ledger.Kept[CityFood.SealBlubber] = 240;
			ledger.Stored[CityFood.MooseMeat] = 480 - meat;
			ledger.Stored[CityFood.SealBlubber] = 240 - blubber;
			List<float> weights = QuestLoot.KillsToFill(new List<LootTable> { mooseTable, sealTable }, CityNeeds.HuntedShort(ledger));
			Assert.Equal(moose, weights[0], 3);
			Assert.Equal(seals, weights[1], 3);
		}

		[Fact]
		public void FoodIsWhatAKillDropsToEatOnAverage()
		{
			LootTable deer = new LootTable { Drops = new List<LootDrop> { new LootDrop { Item = "DeerMeat", Min = 2, Max = 2 }, new LootDrop { Item = "DeerHide", Min = 1, Max = 3 } } };
			LootTable neck = new LootTable { Drops = new List<LootDrop> { new LootDrop { Item = "NeckMeat", Min = 1, Max = 1, Chance = 0.7f } } };
			LootTable moose = new LootTable { Drops = new List<LootDrop> { new LootDrop { Item = "MooseMeat", Min = 4, Max = 6 } } };
			Assert.Equal(2f, QuestLoot.FoodOf(deer, IsMeat), 3);
			Assert.Equal(0.7f, QuestLoot.FoodOf(neck, IsMeat), 3);
			Assert.Equal(5f, QuestLoot.FoodOf(moose, IsMeat), 3);
			Assert.Equal(0f, QuestLoot.FoodOf(new LootTable(), IsMeat), 3);
		}

		[Theory]
		[InlineData(0.0, 0)]
		[InlineData(0.53, 0)]
		[InlineData(0.55, 1)]
		[InlineData(0.99, 2)]
		[InlineData(1.0, 2)]
		public void FoodHuntsTakeTheMeatierPreyMoreOften(double roll, int expected)
		{
			// Deer 2, boar 1, necks 0.7 - deer take 2 in 3.7 of the rolls
			Assert.Equal(expected, QuestLoot.PickWeighted(new List<float> { 2f, 1f, 0.7f }, 3, roll));
		}

		[Theory]
		[InlineData(0.0, 0)]
		[InlineData(0.5, 1)]
		[InlineData(0.99, 1)]
		public void PreyAreTakenEvenlyWithoutWeights(double roll, int expected)
		{
			Assert.Equal(expected, QuestLoot.PickWeighted(null, 2, roll));
			Assert.Equal(expected, QuestLoot.PickWeighted(new List<float> { 0f, 0f }, 2, roll));
		}

		/// <summary>
		/// Checks what a few biomes' birds give - feathers in the Meadows, the Black Forest, the Plains and the Ashlands
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="item">The item, or "" for food</param>
		/// <returns>True when the biome's birds give it</returns>
		private static bool BirdsGive(int biome, string item)
		{
			bool birds = (biome == ResourceBook.Meadows || biome == ResourceBook.BlackForest || biome == ResourceBook.Plains || biome == ResourceBook.AshLands);
			return(item == "Feathers" && birds);
		}

		[Fact]
		public void FeathersCanBeHuntedWhereverThereAreBirds()
		{
			Assert.Equal(new List<int> { ResourceBook.Meadows, ResourceBook.BlackForest, ResourceBook.Plains }, QuestLoot.TargetBiomes("Feathers", ResourceBook.Mistlands, BirdsGive));
			Assert.Equal(new List<int> { ResourceBook.Meadows }, QuestLoot.TargetBiomes("Feathers", ResourceBook.Meadows, BirdsGive));
		}

		/// <summary>
		/// Checks where branches lie for a few tests - the Meadows, the Black Forest and the Mistlands
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="item">The item, or "" for food</param>
		/// <returns>True when the biome's branches give it</returns>
		private static bool BranchesGive(int biome, string item)
		{
			bool branches = (biome == ResourceBook.Meadows || biome == ResourceBook.BlackForest || biome == ResourceBook.Mistlands);
			return(item == QuestLoot.BranchWood && branches);
		}

		/// <summary>
		/// Checks that foraging for wood stays in the village's own biome when branches lie there, and otherwise goes to
		/// any easier biome with them
		/// </summary>
		[Fact]
		public void ForagingForWoodPrefersTheVillagesOwnBranches()
		{
			Assert.Equal(new List<int> { ResourceBook.BlackForest }, QuestLoot.TargetBiomes(QuestLoot.BranchWood, ResourceBook.BlackForest, BranchesGive));
			Assert.Equal(new List<int> { ResourceBook.Mistlands }, QuestLoot.TargetBiomes(QuestLoot.BranchWood, ResourceBook.Mistlands, BranchesGive));
			Assert.Equal(ResourceBook.Mistlands, QuestLoot.TargetBiome(QuestLoot.BranchWood, ResourceBook.Mistlands, BranchesGive));
			Assert.Equal(new List<int> { ResourceBook.Meadows, ResourceBook.BlackForest }, QuestLoot.TargetBiomes(QuestLoot.BranchWood, ResourceBook.Plains, BranchesGive));
			Assert.Equal(new List<int> { ResourceBook.Meadows, ResourceBook.BlackForest, ResourceBook.Mistlands }, QuestLoot.TargetBiomes(QuestLoot.BranchWood, ResourceBook.AshLands, BranchesGive));
			Assert.Equal(ResourceBook.Meadows, QuestLoot.TargetBiome(QuestLoot.BranchWood, ResourceBook.Swamp, BranchesGive));
		}

		[Fact]
		public void HuntingForFoodHasOneBiome()
		{
			Assert.Equal(new List<int> { ResourceBook.Plains }, QuestLoot.TargetBiomes("", ResourceBook.AshLands, PreyGives));
			Assert.Equal(new List<int> { ResourceBook.Swamp }, QuestLoot.TargetBiomes("Nothing", ResourceBook.Swamp, PreyGives));
		}

		[Fact]
		public void ForagingPicksOnlyWhatItsFor()
		{
			Assert.Equal(new List<string> { "Thistle" }, QuestLoot.PlantsFor(ResourceBook.BlackForest, "Thistle"));
			Assert.Empty(QuestLoot.PlantsFor(ResourceBook.Meadows, "Thistle"));
			Assert.Equal(new List<string> { "TurnipSeeds" }, QuestLoot.PlantsFor(ResourceBook.Swamp, "TurnipSeeds"));
			Assert.Equal(new List<string> { "OnionSeeds" }, QuestLoot.PlantsFor(ResourceBook.Mountain, "OnionSeeds"));
		}

		/// <summary>
		/// Checks that foraging for food passes over the Swamp's and the Mountains' seeds, going to the Black Forest from
		/// either, while foraging for the seeds goes to their own biomes
		/// </summary>
		[Fact]
		public void ForagingForSeedsGoesToTheirBiomes()
		{
			Assert.False(QuestLoot.ForageGives(ResourceBook.Swamp, ""));
			Assert.False(QuestLoot.ForageGives(ResourceBook.Mountain, ""));
			Assert.True(QuestLoot.ForageGives(ResourceBook.Swamp, "TurnipSeeds"));
			Assert.Equal(ResourceBook.BlackForest, QuestLoot.TargetBiome("", ResourceBook.Swamp, QuestLoot.ForageGives));
			Assert.Equal(ResourceBook.BlackForest, QuestLoot.TargetBiome("", ResourceBook.Mountain, QuestLoot.ForageGives));
			Assert.Equal(ResourceBook.Swamp, QuestLoot.TargetBiome("TurnipSeeds", ResourceBook.Plains, QuestLoot.ForageGives));
			Assert.Equal(ResourceBook.Mountain, QuestLoot.TargetBiome("OnionSeeds", ResourceBook.Plains, QuestLoot.ForageGives));
			Assert.Equal(ResourceBook.BlackForest, QuestLoot.TargetBiome("Thistle", ResourceBook.Mountain, QuestLoot.ForageGives));
		}

		/// <summary>
		/// Checks the plants foraging for food picks in each biome - the Meadows' dandelions coming along with them rather
		/// than being picked in their place, and thistle picked among the Black Forest's blueberries
		/// </summary>
		[Fact]
		public void ForagingForFoodPicksItsBiomesPlants()
		{
			Assert.Equal(new List<string> { "Raspberry", "Mushroom" }, QuestLoot.PlantsFor(ResourceBook.Meadows, ""));
			Assert.Equal(new List<string> { "Blueberries", "Thistle" }, QuestLoot.PlantsFor(ResourceBook.BlackForest, ""));
			Assert.Equal(new List<string> { "Cloudberry" }, QuestLoot.PlantsFor(ResourceBook.Plains, ""));
			Assert.Empty(QuestLoot.PlantsFor(ResourceBook.BlackForest, "MushroomYellow"));
			Assert.Equal(new List<string> { "Dandelion" }, QuestLoot.PlantsFor(ResourceBook.Meadows, "Dandelion"));
		}

		/// <summary>
		/// Checks that the Mistlands' mushrooms are picked only by name, 36 in a full day's foraging at a player's 3 a
		/// plant, and that foraging for food still goes to the Plains
		/// </summary>
		/// <param name="mushroom">The mushroom's prefab name</param>
		[Theory]
		[InlineData(QuestLoot.JotunPuffs)]
		[InlineData(QuestLoot.Magecap)]
		public void MistlandsMushroomsArePickedOnlyByName(string mushroom)
		{
			List<string> plants = QuestLoot.PlantsFor(ResourceBook.Mistlands, mushroom);
			Assert.Equal(new List<string> { mushroom }, plants);
			Assert.Empty(QuestLoot.PlantsFor(ResourceBook.Mistlands, ""));
			Assert.False(QuestLoot.ForageGives(ResourceBook.Mistlands, ""));
			Assert.Empty(QuestLoot.PlantsFor(ResourceBook.Plains, mushroom));
			Dictionary<string, int> haul = QuestLoot.ForageHaul(plants, QuestLoot.AlongWith(ResourceBook.Mistlands, mushroom), QuestRules.ForagePicksMost, new System.Random(7));
			Assert.Equal(new Dictionary<string, int> { { mushroom, 36 } }, haul);
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf(mushroom), (ResourceSource source) => source.Kind == SourceKind.Quest && source.MinBiome == ResourceBook.Mistlands);
		}

		/// <summary>
		/// Checks that fiddleheads and smoke puffs are picked only by name, a full day's foraging bringing home as many as
		/// a player picks from 12 plants, and that an Ashlands village still forages for food in the Plains
		/// </summary>
		/// <param name="plant">The plant's prefab name</param>
		/// <param name="haul">How many a full day brings home</param>
		[Theory]
		[InlineData(CityFood.Fiddlehead, 36)]
		[InlineData(CityFood.SmokePuff, 12)]
		public void AshlandsPlantsArePickedOnlyByName(string plant, int haul)
		{
			List<string> plants = QuestLoot.PlantsFor(ResourceBook.AshLands, plant);
			Assert.Equal(new List<string> { plant }, plants);
			Assert.Empty(QuestLoot.PlantsFor(ResourceBook.AshLands, ""));
			Assert.Empty(QuestLoot.PlantsFor(ResourceBook.Mistlands, plant));
			Assert.Equal(ResourceBook.Plains, QuestLoot.BiomeFor(QuestKind.Forage, "", ResourceBook.AshLands));
			Assert.Equal(ResourceBook.AshLands, QuestLoot.BiomeFor(QuestKind.Forage, plant, ResourceBook.AshLands));
			Assert.Equal(new Dictionary<string, int> { { plant, haul } }, QuestLoot.ForageHaul(plants, QuestLoot.AlongWith(ResourceBook.AshLands, plant), QuestRules.ForagePicksMost, new System.Random(7)));
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf(plant), (ResourceSource source) => source.Kind == SourceKind.Quest && source.MinBiome == ResourceBook.AshLands);
		}

		/// <summary>
		/// Checks that lingonberries are picked only by name, a full day's foraging bringing home 1 or 2 from each of 12
		/// bushes, and that a Deep North village still forages for food in the Plains
		/// </summary>
		[Fact]
		public void LingonberriesArePickedOnlyByName()
		{
			List<string> plants = QuestLoot.PlantsFor(ResourceBook.DeepNorth, CityFood.Lingonberry);
			Assert.Equal(new List<string> { CityFood.Lingonberry }, plants);
			Assert.Empty(QuestLoot.PlantsFor(ResourceBook.DeepNorth, ""));
			Assert.Empty(QuestLoot.PlantsFor(ResourceBook.AshLands, CityFood.Lingonberry));
			Assert.Equal(ResourceBook.Plains, QuestLoot.BiomeFor(QuestKind.Forage, "", ResourceBook.DeepNorth));
			Assert.Equal(ResourceBook.DeepNorth, QuestLoot.BiomeFor(QuestKind.Forage, CityFood.Lingonberry, ResourceBook.DeepNorth));
			Dictionary<string, int> haul = QuestLoot.ForageHaul(plants, QuestLoot.AlongWith(ResourceBook.DeepNorth, CityFood.Lingonberry), QuestRules.ForagePicksMost, new System.Random(7));
			Assert.Equal(new[] { CityFood.Lingonberry }, haul.Keys);
			Assert.InRange(haul[CityFood.Lingonberry], 12, 24);
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf(CityFood.Lingonberry), (ResourceSource source) => source.Kind == SourceKind.Quest && source.MinBiome == ResourceBook.DeepNorth);
		}

		/// <summary>
		/// Checks that only foraging for food brings home what grows along with its plants
		/// </summary>
		[Fact]
		public void OnlyFoodForagingBringsWhatGrowsAlong()
		{
			Assert.Equal(1f, QuestLoot.AlongWith(ResourceBook.Meadows, "")["Dandelion"], 3);
			Assert.Equal(1f / QuestRules.ForagePicksMost, QuestLoot.AlongWith(ResourceBook.BlackForest, "")["CarrotSeeds"], 3);
			Assert.Empty(QuestLoot.AlongWith(ResourceBook.Meadows, "Raspberry"));
			Assert.Empty(QuestLoot.AlongWith(ResourceBook.Plains, ""));
		}

		/// <summary>
		/// Checks that each forager picks up the wood and stone a stone axe takes wherever foraging for food goes, and no
		/// forager none
		/// </summary>
		/// <param name="biome">A biome foraging for food goes to, by VikingGear's order</param>
		[Theory]
		[InlineData(ResourceBook.Meadows)]
		[InlineData(ResourceBook.BlackForest)]
		[InlineData(ResourceBook.Plains)]
		public void ForagersPickUpWhatAStoneAxeTakes(int biome)
		{
			Dictionary<string, int> one = QuestLoot.PickedUpBy(biome, 1);
			Assert.Equal(5, one["Wood"]);
			Assert.Equal(4, one["Stone"]);
			Dictionary<string, int> two = QuestLoot.PickedUpBy(biome, 2);
			Assert.Equal(10, two["Wood"]);
			Assert.Equal(8, two["Stone"]);
			Assert.Empty(QuestLoot.PickedUpBy(biome, 0));
			Assert.Null(QuestLoot.ForagerChest(biome));
		}

		/// <summary>
		/// Checks what each forager picks up in the Swamp - wood and thistle - and in the Mountains - stone, bone fragments
		/// and a treasure chest's loot
		/// </summary>
		[Fact]
		public void SwampAndMountainForagersPickUpTheirBiomesFinds()
		{
			Dictionary<string, int> swamp = QuestLoot.PickedUpBy(ResourceBook.Swamp, 1);
			Assert.Equal(new Dictionary<string, int> { { "Wood", 5 }, { "Thistle", 4 } }, swamp);
			Assert.Null(QuestLoot.ForagerChest(ResourceBook.Swamp));
			Dictionary<string, int> mountains = QuestLoot.PickedUpBy(ResourceBook.Mountain, 2);
			Assert.Equal(new Dictionary<string, int> { { "Stone", 8 }, { "BoneFragments", 8 } }, mountains);
			Assert.Equal("TreasureChest_mountains", QuestLoot.ForagerChest(ResourceBook.Mountain));
			Assert.Empty(QuestLoot.PickedUpBy(ResourceBook.Mistlands, 1));
		}

		/// <summary>
		/// Checks what one forager brings home from a full day's foraging for food in each biome, on average over many
		/// days - 9 of each of the two plants and 12 dandelions in the Meadows, 9 each of blueberries and thistle and a
		/// carrot seed in the Black Forest, and about 200 cloudberries in the Plains
		/// </summary>
		[Fact]
		public void FullDaysForagingBringsHomeItsBiomesShare()
		{
			Dictionary<string, double> meadows = AverageForage(ResourceBook.Meadows);
			Assert.Equal(9.0, meadows["Raspberry"], 0);
			Assert.Equal(9.0, meadows["Mushroom"], 0);
			Assert.Equal(12.0, meadows["Dandelion"], 3);
			Dictionary<string, double> forest = AverageForage(ResourceBook.BlackForest);
			Assert.Equal(9.0, forest["Blueberries"], 0);
			Assert.Equal(9.0, forest["Thistle"], 0);
			Assert.Equal(1.0, forest["CarrotSeeds"], 0);
			Assert.False(forest.ContainsKey("MushroomYellow"));
			Dictionary<string, double> plains = AverageForage(ResourceBook.Plains);
			Assert.InRange(plains["Cloudberry"], 195.0, 201.0);
		}

		/// <summary>
		/// Works out what one forager brings home from a full day's foraging for food in a biome, on average over many
		/// days
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>How many of each, by prefab name</returns>
		private static Dictionary<string, double> AverageForage(int biome)
		{
			const int days = 4000;
			System.Random rng = new System.Random(7);
			Dictionary<string, double> total = new Dictionary<string, double>();
			for (int day = 0; day < days; day++)
			{
				Dictionary<string, int> haul = QuestLoot.ForageHaul(QuestLoot.PlantsFor(biome, ""), QuestLoot.AlongWith(biome, ""), QuestRules.ForagePicksMost, rng);
				foreach (KeyValuePair<string, int> item in haul)
				{
					total[item.Key] = ((total.TryGetValue(item.Key, out double sum)) ? sum : 0.0) + item.Value;
				}
			}
			Dictionary<string, double> average = new Dictionary<string, double>();
			foreach (KeyValuePair<string, double> item in total)
			{
				average[item.Key] = item.Value / days;
			}
			return(average);
		}

		[Theory]
		[InlineData("Raspberry", ResourceBook.Plains, ResourceBook.Meadows)]
		[InlineData("Thistle", ResourceBook.Mountain, ResourceBook.BlackForest)]
		[InlineData("Cloudberry", ResourceBook.AshLands, ResourceBook.Plains)]
		[InlineData(QuestLoot.JotunPuffs, ResourceBook.Mistlands, ResourceBook.Mistlands)]
		[InlineData(QuestLoot.Magecap, ResourceBook.DeepNorth, ResourceBook.Mistlands)]
		[InlineData("", ResourceBook.Mistlands, ResourceBook.Plains)]
		[InlineData("", ResourceBook.Meadows, ResourceBook.Meadows)]
		[InlineData("", ResourceBook.Mountain, ResourceBook.BlackForest)]
		[InlineData("", ResourceBook.Plains, ResourceBook.Plains)]
		[InlineData("", ResourceBook.DeepNorth, ResourceBook.Plains)]
		public void ForagingGoesWhereWhatItsForGrows(string item, int village, int expected)
		{
			Assert.Equal(expected, QuestLoot.BiomeFor(QuestKind.Forage, item, village));
		}

		/// <summary>
		/// Checks what a few biomes' prey give - boar's leather scraps in the Meadows and wolves' pelts in the Mountains,
		/// and meat in the Meadows, the Mountains and the Plains
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="item">The item, or "" for food</param>
		/// <returns>True when the biome's prey give it</returns>
		private static bool PreyGives(int biome, string item)
		{
			if (item.Length == 0)
			{
				return(biome == ResourceBook.Meadows || biome == ResourceBook.Mountain || biome == ResourceBook.Plains);
			}
			return((item == "LeatherScraps" && biome == ResourceBook.Meadows) || (item == "WolfPelt" && biome == ResourceBook.Mountain));
		}

		[Fact]
		public void HuntingForAnItemGoesToTheEasiestBiomeWithIt()
		{
			Assert.Equal(ResourceBook.Meadows, QuestLoot.TargetBiome("LeatherScraps", ResourceBook.Plains, PreyGives));
			Assert.Equal(ResourceBook.Mountain, QuestLoot.TargetBiome("WolfPelt", ResourceBook.Plains, PreyGives));
			Assert.Equal(ResourceBook.Swamp, QuestLoot.TargetBiome("WolfPelt", ResourceBook.Swamp, PreyGives));
		}

		[Fact]
		public void HuntingForFoodGoesToTheHardestBiomeWithIt()
		{
			Assert.Equal(ResourceBook.Plains, QuestLoot.TargetBiome("", ResourceBook.AshLands, PreyGives));
			Assert.Equal(ResourceBook.Mountain, QuestLoot.TargetBiome("", ResourceBook.Mountain, PreyGives));
			Assert.Equal(ResourceBook.Meadows, QuestLoot.TargetBiome("", ResourceBook.Swamp, PreyGives));
		}

		[Fact]
		public void HuntingAndForagingGoBySkill()
		{
			Assert.Equal(Skills.SkillType.Bows, QuestLoot.FindSkill(QuestKind.Hunt, ""));
			Assert.Equal(Skills.SkillType.Farming, QuestLoot.FindSkill(QuestKind.Forage, ""));
			Assert.Equal(Skills.SkillType.Farming, QuestLoot.FindSkill(QuestKind.Forage, "Thistle"));
			Assert.Equal(Skills.SkillType.None, QuestLoot.FindSkill(QuestKind.Forage, QuestLoot.Flint));
			Assert.Equal(Skills.SkillType.None, QuestLoot.FindSkill(QuestKind.Forage, QuestLoot.BranchWood));
			Assert.Equal(Skills.SkillType.None, QuestLoot.FindSkill(QuestKind.RaidCrypts, "IronScrap"));
		}

		/// <summary>
		/// Checks that foraging for flint goes to the Meadows from any village, picking one from each piece lying there
		/// </summary>
		/// <param name="village">The village's biome, by VikingGear's order</param>
		[Theory]
		[InlineData(ResourceBook.Meadows)]
		[InlineData(ResourceBook.Swamp)]
		[InlineData(ResourceBook.DeepNorth)]
		public void ForagingForFlintGoesToTheMeadows(int village)
		{
			Assert.Equal(new List<int> { ResourceBook.Meadows }, QuestLoot.BiomesFor(QuestKind.Forage, QuestLoot.Flint, village));
			Assert.Equal(ResourceBook.Meadows, QuestLoot.BiomeFor(QuestKind.Forage, QuestLoot.Flint, village));
			Assert.Equal(new List<string> { QuestLoot.Flint }, QuestLoot.PlantsFor(ResourceBook.Meadows, QuestLoot.Flint));
			Assert.Equal(new[] { 1, 1 }, QuestLoot.FruitPerPick(QuestLoot.Flint));
		}

		/// <summary>
		/// Checks that a haul is cut down to what the village wants of an item, leaving the rest of it as it is
		/// </summary>
		[Fact]
		public void CapsTheHaulAtWhatTheVillageWants()
		{
			Dictionary<string, int> found = new Dictionary<string, int> { { "Cloudberry", 405 }, { "Wood", 10 } };
			Assert.Equal(345, QuestLoot.CapHaul(found, "Cloudberry", 60));
			Assert.Equal(60, found["Cloudberry"]);
			Assert.Equal(10, found["Wood"]);
			Assert.Equal(0, QuestLoot.CapHaul(found, "Cloudberry", 100));
			Assert.Equal(60, found["Cloudberry"]);
			Assert.Equal(0, QuestLoot.CapHaul(found, "Raspberry", 10));
			Assert.False(found.ContainsKey("Raspberry"));
		}
	}
}
