using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the work orders a city works out from its ledger (see CityWorkOrders), the claims on them (see
	/// CityOrderClaims) and taking up the professions with orders first (see CityDayWork.OrdersFirst)
	/// </summary>
	public class CityWorkOrdersTests
	{
		/// <summary>
		/// Makes a ledger with enough food and nothing to do
		/// </summary>
		/// <returns>The ledger</returns>
		private static CityLedger Ledger()
		{
			return(new CityLedger { FoodCounted = true, Food = CityFood.Level.Enough });
		}

		/// <summary>
		/// Checks that a city with nothing short has no orders
		/// </summary>
		[Fact]
		public void NothingShortMeansNoOrders()
		{
			CityLedger ledger = Ledger();
			ledger.Room["Bread"] = 0;
			ledger.FetchRoom["Onion"] = 50;
			Assert.Empty(CityWorkOrders.Plan(ledger));
		}

		/// <summary>
		/// Checks that the cooks are ordered to fill their chests, less what's on the way, urgent while food is low, and
		/// that a food whose chest isn't loaded gets no order
		/// </summary>
		[Fact]
		public void MakesWhatTheChestsHaveRoomFor()
		{
			CityLedger ledger = Ledger();
			ledger.Room["Bread"] = 60;
			ledger.OnTheWay["Bread"] = 20;
			ledger.Room["OnionSoup"] = 10;
			ledger.OnTheWay["OnionSoup"] = 10;
			List<CityWorkOrders.Order> orders = CityWorkOrders.Plan(ledger);
			CityWorkOrders.Order bread = CityWorkOrders.Find(orders, CityWorkOrders.Kind.Make, "Bread");
			Assert.NotNull(bread);
			Assert.Equal(40, bread.Amount);
			Assert.Equal(CityProfessions.Profession.Baker, bread.Profession);
			Assert.False(bread.Urgent);
			Assert.Null(CityWorkOrders.Find(orders, CityWorkOrders.Kind.Make, "OnionSoup"));
			Assert.Null(CityWorkOrders.Find(orders, CityWorkOrders.Kind.Make, "LoxPie"));
			ledger = Ledger();
			ledger.Food = CityFood.Level.Low;
			ledger.Room["CookedLoxMeat"] = 5;
			CityWorkOrders.Order lox = CityWorkOrders.Find(CityWorkOrders.Plan(ledger), CityWorkOrders.Kind.Make, "CookedLoxMeat");
			Assert.Equal(CityProfessions.Profession.Chef, lox.Profession);
			Assert.True(lox.Urgent);
		}

		/// <summary>
		/// Checks that deliveries are ordered up to what the chests they're delivered from hold, from the item's
		/// deliverer, urgent while a household has none
		/// </summary>
		[Fact]
		public void DeliversWhatTheHouseholdsLack()
		{
			CityLedger ledger = Ledger();
			ledger.Short["Bread"] = 50;
			ledger.AtSource["Bread"] = 30;
			ledger.Short["MeadHealthMedium"] = 4;
			ledger.AtSource["MeadHealthMedium"] = 10;
			ledger.Out["MeadHealthMedium"] = 1;
			ledger.Short["LoxPie"] = 8;
			List<CityWorkOrders.Order> orders = CityWorkOrders.Plan(ledger);
			CityWorkOrders.Order bread = CityWorkOrders.Find(orders, CityWorkOrders.Kind.Deliver, "Bread");
			Assert.Equal(30, bread.Amount);
			Assert.Equal(CityProfessions.Profession.Baker, bread.Profession);
			Assert.False(bread.Urgent);
			CityWorkOrders.Order mead = CityWorkOrders.Find(orders, CityWorkOrders.Kind.Deliver, "MeadHealthMedium");
			Assert.Equal(CityProfessions.Profession.Brewer, mead.Profession);
			Assert.True(mead.Urgent);
			Assert.Same(mead, orders[0]);
			Assert.Null(CityWorkOrders.Find(orders, CityWorkOrders.Kind.Deliver, "LoxPie"));
		}

		/// <summary>
		/// Checks that the Chef is ordered to fetch what the farm can spare, the Maintenance Worker to stock what the
		/// stores hold, and the Farmers to plant, urgent while food is low
		/// </summary>
		[Fact]
		public void FetchesStocksAndFarms()
		{
			CityLedger ledger = Ledger();
			ledger.Food = CityFood.Level.VeryLow;
			ledger.FetchRoom["Onion"] = 50;
			ledger.FarmSpare["Onion"] = 20;
			ledger.FetchRoom["LoxMeat"] = 50;
			ledger.FarmSpare["LoxMeat"] = 0;
			ledger.StockShort[CityFood.LoxMeat] = 40;
			ledger.StockSpare[CityFood.LoxMeat] = 12;
			ledger.FieldWork = 30;
			List<CityWorkOrders.Order> orders = CityWorkOrders.Plan(ledger);
			Assert.Equal(20, CityWorkOrders.Find(orders, CityWorkOrders.Kind.Fetch, "Onion").Amount);
			Assert.Null(CityWorkOrders.Find(orders, CityWorkOrders.Kind.Fetch, "LoxMeat"));
			CityWorkOrders.Order stock = CityWorkOrders.Find(orders, CityWorkOrders.Kind.Stock, CityFood.LoxMeat);
			Assert.Equal(12, stock.Amount);
			Assert.Equal(CityProfessions.Profession.MaintenanceWorker, stock.Profession);
			CityWorkOrders.Order farm = CityWorkOrders.Find(orders, CityWorkOrders.Kind.Farm, "");
			Assert.Equal(30, farm.Amount);
			Assert.True(farm.Urgent);
			Assert.Same(farm, orders[0]);
			Assert.True(CityWorkOrders.Open(orders, CityProfessions.Profession.Farmer, null));
			Assert.True(CityWorkOrders.Open(orders, CityProfessions.Profession.Chef, CityWorkOrders.Kind.Fetch));
			Assert.False(CityWorkOrders.Open(orders, CityProfessions.Profession.Chef, CityWorkOrders.Kind.Make));
			Assert.False(CityWorkOrders.Open(orders, CityProfessions.Profession.Hunter, null));
		}

		/// <summary>
		/// Checks that every game works out the same orders from the same ledger, whatever order its tables were filled in
		/// </summary>
		[Fact]
		public void SameLedgerSameOrders()
		{
			CityLedger a = Ledger();
			a.Short["Bread"] = 5;
			a.Short["OnionSoup"] = 5;
			a.AtSource["Bread"] = 5;
			a.AtSource["OnionSoup"] = 5;
			CityLedger b = CityLedger.FromBytes(a.ToBytes());
			Assert.Equal(CityWorkOrders.Describe(a.Orders()), CityWorkOrders.Describe(b.Orders()));
		}

		/// <summary>
		/// Checks that a claim keeps others off an order until it runs out, and that its holder renews it
		/// </summary>
		[Fact]
		public void ClaimsHoldUntilTheyRunOut()
		{
			ZDOID sigrid = new ZDOID(1L, 1u);
			ZDOID bjorn = new ZDOID(2L, 7u);
			List<CityOrderClaims.Claim> claims = new List<CityOrderClaims.Claim>();
			Assert.True(CityOrderClaims.Take(claims, "Stock:LoxMeat", sigrid, 100L, 200L));
			Assert.Equal(sigrid, CityOrderClaims.Holder(claims, "Stock:LoxMeat", 150L));
			Assert.False(CityOrderClaims.Take(claims, "Stock:LoxMeat", bjorn, 150L, 250L));
			Assert.True(CityOrderClaims.Take(claims, "Fetch:Onion", bjorn, 150L, 250L));
			Assert.True(CityOrderClaims.Take(claims, "Stock:LoxMeat", sigrid, 150L, 250L));
			Assert.Equal(2, claims.Count);
			Assert.Equal(ZDOID.None, CityOrderClaims.Holder(claims, "Stock:LoxMeat", 250L));
			Assert.True(CityOrderClaims.Take(claims, "Stock:LoxMeat", bjorn, 260L, 360L));
			Assert.Single(claims);
			Assert.Equal(bjorn, CityOrderClaims.Holder(claims, "Stock:LoxMeat", 300L));
		}

		/// <summary>
		/// Checks that claims read back as written, and broken bytes read as none
		/// </summary>
		[Fact]
		public void ClaimsReadBackAsWritten()
		{
			List<CityOrderClaims.Claim> claims = new List<CityOrderClaims.Claim>
			{
				new CityOrderClaims.Claim { Key = "Stock:LoxMeat", Viking = new ZDOID(3L, 9u), Until = 1234L }
			};
			List<CityOrderClaims.Claim> read = CityOrderClaims.Read(CityOrderClaims.Write(claims));
			Assert.Single(read);
			Assert.Equal("Stock:LoxMeat", read[0].Key);
			Assert.Equal(new ZDOID(3L, 9u), read[0].Viking);
			Assert.Equal(1234L, read[0].Until);
			Assert.Empty(CityOrderClaims.Read(null));
			Assert.Empty(CityOrderClaims.Read(new byte[] { 5, 0, 0, 0, 1 }));
		}

		/// <summary>
		/// Checks that a claim is renewed once it's past half its time
		/// </summary>
		[Theory]
		[InlineData(200L, 100L, 100L, false)]
		[InlineData(151L, 100L, 100L, false)]
		[InlineData(149L, 100L, 100L, true)]
		public void RenewsPastHalf(long until, long now, long claimTicks, bool expected)
		{
			Assert.Equal(expected, CityOrderClaims.Renews(until, now, claimTicks));
		}

		/// <summary>
		/// Checks that the professions with orders open are tried first, each group keeping its order
		/// </summary>
		[Fact]
		public void TakesUpOrderedProfessionsFirst()
		{
			CityProfessions.Profession[] order = { CityProfessions.Profession.Hunter, CityProfessions.Profession.Farmer, CityProfessions.Profession.Woodcutter, CityProfessions.Profession.MaintenanceWorker };
			CityProfessions.Profession[] first = CityDayWork.OrdersFirst(order, (CityProfessions.Profession profession) => profession == CityProfessions.Profession.MaintenanceWorker || profession == CityProfessions.Profession.Farmer);
			Assert.Equal(new[] { CityProfessions.Profession.Farmer, CityProfessions.Profession.MaintenanceWorker, CityProfessions.Profession.Hunter, CityProfessions.Profession.Woodcutter }, first);
		}
	}
}
