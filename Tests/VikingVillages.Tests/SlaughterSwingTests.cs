using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how near a viking gets to the livestock it's slaughtering before it swings
	/// </summary>
	public class SlaughterSwingTests
	{
		/// <summary>
		/// How far a viking goes in to swing the butcher knife, a lox's radius as the game has it and a viking's own, in
		/// meters
		/// </summary>
		private const float KnifeReach = 1.53f;
		private const float LoxRadius = 2.598f;
		private const float VikingRadius = 0.49f;

		/// <summary>
		/// Checks that a viking is near enough with the animal's body in its swing's reach, or touching it when no height
		/// of the swing meets it ahead
		/// </summary>
		/// <param name="ahead">How far the body is ahead</param>
		/// <param name="gap">How far its nearest part is</param>
		/// <param name="expected">Whether the viking is near enough</param>
		[Theory]
		[InlineData(2f, 2f, false)]
		[InlineData(1.6f, 1.6f, false)]
		[InlineData(1.5f, 1.5f, true)]
		[InlineData(float.PositiveInfinity, 1f, false)]
		[InlineData(float.PositiveInfinity, 0.5f, true)]
		[InlineData(float.PositiveInfinity, 0f, true)]
		public void NearEnoughInReachOrTouching(float ahead, float gap, bool expected)
		{
			Assert.Equal(expected, SlaughterSwing.NearEnough(ahead, gap, KnifeReach, VikingRadius));
		}

		/// <summary>
		/// Checks that the AI swings at a lox only once the knife reaches it - walking on from beside it at the distances
		/// the game would swing from, and swinging from farther off at its head, where the lox itself is in the way
		/// </summary>
		/// <param name="middle">How far the lox's middle is</param>
		/// <param name="body">How far its body is ahead</param>
		/// <param name="swings">Whether the viking swings</param>
		[Theory]
		[InlineData(4.1f, 2.6f, false)]
		[InlineData(3.5f, 2f, false)]
		[InlineData(3f, 1.5f, true)]
		[InlineData(4.4f, 0.5f, true)]
		[InlineData(9f, 7.5f, false)]
		public void SwingsOnceTheKnifeReaches(float middle, float body, bool swings)
		{
			float measured = middle - LoxRadius;
			bool near = SlaughterSwing.NearEnough(body, body, KnifeReach, VikingRadius);
			Assert.Equal(swings, measured < SlaughterSwing.Range(measured, KnifeReach, near, false));
		}

		/// <summary>
		/// Checks that a viking held off the animal swings from the game's range, and never from past it
		/// </summary>
		[Fact]
		public void HeldOffSwingsFromTheGamesRange()
		{
			Assert.True(1.5f < SlaughterSwing.Range(1.5f, KnifeReach, false, true));
			Assert.False(2f < SlaughterSwing.Range(2f, KnifeReach, false, true));
		}

		/// <summary>
		/// Checks that a viking counts as held off only after HeldOffTime seconds within the game's range
		/// </summary>
		/// <param name="since">Since when it has been, or -1</param>
		/// <param name="now">The time now</param>
		/// <param name="expected">Whether it's held off</param>
		[Theory]
		[InlineData(-1f, 100f, false)]
		[InlineData(98f, 100f, false)]
		[InlineData(97f, 100f, true)]
		[InlineData(0f, 3f, true)]
		public void HeldOffAfterItsTime(float since, float now, bool expected)
		{
			Assert.Equal(expected, SlaughterSwing.HeldOff(since, now));
		}

		/// <summary>
		/// Checks that a viking strikes a penned animal from inside the pen, or from its gateway once the animal is within
		/// reach, and never with a piece between them
		/// </summary>
		/// <param name="penned">Whether the animal is in a pen</param>
		/// <param name="fencedIn">Whether the viking is fenced in</param>
		/// <param name="pieceAcross">Whether a piece stands between them</param>
		/// <param name="inReach">Whether the animal is within reach</param>
		/// <param name="expected">Whether the viking has to go in</param>
		[Theory]
		[InlineData(true, false, false, false, true)]
		[InlineData(true, false, false, true, false)]
		[InlineData(true, false, true, true, true)]
		[InlineData(true, false, true, false, true)]
		[InlineData(true, true, false, false, false)]
		[InlineData(true, true, false, true, false)]
		[InlineData(true, true, true, false, true)]
		[InlineData(true, true, true, true, true)]
		[InlineData(false, false, false, false, false)]
		[InlineData(false, false, true, true, false)]
		public void GoesInUnlessItCanStrike(bool penned, bool fencedIn, bool pieceAcross, bool inReach, bool expected)
		{
			Assert.Equal(expected, SlaughterSwing.HasToGoIn(penned, fencedIn, pieceAcross, inReach));
		}
	}
}
