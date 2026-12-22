namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how muffled a city's music sounds for the pieces between it and the player
	/// </summary>
	public class CityMusicMuffleTests
	{
		/// <summary>
		/// Checks that the cutoff and volume match their steps at whole numbers of pieces and past the last
		/// </summary>
		/// <param name="muffle">How muffled it is</param>
		/// <param name="step">The step it matches</param>
		[Theory]
		[InlineData(0f, 0)]
		[InlineData(1f, 1)]
		[InlineData(2f, 2)]
		[InlineData(3f, 2)]
		public void MatchesTheSteps(float muffle, int step)
		{
			Assert.Equal(CityMusicMuffle.Cutoffs[step], CityMusicMuffle.Cutoff(muffle), 1);
			Assert.Equal(CityMusicMuffle.Volumes[step], CityMusicMuffle.Volume(muffle), 3);
		}

		/// <summary>
		/// Checks that halfway between two steps the cutoff is halfway by pitch, and the volume halfway between
		/// </summary>
		[Fact]
		public void EasesBetweenSteps()
		{
			float cutoff = CityMusicMuffle.Cutoff(0.5f);
			Assert.Equal(System.Math.Sqrt(CityMusicMuffle.Cutoffs[0] * CityMusicMuffle.Cutoffs[1]), cutoff, 0);
			Assert.Equal((CityMusicMuffle.Volumes[1] + CityMusicMuffle.Volumes[2]) / 2f, CityMusicMuffle.Volume(1.5f), 3);
		}

		/// <summary>
		/// Checks that more muffling never brings back highs or volume
		/// </summary>
		[Fact]
		public void OnlyGetsMoreMuffled()
		{
			for (int i = 0; i < 40; i++)
			{
				float muffle = i * 0.05f;
				Assert.True(CityMusicMuffle.Cutoff(muffle + 0.05f) < CityMusicMuffle.Cutoff(muffle));
				Assert.True(CityMusicMuffle.Volume(muffle + 0.05f) < CityMusicMuffle.Volume(muffle));
			}
		}
	}
}
