using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which villages keep a butcher knife for their NPC vikings to slaughter with, and when one goes about
	/// getting another
	/// </summary>
	public class ButcherKnifeTests
	{
		/// <summary>
		/// Checks that a village keeps a butcher knife from the Mountains on, and not before
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="expected">Whether it keeps one</param>
		[Theory]
		[InlineData(ResourceBook.Meadows, false)]
		[InlineData(ResourceBook.BlackForest, false)]
		[InlineData(ResourceBook.Swamp, false)]
		[InlineData(ResourceBook.Mountain, true)]
		[InlineData(ResourceBook.Plains, true)]
		[InlineData(ResourceBook.Mistlands, true)]
		[InlineData(ResourceBook.AshLands, true)]
		[InlineData(ResourceBook.DeepNorth, true)]
		public void KeptFromTheMountainsOn(int biome, bool expected)
		{
			Assert.Equal(expected, VillageLife.KeepsButcherKnife(biome));
		}

		/// <summary>
		/// Checks that a village that keeps a butcher knife only wants one once it has none left
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="held">How many butcher knives it has</param>
		/// <param name="expected">Whether it wants one</param>
		[Theory]
		[InlineData(ResourceBook.Mountain, 0, true)]
		[InlineData(ResourceBook.Mountain, 1, false)]
		[InlineData(ResourceBook.DeepNorth, 2, false)]
		[InlineData(ResourceBook.Swamp, 0, false)]
		public void WantedOnlyWhenLost(int biome, int held, bool expected)
		{
			Assert.Equal(expected, VillageLife.WantsButcherKnife(biome, held));
		}

		/// <summary>
		/// Checks what a viking strikes the livestock it slaughters with - the knife it holds first, a silver weapon only
		/// while the dead rise, and nothing at all while they rise in a village that keeps a knife, since the animal would
		/// rise
		/// </summary>
		/// <param name="zombies">Whether Zombie Apocalypse is running</param>
		/// <param name="keepsKnife">Whether the village keeps a butcher knife</param>
		/// <param name="knife">Whether the viking holds a working butcher knife</param>
		/// <param name="silver">Whether it has a silver weapon</param>
		/// <param name="expected">The name of what it strikes with, since the test can't take the internal enum itself</param>
		[Theory]
		[InlineData(false, true, true, false, nameof(VillageLife.SlaughterStrike.Knife))]
		[InlineData(true, true, true, true, nameof(VillageLife.SlaughterStrike.Knife))]
		[InlineData(false, true, false, false, nameof(VillageLife.SlaughterStrike.Own))]
		[InlineData(false, true, false, true, nameof(VillageLife.SlaughterStrike.Own))]
		[InlineData(false, false, false, false, nameof(VillageLife.SlaughterStrike.Own))]
		[InlineData(true, true, false, true, nameof(VillageLife.SlaughterStrike.Silver))]
		[InlineData(true, false, false, true, nameof(VillageLife.SlaughterStrike.Silver))]
		[InlineData(true, true, false, false, nameof(VillageLife.SlaughterStrike.None))]
		[InlineData(true, false, false, false, nameof(VillageLife.SlaughterStrike.Own))]
		public void StrikesWithWhatKeepsItDead(bool zombies, bool keepsKnife, bool knife, bool silver, string expected)
		{
			Assert.Equal(expected, VillageLife.StrikeWith(zombies, keepsKnife, knife, silver).ToString());
		}
	}
}
