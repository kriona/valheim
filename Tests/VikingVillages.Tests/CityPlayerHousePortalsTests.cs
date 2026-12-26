using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what the portals of a city's Player House are named (see CityPlayerHousePortals)
	/// </summary>
	public class CityPlayerHousePortalsTests
	{
		/// <summary>
		/// Makes a roll of random numbers that goes the same way each time
		/// </summary>
		/// <param name="seed">The seed</param>
		/// <returns>The roll</returns>
		private static System.Func<int, int> Roll(int seed)
		{
			System.Random random = new System.Random(seed);
			return((int count) => random.Next(count));
		}

		/// <summary>
		/// Checks that portals named one after another never share a name, past the numbers too, so none is joined to
		/// another
		/// </summary>
		[Fact]
		public void NamesEachPortalDifferently()
		{
			System.Func<int, int> roll = Roll(5);
			List<string> names = new List<string>();
			for (int i = 0; i < 12; i++)
			{
				names.Add(CityPlayerHousePortals.NameForSold(names, roll));
			}
			Assert.Equal("CityHouse1", names[0]);
			Assert.Equal("CityHouse2", names[1]);
			Assert.Equal(names.Count, names.Distinct(System.StringComparer.OrdinalIgnoreCase).Count());
		}

		/// <summary>
		/// Checks that a sold house's portal takes the first number no other portal has, however its name is capitalized
		/// </summary>
		[Fact]
		public void TakesTheFirstFreeNumber()
		{
			Assert.Equal("CityHouse1", CityPlayerHousePortals.NameForSold(new[] { "", "Home", "CityHouse2" }, Roll(1)));
			Assert.Equal("CityHouse2", CityPlayerHousePortals.NameForSold(new[] { "cityhouse1", "CityHouse3" }, Roll(1)));
			Assert.Equal("CityHouse9", CityPlayerHousePortals.NameForSold(Enumerable.Range(1, 8).Select((int number) => "CityHouse" + number).ToList(), Roll(1)));
		}

		/// <summary>
		/// Checks that a sold house's portal gets a random name once every number is taken
		/// </summary>
		[Fact]
		public void TakesARandomNameWithEveryNumberTaken()
		{
			List<string> taken = Enumerable.Range(1, 9).Select((int number) => "CityHouse" + number).ToList();
			string name = CityPlayerHousePortals.NameForSold(taken, Roll(1));
			Assert.DoesNotContain("CityHouse", name);
			Assert.Equal(CityPlayerHousePortals.RandomLength, name.Length);
		}

		/// <summary>
		/// Checks that random names are two underscores, then letters and numbers with at least one of each, as long as a
		/// portal's name can be, and that the numbered names fit in one
		/// </summary>
		[Fact]
		public void MakesNamesOfLettersAndNumbers()
		{
			System.Func<int, int> roll = Roll(7);
			for (int i = 0; i < 1000; i++)
			{
				string name = CityPlayerHousePortals.RandomName(new string[0], roll);
				Assert.Matches("^__(?=.*[A-Z])(?=.*[0-9])[A-Z0-9]{8}$", name);
			}
			Assert.True((CityPlayerHousePortals.SoldName + CityPlayerHousePortals.MostNumber).Length <= VillagePortals.TagMax);
		}

		/// <summary>
		/// Checks that a random name another portal has is passed over for another
		/// </summary>
		[Fact]
		public void PassesOverTakenRandomNames()
		{
			string first = CityPlayerHousePortals.RandomName(new string[0], Roll(3));
			string second = CityPlayerHousePortals.RandomName(new[] { first.ToLowerInvariant() }, Roll(3));
			Assert.NotEqual(first, second);
		}

		/// <summary>
		/// Checks that the house's design has its two portals
		/// </summary>
		[Fact]
		public void HasTwoPortals()
		{
			Assert.Equal(2, CityLayoutTests.Design(CityHomes.PlayerHouseName).Parts.Count((VillageBlueprints.Part part) => part.Prefab == VillagePortals.WoodPortal));
		}
	}
}
