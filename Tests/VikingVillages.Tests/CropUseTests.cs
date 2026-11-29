using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the bar a food has to reach to be among the best a village can make, which decides the crops and animals
	/// it keeps
	/// </summary>
	public class CropUseTests
	{
		/// <summary>
		/// Checks that the bar is the weakest of the three strongest foods, whatever order they come in
		/// </summary>
		[Fact]
		public void BestFoodsAreTheThreeStrongest()
		{
			Assert.Equal(45f, CropUse.Line(new List<float> { 25f, 45f, 15f, 60f, 50f, 35f }));
		}

		/// <summary>
		/// Checks that with fewer foods than that, the weakest of them is the bar, and with none there's none
		/// </summary>
		[Fact]
		public void FewFoodsAreAllAmongTheBest()
		{
			Assert.Equal(20f, CropUse.Line(new List<float> { 30f, 20f }));
			Assert.Equal(0f, CropUse.Line(new List<float>()));
		}

		/// <summary>
		/// Checks that what gives no health, like a mead, doesn't count among the foods
		/// </summary>
		[Fact]
		public void FoodsWithNoHealthDontCount()
		{
			Assert.Equal(30f, CropUse.Line(new List<float> { 0f, 30f, 0f, 40f, 50f }));
		}
	}
}
