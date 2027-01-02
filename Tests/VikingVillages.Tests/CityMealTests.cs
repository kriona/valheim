using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how many crafts of a meal a city's Chef or Baker makes in one go (see VillageLife.CityMealCrafts), and how
	/// much barley or flax goes in a windmill or spinning wheel and whether it's worth a trip (see VillageLife.MillLoad,
	/// MillLoadWorth, MillTripWorth, MillPending, MillHeldTaken and MillLeast), which farm's windmills a round goes
	/// around and what it takes there and back (see MostFlour, FarmSpare, RoundLoad and RoundRoom), when the Baker goes to
	/// the windmills ahead of baking (see BakerMillsFirst), and what the log says of a meal's station that can't be used (see
	/// MealStationMiss and StationUnusableWhy)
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
		/// Checks that a meal passed over is put down to the wood it takes when its station is free, and otherwise to the
		/// station being too far from the cook's own before another viking holding it
		/// </summary>
		/// <param name="free">Whether the meal's station is one it can work at now</param>
		/// <param name="far">Whether the station is too far from its cooking stations</param>
		/// <param name="expected">Why the meal is passed over</param>
		[Theory]
		[InlineData(true, false, "takes wood")]
		[InlineData(false, true, "its station too far from its cooking stations")]
		[InlineData(false, false, "its station held by another viking")]
		public void MealStationMissSaysWhatIsInTheWay(bool free, bool far, string expected)
		{
			Assert.Equal(expected, VillageLife.MealStationMiss(free, far));
		}

		/// <summary>
		/// Checks that a crafting station no viking can use is put down to its fire, its roof or both
		/// </summary>
		/// <param name="roofed">Whether it has the roof and cover it needs</param>
		/// <param name="heated">Whether it has the fire it needs</param>
		/// <param name="expected">Why it can't be used</param>
		[Theory]
		[InlineData(true, false, "not in a burning fire's flames")]
		[InlineData(false, true, "too little roof or cover")]
		[InlineData(false, false, "not in a burning fire's flames, and too little roof or cover")]
		public void StationUnusableWhySaysWhatItLacks(bool roofed, bool heated, string expected)
		{
			Assert.Equal(expected, VillageLife.StationUnusableWhy(roofed, heated));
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
		/// Checks that the chests a city fills with flour and linen thread are ones that keep them - barley flour in a
		/// Plains city, and oat flour and the oats it's ground from in a Deep North city
		/// </summary>
		[Fact]
		public void CityMillChestsKeepWhatsMade()
		{
			Assert.Equal(new[] { "BarleyFlour", "OatFlour", "Oat", "LinenThread" }, VillageLife.CityMillChests.Keys);
			Assert.Equal(new[] { "BarleyFlour" }, VillageLife.MilledIn(CityKind.Plains));
			Assert.Equal(new[] { "BarleyFlour" }, VillageLife.MilledIn(null));
			Assert.Equal(new[] { "OatFlour", "Oat" }, VillageLife.MilledIn(CityKind.DeepNorth));
			foreach (KeyValuePair<string, string[]> made in VillageLife.CityMillChests)
			{
				bool oats = (System.Array.IndexOf(VillageLife.MilledIn(CityKind.DeepNorth), made.Key) >= 0);
				foreach (string role in made.Value)
				{
					Assert.Contains(CityChests.RoleFrom(role, (oats ? CityKind.DeepNorth : CityKind.Plains)), (CityChests.Kept kept) => kept.Item == made.Key);
				}
			}
		}

		/// <summary>
		/// Checks that the room in a city's chests for what it grinds or spins adds up, leaving out a chest that isn't
		/// loaded, and isn't known with none loaded
		/// </summary>
		[Fact]
		public void MillChestRoomAddsUpTheLoadedChests()
		{
			Assert.Equal(1500, VillageLife.MillChestRoom(new[] { 300, 1200 }));
			Assert.Equal(300, VillageLife.MillChestRoom(new[] { 300, int.MaxValue }));
			Assert.Equal(0, VillageLife.MillChestRoom(new[] { 0, 0 }));
			Assert.Equal(int.MaxValue, VillageLife.MillChestRoom(new[] { int.MaxValue, int.MaxValue }));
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

		/// <summary>
		/// Checks that a trip to a windmill is worth it for its load alone, or for a city's Baker for its load and the flour
		/// the windmill holds ground coming to the least a trip fills, but not for a little of either
		/// </summary>
		/// <param name="load">How many it would put in</param>
		/// <param name="needed">How many the chests want ground and have to spare</param>
		/// <param name="held">How much the windmill holds ground that the viking takes out</param>
		/// <param name="least">The least a trip fills</param>
		/// <param name="expected">Whether it's worth it</param>
		[Theory]
		[InlineData(50, 1000, 0, 25, true)]
		[InlineData(3, 1000, 0, 25, false)]
		[InlineData(3, 1000, 30, 25, true)]
		[InlineData(0, 0, 40, 25, true)]
		[InlineData(0, 0, 24, 25, false)]
		[InlineData(10, 1000, 15, 25, true)]
		[InlineData(0, 0, 0, 25, false)]
		public void MillTripWorthCountsTheFlourHeld(int load, int needed, int held, int least, bool expected)
		{
			Assert.Equal(expected, VillageLife.MillTripWorth(load, needed, held, least));
		}

		/// <summary>
		/// Checks that another viking's load bound for a windmill counts against the spare while it's still to be fetched
		/// from the chests, and while it's carried only when what it carries counts as the village's - never what it has
		/// put in, nor what it carries past its load, nor what it won't fetch once it has stopped fetching
		/// </summary>
		/// <param name="load">How many it puts in</param>
		/// <param name="added">How many it has put in</param>
		/// <param name="carried">How many it carries</param>
		/// <param name="fetching">Whether it's still fetching them</param>
		/// <param name="carriedCounts">Whether what it carries counts as the village's</param>
		/// <param name="expected">How many count against the spare</param>
		[Theory]
		[InlineData(50, 0, 0, true, false, 50)]
		[InlineData(50, 0, 20, true, false, 30)]
		[InlineData(50, 0, 20, true, true, 50)]
		[InlineData(50, 0, 50, false, false, 0)]
		[InlineData(50, 0, 50, false, true, 50)]
		[InlineData(50, 30, 20, false, true, 20)]
		[InlineData(50, 50, 0, false, true, 0)]
		[InlineData(50, 0, 80, true, true, 50)]
		[InlineData(50, 0, 10, false, false, 0)]
		public void MillPendingCountsLoadsOnTheirWay(int load, int added, int carried, bool fetching, bool carriedCounts, int expected)
		{
			Assert.Equal(expected, VillageLife.MillPending(load, added, carried, fetching, carriedCounts));
		}

		/// <summary>
		/// Checks that a city's Baker counts no more of the flour a windmill holds ground than the chests want, and none
		/// when they want none
		/// </summary>
		/// <param name="held">How much the windmill holds ground</param>
		/// <param name="wanted">How many more the chests want</param>
		/// <param name="expected">How much counts</param>
		[Theory]
		[InlineData(30, 200, 30)]
		[InlineData(30, 12, 12)]
		[InlineData(30, 0, 0)]
		[InlineData(30, -5, 0)]
		[InlineData(0, 200, 0)]
		public void MillHeldTakenGoesNoFurtherThanTheChestsWant(int held, int wanted, int expected)
		{
			Assert.Equal(expected, VillageLife.MillHeldTaken(held, wanted));
		}

		/// <summary>
		/// Checks that a windmill's flour is worth a trip at half a windmill, or at any at all while the Bakery's flour
		/// chest holds less than a day's baking or less than a stack
		/// </summary>
		/// <param name="maxOre">How much barley the windmill holds</param>
		/// <param name="bakeryFlour">How much flour the Bakery's flour chest holds</param>
		/// <param name="dayNeed">How much flour a day's baking takes</param>
		/// <param name="maxStack">How much flour makes a stack</param>
		/// <param name="expected">The least flour worth a trip</param>
		[Theory]
		[InlineData(50, 400, 120, 50, 25)]
		[InlineData(50, 120, 120, 50, 25)]
		[InlineData(50, 119, 120, 50, 1)]
		[InlineData(50, 9, 120, 50, 1)]
		[InlineData(50, 60, 0, 50, 25)]
		[InlineData(50, 49, 0, 50, 1)]
		[InlineData(50, 49, 30, 50, 1)]
		[InlineData(50, 0, 0, 0, 25)]
		[InlineData(1, 400, 120, 50, 1)]
		public void MillLeastDropsWhileTheBakeryIsShort(int maxOre, int bakeryFlour, int dayNeed, int maxStack, int expected)
		{
			Assert.Equal(expected, VillageLife.MillLeast(maxOre, bakeryFlour, dayNeed, maxStack));
		}

		/// <summary>
		/// Checks that the least a trip takes is described with what decided it - the Bakery's flour chest below a day's
		/// baking or a stack, or at or above both, at half a windmill
		/// </summary>
		[Fact]
		public void MillLeastDescribesWhatDecidedIt()
		{
			Assert.Equal("a trip takes at least 1, the Bakery's flour chest holding 9, below the larger of a day's baking of 120 and a stack of 50", VillageLife.DescribeMillLeast(1, 9, 120, 50));
			Assert.Equal("a trip takes at least 25, half a windmill, the Bakery's flour chest holding 400, at or above both a day's baking of 120 and a stack of 50", VillageLife.DescribeMillLeast(25, 400, 120, 50));
			Assert.Equal("a trip takes at least 1, the Bakery's flour chest holding 30, below the larger of a day's baking not known and a stack of 50", VillageLife.DescribeMillLeast(1, 30, 0, 50));
		}

		/// <summary>
		/// Checks that a round goes around the farm whose windmills hold the most flour, the first of those alike, and
		/// none when no farm's hold enough, or any
		/// </summary>
		/// <param name="first">How much flour the first farm's windmills hold</param>
		/// <param name="second">How much the second's hold</param>
		/// <param name="least">The least that's worth going for</param>
		/// <param name="expected">The farm's index, or -1</param>
		[Theory]
		[InlineData(40, 90, 10, 1)]
		[InlineData(90, 40, 10, 0)]
		[InlineData(50, 50, 10, 0)]
		[InlineData(9, 10, 10, 1)]
		[InlineData(9, 9, 10, -1)]
		[InlineData(0, 0, 0, -1)]
		[InlineData(0, 1, 0, 1)]
		public void MostFlourPicksTheFarm(int first, int second, int least, int expected)
		{
			Assert.Equal(expected, VillageLife.MostFlour(new List<int> { first, second }, least));
		}

		/// <summary>
		/// Checks that there's no farm to go around in a city without any
		/// </summary>
		[Fact]
		public void MostFlourFindsNoneWithNoFarms()
		{
			Assert.Equal(-1, VillageLife.MostFlour(new List<int>(), 1));
		}

		/// <summary>
		/// Checks that a farm spares only the barley past its share of what the fields hold back and what others are
		/// taking from it, and never more than the whole city can spare
		/// </summary>
		/// <param name="held">How much its chests hold</param>
		/// <param name="fieldHeld">How much the fields of all the farms hold back</param>
		/// <param name="farms">How many farms share that</param>
		/// <param name="pending">How much others are taking from it</param>
		/// <param name="citySpare">How much the whole city can spare</param>
		/// <param name="expected">How much it spares</param>
		[Theory]
		[InlineData(600, 882, 2, 0, 500, 159)]
		[InlineData(600, 882, 2, 100, 500, 59)]
		[InlineData(600, 882, 2, 0, 18, 18)]
		[InlineData(600, 882, 2, 0, -50, 0)]
		[InlineData(441, 882, 2, 0, 500, 0)]
		[InlineData(300, 882, 2, 0, 500, 0)]
		[InlineData(442, 881, 2, 0, 500, 1)]
		[InlineData(200, 0, 1, 50, 500, 150)]
		[InlineData(600, 500, 0, 0, 500, 100)]
		public void FarmSpareKeepsWhatTheFieldsHoldBack(int held, int fieldHeld, int farms, int pending, int citySpare, int expected)
		{
			Assert.Equal(expected, VillageLife.FarmSpare(held, fieldHeld, farms, pending, citySpare));
		}

		/// <summary>
		/// Checks that a round takes along as much barley as its windmills have room for and can be spared, no more than
		/// half of what the viking can carry, and none when that's less than a trip fills
		/// </summary>
		/// <param name="room">How much barley the windmills have room for</param>
		/// <param name="needed">How much is wanted ground and can be spared</param>
		/// <param name="carryRoom">How much the viking has room to carry</param>
		/// <param name="least">The least a trip fills</param>
		/// <param name="expected">How much it takes</param>
		[Theory]
		[InlineData(250, 700, 1000, 25, 250)]
		[InlineData(250, 80, 1000, 25, 80)]
		[InlineData(250, 700, 300, 25, 150)]
		[InlineData(25, 700, 1000, 25, 25)]
		[InlineData(24, 700, 1000, 25, 0)]
		[InlineData(250, 0, 1000, 25, 0)]
		[InlineData(0, 0, 0, 0, 0)]
		public void RoundLoadLeavesRoomForFlour(int room, int needed, int carryRoom, int least, int expected)
		{
			Assert.Equal(expected, VillageLife.RoundLoad(room, needed, carryRoom, least));
		}

		/// <summary>
		/// Checks that a round brings home no more flour than the chest has room for past what's carried, or than the
		/// viking has room to carry
		/// </summary>
		/// <param name="chestRoom">How much more the chest takes</param>
		/// <param name="carried">How much the viking carries</param>
		/// <param name="packRoom">How much more it has room to carry</param>
		/// <param name="expected">How much more it can bring</param>
		[Theory]
		[InlineData(1200, 100, 400, 400)]
		[InlineData(150, 100, 400, 50)]
		[InlineData(100, 100, 400, 0)]
		[InlineData(1200, 100, 0, 0)]
		[InlineData(int.MaxValue, 100, 400, 400)]
		public void RoundRoomIsTheFewestLimit(int chestRoom, int carried, int packRoom, int expected)
		{
			Assert.Equal(expected, VillageLife.RoundRoom(chestRoom, carried, packRoom));
		}

		/// <summary>
		/// Checks that a city's Baker goes to the windmills ahead of baking only with less flour than a craft of bread
		/// dough takes while the Bakery's flour chest has room and is loaded, and not before the recipe is known
		/// </summary>
		/// <param name="flour">How much flour the chests hold</param>
		/// <param name="perCraft">How much flour a craft of bread dough takes</param>
		/// <param name="room">How much more flour the Bakery's flour chest takes</param>
		/// <param name="expected">Whether the Baker goes</param>
		[Theory]
		[InlineData(0, 10, 1200, true)]
		[InlineData(9, 10, 1200, true)]
		[InlineData(10, 10, 1190, false)]
		[InlineData(40, 10, 1160, false)]
		[InlineData(5, 10, 0, false)]
		[InlineData(5, 10, int.MaxValue, false)]
		[InlineData(5, 0, 1200, false)]
		public void BakerMillsFirstWithTooLittleFlourForADough(int flour, int perCraft, int room, bool expected)
		{
			Assert.Equal(expected, VillageLife.BakerMillsFirst(flour, perCraft, room));
		}
	}
}
