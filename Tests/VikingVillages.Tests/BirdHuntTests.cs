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
			return(VillageLife.NextBirdStep(landed, distance, shots, flyingFor, false, false, out string _));
		}

		/// <summary>
		/// Checks that an archer waits where it stands for a bird in the air, near or far, rather than walking after it
		/// </summary>
		/// <param name="distance">How far the bird is, in meters</param>
		[Theory]
		[InlineData(5f)]
		[InlineData(50f)]
		public void WaitsForABirdInTheAir(float distance)
		{
			Assert.Equal(VillageLife.BirdStep.Wait, Step(false, distance, 0, 5f));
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
			Assert.Equal(VillageLife.BirdStep.LetGo, VillageLife.NextBirdStep(false, 30f, 0, 21f, false, false, out string why));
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
			Assert.Equal(VillageLife.BirdStep.LetGo, VillageLife.NextBirdStep(true, 10f, 0, 0f, tooFar, harderGround, out string why));
			Assert.Equal(expected, why);
		}

		/// <summary>
		/// Checks that no reason is given for a bird the archer keeps after
		/// </summary>
		[Fact]
		public void NoReasonWhileKeptAfter()
		{
			VillageLife.NextBirdStep(true, 10f, 0, 0f, false, false, out string why);
			Assert.Null(why);
		}
	}
}
