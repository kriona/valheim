using System.Collections.Generic;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests the subtitles of doors, gates and drawbridges
	/// </summary>
	public class DoorSoundsTests
	{
		[Theory]
		[InlineData("$piece_wooddoor", true, "caption_dooropen")]
		[InlineData("$piece_dvergr_door", false, "caption_doorclose")]
		[InlineData("$piece_darkwoodgate", true, "caption_gateopen")]
		[InlineData("$piece_irongate", false, "caption_gateclose")]
		[InlineData("$morkhalla_drawbridge", true, "caption_drawbridgeopen")]
		[InlineData("$morkhalla_drawbridge", false, "caption_drawbridgeclose")]
		public void NamesWhatMoves(string name, bool opens, string phrase)
		{
			Assert.Equal(phrase, DoorSounds.PhraseOf(name, opens));
			Dictionary<string, string> english = PoFile.ReadEnglish(TranslationFiles.ReadEmbedded(TranslationFiles.Template));
			Assert.Contains(phrase, english.Keys);
		}

		[Fact]
		public void LeavesOtherSoundsAlone()
		{
			Assert.True(DoorSounds.IsDoorPhrase("caption_gateopen"));
			Assert.False(DoorSounds.IsDoorPhrase("caption_opening"));
			Assert.False(DoorSounds.IsDoorPhrase(null));
		}
	}
}
