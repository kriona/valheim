using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a city's orders are put in words for debugging (see CityOrderText)
	/// </summary>
	public class CityOrderTextTests
	{
		/// <summary>
		/// Names an item for the tests
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>Its name</returns>
		private static string ItemName(string prefab)
		{
			return((prefab == "OnionSoup") ? "Onion Soup" : prefab);
		}

		/// <summary>
		/// Makes an order
		/// </summary>
		/// <param name="kind">What it asks for</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="amount">How many</param>
		/// <returns>The order</returns>
		private static CityWorkOrders.Order Order(CityWorkOrders.Kind kind, string item, int amount)
		{
			return(new CityWorkOrders.Order { Kind = kind, Item = item, Amount = amount });
		}

		/// <summary>
		/// Checks how each kind of order reads
		/// </summary>
		[Fact]
		public void DescribesEachKind()
		{
			Assert.Equal("Make 12 Onion Soup", CityOrderText.Work(Order(CityWorkOrders.Kind.Make, "OnionSoup", 12), ItemName));
			Assert.Equal("Fetch 50 Onion", CityOrderText.Work(Order(CityWorkOrders.Kind.Fetch, "Onion", 50), ItemName));
			Assert.Equal("Plant 30 spots", CityOrderText.Work(Order(CityWorkOrders.Kind.Farm, "", 30), ItemName));
			Assert.Equal("Plant 1 spot", CityOrderText.Work(Order(CityWorkOrders.Kind.Farm, "", 1), ItemName));
			Assert.Equal("Buy 80 meals", CityOrderText.Work(Order(CityWorkOrders.Kind.Buy, CityWorkOrders.Meals, 80), ItemName));
		}

		/// <summary>
		/// Checks that a Viking's orders show how much the city's open orders ask for, one that has closed without how
		/// much, each once, and nothing for a Viking working on none
		/// </summary>
		[Fact]
		public void ShowsWhatAVikingWorksOn()
		{
			List<CityWorkOrders.Order> open = new List<CityWorkOrders.Order> { Order(CityWorkOrders.Kind.Make, "OnionSoup", 12), Order(CityWorkOrders.Kind.Deliver, "Bread", 6) };
			List<CityWorkOrders.Order> working = new List<CityWorkOrders.Order> { Order(CityWorkOrders.Kind.Make, "OnionSoup", 0) };
			Assert.Equal("Order: Make 12 Onion Soup", CityOrderText.Working(working, open, ItemName));
			working.Add(Order(CityWorkOrders.Kind.Make, "OnionSoup", 0));
			working.Add(Order(CityWorkOrders.Kind.Deliver, "OnionSoup", 0));
			working.Add(Order(CityWorkOrders.Kind.Farm, "", 0));
			Assert.Equal("Order: Make 12 Onion Soup, Deliver Onion Soup, Plant the fields", CityOrderText.Working(working, open, ItemName));
			Assert.Equal("", CityOrderText.Working(new List<CityWorkOrders.Order>(), open, ItemName));
		}

		/// <summary>
		/// Checks how the Smith's order reads for a new piece, a missing weapon, an upgrade and a lining
		/// </summary>
		[Fact]
		public void DescribesTheSmithsOrder()
		{
			Assert.Equal("Craft 1 Iron Sword for Jane", CityOrderText.SmithWork(CityOrders.Kind.Craft, "Iron Sword", 1, "Jane"));
			Assert.Equal("Craft 1 Crude Bow for Alice", CityOrderText.SmithWork(CityOrders.Kind.Sidearm, "Crude Bow", 1, "Alice"));
			Assert.Equal("Upgrade 1 Iron Sword to quality 3 for Jane", CityOrderText.SmithWork(CityOrders.Kind.Upgrade, "Iron Sword", 3, "Jane"));
			Assert.Equal("Line 1 Iron Axe with silver for Alice", CityOrderText.SmithWork(CityOrders.Kind.Line, "Iron Axe", 1, "Alice"));
		}

		/// <summary>
		/// Checks that a listed order names its profession, and says when it's urgent and who claimed it
		/// </summary>
		[Fact]
		public void ListsAnOrder()
		{
			CityWorkOrders.Order order = Order(CityWorkOrders.Kind.Stock, "LoxMeat", 40);
			order.Profession = CityProfessions.Profession.MaintenanceWorker;
			Assert.Equal("Stock 40 LoxMeat - Maintenance Worker", CityOrderText.Listed(order, null, ItemName));
			order.Urgent = true;
			Assert.Equal("Stock 40 LoxMeat - Maintenance Worker, urgent, claimed by Jane", CityOrderText.Listed(order, "Jane", ItemName));
		}

		/// <summary>
		/// Checks that a ledger's age is given in whole seconds, never below 0, and marked once it's too old to go by
		/// </summary>
		[Fact]
		public void SaysHowOldTheLedgerIs()
		{
			Assert.Equal("Counted 12 seconds ago, run by your game", CityOrderText.Counted(12.3f, true));
			Assert.Equal("Counted 1 second ago, run by another game", CityOrderText.Counted(1f, false));
			Assert.Equal("Counted 0 seconds ago, run by your game", CityOrderText.Counted(-0.4f, true));
			Assert.EndsWith("ago, run by another game", CityOrderText.Counted(CityLedger.StaleAfter, false));
			Assert.EndsWith("too old for its Vikings to go by", CityOrderText.Counted(CityLedger.StaleAfter + 1f, false));
		}

		/// <summary>
		/// Checks that a city with no count says so differently on the game that runs it, and that each state of the
		/// Smith's order reads as something but no order at all
		/// </summary>
		[Fact]
		public void SaysWhatIsMissing()
		{
			Assert.Contains("Your game", CityOrderText.NotCounted(true));
			Assert.Contains("Another game", CityOrderText.NotCounted(false));
			Assert.Equal("", CityOrderText.SmithState(CityOrders.State.None));
			Assert.NotEqual("", CityOrderText.SmithState(CityOrders.State.Asking));
			Assert.NotEqual("", CityOrderText.SmithState(CityOrders.State.Working));
			Assert.NotEqual("", CityOrderText.SmithState(CityOrders.State.Delivering));
		}
	}
}
