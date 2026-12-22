using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's Jarl's welcome for a player it has never met (see VikingSpeech.JarlWelcome)
	/// </summary>
	public class JarlWelcomeTests
	{
		/// <summary>
		/// Checks that every welcome names the Jarl, and that one leaves out the city's name for a city without one
		/// </summary>
		[Fact]
		public void LinesNameTheJarl()
		{
			bool unnamed = false;
			foreach (string line in VikingSpeech.JarlFirstGreetings)
			{
				Assert.Contains("Astrid", string.Format(VikingSpeech.WithVillage(line, "Birka"), "Astrid"));
				unnamed |= !line.Contains("{village}");
			}
			Assert.True(unnamed);
		}

		/// <summary>
		/// Checks that a Jarl with no name has no welcome, so it greets the way any Viking does
		/// </summary>
		[Fact]
		public void NamelessJarlHasNone()
		{
			Assert.Null(VikingSpeech.JarlWelcome("", "Birka"));
		}
	}
}
