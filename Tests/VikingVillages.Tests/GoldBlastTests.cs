using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests blasting gold - how many ember charges a haul of petrified tissue takes, and how a village works its way to
	/// the quest through the charges, their embers and the Eternal Pyre the embers are picked at
	/// </summary>
	public class GoldBlastTests
	{
		/// <summary>
		/// What each hit area of a split gold vein drops on average, as the game's vein has it
		/// </summary>
		private const float PerArea = GoldBlasts.DefaultTissuePerArea;

		/// <summary>
		/// Makes a Deep North village with a workbench, a blast furnace, a kiln and, when asked, an Eternal Pyre, and
		/// nothing in its chests
		/// </summary>
		/// <param name="pyre">Whether it has an Eternal Pyre</param>
		/// <returns>What it has</returns>
		private static VillageHoldings MakeHoldings(bool pyre)
		{
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.DeepNorth };
			holdings.AddStation("piece_workbench", 1);
			holdings.AddStation(ResourceBook.BlastFurnace, 1);
			holdings.AddStation(ResourceBook.Kiln, 1);
			if (pyre)
			{
				holdings.AddStation(ResourceBook.EmberPyre, 1);
			}
			return(holdings);
		}

		/// <summary>
		/// Makes a book with what the vikings gather, the quests, and the ember charge's recipe as the game has it - 10
		/// charges at a level 1 workbench from 2 seal hides and an ember
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook MakeBook()
		{
			ResourceBook book = new ResourceBook();
			book.AddGathered();
			ResourceSource charge = new ResourceSource { Kind = SourceKind.Craft, Station = "piece_workbench", StationLevel = 1, Amount = 10 };
			charge.Ingredients.Add(new System.Collections.Generic.KeyValuePair<string, int>("SealHide", 2));
			charge.Ingredients.Add(new System.Collections.Generic.KeyValuePair<string, int>(ResourceBook.Embers, 1));
			book.Add(ResourceBook.EmberCharge, charge);
			book.AddQuests();
			return(book);
		}

		/// <summary>
		/// Checks that a whole vein's charges break all 102 of its hit areas, the first only splitting it
		/// </summary>
		[Fact]
		public void VeinTakesFourCharges()
		{
			Assert.Equal(GoldBlasts.ChargesPerVein, GoldBlasts.AreasPerCharge.Length);
			Assert.Equal(0, GoldBlasts.AreasPerCharge[0]);
			Assert.Equal(102, System.Linq.Enumerable.Sum(GoldBlasts.AreasPerCharge));
		}

		/// <summary>
		/// Checks how many charges a haul takes - none for nothing, the split and one blast for what three vikings carry,
		/// and a whole vein for more
		/// </summary>
		[Fact]
		public void HaulTakesTheFewestCharges()
		{
			Assert.Equal(0, GoldBlasts.ChargesFor(0, PerArea, 4, out int none));
			Assert.Equal(0, none);
			Assert.Equal(2, GoldBlasts.ChargesFor(52, PerArea, 4, out int areas));
			Assert.Equal(71, areas);
			Assert.Equal(52, GoldBlasts.TissueFrom(52, PerArea, areas));
			Assert.Equal(3, GoldBlasts.ChargesFor(70, PerArea, 4, out areas));
			Assert.Equal(92, areas);
			Assert.Equal(4, GoldBlasts.ChargesFor(85, PerArea, 4, out areas));
			Assert.Equal(85, GoldBlasts.TissueFrom(85, PerArea, areas));
		}

		/// <summary>
		/// Checks that a haul bigger than the charges taken along brings home only what they break, and that more charges
		/// go on to split a second vein
		/// </summary>
		[Fact]
		public void ChargesLimitTheHaul()
		{
			Assert.Equal(4, GoldBlasts.ChargesFor(100, PerArea, 4, out int areas));
			Assert.Equal(102, areas);
			Assert.Equal(85, GoldBlasts.TissueFrom(100, PerArea, areas));
			Assert.Equal(6, GoldBlasts.ChargesFor(100, PerArea, 8, out areas));
			Assert.Equal(173, areas);
			Assert.Equal(100, GoldBlasts.TissueFrom(100, PerArea, areas));
		}

		/// <summary>
		/// Checks that blasting gold brings petrified tissue home in the Deep North with no tool, taking a whole vein's
		/// ember charges along and a blast furnace and kiln at home
		/// </summary>
		[Fact]
		public void BlastingGoldTakesEmberCharges()
		{
			ResourceBook book = MakeBook();
			Assert.Contains(book.SourcesOf(ResourceBook.PetrifiedTissue), (ResourceSource source) => source.Kind == SourceKind.Quest && source.Quest == QuestKind.BlastGold && source.Tool == ToolKind.None && source.MinBiome == ResourceBook.DeepNorth);
			QuestRule rule = book.RuleOf(QuestKind.BlastGold);
			Assert.Equal(ResourceBook.EmberCharge, rule.Offering);
			Assert.Equal(GoldBlasts.ChargesPerVein, rule.OfferingCount);
			Assert.Contains(ResourceBook.BlastFurnace, rule.Stations);
		}

		/// <summary>
		/// Checks that embers are only gathered by a village with an Eternal Pyre
		/// </summary>
		/// <param name="pyre">Whether the village has one</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void EmbersTakeAPyre(bool pyre)
		{
			PlanStep step = ResourcePlanner.Next(MakeBook(), MakeHoldings(pyre), ResourceBook.Embers, 1);
			Assert.Equal((pyre ? StepKind.Gather : StepKind.Impossible), step.Kind);
		}

		/// <summary>
		/// Checks that a village going for petrified tissue picks embers first, then crafts the charges, then goes
		/// </summary>
		[Fact]
		public void GoingForGoldWorksThroughTheCharges()
		{
			VillageHoldings holdings = MakeHoldings(true);
			holdings.Put("SealHide", 2);
			PlanStep step = ResourcePlanner.Next(MakeBook(), holdings, ResourceBook.PetrifiedTissue, 10);
			Assert.Equal(StepKind.Gather, step.Kind);
			Assert.Equal(ResourceBook.Embers, step.Item);
			holdings.Put(ResourceBook.Embers, 1);
			step = ResourcePlanner.Next(MakeBook(), holdings, ResourceBook.PetrifiedTissue, 10);
			Assert.Equal(StepKind.Craft, step.Kind);
			Assert.Equal(ResourceBook.EmberCharge, step.Item);
			holdings.Put(ResourceBook.EmberCharge, 10);
			step = ResourcePlanner.Next(MakeBook(), holdings, ResourceBook.PetrifiedTissue, 10);
			Assert.Equal(StepKind.Quest, step.Kind);
			Assert.Equal(QuestKind.BlastGold, step.Quest);
		}
	}
}
