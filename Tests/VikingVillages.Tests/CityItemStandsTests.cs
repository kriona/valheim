using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests reading the item a city blueprint's item stand shows (see CityItemStands)
	/// </summary>
	public class CityItemStandsTests
	{
		/// <summary>
		/// Checks that the item, variant, quality and orientation are read in PlanBuild's order
		/// </summary>
		[Fact]
		public void ReadsTheItemAndItsNumbers()
		{
			Assert.True(CityItemStands.Read("TrophyLox:2:3:1", out CityItemStands.Shown shown));
			Assert.Equal("TrophyLox", shown.Item);
			Assert.Equal(2, shown.Variant);
			Assert.Equal(3, shown.Quality);
			Assert.Equal(1, shown.Orientation);
		}

		/// <summary>
		/// Checks that a bare item name gets the first variant, quality 1 and the first orientation
		/// </summary>
		[Fact]
		public void DefaultsWhatsLeftOut()
		{
			Assert.True(CityItemStands.Read("Bread", out CityItemStands.Shown shown));
			Assert.Equal("Bread", shown.Item);
			Assert.Equal(0, shown.Variant);
			Assert.Equal(1, shown.Quality);
			Assert.Equal(0, shown.Orientation);
		}

		/// <summary>
		/// Checks that a quality below 1 or a number that can't be read falls back to the default
		/// </summary>
		[Fact]
		public void FallsBackOnBadNumbers()
		{
			Assert.True(CityItemStands.Read("Onion:x:0:", out CityItemStands.Shown shown));
			Assert.Equal(0, shown.Variant);
			Assert.Equal(1, shown.Quality);
			Assert.Equal(0, shown.Orientation);
		}

		/// <summary>
		/// Checks that text naming no item is refused
		/// </summary>
		[Fact]
		public void RefusesNoItem()
		{
			Assert.False(CityItemStands.Read("", out CityItemStands.Shown _));
			Assert.False(CityItemStands.Read(":0:1:0", out CityItemStands.Shown _));
			Assert.False(CityItemStands.Read(null, out CityItemStands.Shown _));
		}
	}
}
