namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which villages get a windmill and the ground it takes
	/// </summary>
	public class FarmMillTests
	{
		/// <summary>
		/// Checks that only a village from the Plains on gets a windmill, taking in more ground for it, and an easier one
		/// none
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="expected">Whether it gets one</param>
		[Theory]
		[InlineData(ResourceBook.Meadows, false)]
		[InlineData(ResourceBook.Mountain, false)]
		[InlineData(ResourceBook.Plains, true)]
		[InlineData(ResourceBook.DeepNorth, true)]
		public void PlainsVillagesGetAWindmill(int biome, bool expected)
		{
			Assert.Equal(expected, FarmMill.GetsMill(biome));
			Assert.Equal(expected, FarmMill.ExtraArea(biome) > 0f);
		}
	}
}
