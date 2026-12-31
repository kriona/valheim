namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what an archer does next about a bird it's after - shooting, walking toward it, waiting for it to land or
	/// letting it go (see VillageLife.NextBirdStep)
	/// </summary>
	public class BirdHuntTests
	{
		/// <summary>
		/// Works out the archer's next step for a bird over the village's own ground
		/// </summary>
		/// <param name="landed">Whether the bird has landed</param>
		/// <param name="distance">How far it is from the archer, in meters</param>
		/// <param name="shots">How many arrows the archer has loosed at it</param>
		/// <param name="flyingFor">How long it has been in the air, in seconds</param>
		/// <returns>The step</returns>
		private static VillageLife.BirdStep Step(bool landed, float distance, int shots, float flyingFor)
		{
			return(VillageLife.NextBirdStep(landed, distance, 20f, shots, flyingFor, false, false, out string _));
		}

		/// <summary>
		/// Checks that an archer whose shot is blocked walks 2 meters nearer before it looks again, but no nearer than
		/// 10 meters from the bird
		/// </summary>
		/// <param name="distance">How far the bird is, in meters</param>
		/// <param name="expected">How near the archer gets</param>
		[Theory]
		[InlineData(20f, 18f)]
		[InlineData(15f, 13f)]
		[InlineData(11f, 10f)]
		public void ClosesInWhileTheShotIsBlocked(float distance, float expected)
		{
			Assert.True(VillageLife.CloserBirdRange(distance, out float range));
			Assert.Equal(expected, range);
			Assert.Equal(VillageLife.BirdStep.Walk, VillageLife.NextBirdStep(true, distance, range, 0, 0f, false, false, out string _));
			Assert.Equal(VillageLife.BirdStep.Shoot, VillageLife.NextBirdStep(true, range, range, 0, 0f, false, false, out string _));
		}

		/// <summary>
		/// Checks that an archer gets no nearer than 10 meters for a clear shot
		/// </summary>
		[Fact]
		public void ClosesInNoNearerThanTenMeters()
		{
			Assert.False(VillageLife.CloserBirdRange(10f, out float _));
			Assert.False(VillageLife.CloserBirdRange(9f, out float _));
		}

		/// <summary>
		/// Checks that an archer closing in for a clear shot stops when the bird takes off, and lets it go when it lands
		/// too far off
		/// </summary>
		[Fact]
		public void StopsClosingInWhenTheBirdLeaves()
		{
			Assert.Equal(VillageLife.BirdStep.Wait, VillageLife.NextBirdStep(false, 15f, 12f, 0, 1f, false, false, out string _));
			Assert.Equal(VillageLife.BirdStep.LetGo, VillageLife.NextBirdStep(true, 60f, 12f, 0, 0f, false, false, out string _));
		}

		/// <summary>
		/// Checks that an archer waits where it stands for a bird in the air, near or far, rather than walking after it
		/// </summary>
		/// <param name="distance">How far the bird is, in meters</param>
		[Theory]
		[InlineData(5f)]
		[InlineData(50f)]
		[InlineData(60f)]
		public void WaitsForABirdInTheAir(float distance)
		{
			Assert.Equal(VillageLife.BirdStep.Wait, Step(false, distance, 0, 5f));
		}

		/// <summary>
		/// Checks that an archer walks toward a bird that landed up to 50 meters off, and lets one farther off go, saying
		/// why
		/// </summary>
		[Fact]
		public void LetsGoABirdThatLandsTooFarOff()
		{
			Assert.Equal(VillageLife.BirdStep.Walk, Step(true, 45f, 0, 0f));
			Assert.Equal(VillageLife.BirdStep.LetGo, VillageLife.NextBirdStep(true, 60f, 20f, 0, 0f, false, false, out string why));
			Assert.Equal("it landed too far off", why);
		}

		/// <summary>
		/// Checks which 10 meters a distance is counted in for the test log
		/// </summary>
		/// <param name="distance">The distance, in meters</param>
		/// <param name="expected">The band</param>
		[Theory]
		[InlineData(0f, "0-10m")]
		[InlineData(39.9f, "30-40m")]
		[InlineData(40f, "40-50m")]
		public void NamesTheBandOfADistance(float distance, string expected)
		{
			Assert.Equal(expected, VillageLife.BirdBand(distance));
		}

		/// <summary>
		/// Checks that an archer walks toward a landed bird out of its range and shoots at one within it
		/// </summary>
		[Fact]
		public void WalksToALandedBirdThenShoots()
		{
			Assert.Equal(VillageLife.BirdStep.Walk, Step(true, 35f, 0, 0f));
			Assert.Equal(VillageLife.BirdStep.Shoot, Step(true, 15f, 2, 0f));
		}

		/// <summary>
		/// Checks that an archer lets a bird go once it has missed it with every arrow it looses at one, landed or not
		/// </summary>
		[Fact]
		public void LetsGoAfterTheLastArrow()
		{
			Assert.Equal(VillageLife.BirdStep.Shoot, Step(true, 15f, 5, 0f));
			Assert.Equal(VillageLife.BirdStep.LetGo, Step(true, 15f, 6, 0f));
			Assert.Equal(VillageLife.BirdStep.LetGo, Step(false, 15f, 6, 1f));
		}

		/// <summary>
		/// Checks that an archer waits up to 20 seconds for a bird to land again, then lets it go, saying why
		/// </summary>
		[Fact]
		public void LetsGoABirdThatDoesNotLand()
		{
			Assert.Equal(VillageLife.BirdStep.Wait, Step(false, 30f, 0, 19f));
			Assert.Equal(VillageLife.BirdStep.LetGo, VillageLife.NextBirdStep(false, 30f, 20f, 0, 21f, false, false, out string why));
			Assert.Equal("it didn't land again within 20s", why);
		}

		/// <summary>
		/// Checks that a landed bird is never let go for how long it once flew
		/// </summary>
		[Fact]
		public void LandedBirdIsNotLetGoForItsFlight()
		{
			Assert.Equal(VillageLife.BirdStep.Shoot, Step(true, 10f, 0, 30f));
		}

		/// <summary>
		/// Checks that an archer lets go of a bird that flew too far out or over harder ground, even a landed one in
		/// range
		/// </summary>
		/// <param name="tooFar">Whether the bird is too far out</param>
		/// <param name="harderGround">Whether it's over harder ground</param>
		/// <param name="expected">The reason given</param>
		[Theory]
		[InlineData(true, false, "it flew too far out")]
		[InlineData(false, true, "it flew over harder ground")]
		public void LetsGoABirdOutOfBounds(bool tooFar, bool harderGround, string expected)
		{
			Assert.Equal(VillageLife.BirdStep.LetGo, VillageLife.NextBirdStep(true, 10f, 20f, 0, 0f, tooFar, harderGround, out string why));
			Assert.Equal(expected, why);
		}

		/// <summary>
		/// Checks that no reason is given for a bird the archer keeps after
		/// </summary>
		[Fact]
		public void NoReasonWhileKeptAfter()
		{
			VillageLife.NextBirdStep(true, 10f, 20f, 0, 0f, false, false, out string why);
			Assert.Null(why);
		}
	}
}
