using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests finding the tracks of a city's kinds of music in the DLL
	/// </summary>
	public class CityMusicTests
	{
		/// <summary>
		/// Checks that a kind's tracks are the Ogg Vorbis files directly in its folder, whatever its case or the build's
		/// folder separator, in order
		/// </summary>
		[Fact]
		public void FindsAKindsTracks()
		{
			string[] names =
			{
				"Cities/Music/Tavern\\lively_tavern.ogg",
				"Cities/Music/Tavern/b_song.OGG",
				"Cities/Music/Tavern/a_song.ogg",
				"Cities/Music/Tavern/notes.txt",
				"Cities/Music/Tavern/Old/c_song.ogg",
				"Cities/Music/Taverns/d_song.ogg",
				"Cities/Music/Barracks/e_song.ogg",
				"Farming/Sounds/deer_pet.wav"
			};
			List<string> tracks = CityMusic.TracksIn(names, "tavern");
			Assert.Equal(new[] { "Cities/Music/Tavern/a_song.ogg", "Cities/Music/Tavern/b_song.OGG", "Cities/Music/Tavern\\lively_tavern.ogg" }, tracks);
			Assert.Empty(CityMusic.TracksIn(names, "Smithy"));
		}

		/// <summary>
		/// Checks that the tavern's music is built into the DLL
		/// </summary>
		[Fact]
		public void TavernHasMusic()
		{
			Assert.NotEmpty(CityMusic.TracksIn(typeof(Plugin).Assembly.GetManifestResourceNames(), "Tavern"));
		}
	}
}
