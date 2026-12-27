using System;
using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the gear a city viking's profession comes with
	/// </summary>
	public class CityGearTests
	{
		/// <summary>
		/// Checks that of a city's vikings only the Watch, the Hunters and the Adventurers may be mages, and any viking
		/// outside one
		/// </summary>
		[Fact]
		public void OnlyACitysFightersMayBeMages()
		{
			HashSet<CityProfessions.Profession> mages = new HashSet<CityProfessions.Profession> { CityProfessions.Profession.None, CityProfessions.Profession.Watch, CityProfessions.Profession.Hunter, CityProfessions.Profession.Adventurer };
			foreach (CityProfessions.Profession profession in Enum.GetValues(typeof(CityProfessions.Profession)))
			{
				Assert.Equal(mages.Contains(profession), CityGear.MayBeMage(profession));
			}
		}
	}
}
