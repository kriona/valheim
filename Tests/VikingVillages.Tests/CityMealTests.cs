using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how many crafts of a meal a city's Chef or Baker makes in one go (see VillageLife.CityMealCrafts), and how
	/// much barley or flax goes in a windmill or spinning wheel and whether it's worth a trip (see VillageLife.MillLoad
	/// and MillLoadWorth)
	/// </summary>
	public class CityMealTests
	{
		/// <summary>
		/// Checks that the chests hold enough of an ingredient for as many whole crafts as are left once the fields have
		/// what they hold back, none when they hold no more than that, and any number of an ingredient a craft takes none of
		/// </summary>
		/// <param name="stored">How many the chests hold</param>
		/// <param name="held">How many the fields hold back</param>
		/// <param name="perCraft">How many a craft takes</param>
		/// <param name="expected">How many crafts</param>
		[Theory]
		[InlineData(900, 125, 3, 258)]
		[InlineData(130, 125, 3, 1)]
		[InlineData(127, 125, 3, 0)]
		[InlineData(100, 125, 3, 0)]
		[InlineData(30, 0, 3, 10)]
		[InlineData(5, 0, 0, int.MaxValue)]
		public void SpareCraftsLeaveTheFieldsTheirShare(int stored, int held, int perCraft, int expected)
		{
			Assert.Equal(expected, VillageLife.SpareCrafts(stored, held, perCraft));
		}

		/// <summary>
		/// Checks that a batch is the fewest of the most in one go, what the food's chest has room for, what the chests
		/// hold the ingredients for and what the viking can carry of them - and always at least one
		/// </summary>
		/// <param name="sourceRoom">How many more of the food its chest takes</param>
		/// <param name="batch">How many of the meal a craft makes</param>
		/// <param name="spareCrafts">How many crafts the chests hold the ingredients for</param>
		/// <param name="weightRoom">How much more weight the viking can carry</param>
		/// <param name="craftWeight">How much the ingredients of a craft weigh</param>
		/// <param name="expected">How many crafts</param>
		[Theory]
		[InlineData(75, 1, 258, 300f, 3f, 10)]
		[InlineData(4, 1, 258, 300f, 3f, 4)]
		[InlineData(5, 2, 258, 300f, 3f, 2)]
		[InlineData(1, 2, 258, 300f, 3f, 1)]
		[InlineData(75, 1, 3, 300f, 3f, 3)]
		[InlineData(75, 1, 258, 7f, 3f, 2)]
		[InlineData(75, 1, 258, 1f, 3f, 1)]
		[InlineData(75, 1, 0, 300f, 3f, 1)]
		[InlineData(int.MaxValue, 1, 258, 300f, 3f, 10)]
		[InlineData(75, 1, 258, 0f, 0f, 10)]
		public void CityMealCraftsTakeTheFewestLimit(int sourceRoom, int batch, int spareCrafts, float weightRoom, float craftWeight, int expected)
		{
			Assert.Equal(expected, VillageLife.CityMealCrafts(sourceRoom, batch, spareCrafts, weightRoom, craftWeight, VillageLife.CityMealCraftsMost));
		}

		/// <summary>
		/// Checks that a viking fetching a meal's makings waits by a chest holding them that another has open until it
		/// has waited MealBusyWait in all, and never when no such chest is found
		/// </summary>
		/// <param name="busyFound">Whether a chest holding the ingredient is open by another</param>
		/// <param name="waited">How long it has waited in the job, in seconds</param>
		/// <param name="expected">Whether it waits</param>
		[Theory]
		[InlineData(true, 0f, true)]
		[InlineData(true, 19.9f, true)]
		[InlineData(true, 20f, false)]
		[InlineData(true, 45f, false)]
		[InlineData(false, 0f, false)]
		public void MealWaitsForBusyChestUpToItsLimit(bool busyFound, float waited, bool expected)
		{
			Assert.Equal(expected, VillageLife.MealWaitsForBusyChest(busyFound, waited));
		}

		/// <summary>
		/// Checks that a windmill or spinning wheel is loaded with what the chests want past what the village's stations of
		/// its kind have queued between them, no more than the chests spare beyond the fields' share and no more than it
		/// has room for - a city's flour chest wanting far more than a village's MillKeep - and never less than none
		/// </summary>
		/// <param name="wanted">How many more the chests want</param>
		/// <param name="queued">How many the stations of the kind have queued between them</param>
		/// <param name="spare">How many the chests spare</param>
		/// <param name="stationRoom">How many more the station holds</param>
		/// <param name="expected">How many it puts in</param>
		[Theory]
		[InlineData(VillageLife.MillKeep, 0, 1000, 50, VillageLife.MillKeep)]
		[InlineData(VillageLife.MillKeep, 15, 1000, 35, 5)]
		[InlineData(1150, 10, 1000, 40, 40)]
		[InlineData(1150, 300, 1000, 50, 50)]
		[InlineData(400, 380, 1000, 50, 20)]
		[InlineData(400, 450, 1000, 50, 0)]
		[InlineData(1150, 0, 12, 50, 12)]
		[InlineData(1150, 0, -30, 50, 0)]
		[InlineData(5, 10, 1000, 40, 0)]
		[InlineData(-20, 0, 1000, 50, 0)]
		public void MillLoadTakesTheFewestLimit(int wanted, int queued, int spare, int stationRoom, int expected)
		{
			Assert.Equal(expected, VillageLife.MillLoad(wanted, queued, spare, stationRoom));
		}

		/// <summary>
		/// Checks that a trip to a windmill or spinning wheel is worth it with a load of at least the least a trip fills,
		/// or with all the chests want or spare, and never with nothing to put in - so a windmill nearly full isn't topped
		/// up a few barley at a time while the chests want far more
		/// </summary>
		/// <param name="load">How many it would put in</param>
		/// <param name="needed">How many the chests want and spare</param>
		/// <param name="least">The least a trip fills</param>
		/// <param name="expected">Whether it's worth a trip</param>
		[Theory]
		[InlineData(50, 1000, 25, true)]
		[InlineData(25, 1000, 25, true)]
		[InlineData(3, 1000, 25, false)]
		[InlineData(24, 1000, 25, false)]
		[InlineData(5, 5, 25, true)]
		[InlineData(12, 12, 20, true)]
		[InlineData(0, 0, 25, false)]
		[InlineData(0, 1000, 25, false)]
		public void MillLoadWorthTakesAFullEnoughLoad(int load, int needed, int least, bool expected)
		{
			Assert.Equal(expected, VillageLife.MillLoadWorth(load, needed, least));
		}
	}
}
