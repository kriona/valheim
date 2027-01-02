using System.Collections.Generic;
using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what sets the kinds of city apart - the vikings, names, colors and blueprints of the Plains city, the harbor,
	/// the Ashlands city and the Deep North city (see CityKind)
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
			Assert.Equal(61, CityKind.Plains.Population);
			Assert.Equal(CityKind.PlainsNPCs, CityKind.Plains.NPCs);
			Assert.Equal(6, CityKind.Plains.PerShift);
			Assert.Equal(47, CityKind.Plains.SharedSleepers);
			Assert.Equal(38, CityKind.Mistlands.Population);
			Assert.Equal(9, CityKind.Mistlands.NPCs);
			Assert.Equal(3, CityKind.Mistlands.PerShift);
			Assert.Equal(26, CityKind.Mistlands.SharedSleepers);
			Assert.Equal(40, CityKind.Ashlands.Population);
			Assert.Equal(12, CityKind.Ashlands.NPCs);
			Assert.Equal(3, CityKind.Ashlands.PerShift);
			Assert.Equal(28, CityKind.Ashlands.SharedSleepers);
			Assert.Equal(40, CityKind.DeepNorth.Population);
			Assert.Equal(10, CityKind.DeepNorth.NPCs);
			Assert.Equal(3, CityKind.DeepNorth.PerShift);
			Assert.Equal(28, CityKind.DeepNorth.SharedSleepers);
		}

		/// <summary>
		/// Checks that half a Deep North city's vikings are Dvergr, that 14 of its Vikings are PC Vikings with the Jarl, and
		/// that those who work its farm are Vikings, its one Farmer an NPC Viking and its one Farm Guard a PC Viking
		/// </summary>
		[Fact]
		public void SplitsADeepNorthCityBetweenItsPeoples()
		{
			Assert.True(CityKind.DeepNorth.HasDvergr);
			List<CityProfessions.Role> city = Fill(CityKind.DeepNorth);
			Assert.Equal(20, city.FindAll((CityProfessions.Role one) => one.Dvergr).Count);
			Assert.Equal(14, city.FindAll((CityProfessions.Role one) => !one.Dvergr && !one.NPC).Count);
			CityProfessions.Role farmer = Assert.Single(city, (CityProfessions.Role one) => one.Profession == Profession.Farmer);
			CityProfessions.Role guard = Assert.Single(city, (CityProfessions.Role one) => one.Profession == Profession.FarmGuard);
			Assert.True(farmer.NPC && !farmer.Dvergr);
			Assert.False(guard.NPC || guard.Dvergr);
		}

		/// <summary>
		/// Checks that the Deep North cities' names all end in -heim, and none is another kind of city's
		/// </summary>
		[Fact]
		public void NamesDeepNorthCitiesHeim()
		{
			Assert.True(CityKind.DeepNorth.Names.Length >= 6);
			Assert.All(CityKind.DeepNorth.Names, (string name) => Assert.EndsWith("heim", name));
			foreach (CityKind other in new[] { CityKind.Plains, CityKind.Mistlands, CityKind.Ashlands })
			{
				Assert.DoesNotContain(CityKind.DeepNorth.Names, (string name) => System.Array.IndexOf(other.Names, name) >= 0);
			}
		}

		/// <summary>
		/// Checks that a Deep North city's Jarl, Baker, Chef and Brewer all find a spouse among its Vikings, and that its
		/// Farmer is never picked, as the only one who can take up a dead shopkeeper's place
		/// </summary>
		[Fact]
		public void MarriesADeepNorthCitysShopkeepers()
		{
			CityProfessions.Slot heir = Assert.Single(CityKind.DeepNorth.Slots, (CityProfessions.Slot slot) => CitySuccession.IsOnlyShopHeir(CityKind.DeepNorth, slot));
			Assert.Equal(Profession.Farmer, heir.Profession);
			for (int seed = 1; seed <= 200; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				Profession jarls = CityMarriage.PickJarlSpouse(CityKind.DeepNorth, pick);
				Assert.NotEqual(Profession.None, jarls);
				Profession[] spouses = CityMarriage.PickSpouses(CityKind.DeepNorth, jarls, null, pick);
				foreach (Profession married in new[] { Profession.Baker, Profession.Chef, Profession.Brewer })
				{
					Assert.NotEqual(Profession.None, spouses[(int)married]);
				}
				Assert.DoesNotContain(Profession.Farmer, spouses);
			}
		}

		/// <summary>
		/// Checks that half an Ashlands city's vikings are Dvergr, that 14 of its Vikings are PC Vikings with the Jarl, and
		/// that it has a Viking and a Dvergr for each of its pairs of Farmers, Chefs and Merchants
		/// </summary>
		[Fact]
		public void SplitsAnAshlandsCityBetweenItsPeoples()
		{
			Assert.True(CityKind.Ashlands.HasDvergr);
			List<CityProfessions.Role> city = Fill(CityKind.Ashlands);
			Assert.Equal(20, city.FindAll((CityProfessions.Role one) => one.Dvergr).Count);
			Assert.Equal(14, city.FindAll((CityProfessions.Role one) => !one.Dvergr && !one.NPC).Count);
			foreach (Profession pair in new[] { Profession.Farmer, Profession.Chef, Profession.Merchant })
			{
				List<CityProfessions.Role> both = city.FindAll((CityProfessions.Role one) => one.Profession == pair);
				Assert.Equal(2, both.Count);
				Assert.Single(both, (CityProfessions.Role one) => one.Dvergr);
			}
		}

		/// <summary>
		/// Checks that the Ashlands cities' names all end in -borg or -berg, and none is a Plains city's or a harbor's
		/// </summary>
		[Fact]
		public void NamesAshlandsCitiesBorgOrBerg()
		{
			Assert.True(CityKind.Ashlands.Names.Length >= 6);
			Assert.All(CityKind.Ashlands.Names, (string name) => Assert.True(name.EndsWith("borg", System.StringComparison.OrdinalIgnoreCase) || name.EndsWith("berg"), name));
			Assert.DoesNotContain(CityKind.Ashlands.Names, (string name) => System.Array.IndexOf(CityKind.Plains.Names, name) >= 0 || System.Array.IndexOf(CityKind.Mistlands.Names, name) >= 0);
		}

		/// <summary>
		/// Checks that the 2 shifts on watch at any hour in an Ashlands or Deep North city keep 2 guards at each of its 2
		/// gates, a patrol of the walls and one of the streets, with a guard of each shift at each gate
		/// </summary>
		/// <param name="biome">The city's biome, by VikingGear's order</param>
		[Theory]
		[InlineData(ResourceBook.AshLands)]
		[InlineData(ResourceBook.DeepNorth)]
		public void HalfWatchKeepsBothGates(int biome)
		{
			CityKind city = CityKind.ByBiome(biome);
			for (int day = 0; day < 10; day++)
			{
				foreach (CityProfessions.Shift first in new[] { CityProfessions.Shift.Morning, CityProfessions.Shift.Afternoon })
				{
					foreach (CityProfessions.Shift second in new[] { CityProfessions.Shift.Day, CityProfessions.Shift.Night })
					{
						HashSet<CityWatch.Role> roles = new HashSet<CityWatch.Role>();
						foreach (CityProfessions.Shift shift in new[] { first, second })
						{
							HashSet<int> gates = new HashSet<int>();
							for (int i = 0; i < city.PerShift; i++)
							{
								CityWatch.Role role = CityWatch.RoleFor(shift, i, day, CityLayout.GateCount, city);
								Assert.True(roles.Add(role));
								if (role.Kind == CityWatch.Kind.Gate)
								{
									gates.Add(role.Index / 2);
								}
							}
							Assert.Equal(2, gates.Count);
						}
						Assert.Contains(new CityWatch.Role(CityWatch.Kind.Walls, 0), roles);
						Assert.Contains(new CityWatch.Role(CityWatch.Kind.Streets, 1), roles);
					}
				}
			}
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
		/// Checks that each kind is found by its blueprints' folder and its biome, and that one no kind has is a Plains
		/// city's
		/// </summary>
		[Fact]
		public void FindsAKindByItsFolderAndBiome()
		{
			foreach (CityKind kind in CityKind.All)
			{
				Assert.Same(kind, CityKind.ByFolder(kind.Folder));
				Assert.Same(kind, CityKind.ByBiome(kind.Biome));
			}
			Assert.Same(CityKind.Plains, CityKind.ByFolder(""));
			Assert.Same(CityKind.Plains, CityKind.ByFolder(null));
			Assert.Same(CityKind.Plains, CityKind.ByBiome(ResourceBook.Mountain));
		}

		/// <summary>
		/// Checks that the harbors' names all end in -ness, enough for every harbor, and none is a Plains city's
		/// </summary>
		[Fact]
		public void NamesHarborsNess()
		{
			Assert.True(CityKind.Mistlands.Names.Length >= 6);
			Assert.All(CityKind.Mistlands.Names, (string name) => Assert.EndsWith("ness", name));
			Assert.DoesNotContain(CityKind.Mistlands.Names, (string name) => System.Array.IndexOf(CityKind.Plains.Names, name) >= 0);
		}

		/// <summary>
		/// Checks that each kind of city fills every one of its professions as it moves in
		/// </summary>
		[Fact]
		public void FillsEveryProfession()
		{
			foreach (CityKind kind in CityKind.All)
			{
				List<CityProfessions.Role> city = Fill(kind);
				Assert.Equal<CityProfessions.Role>((Profession.Jarl, false), city[0]);
				foreach (CityProfessions.Slot slot in kind.Slots)
				{
					Assert.Equal(slot.Count, city.FindAll((CityProfessions.Role one) => one.Equals(slot.Role)).Count);
				}
				Assert.False(CityProfessions.MostNeeded(kind, city, null, out CityProfessions.Slot _));
			}
		}

		/// <summary>
		/// Lists what each of a city's first vikings is, in the order they come
		/// </summary>
		/// <param name="kind">The kind of city</param>
		/// <returns>What each is, the Jarl first</returns>
		internal static List<CityProfessions.Role> Fill(CityKind kind)
		{
			List<CityProfessions.Role> city = new List<CityProfessions.Role>();
			while (city.Count < kind.Population)
			{
				city.Add(CityFolk.Next(kind, city, false, false, null));
			}
			return(city);
		}

		/// <summary>
		/// Checks that about half a harbor's vikings are Dvergr, and none of a Plains city's
		/// </summary>
		[Fact]
		public void SplitsAHarborBetweenItsPeoples()
		{
			Assert.True(CityKind.Mistlands.HasDvergr);
			Assert.False(CityKind.Plains.HasDvergr);
			List<CityProfessions.Role> dvergr = Fill(CityKind.Mistlands).FindAll((CityProfessions.Role one) => one.Dvergr);
			Assert.Equal(19, dvergr.Count);
			Assert.Equal(15, dvergr.FindAll((CityProfessions.Role one) => !one.NPC).Count);
			Assert.DoesNotContain(Fill(CityKind.Plains), (CityProfessions.Role one) => one.Dvergr);
		}

		/// <summary>
		/// Checks that a harbor's Woodcutter is a Viking and its PC Foragers are Dvergr, with a Viking for its NPC Forager,
		/// who can take up a dead shopkeeper's place
		/// </summary>
		[Fact]
		public void HarborsPCForagersAreDvergr()
		{
			List<CityProfessions.Role> city = Fill(CityKind.Mistlands);
			Assert.False(Assert.Single(city, (CityProfessions.Role one) => one.Profession == Profession.Woodcutter).Dvergr);
			List<CityProfessions.Role> foragers = city.FindAll((CityProfessions.Role one) => one.Profession == Profession.Forager);
			Assert.Equal(4, foragers.Count);
			Assert.False(Assert.Single(foragers, (CityProfessions.Role one) => one.NPC).Dvergr);
			Assert.Equal(3, foragers.FindAll((CityProfessions.Role one) => !one.NPC && one.Dvergr).Count);
		}

		/// <summary>
		/// Checks that however many of a harbor's vikings die, each is replaced by one of its people
		/// </summary>
		[Fact]
		public void ReplacesDvergrWithDvergr()
		{
			for (int seed = 1; seed <= 50; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				List<CityProfessions.Role> city = Fill(CityKind.Mistlands);
				for (int i = 0; i < 25; i++)
				{
					city.RemoveAt(1 + pick(city.Count - 1));
				}
				while (city.Count < CityKind.Mistlands.Population)
				{
					city.Add(CityFolk.Next(CityKind.Mistlands, city, false, true, null));
				}
				foreach (CityProfessions.Slot slot in CityKind.Mistlands.Slots)
				{
					Assert.Equal(slot.Count, city.FindAll((CityProfessions.Role one) => one.Equals(slot.Role)).Count);
				}
			}
		}

		/// <summary>
		/// Checks that a Dvergr in a Plains city, one who joined from outside, takes up a place like anyone
		/// </summary>
		[Fact]
		public void CountsADvergrInAPlainsCity()
		{
			List<CityProfessions.Role> city = Fill(CityKind.Plains);
			int hunter = city.FindIndex((CityProfessions.Role one) => one.Profession == Profession.Hunter);
			city[hunter] = new CityProfessions.Role { Profession = Profession.Hunter, Dvergr = true };
			Assert.False(CityProfessions.MostNeeded(CityKind.Plains, city, null, out CityProfessions.Slot _));
		}

		/// <summary>
		/// Checks that a harbor's Watch has a mage and an even share of vikings on every shift, however many of its
		/// Vikings are rolled as mages and in whatever order they come - and that no Dvergr is a second mage on a shift.
		/// CityMagesTests checks it once those who died are replaced
		/// </summary>
		/// <param name="percent">How many of 100 Vikings are rolled as mages</param>
		[Theory]
		[InlineData(0)]
		[InlineData(20)]
		[InlineData(100)]
		public void KeepsAMageOnEachShift(int percent)
		{
			int perShift = CityKind.Mistlands.PerShift;
			for (int seed = 1; seed <= 200; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				List<bool> coming = Fill(CityKind.Mistlands).FindAll((CityProfessions.Role one) => one.Profession == Profession.Watch).ConvertAll((CityProfessions.Role one) => one.Dvergr);
				List<CityProfessions.Watcher> watch = new List<CityProfessions.Watcher>();
				while (coming.Count > 0)
				{
					int next = pick(coming.Count);
					bool dvergr = coming[next];
					coming.RemoveAt(next);
					bool rolled = (!dvergr && pick(100) < percent);
					CityProfessions.Shift shift = CityProfessions.PickShift(watch, dvergr, dvergr || rolled, perShift);
					bool mage = CityProfessions.BecomesMage(watch, shift, dvergr, rolled, perShift);
					Assert.False(dvergr && mage && !CityProfessions.LacksMage(watch, shift));
					watch.Add(new CityProfessions.Watcher { Shift = shift, Dvergr = dvergr, Mage = mage });
				}
				for (int shift = 0; shift < CityProfessions.Shifts; shift++)
				{
					List<CityProfessions.Watcher> on = watch.FindAll((CityProfessions.Watcher other) => (int)other.Shift == shift);
					Assert.Equal(perShift, on.Count);
					Assert.Contains(on, (CityProfessions.Watcher other) => other.Mage);
				}
			}
		}

		/// <summary>
		/// Checks that a Viking becomes a mage without being rolled as one only in a shift's last place with no mage on it,
		/// and a mage takes a shift with none ahead of one with fewer vikings
		/// </summary>
		[Fact]
		public void MakesAVikingTheMageAShiftLacks()
		{
			int perShift = CityKind.Mistlands.PerShift;
			CityProfessions.Shift night = CityProfessions.Shift.Night;
			List<CityProfessions.Watcher> watch = new List<CityProfessions.Watcher>();
			for (int i = 0; i < perShift - 1; i++)
			{
				Assert.False(CityProfessions.BecomesMage(watch, night, false, false, perShift));
				Assert.True(CityProfessions.BecomesMage(watch, night, false, true, perShift));
				Assert.True(CityProfessions.BecomesMage(watch, night, true, false, perShift));
				watch.Add(new CityProfessions.Watcher { Shift = night });
			}
			Assert.True(CityProfessions.BecomesMage(watch, night, false, false, perShift));
			for (int shift = 0; shift < (int)night; shift++)
			{
				watch.Add(new CityProfessions.Watcher { Shift = (CityProfessions.Shift)shift, Mage = true });
			}
			Assert.Equal(night, CityProfessions.PickShift(watch, false, true, perShift));
			Assert.NotEqual(night, CityProfessions.PickShift(watch, false, false, perShift));
			watch[0] = new CityProfessions.Watcher { Shift = night, Mage = true };
			Assert.False(CityProfessions.BecomesMage(watch, night, false, false, perShift));
			Assert.False(CityProfessions.BecomesMage(watch, night, true, false, perShift));
		}

		/// <summary>
		/// Checks that a harbor's Maintenance Worker lives with the Smith, both Dvergr, and a Plains city's in the tavern
		/// </summary>
		[Fact]
		public void HousesDvergrTogether()
		{
			Assert.Equal(CityHomes.DesignFor(Profession.Smith, true), CityHomes.HomeFor(CityKind.Mistlands, Profession.MaintenanceWorker, true));
			Assert.Equal(CityDesigns.TavernName, CityHomes.HomeFor(CityKind.Plains, Profession.MaintenanceWorker, true));
			Assert.Equal(CityDesigns.BarracksName, CityHomes.HomeFor(CityKind.Mistlands, Profession.Watch, false));
		}

		/// <summary>
		/// Checks that a harbor's Dvergr, and those who share a shop with one, never marry
		/// </summary>
		[Fact]
		public void MarriesOnlyVikings()
		{
			Assert.Null(CityMarriage.SpouseSide(CityKind.Mistlands, new CityProfessions.Role { Profession = Profession.Adventurer, Dvergr = true }));
			Assert.Null(CityMarriage.SpouseSide(CityKind.Mistlands, (Profession.Merchant, true)));
			System.Predicate<CityProfessions.Role> forBaker = CityMarriage.SpouseSide(CityKind.Mistlands, (Profession.Baker, true));
			Assert.True(forBaker((Profession.Hunter, false)));
			Assert.False(forBaker(new CityProfessions.Role { Profession = Profession.Hunter, Dvergr = true }));
			System.Predicate<CityProfessions.Role> forHunter = CityMarriage.SpouseSide(CityKind.Mistlands, (Profession.Hunter, false));
			Assert.True(forHunter((Profession.Baker, true)));
			Assert.False(forHunter((Profession.Merchant, true)));
		}

		/// <summary>
		/// Checks that a harbor's Dvergr count toward neither diet
		/// </summary>
		[Fact]
		public void LeavesDvergrOutOfTheDiets()
		{
			CityFood.CountDiets(CityKind.Mistlands, false, out int pcs, out int npcs);
			Assert.Equal(19, pcs + npcs);
		}

		/// <summary>
		/// Checks that a harbor's Jarl and shopkeepers all find a spouse among its Vikings, with no more of any profession
		/// than it has, and that none is picked for those who share a shop with a Dvergr, or for a Weaver, whom it doesn't
		/// have. Its NPC Forager is never picked, as the only one who can take up a dead shopkeeper's place
		/// </summary>
		[Fact]
		public void MarriesAHarborsShopkeepers()
		{
			for (int seed = 1; seed <= 200; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				Profession[] spouses = CityMarriage.PickSpouses(CityKind.Mistlands, CityMarriage.PickJarlSpouse(CityKind.Mistlands, pick), null, pick);
				for (int married = 0; married < spouses.Length; married++)
				{
					Profession profession = (Profession)married;
					Assert.Equal(CityMarriage.IsMarried(profession) && profession != Profession.Weaver && !CityKind.Mistlands.SharesHome(profession), spouses[married] != Profession.None);
				}
				Assert.DoesNotContain(Profession.Forager, spouses);
				foreach (CityProfessions.Slot slot in CityKind.Mistlands.Slots)
				{
					Assert.True(slot.Dvergr || !CityMarriage.IsCandidate(slot.Profession, slot.NPC) || System.Array.FindAll(spouses, (Profession spouse) => spouse == slot.Profession).Length <= slot.Count);
				}
			}
		}

		/// <summary>
		/// Checks that a harbor's NPC Forager is the only one who can take up a dead shopkeeper's place, and that a Plains
		/// city has several
		/// </summary>
		[Fact]
		public void OnlyAHarborsNPCForagerTakesUpAShop()
		{
			CityProfessions.Slot heir = Assert.Single(CityKind.Mistlands.Slots, (CityProfessions.Slot slot) => CitySuccession.IsOnlyShopHeir(CityKind.Mistlands, slot));
			Assert.Equal(Profession.Forager, heir.Profession);
			Assert.True(heir.NPC);
			Assert.DoesNotContain(CityKind.Plains.Slots, (CityProfessions.Slot slot) => CitySuccession.IsOnlyShopHeir(CityKind.Plains, slot));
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
		[InlineData("Blueprints/Cities/Mistlands/Roost.blueprint", "Mistlands")]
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
				new VillageBlueprints.Design { Name = "Roost", City = "Mistlands" },
				new VillageBlueprints.Design { Name = "Loose", City = "" }
			};
			Assert.Equal("Gate", Assert.Single(CityDesigns.Of(CityKind.Plains, all)).Name);
			Assert.Equal("Roost", Assert.Single(CityDesigns.Of(CityKind.Mistlands, all)).Name);
		}
	}
}
