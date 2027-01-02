using System.Collections.Generic;
using Xunit;
using Place = VikingVillages.CityMages.Place;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that a city's mages are replaced by mages and everyone else isn't (see CityMages)
	/// </summary>
	public class CityMagesTests
	{
		/// <summary>
		/// A viking of a harbor made up for a test
		/// </summary>
		private struct Viking
		{
			public CityProfessions.Role Role;
			public CityProfessions.Shift Shift;
			public bool Mage;
		}

		/// <summary>
		/// Adds a viking to a harbor the way CityProfessions.Assign does
		/// </summary>
		/// <param name="harbor">The harbor's vikings, added to</param>
		/// <param name="role">What the new one is</param>
		/// <param name="started">How many mages the harbor started with, or null while its first vikings come</param>
		/// <param name="rolled">Whether one of its first Vikings is rolled as a mage</param>
		private static void Add(List<Viking> harbor, CityProfessions.Role role, int[] started, bool rolled)
		{
			int perShift = CityKind.Mistlands.PerShift;
			bool may = (CityGear.MayBeMage(role.Profession) && role.Profession != Profession.None && (!role.Dvergr || role.Profession == Profession.Watch));
			bool firstDvergr = (role.Dvergr && started == null);
			bool mage = (may && ((started == null) ? (rolled && !role.Dvergr) : CityMages.TakesMagesPlace(CityMages.PlacesOf(CityKind.Mistlands, started, harbor.ConvertAll((Viking one) => one.Role), Mages(harbor), role.Dvergr), role.Profession)));
			CityProfessions.Shift shift = CityProfessions.Shift.Morning;
			if (role.Profession == Profession.Watch)
			{
				List<CityProfessions.Watcher> watch = harbor.FindAll((Viking one) => one.Role.Profession == Profession.Watch).ConvertAll((Viking one) => new CityProfessions.Watcher { Shift = one.Shift, Dvergr = one.Role.Dvergr, Mage = one.Mage });
				shift = CityProfessions.PickShift(watch, role.Dvergr, mage || firstDvergr, perShift);
				mage = CityProfessions.BecomesMage(watch, shift, firstDvergr, mage, perShift);
			}
			harbor.Add(new Viking { Role = role, Shift = shift, Mage = mage });
		}

		/// <summary>
		/// Lists what each of a harbor's mages is
		/// </summary>
		/// <param name="harbor">The harbor's vikings</param>
		/// <returns>What each is</returns>
		private static List<CityProfessions.Role> Mages(List<Viking> harbor)
		{
			return(harbor.FindAll((Viking one) => one.Mage).ConvertAll((Viking one) => one.Role));
		}

		/// <summary>
		/// Checks that a harbor keeps as many mages in each profession, of Vikings and of Dvergr, as it started with, and one
		/// on each of the Watch's shifts, however many of its vikings die at once and over time
		/// </summary>
		/// <param name="percent">How many of 100 of its first Vikings are rolled as mages</param>
		[Theory]
		[InlineData(0)]
		[InlineData(20)]
		[InlineData(100)]
		public void KeepsAsManyMagesAsItStartedWith(int percent)
		{
			for (int seed = 1; seed <= 100; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				List<Viking> harbor = new List<Viking>();
				foreach (CityProfessions.Role role in CityKindTests.Fill(CityKind.Mistlands))
				{
					Add(harbor, role, null, pick(100) < percent);
				}
				int[] started = CityMages.Count(Mages(harbor));
				for (int round = 0; round < 20; round++)
				{
					int deaths = 1 + pick(12);
					for (int i = 0; i < deaths; i++)
					{
						harbor.RemoveAt(1 + pick(harbor.Count - 1));
					}
					while (harbor.Count < CityKind.Mistlands.Population)
					{
						Add(harbor, CityFolk.Next(CityKind.Mistlands, harbor.ConvertAll((Viking one) => one.Role), false, true, null), started, false);
					}
					Assert.Equal(started, CityMages.Count(Mages(harbor)));
					for (int shift = 0; shift < CityProfessions.Shifts; shift++)
					{
						List<Viking> on = harbor.FindAll((Viking one) => one.Role.Profession == Profession.Watch && (int)one.Shift == shift);
						Assert.Equal(CityKind.Mistlands.PerShift, on.Count);
						Assert.Contains(on, (Viking one) => one.Mage);
					}
				}
			}
		}

		/// <summary>
		/// Checks that only the profession a mage died in gets a new one while its place is open, and that whoever comes
		/// does once someone else in the city has taken that place
		/// </summary>
		[Fact]
		public void FollowsAPlaceHandedOn()
		{
			Place hunters = new Place { Profession = Profession.Hunter, Started = 1, Has = 0, Open = 1 };
			Place adventurers = new Place { Profession = Profession.Adventurer, Started = 1, Has = 1, Open = 1 };
			Assert.True(CityMages.TakesMagesPlace(new List<Place> { hunters, adventurers }, Profession.Hunter));
			Assert.False(CityMages.TakesMagesPlace(new List<Place> { hunters, adventurers }, Profession.Adventurer));
			hunters.Open = 0;
			Assert.True(CityMages.TakesMagesPlace(new List<Place> { hunters, adventurers }, Profession.Adventurer));
		}

		/// <summary>
		/// Checks that a mage who becomes Jarl still counts, so no other mage comes to the place they left
		/// </summary>
		[Fact]
		public void CountsAMageWhoBecameJarl()
		{
			Place adventurers = new Place { Profession = Profession.Adventurer, Started = 1, Has = 0, Open = 1 };
			Assert.False(CityMages.TakesMagesPlace(new List<Place> { adventurers, new Place { Has = 1 } }, Profession.Adventurer));
			Assert.True(CityMages.TakesMagesPlace(new List<Place> { adventurers, new Place() }, Profession.Adventurer));
		}

		/// <summary>
		/// Checks that only a harbor's Viking mages are counted for its eitr food, not its Dvergr
		/// </summary>
		[Fact]
		public void CountsOnlyVikingMages()
		{
			int[] counts = CityMages.Count(new List<CityProfessions.Role>
			{
				new CityProfessions.Role { Profession = Profession.Watch },
				new CityProfessions.Role { Profession = Profession.Hunter },
				new CityProfessions.Role { Profession = Profession.Watch, Dvergr = true },
				new CityProfessions.Role { Profession = Profession.Watch, Dvergr = true }
			});
			Assert.Equal(2, CityMages.VikingsAmong(counts));
			Assert.Equal(0, CityMages.VikingsAmong(new int[counts.Length]));
		}
	}
}
