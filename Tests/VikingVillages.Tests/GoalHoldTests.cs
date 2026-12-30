using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a village's goal holds back of each item from a viking's arrows and upgrades, so what's gathered for
	/// the goal stays in the chests for it
	/// </summary>
	public class GoalHoldTests
	{
		/// <summary>
		/// Makes what a flint axe at quality 1 needs, by item, the way the game's recipe has it
		/// </summary>
		/// <returns>The needs</returns>
		private static Dictionary<string, int> FlintAxeNeeds()
		{
			return(VillageLife.NeedsByItem(new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>(VillageLife.StationNeed("piece_workbench", 1), 1),
				new KeyValuePair<string, int>("Wood", 4),
				new KeyValuePair<string, int>("Flint", 6)
			}));
		}

		/// <summary>
		/// Checks that an item listed more than once among a goal's needs is added up
		/// </summary>
		[Fact]
		public void NeedsAddUpEachItem()
		{
			Dictionary<string, int> needs = VillageLife.NeedsByItem(new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>("Flint", 6),
				new KeyValuePair<string, int>("Wood", 4),
				new KeyValuePair<string, int>("Flint", 2)
			});
			Assert.Equal(8, needs["Flint"]);
			Assert.Equal(4, needs["Wood"]);
			Assert.Equal(2, needs.Count);
		}

		/// <summary>
		/// Checks that flint arrows leave the flint a flint axe goal needs, and an upgrade of a flint axe a viking already
		/// has does too, being another quality than the goal's
		/// </summary>
		[Fact]
		public void ArrowsAndOtherUpgradesLeaveTheGoalsFlint()
		{
			Dictionary<string, int> needs = FlintAxeNeeds();
			Assert.Equal(6, VillageLife.GoalHoldFor("AxeFlint", 1, needs, "Flint", "ArrowFlint", 1));
			Assert.Equal(6, VillageLife.GoalHoldFor("AxeFlint", 1, needs, "Flint", "AxeFlint", 2));
			Assert.Equal(6, VillageLife.GoalHoldFor("AxeFlint", 1, needs, "Flint", "SpearFlint", 2));
		}

		/// <summary>
		/// Checks that crafting or upgrading the goal itself, at its quality, holds nothing back
		/// </summary>
		[Fact]
		public void TheGoalItselfHoldsNothingBack()
		{
			Assert.Equal(0, VillageLife.GoalHoldFor("AxeFlint", 1, FlintAxeNeeds(), "Flint", "AxeFlint", 1));
			Assert.Equal(0, VillageLife.GoalHoldFor("AxeFlint", 2, FlintAxeNeeds(), "Flint", "AxeFlint", 2));
		}

		/// <summary>
		/// Checks that a lining leaves the silver a sword's upgrade or another weapon's lining needs as the goal, and holds
		/// nothing back when it's the goal itself
		/// </summary>
		/// <param name="goal">The goal</param>
		/// <param name="quality">The goal's quality</param>
		/// <param name="held">The silver held back from lining an iron sword</param>
		[Theory]
		[InlineData("SwordSilver", 2, 5)]
		[InlineData("line:AxeIron", 1, 5)]
		[InlineData("line:SwordIron", 1, 0)]
		public void LiningsLeaveTheGoalsSilver(string goal, int quality, int held)
		{
			Assert.Equal(held, VillageLife.GoalHoldFor(goal, quality, new Dictionary<string, int> { { "Silver", 5 } }, "Silver", VillageLife.LiningGoalPrefix + "SwordIron", 1));
		}

		/// <summary>
		/// Checks that an item the goal doesn't need isn't held back
		/// </summary>
		[Fact]
		public void ItemsTheGoalDoesntNeedAreFree()
		{
			Assert.Equal(0, VillageLife.GoalHoldFor("AxeFlint", 1, FlintAxeNeeds(), "Feathers", "ArrowFlint", 1));
			Assert.Equal(0, VillageLife.GoalHoldFor("AxeFlint", 1, new Dictionary<string, int>(), "Flint", "ArrowFlint", 1));
		}

		/// <summary>
		/// Checks that what's set aside for missing pieces reads back from the text on a village's ZDO, and that text that
		/// can't be read gives nothing
		/// </summary>
		[Fact]
		public void SetAsideReadsBack()
		{
			Dictionary<string, int> aside = new Dictionary<string, int> { { "Flint", 10 }, { "Stone", 4 } };
			Assert.Equal("Flint:10;Stone:4", VillageLife.WriteAside(aside));
			Assert.Equal(aside, VillageLife.ReadAside("Flint:10;Stone:4"));
			Assert.Equal("", VillageLife.WriteAside(new Dictionary<string, int>()));
			Assert.Empty(VillageLife.ReadAside(""));
			Assert.Empty(VillageLife.ReadAside("Flint"));
		}

		/// <summary>
		/// Checks that what's set aside is taken out of what a village has, and never more of an item than it has
		/// </summary>
		[Fact]
		public void SetAsideIsTakenOutOfWhatTheVillageHas()
		{
			VillageHoldings holdings = new VillageHoldings();
			holdings.Put("Flint", 12);
			holdings.Put("Stone", 3);
			VillageLife.TakeAside(holdings, new Dictionary<string, int> { { "Flint", 10 }, { "Stone", 4 }, { "Iron", 2 } });
			Assert.Equal(2, holdings.Count("Flint"));
			Assert.Equal(0, holdings.Count("Stone"));
			Assert.Equal(0, holdings.Count("Iron"));
		}
	}
}
