using System.Collections.Generic;
using Profession = VikingVillages.CityProfessions.Profession;
using Shift = VikingVillages.CityProfessions.Shift;
using Activity = VikingVillages.CitySchedule.Activity;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the professions a city's vikings take and the schedules they keep
	/// </summary>
	public class CityScheduleTests
	{
		/// <summary>
		/// Checks that the professions add up to the city's 60 vikings besides the Jarl - 45 PC and 15 NPC - and that
		/// filling a city one viking at a time gives every profession its count, and the Watch 6 to each shift
		/// </summary>
		[Fact]
		public void FillsProfessions()
		{
			int pcs = 0;
			int npcs = 0;
			foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
			{
				if (slot.NPC)
				{
					npcs += slot.Count;
				}
				else
				{
					pcs += slot.Count;
				}
			}
			Assert.Equal(45, pcs);
			Assert.Equal(CityKind.Plains.NPCs, npcs);
			Assert.Equal(CityKind.Plains.Population - 1, pcs + npcs);
			foreach (bool npc in new[] { false, true })
			{
				List<CityProfessions.Role> taken = new List<CityProfessions.Role>();
				List<CityProfessions.Watcher> watch = new List<CityProfessions.Watcher>();
				int count = (npc ? npcs : pcs);
				for (int i = 0; i < count; i++)
				{
					CityProfessions.Role picked = CityProfessions.Pick(CityKind.Plains, taken, (CityProfessions.Role role) => role.NPC == npc);
					taken.Add(picked);
					if (picked.Profession == Profession.Watch)
					{
						watch.Add(new CityProfessions.Watcher { Shift = CityProfessions.PickShift(watch, false, false, CityKind.Plains.PerShift) });
					}
				}
				foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
				{
					if (slot.NPC == npc)
					{
						Assert.Equal(slot.Count, taken.FindAll((CityProfessions.Role role) => role.Profession == slot.Profession).Count);
					}
				}
				for (int shift = 0; shift < CityProfessions.Shifts; shift++)
				{
					Assert.Equal(npc ? 0 : CityKind.Plains.PerShift, watch.FindAll((CityProfessions.Watcher other) => (int)other.Shift == shift).Count);
				}
			}
		}

		/// <summary>
		/// Checks that the first few PC vikings take a mix of professions rather than all being Watch
		/// </summary>
		[Fact]
		public void MixesProfessions()
		{
			List<CityProfessions.Role> taken = new List<CityProfessions.Role>();
			for (int i = 0; i < 6; i++)
			{
				taken.Add(CityProfessions.Pick(CityKind.Plains, taken, (CityProfessions.Role role) => !role.NPC));
			}
			Assert.Equal(6, new HashSet<CityProfessions.Role>(taken).Count);
		}

		/// <summary>
		/// Checks the usual day, the early risers', the Tavernkeepers' and each watch shift's, on time
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour</param>
		/// <param name="expected">What's done then</param>
		[Theory]
		[InlineData(Profession.Hunter, Shift.Morning, 3f, Activity.Sleep)]
		[InlineData(Profession.Hunter, Shift.Morning, 6.5f, Activity.WakeUp)]
		[InlineData(Profession.Hunter, Shift.Morning, 12f, Activity.Work)]
		[InlineData(Profession.Hunter, Shift.Morning, 18f, Activity.Tavern)]
		[InlineData(Profession.Hunter, Shift.Morning, 21f, Activity.Tavern)]
		[InlineData(Profession.Hunter, Shift.Morning, 23f, Activity.Sleep)]
		[InlineData(Profession.Baker, Shift.Morning, 5.5f, Activity.WakeUp)]
		[InlineData(Profession.Farmer, Shift.Morning, 6.5f, Activity.Work)]
		[InlineData(Profession.Tavernkeeper, Shift.Morning, 1f, Activity.Work)]
		[InlineData(Profession.Tavernkeeper, Shift.Morning, 5f, Activity.Sleep)]
		[InlineData(Profession.Tavernkeeper, Shift.Morning, 21f, Activity.Work)]
		[InlineData(Profession.Watch, Shift.Morning, 6f, Activity.Work)]
		[InlineData(Profession.Watch, Shift.Morning, 20f, Activity.Sleep)]
		[InlineData(Profession.Watch, Shift.Morning, 23.75f, Activity.WakeUp)]
		[InlineData(Profession.Watch, Shift.Day, 5.75f, Activity.WakeUp)]
		[InlineData(Profession.Watch, Shift.Day, 12f, Activity.Work)]
		[InlineData(Profession.Watch, Shift.Day, 22f, Activity.Sleep)]
		[InlineData(Profession.Watch, Shift.Afternoon, 4f, Activity.Sleep)]
		[InlineData(Profession.Watch, Shift.Afternoon, 10f, Activity.Free)]
		[InlineData(Profession.Watch, Shift.Afternoon, 23f, Activity.Work)]
		[InlineData(Profession.Watch, Shift.Night, 2f, Activity.Work)]
		[InlineData(Profession.Watch, Shift.Night, 12f, Activity.Sleep)]
		[InlineData(Profession.Watch, Shift.Night, 17.75f, Activity.WakeUp)]
		public void KeepsSchedules(object profession, object shift, float hour, object expected)
		{
			Assert.Equal((Activity)expected, CitySchedule.OnTime((Profession)profession, (Shift)shift, hour));
		}

		/// <summary>
		/// Checks that everyone who goes on quests but the Watch keeps the Farmers' day when getting up early for one - up
		/// at 5:00 on the dot, working from 6:00 and in bed as late as ever - and their own day otherwise
		/// </summary>
		/// <param name="profession">The profession</param>
		[Theory]
		[InlineData(Profession.Adventurer)]
		[InlineData(Profession.Hunter)]
		[InlineData(Profession.Forager)]
		[InlineData(Profession.Woodcutter)]
		[InlineData(Profession.Merchant)]
		[InlineData(Profession.Jarl)]
		public void GetsUpEarlyForAQuest(object profession)
		{
			Profession own = (Profession)profession;
			Assert.True(CitySchedule.CanRiseEarly(own));
			Assert.Equal(own, CitySchedule.DayKept(own, false));
			Profession kept = CitySchedule.DayKept(own, true);
			Assert.Equal(0f, CitySchedule.LateMostOf(kept));
			Assert.Equal(Activity.Sleep, CitySchedule.OnTime(kept, Shift.Morning, 4.95f));
			Assert.Equal(Activity.WakeUp, CitySchedule.OnTime(kept, Shift.Morning, 5f));
			Assert.Equal(Activity.Work, CitySchedule.OnTime(kept, Shift.Morning, 6f));
			Assert.Equal(Activity.Tavern, CitySchedule.OnTime(kept, Shift.Morning, 21.9f));
			Assert.Equal(Activity.Sleep, CitySchedule.OnTime(kept, Shift.Morning, 22f));
		}

		/// <summary>
		/// Checks that the Watch and the Tavernkeepers never get up early for a quest, those up at 5:00 every day keep
		/// their own day, and a viking with no profession is given none
		/// </summary>
		[Fact]
		public void SomeKeepTheirOwnMornings()
		{
			Assert.False(CitySchedule.CanRiseEarly(Profession.Watch));
			Assert.False(CitySchedule.CanRiseEarly(Profession.Tavernkeeper));
			Assert.True(CitySchedule.CanRiseEarly(Profession.Weaver));
			Assert.Equal(Profession.Watch, CitySchedule.DayKept(Profession.Watch, true));
			Assert.Equal(Profession.Tavernkeeper, CitySchedule.DayKept(Profession.Tavernkeeper, true));
			Assert.Equal(Profession.None, CitySchedule.DayKept(Profession.None, true));
		}

		/// <summary>
		/// Checks which morning a waiting quest has its vikings up early in - today's until 5:00, none while a quest can
		/// set out, and tomorrow's after that
		/// </summary>
		/// <param name="hour">The hour of day 7</param>
		/// <param name="expected">The day, or -1 for none</param>
		[Theory]
		[InlineData(0f, 7)]
		[InlineData(4.95f, 7)]
		[InlineData(5.05f, -1)]
		[InlineData(6.2f, -1)]
		[InlineData(14.3f, -1)]
		[InlineData(14.5f, 8)]
		[InlineData(23.9f, 8)]
		public void PicksTheMorningToRiseEarly(float hour, int expected)
		{
			Assert.Equal(expected, CityEarlyRise.Morning(7, hour / 24f));
		}

		/// <summary>
		/// Checks that 12 Watch vikings are on watch at every hour of the day
		/// </summary>
		[Fact]
		public void WatchesAllDay()
		{
			for (float hour = 0f; hour < 24f; hour += 0.25f)
			{
				int on = 0;
				for (int shift = 0; shift < CityProfessions.Shifts; shift++)
				{
					if (CitySchedule.OnTime(Profession.Watch, (Shift)shift, hour) == Activity.Work)
					{
						on += CityKind.Plains.PerShift;
					}
				}
				Assert.Equal(12, on);
			}
		}

		/// <summary>
		/// Checks that getting up late pushes the morning back but keeps the tavern and bedtime to the clock
		/// </summary>
		[Fact]
		public void RunsLate()
		{
			Assert.Equal(Activity.Sleep, CitySchedule.At(Profession.Hunter, Shift.Morning, 6.2f, 0.3f));
			Assert.Equal(Activity.WakeUp, CitySchedule.At(Profession.Hunter, Shift.Morning, 7.2f, 0.3f));
			Assert.Equal(Activity.Work, CitySchedule.At(Profession.Hunter, Shift.Morning, 7.4f, 0.3f));
			Assert.Equal(Activity.Tavern, CitySchedule.At(Profession.Hunter, Shift.Morning, 20.1f, 0.3f));
			Assert.Equal(Activity.Sleep, CitySchedule.At(Profession.Hunter, Shift.Morning, 22.1f, 0.3f));
			Assert.Equal(Activity.WakeUp, CitySchedule.At(Profession.Watch, Shift.Morning, 0.05f, 0.1f));
		}

		/// <summary>
		/// Checks that a viking that got up late runs for the first half hour of its work, by its own late clock, and
		/// one on time never does
		/// </summary>
		[Fact]
		public void RunsToWorkWhenLate()
		{
			Assert.False(CitySchedule.RunsLate(Profession.Hunter, Shift.Morning, 7.2f, 0.3f));
			Assert.True(CitySchedule.RunsLate(Profession.Hunter, Shift.Morning, 7.4f, 0.3f));
			Assert.True(CitySchedule.RunsLate(Profession.Hunter, Shift.Morning, 7.75f, 0.3f));
			Assert.False(CitySchedule.RunsLate(Profession.Hunter, Shift.Morning, 7.85f, 0.3f));
			Assert.False(CitySchedule.RunsLate(Profession.Hunter, Shift.Morning, 7.1f, 0f));
			Assert.True(CitySchedule.RunsLate(Profession.Watch, Shift.Day, 6.15f, 0.1f));
			Assert.False(CitySchedule.RunsLate(Profession.Watch, Shift.Day, 7f, 0.1f));
		}

		/// <summary>
		/// Checks how long ago the part of a day began, across midnight too
		/// </summary>
		[Fact]
		public void FindsPartStarts()
		{
			Assert.Equal(1.5f, CitySchedule.SincePartStart(Profession.Hunter, Shift.Morning, 18.5f), 3);
			Assert.Equal(3f, CitySchedule.SincePartStart(Profession.Hunter, Shift.Morning, 1f), 3);
			Assert.Equal(9f, CitySchedule.SincePartStart(Profession.Tavernkeeper, Shift.Morning, 1f), 3);
		}

		/// <summary>
		/// Checks how long until the part of a day ends, across midnight too
		/// </summary>
		[Fact]
		public void FindsPartEnds()
		{
			Assert.Equal(1f, CitySchedule.UntilPartEnd(Profession.Hunter, Shift.Morning, 16f), 3);
			Assert.Equal(3.5f, CitySchedule.UntilPartEnd(Profession.Hunter, Shift.Morning, 18.5f), 3);
			Assert.Equal(1f, CitySchedule.UntilPartEnd(Profession.Tavernkeeper, Shift.Morning, 1f), 3);
			Assert.Equal(3f, CitySchedule.UntilPartEnd(Profession.Tavernkeeper, Shift.Morning, 23f), 3);
		}

		/// <summary>
		/// Checks that the Farmers' work time, 6:00 to 17:00, is half over from 11:30, and that the hours outside it count
		/// as over
		/// </summary>
		[Fact]
		public void FindsWorkHalfOver()
		{
			Assert.False(CitySchedule.WorkHalfOver(Profession.Farmer, Shift.Morning, 6f));
			Assert.False(CitySchedule.WorkHalfOver(Profession.Farmer, Shift.Morning, 11.4f));
			Assert.True(CitySchedule.WorkHalfOver(Profession.Farmer, Shift.Morning, 11.5f));
			Assert.True(CitySchedule.WorkHalfOver(Profession.Farmer, Shift.Morning, 16.9f));
			Assert.True(CitySchedule.WorkHalfOver(Profession.Farmer, Shift.Morning, 17.5f));
			Assert.True(CitySchedule.WorkHalfOver(Profession.Farmer, Shift.Morning, 5.5f));
		}

		/// <summary>
		/// Checks which professions keep a shop they mind when there's no work for them - the Baker, Brewer, Chef,
		/// Merchant, Smith and Weaver, and no one else
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="expected">Whether it keeps a shop</param>
		[Theory]
		[InlineData(Profession.Baker, true)]
		[InlineData(Profession.Brewer, true)]
		[InlineData(Profession.Chef, true)]
		[InlineData(Profession.Merchant, true)]
		[InlineData(Profession.Smith, true)]
		[InlineData(Profession.Weaver, true)]
		[InlineData(Profession.Tavernkeeper, false)]
		[InlineData(Profession.Hunter, false)]
		public void KeepsShop(object profession, bool expected)
		{
			Assert.Equal(expected, CityProfessions.KeepsShop((Profession)profession));
		}

		/// <summary>
		/// Checks where each profession's jobs may take it
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="expected">Where</param>
		[Theory]
		[InlineData(Profession.Watch, CityRange.Range.City)]
		[InlineData(Profession.Adventurer, CityRange.Range.City)]
		[InlineData(Profession.Merchant, CityRange.Range.City)]
		[InlineData(Profession.Tavernkeeper, CityRange.Range.City)]
		[InlineData(Profession.Jarl, CityRange.Range.CityAndFarm)]
		[InlineData(Profession.Brewer, CityRange.Range.CityAndFarm)]
		[InlineData(Profession.Farmer, CityRange.Range.CityAndFarm)]
		[InlineData(Profession.FarmGuard, CityRange.Range.CityAndFarm)]
		[InlineData(Profession.MaintenanceWorker, CityRange.Range.Anywhere)]
		[InlineData(Profession.Hunter, CityRange.Range.Anywhere)]
		[InlineData(Profession.Forager, CityRange.Range.Anywhere)]
		[InlineData(Profession.Woodcutter, CityRange.Range.Anywhere)]
		[InlineData(Profession.None, CityRange.Range.Anywhere)]
		public void KeepsToRange(object profession, object expected)
		{
			Assert.Equal((CityRange.Range)expected, CityRange.Of((Profession)profession));
		}

		/// <summary>
		/// Checks that each color scheme dresses its vikings in its own cape colors, a scheme of two colors half in each
		/// </summary>
		[Fact]
		public void DressesInCityColors()
		{
			foreach (CityColors.Scheme scheme in CityColors.Schemes)
			{
				Assert.NotEmpty(scheme.Capes);
				HashSet<int> worn = new HashSet<int>();
				for (int seed = 0; seed < 20; seed++)
				{
					worn.Add(CityColors.CapeStyle(scheme, seed));
				}
				Assert.Equal(new HashSet<int>(scheme.Capes), worn);
			}
			Assert.Equal(CityColors.CapeRed, CityColors.CapeStyle(CityColors.Schemes[0], -7));
		}

		/// <summary>
		/// Checks each profession's gear - circlets for every PC viking and the Jarl and no light for the other NPC
		/// vikings, belts for the Merchant and Smith, wider pockets for the Merchant, and the dice left alone for a PC
		/// viking with no profession, while a village's NPC viking always gets a torch
		/// </summary>
		[Fact]
		public void GivesProfessionGear()
		{
			Assert.Equal(CityGear.Light.Circlet, CityGear.LightFor(Profession.Hunter, false, false));
			Assert.Equal(CityGear.Light.Circlet, CityGear.LightFor(Profession.Jarl, true, false));
			Assert.Equal(CityGear.Light.None, CityGear.LightFor(Profession.Baker, true, true));
			Assert.Equal(CityGear.Light.Torch, CityGear.LightFor(Profession.None, false, false));
			Assert.Equal(CityGear.Light.Circlet, CityGear.LightFor(Profession.None, false, true));
			Assert.Equal(CityGear.Light.Torch, CityGear.LightFor(Profession.None, true, true));
			Assert.True(CityGear.BeltFor(Profession.Smith, false));
			Assert.False(CityGear.BeltFor(Profession.Weaver, false));
			Assert.Equal(VikingUpgrades.WiderRows, CityGear.RowsFor(Profession.Merchant, VikingUpgrades.PlainRows));
			Assert.Equal(VikingUpgrades.DeeperRows, CityGear.RowsFor(Profession.Merchant, VikingUpgrades.DeeperRows));
			Assert.Equal(VikingUpgrades.PlainRows, CityGear.RowsFor(Profession.Chef, VikingUpgrades.PlainRows));
		}

		/// <summary>
		/// Checks who ever has a dverger circlet - every PC viking, and of the NPC vikings only a city's Jarl
		/// </summary>
		[Fact]
		public void WantsCircletOnlyForPCVikingsAndTheJarl()
		{
			Assert.True(CityGear.WantsCirclet(false, Profession.None));
			Assert.True(CityGear.WantsCirclet(false, Profession.Farmer));
			Assert.True(CityGear.WantsCirclet(true, Profession.Jarl));
			Assert.False(CityGear.WantsCirclet(true, Profession.Farmer));
			Assert.False(CityGear.WantsCirclet(true, Profession.Merchant));
			Assert.False(CityGear.WantsCirclet(true, Profession.None));
		}

		/// <summary>
		/// Checks that only a city viking's cape comes from the Weaver, and the rest of their gear doesn't
		/// </summary>
		[Fact]
		public void LeavesCityCapesToTheWeaver()
		{
			Assert.True(CityGear.FromWeaver(Profession.Hunter, ItemDrop.ItemData.ItemType.Shoulder));
			Assert.False(CityGear.FromWeaver(Profession.Hunter, ItemDrop.ItemData.ItemType.Chest));
			Assert.False(CityGear.FromWeaver(Profession.None, ItemDrop.ItemData.ItemType.Shoulder));
		}

		/// <summary>
		/// Checks that a Farmer always picks harvester clothes and every other city NPC viking never does, whatever the
		/// roll
		/// </summary>
		[Fact]
		public void DressesFarmers()
		{
			string[] chests = { "ArmorDress1", "ArmorTunic1", NPCVikings.HarvestTunic, NPCVikings.HarvestDress };
			for (float roll = 0f; roll <= 1f; roll += 0.05f)
			{
				string farmer = chests[(int)(CityGear.ChestRoll(chests, Profession.Farmer, roll) * chests.Length)];
				string baker = chests[(int)(CityGear.ChestRoll(chests, Profession.Baker, roll) * chests.Length)];
				Assert.True(farmer == NPCVikings.HarvestTunic || farmer == NPCVikings.HarvestDress);
				Assert.False(baker == NPCVikings.HarvestTunic || baker == NPCVikings.HarvestDress);
			}
			Assert.Equal(0.3f, CityGear.ChestRoll(chests, Profession.None, 0.3f));
		}

		/// <summary>
		/// Checks that the profession picked for the Jarl's spouse is each of those the Jarl can marry about as often, and
		/// never any other
		/// </summary>
		[Fact]
		public void PicksTheJarlsSpouse()
		{
			System.Func<int, int> pick = CityLayoutTests.Seeded(5);
			Dictionary<Profession, int> picked = new Dictionary<Profession, int>();
			for (int i = 0; i < 1000; i++)
			{
				Profession profession = CityMarriage.PickJarlSpouse(CityKind.Plains, pick);
				picked.TryGetValue(profession, out int times);
				picked[profession] = times + 1;
			}
			Assert.Equal(new HashSet<Profession> { Profession.Adventurer, Profession.FarmGuard, Profession.Forager, Profession.Hunter, Profession.MaintenanceWorker }, new HashSet<Profession>(picked.Keys));
			Assert.All(picked.Values, (int times) => Assert.InRange(times, 150, 250));
		}

		/// <summary>
		/// Checks that the professions picked for the six shopkeepers' spouses are each of those they can marry about as
		/// often for every shopkeeper, and never any other, with no more of any than the city has, the Jarl's spouse
		/// counted - the Farmers, Hunters and Adventurers, whom the city has enough of, alike, the 2 Farm Guards and 2 NPC
		/// Foragers a little less often and the one Maintenance Worker the least
		/// </summary>
		[Fact]
		public void PicksTheShopkeepersSpouses()
		{
			const int Cities = 6000;
			System.Func<int, int> pick = CityLayoutTests.Seeded(7);
			Dictionary<(Profession Married, Profession Spouse), int> picked = new Dictionary<(Profession, Profession), int>();
			for (int i = 0; i < Cities; i++)
			{
				Profession jarlSpouse = CityMarriage.PickJarlSpouse(CityKind.Plains, pick);
				Profession[] spouses = CityMarriage.PickSpouses(CityKind.Plains, jarlSpouse, null, pick);
				Assert.Equal(jarlSpouse, spouses[(int)Profession.Jarl]);
				Assert.All(CityKind.Plains.Slots, (CityProfessions.Slot slot) => Assert.True(!CityMarriage.IsCandidate(slot.Profession, slot.NPC) || System.Array.FindAll(spouses, (Profession spouse) => spouse == slot.Profession).Length <= slot.Count));
				for (int married = 0; married < spouses.Length; married++)
				{
					Assert.Equal(CityMarriage.IsMarried((Profession)married), spouses[married] != Profession.None);
					if (CityProfessions.KeepsShop((Profession)married))
					{
						picked.TryGetValue(((Profession)married, spouses[married]), out int times);
						picked[((Profession)married, spouses[married])] = times + 1;
					}
				}
			}
			Dictionary<Profession, float> odds = new Dictionary<Profession, float>
			{
				{ Profession.Adventurer, 0.194f },
				{ Profession.Farmer, 0.194f },
				{ Profession.Hunter, 0.194f },
				{ Profession.FarmGuard, 0.162f },
				{ Profession.Forager, 0.162f },
				{ Profession.MaintenanceWorker, 0.092f }
			};
			Assert.Equal(6 * odds.Count, picked.Count);
			Assert.All(picked, (KeyValuePair<(Profession Married, Profession Spouse), int> one) => Assert.InRange((float)one.Value / Cities, odds[one.Key.Spouse] - 0.025f, odds[one.Key.Spouse] + 0.025f));
		}

		/// <summary>
		/// Checks that while the Jarl and a shopkeeper wait for spouses of the professions picked for them, only one of
		/// each marries them, PC Foragers left out, and that with none picked any candidate does
		/// </summary>
		[Fact]
		public void WaitForTheirSpouses()
		{
			System.Func<int, int> first = (int count) => 0;
			System.Func<int, int> last = (int count) => count - 1;
			Profession[] spouses = new Profession[System.Enum.GetValues(typeof(Profession)).Length];
			spouses[(int)Profession.Jarl] = Profession.Forager;
			spouses[(int)Profession.Baker] = Profession.Hunter;
			foreach (bool npc in new[] { false, true })
			{
				List<(Profession Profession, bool NPC, bool Wed)> waiting = new List<(Profession, bool, bool)> { (Profession.Baker, true, false), (Profession.Jarl, npc, false) };
				Assert.Equal(1, CityMarriage.PickSpouse(Profession.Forager, true, waiting, spouses, first));
				Assert.Equal(-1, CityMarriage.PickSpouse(Profession.Forager, false, waiting, spouses, first));
				Assert.Equal(0, CityMarriage.PickSpouse(Profession.Hunter, false, waiting, spouses, last));
				Assert.Equal(-1, CityMarriage.PickSpouse(Profession.Adventurer, false, waiting, spouses, first));
				Assert.Equal(1, CityMarriage.PickSpouse(Profession.Hunter, false, waiting, null, last));
				List<(Profession Profession, bool NPC, bool Wed)> candidates = new List<(Profession, bool, bool)> { (Profession.Hunter, false, false), (Profession.Forager, true, false) };
				Assert.Equal(1, CityMarriage.PickSpouse(Profession.Jarl, npc, candidates, spouses, first));
				Assert.Equal(0, CityMarriage.PickSpouse(Profession.Baker, true, candidates, spouses, last));
				Assert.Equal(-1, CityMarriage.PickSpouse(Profession.Baker, true, candidates.GetRange(1, 1), spouses, first));
				Assert.Equal(0, CityMarriage.PickSpouse(Profession.Jarl, npc, candidates, null, first));
			}
		}

		/// <summary>
		/// Checks that a city filled one viking at a time, PC and NPC spread as the city spreads them, ends with its Jarl
		/// and six shopkeepers each married to one of the profession picked for their spouse, and no one married twice -
		/// whichever profession is picked for the Jarl's, for a PC and an NPC Jarl
		/// </summary>
		/// <param name="jarlSpouse">The profession picked for the Jarl's spouse</param>
		[Theory]
		[InlineData(Profession.Adventurer)]
		[InlineData(Profession.FarmGuard)]
		[InlineData(Profession.Forager)]
		[InlineData(Profession.Hunter)]
		[InlineData(Profession.MaintenanceWorker)]
		internal void MarriesShopkeepers(Profession jarlSpouse)
		{
			for (int seed = 1; seed <= 20; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				Profession[] spouses = CityMarriage.PickSpouses(CityKind.Plains, jarlSpouse, null, pick);
				List<(Profession Profession, bool NPC, int Spouse)> city = Filled(spouses, seed % 2 == 0, pick);
				Assert.Equal(14, city.FindAll(((Profession Profession, bool NPC, int Spouse) viking) => viking.Spouse >= 0).Count);
				List<(Profession Profession, bool NPC, int Spouse)> married = city.FindAll(((Profession Profession, bool NPC, int Spouse) viking) => CityMarriage.IsMarried(viking.Profession));
				Assert.Equal(7, married.Count);
				Assert.All(married, ((Profession Profession, bool NPC, int Spouse) viking) => Assert.True(viking.Spouse >= 0 && city[viking.Spouse].Profession == spouses[(int)viking.Profession] && CityMarriage.IsCandidate(city[viking.Spouse].Profession, city[viking.Spouse].NPC)));
			}
		}

		/// <summary>
		/// Checks that a Jarl and shopkeepers left without the spouses picked for them, all waiting for the city's one
		/// Maintenance Worker, each marry another candidate once everyone has moved in
		/// </summary>
		[Fact]
		public void MarriesThoseLeftWaiting()
		{
			System.Func<int, int> pick = CityLayoutTests.Seeded(3);
			Profession[] spouses = System.Array.ConvertAll((Profession[])System.Enum.GetValues(typeof(Profession)), (Profession profession) => (CityMarriage.IsMarried(profession) ? Profession.MaintenanceWorker : Profession.None));
			List<(Profession Profession, bool NPC, int Spouse)> city = Filled(spouses, false, pick);
			Assert.Equal(2, city.FindAll(((Profession Profession, bool NPC, int Spouse) viking) => viking.Spouse >= 0).Count);
			for (int i = 0; i < city.Count; i++)
			{
				if (CityMarriage.IsMarried(city[i].Profession) && city[i].Spouse < 0)
				{
					Marry(city, i, city.Count, null, pick);
				}
			}
			Assert.All(city, ((Profession Profession, bool NPC, int Spouse) viking) => Assert.True(!CityMarriage.IsMarried(viking.Profession) || (viking.Spouse >= 0 && CityMarriage.CanWed(viking.Profession, viking.NPC, city[viking.Spouse].Profession, city[viking.Spouse].NPC))));
			Assert.Equal(14, city.FindAll(((Profession Profession, bool NPC, int Spouse) viking) => viking.Spouse >= 0).Count);
		}

		/// <summary>
		/// Fills a city one viking at a time, each marrying one of those there before it as it comes
		/// </summary>
		/// <param name="spouses">The professions picked for the spouses, by the married one's</param>
		/// <param name="npcJarl">Whether the Jarl is an NPC viking</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The city's vikings, each with the index of its spouse, or -1 for none</returns>
		private static List<(Profession Profession, bool NPC, int Spouse)> Filled(Profession[] spouses, bool npcJarl, System.Func<int, int> pick)
		{
			List<(Profession Profession, bool NPC, int Spouse)> city = new List<(Profession, bool, int)> { (Profession.Jarl, npcJarl, -1) };
			int npcs = 0;
			for (int i = 0; i < CityKind.Plains.Population - 1; i++)
			{
				bool npc = CityFolk.NextIsNPC(i, npcs, CityKind.Plains.NPCs, CityKind.Plains.Population - 1);
				npcs += (npc ? 1 : 0);
				List<CityProfessions.Role> taken = city.FindAll(((Profession Profession, bool NPC, int Spouse) other) => other.Profession != Profession.Jarl).ConvertAll(((Profession Profession, bool NPC, int Spouse) other) => new CityProfessions.Role { Profession = other.Profession, NPC = other.NPC });
				city.Add((CityProfessions.Pick(CityKind.Plains, taken, (CityProfessions.Role role) => role.NPC == npc).Profession, npc, -1));
			}
			for (int i = 0; i < city.Count; i++)
			{
				Marry(city, i, i, spouses, pick);
			}
			return(city);
		}

		/// <summary>
		/// Marries one of a city's vikings to one waiting for a spouse, when there is one
		/// </summary>
		/// <param name="city">The city's vikings, each with the index of its spouse, or -1 for none, changed</param>
		/// <param name="index">The one's index</param>
		/// <param name="count">How many of the vikings, from the first, it may marry one of</param>
		/// <param name="spouses">The professions picked for the spouses, by the married one's, or null for any</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		private static void Marry(List<(Profession Profession, bool NPC, int Spouse)> city, int index, int count, Profession[] spouses, System.Func<int, int> pick)
		{
			List<(Profession Profession, bool NPC, bool Wed)> others = city.GetRange(0, count).ConvertAll(((Profession Profession, bool NPC, int Spouse) other) => (other.Profession, other.NPC, other.Spouse >= 0));
			int spouse = CityMarriage.PickSpouse(city[index].Profession, city[index].NPC, others, spouses, pick);
			if (spouse >= 0)
			{
				Assert.True(city[index].Spouse < 0 && city[spouse].Spouse < 0);
				city[index] = (city[index].Profession, city[index].NPC, spouse);
				city[spouse] = (city[spouse].Profession, city[spouse].NPC, index);
			}
		}

		/// <summary>
		/// Checks that the Jarl never marries a Farmer, whichever of the two comes to the city last, while another married
		/// profession does
		/// </summary>
		[Fact]
		public void JarlNeverMarriesAFarmer()
		{
			System.Func<int, int> first = (int count) => 0;
			List<(Profession Profession, bool NPC, bool Wed)> farmer = new List<(Profession, bool, bool)> { (Profession.Farmer, true, false) };
			List<(Profession Profession, bool NPC, bool Wed)> jarl = new List<(Profession, bool, bool)> { (Profession.Jarl, false, false) };
			List<(Profession Profession, bool NPC, bool Wed)> smith = new List<(Profession, bool, bool)> { (Profession.Smith, true, false) };
			Assert.Equal(-1, CityMarriage.PickSpouse(Profession.Jarl, false, farmer, null, first));
			Assert.Equal(-1, CityMarriage.PickSpouse(Profession.Farmer, true, jarl, null, first));
			Assert.Equal(0, CityMarriage.PickSpouse(Profession.Smith, true, farmer, null, first));
			Assert.Equal(0, CityMarriage.PickSpouse(Profession.Farmer, true, smith, null, first));
			Assert.Equal(0, CityMarriage.PickSpouse(Profession.Hunter, false, jarl, null, first));
		}

		/// <summary>
		/// Checks who takes up a dead viking's place - an unmarried NPC Forager, Farmer or Maintenance Worker for a
		/// shopkeeper, never a PC Forager, a Watch or the like for the Jarl, anyone with none of those, and no one for a
		/// profession no one takes up - and who a widow or widower marries
		/// </summary>
		[Fact]
		public void PicksHeirs()
		{
			System.Func<int, int> first = (int count) => 0;
			List<CitySuccession.Member> living = new List<CitySuccession.Member>
			{
				new CitySuccession.Member { Profession = Profession.Forager, NPC = false },
				new CitySuccession.Member { Profession = Profession.Farmer, NPC = true, Wed = true },
				new CitySuccession.Member { Profession = Profession.Watch, NPC = false },
				new CitySuccession.Member { Profession = Profession.MaintenanceWorker, NPC = true }
			};
			Assert.Equal(3, CitySuccession.PickHeir(Profession.Baker, living, first));
			Assert.Equal(2, CitySuccession.PickHeir(Profession.Jarl, living, first));
			Assert.Equal(-1, CitySuccession.PickHeir(Profession.Hunter, living, first));
			Assert.Equal(3, CitySuccession.PickMatch(Profession.Baker, living, first));
			List<CitySuccession.Member> farmers = new List<CitySuccession.Member>
			{
				new CitySuccession.Member { Profession = Profession.Farmer, NPC = true },
				new CitySuccession.Member { Profession = Profession.Adventurer, NPC = false }
			};
			Assert.Equal(0, CitySuccession.PickMatch(Profession.Smith, farmers, first));
			Assert.Equal(1, CitySuccession.PickMatch(Profession.Jarl, farmers, first));
			List<CitySuccession.Member> few = new List<CitySuccession.Member> { new CitySuccession.Member { Profession = Profession.Hunter, Wed = true } };
			Assert.Equal(-1, CitySuccession.PickHeir(Profession.Chef, few, first));
			Assert.Equal(0, CitySuccession.PickHeir(Profession.Jarl, few, first));
		}

		/// <summary>
		/// Checks that a Dvergr never becomes Jarl, takes up a shop with a widow or widower, or marries one, even with no
		/// one else to
		/// </summary>
		[Fact]
		public void NoDvergrTakesUpAJarlsOrSpousesPlace()
		{
			System.Func<int, int> first = (int count) => 0;
			List<CitySuccession.Member> living = new List<CitySuccession.Member>
			{
				new CitySuccession.Member { Profession = Profession.Watch, Dvergr = true },
				new CitySuccession.Member { Profession = Profession.Watch, Dvergr = true },
				new CitySuccession.Member { Profession = Profession.Forager, NPC = true, Dvergr = true }
			};
			Assert.Equal(-1, CitySuccession.PickHeir(Profession.Jarl, living, first));
			Assert.Equal(-1, CitySuccession.PickHeir(Profession.Baker, living, first));
			Assert.Equal(-1, CitySuccession.PickMatch(Profession.Baker, living, first));
			Assert.Equal(-1, CitySuccession.PickWatchCouple(living, first).Jarl);
			living.Add(new CitySuccession.Member { Profession = Profession.Hunter, Wed = true });
			Assert.Equal(3, CitySuccession.PickHeir(Profession.Jarl, living, first));
		}

		/// <summary>
		/// Checks that a dead Jarl's place goes to someone unmarried of any profession before a married Watch, and to
		/// someone married only when everyone is
		/// </summary>
		[Fact]
		public void TheUnmarriedBecomeJarlFirst()
		{
			System.Func<int, int> first = (int count) => 0;
			List<CitySuccession.Member> living = new List<CitySuccession.Member>
			{
				new CitySuccession.Member { Profession = Profession.Watch, Wed = true },
				new CitySuccession.Member { Profession = Profession.Hunter, Wed = true },
				new CitySuccession.Member { Profession = Profession.Hunter }
			};
			Assert.Equal(2, CitySuccession.PickHeir(Profession.Jarl, living, first));
			living.RemoveAt(2);
			Assert.Equal(0, CitySuccession.PickHeir(Profession.Jarl, living, first));
		}

		/// <summary>
		/// Checks that a dead shopkeeper's widow or widower never takes up the shop, whichever of the professions that can
		/// is theirs, even with no one else to
		/// </summary>
		[Fact]
		public void NoShopGoesToItsWidowOrWidower()
		{
			System.Func<int, int> first = (int count) => 0;
			foreach (Profession shop in new Profession[] { Profession.Baker, Profession.Brewer, Profession.Chef, Profession.Merchant, Profession.Smith, Profession.Weaver })
			{
				foreach (Profession own in new Profession[] { Profession.Forager, Profession.Farmer, Profession.MaintenanceWorker })
				{
					List<CitySuccession.Member> living = new List<CitySuccession.Member>
					{
						new CitySuccession.Member { Profession = own, NPC = true, Widowed = true },
						new CitySuccession.Member { Profession = Profession.Hunter },
						new CitySuccession.Member { Profession = Profession.Farmer, NPC = true }
					};
					Assert.Equal(2, CitySuccession.PickHeir(shop, living, first));
					living.RemoveAt(2);
					Assert.Equal(-1, CitySuccession.PickHeir(shop, living, first));
				}
			}
		}

		/// <summary>
		/// Checks that a dead Jarl's widow or widower becomes Jarl only after everyone else unmarried, whatever their
		/// professions, but before anyone married
		/// </summary>
		[Fact]
		public void TheJarlsWidowOrWidowerBecomesJarlLast()
		{
			System.Func<int, int> first = (int count) => 0;
			List<CitySuccession.Member> living = new List<CitySuccession.Member>
			{
				new CitySuccession.Member { Profession = Profession.Watch, Wed = true },
				new CitySuccession.Member { Profession = Profession.Adventurer, Widowed = true },
				new CitySuccession.Member { Profession = Profession.Hunter },
				new CitySuccession.Member { Profession = Profession.Watch }
			};
			Assert.Equal(3, CitySuccession.PickHeir(Profession.Jarl, living, first));
			living.RemoveAt(3);
			Assert.Equal(2, CitySuccession.PickHeir(Profession.Jarl, living, first));
			living.RemoveAt(2);
			Assert.Equal(1, CitySuccession.PickHeir(Profession.Jarl, living, first));
		}

		/// <summary>
		/// Checks that no one married is picked to marry - not a widow's or widower's match, not a new viking's spouse, and
		/// neither of the couple who follow a dead Jarl and spouse
		/// </summary>
		[Fact]
		public void NoOneMarriedIsPickedToMarry()
		{
			System.Func<int, int> first = (int count) => 0;
			List<CitySuccession.Member> living = new List<CitySuccession.Member>
			{
				new CitySuccession.Member { Profession = Profession.Adventurer, Wed = true },
				new CitySuccession.Member { Profession = Profession.Farmer, NPC = true, Wed = true },
				new CitySuccession.Member { Profession = Profession.Watch, Wed = true },
				new CitySuccession.Member { Profession = Profession.Watch }
			};
			Assert.Equal(-1, CitySuccession.PickMatch(Profession.Smith, living, first));
			Assert.Equal(-1, CitySuccession.PickHeir(Profession.Smith, living, first));
			Assert.Equal(-1, CitySuccession.PickWatchCouple(living, first).Jarl);
			List<(Profession Profession, bool NPC, bool Wed)> others = new List<(Profession, bool, bool)> { (Profession.Adventurer, false, true), (Profession.Farmer, true, true) };
			Assert.Equal(-1, CityMarriage.PickSpouse(Profession.Smith, true, others, null, first));
		}

		/// <summary>
		/// Checks that a viking is taken when it notes a spouse, even one no one in the city is, or when another viking
		/// notes it as theirs - and not otherwise, one with no tag among them
		/// </summary>
		[Fact]
		public void OneOfACoupleIsTakenWhicheverOfThemNotesIt()
		{
			HashSet<long> spouses = new HashSet<long> { 0L, 5L };
			Assert.True(CityMarriage.IsTaken(9L, 1L, spouses));
			Assert.True(CityMarriage.IsTaken(9L, 0L, spouses));
			Assert.True(CityMarriage.IsTaken(0L, 5L, spouses));
			Assert.False(CityMarriage.IsTaken(0L, 1L, spouses));
			Assert.False(CityMarriage.IsTaken(0L, 0L, spouses));
		}

		/// <summary>
		/// Checks that with the Jarl and spouse both dead, 2 of the Watch not married take up their places, the betrothed
		/// swapping with an Adventurer of their own kind not married, never a Dvergr - and that it takes 2 of the Watch
		/// </summary>
		[Fact]
		public void TheWatchTakesUpTheJarlsPlaces()
		{
			System.Func<int, int> first = (int count) => 0;
			List<CitySuccession.Member> living = new List<CitySuccession.Member>
			{
				new CitySuccession.Member { Profession = Profession.Adventurer, NPC = false, Wed = true },
				new CitySuccession.Member { Profession = Profession.Watch, NPC = false },
				new CitySuccession.Member { Profession = Profession.Adventurer, NPC = true },
				new CitySuccession.Member { Profession = Profession.Watch, NPC = false },
				new CitySuccession.Member { Profession = Profession.Adventurer, NPC = false }
			};
			CitySuccession.WatchCouple couple = CitySuccession.PickWatchCouple(living, first);
			Assert.Equal(1, couple.Jarl);
			Assert.Equal(3, couple.Betrothed);
			Assert.Equal(4, couple.Adventurer);
			living[4] = new CitySuccession.Member { Profession = Profession.Adventurer, Dvergr = true };
			Assert.Equal(-1, CitySuccession.PickWatchCouple(living, first).Adventurer);
			living.RemoveAt(4);
			Assert.Equal(-1, CitySuccession.PickWatchCouple(living, first).Adventurer);
			living.RemoveAt(3);
			Assert.Equal(-1, CitySuccession.PickWatchCouple(living, first).Jarl);
		}

		/// <summary>
		/// Checks when a city's dead are replaced - a death by day between 6:30 and 7:30 the next morning, one in the
		/// evening between 15:30 and 16:30 the next day and one before dawn between 15:30 and 16:30 that day, each death
		/// always at the same time - and that none come at night, or past the day's 5
		/// </summary>
		[Fact]
		public void ReplacesTheDead()
		{
			const double Day = 1800.0;
			double noonDay2 = 2.0 * Day + 0.5 * Day;
			AssertWithin(3.0, 6.5, CityRespawns.DueAt(noonDay2, Day), Day);
			AssertWithin(3.0, 15.5, CityRespawns.DueAt(2.0 * Day + 0.9 * Day, Day), Day);
			AssertWithin(2.0, 15.5, CityRespawns.DueAt(2.0 * Day + 0.05 * Day, Day), Day);
			Assert.Equal(CityRespawns.DueAt(noonDay2, Day), CityRespawns.DueAt(noonDay2, Day));
			List<double> deaths = new List<double> { noonDay2, noonDay2 + 1.0, noonDay2 + 2.0, noonDay2 + 3.0, noonDay2 + 4.0, noonDay2 + 5.0 };
			double morning = 3.0 * Day + CityRespawns.AtHour(8.0) * Day;
			Assert.Equal(5, CityRespawns.DueCount(deaths, Day, morning, 10, 0));
			Assert.Equal(2, CityRespawns.DueCount(deaths, Day, morning, 10, 3));
			Assert.Equal(0, CityRespawns.DueCount(deaths, Day, 3.0 * Day + CityRespawns.AtHour(6.25) * Day, 10, 0));
			Assert.Equal(0, CityRespawns.DueCount(deaths, Day, 3.0 * Day + 0.9 * Day, 10, 0));
			Assert.Equal(0, CityRespawns.DueCount(deaths, Day, 2.0 * Day + 0.6 * Day, 10, 0));
			Assert.Equal(0.15, CityRespawns.AtHour(6.0), 6);
			Assert.Equal(0.85, CityRespawns.AtHour(18.0), 6);
		}

		/// <summary>
		/// Checks that the times a city's dead are replaced at spread across their hour - never outside it, and not all
		/// at its start or end
		/// </summary>
		[Fact]
		public void SpreadsArrivalsAcrossTheHour()
		{
			double least = 1.0;
			double most = 0.0;
			for (int i = 0; i < 200; i++)
			{
				double spread = CityRespawns.Spread(1000.0 + i * 7.3);
				Assert.InRange(spread, 0.0, 0.999999);
				least = System.Math.Min(least, spread);
				most = System.Math.Max(most, spread);
			}
			Assert.True(least < 0.1);
			Assert.True(most > 0.9);
		}

		/// <summary>
		/// Checks that a new viking's spouse arriving with it takes a profession on the other side of a marriage - a
		/// candidate for a married profession, a married profession but the Jarl for a candidate - and only when the
		/// city is short of one
		/// </summary>
		[Fact]
		public void PicksANewcomersSpouse()
		{
			System.Predicate<CityProfessions.Role> forBaker = CityMarriage.SpouseSide(CityKind.Plains, (Profession.Baker, true));
			Assert.True(forBaker((Profession.Adventurer, false)));
			Assert.False(forBaker((Profession.Forager, false)));
			Assert.True(forBaker((Profession.Forager, true)));
			Assert.False(forBaker((Profession.Watch, false)));
			Assert.True(forBaker((Profession.Farmer, true)));
			System.Predicate<CityProfessions.Role> forJarl = CityMarriage.SpouseSide(CityKind.Plains, (Profession.Jarl, true));
			Assert.False(forJarl((Profession.Farmer, true)));
			Assert.True(forJarl((Profession.Forager, true)));
			System.Predicate<CityProfessions.Role> forHunter = CityMarriage.SpouseSide(CityKind.Plains, (Profession.Hunter, false));
			Assert.True(forHunter((Profession.Smith, true)));
			Assert.False(forHunter((Profession.Jarl, true)));
			Assert.False(forHunter((Profession.Farmer, true)));
			Assert.Null(CityMarriage.SpouseSide(CityKind.Plains, (Profession.Watch, false)));
			List<CityProfessions.Role> city = FullCity();
			city.Remove((Profession.Farmer, true));
			city.Remove((Profession.Hunter, false));
			Assert.False(CityProfessions.MostNeeded(CityKind.Plains, city, forHunter, out CityProfessions.Slot needed));
			city.Remove((Profession.Smith, true));
			Assert.True(CityProfessions.MostNeeded(CityKind.Plains, city, forHunter, out needed));
			Assert.Equal(Profession.Smith, needed.Profession);
			Assert.True(CityProfessions.MostNeeded(CityKind.Plains, city, CityMarriage.SpouseSide(CityKind.Plains, (Profession.Smith, true)), out needed));
			Assert.Equal(Profession.Hunter, needed.Profession);
		}

		/// <summary>
		/// Lists the profession and kind of every viking of a full city, its Jarl a PC viking
		/// </summary>
		/// <returns>The professions and kinds</returns>
		private static List<CityProfessions.Role> FullCity()
		{
			List<CityProfessions.Role> city = new List<CityProfessions.Role> { (Profession.Jarl, false) };
			foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
			{
				for (int i = 0; i < slot.Count; i++)
				{
					city.Add((slot.Profession, slot.NPC));
				}
			}
			return(city);
		}

		/// <summary>
		/// Checks that a replacement is due within the hour after the one given, on the day given
		/// </summary>
		/// <param name="day">The game day it's due on</param>
		/// <param name="hour">The hour its window starts at</param>
		/// <param name="due">When it's due, in game seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		private static void AssertWithin(double day, double hour, double due, double dayLength)
		{
			Assert.InRange(due, (day + CityRespawns.AtHour(hour)) * dayLength, (day + CityRespawns.AtHour(hour + 1.0)) * dayLength);
		}

		/// <summary>
		/// Checks that vikings replacing those who died take the most needed professions first, PC and NPC alike - the
		/// Hunters, the Farmers, the Watch, the Merchant and then the rest, the furthest short of them first - and that
		/// the Jarl comes only when there's none
		/// </summary>
		[Fact]
		public void ReplacesMostNeededFirst()
		{
			List<CityProfessions.Role> dead = new List<CityProfessions.Role> { (Profession.Hunter, false), (Profession.Farmer, true), (Profession.Watch, false), (Profession.Merchant, true), (Profession.Woodcutter, false), (Profession.Baker, true), (Profession.Tavernkeeper, true), (Profession.Adventurer, false) };
			List<CityProfessions.Role> city = FullCity();
			foreach (CityProfessions.Role one in dead)
			{
				Assert.True(city.Remove(one));
			}
			foreach (CityProfessions.Role one in dead)
			{
				Assert.Equal(one, CityFolk.Next(CityKind.Plains, city, false, true, null));
				city.Add(one);
			}
			city.Remove((Profession.Jarl, false));
			Assert.Equal<CityProfessions.Role>((Profession.Jarl, true), CityFolk.Next(CityKind.Plains, city, true, true, null));
		}

		/// <summary>
		/// Checks that a new viking takes the place of the one who died, never that of the Jarl or a Hunter out on a quest
		/// </summary>
		[Fact]
		public void ThoseOnAQuestKeepTheirPlaces()
		{
			List<CityProfessions.Role> home = FullCity();
			QuestRecord quest = new QuestRecord { Phase = QuestPhase.Away, Members = new List<string> { "a", "b" } };
			quest.Professions.Add((Profession.Jarl, false));
			quest.Professions.Add((Profession.Hunter, false));
			home.Remove((Profession.Jarl, false));
			home.Remove((Profession.Hunter, false));
			home.Remove((Profession.Weaver, true));
			home.AddRange(QuestRecord.ProfessionsAway(new List<QuestRecord> { quest }, new HashSet<string>()));
			Assert.Equal<CityProfessions.Role>((Profession.Weaver, true), CityFolk.Next(CityKind.Plains, home, false, true, null));
		}

		/// <summary>
		/// Checks that however many of a city's vikings die, their replacements bring every profession back to its count,
		/// PC and NPC
		/// </summary>
		/// <param name="seed">The seed for who dies</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void ReplacementsKeepEveryProfessionsCount(int seed)
		{
			System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
			List<CityProfessions.Role> city = FullCity();
			for (int i = 0; i < 40; i++)
			{
				city.RemoveAt(1 + pick(city.Count - 1));
			}
			while (city.Count < CityKind.Plains.Population)
			{
				city.Add(CityFolk.Next(CityKind.Plains, city, false, true, null));
			}
			foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
			{
				Assert.Equal(slot.Count, city.FindAll((CityProfessions.Role one) => one.Equals(slot.Role)).Count);
			}
		}

		/// <summary>
		/// Checks that a city's first vikings are its Jarl and then each profession's count, PC and NPC
		/// </summary>
		[Fact]
		public void FirstVikingsFillEveryProfession()
		{
			List<CityProfessions.Role> city = new List<CityProfessions.Role>();
			while (city.Count < CityKind.Plains.Population)
			{
				city.Add(CityFolk.Next(CityKind.Plains, city, true, false, null));
			}
			Assert.Equal<CityProfessions.Role>((Profession.Jarl, true), city[0]);
			foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
			{
				Assert.Equal(slot.Count, city.FindAll((CityProfessions.Role one) => one.Equals(slot.Role)).Count);
			}
		}

		/// <summary>
		/// Checks that at every hour of several days the 12 on watch hold the 12 roles - each tower's lookout, 2 at each
		/// gate, and the patrols the gates leave, one of each with 3 gates and none with 4 - no role twice
		/// </summary>
		/// <param name="gates">How many gates the city has</param>
		/// <param name="walls">How many patrol the walls</param>
		/// <param name="streets">How many patrol the streets</param>
		[Theory]
		[InlineData(2, 2, 2)]
		[InlineData(3, 1, 1)]
		[InlineData(4, 0, 0)]
		public void FillsWatchRoles(int gates, int walls, int streets)
		{
			for (int day = 0; day < 5; day++)
			{
				for (float hour = 0f; hour < 24f; hour += 1f)
				{
					List<string> roles = new List<string>();
					for (int shift = 0; shift < CityProfessions.Shifts; shift++)
					{
						if (CitySchedule.OnTime(Profession.Watch, (Shift)shift, hour) != Activity.Work)
						{
							continue;
						}
						for (int index = 0; index < CityKind.Plains.PerShift; index++)
						{
							CityWatch.Role role = CityWatch.RoleFor((Shift)shift, index, day, gates);
							roles.Add(role.Kind + " " + role.Index);
						}
					}
					Assert.Equal(12, roles.Count);
					Assert.Equal(12, new HashSet<string>(roles).Count);
					Assert.Equal(4, roles.FindAll((string role) => role.StartsWith("Tower")).Count);
					for (int index = 0; index < gates * 2; index++)
					{
						Assert.Contains("Gate " + index, roles);
					}
					Assert.Equal(gates * 2, roles.FindAll((string role) => role.StartsWith("Gate")).Count);
					Assert.Equal(walls, roles.FindAll((string role) => role.StartsWith("Walls")).Count);
					Assert.Equal(streets, roles.FindAll((string role) => role.StartsWith("Streets")).Count);
				}
			}
		}

		/// <summary>
		/// Checks that each half of the watch keeps the same place at every gate - the Morning and Afternoon shifts the
		/// one by it and the Day and Night shifts the one up on it - however many gates the city has
		/// </summary>
		/// <param name="gates">How many gates the city has</param>
		[Theory]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void EachHalfKeepsOnePlaceAtTheGates(int gates)
		{
			foreach (bool second in new[] { false, true })
			{
				CityWatch.Role[] half = CityWatch.HalfFor(second, gates);
				Assert.Equal(6, half.Length);
				List<CityWatch.Role> guards = new List<CityWatch.Role>(half).FindAll((CityWatch.Role role) => role.Kind == CityWatch.Kind.Gate);
				Assert.Equal(gates, guards.Count);
				Assert.All(guards, (CityWatch.Role role) => Assert.Equal((second ? 1 : 0), role.Index % 2));
			}
		}

		/// <summary>
		/// Checks that as each shift goes off watch, the shift relieving it comes on, and has one viking for each role
		/// it held - worked out just after the handover, while the one going off still waits at its post
		/// </summary>
		/// <param name="gates">How many gates the city has</param>
		[Theory]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void EachRoleHasARelief(int gates)
		{
			for (int day = 1; day < 4; day++)
			{
				foreach (float handover in new[] { 0f, 6f, 12f, 18f })
				{
					float after = handover + 0.25f;
					int today = ((handover == 0f) ? day + 1 : day);
					for (int shift = 0; shift < CityProfessions.Shifts; shift++)
					{
						bool goingOff = (CitySchedule.OnTime(Profession.Watch, (Shift)shift, (handover + 23.75f) % 24f) == Activity.Work && CitySchedule.OnTime(Profession.Watch, (Shift)shift, after) != Activity.Work);
						if (!goingOff)
						{
							continue;
						}
						Shift relief = CityWatch.Relief((Shift)shift);
						Assert.Equal(Activity.Work, CitySchedule.OnTime(Profession.Watch, relief, after));
						Assert.Equal((Shift)shift, CityWatch.Relief(relief));
						HashSet<string> taking = new HashSet<string>();
						for (int index = 0; index < CityKind.Plains.PerShift; index++)
						{
							CityWatch.Role role = CityWatch.RoleFor(relief, index, CityWatch.ShiftDay(relief, today, after / 24f), gates);
							taking.Add(role.Kind + " " + role.Index);
						}
						for (int index = 0; index < CityKind.Plains.PerShift; index++)
						{
							CityWatch.Role role = CityWatch.RoleFor((Shift)shift, index, CityWatch.ShiftDay((Shift)shift, today, after / 24f), gates);
							Assert.Contains(role.Kind + " " + role.Index, taking);
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that the Night and Afternoon shifts keep the day they started on until noon, and the others take today's
		/// </summary>
		[Fact]
		public void ShiftsKeepTheDayTheyStarted()
		{
			Assert.Equal(4, CityWatch.ShiftDay(Shift.Night, 5, 0.1f));
			Assert.Equal(4, CityWatch.ShiftDay(Shift.Afternoon, 5, 0.01f));
			Assert.Equal(5, CityWatch.ShiftDay(Shift.Afternoon, 5, 0.6f));
			Assert.Equal(5, CityWatch.ShiftDay(Shift.Morning, 5, 0.01f));
			Assert.Equal(5, CityWatch.ShiftDay(Shift.Day, 5, 0.8f));
		}

		/// <summary>
		/// Checks that a city's viking eats a food again once 60% of it has worn off, or sooner when it has to last, while
		/// a village's waits until it has nearly run out
		/// </summary>
		[Fact]
		public void TopsUpFoodSooner()
		{
			Assert.Equal(VikingFood.CityTopUpShare, VikingFood.TopUpAt(true, 0f, 1200f), 3);
			Assert.Equal(VikingFood.TopUpShare, VikingFood.TopUpAt(false, 0f, 1200f), 3);
			Assert.Equal(VikingFood.EatAgainShare, VikingFood.TopUpAt(true, 1200f, 1200f), 3);
		}

		/// <summary>
		/// Checks that the gates all stand open by day, in a raid only those the Vikings outside come in through and those
		/// held open, and at night only those held open, whoever is outside
		/// </summary>
		[Fact]
		public void OpensGates()
		{
			Assert.Equal(7, CityGates.ShouldBeOpen(3, true, false, 0));
			Assert.Equal(0, CityGates.ShouldBeOpen(3, true, true, 0));
			Assert.Equal(1, CityGates.ShouldBeOpen(3, true, true, 0, 1));
			Assert.Equal(5, CityGates.ShouldBeOpen(3, false, true, 0, 5));
			Assert.Equal(2, CityGates.ShouldBeOpen(3, false, true, 2));
			Assert.Equal(3, CityGates.ShouldBeOpen(3, true, true, 2, 1));
			Assert.Equal(0, CityGates.ShouldBeOpen(3, false, false, 0));
			Assert.Equal(0, CityGates.ShouldBeOpen(3, false, false, 0, 1));
			Assert.Equal(2, CityGates.ShouldBeOpen(3, false, false, 2));
			Assert.True(CityGates.WantsOpen(2, 1));
			Assert.False(CityGates.WantsOpen(2, 0));
			Assert.False(CityGates.WantsOpen(2, 2));
		}

		/// <summary>
		/// Checks that the gates move together by day, through a raid while all or none should be open, and as they close for
		/// the night, and each on its own once they've all shut or only some are to open for someone
		/// </summary>
		[Fact]
		public void MovesGatesTogether()
		{
			Assert.True(CityGates.MovesTogether(3, true, false, false, true, 7));
			Assert.True(CityGates.MovesTogether(3, false, true, false, true, 0));
			Assert.True(CityGates.MovesTogether(3, true, true, false, false, 7));
			Assert.False(CityGates.MovesTogether(3, true, true, true, false, 1));
			Assert.False(CityGates.MovesTogether(3, false, true, true, true, 6));
			Assert.True(CityGates.MovesTogether(3, false, false, true, false, 0));
			Assert.False(CityGates.MovesTogether(3, false, false, true, true, 0));
			Assert.False(CityGates.MovesTogether(3, false, false, true, false, 1));
			Assert.False(CityGates.MovesTogether(3, false, false, false, false, 0));
		}

		/// <summary>
		/// Checks that the vikings leave every drawbridge and a city's gate pieces alone, but not other doors or a Darkwood
		/// Gate that isn't one of the gates'
		/// </summary>
		[Fact]
		public void KeepsVikingsFromGates()
		{
			Assert.True(CityGates.KeptFromVikings("piece_drawbridge".GetStableHashCode(), false));
			Assert.True(CityGates.KeptFromVikings("piece_drawbridge".GetStableHashCode(), true));
			Assert.True(CityGates.KeptFromVikings("darkwood_gate".GetStableHashCode(), true));
			Assert.False(CityGates.KeptFromVikings("darkwood_gate".GetStableHashCode(), false));
			Assert.False(CityGates.KeptFromVikings("wood_door".GetStableHashCode(), false));
		}

		/// <summary>
		/// Checks that the watch's posts are inside the walls and its rounds go around the ring road and the plaza
		/// </summary>
		[Fact]
		public void PlacesWatchPosts()
		{
			CityPlan plan = CityPlanTests.Make(42);
			foreach (CityWatch.Kind kind in new[] { CityWatch.Kind.Tower, CityWatch.Kind.Gate, CityWatch.Kind.Walls, CityWatch.Kind.Streets })
			{
				for (int index = 0; index < 4; index++)
				{
					List<UnityEngine.Vector2> points = CityWatch.PointsFor(plan, new CityWatch.Role(kind, index));
					Assert.NotEmpty(points);
					Assert.All(points, (UnityEngine.Vector2 point) => Assert.True(plan.Walls.Line.Contains(point)));
				}
			}
		}

		/// <summary>
		/// Checks that how late a viking gets up stays within its profession's most, is the same all day, and changes from
		/// day to day
		/// </summary>
		[Fact]
		public void PicksLateness()
		{
			HashSet<float> seen = new HashSet<float>();
			for (int day = 0; day < 20; day++)
			{
				float late = CitySchedule.Late(12345, day, CitySchedule.LateMost);
				Assert.InRange(late, 0f, CitySchedule.LateMost);
				Assert.Equal(late, CitySchedule.Late(12345, day, CitySchedule.LateMost));
				seen.Add(late);
			}
			Assert.True(seen.Count > 10);
			Assert.Equal(0f, CitySchedule.LateMostOf(Profession.Baker));
			Assert.Equal(CitySchedule.WatchLateMost, CitySchedule.LateMostOf(Profession.Watch));
		}

		/// <summary>
		/// Checks that a viking gets up within a stretch of the day when a part of its day after sleep starts in it -
		/// across midnight too, and always for a whole day - and not when the stretch ends before it or starts on it
		/// </summary>
		[Fact]
		public void WakesWithinStretch()
		{
			Assert.True(CitySchedule.WakesWithin(Profession.Hunter, Shift.Morning, 14f, 17f));
			Assert.False(CitySchedule.WakesWithin(Profession.Hunter, Shift.Morning, 14f, 15f));
			Assert.False(CitySchedule.WakesWithin(Profession.Hunter, Shift.Morning, 6f, 10f));
			Assert.True(CitySchedule.WakesWithin(Profession.Hunter, Shift.Morning, 6f, 24f));
			Assert.False(CitySchedule.WakesWithin(Profession.Hunter, Shift.Morning, 6f, 0f));
			Assert.True(CitySchedule.WakesWithin(Profession.Tavernkeeper, Shift.Morning, 1f, 9.5f));
			Assert.True(CitySchedule.WakesWithin(Profession.Watch, Shift.Morning, 20f, 4f));
			Assert.False(CitySchedule.WakesWithin(Profession.Watch, Shift.Morning, 20f, 3f));
			// The Afternoon shift sleeps until its free time starts at 8:00, with no getting up of its own
			Assert.True(CitySchedule.WakesWithin(Profession.Watch, Shift.Afternoon, 7f, 2f));
		}

		/// <summary>
		/// Checks that a city's guest is free all day, in a tavern from 20:00 and in bed from 22:00 to 6:00
		/// </summary>
		[Fact]
		public void GuestsKeepTheCitysEvening()
		{
			Assert.Equal(CitySchedule.Activity.Sleep, CitySchedule.GuestAt(3f));
			Assert.Equal(CitySchedule.Activity.WakeUp, CitySchedule.GuestAt(6.5f));
			Assert.Equal(CitySchedule.Activity.Free, CitySchedule.GuestAt(12f));
			Assert.Equal(CitySchedule.Activity.Tavern, CitySchedule.GuestAt(21f));
			Assert.Equal(CitySchedule.Activity.Sleep, CitySchedule.GuestAt(23f));
		}

		/// <summary>
		/// Checks that a group of guests goes to bed at 22:00, before a guest alone, so the group claims its beds first
		/// </summary>
		[Fact]
		public void GroupsGoToBedFirst()
		{
			Assert.Equal(CitySchedule.Activity.Sleep, CitySchedule.GuestAt(22.1f));
			Assert.Equal(CitySchedule.Activity.Tavern, CitySchedule.GuestAt(22.1f, true));
			Assert.Equal(CitySchedule.Activity.Sleep, CitySchedule.GuestAt(22f + CitySchedule.AloneBedLater, true));
			Assert.Equal(CitySchedule.Activity.Sleep, CitySchedule.GuestAt(3f, true));
		}

		/// <summary>
		/// Checks that a city gathers in its taverns from 17:00 to 22:00, but not while a celebration has everyone in the
		/// plaza - from 21:00 on the Harvest Festival, and until 18:20 at a wedding
		/// </summary>
		/// <param name="stage">Where the city's celebrations stand</param>
		/// <param name="hour">The hour</param>
		/// <param name="expected">Whether it gathers in its taverns</param>
		[Theory]
		[InlineData((int)CityCelebration.Stage.None, 16.9f, false)]
		[InlineData((int)CityCelebration.Stage.None, 17f, true)]
		[InlineData((int)CityCelebration.Stage.None, 21.9f, true)]
		[InlineData((int)CityCelebration.Stage.None, 22f, false)]
		[InlineData((int)CityCelebration.Stage.None, 3f, false)]
		[InlineData((int)CityCelebration.Stage.PrepareHarvest, 21.5f, true)]
		[InlineData((int)CityCelebration.Stage.Harvest, 20.9f, true)]
		[InlineData((int)CityCelebration.Stage.Harvest, 21f, false)]
		[InlineData((int)CityCelebration.Stage.Wedding, 17.5f, false)]
		[InlineData((int)CityCelebration.Stage.Wedding, 18.5f, true)]
		public void GathersInTavernsThroughTheEvening(int stage, float hour, bool expected)
		{
			Assert.Equal(expected, CitySchedule.GathersInTaverns((CityCelebration.Stage)stage, hour));
		}

		/// <summary>
		/// Checks that the Tavernkeepers start work an hour ahead of the gathering
		/// </summary>
		[Fact]
		public void TavernkeepersStartAheadOfTheGathering()
		{
			Assert.Equal(Activity.Free, CitySchedule.OnTime(Profession.Tavernkeeper, Shift.Morning, 15.9f));
			Assert.Equal(Activity.Work, CitySchedule.OnTime(Profession.Tavernkeeper, Shift.Morning, 16f));
			Assert.False(CitySchedule.GathersInTaverns(CityCelebration.Stage.None, CitySchedule.TavernOpens + 0.9f));
			Assert.True(CitySchedule.GathersInTaverns(CityCelebration.Stage.None, CitySchedule.TavernOpens + 1f));
		}

		/// <summary>
		/// Checks that a Tavernkeeper waits for the evening's crowd from the start of its work until an hour into the
		/// gathering, and again for an hour once a wedding is over
		/// </summary>
		/// <param name="stage">Where the city's celebrations stand</param>
		/// <param name="hour">The hour</param>
		/// <param name="expected">Whether it waits</param>
		[Theory]
		[InlineData((int)CityCelebration.Stage.None, 1f, false)]
		[InlineData((int)CityCelebration.Stage.None, 15.9f, false)]
		[InlineData((int)CityCelebration.Stage.None, 16f, true)]
		[InlineData((int)CityCelebration.Stage.None, 17.9f, true)]
		[InlineData((int)CityCelebration.Stage.None, 18.1f, false)]
		[InlineData((int)CityCelebration.Stage.None, 22.5f, false)]
		[InlineData((int)CityCelebration.Stage.None, 23.5f, false)]
		[InlineData((int)CityCelebration.Stage.Harvest, 16.5f, true)]
		[InlineData((int)CityCelebration.Stage.Harvest, 22.5f, false)]
		[InlineData((int)CityCelebration.Stage.Wedding, 16.5f, true)]
		[InlineData((int)CityCelebration.Stage.Wedding, 17.5f, false)]
		[InlineData((int)CityCelebration.Stage.Wedding, 18.5f, true)]
		[InlineData((int)CityCelebration.Stage.Wedding, 19.5f, false)]
		public void TavernkeepersWaitForTheCrowd(int stage, float hour, bool expected)
		{
			Assert.Equal(expected, CitySchedule.TavernkeeperWaits((CityCelebration.Stage)stage, hour));
		}

		/// <summary>
		/// Checks that bedtime ends any city viking's training and a watch ends the Watch's, while free time, the evening
		/// at the tavern and other professions' work time don't, nor does a viking not on a city's schedule stop
		/// </summary>
		/// <param name="activity">What its schedule has it doing, or below 0 for none</param>
		/// <param name="watch">Whether it's one of the Watch</param>
		/// <param name="expected">Whether its training ends</param>
		[Theory]
		[InlineData((int)Activity.Work, true, true)]
		[InlineData((int)Activity.Sleep, true, true)]
		[InlineData((int)Activity.Free, true, false)]
		[InlineData((int)Activity.Work, false, false)]
		[InlineData((int)Activity.Sleep, false, true)]
		[InlineData((int)Activity.Tavern, false, false)]
		[InlineData(-1, true, false)]
		[InlineData(-1, false, false)]
		public void BedAndTheWatchEndTraining(int activity, bool watch, bool expected)
		{
			Assert.Equal(expected, CitySchedule.EndsTraining(((activity >= 0) ? (Activity)activity : (Activity?)null), watch));
		}

		/// <summary>
		/// Checks that a viking would rather gather in the tavern it has a reason to be in, then the one with the fewest
		/// gathered, then the nearest
		/// </summary>
		/// <param name="first">The one it has a reason to be in, or -1</param>
		/// <param name="gatheredA">How many are gathered in the first tavern</param>
		/// <param name="gatheredB">How many in the second</param>
		/// <param name="expected">The one it would rather gather in</param>
		[Theory]
		[InlineData(-1, 5, 3, 1)]
		[InlineData(-1, 3, 5, 0)]
		[InlineData(-1, 4, 4, 1)]
		[InlineData(0, 9, 0, 0)]
		[InlineData(1, 0, 9, 1)]
		public void OrdersTheTaverns(int first, int gatheredA, int gatheredB, int expected)
		{
			List<int> order = VillageLife.TavernOrder(first, new[] { gatheredA, gatheredB }, new[] { 40f, 20f });
			Assert.Equal(new List<int> { expected, 1 - expected }, order);
		}
	}
}
