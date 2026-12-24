namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests why a village's piece is said to have gone, and how many going at once are summed up
	/// </summary>
	public class PieceGoneTests
	{
		/// <summary>
		/// Checks the reason picked - who asked for a piece taken away, before a hit, before its support
		/// </summary>
		/// <param name="removing">Whether it was asked to be taken away</param>
		/// <param name="hammering">Whether this client's player is at it with the hammer</param>
		/// <param name="elsewhere">Whether another client asked</param>
		/// <param name="hit">Whether a hit broke it</param>
		/// <param name="support">Its support, with 10 the least it stands with</param>
		/// <param name="expected">The reason's name</param>
		[Theory]
		[InlineData(true, true, false, false, 100f, "Hammer")]
		[InlineData(true, true, false, false, 0f, "Hammer")]
		[InlineData(true, false, true, false, 100f, "OthersHammer")]
		[InlineData(true, false, false, false, 100f, "Mod")]
		[InlineData(false, false, true, true, 100f, "Hit")]
		[InlineData(false, false, true, true, 0f, "Hit")]
		[InlineData(false, false, true, false, 9.9f, "Support")]
		[InlineData(false, false, true, false, 10f, "Wear")]
		public void ReasonIsPicked(bool removing, bool hammering, bool elsewhere, bool hit, float support, string expected)
		{
			Assert.Equal(expected, PieceGone.Pick(removing, hammering, elsewhere, hit, support, 10f).ToString());
		}

		/// <summary>
		/// Checks that a handful of pieces are written one by one, with nothing summed up
		/// </summary>
		[Fact]
		public void HandfulIsWrittenOneByOne()
		{
			PieceGoneBurst burst = new PieceGoneBurst();
			Fill(burst, 0f);
			Assert.False(burst.Due(100f));
			Assert.Null(burst.Take());
		}

		/// <summary>
		/// Checks that the pieces past a handful are summed up by prefab and reason, written once the burst is over
		/// </summary>
		[Fact]
		public void RestIsSummedUp()
		{
			PieceGoneBurst burst = new PieceGoneBurst();
			Fill(burst, 0f);
			Assert.False(burst.Note("stake_wall", "fell", 1f));
			Assert.False(burst.Note("wood_gate", "fell", 1f));
			Assert.False(burst.Note("stake_wall", "fell", 2f));
			Assert.False(burst.Note("stake_wall", "wore down", 2f));
			Assert.False(burst.Due(3f));
			Assert.True(burst.Due(2f + PieceGoneBurst.Quiet));
			Assert.Equal("4 more - 2x stake_wall fell, 1x wood_gate fell, 1x stake_wall wore down", burst.Take());
			Assert.False(burst.Due(100f));
		}

		/// <summary>
		/// Checks that a burst that goes on is summed up every so often, its pieces still not written one by one
		/// </summary>
		[Fact]
		public void LongBurstIsWrittenAsItGoes()
		{
			PieceGoneBurst burst = new PieceGoneBurst();
			Fill(burst, 0f);
			for (float now = 1f; now <= 1f + PieceGoneBurst.Longest; now++)
			{
				Assert.False(burst.Note("stake_wall", "fell", now));
			}
			Assert.True(burst.Due(1f + PieceGoneBurst.Longest));
			burst.Take();
			Assert.False(burst.Note("stake_wall", "fell", 2f + PieceGoneBurst.Longest));
		}

		/// <summary>
		/// Checks that pieces are written one by one again after a quiet stretch
		/// </summary>
		[Fact]
		public void QuietStartsOver()
		{
			PieceGoneBurst burst = new PieceGoneBurst();
			Fill(burst, 0f);
			Assert.False(burst.Note("stake_wall", "fell", 1f));
			Assert.True(burst.Note("stake_wall", "fell", 1f + PieceGoneBurst.Quiet));
		}

		/// <summary>
		/// Has a handful of pieces go at once, checking each is written on its own
		/// </summary>
		/// <param name="burst">What they're noted in</param>
		/// <param name="now">When they go</param>
		private static void Fill(PieceGoneBurst burst, float now)
		{
			for (int i = 0; i < PieceGoneBurst.Handful; i++)
			{
				Assert.True(burst.Note("stake_wall", "fell", now));
			}
		}
	}
}
