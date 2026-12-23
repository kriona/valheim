namespace Subtitles.Tests
{
	/// <summary>
	/// Tests which phrase the sound for equipping gets
	/// </summary>
	public class EquipSoundsTests
	{
		[Fact]
		public void SwappingItemsCountsAsEquipping()
		{
			EquipSounds.Note(false);
			Assert.Equal("hud_unequipping", EquipSounds.OwnPhrase);
			EquipSounds.Note(true);
			Assert.Equal("hud_equipping", EquipSounds.OwnPhrase);
		}
	}
}
