using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's Vikings say to a player wearing the city's colors
	/// </summary>
	public class CityColorSpeechTests
	{
		/// <summary>
		/// Gets a city's color scheme by its name
		/// </summary>
		/// <param name="name">The scheme's name, like "red"</param>
		/// <returns>The scheme</returns>
		private static CityColors.Scheme Scheme(string name)
		{
			return(System.Array.Find(CityColors.Schemes, (CityColors.Scheme scheme) => scheme.Name == name));
		}

		/// <summary>
		/// Checks that a linen cape counts in the styles the city's Vikings wear, named by its own color, and not in the
		/// others
		/// </summary>
		[Fact]
		public void MatchesCapesTheCityWears()
		{
			Assert.True(CityColorSpeech.Matches(CityColors.CapePrefab, CityColors.CapeRed, Scheme("red"), out string color, out string item));
			Assert.Equal("red", color);
			Assert.Equal("cape", item);
			Assert.False(CityColorSpeech.Matches(CityColors.CapePrefab, CityColors.CapeBlue, Scheme("red"), out _, out _));
			Assert.True(CityColorSpeech.Matches(CityColors.CapePrefab, CityColors.CapeYellow, Scheme("orange"), out color, out _));
			Assert.Equal("yellow", color);
			Assert.True(CityColorSpeech.Matches(CityColors.CapePrefab, CityColors.CapeBlue, Scheme("purple"), out color, out _));
			Assert.Equal("blue", color);
			Assert.False(CityColorSpeech.Matches(CityColors.CapePrefab, CityColors.CapeGreen, Scheme("purple"), out _, out _));
		}

		/// <summary>
		/// Checks that Hildir's clothes count only in the city's own color, and undyed or other clothes never do
		/// </summary>
		[Fact]
		public void MatchesHildirsClothesOfTheCitysColor()
		{
			Assert.True(CityColorSpeech.Matches("ArmorDress5", 0, Scheme("blue"), out string color, out string item));
			Assert.Equal("blue", color);
			Assert.Equal("dress", item);
			Assert.True(CityColorSpeech.Matches("ArmorTunic4", 0, Scheme("red"), out _, out item));
			Assert.Equal("tunic", item);
			Assert.True(CityColorSpeech.Matches("HelmetHat9", 0, Scheme("orange"), out _, out item));
			Assert.Equal("cap", item);
			Assert.True(CityColorSpeech.Matches("HelmetHat2", 0, Scheme("green"), out _, out item));
			Assert.Equal("headscarf", item);
			Assert.True(CityColorSpeech.Matches("HelmetHat10", 0, Scheme("purple"), out _, out _));
			Assert.False(CityColorSpeech.Matches("ArmorTunic4", 0, Scheme("blue"), out _, out _));
			Assert.False(CityColorSpeech.Matches("ArmorDress10", 0, Scheme("yellow"), out _, out _));
			Assert.False(CityColorSpeech.Matches("HelmetHat3", 0, Scheme("red"), out _, out _));
			Assert.False(CityColorSpeech.Matches("ArmorLeatherChest", 0, Scheme("red"), out _, out _));
			Assert.False(CityColorSpeech.Matches(null, 0, Scheme("red"), out _, out _));
		}

		/// <summary>
		/// Checks that every line fills in, with the color starting a sentence getting its capital
		/// </summary>
		[Fact]
		public void FillsEveryLine()
		{
			foreach (string line in CityColorSpeech.Lines)
			{
				string filled = CityColorSpeech.Fill(line, "Astrid", "red", "cape");
				Assert.DoesNotContain("{", filled);
			}
			Assert.Equal("Red looks good on you, Astrid.", CityColorSpeech.Fill(CityColorSpeech.Lines[0], "Astrid", "red", "cape"));
			Assert.Equal("That red cape suits you, Astrid.", CityColorSpeech.Fill(CityColorSpeech.Lines[1], "Astrid", "red", "cape"));
		}
	}
}
