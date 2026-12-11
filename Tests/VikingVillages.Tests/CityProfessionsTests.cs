namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a city's professions are named (see CityProfessions)
	/// </summary>
	public class CityProfessionsTests
	{
		/// <summary>
		/// Checks that a profession's name takes "an" before a vowel and "a" before anything else, its two-word names
		/// included
		/// </summary>
		[Fact]
		public void AProfessionTakesAnBeforeAVowel()
		{
			Assert.Equal("an Adventurer", CityProfessions.NameWithArticle(CityProfessions.Profession.Adventurer));
			Assert.Equal("a Chef", CityProfessions.NameWithArticle(CityProfessions.Profession.Chef));
			Assert.Equal("a Farm Guard", CityProfessions.NameWithArticle(CityProfessions.Profession.FarmGuard));
			Assert.Equal("a Maintenance Worker", CityProfessions.NameWithArticle(CityProfessions.Profession.MaintenanceWorker));
			Assert.Equal("a Watch", CityProfessions.NameWithArticle(CityProfessions.Profession.Watch));
		}
	}
}
