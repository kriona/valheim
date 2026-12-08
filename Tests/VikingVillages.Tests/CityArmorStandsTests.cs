using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests reading the gear a city blueprint's armor stand shows and putting its linen capes in the city's colors (see
	/// CityArmorStands)
	/// </summary>
	public class CityArmorStandsTests
	{
		/// <summary>
		/// Checks that the pose and each slot's item and variant are read in PlanBuild's order, an empty slot's item blank
		/// </summary>
		[Fact]
		public void ReadsThePoseAndSlots()
		{
			Assert.True(CityArmorStands.Read("2:3:HelmetPadded:1::0:CapeLinen:3:", out CityArmorStands.Dressed dressed));
			Assert.Equal(2, dressed.Pose);
			Assert.Equal(3, dressed.Slots.Length);
			Assert.Equal("HelmetPadded", dressed.Slots[0].Item);
			Assert.Equal(1, dressed.Slots[0].Variant);
			Assert.Equal("", dressed.Slots[1].Item);
			Assert.Equal("CapeLinen", dressed.Slots[2].Item);
			Assert.Equal(3, dressed.Slots[2].Variant);
		}

		/// <summary>
		/// Checks that only as many slots are read as the text has an item and variant for
		/// </summary>
		[Fact]
		public void ReadsOnlyTheSlotsThereAre()
		{
			Assert.True(CityArmorStands.Read("0:5:CapeLinen:1", out CityArmorStands.Dressed dressed));
			Assert.Single(dressed.Slots);
			Assert.Equal(1, dressed.Slots[0].Variant);
		}

		/// <summary>
		/// Checks that text without a pose and number of slots reads as nothing
		/// </summary>
		[Fact]
		public void RefusesTextWithoutSlots()
		{
			Assert.False(CityArmorStands.Read("", out CityArmorStands.Dressed _));
			Assert.False(CityArmorStands.Read("2", out CityArmorStands.Dressed _));
			Assert.False(CityArmorStands.Read(":2:CapeLinen:0", out CityArmorStands.Dressed _));
			Assert.False(CityArmorStands.Read(null, out CityArmorStands.Dressed _));
		}

		/// <summary>
		/// Checks that a linen cape takes the city's style and the rest of the gear keeps its own
		/// </summary>
		[Fact]
		public void PutsLinenCapesInTheCitysColors()
		{
			CityArmorStands.Read("0:2:CapeLinen:0:CapeDeerHide:2:", out CityArmorStands.Dressed dressed);
			CityColors.Scheme blue = new CityColors.Scheme { Name = "blue", Capes = new[] { CityColors.CapeBlue } };
			CityArmorStands.InColors(dressed, blue, 7);
			Assert.Equal(CityColors.CapeBlue, dressed.Slots[0].Variant);
			Assert.Equal(2, dressed.Slots[1].Variant);
		}

		/// <summary>
		/// Checks that a scheme of two colors picks a stand's cape by its number
		/// </summary>
		[Fact]
		public void PicksATwoColorSchemesCapeByTheStand()
		{
			CityColors.Scheme purple = new CityColors.Scheme { Name = "purple", Capes = new[] { CityColors.CapeRed, CityColors.CapeBlue } };
			CityArmorStands.Read("0:1:CapeLinen:0:", out CityArmorStands.Dressed even);
			CityArmorStands.InColors(even, purple, 4);
			CityArmorStands.Read("0:1:CapeLinen:0:", out CityArmorStands.Dressed odd);
			CityArmorStands.InColors(odd, purple, 5);
			Assert.Equal(CityColors.CapeRed, even.Slots[0].Variant);
			Assert.Equal(CityColors.CapeBlue, odd.Slots[0].Variant);
		}
	}
}
