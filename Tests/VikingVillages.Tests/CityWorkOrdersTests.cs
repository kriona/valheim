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
		/// Checks that a Viking gives back only its own claim, so another can take the order at once
		/// </summary>
		[Fact]
		public void GivesBackItsOwnClaim()
		{
			ZDOID sigrid = new ZDOID(1L, 1u);
			ZDOID bjorn = new ZDOID(2L, 7u);
			List<CityOrderClaims.Claim> claims = new List<CityOrderClaims.Claim>();
			CityOrderClaims.Take(claims, "Stock:LoxMeat", sigrid, 100L, 200L);
			Assert.False(CityOrderClaims.Give(claims, "Stock:LoxMeat", bjorn));
			Assert.False(CityOrderClaims.Give(claims, "Fetch:Onion", sigrid));
			Assert.Equal(sigrid, CityOrderClaims.Holder(claims, "Stock:LoxMeat", 150L));
			Assert.True(CityOrderClaims.Give(claims, "Stock:LoxMeat", sigrid));
			Assert.True(CityOrderClaims.Take(claims, "Stock:LoxMeat", bjorn, 150L, 250L));
		}

		/// <summary>
		/// Checks that a Viking who died gives back every claim it held and leaves the others' alone
		/// </summary>
		[Fact]
		public void GivesBackEveryClaimOfTheDead()
		{
			ZDOID sigrid = new ZDOID(1L, 1u);
			ZDOID bjorn = new ZDOID(2L, 7u);
			List<CityOrderClaims.Claim> claims = new List<CityOrderClaims.Claim>();
			CityOrderClaims.Take(claims, "Stock:LoxMeat", sigrid, 100L, 200L);
			CityOrderClaims.Take(claims, "Fetch:Onion", sigrid, 100L, 200L);
			CityOrderClaims.Take(claims, "Fetch:Barley", bjorn, 100L, 200L);
			Assert.True(CityOrderClaims.GiveAll(claims, sigrid));
			Assert.False(CityOrderClaims.GiveAll(claims, sigrid));
			Assert.Equal(ZDOID.None, CityOrderClaims.Holder(claims, "Stock:LoxMeat", 150L));
			Assert.Equal(ZDOID.None, CityOrderClaims.Holder(claims, "Fetch:Onion", 150L));
			Assert.Equal(bjorn, CityOrderClaims.Holder(claims, "Fetch:Barley", 150L));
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
		/// Checks that a claim is written anew when none is running or the Viking's own is past half its time, and never
		/// over another Viking's running claim, so a run renewing its claim all along writes it only now and then
		/// </summary>
		[Fact]
		public void RewritesOnlyWhenDue()
		{
			ZDOID sigrid = new ZDOID(1L, 1u);
			ZDOID bjorn = new ZDOID(2L, 7u);
			List<CityOrderClaims.Claim> claims = new List<CityOrderClaims.Claim>();
			Assert.True(CityOrderClaims.Rewrites(claims, "Stock:LoxMeat", sigrid, 100L, 100L));
			CityOrderClaims.Take(claims, "Stock:LoxMeat", sigrid, 100L, 200L);
			Assert.False(CityOrderClaims.Rewrites(claims, "Stock:LoxMeat", sigrid, 140L, 100L));
			Assert.True(CityOrderClaims.Rewrites(claims, "Stock:LoxMeat", sigrid, 160L, 100L));
			Assert.False(CityOrderClaims.Rewrites(claims, "Stock:LoxMeat", bjorn, 160L, 100L));
			Assert.True(CityOrderClaims.Rewrites(claims, "Fetch:Onion", bjorn, 160L, 100L));
			Assert.True(CityOrderClaims.Rewrites(claims, "Stock:LoxMeat", bjorn, 200L, 100L));
			Assert.True(CityOrderClaims.Rewrites(claims, "Stock:LoxMeat", sigrid, 200L, 100L));
		}

		/// <summary>
		/// Checks that the cooks are ordered to fill their chests less what's on the way however many days of meals the
		/// city has, and only the meals on the way of each food count against its order
		/// </summary>
		[Fact]
		public void MakesUntilTheChestsAreFull()
		{
			CityLedger ledger = Ledger();
			ledger.FoodCount = new CityFood.Count { Food = 1000, PerDay = 100f };
			ledger.Room["Bread"] = 200;
			ledger.Room["CookedLoxMeat"] = 150;
			ledger.Room["OnionSoup"] = 0;
			ledger.OnTheWay["Bread"] = 30;
			ledger.OnTheWay["OnionSoup"] = 40;
			List<CityWorkOrders.Order> orders = CityWorkOrders.Plan(ledger);
			Assert.Equal(170, CityWorkOrders.Find(orders, CityWorkOrders.Kind.Make, "Bread").Amount);
			Assert.Equal(150, CityWorkOrders.Find(orders, CityWorkOrders.Kind.Make, "CookedLoxMeat").Amount);
			Assert.Null(CityWorkOrders.Find(orders, CityWorkOrders.Kind.Make, "OnionSoup"));
			Assert.Equal(170, CityWorkOrders.MakeAmount(ledger, "Bread", 200));
			Assert.Equal(-40, CityWorkOrders.MakeAmount(ledger, "OnionSoup", 0));
			ledger.FoodCounted = false;
			Assert.Equal(170, CityWorkOrders.Find(CityWorkOrders.Plan(ledger), CityWorkOrders.Kind.Make, "Bread").Amount);
			Assert.Equal(int.MaxValue, CityWorkOrders.MealsShort(ledger, CityFood.LowDays));
		}

		/// <summary>
		/// Checks that a cook makes what its chest has room for until the ledger counts that chest, then no more than
		/// its Make order asks for, and none with no order open
		/// </summary>
		[Fact]
		public void MakesUpToItsOrder()
		{
			Assert.Equal(80, CityWorkOrders.MakeRoom(null, "Bread", 80));
			CityLedger ledger = Ledger();
			Assert.Equal(80, CityWorkOrders.MakeRoom(ledger, "Bread", 80));
			ledger.Room["Bread"] = 70;
			ledger.OnTheWay["Bread"] = 20;
			Assert.Equal(50, CityWorkOrders.MakeRoom(ledger, "Bread", 80));
			Assert.Equal(30, CityWorkOrders.MakeRoom(ledger, "Bread", 30));
			ledger = Ledger();
			ledger.Room["Bread"] = 0;
			Assert.Equal(0, CityWorkOrders.MakeRoom(ledger, "Bread", 80));
		}

		/// <summary>
		/// Checks that the Brewer is ordered to brew what the Brewery's chest has room for, never urgently
		/// </summary>
		[Fact]
		public void BrewsWhatTheBreweryHasRoomFor()
		{
			CityLedger ledger = Ledger();
			ledger.Food = CityFood.Level.VeryLow;
			ledger.Room["MeadHealthMedium"] = 12;
			CityWorkOrders.Order mead = CityWorkOrders.Find(CityWorkOrders.Plan(ledger), CityWorkOrders.Kind.Make, "MeadHealthMedium");
			Assert.Equal(12, mead.Amount);
			Assert.Equal(CityProfessions.Profession.Brewer, mead.Profession);
			Assert.False(mead.Urgent);
		}

		/// <summary>
		/// Checks that the Brewer's order leaves out the meads on their way home, brewing and to be put away, and closes
		/// once they fill the chest
		/// </summary>
		[Fact]
		public void BrewersOrderCountsWhatsUnderWay()
		{
			CityLedger ledger = Ledger();
			ledger.Room["MeadHealthMedium"] = 60;
			ledger.OnTheWay["MeadHealthMedium"] = 5;
			ledger.Brewing["MeadHealthMedium"] = 24;
			ledger.Coming["MeadHealthMedium"] = 6;
			ledger.Room["MeadStaminaMedium"] = 12;
			ledger.Brewing["MeadStaminaMedium"] = 12;
			List<CityWorkOrders.Order> orders = CityWorkOrders.Plan(ledger);
			Assert.Equal(25, CityWorkOrders.Find(orders, CityWorkOrders.Kind.Make, "MeadHealthMedium").Amount);
			Assert.Null(CityWorkOrders.Find(orders, CityWorkOrders.Kind.Make, "MeadStaminaMedium"));
		}

		/// <summary>
		/// Checks that a chest's room to fill is the lesser of its room now and as counted, less what's made and on its way
		/// to it but not what's still brewing, and stays unknown while neither knows it
		/// </summary>
		[Fact]
		public void FillsPastWhatsComing()
		{
			Assert.Equal(40, CityWorkOrders.FillRoom(null, "MeadHealthMedium", 40));
			CityLedger ledger = Ledger();
			ledger.OnTheWay["MeadHealthMedium"] = 5;
			ledger.Coming["MeadHealthMedium"] = 6;
			ledger.Brewing["MeadHealthMedium"] = 12;
			Assert.Equal(int.MaxValue, CityWorkOrders.FillRoom(ledger, "MeadHealthMedium", int.MaxValue));
			Assert.Equal(29, CityWorkOrders.FillRoom(ledger, "MeadHealthMedium", 40));
			ledger.Room["MeadHealthMedium"] = 30;
			Assert.Equal(19, CityWorkOrders.FillRoom(ledger, "MeadHealthMedium", 40));
			Assert.Equal(9, CityWorkOrders.FillRoom(ledger, "MeadHealthMedium", 20));
			Assert.Equal(19, CityWorkOrders.FillRoom(ledger, "MeadHealthMedium", int.MaxValue));
		}

		/// <summary>
		/// Checks that the Baker's order closes once the pies under way fill the chest, and that the unbaked ones are still
		/// baked, up to the room past what's in the ovens, carried or lying about
		/// </summary>
		[Fact]
		public void BakesWhatsMadeWithNoOrderOpen()
		{
			CityLedger ledger = Ledger();
			ledger.Room[CityFood.LoxPie] = 10;
			ledger.Brewing[CityFood.LoxPie] = 10;
			Assert.Equal(0, CityWorkOrders.MakeRoom(ledger, CityFood.LoxPie, 10));
			Assert.Equal(10, CityWorkOrders.CookRoom(ledger, CityFood.LoxPie, 10));
			// A new ledger, since one keeps the orders it worked out
			ledger = Ledger();
			ledger.Room[CityFood.LoxPie] = 10;
			ledger.Brewing[CityFood.LoxPie] = 4;
			ledger.Coming[CityFood.LoxPie] = 6;
			Assert.Equal(0, CityWorkOrders.MakeRoom(ledger, CityFood.LoxPie, 10));
			Assert.Equal(4, CityWorkOrders.CookRoom(ledger, CityFood.LoxPie, 10));
			// What went on since the ledger was counted
			Assert.Equal(1, CityWorkOrders.CookRoom(ledger, CityFood.LoxPie, 1));
			ledger.OnTheWay[CityFood.LoxPie] = 4;
			Assert.Equal(0, CityWorkOrders.CookRoom(ledger, CityFood.LoxPie, 10));
			Assert.Equal(10, CityWorkOrders.CookRoom(null, CityFood.LoxPie, 10));
			Assert.Equal(10, CityWorkOrders.CookRoom(Ledger(), CityFood.LoxPie, 10));
		}

		/// <summary>
		/// Checks that a Baker who carries all it bakes until the end of a long round makes no more pies than the chest
		/// keeps, bakes each it made, and counts each once at every step
		/// </summary>
		[Fact]
		public void BakesNoMoreThanTheChestKeeps()
		{
			int unbaked = 0;
			int inOven = 0;
			int carried = 0;
			int made = 0;
			for (int step = 0; step < 40; step++)
			{
				CityLedger ledger = Ledger();
				ledger.Room[CityFood.LoxPie] = CityFeasts.PiesKept - 3;
				CityFood.CountUnderWay(ledger, new Dictionary<string, int> { { CityFood.LoxPie, inOven } }, new Dictionary<string, int> { { CityFood.LoxPie, carried }, { "LoxPieUncooked", unbaked } });
				int room = CityWorkOrders.MakeRoom(ledger, CityFood.LoxPie, CityFeasts.PiesKept - 3);
				Assert.Equal(CityFeasts.PiesKept - 3 - made, room);
				if (step % 4 == 0)
				{
					int batch = System.Math.Min(5, room);
					unbaked += batch;
					made += batch;
				}
				else if (step % 4 == 3)
				{
					carried += inOven;
					inOven = 0;
				}
				else if (unbaked > 0 && CityWorkOrders.CookRoom(ledger, CityFood.LoxPie, CityFeasts.PiesKept - 3) > 0)
				{
					unbaked--;
					inOven++;
				}
			}
			Assert.Equal(CityFeasts.PiesKept - 3, made);
			Assert.Equal(CityFeasts.PiesKept - 3, carried);
			Assert.Equal(0, unbaked);
		}

		/// <summary>
		/// Checks that the Merchant buys as many meals from players as bring the city back to 3 days, less those on the way,
		/// only while food is low
		/// </summary>
		[Fact]
		public void BuysMealsBackToThreeDays()
		{
			CityLedger ledger = Ledger();
			ledger.FoodCount = new CityFood.Count { Food = 100, PerDay = 60f };
			Assert.Equal(0, CityWorkOrders.MealsToBuy(ledger));
			ledger.Food = CityFood.Level.Low;
			Assert.Equal(80, CityWorkOrders.MealsToBuy(ledger));
			ledger.OnTheWay["Bread"] = 30;
			ledger.OnTheWay["Raspberry"] = 500;
			Assert.Equal(50, CityWorkOrders.MealsToBuy(ledger));
			ledger.Food = CityFood.Level.VeryLow;
			Assert.Equal(50, CityWorkOrders.MealsToBuy(ledger));
			ledger.OnTheWay["Bread"] = 500;
			Assert.Equal(0, CityWorkOrders.MealsToBuy(ledger));
			ledger.FoodCounted = false;
			ledger.OnTheWay.Clear();
			Assert.Equal(0, CityWorkOrders.MealsToBuy(ledger));
		}

		/// <summary>
		/// Checks that the Merchant buys the cheapest a meal first, in whole sets, no more than are offered and only
		/// until the meals come to what the city lacks
		/// </summary>
		[Fact]
		public void BuysTheCheapestMealsFirst()
		{
			List<CityBuying.Offer> offers = new List<CityBuying.Offer>
			{
				new CityBuying.Offer { Prefab = "Bread", Set = 20, Price = 500, Has = 40 },
				new CityBuying.Offer { Prefab = "CookedLoxMeat", Set = 20, Price = 400, Has = 20 },
				new CityBuying.Offer { Prefab = "OnionSoup", Set = 10, Price = 250, Has = 100 }
			};
			List<KeyValuePair<string, int>> buys = CityBuying.FoodBuys(50, offers);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("CookedLoxMeat", 20), new KeyValuePair<string, int>("Bread", 40) }, buys);
			buys = CityBuying.FoodBuys(15, offers);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("CookedLoxMeat", 20) }, buys);
			Assert.Empty(CityBuying.FoodBuys(0, offers));
			offers[1] = new CityBuying.Offer { Prefab = "CookedLoxMeat", Set = 20, Price = 400, Has = 0 };
			buys = CityBuying.FoodBuys(30, offers);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Bread", 40) }, buys);
		}

		/// <summary>
		/// Checks that a viking holding the claim on an open order, or one who took up a profession with an urgent order,
		/// stays home from quests, and one whose claim ran out or whose order is gone doesn't
		/// </summary>
		[Fact]
		public void KeepsBusyVikingsHome()
		{
			ZDOID sigrid = new ZDOID(1L, 1u);
			ZDOID bjorn = new ZDOID(2L, 2u);
			CityLedger ledger = Ledger();
			ledger.StockShort[CityFood.LoxMeat] = 40;
			ledger.StockSpare[CityFood.LoxMeat] = 40;
			ledger.Food = CityFood.Level.Low;
			ledger.FieldWork = 10;
			List<CityWorkOrders.Order> orders = CityWorkOrders.Plan(ledger);
			List<CityOrderClaims.Claim> claims = new List<CityOrderClaims.Claim>
			{
				new CityOrderClaims.Claim { Key = "Stock:" + CityFood.LoxMeat, Viking = sigrid, Until = 200L },
				new CityOrderClaims.Claim { Key = "Fetch:Onion", Viking = bjorn, Until = 200L }
			};
			Assert.True(CityWorkOrders.KeepsHome(orders, claims, sigrid, CityProfessions.Profession.None, 100L));
			Assert.False(CityWorkOrders.KeepsHome(orders, claims, sigrid, CityProfessions.Profession.None, 200L));
			Assert.False(CityWorkOrders.KeepsHome(orders, claims, bjorn, CityProfessions.Profession.None, 100L));
			Assert.True(CityWorkOrders.KeepsHome(orders, claims, bjorn, CityProfessions.Profession.Farmer, 100L));
			Assert.False(CityWorkOrders.KeepsHome(orders, claims, bjorn, CityProfessions.Profession.MaintenanceWorker, 100L));
		}

		/// <summary>
		/// Checks that the professions the city's hunts and forages need are tried first, then those with orders open, then
		/// the rest, each group keeping its order
		/// </summary>
		[Fact]
		public void TakesUpOrderedProfessionsFirst()
		{
			CityProfessions.Profession[] order = { CityProfessions.Profession.Hunter, CityProfessions.Profession.Farmer, CityProfessions.Profession.Woodcutter, CityProfessions.Profession.MaintenanceWorker };
			System.Predicate<CityProfessions.Profession> ordered = (CityProfessions.Profession profession) => profession == CityProfessions.Profession.MaintenanceWorker || profession == CityProfessions.Profession.Farmer;
			CityProfessions.Profession[] first = CityDayWork.OrdersFirst(order, (CityProfessions.Profession profession) => false, ordered);
			Assert.Equal(new[] { CityProfessions.Profession.Farmer, CityProfessions.Profession.MaintenanceWorker, CityProfessions.Profession.Hunter, CityProfessions.Profession.Woodcutter }, first);
			CityProfessions.Profession[] shuffled = { CityProfessions.Profession.Woodcutter, CityProfessions.Profession.MaintenanceWorker, CityProfessions.Profession.Forager, CityProfessions.Profession.Farmer, CityProfessions.Profession.Hunter };
			CityProfessions.Profession[] quested = CityDayWork.OrdersFirst(shuffled, (CityProfessions.Profession profession) => profession == CityProfessions.Profession.Hunter || profession == CityProfessions.Profession.Forager, ordered);
			Assert.Equal(new[] { CityProfessions.Profession.Forager, CityProfessions.Profession.Hunter, CityProfessions.Profession.MaintenanceWorker, CityProfessions.Profession.Farmer, CityProfessions.Profession.Woodcutter }, quested);
		}

		/// <summary>
		/// Makes an open order
		/// </summary>
		/// <param name="kind">Its kind</param>
		/// <param name="item">Its item's prefab name</param>
		/// <param name="amount">Its amount</param>
		/// <param name="profession">The profession that takes it</param>
		/// <returns>The order</returns>
		private static CityWorkOrders.Order Order(CityWorkOrders.Kind kind, string item, int amount, CityProfessions.Profession profession)
		{
			return(new CityWorkOrders.Order { Kind = kind, Item = item, Amount = amount, Profession = profession });
		}

		/// <summary>
		/// Checks that a profession's backlog adds up all its open orders, of every kind, and none of another's
		/// </summary>
		[Fact]
		public void BacklogAddsUpAProfessionsOrders()
		{
			List<CityWorkOrders.Order> orders = new List<CityWorkOrders.Order>
			{
				Order(CityWorkOrders.Kind.Make, "OnionSoup", 30, CityProfessions.Profession.Chef),
				Order(CityWorkOrders.Kind.Deliver, "CookedLoxMeat", 20, CityProfessions.Profession.Chef),
				Order(CityWorkOrders.Kind.Fetch, "Onion", 50, CityProfessions.Profession.Chef),
				Order(CityWorkOrders.Kind.Make, "Bread", 40, CityProfessions.Profession.Baker)
			};
			Assert.Equal(100, CityWorkOrders.Backlog(orders, CityProfessions.Profession.Chef));
			Assert.Equal(40, CityWorkOrders.Backlog(orders, CityProfessions.Profession.Baker));
			Assert.Equal(0, CityWorkOrders.Backlog(orders, CityProfessions.Profession.Brewer));
		}

		/// <summary>
		/// Checks that the cook furthest behind on their orders comes first
		/// </summary>
		[Fact]
		public void MostBehindPutsTheFurthestBehindFirst()
		{
			List<CityWorkOrders.Order> orders = new List<CityWorkOrders.Order>
			{
				Order(CityWorkOrders.Kind.Deliver, "OnionSoup", 10, CityProfessions.Profession.Chef),
				Order(CityWorkOrders.Kind.Deliver, "Bread", 25, CityProfessions.Profession.Baker),
				Order(CityWorkOrders.Kind.Make, "LoxPie", 5, CityProfessions.Profession.Baker)
			};
			Assert.Equal(new[] { CityProfessions.Profession.Baker, CityProfessions.Profession.Chef }, CityWorkOrders.MostBehind(orders, CityDeliveries.Helped));
		}

		/// <summary>
		/// Checks that cooks as far behind as each other, or with no orders open, keep the order they're given in, and
		/// that the list given isn't changed
		/// </summary>
		[Fact]
		public void MostBehindKeepsTiesInOrder()
		{
			CityProfessions.Profession[] cooks = { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker, CityProfessions.Profession.Brewer };
			List<CityWorkOrders.Order> orders = new List<CityWorkOrders.Order>
			{
				Order(CityWorkOrders.Kind.Deliver, "OnionSoup", 20, CityProfessions.Profession.Chef),
				Order(CityWorkOrders.Kind.Deliver, "Bread", 20, CityProfessions.Profession.Baker),
				Order(CityWorkOrders.Kind.Make, "MeadStaminaMedium", 30, CityProfessions.Profession.Brewer)
			};
			Assert.Equal(new[] { CityProfessions.Profession.Brewer, CityProfessions.Profession.Chef, CityProfessions.Profession.Baker }, CityWorkOrders.MostBehind(orders, cooks));
			Assert.Equal(cooks, CityWorkOrders.MostBehind(new List<CityWorkOrders.Order>(), cooks));
			Assert.Equal(CityProfessions.Profession.Chef, cooks[0]);
		}
	}
}
