using Part = VikingVillages.CityFieldWork.Part;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which crops a viking tending the fields works, and in what order
	/// </summary>
	public class CityFieldWorkTests
	{
		/// <summary>
		/// Checks that a city's Farmers and their helpers work every crop, the flax after the rest
		/// </summary>
		[Fact]
		public void LeavesTheFlaxForLast()
		{
			Assert.Equal(Part.All, CityFieldWork.Works(false, false));
			Assert.Equal(new[] { Part.AllButFlax, Part.Flax }, CityFieldWork.Turns(true, Part.All));
		}

		/// <summary>
		/// Checks that a viking working late leaves the flax out
		/// </summary>
		[Fact]
		public void LeavesTheFlaxWorkingLate()
		{
			Assert.Equal(Part.AllButFlax, CityFieldWork.Works(false, true));
			Assert.Equal(new[] { Part.AllButFlax }, CityFieldWork.Turns(true, Part.AllButFlax));
		}

		/// <summary>
		/// Checks that the Weaver works only the flax
		/// </summary>
		[Fact]
		public void WeaverTendsOnlyTheFlax()
		{
			Assert.Equal(Part.Flax, CityFieldWork.Works(true, false));
			Assert.Equal(new[] { Part.Flax }, CityFieldWork.Turns(true, Part.Flax));
		}

		/// <summary>
		/// Checks that a village works all its crops together
		/// </summary>
		[Fact]
		public void VillagesWorkEveryCropTogether()
		{
			Assert.Equal(new[] { Part.All }, CityFieldWork.Turns(false, Part.All));
		}

		/// <summary>
		/// Checks which crops are among all of them, all but the flax, and the flax
		/// </summary>
		/// <param name="crop">The crop's prefab name</param>
		/// <param name="butFlax">Whether it's among all but the flax</param>
		/// <param name="flax">Whether it's the flax</param>
		[Theory]
		[InlineData("Onion", true, false)]
		[InlineData("Barley", true, false)]
		[InlineData("OnionSeeds", true, false)]
		[InlineData("Flax", false, true)]
		public void TellsTheFlaxFromTheRest(string crop, bool butFlax, bool flax)
		{
			Assert.True(CityFieldWork.Takes(Part.All, crop));
			Assert.Equal(butFlax, CityFieldWork.Takes(Part.AllButFlax, crop));
			Assert.Equal(flax, CityFieldWork.Takes(Part.Flax, crop));
		}

		/// <summary>
		/// Checks that one who turned to a farm's flax finishes it, but not one working late or the Weaver
		/// </summary>
		[Fact]
		public void FinishesTheFlaxItTurnedTo()
		{
			Assert.True(CityFieldWork.FinishesFlax(Part.All, 0));
			Assert.False(CityFieldWork.FinishesFlax(Part.All, -1));
			Assert.False(CityFieldWork.FinishesFlax(Part.AllButFlax, 0));
			Assert.False(CityFieldWork.FinishesFlax(Part.Flax, 0));
		}
	}
}
