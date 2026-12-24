using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the names a village's vikings turn down for it - just Village, and a legend's - and the names kept for the
	/// Mistlands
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
		/// Checks that a village in the Mistlands can take only names ending in -ness while any is free, then the others,
		/// and that one elsewhere never can
		/// </summary>
		[Fact]
		public void NessNamesAreForTheMistlands()
		{
			string[] free = { "Hedeby", "Skegness", "Avaldsnes", "Kirkness" };
			Assert.Equal(new List<string> { "Skegness", "Kirkness" }, VillageNames.ForBiome(free, true));
			Assert.Equal(new List<string> { "Hedeby", "Avaldsnes" }, VillageNames.ForBiome(free, false));
			Assert.Equal(new List<string> { "Hedeby" }, VillageNames.ForBiome(new[] { "Hedeby" }, true));
			Assert.Empty(VillageNames.ForBiome(new[] { "Skegness" }, false));
		}

		/// <summary>
		/// Checks that farms are dealt names in order, those of the Mistlands the -ness ones until they run out, and that
		/// a farm elsewhere goes without rather than taking one
		/// </summary>
		[Fact]
		public void DealsNessNamesToTheMistlands()
		{
			List<string> names = new List<string> { "Skegness", "Hedeby", "Ribe", "Kirkness", "Borg" };
			List<bool> mistlands = new List<bool> { false, true, true, true, false, false };
			Assert.Equal(new List<string> { "Hedeby", "Skegness", "Kirkness", "Ribe", "Borg", null }, VillagePlannedNames.Deal(names, mistlands));
			Assert.Equal(new List<string> { null, "Skegness" }, VillagePlannedNames.Deal(new List<string> { "Skegness" }, new List<bool> { false, true }));
		}

		/// <summary>
		/// Checks that no city's name is one kept for the villages of the Mistlands
		/// </summary>
		[Fact]
		public void NoCityHasAMistlandsName()
		{
			Assert.DoesNotContain(VillageNames.CityNames, VillageNames.IsMistlandsName);
		}
	}
}
