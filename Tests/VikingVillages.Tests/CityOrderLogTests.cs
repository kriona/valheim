using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests of the test log's day of city work orders (see CityOrderLog)
	/// </summary>
	public class CityOrderLogTests
	{
		/// <summary>
		/// Makes an order
		/// </summary>
		/// <param name="kind">What it asks for</param>
		/// <param name="item">The item's prefab name, "" for the fields</param>
		/// <param name="amount">How many</param>
		/// <param name="profession">The profession that takes it</param>
		/// <returns>The order</returns>
		private static CityWorkOrders.Order Order(CityWorkOrders.Kind kind, string item, int amount, CityProfessions.Profession profession)
		{
			return(new CityWorkOrders.Order { Kind = kind, Item = item, Amount = amount, Profession = profession });
		}

		/// <summary>
		/// Checks that each order keeps the most it asked for at once and its profession, and the day reads in the order of
		/// the kinds
		/// </summary>
		[Fact]
		public void KeepsTheMostWantedAndDescribesTheDay()
		{
			Dictionary<string, CityOrderLog.Tally> tallies = new Dictionary<string, CityOrderLog.Tally>();
			CityOrderLog.Sample(tallies, new List<CityWorkOrders.Order>
			{
				Order(CityWorkOrders.Kind.Farm, "", 30, CityProfessions.Profession.Farmer),
				Order(CityWorkOrders.Kind.Make, "Bread", 80, CityProfessions.Profession.Baker)
			}, 10.0, -1f, 10f);
			CityOrderLog.Sample(tallies, new List<CityWorkOrders.Order>
			{
				Order(CityWorkOrders.Kind.Make, "Bread", 120, CityProfessions.Profession.Baker),
				Order(CityWorkOrders.Kind.Make, "CookedLoxMeat", 20, CityProfessions.Profession.Chef),
				Order(CityWorkOrders.Kind.Farm, "", 10, CityProfessions.Profession.Farmer)
			}, 11.0, 10f, 11f);
			tallies["Make:Bread"].Done = 90;
			Assert.Equal("Make Bread (Baker) wanted 120, done 90, closed 0 of 1 time, open 2 hours at most, still open after 2 hours; Make CookedLoxMeat (Chef) wanted 20, done 0, closed 0 of 1 time, open 1 hour at most, still open after 1 hour; Farm (Farmer) wanted 30, done 0, closed 0 of 1 time, open 2 hours at most, still open after 2 hours", CityOrderLog.Describe(tallies, 12.0));
		}

		/// <summary>
		/// Checks that an order that opens, closes and opens again counts both times, and keeps the longest it was open
		/// </summary>
		[Fact]
		public void CountsEachTimeAnOrderOpensAndTheLongest()
		{
			Dictionary<string, CityOrderLog.Tally> tallies = new Dictionary<string, CityOrderLog.Tally>();
			List<CityWorkOrders.Order> open = new List<CityWorkOrders.Order> { Order(CityWorkOrders.Kind.Farm, "", 5, CityProfessions.Profession.Farmer) };
			List<CityWorkOrders.Order> none = new List<CityWorkOrders.Order>();
			CityOrderLog.Sample(tallies, open, 8.0, -1f, 8f);
			CityOrderLog.Sample(tallies, none, 11.0, 8f, 11f);
			CityOrderLog.Sample(tallies, open, 12.0, 11f, 12f);
			CityOrderLog.Sample(tallies, none, 13.5, 12f, 13.5f);
			CityOrderLog.Tally tally = tallies["Farm:"];
			Assert.Equal(2, tally.Opened);
			Assert.Equal(2, tally.Closed);
			Assert.Equal(3.0, tally.Longest, 6);
			Assert.True(tally.OpenSince < 0.0);
		}

		/// <summary>
		/// Checks that an order open as its profession's work time ends is marked, and one closed by then isn't
		/// </summary>
		[Fact]
		public void MarksOrdersOpenAsWorkEnds()
		{
			Dictionary<string, CityOrderLog.Tally> tallies = new Dictionary<string, CityOrderLog.Tally>();
			CityOrderLog.Sample(tallies, new List<CityWorkOrders.Order>
			{
				Order(CityWorkOrders.Kind.Make, "Bread", 10, CityProfessions.Profession.Baker),
				Order(CityWorkOrders.Kind.Stock, "LoxMeat", 4, CityProfessions.Profession.MaintenanceWorker)
			}, 16.5, 16.4f, 16.5f);
			CityOrderLog.Sample(tallies, new List<CityWorkOrders.Order>
			{
				Order(CityWorkOrders.Kind.Make, "Bread", 10, CityProfessions.Profession.Baker)
			}, 17.1, 16.5f, 17.1f);
			Assert.True(tallies["Make:Bread"].OpenAsWorkEnded);
			Assert.False(tallies["Stock:LoxMeat"].OpenAsWorkEnded);
		}

		/// <summary>
		/// Checks when each profession's work time ends, working late aside
		/// </summary>
		[Fact]
		public void FindsWhenWorkEnds()
		{
			Assert.True(CityOrderLog.WorkEnds(CityProfessions.Profession.Chef, 16.9f, 17.1f));
			Assert.False(CityOrderLog.WorkEnds(CityProfessions.Profession.Chef, 15f, 16f));
			Assert.False(CityOrderLog.WorkEnds(CityProfessions.Profession.Chef, 17.1f, 18f));
			Assert.True(CityOrderLog.WorkEnds(CityProfessions.Profession.Tavernkeeper, 1.9f, 2.1f));
			Assert.False(CityOrderLog.WorkEnds(CityProfessions.Profession.None, 16.9f, 17.1f));
		}

		/// <summary>
		/// Checks that the time a city went unsampled is left out of its open orders' time open, and shown on its day
		/// </summary>
		[Fact]
		public void LeavesTimeUnloadedOut()
		{
			CityOrderLog.Books books = new CityOrderLog.Books { Label = "Karlsby" };
			List<CityWorkOrders.Order> open = new List<CityWorkOrders.Order> { Order(CityWorkOrders.Kind.Farm, "", 5, CityProfessions.Profession.Farmer) };
			CityOrderLog.Sample(books, open, 8.0, 8f);
			CityOrderLog.Sample(books, open, 8.4, 8.4f);
			CityOrderLog.Sample(books, open, 12.0, 12f);
			CityOrderLog.Sample(books, new List<CityWorkOrders.Order>(), 12.5, 12.5f);
			Assert.Equal(3.6, books.Unloaded, 6);
			Assert.Equal(0.9, books.Orders["Farm:"].Longest, 6);
			Assert.Equal("Karlsby on day 4 (not loaded for 3.6 hours)", CityOrderLog.DayHeading(books, 4));
		}

		/// <summary>
		/// Checks that a new day starts with only the orders still open, each as opened once from when it opened
		/// </summary>
		[Fact]
		public void CarriesOpenOrdersOver()
		{
			CityOrderLog.Books books = new CityOrderLog.Books { Label = "Karlsby" };
			CityOrderLog.Sample(books, new List<CityWorkOrders.Order>
			{
				Order(CityWorkOrders.Kind.Farm, "", 5, CityProfessions.Profession.Farmer),
				Order(CityWorkOrders.Kind.Make, "Bread", 10, CityProfessions.Profession.Baker)
			}, 20.0, 20f);
			CityOrderLog.Sample(books, new List<CityWorkOrders.Order> { Order(CityWorkOrders.Kind.Farm, "", 5, CityProfessions.Profession.Farmer) }, 20.2, 20.2f);
			books.Orders["Farm:"].Done = 3;
			CityOrderLog.CarryOver(books);
			Assert.Single(books.Orders);
			CityOrderLog.Tally carried = books.Orders["Farm:"];
			Assert.Equal(20.0, carried.OpenSince, 6);
			Assert.Equal(1, carried.Opened);
			Assert.Equal(0, carried.Done);
			Assert.Equal(CityProfessions.Profession.Farmer, carried.Profession);
			Assert.Equal("Farm (Farmer) wanted 0, done 0, closed 0 of 1 time, open 6 hours at most, still open after 6 hours", CityOrderLog.Describe(books.Orders, 26.0));
		}
	}
}
