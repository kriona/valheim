using System.Collections.Generic;
using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what sets the kinds of city apart - the Plains city's and the harbor's vikings, names, colors and blueprints
	/// (see CityKind)
	/// </summary>
	public class CityKindTests
	{
		/// <summary>
		/// Checks how many vikings each kind of city has, and how many of them are NPC vikings, keep each watch shift
		/// and live outside the houses
		/// </summary>
		[Fact]
		public void CountsEachCitysVikings()
		{
			Assert.Equal(63, CityKind.Plains.Population);
			Assert.Equal(CityKind.PlainsNPCs, CityKind.Plains.NPCs);
			Assert.Equal(6, CityKind.Plains.PerShift);
			Assert.Equal(49, CityKind.Plains.SharedSleepers);
			Assert.Equal(37, CityKind.Harbor.Population);
			Assert.Equal(9, CityKind.Harbor.NPCs);
			Assert.Equal(3, CityKind.Harbor.PerShift);
			Assert.Equal(25, CityKind.Harbor.SharedSleepers);
		}

		/// <summary>
		/// Checks that each kind is found by its number, and that a number no kind has is a Plains city's
		/// </summary>
		[Fact]
		public void FindsAKindByItsNumber()
		{
			foreach (CityKind kind in CityKind.All)
			{
				Assert.Same(kind, CityKind.ById(kind.Id));
			}
			Assert.Same(CityKind.Plains, CityKind.ById(0));
			Assert.Same(CityKind.Plains, CityKind.ById(-1));
			Assert.Same(CityKind.Plains, CityKind.ById(CityKind.All.Length));
		}

		/// <summary>
		/// Checks that the harbors' names all end in -ness, enough for every harbor, and none is a Plains city's
		/// </summary>
		[Fact]
		public void NamesHarborsNess()
		{
			Assert.True(CityKind.Harbor.Names.Length >= 6);
			Assert.All(CityKind.Harbor.Names, (string name) => Assert.EndsWith("ness", name));
			Assert.DoesNotContain(CityKind.Harbor.Names, (string name) => System.Array.IndexOf(CityKind.Plains.Names, name) >= 0);
		}

		/// <summary>
		/// Checks that each kind of city fills every one of its professions as it moves in
		/// </summary>
		[Fact]
		public void FillsEveryProfession()
		{
			foreach (CityKind kind in CityKind.All)
			{
				List<(Profession Profession, bool NPC)> city = new List<(Profession, bool)>();
				while (city.Count < kind.Population)
				{
					city.Add(CityFolk.Next(kind, city, false, false, null));
				}
				Assert.Equal((Profession.Jarl, false), city[0]);
				foreach (CityProfessions.Slot slot in kind.Slots)
				{
					Assert.Equal(slot.Count, city.FindAll(((Profession Profession, bool NPC) one) => one.Profession == slot.Profession && one.NPC == slot.NPC).Count);
				}
				Assert.False(CityProfessions.MostNeeded(kind, city, null, out CityProfessions.Slot _));
			}
		}

		/// <summary>
		/// Checks that a harbor's Jarl and shopkeepers all find a spouse, with no more of any profession than it has, and
		/// that no spouse is picked for a Weaver, whom it doesn't have
		/// </summary>
		[Fact]
		public void MarriesAHarborsShopkeepers()
		{
			for (int seed = 1; seed <= 200; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				Profession[] spouses = CityMarriage.PickSpouses(CityKind.Harbor, CityMarriage.PickJarlSpouse(CityKind.Harbor, pick), null, pick);
				for (int married = 0; married < spouses.Length; married++)
				{
					Assert.Equal(CityMarriage.IsMarried((Profession)married) && (Profession)married != Profession.Weaver, spouses[married] != Profession.None);
				}
				foreach (CityProfessions.Slot slot in CityKind.Harbor.Slots)
				{
					Assert.True(!CityMarriage.IsCandidate(slot.Profession, slot.NPC) || System.Array.FindAll(spouses, (Profession spouse) => spouse == slot.Profession).Length <= slot.Count);
				}
			}
		}

		/// <summary>
		/// Checks that harbors' colors come in rounds, each color once before any comes up again
		/// </summary>
		[Fact]
		public void ColorsHarborsInRounds()
		{
			int colors = CityColors.Schemes.Length;
			for (int seed = 1; seed <= 20; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				List<int> had = new List<int>();
				for (int round = 1; round <= 3; round++)
				{
					while (had.Count < colors * round)
					{
						had.Add(CityColors.PickEvenly(had, pick));
					}
					Assert.Equal(colors, new HashSet<int>(had.GetRange(colors * (round - 1), colors)).Count);
				}
			}
		}

		/// <summary>
		/// Checks that a city's blueprint is known by the folder it's in
		/// </summary>
		/// <param name="path">Its resource name</param>
		/// <param name="folder">The folder</param>
		[Theory]
		[InlineData("Blueprints/Cities/Plains/Gate.blueprint", "Plains")]
		[InlineData("Blueprints/Cities/Mistlands/Harbor_Test_1.blueprint", "Mistlands")]
		[InlineData("Blueprints/Cities/Gate.blueprint", "")]
		public void ReadsADesignsCity(string path, string folder)
		{
			Assert.Equal(folder, VillageBlueprints.CityOf(path));
		}

		/// <summary>
		/// Checks that each kind of city is built only from the designs in its folder
		/// </summary>
		[Fact]
		public void KeepsDesignsApart()
		{
			List<VillageBlueprints.Design> all = new List<VillageBlueprints.Design>
			{
				new VillageBlueprints.Design { Name = "Gate", City = "Plains" },
				new VillageBlueprints.Design { Name = "Harbor_Test_1", City = "Mistlands" },
				new VillageBlueprints.Design { Name = "Loose", City = "" }
			};
			Assert.Equal("Gate", Assert.Single(CityDesigns.Of(CityKind.Plains, all)).Name);
			Assert.Equal("Harbor_Test_1", Assert.Single(CityDesigns.Of(CityKind.Harbor, all)).Name);
		}
	}
}
