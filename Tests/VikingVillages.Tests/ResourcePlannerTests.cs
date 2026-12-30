using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village works back from what it wants to the next thing it does - gathering, crafting, smelting or
	/// going on a quest - through a book of recipes and smelts like the game's
	/// </summary>
	public class ResourcePlannerTests
	{
		/// <summary>
		/// The tool tiers the test book's tools have and its rocks need - an antler pickaxe breaks copper, tin and muddy
		/// scrap, and silver takes an iron one
		/// </summary>
		private const int AntlerTier = 1;
		private const int IronTier = 3;

		/// <summary>
		/// Makes a book like the game's for the items the tests use - the quests' own table, with bronze crafted at the
		/// forge from copper and tin, the bars smelted at the smelter with coal, coal burnt from wood in the kiln, and
		/// pickaxes and a torch crafted from what quests and gathering bring
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook MakeBook()
		{
			ResourceBook book = new ResourceBook();
			book.AddGathered();
			Craft(book, "Bronze", "forge", 1, 1, ("Copper", 2), ("Tin", 1));
			Craft(book, "PickaxeAntler", "piece_workbench", 1, 1, ("Wood", 10), ("HardAntler", 1));
			Craft(book, "PickaxeIron", "forge", 2, 1, ("Wood", 3), ("Iron", 20));
			Craft(book, "Torch", null, 0, 1, ("Wood", 1), ("Resin", 1));
			Craft(book, "KnifeButcher", "forge", 1, 1, ("Wood", 2), ("Tin", 4));
			Smelt(book, "Copper", "CopperOre");
			Smelt(book, "Tin", "TinOre");
			Smelt(book, "Iron", "IronScrap");
			Smelt(book, "Silver", "SilverOre");
			book.Add("Coal", new ResourceSource { Kind = SourceKind.Smelt, Station = ResourceBook.Kiln, StationLevel = 1, From = "Wood" });
			book.AddQuests();
			book.AddTool("PickaxeIron", ToolKind.Pickaxe, IronTier);
			book.AddTool("PickaxeAntler", ToolKind.Pickaxe, AntlerTier);
			foreach (List<ResourceSource> sources in book.Sources.Values)
			{
				foreach (ResourceSource source in sources)
				{
					if (source.Tool == ToolKind.Pickaxe)
					{
						source.ToolTier = ((source.ToolTarget == "silvervein") ? IronTier : AntlerTier);
					}
				}
			}
			return(book);
		}

		/// <summary>
		/// Adds a recipe to a book
		/// </summary>
		/// <param name="book">The book</param>
		/// <param name="item">What it crafts</param>
		/// <param name="station">Its station, or null for none</param>
		/// <param name="level">The station's level</param>
		/// <param name="amount">How many a craft makes</param>
		/// <param name="ingredients">What it takes</param>
		private static void Craft(ResourceBook book, string item, string station, int level, int amount, params (string, int)[] ingredients)
		{
			ResourceSource source = new ResourceSource { Kind = SourceKind.Craft, Station = station, StationLevel = level, Amount = amount };
			foreach ((string name, int count) in ingredients)
			{
				source.Ingredients.Add(new KeyValuePair<string, int>(name, count));
			}
			book.Add(item, source);
		}

		/// <summary>
		/// Adds a smelt at the smelter, burning a coal for each bar, to a book
		/// </summary>
		/// <param name="book">The book</param>
		/// <param name="item">The bar</param>
		/// <param name="from">What it's smelted from</param>
		private static void Smelt(ResourceBook book, string item, string from)
		{
			book.Add(item, new ResourceSource { Kind = SourceKind.Smelt, Station = ResourceBook.Smelter, StationLevel = 1, From = from, Fuel = "Coal", FuelPer = 1 });
		}

		/// <summary>
		/// Makes a Black Forest village with a workbench, a forge, a smelter and a kiln, and nothing in its chests
		/// </summary>
		/// <returns>What it has</returns>
		private static VillageHoldings MakeHoldings()
		{
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.BlackForest };
			holdings.AddStation("piece_workbench", 1);
			holdings.AddStation("forge", 2);
			holdings.AddStation(ResourceBook.Smelter, 1);
			holdings.AddStation(ResourceBook.Kiln, 1);
			return(holdings);
		}

		[Fact]
		public void HavingEverythingIsReady()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("Bronze", 5);
			Assert.Equal(StepKind.Ready, ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 5).Kind);
		}

		[Fact]
		public void BronzeIsCraftedOnceTheBarsAreThere()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("Copper", 4);
			holdings.Put("Tin", 2);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 2);
			Assert.Equal(StepKind.Craft, step.Kind);
			Assert.Equal("Bronze", step.Item);
		}

		[Fact]
		public void OreInTheChestsIsSmeltedBeforeMoreIsMined()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("CopperOre", 1);
			holdings.Put("TinOre", 5);
			holdings.Put("Coal", 10);
			holdings.Put("PickaxeAntler", 1);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 2);
			Assert.Equal(StepKind.Smelt, step.Kind);
			Assert.Equal("Copper", step.Item);
			Assert.Equal(1, step.Amount);
		}

		[Fact]
		public void NoOreSendsVikingsMining()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("PickaxeAntler", 1);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 1);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.MineCopper, step.Quest);
			Assert.Equal("CopperOre", step.Item);
			Assert.Equal(2, step.Amount);
		}

		[Fact]
		public void TinIsMinedOnceThereIsCopper()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("PickaxeAntler", 1);
			holdings.Put("Copper", 2);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 1);
			Assert.Equal(QuestKind.MineTin, step.Quest);
		}

		[Fact]
		public void ALostButcherKnifeSendsVikingsMiningTin()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Mountain;
			holdings.Put("PickaxeAntler", 1);
			holdings.Put("Wood", 10);
			holdings.Put("Coal", 4);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "KnifeButcher", 1);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.MineTin, step.Quest);
			Assert.Equal("TinOre", step.Item);
			Assert.Equal(4, step.Amount);
		}

		[Fact]
		public void TheButcherKnifeIsCraftedOnceThereIsTin()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Mountain;
			holdings.Put("Tin", 4);
			holdings.Put("Wood", 10);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "KnifeButcher", 1);
			Assert.Equal(StepKind.Craft, step.Kind);
			Assert.Equal("KnifeButcher", step.Item);
		}

		/// <summary>
		/// Checks that a tool the village keeps several of is made again while it already has some
		/// </summary>
		[Fact]
		public void OneMoreOfAToolIsMadeWhileItHasSome()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Mountain;
			holdings.Put("KnifeButcher", 3);
			holdings.Put("Tin", 4);
			holdings.Put("Wood", 10);
			Assert.Equal(StepKind.Ready, ResourcePlanner.Next(MakeBook(), holdings, "KnifeButcher", 1).Kind);
			PlanStep step = ResourcePlanner.OneMore(MakeBook(), holdings, "KnifeButcher");
			Assert.Equal(StepKind.Craft, step.Kind);
			Assert.Equal("KnifeButcher", step.Item);
		}

		[Fact]
		public void AMeadowsVillageNeverGoesMining()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Meadows;
			holdings.Put("PickaxeAntler", 1);
			Assert.Equal(StepKind.Impossible, ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 1).Kind);
		}

		[Fact]
		public void MiningTakesASmelterAndAKiln()
		{
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.BlackForest };
			holdings.AddStation("forge", 1);
			holdings.AddStation(ResourceBook.Smelter, 1);
			holdings.Put("PickaxeAntler", 1);
			Assert.Equal(StepKind.Impossible, ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 1).Kind);
		}

		[Fact]
		public void NoPickaxeMeansCraftingOne()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("HardAntler", 1);
			holdings.Put("Wood", 20);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 1);
			Assert.Equal(StepKind.Craft, step.Kind);
			Assert.Equal("PickaxeAntler", step.Item);
		}

		[Fact]
		public void NoAntlerForAPickaxeMeansKillingEikthyr()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("Wood", 20);
			holdings.Put("TrophyDeer", 2);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 1);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.KillEikthyr, step.Quest);
		}

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		public void SummoningEikthyrTakesDeerTrophiesHuntedFirst(int trophies)
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("Wood", 20);
			holdings.Put("TrophyDeer", trophies);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Bronze", 1);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.Hunt, step.Quest);
			Assert.Equal("TrophyDeer", step.Item);
		}

		[Fact]
		public void OreWithoutCoalBurnsCoalFirst()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("CopperOre", 3);
			holdings.Put("Wood", 5);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Copper", 3);
			Assert.Equal(StepKind.Smelt, step.Kind);
			Assert.Equal("Coal", step.Item);
			Assert.Equal(3, step.Amount);
		}

		[Fact]
		public void CoalWithoutWoodGathersWood()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("CopperOre", 3);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Copper", 3);
			Assert.Equal(StepKind.Gather, step.Kind);
			Assert.Equal("Wood", step.Item);
		}

		/// <summary>
		/// Checks that flint is gathered while there's some around the village, and foraged for on a quest with none left,
		/// from a Meadows village too
		/// </summary>
		[Fact]
		public void FlintIsGoneForOnAQuestWithNoneNear()
		{
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.Meadows };
			Assert.Equal(StepKind.Gather, ResourcePlanner.Next(MakeBook(), holdings, "Flint", 2).Kind);
			holdings.NoneNear.Add("Flint");
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Flint", 2);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.Forage, step.Quest);
			Assert.Equal("Flint", step.Item);
			Assert.Equal(2, step.Amount);
		}

		/// <summary>
		/// Checks that with no stone around it a village mines some when it has a pickaxe, and without one waits to gather
		/// it rather than making a pickaxe for it
		/// </summary>
		[Fact]
		public void StoneIsMinedWithNoneNearOnlyWithAPickaxe()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("Wood", 20);
			holdings.Put("HardAntler", 1);
			holdings.NoneNear.Add("Stone");
			Assert.Equal(StepKind.Gather, ResourcePlanner.Next(MakeBook(), holdings, "Stone", 5).Kind);
			holdings.Put("PickaxeAntler", 1);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Stone", 5);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.MineStone, step.Quest);
		}

		[Fact]
		public void SilverComesDownToRaidingCryptsForAnIronPickaxe()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Mountain;
			holdings.Put("PickaxeAntler", 1);
			holdings.Put("Torch", 1);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Silver", 5);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.RaidCrypts, step.Quest);
			Assert.Equal("IronScrap", step.Item);
		}

		[Fact]
		public void SilverIsMinedOnceThereIsAnIronPickaxe()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Mountain;
			holdings.Put("PickaxeIron", 1);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Silver", 5);
			Assert.Equal(QuestKind.MineSilver, step.Quest);
		}

		[Fact]
		public void RaidingCryptsWithoutLightCraftsATorch()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Swamp;
			holdings.Put("PickaxeAntler", 1);
			holdings.Put("Wood", 2);
			holdings.Put("Resin", 2);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Iron", 5);
			Assert.Equal(StepKind.Craft, step.Kind);
			Assert.Equal("Torch", step.Item);
		}

		[Fact]
		public void ACircletLightsTheWay()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Swamp;
			holdings.Put("PickaxeAntler", 1);
			holdings.Put(ResourceBook.Circlet, 1);
			Assert.Equal(QuestKind.RaidCrypts, ResourcePlanner.Next(MakeBook(), holdings, "Iron", 5).Quest);
		}

		[Fact]
		public void AnIngredientThatCantBeGotStopsTheRest()
		{
			ResourceBook book = MakeBook();
			Craft(book, "Thing", null, 0, 1, ("Copper", 2), ("Unobtainium", 1));
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("PickaxeAntler", 1);
			PlanStep step = ResourcePlanner.Next(book, holdings, "Thing", 1);
			Assert.Equal(StepKind.Impossible, step.Kind);
			Assert.Equal("Unobtainium", step.Item);
		}

		[Fact]
		public void TwoNeedsDontCountTheSameItems()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("Copper", 3);
			holdings.Put("PickaxeAntler", 1);
			List<KeyValuePair<string, int>> needs = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Copper", 2), new KeyValuePair<string, int>("Copper", 2) };
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, needs);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal("CopperOre", step.Item);
			Assert.Equal(1, step.Amount);
		}

		[Fact]
		public void AStationTheVillageLacksCantBeGot()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Put("station:forge:1", 1);
			List<KeyValuePair<string, int>> needs = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("station:forge:3", 1) };
			Assert.Equal(StepKind.Impossible, ResourcePlanner.Next(MakeBook(), holdings, needs).Kind);
			needs[0] = new KeyValuePair<string, int>("station:forge:1", 1);
			Assert.Equal(StepKind.Ready, ResourcePlanner.Next(MakeBook(), holdings, needs).Kind);
		}

		[Fact]
		public void HoneyMeansFindingBeesUntilThereAreEnoughHives()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Hives = ResourceBook.HivesWanted - 1;
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "Honey", 3);
			Assert.Equal(QuestKind.FindBees, step.Quest);
			holdings.Hives = ResourceBook.HivesWanted;
			step = ResourcePlanner.Next(MakeBook(), holdings, "Honey", 3);
			Assert.Equal(StepKind.Gather, step.Kind);
		}

		[Fact]
		public void ACircletTakesItsPriceInCoinsAndTreasure()
		{
			ResourceBook book = MakeBook();
			book.RuleOf(QuestKind.BuyCirclet).Coins = 620;
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Mountain;
			holdings.Coins = 600;
			Assert.Equal(StepKind.Impossible, ResourcePlanner.Next(book, holdings, ResourceBook.Circlet, 1).Kind);
			holdings.Coins = 620;
			Assert.Equal(QuestKind.BuyCirclet, ResourcePlanner.Next(book, holdings, ResourceBook.Circlet, 1).Quest);
		}

		[Fact]
		public void ARecipeLoopIsGivenUp()
		{
			ResourceBook book = new ResourceBook();
			Craft(book, "A", null, 0, 1, ("B", 1));
			Craft(book, "B", null, 0, 1, ("A", 1));
			Assert.Equal(StepKind.Impossible, ResourcePlanner.Next(book, new VillageHoldings(), "A", 1).Kind);
		}

		[Fact]
		public void AWayThatFailsGivesBackWhatItSpokeFor()
		{
			ResourceBook book = new ResourceBook();
			book.AddGathered();
			Craft(book, "Thing", null, 0, 1, ("Stone", 2), ("Unobtainium", 1));
			Craft(book, "Thing", null, 0, 1, ("Stone", 2));
			Craft(book, "Pair", null, 0, 1, ("Stone", 2), ("Thing", 1));
			VillageHoldings holdings = new VillageHoldings();
			holdings.Put("Stone", 4);
			PlanStep step = ResourcePlanner.Next(book, holdings, "Pair", 1);
			Assert.Equal(StepKind.Craft, step.Kind);
			Assert.Equal("Thing", step.Item);
		}

		[Fact]
		public void GatheringComesAfterWhatVikingsSetOutToDo()
		{
			PlanStep gather = PlanStep.Of(StepKind.Gather, "Wood", 3, null);
			PlanStep craft = PlanStep.Of(StepKind.Craft, "Torch", 1, null);
			PlanStep ready = PlanStep.Of(StepKind.Ready, "Stone", 0, null);
			Assert.Same(craft, ResourcePlanner.Prefer(gather, craft));
			Assert.Same(craft, ResourcePlanner.Prefer(craft, gather));
			Assert.Same(gather, ResourcePlanner.Prefer(gather, ready));
			Assert.Null(ResourcePlanner.Prefer(null, ready));
		}

		[Fact]
		public void WoodForAPickaxeWaitsOnTheIronForIt()
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Swamp;
			holdings.Put("PickaxeAntler", 1);
			holdings.Put("Torch", 1);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, "PickaxeIron", 1);
			Assert.Equal(QuestKind.RaidCrypts, step.Quest);
		}

		[Theory]
		[InlineData(5, 2, 3)]
		[InlineData(4, 2, 2)]
		[InlineData(0, 1, 0)]
		[InlineData(3, 0, 3)]
		public void CraftsMakeEnough(int missing, int perCraft, int expected)
		{
			Assert.Equal(expected, ResourcePlanner.Crafts(missing, perCraft));
		}

		[Fact]
		public void ToolsAreKeptInOrderOfTier()
		{
			ResourceBook book = MakeBook();
			book.AddTool("PickaxeBronze", ToolKind.Pickaxe, 2);
			List<string> order = book.Tools.ConvertAll((ToolEntry tool) => tool.Prefab);
			Assert.Equal(new List<string> { "PickaxeAntler", "PickaxeBronze", "PickaxeIron" }, order);
		}

		[Fact]
		public void EveryQuestHasARule()
		{
			ResourceBook book = MakeBook();
			foreach (QuestKind kind in System.Enum.GetValues(typeof(QuestKind)))
			{
				if (kind != QuestKind.None)
				{
					Assert.NotNull(book.RuleOf(kind));
				}
			}
		}

		[Theory]
		[InlineData((int)QuestKind.Hunt, ResourceBook.Meadows, 1)]
		[InlineData((int)QuestKind.Hunt, ResourceBook.Mountain, 1)]
		[InlineData((int)QuestKind.Hunt, ResourceBook.Plains, 3)]
		[InlineData((int)QuestKind.Forage, ResourceBook.Plains, 2)]
		[InlineData((int)QuestKind.RaidCrypts, ResourceBook.Swamp, 3)]
		[InlineData((int)QuestKind.FindBees, ResourceBook.AshLands, 1)]
		[InlineData((int)QuestKind.RaidBurialChambers, ResourceBook.BlackForest, 2)]
		[InlineData((int)QuestKind.RaidBurialChambers, ResourceBook.Mountain, 2)]
		[InlineData((int)QuestKind.RaidBurialChambers, ResourceBook.Plains, 1)]
		public void QuestsTakeTheirOwnNumberFromThePlains(int kind, int biome, int expected)
		{
			Assert.Equal(expected, MakeBook().RuleOf((QuestKind)kind).VikingsFor(biome));
		}

		[Fact]
		public void OresAndScrapNeedAPickaxeAndTreesAnAxe()
		{
			ResourceBook book = MakeBook();
			foreach (string ore in new[] { "CopperOre", "TinOre", "SilverOre", "IronScrap" })
			{
				Assert.Contains(book.SourcesOf(ore), (ResourceSource source) => source.Tool == ToolKind.Pickaxe && source.ToolTarget != null);
			}
			foreach (string wood in new[] { "FineWood", "RoundLog", "ElderBark", "YggdrasilWood" })
			{
				Assert.Contains(book.SourcesOf(wood), (ResourceSource source) => source.Tool == ToolKind.Axe && source.ToolTarget != null);
			}
		}

		[Fact]
		public void WoodIsGatheredBeforeTreesAreGoneForFar()
		{
			List<ResourceSource> sources = MakeBook().SourcesOf("Wood");
			Assert.Equal(SourceKind.Gather, sources[0].Kind);
			Assert.Contains(sources, (ResourceSource source) => source.Quest == QuestKind.ChopTrees);
		}

		[Fact]
		public void YggdrasilWoodIsCutFromTheMistlandsOn()
		{
			ResourceBook book = MakeYggdrasilBook();
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Mistlands;
			holdings.Put("AxeBronze", 1);
			Assert.NotEqual(StepKind.Quest, ResourcePlanner.Next(book, holdings, "YggdrasilWood", 20).Kind);
			holdings.Put("AxeJotunBane", 1);
			PlanStep step = ResourcePlanner.Next(book, holdings, "YggdrasilWood", 20);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.ChopTrees, step.Quest);
			Assert.Equal("YggdrasilWood", step.Item);
			holdings.Biome = ResourceBook.Plains;
			Assert.Equal(StepKind.Impossible, ResourcePlanner.Next(book, holdings, "YggdrasilWood", 20).Kind);
		}

		[Fact]
		public void HoldingsCopyMatchesAndChangesApart()
		{
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.Plains, Hives = 2, Coins = 40 };
			holdings.Put("Wood", 30);
			holdings.AddStation("forge", 2);
			holdings.NoneNear.Add("Flint");
			VillageHoldings copy = holdings.Copy();
			Assert.Contains("Flint", copy.NoneNear);
			copy.NoneNear.Add("Stone");
			Assert.DoesNotContain("Stone", holdings.NoneNear);
			Assert.Equal(30, copy.Count("Wood"));
			Assert.True(copy.HasStation("forge", 2));
			Assert.Equal(ResourceBook.Plains, copy.Biome);
			Assert.Equal(2, copy.Hives);
			Assert.Equal(40, copy.Coins);
			copy.Put("Wood", 5);
			copy.AddStation("forge", 3);
			copy.Put("Stone", 1);
			Assert.Equal(30, holdings.Count("Wood"));
			Assert.False(holdings.HasStation("forge", 3));
			Assert.Equal(0, holdings.Count("Stone"));
		}

		/// <summary>
		/// Makes a book whose axes are Jotun Bane, which cuts Yggdrasil shoots, and the bronze axe, which doesn't
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook MakeYggdrasilBook()
		{
			ResourceBook book = MakeBook();
			book.AddTool("AxeBronze", ToolKind.Axe, 2);
			book.AddTool("AxeJotunBane", ToolKind.Axe, 4);
			foreach (ResourceSource source in book.SourcesOf("YggdrasilWood"))
			{
				source.ToolTier = 4;
			}
			return(book);
		}

		/// <summary>
		/// Checks that the village works toward the first missing piece with a step it takes at home, passing over one
		/// waiting on a quest ahead of it, those whose materials are at hand and those it can't get, and only with none
		/// works toward the first waiting on a quest
		/// </summary>
		[Fact]
		public void RebuildPutsQuestsBehindWorkAtHome()
		{
			Assert.Equal(1, VillageLife.RebuildPick(new List<StepKind> { StepKind.Quest, StepKind.Craft }));
			Assert.Equal(2, VillageLife.RebuildPick(new List<StepKind> { StepKind.Ready, StepKind.Quest, StepKind.Smelt }));
			Assert.Equal(1, VillageLife.RebuildPick(new List<StepKind> { StepKind.Impossible, StepKind.Gather, StepKind.Craft }));
			Assert.Equal(1, VillageLife.RebuildPick(new List<StepKind> { StepKind.Ready, StepKind.Quest, StepKind.Impossible, StepKind.Quest }));
			Assert.Equal(-1, VillageLife.RebuildPick(new List<StepKind> { StepKind.Ready, StepKind.Impossible }));
			Assert.Equal(-1, VillageLife.RebuildPick(new List<StepKind>()));
		}

		/// <summary>
		/// Makes what a village has for building back two lost windmills - plenty of stone, some iron, a forge and the
		/// nails given
		/// </summary>
		/// <param name="nails">How many iron nails it has</param>
		/// <returns>The holdings</returns>
		private static VillageHoldings WindmillHoldings(int nails)
		{
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.Plains };
			holdings.AddStation("forge", 2);
			holdings.Put("Stone", 100);
			holdings.Put("Iron", 10);
			holdings.Put("IronNails", nails);
			return(holdings);
		}

		/// <summary>
		/// Lists two lost windmills as missing pieces, each taking stone and iron nails besides its wood
		/// </summary>
		/// <returns>The pieces, each its prefab hash and what it takes</returns>
		private static List<KeyValuePair<int, List<KeyValuePair<string, int>>>> TwoWindmills()
		{
			List<KeyValuePair<string, int>> needs = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Stone", 20), new KeyValuePair<string, int>("IronNails", 30) };
			return(new List<KeyValuePair<int, List<KeyValuePair<string, int>>>> { new KeyValuePair<int, List<KeyValuePair<string, int>>>(1, needs), new KeyValuePair<int, List<KeyValuePair<string, int>>>(1, needs) });
		}

		/// <summary>
		/// Makes a book that also crafts iron nails from iron at the forge, 10 a craft
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook MakeNailBook()
		{
			ResourceBook book = MakeBook();
			Craft(book, "IronNails", "forge", 2, 10, ("Iron", 1));
			return(book);
		}

		/// <summary>
		/// Checks that with the nails for only one of two lost windmills, the first's are set aside for it and the
		/// village works toward the second's by crafting more
		/// </summary>
		[Fact]
		public void SecondLostWindmillPlannedWithWhatsLeft()
		{
			VillageHoldings holdings = WindmillHoldings(30);
			int index = VillageLife.PlanRebuild(MakeNailBook(), holdings, TwoWindmills(), out PlanStep step);
			Assert.Equal(1, index);
			Assert.Equal(StepKind.Craft, step.Kind);
			Assert.Equal("IronNails", step.Item);
			Assert.Equal(0, holdings.Count("IronNails"));
			Assert.Equal(80, holdings.Count("Stone"));
		}

		/// <summary>
		/// Checks that with the nails for both lost windmills there's nothing to work toward
		/// </summary>
		[Fact]
		public void BothLostWindmillsAtHandNeedNothing()
		{
			int index = VillageLife.PlanRebuild(MakeNailBook(), WindmillHoldings(60), TwoWindmills(), out PlanStep step);
			Assert.Equal(-1, index);
			Assert.Null(step);
		}

		/// <summary>
		/// Checks that what the lost windmills at hand take is given as set aside, added up over both, for one alone when
		/// the nails only do for one, and nothing when they do for neither
		/// </summary>
		/// <param name="nails">How many iron nails the village has</param>
		/// <param name="nailsAside">The nails set aside</param>
		/// <param name="stoneAside">The stone set aside</param>
		[Theory]
		[InlineData(60, 60, 40)]
		[InlineData(30, 30, 20)]
		[InlineData(0, 0, 0)]
		public void LostWindmillsAtHandAreSetAsideFor(int nails, int nailsAside, int stoneAside)
		{
			Dictionary<string, int> aside = new Dictionary<string, int>();
			VillageLife.PlanRebuild(MakeNailBook(), WindmillHoldings(nails), TwoWindmills(), out PlanStep _, aside);
			Assert.Equal(nailsAside, aside.TryGetValue("IronNails", out int nailsKept) ? nailsKept : 0);
			Assert.Equal(stoneAside, aside.TryGetValue("Stone", out int stoneKept) ? stoneKept : 0);
		}

		/// <summary>
		/// Checks that with no nails at all the first lost windmill is the one worked toward, and the second of the same
		/// kind isn't planned again
		/// </summary>
		[Fact]
		public void FirstLostWindmillWorkedTowardWithNoNails()
		{
			int index = VillageLife.PlanRebuild(MakeNailBook(), WindmillHoldings(0), TwoWindmills(), out PlanStep step);
			Assert.Equal(0, index);
			Assert.Equal(StepKind.Craft, step.Kind);
		}

		/// <summary>
		/// Works out what a Mistlands village with an axe for Yggdrasil shoots works toward to build back a lost wisp torch
		/// </summary>
		/// <param name="wisps">How many wisps it has</param>
		/// <param name="wood">How much Yggdrasil wood it has</param>
		/// <param name="step">Set to the step it works toward, or null</param>
		/// <returns>0 for the torch, or -1 for nothing to work toward</returns>
		private static int PlanWispTorch(int wisps, int wood, out PlanStep step)
		{
			VillageHoldings holdings = MakeHoldings();
			holdings.Biome = ResourceBook.Mistlands;
			holdings.Put("AxeJotunBane", 1);
			holdings.Put(VillageWisps.WispItem, wisps);
			holdings.Put(VillageWisps.WoodItem, wood);
			List<KeyValuePair<string, int>> needs = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(VillageWisps.WoodItem, 1), new KeyValuePair<string, int>(VillageWisps.WispItem, 1) };
			return(VillageLife.PlanRebuild(MakeYggdrasilBook(), holdings, new List<KeyValuePair<int, List<KeyValuePair<string, int>>>> { new KeyValuePair<int, List<KeyValuePair<string, int>>>(1, needs) }, out step));
		}

		/// <summary>
		/// Checks that a lost wisp torch with no wisp to build it back is passed over, with Yggdrasil wood or without, so
		/// the village never works toward what no quest brings home
		/// </summary>
		/// <param name="wood">How much Yggdrasil wood the village has</param>
		[Theory]
		[InlineData(0)]
		[InlineData(5)]
		public void LostWispTorchWithNoWispIsPassedOver(int wood)
		{
			Assert.Equal(-1, PlanWispTorch(0, wood, out PlanStep step));
			Assert.Null(step);
		}

		/// <summary>
		/// Checks that a lost wisp torch with a wisp stored but no Yggdrasil wood sends the village chopping for the wood
		/// </summary>
		[Fact]
		public void LostWispTorchWithAWispGoesForItsWood()
		{
			Assert.Equal(0, PlanWispTorch(1, 0, out PlanStep step));
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.ChopTrees, step.Quest);
			Assert.Equal(VillageWisps.WoodItem, step.Item);
		}

		/// <summary>
		/// Checks that a lost wisp torch with its wisp and wood at hand leaves nothing to work toward
		/// </summary>
		[Fact]
		public void LostWispTorchAtHandNeedsNothing()
		{
			Assert.Equal(-1, PlanWispTorch(1, 1, out PlanStep step));
			Assert.Null(step);
		}
	}
}
