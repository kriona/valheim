using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests when a valkyrie takes the place of the game's own at its end
	/// </summary>
	public class ValkyrieEndTests
	{
		[Fact]
		public void SheIsReplacedAsSoonAsShesLanded()
		{
			Assert.False(ValkyrieEnd.ShouldSwap(0f, false));
			Assert.False(ValkyrieEnd.ShouldSwap(ValkyrieEnd.SwapMost - 0.25f, false));
			Assert.True(ValkyrieEnd.ShouldSwap(0f, true));
		}

		[Fact]
		public void SheIsReplacedInTheEndEvenIfNeverSeenLanding()
		{
			Assert.True(ValkyrieEnd.ShouldSwap(ValkyrieEnd.SwapMost, false));
		}
	}
}
