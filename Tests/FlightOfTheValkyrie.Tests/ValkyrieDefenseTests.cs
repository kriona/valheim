using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests when a valkyrie defending a city withdraws inside its walls to rest, when she goes back, and how fast resting
	/// heals her
	/// </summary>
	public class ValkyrieDefenseTests
	{
		[Fact]
		public void BadlyHurtSheWithdraws()
		{
			Assert.True(ValkyrieDefense.Retreats(false, ValkyrieDefense.RetreatHealth - 0.01f));
			Assert.False(ValkyrieDefense.Retreats(false, ValkyrieDefense.RetreatHealth));
			Assert.False(ValkyrieDefense.Retreats(false, 0.8f));
		}

		[Fact]
		public void SheRestsUntilSheIsHealed()
		{
			Assert.True(ValkyrieDefense.Retreats(true, 0.5f));
			Assert.True(ValkyrieDefense.Retreats(true, 0.99f));
			Assert.False(ValkyrieDefense.Retreats(true, ValkyrieDefense.HealedHealth));
		}

		[Fact]
		public void RestingHealsHerFullyInRestHealTime()
		{
			Assert.Equal(1500f, ValkyrieDefense.RestHeal(1500f, ValkyrieDefense.RestHealTime), 3);
			Assert.Equal(10f, ValkyrieDefense.RestHeal(1500f, 2f), 3);
		}
	}
}
