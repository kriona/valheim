using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how far off a Dvergr wood piece keeps its full detail - the screen height a group takes up at a distance,
	/// and the heights its levels switch at once its first level is kept down to it
	/// </summary>
	public class FarDetailTests
	{
		/// <summary>
		/// Checks the screen height a 2 m wall takes up at 100 m with the game's field of view and medium level of detail,
		/// and that a game wall's first level switching at it would switch at the 24 m seen in game
		/// </summary>
		[Fact]
		public void WorksOutTheScreenHeightAtADistance()
		{
			Assert.Equal(0.02378f, FarDetail.Height(2.02f, 100f, 65f, 1.5f), 0.0001f);
			Assert.Equal(0.1025f, FarDetail.Height(2.02f, 23.2f, 65f, 1.5f), 0.0005f);
		}

		/// <summary>
		/// Checks that the first level is kept down to the detail height and the last level still switches where the game
		/// hides the group
		/// </summary>
		[Fact]
		public void KeepsTheFirstLevelDownToTheDetailHeight()
		{
			float[] stretched = FarDetail.Stretch(new[] { 0.1f, 0.01f }, 0.02f, false);
			Assert.Equal(new[] { 0.02f, 0.01f }, stretched);
		}

		/// <summary>
		/// Checks that a group the game hides before the detail distance keeps only its first level, until the game hides
		/// it, or out to that distance when it's shown far
		/// </summary>
		[Fact]
		public void ShowsAGroupFartherThanTheGameOnlyWhenAsked()
		{
			Assert.Equal(new[] { 0.025f, -1f }, FarDetail.Stretch(new[] { 0.1f, 0.025f }, 0.02f, false));
			Assert.Equal(new[] { 0.02f, -1f }, FarDetail.Stretch(new[] { 0.1f, 0.025f }, 0.02f, true));
			Assert.Equal(new[] { 0.02f, 0.01f }, FarDetail.Stretch(new[] { 0.1f, 0.01f }, 0.02f, true));
		}

		/// <summary>
		/// Checks which of the game's own pieces keep their detail - the spiral staircases, the hexagonal gate and the
		/// stakes, and none the mod dresses itself
		/// </summary>
		[Fact]
		public void KeepsTheGamesTanPiecesDetailed()
		{
			Assert.True(TanGameDetail.Names().SetEquals(new[] { "piece_dvergr_spiralstair", "piece_dvergr_spiralstair_right", HexagonalGate.PrefabName, "piece_dvergr_stake_wall", "piece_dvergr_sharpstakes" }));
		}

		/// <summary>
		/// Checks that a middle level the first level now covers is left out, and a lower one that still shows is kept
		/// </summary>
		[Fact]
		public void LeavesOutLevelsTheFirstCovers()
		{
			float[] stretched = FarDetail.Stretch(new[] { 0.2f, 0.05f, 0.01f, 0.001f }, 0.02f, false);
			Assert.Equal(new[] { 0.02f, -1f, 0.01f, 0.001f }, stretched);
		}

		/// <summary>
		/// Checks that a group whose first level already shows past the detail distance, or with one level, is left as it
		/// is
		/// </summary>
		[Fact]
		public void LeavesAGroupThatNeedsNothing()
		{
			Assert.Null(FarDetail.Stretch(new[] { 0.01f, 0.001f }, 0.02f, true));
			Assert.Null(FarDetail.Stretch(new[] { 0.03f }, 0.02f, true));
		}
	}
}
