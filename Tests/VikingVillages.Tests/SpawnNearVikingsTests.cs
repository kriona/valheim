using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a Viking counts as a player for the game's spawners
	/// </summary>
	public class SpawnNearVikingsTests
	{
		/// <summary>
		/// Checks that a spawner woken by noise hears a Viking only when their noise carries as far as its range and is at
		/// least the least it takes, the same as a player
		/// </summary>
		/// <param name="range">The spawner's range, in meters</param>
		/// <param name="noise">How far the Viking's noise carries, in meters</param>
		/// <param name="minNoise">The least noise that counts, in meters</param>
		/// <param name="expected">Whether it's heard</param>
		[Theory]
		[InlineData(20f, 30f, 10f, true)]
		[InlineData(20f, 20f, 20f, true)]
		[InlineData(20f, 15f, 10f, false)]
		[InlineData(20f, 30f, 40f, false)]
		[InlineData(20f, 0f, 0f, false)]
		public void ANoisySpawnerHearsAVikingAsItHearsAPlayer(float range, float noise, float minNoise, bool expected)
		{
			Assert.Equal(expected, SpawnNearVikings.Heard(range, noise, minNoise));
		}
	}
}
