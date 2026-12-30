using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests when a valkyrie needs someone to feed her
	/// </summary>
	public class ValkyriePackTests
	{
		/// <summary>
		/// Checks that she needs food only while she's hurt, hungry and out of food all at once
		/// </summary>
		/// <param name="hungry">Whether she's hungry</param>
		/// <param name="hasFood">Whether her pack holds something she eats</param>
		/// <param name="health">Her share of her health</param>
		/// <param name="needs">Whether she needs food</param>
		[Theory]
		[InlineData(true, false, 0.5f, true)]
		[InlineData(false, false, 0.5f, false)]
		[InlineData(true, true, 0.5f, false)]
		[InlineData(true, false, 1f, false)]
		[InlineData(true, false, ValkyriePack.HurtHealth, false)]
		public void SheNeedsFoodHurtHungryAndOutOfIt(bool hungry, bool hasFood, float health, bool needs)
		{
			Assert.Equal(needs, ValkyriePack.NeedsFood(hungry, hasFood, false, health));
		}

		/// <summary>
		/// Checks that one resting in a city whose food runs out nearly healed is still fed, since she only goes back to
		/// the fight fully healed
		/// </summary>
		[Fact]
		public void RestingSheIsFedUntilSheIsHealed()
		{
			Assert.True(ValkyriePack.NeedsFood(true, false, true, 0.95f));
			Assert.False(ValkyriePack.NeedsFood(true, true, true, 0.95f));
			Assert.False(ValkyriePack.NeedsFood(false, false, true, 0.95f));
		}
	}
}
