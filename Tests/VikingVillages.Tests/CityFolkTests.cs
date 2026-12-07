namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the marks after a city's vikings' names (see CityFolk.NameMark)
	/// </summary>
	public class CityFolkTests
	{
		/// <summary>
		/// Checks that the Jarl always shows "(Jarl)" in pink, met or not, and never a profession
		/// </summary>
		[Fact]
		public void TheJarlAlwaysShowsJarl()
		{
			string jarl = "<color=" + CityFolk.JarlColor + ">(Jarl)</color>";
			Assert.Equal(jarl, CityFolk.NameMark(true, true, true, false, CityProfessions.Profession.Jarl));
			Assert.Equal(jarl, CityFolk.NameMark(true, true, false, true, CityProfessions.Profession.Jarl));
		}

		/// <summary>
		/// Checks that a met viking shows its profession, the Watch in white, the Merchant in yellow and everyone else in
		/// blue, PC or NPC
		/// </summary>
		[Fact]
		public void AMetVikingShowsItsProfession()
		{
			Assert.Equal("<color=" + CityFolk.WatchColor + ">(Watch)</color>", CityFolk.NameMark(false, true, false, true, CityProfessions.Profession.Watch));
			Assert.Equal("<color=" + CityFolk.MerchantColor + ">(Merchant)</color>", CityFolk.NameMark(false, true, true, true, CityProfessions.Profession.Merchant));
			Assert.Equal("<color=" + CityFolk.FolkColor + ">(Smith)</color>", CityFolk.NameMark(false, true, true, true, CityProfessions.Profession.Smith));
			Assert.Equal("<color=" + CityFolk.FolkColor + ">(Farm Guard)</color>", CityFolk.NameMark(false, true, false, true, CityProfessions.Profession.FarmGuard));
			Assert.NotEqual(CityFolk.WatchColor, CityFolk.FolkColor);
			Assert.NotEqual(CityFolk.MerchantColor, CityFolk.FolkColor);
		}

		/// <summary>
		/// Checks that before it's met, an NPC viking shows "(Townsfolk)" and a PC viking nothing, as does a met viking
		/// with no profession, and that a viking that isn't a city's gets no mark
		/// </summary>
		[Fact]
		public void AStrangerShowsTownsfolkOrNothing()
		{
			string townsfolk = "<color=" + CityFolk.FolkColor + ">(Townsfolk)</color>";
			Assert.Equal(townsfolk, CityFolk.NameMark(false, true, true, false, CityProfessions.Profession.Baker));
			Assert.Equal("", CityFolk.NameMark(false, true, false, false, CityProfessions.Profession.Baker));
			Assert.Equal(townsfolk, CityFolk.NameMark(false, true, true, true, CityProfessions.Profession.None));
			Assert.Equal("", CityFolk.NameMark(false, false, true, true, CityProfessions.Profession.Smith));
		}
	}
}
