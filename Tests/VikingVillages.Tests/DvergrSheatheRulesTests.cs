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
			Assert.True(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, false, true, true, DvergrSheatheRules.SheatheDelay));
			Assert.False(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, false, true, true, DvergrSheatheRules.SheatheDelay - 1f));
			Assert.False(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, false, true, false, 100f));
		}

		/// <summary>
		/// Checks that empty hands hang at a Dvergr's sides outside a village too, as a trader's do, but not while it
		/// attacks or the mod is off
		/// </summary>
		[Fact]
		public void EmptyHandsHangAnywhere()
		{
			Assert.True(DvergrSheatheRules.HangsArms(false, true, true, false));
			Assert.True(DvergrSheatheRules.HangsArms(true, false, true, false));
			Assert.False(DvergrSheatheRules.HangsArms(false, false, true, false));
			Assert.False(DvergrSheatheRules.HangsArms(false, true, true, true));
			Assert.False(DvergrSheatheRules.HangsArms(false, true, false, false));
		}

		[Fact]
		public void DrawnWhileTheModIsOff()
		{
			Assert.False(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, false, false, true, 100f));
		}

		[Fact]
		public void SittingAndTheConsoleComeFirst()
		{
			Assert.True(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Drawn, true, false, true, false, 0f));
			Assert.True(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Slung, false, false, false, false, 0f));
			Assert.False(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Drawn, false, false, true, true, 100f));
		}

		/// <summary>
		/// Checks that a Dvergr shaking hands slings its weapon wherever it is, just after a fight and with the console
		/// holding it drawn
		/// </summary>
		[Fact]
		public void SlungWhileShakingHands()
		{
			Assert.True(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Drawn, false, true, true, false, 0f));
			Assert.True(DvergrSheatheRules.Slings(DvergrSheathe.Hold.Rules, false, true, false, false, 0f));
		}
	}
}
