using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the kill vikings command reads a profession and matches a name
	/// </summary>
	public class KillVikingsCommandTests
	{
		/// <summary>
		/// Checks that a profession is read whatever its case and with or without spaces
		/// </summary>
		/// <param name="text">What was typed</param>
		/// <param name="expected">The name of the profession it reads as</param>
		[Theory]
		[InlineData("smith", "Smith")]
		[InlineData("JARL", "Jarl")]
		[InlineData("farm guard", "FarmGuard")]
		[InlineData("FarmGuard", "FarmGuard")]
		[InlineData("maintenance worker", "MaintenanceWorker")]
		public void ReadsProfessions(string text, string expected)
		{
			Assert.True(KillVikingsCommand.TryProfession(text, out CityProfessions.Profession profession));
			Assert.Equal(expected, profession.ToString());
		}

		/// <summary>
		/// Checks that None and words that aren't a profession aren't read as one
		/// </summary>
		/// <param name="text">What was typed</param>
		[Theory]
		[InlineData("none")]
		[InlineData("blacksmith")]
		[InlineData("")]
		public void TurnsDownOtherWords(string text)
		{
			Assert.False(KillVikingsCommand.TryProfession(text, out CityProfessions.Profession profession));
			Assert.Equal(CityProfessions.Profession.None, profession);
		}

		/// <summary>
		/// Checks that every profession the command lists is read back as one
		/// </summary>
		[Fact]
		public void ListedProfessionsAreRead()
		{
			foreach (string word in KillVikingsCommand.ProfessionWords())
			{
				Assert.True(KillVikingsCommand.TryProfession(word, out CityProfessions.Profession _), word);
			}
		}

		/// <summary>
		/// Checks that a name matches the whole name or the name before its byname, whatever its case
		/// </summary>
		/// <param name="name">The viking's name</param>
		/// <param name="wanted">The name typed</param>
		/// <param name="expected">Whether it matches</param>
		[Theory]
		[InlineData("Ragnhild", "ragnhild", true)]
		[InlineData("Ragnhild Ironside", "Ragnhild Ironside", true)]
		[InlineData("Ragnhild Ironside", "ragnhild", true)]
		[InlineData("Ragnhild Ironside", "Ironside", false)]
		[InlineData("Ragnhild", "Ragn", false)]
		[InlineData("Ragnhildur", "Ragnhild", false)]
		[InlineData("", "Ragnhild", false)]
		[InlineData("Ragnhild", " ", false)]
		public void MatchesNames(string name, string wanted, bool expected)
		{
			Assert.Equal(expected, KillVikingsCommand.NameMatches(name, wanted));
		}
	}
}
