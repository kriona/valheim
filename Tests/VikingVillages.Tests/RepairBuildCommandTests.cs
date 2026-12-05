using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the kri_vv_repairbuild command reads how far out to repair
	/// </summary>
	public class RepairBuildCommandTests
	{
		/// <summary>
		/// Checks that no words repair every piece loaded, given as a reach of 0
		/// </summary>
		[Fact]
		public void NoWordsRepairsEverythingLoaded()
		{
			Assert.True(RepairBuildCommand.TryParseReach(new List<string>(), out float reach));
			Assert.Equal(0f, reach);
		}

		/// <summary>
		/// Checks that a number of meters is read, whole or not
		/// </summary>
		/// <param name="word">The word typed</param>
		/// <param name="expected">The reach it gives</param>
		[Theory]
		[InlineData("50", 50f)]
		[InlineData("12.5", 12.5f)]
		public void ReadsMeters(string word, float expected)
		{
			Assert.True(RepairBuildCommand.TryParseReach(new List<string> { word }, out float reach));
			Assert.Equal(expected, reach);
		}

		/// <summary>
		/// Checks that anything other than one number of meters above 0 is turned down, leaving a reach of 0
		/// </summary>
		/// <param name="words">The words typed, split on spaces</param>
		[Theory]
		[InlineData("far")]
		[InlineData("0")]
		[InlineData("-10")]
		[InlineData("NaN")]
		[InlineData("Infinity")]
		[InlineData("10 20")]
		public void TurnsDownAnythingElse(string words)
		{
			Assert.False(RepairBuildCommand.TryParseReach(new List<string>(words.Split(' ')), out float reach));
			Assert.Equal(0f, reach);
		}
	}
}
