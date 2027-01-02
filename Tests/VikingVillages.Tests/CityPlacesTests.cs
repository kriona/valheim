using System.Collections.Generic;
using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who gets the places a city's dead left open
	/// </summary>
	public class CityPlacesTests
	{
		/// <summary>
		/// Makes a full city's professions, less one viking of each given
		/// </summary>
		/// <param name="missing">The profession and kind of each viking missing</param>
		/// <returns>The profession and kind of each viking it has, its Jarl among them</returns>
		private static List<CityProfessions.Role> CityWithout(params (Profession Profession, bool NPC)[] missing)
		{
			List<CityProfessions.Role> filled = new List<CityProfessions.Role> { (Profession.Jarl, false) };
			foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
			{
				for (int i = 0; i < slot.Count; i++)
				{
					filled.Add((slot.Profession, slot.NPC));
				}
			}
			foreach ((Profession Profession, bool NPC) one in missing)
			{
				Assert.True(filled.Remove(one));
			}
			return(filled);
		}

		/// <summary>
		/// Checks how many places there are
		/// </summary>
		/// <param name="pcs">How many PC vikings' there should be</param>
		/// <param name="npcs">How many NPC vikings' there should be</param>
		/// <param name="total">How many there should be in all</param>
		/// <param name="places">The places</param>
		private static void AssertPlaces(int pcs, int npcs, int total, CityPlaces places)
		{
			Assert.Equal((pcs, npcs, total), (places.PCs, places.NPCs, places.Total));
		}

		[Fact]
		public void FullCityHasNoPlaces()
		{
			AssertPlaces(0, 0, 0, CityPlaces.Open(CityKind.Plains, 0, CityWithout()));
			AssertPlaces(0, 0, 0, CityPlaces.Open(CityKind.Plains, 2, CityWithout()));
		}

		[Fact]
		public void PlacesAreOfTheDeadVikingsKinds()
		{
			AssertPlaces(1, 0, 1, CityPlaces.Open(CityKind.Plains, 1, CityWithout((Profession.Hunter, false))));
			AssertPlaces(0, 1, 1, CityPlaces.Open(CityKind.Plains, 1, CityWithout((Profession.Baker, true))));
			AssertPlaces(1, 2, 3, CityPlaces.Open(CityKind.Plains, 3, CityWithout((Profession.Watch, false), (Profession.Chef, true), (Profession.Farmer, true))));
		}

		[Fact]
		public void OnlyTheDeadsPlacesAreOpen()
		{
			List<CityProfessions.Role> filled = CityWithout((Profession.Hunter, false), (Profession.Baker, true));
			AssertPlaces(0, 0, 0, CityPlaces.Open(CityKind.Plains, 0, filled));
			AssertPlaces(1, 1, 1, CityPlaces.Open(CityKind.Plains, 1, filled));
		}

		[Fact]
		public void JarlsPlaceIsNeverOpen()
		{
			AssertPlaces(0, 0, 0, CityPlaces.Open(CityKind.Plains, 1, CityWithout((Profession.Jarl, false))));
		}

		[Fact]
		public void PlaceKeptForOneIsntLeftForAnother()
		{
			CityPlaces open = CityPlaces.Open(CityKind.Plains, 1, CityWithout((Profession.Hunter, false)));
			Assert.True(open.Fits(CityPlaces.ForOne(false)));
			Assert.False(open.Less(CityPlaces.ForOne(false)).Fits(CityPlaces.ForOne(false)));
		}

		[Fact]
		public void OneWithNoPlaceKeepsNoneFromTheOtherKind()
		{
			AssertPlaces(1, 0, 1, CityPlaces.For(1, 0).Less(CityPlaces.ForOne(true)));
			AssertPlaces(1, 0, 1, CityPlaces.For(2, 1).Less(CityPlaces.For(1, 3)));
		}

		[Fact]
		public void SharedPlaceGoesToEitherKindOnce()
		{
			CityPlaces open = CityPlaces.Open(CityKind.Plains, 1, CityWithout((Profession.Hunter, false), (Profession.Baker, true)));
			AssertPlaces(0, 0, 0, open.Less(CityPlaces.ForOne(true)));
		}

		[Fact]
		public void GroupNeedsAPlaceForEach()
		{
			CityPlaces open = CityPlaces.For(2, 1);
			Assert.True(open.Fits(CityPlaces.For(2, 1)));
			Assert.False(open.Fits(CityPlaces.For(3, 0)));
			Assert.False(open.Fits(CityPlaces.For(0, 2)));
			Assert.False(open.Fits(CityPlaces.For(0, 0)));
		}

		[Fact]
		public void NewcomerTakesTheMostNeededPlaceOfItsKind()
		{
			List<CityProfessions.Role> filled = CityWithout((Profession.Woodcutter, false), (Profession.Hunter, false), (Profession.Baker, true));
			CityPlaces open = CityPlaces.Open(CityKind.Plains, 3, filled);
			Assert.Equal(Profession.Hunter, CityPlaces.Choose(CityKind.Plains, open, filled, false));
			Assert.Equal(Profession.Baker, CityPlaces.Choose(CityKind.Plains, open, filled, true));
		}

		[Fact]
		public void NewcomerOfTheOtherKindGetsNoPlace()
		{
			List<CityProfessions.Role> filled = CityWithout((Profession.Hunter, false));
			Assert.Equal(Profession.None, CityPlaces.Choose(CityKind.Plains, CityPlaces.Open(CityKind.Plains, 1, filled), filled, true));
			Assert.Equal(Profession.None, CityPlaces.Choose(CityKind.Plains, CityPlaces.Open(CityKind.Plains, 0, filled), filled, false));
		}

		[Fact]
		public void SecondNewcomerAtOnePlaceIsTurnedAway()
		{
			List<CityProfessions.Role> filled = CityWithout((Profession.Hunter, false));
			CityPlaces open = CityPlaces.Open(CityKind.Plains, 1, filled);
			Assert.Equal(new List<int> { 1 }, CityPlaces.TurnedAway(open, new List<bool> { false, false }));
			filled.Add((CityPlaces.Choose(CityKind.Plains, open, filled, false), false));
			AssertPlaces(0, 0, 0, CityPlaces.Open(CityKind.Plains, 0, filled));
		}

		/// <summary>
		/// Checks that vikings from outside take only the Vikings' places in a harbor, its Dvergr's kept for new ones
		/// </summary>
		[Fact]
		public void HarborKeepsItsDvergrsPlaces()
		{
			List<CityProfessions.Role> filled = new List<CityProfessions.Role> { (Profession.Jarl, false) };
			foreach (CityProfessions.Slot slot in CityKind.Mistlands.Slots)
			{
				for (int i = 0; i < slot.Count; i++)
				{
					filled.Add(slot.Role);
				}
			}
			Assert.True(filled.Remove(new CityProfessions.Role { Profession = Profession.Hunter, Dvergr = true }));
			Assert.True(filled.Remove(new CityProfessions.Role { Profession = Profession.Smith, NPC = true, Dvergr = true }));
			CityPlaces open = CityPlaces.Open(CityKind.Mistlands, 2, filled);
			AssertPlaces(0, 0, 0, open);
			Assert.Equal(Profession.None, CityPlaces.Choose(CityKind.Mistlands, open, filled, false));
			Assert.True(filled.Remove((Profession.Adventurer, false)));
			open = CityPlaces.Open(CityKind.Mistlands, 3, filled);
			AssertPlaces(1, 0, 1, open);
			Assert.Equal(Profession.Adventurer, CityPlaces.Choose(CityKind.Mistlands, open, filled, false));
		}

		[Fact]
		public void GroupIsTurnedAwayPastThePlacesOfEachKind()
		{
			Assert.Equal(new List<int> { 2, 3 }, CityPlaces.TurnedAway(CityPlaces.For(1, 1), new List<bool> { false, true, true, false }));
			Assert.Empty(CityPlaces.TurnedAway(CityPlaces.For(2, 0), new List<bool> { false, false }));
		}
	}
}
