using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the names a village's vikings turn down for it - just Village, and a legend's - and the names kept for
	/// the villages of one biome
	/// </summary>
	public class VillageNamesTests
	{
		/// <summary>
		/// Checks that Village is too plain for a village in any case and with spaces or "$" around it, while a name
		/// with more to it isn't
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="expected">Whether it's too plain</param>
		[Theory]
		[InlineData("Village", true)]
		[InlineData("village", true)]
		[InlineData("VILLAGE", true)]
		[InlineData("  Village  ", true)]
		[InlineData("$Village", true)]
		[InlineData("Viking Village", false)]
		[InlineData("Villages", false)]
		[InlineData("Hedeby", false)]
		[InlineData("", false)]
		[InlineData(null, false)]
		public void TellsGenericNames(string name, bool expected)
		{
			Assert.Equal(expected, VillageNames.IsGeneric(name));
		}

		/// <summary>
		/// Checks that a god's, a boss's, a trader's or a legendary weapon's name counts as a legend's in any case, while
		/// a village's or a place's doesn't
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="expected">Whether it's a legend's</param>
		[Theory]
		[InlineData("Odin", true)]
		[InlineData("odin", true)]
		[InlineData(" Thor ", true)]
		[InlineData("Fenrir", true)]
		[InlineData("Eikthyr", true)]
		[InlineData("Yagluth", true)]
		[InlineData("Haldor", true)]
		[InlineData("Dyrnwyn", true)]
		[InlineData("Odinsby", false)]
		[InlineData("Hedeby", false)]
		[InlineData("Valhalla", false)]
		[InlineData("", false)]
		public void TellsLegendsNames(string name, bool expected)
		{
			Assert.Equal(expected, VikingNames.IsLegend(name));
		}

		/// <summary>
		/// Checks which biome's villages a name is kept for, by its ending
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="expected">The biome, or -1 for none</param>
		[Theory]
		[InlineData("Skegness", ResourceBook.Mistlands)]
		[InlineData("Aalborg", ResourceBook.AshLands)]
		[InlineData("Askborg", ResourceBook.AshLands)]
		[InlineData("Oseberg", ResourceBook.AshLands)]
		[InlineData("Tønsberg", ResourceBook.AshLands)]
		[InlineData("Hrimheim", ResourceBook.DeepNorth)]
		[InlineData("Njardarheimr", -1)]
		[InlineData("Borg", -1)]
		[InlineData("Avaldsnes", -1)]
		[InlineData("Gråbergsby", -1)]
		[InlineData("Hedeby", -1)]
		public void TellsKeptNames(string name, int expected)
		{
			Assert.Equal(expected, VillageNames.KeptBiome(name));
		}

		/// <summary>
		/// Checks that a village in the Mistlands or the Ashlands can take only the names kept for its biome while any is
		/// free, then those kept for none, and that no village can take another biome's
		/// </summary>
		[Fact]
		public void KeptNamesAreForTheirBiome()
		{
			string[] free = { "Hedeby", "Skegness", "Jomsborg", "Avaldsnes", "Kirkness", "Oseberg" };
			Assert.Equal(new List<string> { "Skegness", "Kirkness" }, VillageNames.ForBiome(free, ResourceBook.Mistlands));
			Assert.Equal(new List<string> { "Jomsborg", "Oseberg" }, VillageNames.ForBiome(free, ResourceBook.AshLands));
			Assert.Equal(new List<string> { "Hedeby", "Avaldsnes" }, VillageNames.ForBiome(free, ResourceBook.Meadows));
			Assert.Equal(new List<string> { "Hedeby", "Avaldsnes" }, VillageNames.ForBiome(free, ResourceBook.DeepNorth));
			Assert.Equal(new List<string> { "Hedeby" }, VillageNames.ForBiome(new[] { "Hedeby", "Skegness" }, ResourceBook.AshLands));
			Assert.Empty(VillageNames.ForBiome(new[] { "Skegness", "Jomsborg" }, ResourceBook.Plains));
		}

		/// <summary>
		/// Checks that farms are dealt names in order, those of the Mistlands and the Ashlands the ones kept for them
		/// until they run out, and that a farm goes without rather than taking another biome's
		/// </summary>
		[Fact]
		public void DealsKeptNamesToTheirBiome()
		{
			List<string> names = new List<string> { "Skegness", "Hedeby", "Jomsborg", "Ribe", "Kirkness", "Lund" };
			List<int> biomes = new List<int>
			{
				ResourceBook.Meadows, ResourceBook.Mistlands, ResourceBook.AshLands, ResourceBook.AshLands, ResourceBook.Plains, ResourceBook.Swamp,
				ResourceBook.Mistlands
			};
			Assert.Equal(new List<string> { "Hedeby", "Skegness", "Jomsborg", "Ribe", "Lund", null, "Kirkness" }, VillagePlannedNames.Deal(names, biomes));
		}

		/// <summary>
		/// Checks that no city's name is one kept for a biome's villages
		/// </summary>
		[Fact]
		public void NoCityHasAKeptName()
		{
			Assert.DoesNotContain(VillageNames.CityNames, (string name) => VillageNames.KeptBiome(name) >= 0);
		}
	}
}
