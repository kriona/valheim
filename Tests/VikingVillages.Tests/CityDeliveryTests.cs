using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's deliveries of food and mead (see VillageLife.FindDeliveryWork) - when a chest they're delivered
	/// from counts as full, how much a deliverer takes for each chest on a trip, and when a chest the Chef fetches for
	/// from the farm counts as short
	/// </summary>
	public class CityDeliveryTests
	{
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
