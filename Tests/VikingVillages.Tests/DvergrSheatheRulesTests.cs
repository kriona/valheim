using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a Dvergr's weapon is slung on its back
	/// </summary>
	public class DvergrSheatheRulesTests
	{
		[Fact]
		public void SlungInAVillageOnceTheFightIsOver()
		{
			Assert.True(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, true, true, DvergrSheatheRules.SheatheDelay));
			Assert.False(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, true, true, DvergrSheatheRules.SheatheDelay - 1f));
			Assert.False(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, true, false, 100f));
		}

		[Fact]
		public void DrawnWhileTheModIsOff()
		{
			Assert.False(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, false, true, 100f));
		}

		[Fact]
		public void SittingAndTheConsoleComeFirst()
		{
			Assert.True(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Drawn, true, true, false, 0f));
			Assert.True(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Slung, false, false, false, 0f));
			Assert.False(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Drawn, false, true, true, 100f));
		}
	}
}
