using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village's fire words how many of its vikings a player has met
	/// </summary>
	public class VillageAcquaintancesTests
	{
		/// <summary>
		/// Checks the words for having met none, some or all of a village's vikings, as villagers in a village and
		/// townsfolk in a city, and that a village with no vikings shows nothing
		/// </summary>
		/// <param name="met">How many the player has met</param>
		/// <param name="living">How many live there</param>
		/// <param name="city">Whether it's a city</param>
		/// <param name="expected">The line, or null for none</param>
		[Theory]
		[InlineData(0, 24, false, "You haven't met any of the villagers yet.")]
		[InlineData(13, 24, false, "Vikings met: 13 of 24")]
		[InlineData(24, 24, false, "You've met everyone in this village.")]
		[InlineData(0, 62, true, "You haven't met any of the townsfolk yet.")]
		[InlineData(31, 62, true, "Townsfolk met: 31 of 62")]
		[InlineData(62, 62, true, "You've met everyone in this city.")]
		[InlineData(0, 0, false, null)]
		[InlineData(0, 0, true, null)]
		public void WordsHowManyWereMet(int met, int living, bool city, string expected)
		{
			Assert.Equal(expected, VillageAcquaintances.Line(met, living, city));
		}
	}
}
