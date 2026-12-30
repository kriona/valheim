using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how much sap a harbor's extractors draw from their roots, when they're moved to new ones and what a trip
	/// takes out of them (see SapExtractors)
	/// </summary>
	public class SapExtractorsTests
	{
		/// <summary>
		/// How long a game day is, in seconds
		/// </summary>
		private const float Day = 1800f;

		/// <summary>
		/// Empties a new harbor's extractors every few days
		/// </summary>
		/// <param name="every">How many days apart the trips are</param>
		/// <param name="trips">How many trips</param>
		/// <param name="moves">Set to how many times an extractor was moved</param>
		/// <returns>How much sap the trips brought home, but for the first, which finds the extractors full</returns>
		private static int Collect(int every, int trips, out int moves)
		{
			SapExtractors extractors = new SapExtractors(0L);
			moves = 0;
			int brought = 0;
			for (int i = 0; i <= trips; i++)
			{
				extractors.RunTo(NetTime.Ticks(i * every * Day));
				int taken = extractors.Take(int.MaxValue);
				brought += ((i > 0) ? taken : 0);
				moves += extractors.Move(Day);
			}
			return(brought);
		}

		/// <summary>
		/// Checks that a new harbor's extractors hold a whole trip's sap, and that an emptied one draws 1 a minute until
		/// it's full
		/// </summary>
		[Fact]
		public void FillsOneAMinute()
		{
			SapExtractors extractors = new SapExtractors(0L);
			Assert.Equal(100, SapExtractors.TripHaul);
			Assert.Equal(SapExtractors.TripHaul, extractors.Ready);
			Assert.Equal(SapExtractors.TripHaul, extractors.Take(int.MaxValue));
			Assert.Equal(0, extractors.Ready);
			extractors.RunTo(NetTime.Ticks(185f));
			Assert.Equal(3 * SapExtractors.Count, extractors.Ready);
			extractors.RunTo(NetTime.Ticks(Day));
			Assert.Equal(SapExtractors.TripHaul, extractors.Ready);
		}

		/// <summary>
		/// Checks that every trip a day or more apart finds the extractors full, since those on roots that have run low
		/// were moved
		/// </summary>
		/// <param name="every">How many days apart the trips are</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void EveryTripFindsThemFull(int every)
		{
			Assert.Equal(30 * SapExtractors.TripHaul, Collect(every, 30, out _));
		}

		/// <summary>
		/// Checks that extractors emptied every day are each moved about every 9 days, every 2 days hardly ever, and every
		/// 3 days never, as their roots grow back what was drawn
		/// </summary>
		[Fact]
		public void MovesThemAsTheirRootsRunLow()
		{
			Collect(1, 90, out int daily);
			Assert.InRange(daily / (float)SapExtractors.Count, 90 / 10f, 90 / 8f);
			Collect(2, 45, out int second);
			Assert.InRange(second / (float)SapExtractors.Count, 0f, 2f);
			Collect(3, 30, out int third);
			Assert.Equal(0, third);
		}

		/// <summary>
		/// Checks that an extractor on a root that has run low, and wasn't moved, draws only what the root has, which
		/// always keeps some
		/// </summary>
		[Fact]
		public void DrawsOnlyWhatTheRootHas()
		{
			SapExtractors extractors = new SapExtractors(0L);
			int last = 0;
			for (int day = 0; day < 40; day++)
			{
				extractors.RunTo(NetTime.Ticks(day * Day));
				last = extractors.Take(int.MaxValue);
			}
			Assert.InRange(last, 4 * SapExtractors.Count, 5 * SapExtractors.Count);
		}

		/// <summary>
		/// Checks that a trip that can't carry it all leaves the rest in the extractors, and that one still holding sap
		/// stays where it is
		/// </summary>
		[Fact]
		public void LeavesWhatCantBeCarried()
		{
			SapExtractors extractors = new SapExtractors(0L);
			Assert.Equal(35, extractors.Take(35));
			Assert.Equal(65, extractors.Ready);
			Assert.Equal(0, extractors.Take(-5));
			Assert.Equal(65, extractors.Take(100));
			Assert.Equal(0, extractors.Move(Day));
		}

		/// <summary>
		/// Checks that what the extractors give is worked back from what a trip brings home at the world's resource rate
		/// </summary>
		/// <param name="brought">What the trip brings home</param>
		/// <param name="scaled">What all the extractors hold would bring home</param>
		/// <param name="expected">How much they give, of 100</param>
		[Theory]
		[InlineData(100, 100, 100)]
		[InlineData(50, 100, 50)]
		[InlineData(0, 100, 0)]
		[InlineData(200, 200, 100)]
		[InlineData(75, 150, 50)]
		[InlineData(50, 50, 100)]
		public void GivesByTheResourceRate(int brought, int scaled, int expected)
		{
			Assert.Equal(expected, SapExtractors.GivenFor(brought, 100, scaled));
		}

		/// <summary>
		/// Checks that sap comes from its quest in the Mistlands, that only a harbor, with its extractors, can go on it,
		/// and that it goes on foot
		/// </summary>
		[Fact]
		public void OnlyAHarborCollectsSap()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			ResourceSource source = Assert.Single(book.SourcesOf(SapExtractors.Sap), (ResourceSource found) => found.Quest == QuestKind.CollectSap);
			QuestRule rule = book.RuleOf(QuestKind.CollectSap);
			Assert.Equal(ResourceBook.Mistlands, rule.MinBiome);
			Assert.Equal(ResourceBook.Mistlands, QuestTargets.BiomeOf(QuestKind.CollectSap, SapExtractors.Sap, ResourceBook.Mistlands));
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.Mistlands };
			Assert.Equal(SapExtractors.Station, holdings.LacksStation(rule, source, SapExtractors.Sap));
			holdings.AddStation(SapExtractors.Station, 1);
			Assert.Null(holdings.LacksStation(rule, source, SapExtractors.Sap));
			Assert.False(QuestFlight.CanFly(QuestKind.CollectSap, true));
			Assert.False(QuestToughness.TakesToughest(QuestKind.CollectSap));
			Assert.InRange(QuestRules.ActiveSeconds(QuestKind.CollectSap), 360f, 420f);
		}

		/// <summary>
		/// Checks that the extractors read back as they were written, and that a harbor with none written has a new
		/// harbor's
		/// </summary>
		[Fact]
		public void ReadsBackWhatWasWritten()
		{
			SapExtractors extractors = new SapExtractors(NetTime.Ticks(100f));
			extractors.Take(42);
			SapExtractors read = SapExtractors.FromBytes(extractors.ToBytes(), NetTime.Ticks(9000f));
			Assert.Equal(58, read.Ready);
			Assert.Equal(extractors.ToBytes(), read.ToBytes());
			Assert.Equal(SapExtractors.TripHaul, SapExtractors.FromBytes(null, 0L).Ready);
		}
	}
}
