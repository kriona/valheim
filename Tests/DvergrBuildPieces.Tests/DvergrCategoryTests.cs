using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests which pieces go in the Dvergr category by their prefab names
	/// </summary>
	public class DvergrCategoryTests
	{
		[Theory]
		[InlineData("piece_dvergr_pole")]
		[InlineData("dvergrprops_stool")]
		[InlineData("DvergrWoodBeam26")]
		[InlineData("dverger_demister")]
		[InlineData("piece_hexagonal_door")]
		public void TakesEitherSpellingInAnyCaseAndTheHexagonalGate(string prefab)
		{
			Assert.True(DvergrCategory.IsDvergr(prefab));
		}

		/// <summary>
		/// Checks that the Dvergr tag's ID is none of the game's tags', which are their places in the game's list
		/// </summary>
		[Fact]
		public void TagIdIsNoneOfTheGames()
		{
			Assert.True(DvergrTag.Id >= System.Enum.GetValues(typeof(Piece.UsageTagFlags)).Length);
		}

		[Theory]
		[InlineData("wood_pole")]
		[InlineData("piece_chair03")]
		[InlineData("")]
		[InlineData(null)]
		public void LeavesOtherPiecesWhereTheyAre(string prefab)
		{
			Assert.False(DvergrCategory.IsDvergr(prefab));
		}
	}
}
