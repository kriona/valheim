using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where the bars under a viking's health bar go
	/// </summary>
	public class VikingHudBarTests
	{
		/// <summary>
		/// Checks that the first bar's top is the gap under the health bar's bottom, and the second's under the first's
		/// </summary>
		[Fact]
		public void StacksBarsAGapApart()
		{
			float half = 10f * VikingHudBar.HeightScale * 0.5f;
			float first = VikingHudBar.Offset(10f, 0);
			float second = VikingHudBar.Offset(10f, 1);
			Assert.Equal(5f + VikingHudBar.Gap, first - half, 3);
			Assert.Equal(first + half + VikingHudBar.Gap, second - half, 3);
		}
	}
}
