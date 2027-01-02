using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a new city's chests start with (see CityStock)
	/// </summary>
	public class CityStockTests
	{
		/// <summary>
		/// How long a day lasts, in seconds
		/// </summary>
		private const float DayLength = 1800f;

		/// <summary>
		/// How many of each food and mead delivered in a city make a stack, and how long each lasts as food, in seconds,
		/// or 0 for a mead, as the game has them
		/// </summary>
		private static readonly Dictionary<string, int> StackSizes = new Dictionary<string, int>
		{
			{ "Bread", 20 },
			{ CityFood.Cloudberry, 50 },
			{ "CookedLoxMeat", 20 },
			{ CityFood.CookedDeerMeat, 20 },
			{ "MeadHealthMedium", 10 },
			{ "MeadStaminaMedium", 10 },
			{ "OnionSoup", 10 }
		};
		private static readonly Dictionary<string, float> BurnTimes = new Dictionary<string, float>
		{
			{ "Bread", 1500f },
			{ CityFood.Cloudberry, 900f },
			{ "CookedLoxMeat", 1200f },
			{ CityFood.CookedDeerMeat, 1200f },
			{ CityFood.PlainsFeast, 3000f },
			{ "MeadHealthMedium", 0f },
			{ "MeadStaminaMedium", 0f },
			{ "OnionSoup", 1200f }
		};

		/// <summary>
		/// The houses whose misc chests start with their vikings' food and mead - the Jarl's and the six shopkeepers'
		/// </summary>
		private static readonly string[] Houses = { "Jarl", "Bakery", "Cookhouse", "Brewery", CityHomes.SmithName, "Shop", CityHomes.WeaverName };

		/// <summary>
		/// Works out how many of a food or mead an entry puts in a chest
		/// </summary>
		/// <param name="entry">The entry, of a food or mead delivered in a city</param>
		/// <returns>How many</returns>
		private static int Meals(CityStock.Entry entry)
		{
			return(CityStock.CountOf(entry, StackSizes[entry.Item], DayLength, BurnTimes[entry.Item]));
		}

		/// <summary>
		/// Checks that a new city starts with enough food for its vikings - at least the days of meals that count as
		/// enough, and not so many that a day's eating leaves it short of them
		/// </summary>
		[Fact]
		public void StartsWithEnoughFood()
		{
			int meals = 0;
			foreach (KeyValuePair<string, CityStock.Entry[][]> building in CityStock.Buildings)
			{
				int copies = ((building.Key == CityDesigns.TavernName) ? CityDesigns.Taverns : 1);
				foreach (CityStock.Entry[] chest in building.Value)
				{
					foreach (CityStock.Entry entry in chest)
					{
						meals += (CityFood.CityMeal(entry.Item, CityFood.StartingDiet) ? copies * Meals(entry) : 0);
						meals += ((entry.Item == CityFeasts.Item) ? CityFeasts.ServingsIn(0, entry.Count) : 0);
					}
				}
			}
			// Every slot's viking, and the Jarl, an NPC viking
			int pcs = 0;
			int npcs = 1;
			foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
			{
				pcs += (slot.NPC ? 0 : slot.Count);
				npcs += (slot.NPC ? slot.Count : 0);
			}
			Assert.Equal(CityKind.Plains.Population, pcs + npcs);
			float pcMeals = CityFood.MealsPerDay(DayLength, System.Array.ConvertAll(CityFood.PCDiet(CityFood.StartingDiet), (string food) => BurnTimes[food]));
			float npcMeals = CityFood.MealsPerDay(DayLength, System.Array.ConvertAll(CityFood.NPCMeals(CityFood.StartingDiet),(string food) => BurnTimes[food]));
			float days = CityFood.Days(meals, pcs * pcMeals + npcs * npcMeals);
			Assert.Equal(CityFood.Level.Enough, CityFood.LevelFor(days, CityFood.Level.VeryLow));
			Assert.True(days >= CityFood.LowDays + 0.5f, "a new city starts with " + days.ToString("F1") + " days of meals");
		}

		/// <summary>
		/// Checks that a new city starts with the food a Harvest Festival takes, 2 days of each food its vikings eat, by
		/// a PC or an NPC Jarl - and that short of any one of them it doesn't have it
		/// </summary>
		/// <param name="npcJarl">Whether the Jarl is an NPC viking</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void StartsWithAFestivalsFood(bool npcJarl)
		{
			const float CloudberryBurn = 900f;
			const int CloudberryStack = 50;
			CityLedger ledger = new CityLedger();
			foreach (KeyValuePair<string, CityStock.Entry[][]> building in CityStock.Buildings)
			{
				int copies = ((building.Key == CityDesigns.TavernName) ? CityDesigns.Taverns : 1);
				foreach (CityStock.Entry[] chest in building.Value)
				{
					foreach (CityStock.Entry entry in chest)
					{
						if (CityFood.DietFood(entry.Item))
						{
							int count = ((entry.Item == CityFood.Cloudberry) ? CityStock.CountOf(entry, CloudberryStack, DayLength, CloudberryBurn) : Meals(entry));
							CityLedger.Add(ledger.Stored, entry.Item, copies * count);
						}
						else if (entry.Item == CityFeasts.Item)
						{
							CityLedger.Add(ledger.Stored, CityFood.PlainsFeast, CityFeasts.ServingsIn(0, entry.Count));
						}
					}
				}
			}
			CityFood.CountDiets(CityKind.Plains, npcJarl, out int pcs, out int npcs);
			System.Func<string, float> burnTime = (string food) => ((food == CityFood.Cloudberry) ? CloudberryBurn : BurnTimes[food]);
			Assert.True(CityFestival.HasFood(ledger, pcs, npcs, DayLength, burnTime));
			foreach (string food in new List<string>(ledger.Stored.Keys))
			{
				// The stockpile of deer meat isn't eaten on the feast diet a city starts on
				if (food == CityFood.CookedDeerMeat)
				{
					continue;
				}
				int held = ledger.Stored[food];
				ledger.Stored[food] = CityFood.Eaten(food, CityFestival.FoodDays, pcs, npcs, DayLength, burnTime(food), ledger.Diet) - 1;
				Assert.False(CityFestival.HasFood(ledger, pcs, npcs, DayLength, burnTime), "a festival is held short of " + food);
				ledger.Stored[food] = held;
			}
		}

		/// <summary>
		/// Checks that no chest starts with more of a delivered food or mead than it keeps, so each of them has room
		/// </summary>
		[Fact]
		public void StocksFitChestLimits()
		{
			foreach (KeyValuePair<string, CityStock.Entry[][]> building in CityStock.Buildings)
			{
				for (int i = 0; i < building.Value.Length; i++)
				{
					CityChests.Kept[] keeps = CityChests.RoleFrom(CityChests.RoleName(building.Key, i));
					foreach (CityStock.Entry entry in building.Value[i])
					{
						if (!entry.Household)
						{
							continue;
						}
						Assert.NotNull(keeps);
						CityChests.Kept kept = CityChests.KeptBy(keeps, new CityChests.Facts { Prefab = entry.Item, MaxStack = StackSizes[entry.Item] });
						Assert.NotNull(kept);
						int limit = CityChests.Limit(keeps, kept, 24, StackSizes[entry.Item]);
						Assert.True(Meals(entry) <= limit, building.Key + " chest " + (i + 1) + " starts with " + Meals(entry) + " " + entry.Item + ", past the " + limit + " it keeps");
					}
				}
			}
		}

		/// <summary>
		/// Counts how many of an item a building's chests start with between them
		/// </summary>
		/// <param name="building">The building's design name</param>
		/// <param name="item">The item's prefab</param>
		/// <param name="stackSize">How many of it make a stack</param>
		/// <param name="burnTime">How long it lasts as food, in seconds, or 0 for a mead</param>
		/// <returns>How many</returns>
		private static int Stocked(string building, string item, int stackSize, float burnTime)
		{
			int count = 0;
			foreach (CityStock.Entry[] chest in CityStock.Buildings[building])
			{
				foreach (CityStock.Entry entry in chest)
				{
					count += ((entry.Item == item) ? CityStock.CountOf(entry, stackSize, DayLength, burnTime) : 0);
				}
			}
			return(count);
		}

		/// <summary>
		/// Checks that the barracks and each tavern start with 3 days of food and mead for those who live there, as much
		/// as is delivered to them, and the Cookhouse and Bakery with 3 days of their food for everyone else - far short
		/// of their chests' room, so there's cooking to do
		/// </summary>
		[Fact]
		public void StocksThreeDaysByBuilding()
		{
			foreach (string food in new[] { "OnionSoup", "CookedLoxMeat", CityFood.CookedDeerMeat })
			{
				Assert.Equal(CityDeliveries.Target(food, CityStock.BarracksPCs, 0, DayLength, BurnTimes[food], CityFood.StartingDiet), Stocked(CityDesigns.BarracksName, food, StackSizes[food], BurnTimes[food]));
			}
			foreach (string mead in new[] { "MeadStaminaMedium", "MeadHealthMedium" })
			{
				Assert.Equal(CityDeliveries.Target(mead, CityStock.BarracksPCs, 0, DayLength, 0f, CityFood.StartingDiet), Stocked(CityDesigns.BarracksName, mead, 10, 0f));
				Assert.Equal(CityDeliveries.Target(mead, 0, CityStock.TavernNPCs, DayLength, 0f, CityFood.StartingDiet), Stocked(CityDesigns.TavernName, mead, 10, 0f));
			}
			Assert.Equal(0, Stocked(CityDesigns.BarracksName, "Bread", StackSizes["Bread"], BurnTimes["Bread"]));
			foreach (string food in new[] { "OnionSoup", "Bread" })
			{
				Assert.Equal(CityDeliveries.Target(food, 0, CityStock.TavernNPCs, DayLength, BurnTimes[food], CityFood.StartingDiet), Stocked(CityDesigns.TavernName, food, StackSizes[food], BurnTimes[food]));
			}
			// 38 PC vikings in the barracks and 5 NPC vikings to a tavern
			Assert.Equal(38, CityStock.BarracksPCs);
			Assert.Equal(5, CityStock.TavernNPCs);
			// 3 days of onion soup for the 7 PC and 17 NPC vikings outside the barracks, of the Cookhouse chest's 320
			Assert.Equal(180, CityStock.CountOf(CityStock.Buildings["Cookhouse"][1][0], StackSizes["OnionSoup"], DayLength, BurnTimes["OnionSoup"]));
			// The pantry starts with the whole stockpile of cooked deer meat, within its share, and the chest of feasts with
			// 3 days of them for the whole city
			CityFood.CountDiets(CityKind.Plains, false, out int dietPCs, out int _);
			Assert.Equal(CityFood.DeerMeatKept(CityFood.Diet.Feast, CityFood.Level.Enough, dietPCs), CityStock.StartingDeerMeat);
			Assert.Equal(CityStock.StartingDeerMeat, Stocked("Cookhouse", CityFood.CookedDeerMeat, 20, 1200f) - CityDeliveries.Target(CityFood.CookedDeerMeat, CityStock.HousePCs, CityStock.HouseNPCs, DayLength, 1200f, CityFood.StartingDiet));
			Assert.True(CityStock.StartingDeerMeat <= CityChests.PantryCookedDeerSlots * 20);
			Assert.Equal(new[] { CityFeasts.Item }, System.Array.ConvertAll(CityStock.Buildings["Bakery"][2], (CityStock.Entry entry) => entry.Item));
			Assert.True(CityFeasts.ServingsIn(0, CityFeasts.StartingFeasts) >= CityFood.Eaten(CityFood.PlainsFeast, 3f, dietPCs, 0, DayLength, 3000f, CityFood.Diet.Feast));
			Assert.True(CityFeasts.StartingFeasts <= CityFeasts.Kept);
		}

		/// <summary>
		/// Checks that each house's misc chest starts with 3 days of everything the Chef, Baker and Brewer deliver for its
		/// 2 vikings, as much as they deliver to it, and that it all fits in the chest beside what else it starts with
		/// </summary>
		[Fact]
		public void HousesStartAsDeliveriesLeaveThem()
		{
			List<string> delivered = new List<string>();
			foreach (CityProfessions.Profession profession in new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker, CityProfessions.Profession.Brewer })
			{
				delivered.AddRange(CityDeliveries.Delivers(profession));
			}
			foreach (string house in Houses)
			{
				List<KeyValuePair<VillageBlueprints.Part, CityStock.Chest>> misc = new List<KeyValuePair<VillageBlueprints.Part, CityStock.Chest>>();
				foreach (KeyValuePair<VillageBlueprints.Part, CityStock.Chest> chest in CityStock.ChestsOf(CityLayoutTests.Design(house)))
				{
					if (CityDeliveries.IsDestination(chest.Value.Role))
					{
						misc.Add(chest);
					}
				}
				KeyValuePair<VillageBlueprints.Part, CityStock.Chest> only = Assert.Single(misc);
				// A reinforced chest, with 24 slots
				Assert.Equal("piece_chest", only.Key.Prefab);
				int slots = 0;
				foreach (CityStock.Entry entry in only.Value.Entries)
				{
					// The caps, Tankards and tools beside the food don't stack
					int stack = (StackSizes.TryGetValue(entry.Item, out int size) ? size : ((entry.Item == CityFood.LoxMeat) ? 20 : 1));
					int count = CityStock.CountOf(entry, stack, DayLength, (BurnTimes.TryGetValue(entry.Item, out float burnTime) ? burnTime : 0f));
					slots += (count + stack - 1) / stack;
				}
				Assert.True(slots <= 24, house + "'s misc chest starts with " + slots + " slots of items, past its 24");
				foreach (string item in delivered)
				{
					CityStock.Entry entry = Assert.Single(only.Value.Entries, (CityStock.Entry found) => found.Item == item);
					Assert.Equal(CityDeliveries.Target(item, CityStock.HousePCs, CityStock.HouseNPCs, DayLength, BurnTimes[item], CityFood.StartingDiet), Meals(entry));
				}
			}
		}

		/// <summary>
		/// Checks that an entry's days, stacks and counts come to the right number of items
		/// </summary>
		[Fact]
		public void CountsDaysStacksAndItems()
		{
			// 3 days of onion soup for both of a house's vikings, eaten every 720 seconds of an 1800-second day
			Assert.Equal(15, CityStock.CountOf(new CityStock.Entry { Item = "OnionSoup", Household = true, PCs = CityStock.HousePCs, NPCs = CityStock.HouseNPCs }, 10, DayLength, 1200f));
			// 3 days of a mead for both, one each a day
			Assert.Equal(6, CityStock.CountOf(new CityStock.Entry { Item = "MeadHealthMedium", Household = true, PCs = CityStock.HousePCs, NPCs = CityStock.HouseNPCs }, 10, DayLength, 0f));
			Assert.Equal(40, CityStock.CountOf(new CityStock.Entry { Item = "OnionSoup", Count = 4, Stacks = true }, 10, DayLength, 1200f));
			Assert.Equal(4, CityStock.CountOf(new CityStock.Entry { Item = "Tankard", Count = 4 }, 10, DayLength, 0f));
		}

		/// <summary>
		/// Checks that only a harbor starts with grappling hooks, spare fishing rods and bait, all in its chest of tools,
		/// which keeps that many and fits all it keeps in a reinforced chest
		/// </summary>
		[Fact]
		public void OnlyAHarborStartsWithHooksAndRods()
		{
			CityStock.Chest chest = new CityStock.Chest { Role = CityChests.ToolChest };
			Assert.Empty(CityStock.EntriesFor(CityKind.Plains, chest));
			Dictionary<string, int> tools = new Dictionary<string, int>();
			foreach (CityStock.Entry entry in CityStock.EntriesFor(CityKind.Mistlands, chest))
			{
				tools[entry.Item] = entry.Count;
				Assert.Contains(CityChests.RoleFrom(CityChests.ToolChest, CityKind.Mistlands), (CityChests.Kept kept) => kept.Item == entry.Item && kept.Count >= entry.Count);
			}
			Assert.Equal(new Dictionary<string, int> { { Kriona.Vikings.VikingGear.HookPrefab, HookRules.Starting }, { HarborFishing.Rod, 2 }, { MistlandsSupplies.Bait, 200 } }, tools);
			Assert.True(CityChests.HooksKept + CityChests.RodsKept + MistlandsSupplies.FromHaldor.Kept / 100 <= 24);
			Assert.Empty(CityStock.EntriesFor(CityKind.Mistlands, new CityStock.Chest { Role = "Storage_Hall:11" }));
			Assert.Empty(CityStock.EntriesFor(CityKind.Mistlands, new CityStock.Chest()));
		}

		/// <summary>
		/// Checks that the Weaver Shop's chest of spare clothes starts 4 lox capes short of one for every Adventurer, so
		/// the Weaver has capes to craft
		/// </summary>
		[Fact]
		public void StartsShortOfLoxCapes()
		{
			Assert.Equal(3, Stocked(CityHomes.WeaverName, CityCrafts.LoxCape, 1, 0f));
			Assert.Equal(CityCrafts.Target(CityKind.Plains, CityCrafts.LoxCape) - CityStock.CapesShort, CityStock.Buildings[CityHomes.WeaverName][2][0].Count);
			Assert.True(CityStock.StartingCapes < CityCrafts.Target(CityKind.Plains, CityCrafts.LoxCape));
		}

		/// <summary>
		/// Checks that the Weaver Shop and the taverns start with a Celebratory Cap and a Tankard for each viking who lives
		/// in the barracks and taverns, spread over their chests so none starts with more than it holds, since neither
		/// stacks - 32 in the black metal chests of caps and Tankards, and 24 in the others
		/// </summary>
		[Fact]
		public void CapsAndTankardsFitTheirChests()
		{
			int caps = 0;
			int tankards = 0;
			foreach (KeyValuePair<string, CityStock.Entry[][]> building in CityStock.Buildings)
			{
				int copies = ((building.Key == CityDesigns.TavernName) ? CityDesigns.Taverns : 1);
				foreach (CityStock.Entry[] chest in building.Value)
				{
					int slots = 0;
					bool blackMetal = chest.Length == 1 && (chest[0].Item == "HelmetCelebration" || chest[0].Item == "Tankard");
					int holds = (blackMetal ? 32 : 24);
					foreach (CityStock.Entry entry in chest)
					{
						if (entry.Item != "HelmetCelebration" && entry.Item != "Tankard")
						{
							continue;
						}
						slots += entry.Count;
						if (building.Key == CityHomes.WeaverName && entry.Item == "HelmetCelebration")
						{
							caps += entry.Count;
						}
						else if (building.Key == CityDesigns.TavernName)
						{
							tankards += copies * entry.Count;
						}
					}
					Assert.True(slots <= holds, building.Key + " has a chest starting with " + slots + " caps and tankards, past its " + holds + " slots");
				}
			}
			// The Weaver's misc chest holds 2 caps of its house's own
			Assert.Equal(CityStock.SharedSleepers + 2, caps);
			Assert.Equal(CityDesigns.Taverns * CityStock.TavernTankards, tankards);
			Assert.True(tankards >= CityStock.SharedSleepers);
			Assert.Equal(47, CityStock.SharedSleepers);
		}

		/// <summary>
		/// Checks that items spread over chests go as evenly as they can, the first chests taking the rest, and none lost
		/// </summary>
		[Theory]
		[InlineData(50, 3, 17, 17, 16)]
		[InlineData(25, 2, 13, 12, 0)]
		[InlineData(6, 3, 2, 2, 2)]
		[InlineData(1, 3, 1, 0, 0)]
		public void SharesItemsOverChests(int total, int chests, int first, int second, int third)
		{
			Assert.Equal(first, CityStock.Share(total, chests, 0));
			Assert.Equal(second, CityStock.Share(total, chests, 1));
			if (chests > 2)
			{
				Assert.Equal(third, CityStock.Share(total, chests, 2));
			}
			int sum = 0;
			for (int i = 0; i < chests; i++)
			{
				sum += CityStock.Share(total, chests, i);
			}
			Assert.Equal(total, sum);
		}

		/// <summary>
		/// How many of each of what the fields are planted with make a stack, as the game has them
		/// </summary>
		private static readonly Dictionary<string, int> CropStacks = new Dictionary<string, int>
		{
			{ "Onion", 50 },
			{ "OnionSeeds", 100 },
			{ "Barley", 100 },
			{ "Flax", 100 }
		};

		/// <summary>
		/// The barley flour a city of the full population takes a day on the feast diet, for 38 bread and the 10 or 11 lox
		/// meat pies in its feasts - each ground from a barley at the windmills, half of them on each farm
		/// </summary>
		private const int DayGrinding = 232;

		/// <summary>
		/// How the city's crops grow, as the game's saplings have them - onions from onion seeds, with a seed spot growing
		/// seeds from an onion, and barley and flax from themselves
		/// </summary>
		/// <param name="crop">The crop's name</param>
		/// <returns>How it grows, or null for one the test doesn't know</returns>
		private static Crops.Growth GrowthOf(string crop)
		{
			switch (crop)
			{
				case "Onion":
					return(new Crops.Growth { Cost = "OnionSeeds", CostAmount = 1, SeedCost = "Onion", SeedCostAmount = 1 });
				case "Barley":
					return(new Crops.Growth { Cost = "Barley", CostAmount = 1 });
				case "Flax":
					return(new Crops.Growth { Cost = "Flax", CostAmount = 1 });
				default:
					return(null);
			}
		}

		/// <summary>
		/// Checks that each Farmhouse starts with its farm's fields' reserve of everything they're planted with (see
		/// VillageLife.CountReserve), and with half a day's grinding of barley past it, so the windmills grind from the
		/// start - each in chests of 10 slots
		/// </summary>
		[Fact]
		public void FarmhouseStartsWithTheFieldsReserve()
		{
			List<CityFarms.FieldRecord> fields = new List<CityFarms.FieldRecord>();
			foreach (CityFarms.FieldSize field in CityFarms.Fields)
			{
				fields.Add(new CityFarms.FieldRecord { Center = Vector3.zero, Crop = field.Crop, Columns = field.Columns, Rows = field.Rows, Spacing = 1f });
			}
			List<FarmPlots.Spot>[] byQuarter = CityFields.SpotsByQuarter(fields, (string crop) => crop == "Onion");
			Dictionary<string, int> reserve = VillageLife.CountReserve(byQuarter, GrowthOf);
			Assert.Equal(new HashSet<string>(CropStacks.Keys), new HashSet<string>(reserve.Keys));
			foreach (KeyValuePair<string, int> needed in reserve)
			{
				int stocked = Stocked("Farmhouse", needed.Key, CropStacks[needed.Key], 0f);
				int wanted = needed.Value + ((needed.Key == "Barley") ? DayGrinding / CityFarms.FarmCount : 0);
				Assert.True(stocked >= wanted, "a Farmhouse starts with " + stocked + " " + needed.Key + ", short of the " + wanted + " it wants");
			}
			foreach (CityStock.Entry[] chest in CityStock.Buildings["Farmhouse"])
			{
				int slots = 0;
				foreach (CityStock.Entry entry in chest)
				{
					slots += (entry.Stacks ? entry.Count : 0);
				}
				Assert.True(slots <= 10, "a Farmhouse chest starts with " + slots + " stacks, past its 10 slots");
			}
		}
	}
}
