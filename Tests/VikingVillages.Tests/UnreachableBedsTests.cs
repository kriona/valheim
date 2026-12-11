using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the beds a viking passes over for a day after it couldn't get to them
	/// </summary>
	/// <remarks>
	/// Runs apart from the other tests that make ZDOIDs, since ZDOID keeps a table of user IDs that isn't safe to add to
	/// from tests running at once
	/// </remarks>
	[Collection("ZDOID")]
	public class UnreachableBedsTests
	{
		/// <summary>
		/// A game day's length in the tests, in seconds
		/// </summary>
		private const double Day = 1800.0;

		/// <summary>
		/// Vikings and beds in the tests
		/// </summary>
		private static readonly ZDOID Yrsa = new ZDOID(11L, 1u);
		private static readonly ZDOID Jostein = new ZDOID(11L, 2u);
		private static readonly ZDOID TopBed = new ZDOID(11L, 3u);
		private static readonly ZDOID LowerBed = new ZDOID(11L, 4u);

		/// <summary>
		/// Checks that a bed is passed over from when it's noted until a day later, and not from then on
		/// </summary>
		[Fact]
		public void PassedOverForADay()
		{
			UnreachableBeds beds = new UnreachableBeds();
			Assert.False(beds.PassesOver(Yrsa, TopBed, 100.0));
			beds.Note(Yrsa, TopBed, 100.0, Day);
			Assert.True(beds.PassesOver(Yrsa, TopBed, 100.0));
			Assert.True(beds.PassesOver(Yrsa, TopBed, 100.0 + Day - 1.0));
			Assert.False(beds.PassesOver(Yrsa, TopBed, 100.0 + Day));
		}

		/// <summary>
		/// Checks that only the viking that couldn't get to a bed passes it over, and only that bed
		/// </summary>
		[Fact]
		public void OnlyThatVikingAndBed()
		{
			UnreachableBeds beds = new UnreachableBeds();
			beds.Note(Yrsa, TopBed, 0.0, Day);
			Assert.False(beds.PassesOver(Jostein, TopBed, 10.0));
			Assert.False(beds.PassesOver(Yrsa, LowerBed, 10.0));
		}

		/// <summary>
		/// Checks that failing to get to a bed again starts its day over
		/// </summary>
		[Fact]
		public void NotingAgainStartsTheDayOver()
		{
			UnreachableBeds beds = new UnreachableBeds();
			beds.Note(Yrsa, TopBed, 0.0, Day);
			beds.Note(Yrsa, TopBed, 1000.0, Day);
			Assert.True(beds.PassesOver(Yrsa, TopBed, Day + 500.0));
			Assert.False(beds.PassesOver(Yrsa, TopBed, Day + 1000.0));
		}

		/// <summary>
		/// Checks that noting a bed forgets the vikings whose beds' days are all over
		/// </summary>
		[Fact]
		public void ForgetsBedsWhoseDayIsOver()
		{
			UnreachableBeds beds = new UnreachableBeds();
			beds.Note(Yrsa, TopBed, 0.0, Day);
			beds.Note(Jostein, TopBed, 10.0, Day);
			Assert.Equal(2, beds.VikingsNoted());
			beds.Note(Jostein, LowerBed, Day + 5.0, Day);
			Assert.Equal(1, beds.VikingsNoted());
			Assert.True(beds.PassesOver(Jostein, TopBed, Day + 5.0));
			Assert.True(beds.PassesOver(Jostein, LowerBed, Day + 5.0));
		}
	}
}
