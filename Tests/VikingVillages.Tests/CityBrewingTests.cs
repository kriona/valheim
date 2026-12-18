using System.Linq;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the 2-day rotation of a city's Brewery fermenters (see CityBrewing)
	/// </summary>
	public class CityBrewingTests
	{
		/// <summary>
		/// Checks that a new city's fermenters start in 2 pairs a day apart, each with a healing and a stamina mead base
		/// </summary>
		[Fact]
		public void StartsPairsADayApart()
		{
			Assert.Equal("MeadBaseHealthMedium", CityBrewing.StartBase(0));
			Assert.Equal("MeadBaseStaminaMedium", CityBrewing.StartBase(1));
			Assert.Equal("MeadBaseHealthMedium", CityBrewing.StartBase(2));
			Assert.Equal(0f, CityBrewing.StartAge(0));
			Assert.Equal(0f, CityBrewing.StartAge(1));
			Assert.Equal(CityBrewing.DayLength, CityBrewing.StartAge(2));
			Assert.Equal(CityBrewing.DayLength, CityBrewing.StartAge(3));
		}

		/// <summary>
		/// Checks that a fermenter is set as long ago as its age, but never before the start of the game's clock, where
		/// the game would throw turning the time into a DateTime, nor at 0, which it reads as empty
		/// </summary>
		[Fact]
		public void SetsNoEarlierThanTheClock()
		{
			long early = NetTime.Ticks(1000f);
			Assert.Equal(early, CityBrewing.StartedAt(early, 0));
			Assert.Equal(1L, CityBrewing.StartedAt(early, 2));
			// A new world's clock starts at 2040 seconds
			long start = NetTime.Ticks(2040f);
			Assert.Equal(start - NetTime.Ticks(CityBrewing.DayLength), CityBrewing.StartedAt(start, 2));
		}

		/// <summary>
		/// Checks that each pair is set on alternate days - the first on the day the city is built, the second the day
		/// before - so 2 are set each day
		/// </summary>
		[Fact]
		public void AlternatesDays()
		{
			int first = CityBrewing.DaysFor(0, 7);
			int second = CityBrewing.DaysFor(2, 7);
			Assert.NotEqual(first, second);
			Assert.True(CityBrewing.SetsOn(first, 7));
			Assert.False(CityBrewing.SetsOn(first, 8));
			Assert.True(CityBrewing.SetsOn(first, 9));
			Assert.True(CityBrewing.SetsOn(second, 8));
			Assert.False(CityBrewing.SetsOn(second, 7));
			Assert.True(CityBrewing.SetsOn(0, 7));
		}

		/// <summary>
		/// Checks that the Brewery's blueprint numbers its 4 fermenters for the rotation, and the Tavern's none
		/// </summary>
		[Fact]
		public void NumbersBreweryFermenters()
		{
			Assert.Equal(new[] { 0, 1, 2, 3 }, CityBrewing.FermentersOf(CityLayoutTests.Design("Brewery")).Values.OrderBy((int place) => place).ToArray());
			Assert.Empty(CityBrewing.FermentersOf(CityLayoutTests.Design("Tavern")));
		}

		/// <summary>
		/// Checks that the next mead base is the one a chest holds whose mead has the most room left once what's
		/// fermenting is counted - the other when the roomiest's base isn't held - and none when both are full or neither
		/// is held
		/// </summary>
		[Fact]
		public void BrewsMeadWithMostRoom()
		{
			bool[] both = { true, true };
			Assert.Equal(0, CityBrewing.BrewNext(new[] { 60, 40 }, new[] { 0, 0 }, both));
			Assert.Equal(1, CityBrewing.BrewNext(new[] { 60, 40 }, new[] { 30, 0 }, both));
			Assert.Equal(-1, CityBrewing.BrewNext(new[] { 6, 6 }, new[] { 6, 6 }, both));
			Assert.Equal(1, CityBrewing.BrewNext(new[] { 60, 40 }, new[] { 0, 0 }, new[] { false, true }));
			Assert.Equal(-1, CityBrewing.BrewNext(new[] { 60, 6 }, new[] { 0, 6 }, new[] { false, true }));
			Assert.Equal(-1, CityBrewing.BrewNext(new[] { 60, 40 }, new[] { 0, 0 }, new[] { false, false }));
		}

		/// <summary>
		/// Checks that the Brewer keeps 2 of each mead base made ahead, and stops when the bases already made would fill
		/// their mead's room
		/// </summary>
		[Fact]
		public void KeepsBasesAhead()
		{
			Assert.True(CityBrewing.BaseWanted(0, 60, 6));
			Assert.True(CityBrewing.BaseWanted(1, 60, 6));
			Assert.False(CityBrewing.BaseWanted(2, 60, 6));
			Assert.False(CityBrewing.BaseWanted(1, 6, 6));
			Assert.False(CityBrewing.BaseWanted(0, 0, 6));
		}

		/// <summary>
		/// Checks that the Brewer goes round the beehives once one is ripe, once they hold a honey each on average, or once
		/// the chests run low on honey and the hives hold enough to be worth the walk - a ripe hive named first
		/// </summary>
		[Fact]
		public void GoesRoundTheHivesWhenDue()
		{
			Assert.Equal(VillageLife.HoneyDue.Ripe, VillageLife.HoneyRoundDue(true, 500, 4, 20));
			Assert.Equal(VillageLife.HoneyDue.Ripe, VillageLife.HoneyRoundDue(true, 0, 40, 20));
			Assert.Equal(VillageLife.HoneyDue.Plenty, VillageLife.HoneyRoundDue(false, 500, 20, 20));
			Assert.Equal(VillageLife.HoneyDue.None, VillageLife.HoneyRoundDue(false, 500, 19, 20));
			Assert.Equal(VillageLife.HoneyDue.Low, VillageLife.HoneyRoundDue(false, VillageLife.HoneyLow - 1, VillageLife.HoneyRoundLeast, 20));
			Assert.Equal(VillageLife.HoneyDue.None, VillageLife.HoneyRoundDue(false, VillageLife.HoneyLow - 1, VillageLife.HoneyRoundLeast - 1, 20));
			Assert.Equal(VillageLife.HoneyDue.None, VillageLife.HoneyRoundDue(false, VillageLife.HoneyLow, 19, 20));
			Assert.Equal(VillageLife.HoneyDue.None, VillageLife.HoneyRoundDue(false, 500, 0, 0));
		}

		/// <summary>
		/// Checks that a beehive is ripe one honey short of full, and at least at 1
		/// </summary>
		[Fact]
		public void RipensOneShortOfFull()
		{
			Assert.Equal(3, VillageLife.RipeAt(4));
			Assert.Equal(1, VillageLife.RipeAt(2));
			Assert.Equal(1, VillageLife.RipeAt(1));
		}

		/// <summary>
		/// Checks that a round takes a ripe beehive before one that isn't, however far, and otherwise the nearer - and
		/// any hive when none was found yet
		/// </summary>
		[Fact]
		public void TakesRipeHivesFirst()
		{
			Assert.True(VillageLife.TakenBefore(true, 150f, false, 5f));
			Assert.False(VillageLife.TakenBefore(false, 5f, true, 150f));
			Assert.True(VillageLife.TakenBefore(false, 5f, false, 20f));
			Assert.False(VillageLife.TakenBefore(true, 20f, true, 5f));
			Assert.True(VillageLife.TakenBefore(false, 150f, false, float.MaxValue));
			Assert.True(VillageLife.TakenBefore(false, 150f, true, float.MaxValue));
		}
	}
}
