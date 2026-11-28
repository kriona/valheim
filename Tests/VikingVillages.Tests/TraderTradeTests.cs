using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a player's stacks a sale to a wandering merchant takes from
	/// </summary>
	public class TraderTradeTests
	{
		/// <summary>
		/// Makes a stack of an item
		/// </summary>
		/// <param name="stack">How many</param>
		/// <param name="durability">How worn it is - lower is more worn</param>
		/// <param name="equipped">Whether it's equipped</param>
		/// <param name="quality">Its quality</param>
		/// <returns>The stack</returns>
		private static TraderTrade.Held Stack(int stack, float durability = 100f, bool equipped = false, int quality = 1)
		{
			return(new TraderTrade.Held { Stack = stack, Durability = durability, Equipped = equipped, Quality = quality });
		}

		/// <summary>
		/// Checks that a sale takes from several stacks in the order the inventory holds them
		/// </summary>
		[Fact]
		public void TakesAcrossStacks()
		{
			List<TraderTrade.Held> held = new List<TraderTrade.Held> { Stack(30), Stack(30), Stack(10) };
			List<KeyValuePair<int, int>> plan = TraderTrade.SellPlan(held, 50);
			Assert.Equal(new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(0, 30), new KeyValuePair<int, int>(1, 20) }, plan);
		}

		/// <summary>
		/// Checks that a sale takes none when there aren't enough
		/// </summary>
		[Fact]
		public void TakesNoneWithoutEnough()
		{
			Assert.Empty(TraderTrade.SellPlan(new List<TraderTrade.Held> { Stack(20), Stack(20) }, 50));
		}

		/// <summary>
		/// Checks that a sale leaves out what's equipped and what's been upgraded
		/// </summary>
		[Fact]
		public void LeavesOutEquippedAndUpgraded()
		{
			List<TraderTrade.Held> held = new List<TraderTrade.Held> { Stack(1, 100f, true), Stack(1, 100f, false, 2), Stack(1) };
			Assert.Equal(new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(2, 1) }, TraderTrade.SellPlan(held, 1));
			Assert.Empty(TraderTrade.SellPlan(held, 2));
		}

		/// <summary>
		/// Checks that the most worn is sold first
		/// </summary>
		[Fact]
		public void SellsTheMostWornFirst()
		{
			List<TraderTrade.Held> held = new List<TraderTrade.Held> { Stack(1, 80f), Stack(1, 20f), Stack(1, 50f) };
			Assert.Equal(new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(1, 1), new KeyValuePair<int, int>(2, 1) }, TraderTrade.SellPlan(held, 2));
		}
	}
}
