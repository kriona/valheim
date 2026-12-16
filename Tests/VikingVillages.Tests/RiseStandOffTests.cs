using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how far from a zombie getting up, or a corpse about to rise, a viking stands ready, and which way it moves
	/// to get there
	/// </summary>
	public class RiseStandOffTests
	{
		/// <summary>
		/// A lox's reach from its middle, in meters
		/// </summary>
		private const float LoxReach = 6f;

		/// <summary>
		/// Checks that every viking stands past the zombie's reach, whatever it does about it
		/// </summary>
		/// <param name="keepsClear">Whether the viking keeps clear of it</param>
		/// <param name="killer">Whether the viking dealt its creature's killing blow</param>
		[Theory]
		[InlineData(false, false)]
		[InlineData(false, true)]
		[InlineData(true, false)]
		[InlineData(true, true)]
		public void StandsPastItsReach(bool keepsClear, bool killer)
		{
			Assert.True(VillageLife.RiseStandOff(LoxReach, keepsClear, killer) > LoxReach);
		}

		/// <summary>
		/// Checks that the killer, which the zombie goes after first, stands farther off than the rest who fight it, and
		/// one keeping clear of it farther still
		/// </summary>
		[Fact]
		public void KillerAndKeepingClearStandFarther()
		{
			float fighter = VillageLife.RiseStandOff(LoxReach, false, false);
			float killer = VillageLife.RiseStandOff(LoxReach, false, true);
			float keepingClear = VillageLife.RiseStandOff(LoxReach, true, false);
			Assert.True(killer > fighter);
			Assert.True(keepingClear > killer);
			Assert.Equal(keepingClear, VillageLife.RiseStandOff(LoxReach, true, true));
		}

		/// <summary>
		/// Checks that the stand-off grows with the zombie's reach
		/// </summary>
		[Fact]
		public void FartherFromALongerReach()
		{
			Assert.True(VillageLife.RiseStandOff(LoxReach, false, false) > VillageLife.RiseStandOff(2f, false, false));
		}

		/// <summary>
		/// Checks which way a viking moves from where it stands against its stand-off of 8m - back when it's nearer, up
		/// to it when a melee fighter is well past it, and nowhere in between or for an archer past it
		/// </summary>
		/// <param name="distance">How far the viking is from the zombie</param>
		/// <param name="archer">Whether the viking is an archer</param>
		/// <param name="expected">The name of the way it moves, as the enum is internal</param>
		[Theory]
		[InlineData(3f, false, "Back")]
		[InlineData(3f, true, "Back")]
		[InlineData(8f, false, "Hold")]
		[InlineData(9f, false, "Hold")]
		[InlineData(12f, false, "Close")]
		[InlineData(12f, true, "Hold")]
		public void MovesTowardItsStandOff(float distance, bool archer, string expected)
		{
			Assert.Equal(expected, VillageLife.RiseStep(distance, 8f, archer).ToString());
		}
	}
}
