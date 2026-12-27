using System.Collections.Generic;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the vikings a city named Arendelle starts with - who Elsa, Honeymaren, Anna and Kristoff are and whom they
	/// marry (see ArendelleFolk)
	/// </summary>
	public class ArendelleFolkTests
	{
		/// <summary>
		/// One of a city's first vikings, with the index of its spouse, or -1 for none
		/// </summary>
		private class Viking
		{
			public Profession Profession;
			public bool NPC;
			public string Name;
			public int Spouse = -1;
		}

		/// <summary>
		/// Checks that Elsa is the NPC Jarl, Honeymaren one the Jarl may marry, and Anna and Kristoff a shopkeeper and a
		/// marriage candidate - each of them the shopkeeper in some cities - whatever is picked
		/// </summary>
		[Fact]
		public void PicksRolesThatCanWed()
		{
			HashSet<Profession> honeymarens = new HashSet<Profession>();
			int annaKeeps = 0;
			for (int seed = 1; seed <= 300; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				CityProfessions.Slot[] roles = ArendelleFolk.PickRoles(CityMarriage.PickJarlSpouse(CityKind.Plains, pick), pick);
				Assert.Equal(ArendelleFolk.Names.Length, roles.Length);
				Assert.Equal((Profession.Jarl, true), (roles[0].Profession, roles[0].NPC));
				Assert.True(CityMarriage.CanWed(roles[0].Profession, roles[0].NPC, roles[1].Profession, roles[1].NPC));
				Assert.True(CityMarriage.CanWed(roles[2].Profession, roles[2].NPC, roles[3].Profession, roles[3].NPC));
				Assert.DoesNotContain(Profession.Jarl, new[] { roles[2].Profession, roles[3].Profession });
				honeymarens.Add(roles[1].Profession);
				annaKeeps += (CityMarriage.IsMarried(roles[2].Profession) ? 1 : 0);
			}
			Assert.Equal(new HashSet<Profession> { Profession.Adventurer, Profession.FarmGuard, Profession.Forager, Profession.Hunter, Profession.MaintenanceWorker }, honeymarens);
			Assert.InRange(annaKeeps, 100, 200);
		}

		/// <summary>
		/// Checks that Arendelle's first vikings have one each of Elsa, Honeymaren, Anna, Kristoff and Olaf, with each
		/// couple married to each other, every shopkeeper married too, and as many of each profession and kind as any city
		/// </summary>
		[Fact]
		public void FillsArendelle()
		{
			for (int seed = 1; seed <= 100; seed++)
			{
				List<Viking> city = Filled(seed);
				foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
				{
					Assert.Equal(slot.Count, city.FindAll((Viking viking) => viking.Profession == slot.Profession && viking.NPC == slot.NPC).Count);
				}
				Assert.Equal(5, city.FindAll((Viking viking) => viking.Name != null).Count);
				Assert.Single(city, (Viking viking) => viking.Name == ArendelleFolk.OlafName);
				for (int i = 0; i < ArendelleFolk.Names.Length; i++)
				{
					Viking one = Assert.Single(city, (Viking viking) => viking.Name == ArendelleFolk.Names[i]);
					Assert.Equal(ArendelleFolk.Names[ArendelleFolk.SpouseOf(i)], city[one.Spouse].Name);
				}
				Assert.Equal("Elsa", city[0].Name);
				Assert.True(city[0].NPC);
				Assert.All(city.FindAll((Viking viking) => CityMarriage.IsMarried(viking.Profession)), (Viking viking) => Assert.True(viking.Spouse >= 0));
				Assert.Equal(14, city.FindAll((Viking viking) => viking.Spouse >= 0).Count);
			}
		}

		/// <summary>
		/// Fills an Arendelle one viking at a time, each named and married as it comes
		/// </summary>
		/// <param name="seed">The seed for the random picks</param>
		/// <returns>The city's vikings</returns>
		private static List<Viking> Filled(int seed)
		{
			System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
			Profession jarlSpouse = CityMarriage.PickJarlSpouse(CityKind.Plains, pick);
			CityProfessions.Slot[] roles = ArendelleFolk.PickRoles(jarlSpouse, pick);
			Profession[] spouses = CityMarriage.PickSpouses(CityKind.Plains, jarlSpouse, roles, pick);
			List<Viking> city = new List<Viking>();
			int came = 0;
			while (city.Count < CityKind.Plains.Population)
			{
				CityProfessions.Role next = CityFolk.Next(CityKind.Plains, city.ConvertAll((Viking other) => new CityProfessions.Role { Profession = other.Profession, NPC = other.NPC }), true, false, null);
				Viking viking = new Viking { Profession = next.Profession, NPC = next.NPC };
				viking.Name = ArendelleFolk.NameFor(roles, came, viking.Profession, viking.NPC, out int bit);
				came |= ((viking.Name != null) ? 1 << bit : 0);
				int spouse = -1;
				if (!ArendelleFolk.Awaits(came, viking.Name))
				{
					int index = ArendelleFolk.IndexOf(viking.Name);
					spouse = ((index >= 0) ? city.FindIndex((Viking other) => ArendelleFolk.IndexOf(other.Name) == ArendelleFolk.SpouseOf(index)) : CityMarriage.PickSpouse(viking.Profession, viking.NPC, city.ConvertAll((Viking other) => (other.Profession, other.NPC, other.Spouse >= 0 || ArendelleFolk.Awaits(came, other.Name))), spouses, pick));
				}
				if (spouse >= 0)
				{
					Assert.True(city[spouse].Spouse < 0);
					viking.Spouse = spouse;
					city[spouse].Spouse = city.Count;
				}
				city.Add(viking);
			}
			Assert.All(city.FindAll((Viking viking) => CityMarriage.IsMarried(viking.Profession)), (Viking viking) => Assert.Equal(spouses[(int)viking.Profession], city[viking.Spouse].Profession));
			return(city);
		}

		/// <summary>
		/// Checks that one of a couple waits for their spouse only until they come, by whatever byname they go, and that
		/// no one else waits
		/// </summary>
		[Fact]
		public void WaitsForTheirSpouse()
		{
			Assert.True(ArendelleFolk.Awaits(1, "Elsa the Wise"));
			Assert.False(ArendelleFolk.Awaits(3, "Elsa the Wise"));
			Assert.True(ArendelleFolk.Awaits(3 | 8, "Kristoff"));
			Assert.False(ArendelleFolk.Awaits(0, "Elsa"));
			Assert.False(ArendelleFolk.Awaits(1, "Olaf"));
			Assert.False(ArendelleFolk.Awaits(1, null));
		}

		/// <summary>
		/// Checks that each is rolled as a woman or a man to suit their name
		/// </summary>
		[Fact]
		public void SuitTheirNames()
		{
			Assert.Equal(new[] { "Elsa", "Honeymaren", "Anna", "Kristoff" }, ArendelleFolk.Names);
			Assert.Equal(new[] { 1, 1, 1, 0 }, System.Array.ConvertAll(ArendelleFolk.Names, VikingNames.ModelFor));
			Assert.Equal(0, VikingNames.ModelFor(ArendelleFolk.OlafName));
		}
	}
}
