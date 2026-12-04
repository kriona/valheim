using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when the test log writes a viking as badly hurt (see VillageLife.BadlyHurtNow)
	/// </summary>
	public class HurtLogTests
	{
		/// <summary>
		/// Checks that health falling below three tenths of the max is written
		/// </summary>
		[Fact]
		public void HealthFallingBelowTheLineIsHurt()
		{
			Assert.True(VillageLife.BadlyHurtNow(19f, 40f, 75f));
		}

		/// <summary>
		/// Checks that a viking whose max health rose as it ate, its health unchanged, isn't written as hurt
		/// </summary>
		[Fact]
		public void MaxHealthRisingIsNotHurt()
		{
			Assert.False(VillageLife.BadlyHurtNow(19f, 19f, 75f));
			Assert.False(VillageLife.BadlyHurtNow(25f, 25f, 115f));
		}

		/// <summary>
		/// Checks that health healing back up while still below the line isn't written as hurt
		/// </summary>
		[Fact]
		public void HealingBelowTheLineIsNotHurt()
		{
			Assert.False(VillageLife.BadlyHurtNow(20f, 19f, 75f));
		}

		/// <summary>
		/// Checks that health falling but staying above the line isn't written as hurt
		/// </summary>
		[Fact]
		public void FallingAboveTheLineIsNotHurt()
		{
			Assert.False(VillageLife.BadlyHurtNow(40f, 60f, 75f));
		}

		/// <summary>
		/// Checks that a viking already low at its first check is written as hurt
		/// </summary>
		[Fact]
		public void LowAtTheFirstCheckIsHurt()
		{
			Assert.True(VillageLife.BadlyHurtNow(10f, float.MaxValue, 75f));
		}

		/// <summary>
		/// Checks that a viking with no max health isn't written as hurt
		/// </summary>
		[Fact]
		public void NoMaxHealthIsNotHurt()
		{
			Assert.False(VillageLife.BadlyHurtNow(0f, 10f, 0f));
		}
	}
}
