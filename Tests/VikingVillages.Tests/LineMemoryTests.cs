using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a viking leaves out what it said last when picking what to say next
	/// </summary>
	public class LineMemoryTests
	{
		/// <summary>
		/// Checks that the line said last is left out when there are others to pick from
		/// </summary>
		[Fact]
		public void LastLineIsLeftOut()
		{
			List<string> left = LineMemory.Unrepeated(new[] { "Hail!", "Well met.", "Hello." }, (string line) => line, new HashSet<string> { "Well met." });
			Assert.Equal(new[] { "Hail!", "Hello." }, left);
		}

		/// <summary>
		/// Checks that every line said last is left out, for something said in parts, like a greeting and an introduction
		/// </summary>
		[Fact]
		public void EveryPartSaidIsLeftOut()
		{
			List<string> left = LineMemory.Unrepeated(new[] { "Hail!", "Well met.", "Hello." }, (string line) => line, new HashSet<string> { "Hail!", "Hello." });
			Assert.Equal(new[] { "Well met." }, left);
		}

		/// <summary>
		/// Checks that a single line is said again, as is everything when all of it was said last, and nothing's left out
		/// with nothing said
		/// </summary>
		[Fact]
		public void NothingIsLeftOutWhenNothingElseIsLeft()
		{
			Assert.Equal(new[] { "Hail!" }, LineMemory.Unrepeated(new[] { "Hail!" }, (string line) => line, new HashSet<string> { "Hail!" }));
			Assert.Equal(2, LineMemory.Unrepeated(new[] { "Hail!", "Hello." }, (string line) => line, new HashSet<string> { "Hail!", "Hello." }).Count);
			Assert.Equal(2, LineMemory.Unrepeated(new[] { "Hail!", "Hello." }, (string line) => line, new HashSet<string>()).Count);
		}

		/// <summary>
		/// Checks that a talk goes by its first line, so the one had last is left out
		/// </summary>
		[Fact]
		public void TalksGoByTheirFirstLine()
		{
			string[][] talks = { new[] { "Tell me a story.", "Once..." }, new[] { "Smell that?", "Smoke." } };
			List<string[]> left = LineMemory.Unrepeated(talks, VikingSpeech.FirstLine, new HashSet<string> { "Tell me a story." });
			Assert.Single(left);
			Assert.Equal("Smell that?", left[0][0]);
		}

		/// <summary>
		/// Checks that a viking with nothing remembered has nothing to leave out
		/// </summary>
		[Fact]
		public void NoVikingRemembersNothing()
		{
			Assert.Empty(LineMemory.Last(null));
		}
	}
}
