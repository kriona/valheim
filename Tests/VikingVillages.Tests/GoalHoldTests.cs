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
		/// Checks that an item the goal doesn't need isn't held back
		/// </summary>
		[Fact]
		public void ItemsTheGoalDoesntNeedAreFree()
		{
			Assert.Equal(0, VillageLife.GoalHoldFor("AxeFlint", 1, FlintAxeNeeds(), "Feathers", "ArrowFlint", 1));
			Assert.Equal(0, VillageLife.GoalHoldFor("AxeFlint", 1, new Dictionary<string, int>(), "Flint", "ArrowFlint", 1));
		}
	}
}
