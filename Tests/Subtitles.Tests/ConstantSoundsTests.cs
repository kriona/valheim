namespace Subtitles.Tests
{
	/// <summary>
	/// Tests when a sound that goes on and on gets its subtitle
	/// </summary>
	public class ConstantSoundsTests
	{
		[Fact]
		public void ShowsOnceWhileItCanBeHeard()
		{
			ConstantSounds sounds = new ConstantSounds();
			Assert.True(sounds.Note("Bees buzzing", 0f));
			for (float now = 0.5f; now < 60f; now += 0.5f)
			{
				Assert.False(sounds.Note("Bees buzzing", now));
			}
			Assert.True(sounds.Note("Deathsquito buzzing", 60f));
		}

		[Fact]
		public void ShowsAgainAfterAWhileUnheard()
		{
			ConstantSounds sounds = new ConstantSounds();
			sounds.Note("Bees buzzing", 0f);
			Assert.False(sounds.Note("Bees buzzing", 10f));
			Assert.True(sounds.Note("Bees buzzing", 25f));
		}
	}
}
