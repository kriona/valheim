using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests whether a village or city welcomes a player, and how many of its vikings they have to meet first
	/// </summary>
	public class VillageFavorTests
	{
		/// <summary>
		/// The player asked about, and another player
		/// </summary>
		private const long Me = 1001L;
		private const long Other = 2002L;

		/// <summary>
		/// Checks that a player has to meet nine tenths of a village's vikings, rounded up
		/// </summary>
		/// <param name="living">How many vikings live there</param>
		/// <param name="expected">How many they have to meet</param>
		[Theory]
		[InlineData(0, 0)]
		[InlineData(1, 1)]
		[InlineData(5, 5)]
		[InlineData(9, 9)]
		[InlineData(10, 9)]
		[InlineData(11, 10)]
		[InlineData(20, 18)]
		[InlineData(21, 19)]
		public void NeedsNineTenthsRoundedUp(int living, int expected)
		{
			Assert.Equal(expected, VillageFavor.MetNeeded(living));
		}

		/// <summary>
		/// Checks that a village welcomes a player once they've met enough of its vikings, and says how many more
		/// they have to meet until then
		/// </summary>
		/// <param name="met">How many they've met</param>
		/// <param name="living">How many live there</param>
		/// <param name="expected">Why not, or null when it welcomes them</param>
		[Theory]
		[InlineData(9, 10, null)]
		[InlineData(10, 10, null)]
		[InlineData(8, 10, "Introduce yourself to 1 more of the Vikings here to be welcome")]
		[InlineData(0, 9, "Introduce yourself to 9 more of the Vikings here to be welcome")]
		[InlineData(0, 0, null)]
		public void VillageWelcomesOnceEnoughAreMet(int met, int living, string expected)
		{
			Assert.Equal(expected, VillageFavor.WhyNot(false, false, false, 0L, false, met, living, Me));
		}

		/// <summary>
		/// Checks that a harbor welcomes a player once they've met enough of its Vikings and Dvergr, 36 of its 40, with no
		/// house to buy, and says how many more they have to meet until then
		/// </summary>
		/// <param name="met">How many they've met</param>
		/// <param name="expected">Why not, or null when it welcomes them</param>
		[Theory]
		[InlineData(40, null)]
		[InlineData(36, null)]
		[InlineData(32, "Introduce yourself to 4 more of the Vikings and Dvergr here to be welcome")]
		[InlineData(0, "Introduce yourself to 36 more of the Vikings and Dvergr here to be welcome")]
		public void HarborWelcomesOnceEnoughAreMet(int met, string expected)
		{
			Assert.Equal(expected, VillageFavor.WhyNot(false, true, true, 0L, false, met, 40, Me));
		}

		/// <summary>
		/// Checks that a village a player started welcomes them whoever they've met
		/// </summary>
		[Fact]
		public void FounderIsWelcome()
		{
			Assert.Null(VillageFavor.WhyNot(false, false, false, 0L, true, 0, 10, Me));
		}

		/// <summary>
		/// Checks that an angry viking keeps a village from welcoming anyone - its founder, a player who's met everyone,
		/// a city's house owner, and one who's met everyone in a harbor
		/// </summary>
		[Fact]
		public void AngerOutweighsEverything()
		{
			Assert.Equal(VillageFavor.AngryNote, VillageFavor.WhyNot(true, false, false, 0L, true, 10, 10, Me));
			Assert.Equal(VillageFavor.AngryNote, VillageFavor.WhyNot(true, true, false, Me, false, 10, 10, Me));
			Assert.Equal(VillageFavor.HarborAngryNote, VillageFavor.WhyNot(true, true, true, 0L, false, 40, 40, Me));
		}

		/// <summary>
		/// Checks that a Plains city welcomes only the owner of its house, however many of its vikings a player has met
		/// </summary>
		[Fact]
		public void CityWelcomesItsHouseOwner()
		{
			Assert.Null(VillageFavor.WhyNot(false, true, false, Me, false, 0, 40, Me));
			Assert.Equal(VillageFavor.HouseNote, VillageFavor.WhyNot(false, true, false, 0L, false, 40, 40, Me));
			Assert.Equal(VillageFavor.OwnedNote, VillageFavor.WhyNot(false, true, false, Other, false, 40, 40, Me));
		}
	}
}
