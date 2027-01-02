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
			Assert.Equal("MeadBaseHealthMedium", CityBrewing.StartBase(0, CityKind.Plains));
			Assert.Equal("MeadBaseStaminaMedium", CityBrewing.StartBase(1, CityKind.Plains));
			Assert.Equal("MeadBaseHealthMedium", CityBrewing.StartBase(2, CityKind.Plains));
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
		/// Checks that the next mead base is the one a chest holds whose mead has the largest share of its place left to
		/// fill once what's fermenting is counted - the other when that one's base isn't held - and none when neither has
		/// room for all a base makes or neither is held
		/// </summary>
		[Fact]
		public void BrewsMeadWithMostRoom()
		{
			bool[] both = { true, true };
			int[] six = { 6, 6 };
			int[] kept = { 110, 110 };
			Assert.Equal(0, CityBrewing.BrewNext(new[] { 60, 40 }, kept, new[] { 0, 0 }, both, six));
			Assert.Equal(1, CityBrewing.BrewNext(new[] { 60, 40 }, kept, new[] { 30, 0 }, both, six));
			Assert.Equal(-1, CityBrewing.BrewNext(new[] { 6, 6 }, kept, new[] { 6, 6 }, both, six));
			Assert.Equal(1, CityBrewing.BrewNext(new[] { 60, 40 }, kept, new[] { 0, 0 }, new[] { false, true }, six));
			Assert.Equal(-1, CityBrewing.BrewNext(new[] { 60, 6 }, kept, new[] { 0, 6 }, new[] { false, true }, six));
			Assert.Equal(-1, CityBrewing.BrewNext(new[] { 60, 40 }, kept, new[] { 0, 0 }, new[] { false, false }, six));
			Assert.Equal(-1, CityBrewing.BrewNext(new[] { 5, 11 }, kept, new[] { 0, 6 }, both, six));
			Assert.Equal(1, CityBrewing.BrewNext(new[] { 5, 12 }, kept, new[] { 0, 6 }, both, six));
			Assert.Equal(0, CityBrewing.BrewNext(new[] { int.MaxValue, 40 }, kept, new[] { 6, 0 }, both, six));
		}

		/// <summary>
		/// Checks that the poison resistance mead, kept in small numbers, has its turn by its share left to fill - ahead of
		/// meads with more room but fuller chests, and after them once it's the fuller
		/// </summary>
		[Fact]
		public void BrewsPoisonMeadByItsShare()
		{
			bool[] all = { true, true, true };
			int[] six = { 6, 6, 6 };
			int[] kept = { 110, 110, CityBrewing.PoisonMeadKept };
			Assert.Equal(2, CityBrewing.BrewNext(new[] { 40, 50, 10 }, kept, new[] { 0, 0, 0 }, all, six));
			Assert.Equal(1, CityBrewing.BrewNext(new[] { 40, 50, 8 }, kept, new[] { 0, 0, 0 }, all, six));
			Assert.Equal(1, CityBrewing.BrewNext(new[] { 40, 50, 10 }, kept, new[] { 0, 0, 6 }, all, six));
			Assert.Equal(CityBrewing.Bases.Length, CityBrewing.Meads.Length);
			Assert.Equal(CityBrewing.PoisonMead, CityBrewing.Meads[2]);
		}

		/// <summary>
		/// Checks that the Brewer keeps 2 of each mead base made ahead, and makes none for an order smaller than what a
		/// base makes
		/// </summary>
		[Fact]
		public void KeepsBasesAhead()
		{
			Assert.True(CityBrewing.BaseWanted(0, 60, 6));
			Assert.True(CityBrewing.BaseWanted(1, 6, 6));
			Assert.False(CityBrewing.BaseWanted(2, 60, 6));
			Assert.False(CityBrewing.BaseWanted(0, 5, 6));
			Assert.False(CityBrewing.BaseWanted(0, 0, 6));
			Assert.True(CityBrewing.BaseWanted(0, int.MaxValue, 6));
		}

		/// <summary>
		/// Checks that a mead's room is less what's fermenting and what its bases make, and stays unknown when it is
		/// </summary>
		[Fact]
		public void LeavesRoomForWhatsBrewing()
		{
			Assert.Equal(42, CityBrewing.RoomLeft(60, 6, 2, 6));
			Assert.Equal(-6, CityBrewing.RoomLeft(6, 12, 0, 6));
			Assert.Equal(int.MaxValue, CityBrewing.RoomLeft(int.MaxValue, 12, 2, 6));
		}

		/// <summary>
		/// Checks that each mead under way is counted once - its bases wherever they are and its fermenters as what they
		/// make, and the meads to be put away or lying about - leaving out those the vikings carry to drink
		/// </summary>
		[Fact]
		public void CountsMeadsUnderWayOnce()
		{
			CityLedger ledger = new CityLedger();
			ledger.Stored["MeadBaseHealthMedium"] = 1;
			ledger.Carried["MeadBaseHealthMedium"] = 1;
			ledger.Stored["MeadHealthMedium"] = 40;
			ledger.Carried["MeadHealthMedium"] = 130;
			ledger.Lying["MeadHealthMedium"] = 2;
			CityBrewing.CountUnderWay(ledger, new[] { 12, 0, 0, 0 }, new[] { 4, 0, 0, 0 }, new[] { 6, 6, 6, 6 });
			Assert.Equal(24, CityLedger.Get(ledger.Brewing, "MeadHealthMedium"));
			Assert.Equal(6, CityLedger.Get(ledger.Coming, "MeadHealthMedium"));
			Assert.Empty(ledger.OnTheWay);
			Assert.False(ledger.Brewing.ContainsKey("MeadStaminaMedium"));
			Assert.False(ledger.Coming.ContainsKey("MeadStaminaMedium"));
		}

		/// <summary>
		/// Checks that a Brewer going by the city's orders, with meads delivered and a quest's meads coming home, never
		/// has more meads made and under way than the chest holds, and fills it to within a base's worth
		/// </summary>
		[Fact]
		public void BrewsUntilTheChestIsFull()
		{
			int[] size = { 110, 110, CityBrewing.PoisonMeadKept };
			int[] perBase = { 6, 6, 6, 6 };
			int[] stored = { 10, 10, 10 };
			int[] fermenting = { 6, 6, 0, 0 };
			int[] bases = { 0, 0, 0 };
			int[] onTheWay = { 7, 0, 0 };
			int[] room = new int[3];
			for (int day = 0; day < 60; day++)
			{
				if (day == 30)
				{
					stored[0] -= 20;
				}
				for (int step = 0; step < 4; step++)
				{
					CityLedger ledger = new CityLedger();
					for (int i = 0; i < 3; i++)
					{
						ledger.Room[CityBrewing.Meads[i]] = size[i] - stored[i];
						ledger.Stored[CityBrewing.Bases[i]] = bases[i];
						ledger.OnTheWay[CityBrewing.Meads[i]] = onTheWay[i];
					}
					CityBrewing.CountUnderWay(ledger, fermenting, new[] { 0, 0, 0, 0 }, perBase);
					for (int i = 0; i < 3; i++)
					{
						room[i] = CityWorkOrders.FillRoom(ledger, CityBrewing.Meads[i], size[i] - stored[i]);
						int left = CityBrewing.RoomLeft(room[i], fermenting[i], bases[i], 6);
						if (CityBrewing.BaseWanted(bases[i], CityWorkOrders.MakeRoom(ledger, CityBrewing.Meads[i], left), 6))
						{
							bases[i]++;
						}
					}
					int brew = ((step < 2) ? CityBrewing.BrewNext(room, size, fermenting, new[] { bases[0] > 0, bases[1] > 0, bases[2] > 0 }, perBase) : -1);
					if (brew >= 0)
					{
						bases[brew]--;
						fermenting[brew] += 6;
					}
				}
				for (int i = 0; i < 3; i++)
				{
					Assert.True(stored[i] + fermenting[i] + bases[i] * 6 + onTheWay[i] <= size[i]);
					stored[i] += fermenting[i] + ((day == 5) ? onTheWay[i] : 0);
					fermenting[i] = 0;
					onTheWay[i] = ((day >= 5) ? 0 : onTheWay[i]);
				}
			}
			for (int i = 0; i < 3; i++)
			{
				Assert.InRange(stored[i], size[i] - 5, size[i]);
			}
		}

		/// <summary>
		/// Checks that the Brewer waits by a tapped fermenter until its meads have poured and none is left to pick up, and
		/// never past the longest wait
		/// </summary>
		[Fact]
		public void WaitsForTheMeadsToPour()
		{
			// Tapped at 0, pouring at 2.5, waiting until 12.5 at most
			Assert.False(CityBrewing.DonePouring(0f, 2.5f, 12.5f, false, false));
			Assert.False(CityBrewing.DonePouring(1f, 2.5f, 12.5f, true, false));
			Assert.False(CityBrewing.DonePouring(2.5f, 2.5f, 12.5f, false, false));
			Assert.False(CityBrewing.DonePouring(3f, 2.5f, 12.5f, true, true));
			Assert.True(CityBrewing.DonePouring(4.5f, 2.5f, 12.5f, true, false));
			Assert.False(CityBrewing.DonePouring(12.4f, 2.5f, 12.5f, false, false));
			Assert.True(CityBrewing.DonePouring(12.5f, 2.5f, 12.5f, false, false));
			Assert.True(CityBrewing.DonePouring(12.5f, 2.5f, 12.5f, true, true));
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
		/// Checks that a beehive is ripe one honey short of full, two short on the Harvest Festival's day, and at least
		/// at 1
		/// </summary>
		[Fact]
		public void RipensShortOfFull()
		{
			Assert.Equal(3, VillageLife.RipeAt(4, false));
			Assert.Equal(1, VillageLife.RipeAt(2, false));
			Assert.Equal(1, VillageLife.RipeAt(1, false));
			Assert.Equal(2, VillageLife.RipeAt(4, true));
			Assert.Equal(1, VillageLife.RipeAt(2, true));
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
