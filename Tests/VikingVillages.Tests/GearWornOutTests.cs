using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking calls a piece of its gear worn out, giving it up for one it can keep repaired
	/// </summary>
	public class GearWornOutTests
	{
		/// <summary>
		/// Checks that a piece no station the vikings use repairs is worn out once it's below three quarters
		/// </summary>
		/// <param name="share">The share of its durability left</param>
		/// <param name="expected">Whether it's worn out</param>
		[Theory]
		[InlineData(1f, false)]
		[InlineData(0.75f, false)]
		[InlineData(0.74f, true)]
		[InlineData(0.06f, true)]
		[InlineData(0f, true)]
		public void APieceTheyCantRepairWearsOutBelowThreeQuarters(float share, bool expected)
		{
			Assert.Equal(expected, VillageLife.WornOut(share, false));
		}

		/// <summary>
		/// Checks that a piece the workbench or forge repairs is never worn out, however worn, since the vikings repair it
		/// </summary>
		/// <param name="share">The share of its durability left</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(0.5f)]
		[InlineData(0f)]
		public void APieceTheyRepairNeverWearsOut(float share)
		{
			Assert.False(VillageLife.WornOut(share, true));
		}
	}
}
