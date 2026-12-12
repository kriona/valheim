namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which Skelett names count as a viking's own, for its remarks walking past one
	/// </summary>
	public class SkeletonNamesakeTests
	{
		/// <summary>
		/// Checks that a Skelett named with a viking's whole name or first name is its namesake, whatever the case and
		/// the spaces around it, and that another name, a byname alone or no name isn't
		/// </summary>
		/// <param name="vikingName">The viking's whole name</param>
		/// <param name="skeletonName">The Skelett's name</param>
		/// <param name="expected">True when it's the viking's name</param>
		[Theory]
		[InlineData("Rolf the Red", "Rolf the Red", true)]
		[InlineData("Rolf the Red", "Rolf", true)]
		[InlineData("Astrid", "astrid", true)]
		[InlineData("Astrid Silkbeard", " ASTRID ", true)]
		[InlineData("Astrid", "Astra", false)]
		[InlineData("Rolf the Red", "the Red", false)]
		[InlineData("Rolf the Red", "", false)]
		[InlineData("", "Rolf", false)]
		public void MatchesTheVikingsName(string vikingName, string skeletonName, bool expected)
		{
			Assert.Equal(expected, SkeletonNamesakeSpeech.SameName(vikingName, skeletonName));
		}

		/// <summary>
		/// Checks that the lines have no line twice, so there's always another to pick
		/// </summary>
		[Fact]
		public void HasNoLineTwice()
		{
			Assert.Equal(SkeletonNamesakeSpeech.Lines.Length, new System.Collections.Generic.HashSet<string>(SkeletonNamesakeSpeech.Lines).Count);
		}
	}
}
