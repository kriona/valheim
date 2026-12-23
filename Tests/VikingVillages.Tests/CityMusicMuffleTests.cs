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
		/// Checks that poles, beams and pillars are told apart from walls, floors, roofs and doors by their prefab names
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="support">Whether it's a pole, beam or pillar</param>
		[Theory]
		[InlineData("wood_pole2", true)]
		[InlineData("wood_pole_log_4", true)]
		[InlineData("darkwood_beam_26", true)]
		[InlineData("ashwood_wall_beam_45", true)]
		[InlineData("stone_pillar", true)]
		[InlineData("Piece_grausten_pillarbeam_small", true)]
		[InlineData("blackmarble_column_1", true)]
		[InlineData("woodwall", false)]
		[InlineData("wood_wall_log", false)]
		[InlineData("wood_wall_roof_45", false)]
		[InlineData("wood_floor", false)]
		[InlineData("darkwood_roof", false)]
		[InlineData("wood_door", false)]
		public void FindsSupports(string prefab, bool support)
		{
			Assert.Equal(support, CityMusicMuffle.IsSupport(prefab));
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
