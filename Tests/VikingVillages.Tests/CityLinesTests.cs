using System.Collections.Generic;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what vikings say in a city in place of lines written for a village
	/// </summary>
	public class CityLinesTests
	{
		/// <summary>
		/// The talk about the meat cooking, as written for a village
		/// </summary>
		private static readonly string[] MeatTalk = { "The meat's nearly done on the fire.", "Don't let it burn this time, {name}.", "That was one time!" };

		/// <summary>
		/// A place in a city, with the professions of the viking saying something and the one it talks with
		/// </summary>
		/// <param name="speaker">The profession of the viking saying it</param>
		/// <param name="listener">The profession of the viking it talks with</param>
		/// <returns>The place</returns>
		private static CityLines.Place City(Profession speaker, Profession listener)
		{
			return(new CityLines.Place { City = true, Speaker = speaker, Listener = listener });
		}

		/// <summary>
		/// Checks that outside a city every line is said as it's written
		/// </summary>
		[Fact]
		public void VillagesSayLinesAsWritten()
		{
			Assert.Same(MeatTalk, CityLines.For(MeatTalk, MeatTalk[0], false, Profession.Watch, Profession.Watch));
			string[] alarm = { "They're coming for the village! On your feet!" };
			Assert.Same(alarm, CityLines.For(alarm, alarm[0], false, Profession.None, Profession.None));
		}

		/// <summary>
		/// Checks that a line with no city version is said as it's written in a city
		/// </summary>
		[Fact]
		public void LinesWithoutAVersionAreSaidAsWritten()
		{
			string[] talk = { "Hail!", "Well met." };
			Assert.Same(talk, CityLines.For(talk, talk[0], true, Profession.Watch, Profession.Smith));
		}

		/// <summary>
		/// Checks that in a city only the Baker and Chef start the talk about the meat, and as it cooks in the oven
		/// </summary>
		[Fact]
		public void OnlyCooksTalkAboutTheMeat()
		{
			Assert.Null(CityLines.For(MeatTalk, MeatTalk[0], true, Profession.Watch, Profession.Watch));
			Assert.Null(CityLines.For(MeatTalk, MeatTalk[0], true, Profession.Jarl, Profession.Chef));
			string[] said = CityLines.For(MeatTalk, MeatTalk[0], true, Profession.Chef, Profession.Watch);
			Assert.Equal("The meat's nearly done in the oven.", said[0]);
			Assert.Equal(MeatTalk[1], said[1]);
		}

		/// <summary>
		/// Checks that in a city only two of the Watch talk about who has the watch, and the Watch never say the watch will
		/// wake them
		/// </summary>
		[Fact]
		public void OnlyTheWatchTalkAboutTheWatch()
		{
			string[] whose = { "Who has the watch tonight?", "Not me, thank the gods.", "Then sleep with one eye open anyway." };
			Assert.Null(CityLines.For(whose, whose[0], true, Profession.Farmer, Profession.Smith));
			Assert.Null(CityLines.For(whose, whose[0], true, Profession.Watch, Profession.Smith));
			Assert.Equal("Who's on the walls tonight?", CityLines.For(whose, whose[0], true, Profession.Watch, Profession.Watch)[0]);
			string[] stars = { "The stars are bright tonight.", "Bright as the halls of Valhalla.", "Sleep. The watch will wake us if they come." };
			Assert.Null(CityLines.For(stars, stars[0], true, Profession.Farmer, Profession.Watch));
			Assert.Same(stars, CityLines.For(stars, stars[0], true, Profession.Farmer, Profession.Smith));
		}

		/// <summary>
		/// Checks that a line said as written by those it suits has its city version from everyone else
		/// </summary>
		[Fact]
		public void OthersSayTheCityVersion()
		{
			string[] hoops = { "Hoops from Haldor, {name}. Now for the barrels.", "I'll fetch the wood." };
			Assert.Same(hoops, CityLines.For(hoops, hoops[0], true, Profession.Brewer, Profession.Woodcutter));
			Assert.Equal("The Brewer will be glad.", CityLines.For(hoops, hoops[0], true, Profession.Brewer, Profession.Watch)[1]);
		}

		/// <summary>
		/// Checks that what can't be said in a city is left out of a pick there, and that everything is left in when
		/// nothing could be said
		/// </summary>
		[Fact]
		public void PicksLeaveOutWhatIsntSaid()
		{
			string[] other = { "Hail!", "Well met." };
			List<string[]> talks = new List<string[]> { MeatTalk, other };
			Assert.Equal(new[] { other }, CityLines.Fitting(talks, VikingSpeech.FirstLine, City(Profession.Watch, Profession.Watch)));
			Assert.Equal(2, CityLines.Fitting(talks, VikingSpeech.FirstLine, City(Profession.Baker, Profession.Watch)).Count);
			Assert.Equal(2, CityLines.Fitting(talks, VikingSpeech.FirstLine, new CityLines.Place()).Count);
			Assert.Single(CityLines.Fitting(new List<string[]> { MeatTalk }, VikingSpeech.FirstLine, City(Profession.Watch, Profession.Watch)));
		}

		/// <summary>
		/// Checks that a line or talk picked in a city is said as its city version, and as written elsewhere
		/// </summary>
		[Fact]
		public void PicksAreSaidAsTheCityVersion()
		{
			string alarm = "They're coming for the village! On your feet!";
			Assert.Equal("They're coming for the city! On your feet!", CityLines.Placed(alarm, (string line) => line, City(Profession.Watch, Profession.None)));
			Assert.Equal(alarm, CityLines.Placed(alarm, (string line) => line, new CityLines.Place()));
			Assert.Equal("The meat's nearly done in the oven.", CityLines.Placed(MeatTalk, VikingSpeech.FirstLine, City(Profession.Baker, Profession.None))[0]);
		}

		/// <summary>
		/// Checks that a list the game picks from has the city's versions in a city, and leaves out what isn't said there
		/// </summary>
		[Fact]
		public void ListsHaveTheCityVersions()
		{
			string[] lines = { "So many wooden walls. Does nobody here worry about fire?", "There's too much sky up here. It makes my head spin.", "Am I a jarl now?" };
			Assert.Equal(new[] { "Stone walls! Now this is a proper place to live.", "There's too much sky up here. It makes my head spin.", "Am I a jarl now?" }, CityLines.All(lines, true));
			Assert.Same(lines, CityLines.All(lines, false));
			Assert.Empty(CityLines.All(new[] { "I found {forage} down by the river." }, true));
		}
	}
}
