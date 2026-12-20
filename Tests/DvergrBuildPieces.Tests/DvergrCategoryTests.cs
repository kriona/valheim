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
		public void TakesEitherSpellingInAnyCase(string prefab)
		{
			Assert.True(DvergrCategory.IsDvergr(prefab));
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
