using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the summary of the damage a boat took, for the log line written when it's destroyed
	/// </summary>
	public class BoatLogTests
	{
		/// <summary>
		/// Checks that damage is summed by what did it, in the order they first did, with the health before the last of it
		/// </summary>
		[Fact]
		public void DamageIsSummedByWhatDidIt()
		{
			BoatHits hits = new BoatHits();
			hits.Add("Serpent", 30f, 100f, 100f, 50f);
			hits.Add("lying upside down", 20f, 70f, 100f, 55f);
			hits.Add("Serpent", 25f, 50f, 100f, 60f);
			Assert.Equal(50f, hits.Before);
			Assert.Equal("55 from Serpent in 2 hits, 20 from lying upside down in 1 hit, over 15s", hits.Describe(65f));
		}

		/// <summary>
		/// Checks that damage from before the boat was repaired is left out
		/// </summary>
		[Fact]
		public void DamageStartsOverOnceTheBoatIsWhole()
		{
			BoatHits hits = new BoatHits();
			hits.Add("Serpent", 30f, 100f, 100f, 50f);
			hits.Add("wear", 10f, 100f, 100f, 200f);
			Assert.Equal(100f, hits.Before);
			Assert.Equal("10 from wear in 1 hit, over 5s", hits.Describe(205f));
		}
	}
}
