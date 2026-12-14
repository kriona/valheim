using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the orders a city's goal makes for its Smith (see CityOrders)
	/// </summary>
	public class CityOrdersTests
	{
		/// <summary>
		/// Checks that a new piece is crafted, a piece at a higher quality upgraded, and a lining goal lines the weapon
		/// </summary>
		[Fact]
		public void ReadsGearGoals()
		{
			Assert.Equal(CityOrders.Kind.Craft, CityOrders.OfGoal("SwordIron", 1, out string craft));
			Assert.Equal("SwordIron", craft);
			Assert.Equal(CityOrders.Kind.Upgrade, CityOrders.OfGoal("ArmorIronChest", 3, out string upgrade));
			Assert.Equal("ArmorIronChest", upgrade);
			Assert.Equal(CityOrders.Kind.Line, CityOrders.OfGoal(VillageLife.LiningGoalPrefix + "AxeIron", 1, out string line));
			Assert.Equal("AxeIron", line);
		}

		/// <summary>
		/// Checks that no goal, building back a piece and the butcher knife make no order
		/// </summary>
		[Fact]
		public void LeavesOtherGoalsOut()
		{
			Assert.Equal(CityOrders.Kind.None, CityOrders.OfGoal("", 1, out string _));
			Assert.Equal(CityOrders.Kind.None, CityOrders.OfGoal(VillageLife.BuildGoalPrefix + "piece_workbench", 1, out string _));
			Assert.Equal(CityOrders.Kind.None, CityOrders.OfGoal(VillageLife.ButcherKnifePrefab, 1, out string _));
			Assert.Equal(CityOrders.Kind.None, CityOrders.OfGoal(VillageLife.ToolGoalPrefix + VillageLife.ScythePrefab, 1, out string _));
			Assert.Equal(CityOrders.Kind.None, CityOrders.OfGoal(VillageLife.LiningGoalPrefix, 1, out string _));
		}

		/// <summary>
		/// Checks when an order has waited too long, and which hand a piece over
		/// </summary>
		[Fact]
		public void TimesOutAndHandsOver()
		{
			Assert.False(CityOrders.TimedOut(CityOrders.State.Asking, CityOrders.AskingMost));
			Assert.True(CityOrders.TimedOut(CityOrders.State.Asking, CityOrders.AskingMost + 1f));
			Assert.True(CityOrders.TimedOut(CityOrders.State.Working, CityOrders.WorkingMost + 1f));
			Assert.False(CityOrders.TimedOut(CityOrders.State.Delivering, 100000f));
			Assert.True(CityOrders.HandsOver(CityOrders.Kind.Upgrade));
			Assert.True(CityOrders.HandsOver(CityOrders.Kind.Line));
			Assert.False(CityOrders.HandsOver(CityOrders.Kind.Craft));
			Assert.False(CityOrders.HandsOver(CityOrders.Kind.Sidearm));
		}

		/// <summary>
		/// Checks that a missing weapon is crafted new and kept as the Viking's own, while the goal's new piece is
		/// crafted and taken up
		/// </summary>
		[Fact]
		public void CraftsMissingWeapons()
		{
			Assert.True(CityOrders.Crafts(CityOrders.Kind.Sidearm));
			Assert.True(CityOrders.Crafts(CityOrders.Kind.Craft));
			Assert.False(CityOrders.Crafts(CityOrders.Kind.Upgrade));
			Assert.False(CityOrders.Crafts(CityOrders.Kind.Line));
			Assert.True(CityOrders.KeptAsOwn(CityOrders.Kind.Sidearm));
			Assert.False(CityOrders.KeptAsOwn(CityOrders.Kind.Craft));
		}
	}
}
