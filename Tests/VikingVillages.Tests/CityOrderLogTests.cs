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
		/// Checks that each order keeps the most it asked for at once, and the day reads in the order of the kinds
		/// </summary>
		[Fact]
		public void KeepsTheMostWantedAndDescribesTheDay()
		{
			Dictionary<string, CityOrderLog.Tally> tallies = new Dictionary<string, CityOrderLog.Tally>();
			CityOrderLog.Sample(tallies, new List<CityWorkOrders.Order>
			{
				new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Farm, Item = "", Amount = 30 },
				new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Make, Item = "Bread", Amount = 80 }
			});
			CityOrderLog.Sample(tallies, new List<CityWorkOrders.Order>
			{
				new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Make, Item = "Bread", Amount = 120 },
				new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Make, Item = "CookedLoxMeat", Amount = 20 },
				new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Farm, Item = "", Amount = 10 }
			});
			tallies["Make:Bread"].Done = 90;
			Assert.Equal("Make Bread wanted 120, done 90; Make CookedLoxMeat wanted 20, done 0; Farm wanted 30, done 0", CityOrderLog.Describe(tallies));
		}
	}
}
