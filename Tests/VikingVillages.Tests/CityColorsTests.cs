using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the debug info's line for a city's colors (see CityColors.Describe)
	/// </summary>
	public class CityColorsTests
	{
		/// <summary>
		/// Names a banner the way the tests' stand-in for the game does, by its prefab name in brackets
		/// </summary>
		/// <param name="prefab">The banner's prefab name</param>
		/// <returns>The name</returns>
		private static string Named(string prefab)
		{
			return("[" + prefab + "]");
		}

		/// <summary>
		/// Gets a scheme's index by its name
		/// </summary>
		/// <param name="name">The scheme's name</param>
		/// <returns>Its index into CityColors.Schemes</returns>
		private static int Index(string name)
		{
			return(System.Array.FindIndex(CityColors.Schemes, (CityColors.Scheme scheme) => scheme.Name == name));
		}

		/// <summary>
		/// A scheme with a banner and glows of its own names each, the banner by its name
		/// </summary>
		[Fact]
		public void NamesTheBannerAndGlows()
		{
			Assert.Equal("Colors: blue - banners [piece_banner02], portals glow #003, wards #008", CityColors.Describe(Index("blue"), Named));
		}

		/// <summary>
		/// A scheme that leaves its portals their own glow says so
		/// </summary>
		[Fact]
		public void SaysWhatsKept()
		{
			Assert.Contains("portals glow their own color", CityColors.Describe(Index("orange"), Named));
		}

		/// <summary>
		/// Every scheme swaps every banner for a banner of its own, no two schemes the same, and leaves other pieces be
		/// </summary>
		[Fact]
		public void EverySchemeHasItsOwnBanner()
		{
			System.Collections.Generic.HashSet<string> banners = new System.Collections.Generic.HashSet<string>();
			foreach (CityColors.Scheme scheme in CityColors.Schemes)
			{
				Assert.StartsWith(CityColors.BannerStart, scheme.Banner);
				Assert.True(banners.Add(scheme.Banner), scheme.Name + " shares its banner");
				Assert.Equal(scheme.Banner, CityColors.BannerFor("piece_banner09", scheme));
				Assert.Equal("wood_floor", CityColors.BannerFor("wood_floor", scheme));
			}
			Assert.Equal("piece_banner05", CityColors.Schemes[CityColors.Green].Banner);
		}

		/// <summary>
		/// A city with no scheme picked says so, and which scheme it's built in
		/// </summary>
		[Fact]
		public void NoneYetPicked()
		{
			Assert.StartsWith("Colors: " + CityColors.Schemes[0].Name + " (none picked, so built as " + CityColors.Schemes[0].Name + ")", CityColors.Describe(-1, Named));
		}
	}
}
