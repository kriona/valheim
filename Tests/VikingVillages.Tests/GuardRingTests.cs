namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the ring a viking keeps guard in around a fire through a raid - farther out for one fighting hand to hand,
	/// and within the fire's warmth while the weather would freeze it
	/// </summary>
	public class GuardRingTests
	{
		/// <summary>
		/// Checks that an archer guards in the gathering ring and one fighting hand to hand 3 meters past it, as wide
		/// </summary>
		[Fact]
		public void HandToHandGuardsFartherOut()
		{
			VillageLife.GuardRing(4f, 5.5f, true, false, 0f, out float inner, out float outer);
			Assert.Equal(4f, inner, 3);
			Assert.Equal(5.5f, outer, 3);
			VillageLife.GuardRing(4f, 5.5f, false, false, 0f, out inner, out outer);
			Assert.Equal(8.5f, inner, 3);
			Assert.Equal(10f, outer, 3);
		}

		/// <summary>
		/// Checks that in freezing weather every guard keeps to the gathering ring, no farther out than half a meter
		/// inside the fire's warmth
		/// </summary>
		[Fact]
		public void FreezingGuardsKeepInTheWarmth()
		{
			VillageLife.GuardRing(4f, 5.5f, false, true, 5f, out float inner, out float outer);
			Assert.Equal(4f, inner, 3);
			Assert.Equal(4.5f, outer, 3);
			VillageLife.GuardRing(4f, 5.5f, true, true, 10f, out inner, out outer);
			Assert.Equal(4f, inner, 3);
			Assert.Equal(5.5f, outer, 3);
		}

		/// <summary>
		/// Checks that warmth not reaching past the ring's inside puts the guard at the ring's inside, never nearer the
		/// flames, and no warmth found leaves the gathering ring as it is
		/// </summary>
		[Fact]
		public void ShortWarmthKeepsTheRingsInside()
		{
			VillageLife.GuardRing(4f, 5.5f, false, true, 3f, out float inner, out float outer);
			Assert.Equal(4f, inner, 3);
			Assert.Equal(4f, outer, 3);
			VillageLife.GuardRing(4f, 5.5f, false, true, 0f, out inner, out outer);
			Assert.Equal(4f, inner, 3);
			Assert.Equal(5.5f, outer, 3);
		}
	}
}
