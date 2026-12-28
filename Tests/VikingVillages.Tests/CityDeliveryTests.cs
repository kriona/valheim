using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's deliveries of food and mead (see VillageLife.FindDeliveryWork) - when a chest they're delivered
	/// from counts as full, when an item is due to go out and what goes along with it, which Deliver orders a trip gives
	/// back, who delivers for the cooks and when that comes ahead of loot and repairs, how much a deliverer takes for
	/// each chest on a trip, and when a chest the Chef fetches for from the farm counts as short
	/// </summary>
	public class CityDeliveryTests
	{
		/// <summary>
		/// Checks that an item goes out once its source chest fills, unless its cook hands all their deliveries over to a
		/// helper, and at the end of work or for a household out of it only while the cook doesn't leave those to one
		/// </summary>
		/// <param name="window">Whether the deliverer is in the last hours of its work</param>
		/// <param name="outOfIt">Whether a household is out of it</param>
		/// <param name="sourceFilled">Whether its source chest has filled</param>
		/// <param name="leftToHelpers">Whether a cook leaves its deliveries to a helper</param>
		/// <param name="handsOver">Whether the cook hands all of them over</param>
		/// <param name="expected">Whether it's due</param>
		[Theory]
		[InlineData(false, false, false, false, false, false)]
		[InlineData(true, false, false, false, false, true)]
		[InlineData(false, true, false, false, false, true)]
		[InlineData(false, false, true, false, false, true)]
		[InlineData(true, false, false, true, false, false)]
		[InlineData(false, true, false, true, false, false)]
		[InlineData(true, true, false, true, false, false)]
		[InlineData(false, false, true, true, false, true)]
		[InlineData(true, true, true, true, false, true)]
		[InlineData(false, false, true, true, true, false)]
		[InlineData(true, true, true, true, true, false)]
		[InlineData(false, false, false, false, true, false)]
		[InlineData(false, false, true, false, true, true)]
		[InlineData(true, false, false, false, true, true)]
		public void ItemIsDueUnlessLeftToHelpers(bool window, bool outOfIt, bool sourceFilled, bool leftToHelpers, bool handsOver, bool expected)
		{
			Assert.Equal(expected, CityDeliveries.Due(window, outOfIt, sourceFilled, leftToHelpers, handsOver));
		}

		/// <summary>
		/// Checks that of the cooks a helper delivers for, only the Chef hands all their deliveries over
		/// </summary>
		[Fact]
		public void OnlyTheChefHandsAllDeliveriesOver()
		{
			Assert.Equal(new[] { CityProfessions.Profession.Chef }, System.Array.FindAll(CityDeliveries.Helped, CityDeliveries.HandsOver));
			Assert.False(CityDeliveries.HandsOver(CityProfessions.Profession.Brewer));
		}

		/// <summary>
		/// Makes a work order for each of a cook's first two foods
		/// </summary>
		/// <param name="kind">What the orders ask for</param>
		/// <param name="cook">The cook's profession</param>
		/// <param name="first">How many of the first food</param>
		/// <param name="second">How many of the second food</param>
		/// <param name="urgent">Whether the second food's order is urgent</param>
		/// <returns>The two orders</returns>
		private static List<CityWorkOrders.Order> OrdersOf(CityWorkOrders.Kind kind, CityProfessions.Profession cook, int first, int second, bool urgent = false)
		{
			string[] items = CityDeliveries.Delivers(cook);
			return(new List<CityWorkOrders.Order>
			{
				new CityWorkOrders.Order { Kind = kind, Item = items[0], Amount = first, Profession = cook },
				new CityWorkOrders.Order { Kind = kind, Item = items[1], Amount = second, Profession = cook, Urgent = urgent }
			});
		}

		/// <summary>
		/// Checks that a household out of a food puts any cook's deliveries ahead of loot and repairs, however few it's
		/// short of
		/// </summary>
		[Fact]
		public void HouseholdOutOfAFoodComesFirst()
		{
			Assert.True(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Deliver, CityProfessions.Profession.Chef, 1, 1, true), CityProfessions.Profession.Chef, false));
			Assert.True(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Deliver, CityProfessions.Profession.Baker, 1, 1, true), CityProfessions.Profession.Baker, false));
		}

		/// <summary>
		/// Checks that with no household out of a food, the Chef's deliveries come first once the households are short of
		/// FirstShort of their foods together, and the Baker's only at the end of work too
		/// </summary>
		[Fact]
		public void ManyShortComeFirst()
		{
			CityProfessions.Profession chef = CityProfessions.Profession.Chef;
			CityProfessions.Profession baker = CityProfessions.Profession.Baker;
			int rest = CityDeliveries.FirstShort - 60;
			Assert.True(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Deliver, chef, 60, rest), chef, false));
			Assert.False(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Deliver, chef, 60, rest - 1), chef, false));
			Assert.False(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Deliver, chef, 60, rest - 1), chef, true));
			Assert.False(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Deliver, baker, 60, rest), baker, false));
			Assert.True(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Deliver, baker, 60, rest), baker, true));
		}

		/// <summary>
		/// Checks that only the cook's own Deliver orders put their deliveries first - not what's still to make, another
		/// cook's deliveries or no orders at all
		/// </summary>
		[Fact]
		public void OnlyTheCooksDeliverOrdersComeFirst()
		{
			CityProfessions.Profession chef = CityProfessions.Profession.Chef;
			Assert.False(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Make, chef, 300, 300, true), chef, true));
			Assert.False(CityDeliveries.ComesFirst(OrdersOf(CityWorkOrders.Kind.Deliver, CityProfessions.Profession.Baker, 300, 300, true), chef, true));
			Assert.False(CityDeliveries.ComesFirst(new List<CityWorkOrders.Order>(), chef, true));
		}

		/// <summary>
		/// Checks that an item goes on a trip when it's due, or when the households are short of it and something else on
		/// the trip is due
		/// </summary>
		/// <param name="due">Whether the item is due</param>
		/// <param name="anyDue">Whether any item is due</param>
		/// <param name="orderOpen">Whether its Deliver order is open</param>
		/// <param name="expected">Whether it goes</param>
		[Theory]
		[InlineData(true, true, false, true)]
		[InlineData(true, true, true, true)]
		[InlineData(false, true, true, true)]
		[InlineData(false, true, false, false)]
		[InlineData(false, false, true, false)]
		[InlineData(false, false, false, false)]
		public void ShortItemsGoAlongOnATrip(bool due, bool anyDue, bool orderOpen, bool expected)
		{
			Assert.Equal(expected, CityDeliveries.GoesAlong(due, anyDue, orderOpen));
		}

		/// <summary>
		/// Checks that a trip gives back the Deliver orders of the items it has no delivery of left, keeping those with
		/// a chest still to get one, in the order it holds them
		/// </summary>
		[Fact]
		public void GivesBackTheItemsDelivered()
		{
			List<string> held = new List<string> { "Bread", "LoxPie", "Cloudberry" };
			Assert.Equal(new List<string> { "LoxPie" }, CityDeliveries.Delivered(held, new List<string> { "Bread", "Cloudberry", "Bread" }));
			Assert.Equal(held, CityDeliveries.Delivered(held, new List<string>()));
			Assert.Empty(CityDeliveries.Delivered(held, new List<string> { "Cloudberry", "LoxPie", "Bread" }));
			Assert.Empty(CityDeliveries.Delivered(new List<string>(), new List<string> { "Bread" }));
		}

		/// <summary>
		/// Checks that the Maintenance Worker, or a viking who took it up for the day, delivers for the cooks only in its
		/// work time, and no other viking does
		/// </summary>
		/// <param name="profession">The viking's profession's name</param>
		/// <param name="dayProfession">The name of the profession it took up for the day</param>
		/// <param name="activity">The name of what its schedule has it doing</param>
		/// <param name="expected">Whether it delivers for the cooks</param>
		[Theory]
		[InlineData("MaintenanceWorker", "None", "Work", true)]
		[InlineData("MaintenanceWorker", "None", "Free", false)]
		[InlineData("Hunter", "MaintenanceWorker", "Work", true)]
		[InlineData("Hunter", "MaintenanceWorker", "Tavern", false)]
		[InlineData("Hunter", "Farmer", "Work", false)]
		[InlineData("Chef", "None", "Work", false)]
		[InlineData("Jarl", "None", "Work", false)]
		public void MaintenanceWorkersAtWorkHelpTheCooks(string profession, string dayProfession, string activity, bool expected)
		{
			CityProfessions.Profession own = (CityProfessions.Profession)System.Enum.Parse(typeof(CityProfessions.Profession), profession);
			CityProfessions.Profession day = (CityProfessions.Profession)System.Enum.Parse(typeof(CityProfessions.Profession), dayProfession);
			CitySchedule.Activity doing = (CitySchedule.Activity)System.Enum.Parse(typeof(CitySchedule.Activity), activity);
			Assert.Equal(expected, CityDeliveries.IsHelper(own, day, doing));
		}

		/// <summary>
		/// Checks that the chest an item is delivered from counts as full once it has room for less than a stack, and
		/// never when there's no such chest
		/// </summary>
		/// <param name="room">How many more of it the chest takes</param>
		/// <param name="maxStack">How many of it make a stack</param>
		/// <param name="expected">Whether it's full</param>
		[Theory]
		[InlineData(0, 10, true)]
		[InlineData(9, 10, true)]
		[InlineData(10, 10, false)]
		[InlineData(75, 10, false)]
		[InlineData(int.MaxValue, 10, false)]
		[InlineData(0, 0, true)]
		public void SourceFillsBelowAStackOfRoom(int room, int maxStack, bool expected)
		{
			Assert.Equal(expected, VillageLife.SourceFilled(room, maxStack));
		}

		/// <summary>
		/// Checks that a chest the Chef fetches for from the farm counts as short below a stack of its item
		/// </summary>
		/// <param name="held">How many of the item the chest holds</param>
		/// <param name="maxStack">How many of it make a stack</param>
		/// <param name="expected">Whether it's short</param>
		[Theory]
		[InlineData(0, 50, true)]
		[InlineData(49, 50, true)]
		[InlineData(50, 50, false)]
		[InlineData(600, 50, false)]
		[InlineData(0, 0, true)]
		[InlineData(1, 0, false)]
		public void FetchShortBelowAStack(int held, int maxStack, bool expected)
		{
			Assert.Equal(expected, VillageLife.FetchShort(held, maxStack));
		}

		/// <summary>
		/// Checks that the farm spares only what its chests hold past the fields' hold-back, less what other vikings carry
		/// toward it
		/// </summary>
		/// <param name="onFarm">How many the farm's chests hold</param>
		/// <param name="fieldHeld">How many the fields hold back</param>
		/// <param name="carried">How many other vikings carry</param>
		/// <param name="expected">How many it spares</param>
		[Theory]
		[InlineData(200, 0, 0, 200)]
		[InlineData(200, 120, 0, 80)]
		[InlineData(100, 120, 0, 0)]
		[InlineData(200, 120, 50, 130)]
		[InlineData(200, 120, 300, 200)]
		[InlineData(100, 400, 393, 93)]
		[InlineData(0, 0, 0, 0)]
		public void FarmSparesPastTheHoldBack(int onFarm, int fieldHeld, int carried, int expected)
		{
			Assert.Equal(expected, VillageLife.FarmSpare(onFarm, fieldHeld, carried));
		}

		/// <summary>
		/// Checks that a deliverer takes what a chest is short of, up to what's left in the chest it's kept in, what it can
		/// carry and what fits in its free slots past the stacks the trip already takes
		/// </summary>
		/// <param name="shortBy">How many the chest is short of</param>
		/// <param name="sourceLeft">How many are left to take</param>
		/// <param name="weightLeft">How much more it can carry</param>
		/// <param name="weight">How much one weighs</param>
		/// <param name="planned">How many the trip already takes</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="slotsLeft">How many free slots it has</param>
		/// <param name="expected">How many it takes</param>
		[Theory]
		[InlineData(40, 200, 300f, 1f, 0, 10, 20, 40)]
		[InlineData(40, 25, 300f, 1f, 0, 10, 20, 25)]
		[InlineData(40, 200, 12.5f, 1f, 0, 10, 20, 12)]
		[InlineData(40, 200, 300f, 1f, 0, 10, 2, 20)]
		[InlineData(40, 200, 300f, 1f, 5, 10, 1, 15)]
		[InlineData(40, 200, 300f, 1f, 10, 10, 0, 0)]
		[InlineData(40, 200, 300f, 0f, 0, 10, 20, 40)]
		[InlineData(-5, 200, 300f, 1f, 0, 10, 20, 0)]
		public void DeliveryTakesTheFewestLimit(int shortBy, int sourceLeft, float weightLeft, float weight, int planned, int maxStack, int slotsLeft, int expected)
		{
			Assert.Equal(expected, VillageLife.DeliveryTake(shortBy, sourceLeft, weightLeft, weight, planned, maxStack, slotsLeft));
		}
	}
}
