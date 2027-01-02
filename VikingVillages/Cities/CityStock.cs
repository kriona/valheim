using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a new city's chests start with, by building - each building's chests given the roles PLAINS_CITIES.md lists for
	/// them by the signs in its design (see ChestSigns), or for those with no signs, in the order they stand in it, from the
	/// bottom up and then along its x and z. A building with more chests than roles leaves the rest empty
	/// </summary>
	/// <remarks>
	/// Only reinforced chests (24 slots), black metal chests (32 slots), wardrobes and the Farmhouse's wood chests (10
	/// slots) take a role - the houses' private chests and the barrels stay as they're built. The Jarl's wardrobe holds
	/// the Midsummer Crowns and the Horn of Celebration
	/// </remarks>
	internal static class CityStock
	{
		/// <summary>
		/// The chests that take a role
		/// </summary>
		internal static readonly string[] ChestPrefabs = { "piece_chest", "piece_chest_wood", "piece_chest_warderobe", "piece_chest_blackmetal" };

		/// <summary>
		/// What a chest starts with - so many of an item, so many full stacks of it, or for food and mead, 3 days of it
		/// for so many PC and NPC vikings (see CountOf) - past the slots of it the building's chests before it hold, and
		/// up to the slots this one keeps
		/// </summary>
		internal class Entry
		{
			public string Item;
			public int Count;
			public bool Stacks;
			public bool Household;
			public int PCs;
			public int NPCs;
			public int SkipSlots;
			public int Slots;

			/// <summary>
			/// The diet its vikings are on, which says how much of a food they eat
			/// </summary>
			public CityFood.Diet Diet = CityFood.StartingDiet;

			/// <summary>
			/// Copies a food or mead's entry for another kind of city, on the diet a new one starts on
			/// </summary>
			/// <param name="item">The city's item, by its prefab</param>
			/// <param name="city">The kind of city</param>
			/// <returns>The copy</returns>
			public Entry For(string item, CityKind city)
			{
				Entry copy = (Entry)MemberwiseClone();
				copy.Item = item;
				copy.Diet = CityFood.DietFor(city, true);
				return(copy);
			}
		}

		/// <summary>
		/// One chest's starting items, empty for a chest that starts empty, and what it's for, for the debug hover
		/// </summary>
		internal class Chest
		{
			public List<Entry> Entries = new List<Entry>();
			public string Label = "";
			public bool Treasury;

			/// <summary>
			/// What it keeps, by its name in CityChests.Roles, or null for a building with no roles
			/// </summary>
			public string Role;
		}

		/// <summary>
		/// The building whose chests hold the city's treasury, and which of its chests, by their place in its roles - the
		/// Shop's 3 chests of coins (see CityTreasury.CoinChests)
		/// </summary>
		internal const string TreasuryBuilding = "Shop";
		internal static readonly int[] TreasuryChests = CityTreasury.CoinChests;

		/// <summary>
		/// On a city's chest, what it's for (see Chest.Label), shown on its hover in debug mode
		/// </summary>
		public static readonly int RoleKey = "kriona.VikingVillages.cityChestRole".GetStableHashCode();

		/// <summary>
		/// Describes what a chest is for by its building and what it starts with
		/// </summary>
		/// <param name="building">The building's design name</param>
		/// <param name="index">The chest's place among the building's</param>
		/// <param name="entries">What it starts with</param>
		/// <returns>The description</returns>
		internal static string LabelFor(string building, int index, Entry[] entries)
		{
			List<string> items = new List<string>();
			foreach (Entry entry in entries)
			{
				items.Add(entry.Item + " " + (entry.Household ? CityDeliveries.Days.ToString("F0") + " days" : entry.Count + (entry.Stacks ? " stacks" : "")));
			}
			return(building + " chest " + (index + 1) + ": " + ((items.Count > 0) ? string.Join(", ", items) : "starts empty"));
		}

		/// <summary>
		/// Makes an entry of full stacks
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="stacks">How many stacks</param>
		/// <returns>The entry</returns>
		private static Entry S(string item, int stacks)
		{
			return(new Entry { Item = item, Count = stacks, Stacks = true });
		}

		/// <summary>
		/// Makes an entry of a count
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>The entry</returns>
		private static Entry N(string item, int count)
		{
			return(new Entry { Item = item, Count = count, Stacks = false });
		}

		/// <summary>
		/// Makes an entry of 3 days of a food or mead for some vikings, as much as is delivered to them (see
		/// CityDeliveries.Target) - past the slots of it the building's chests before this one hold, and up to the slots
		/// this one keeps
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="pcs">How many PC vikings it's for</param>
		/// <param name="npcs">How many NPC vikings it's for</param>
		/// <param name="skipSlots">The slots of it the building's chests before this one hold</param>
		/// <param name="slots">The most slots of it this chest holds, or 0 for no limit</param>
		/// <returns>The entry</returns>
		private static Entry F(string item, int pcs, int npcs, int skipSlots = 0, int slots = 0)
		{
			return(new Entry { Item = item, Household = true, PCs = pcs, NPCs = npcs, SkipSlots = skipSlots, Slots = slots });
		}

		/// <summary>
		/// How many PC and NPC vikings a house's food is stocked for - its shopkeeper or the Jarl, and a spouse of either
		/// kind
		/// </summary>
		internal const int HousePCs = 1;
		internal const int HouseNPCs = 1;

		/// <summary>
		/// How many houses a new city has - the Jarl's and the six shopkeepers'
		/// </summary>
		internal const int Houses = 7;

		/// <summary>
		/// How many PC vikings the barracks' food is stocked for - every PC viking but those married into a house (see
		/// HousePCs)
		/// </summary>
		internal static readonly int BarracksPCs = CityKind.Plains.Population - CityKind.Plains.NPCs - 1 - Houses * HousePCs;

		/// <summary>
		/// How many of a new city's vikings live in the barracks and taverns - everyone but the Jarl, the six
		/// shopkeepers and their spouses. Declared ahead of StartingCapes and Buildings, whose initializers read it
		/// </summary>
		internal static readonly int SharedSleepers = CityKind.Plains.SharedSleepers;

		/// <summary>
		/// How many Tankards each tavern starts with - its share of SharedSleepers, rounded up so everyone has one
		/// </summary>
		internal static readonly int TavernTankards = (SharedSleepers + CityDesigns.Taverns - 1) / CityDesigns.Taverns;

		/// <summary>
		/// How many NPC vikings each tavern's food is stocked for - the unmarried NPC vikings, its Tavernkeeper among them,
		/// shared between the taverns, rounded up
		/// </summary>
		internal const int TavernNPCs = (CityKind.PlainsNPCs - (Houses - 1) + CityDesigns.Taverns - 1) / CityDesigns.Taverns;

		/// <summary>
		/// How many PC and NPC vikings outside the barracks the Cookhouse's and Bakery's food starts with 3 days of - those
		/// in the houses and taverns
		/// </summary>
		internal const int OthersPCs = Houses * HousePCs;
		internal const int OthersNPCs = Houses * HouseNPCs + CityDesigns.Taverns * TavernNPCs;

		/// <summary>
		/// The cooked deer meat the Cookhouse's pantry starts with - the city's whole emergency stockpile of it (see
		/// CityFood.StockpileEach), so it's covered from its first day. Declared ahead of Buildings, whose initializer reads
		/// it
		/// </summary>
		internal static readonly int StartingDeerMeat = CountStartingDeerMeat();

		/// <summary>
		/// Works out the cooked deer meat the Cookhouse's pantry starts with (see StartingDeerMeat), for a PC Jarl
		/// </summary>
		/// <returns>How much</returns>
		private static int CountStartingDeerMeat()
		{
			CityFood.CountDiets(CityKind.Plains, false, out int pcs, out int _);
			return(CityFood.StockpileEach * pcs);
		}

		/// <summary>
		/// How many lox capes the Weaver Shop's chest of spare clothes starts short of one for every Adventurer, so the
		/// Weaver has capes to craft from the start (see CityCrafts.Target)
		/// </summary>
		internal const int CapesShort = 4;

		/// <summary>
		/// How many lox capes the Weaver Shop's chest of spare clothes starts with - one for every Adventurer, less
		/// CapesShort. Declared ahead of Buildings, whose initializer reads it
		/// </summary>
		internal static readonly int StartingCapes = Mathf.Max(0, CityCrafts.Target(CityKind.Plains, CityCrafts.LoxCape) - CapesShort);

		/// <summary>
		/// The food and mead a house's misc chest starts with - 3 days of each of the city's meals, the cloudberries and
		/// the medium stamina and healing meads for its 2 vikings, as much as the Chef, Baker and Brewer deliver to it (see
		/// CityDeliveries.Target)
		/// </summary>
		/// <param name="entries">The chest's other entries</param>
		/// <returns>The chest's entries, with the food and mead after them</returns>
		private static Entry[] WithHouseFood(params Entry[] entries)
		{
			List<Entry> all = new List<Entry>(entries);
			foreach (string item in new[] { "OnionSoup", "CookedLoxMeat", CityFood.CookedDeerMeat, "Bread", CityFood.Cloudberry, "MeadStaminaMedium", "MeadHealthMedium" })
			{
				all.Add(F(item, HousePCs, HouseNPCs));
			}
			return(all.ToArray());
		}

		/// <summary>
		/// The misc chest of a building with a house - 2 Celebratory Caps, 2 Tankards and its house's food and
		/// mead (see WithHouseFood)
		/// </summary>
		/// <returns>The chest's entries</returns>
		private static Entry[] Misc()
		{
			return(WithHouseFood(N(CapPrefab, 2), N(TankardPrefab, 2)));
		}

		/// <summary>
		/// Each building's chests' starting items in order, by its design's file name. The barracks, taverns and houses
		/// start with 3 days of food and mead for those who live there, and the Cookhouse's and Bakery's chests of food
		/// with 3 days more for those outside the barracks, 3 days of feasts for the whole city and the deer meat stockpile
		/// (see StartingDeerMeat), far short of full, so the Chef and Baker have cooking to do from the start - past the 3
		/// days of meals a city needs for enough food (see CityFood)
		/// </summary>
		internal static readonly Dictionary<string, Entry[][]> Buildings = new Dictionary<string, Entry[][]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{
				"Bakery", new[]
				{
					new[] { S("Cloudberry", 2) },
					new[] { S("BarleyFlour", 2) },
					new[] { N(CityFeasts.Item, CityFeasts.StartingFeasts) },
					new[] { F("Bread", OthersPCs, OthersNPCs) },
					new[] { N("Wood", 50) },
					WithHouseFood(N(CityFeasts.TrayPrefab, 1), N(CapPrefab, 2), N(TankardPrefab, 2)),
					new[] { N(CityFood.LoxMeat, CityChests.BakeryLoxMeat) }
				}
			},
			{
				"Cookhouse", new[]
				{
					new[] { S("Onion", 2) },
					new[] { F("OnionSoup", OthersPCs, OthersNPCs) },
					new[] { N(CityFood.CookedDeerMeat, StartingDeerMeat) },
					new[] { S("LoxMeat", 2) },
					new[] { F("CookedLoxMeat", OthersPCs, OthersNPCs) },
					new[] { N("Wood", 50) },
					Misc()
				}
			},
			{
				"Farmhouse", new[]
				{
					// Each farm's fields' reserve of what they're planted with (see VillageLife.FieldHeld) and, of barley, about
					// a day's grinding past it, so the windmills grind from the start
					new[] { S("Onion", 5) },
					new[] { S("Onion", 4) },
					new[] { S("OnionSeeds", 6) },
					new[] { S("OnionSeeds", 6) },
					new[] { S("Barley", 3) },
					new[] { S("Barley", 3) },
					new[] { S("Flax", 1) },
					new Entry[0],
					new[] { N(VillageLife.ButcherKnifePrefab, CityTools.KnivesPerFarm), N(VillageLife.CultivatorPrefab, CityTools.CultivatorsPerFarm), N(VillageLife.ScythePrefab, CityTools.ScythesPerFarm) }
				}
			},
			{
				"Storage_Hall", new[]
				{
					new[] { S("Wood", 4) },
					new[] { S("Stone", 4) },
					new[] { S("Feathers", 2) },
					new[] { S("Resin", 2) },
					new[] { S("FineWood", 2) },
					new[] { S("RoundLog", 2) }
				}
			},
			{
				"Jarl", new[]
				{
					WithHouseFood(N("HelmetMidsummerCrown", 2), N("TankardAnniversary", 1))
				}
			},
			{
				"Brewery", new[]
				{
					new[] { S("Honey", 1), S("Raspberry", 1) },
					new[] { S("Bloodbag", 1), S("Dandelion", 1), S("MushroomYellow", 1) },
					new Entry[0],
					new[] { S("MeadStaminaMedium", 1), S("MeadHealthMedium", 1), S(CityBrewing.PoisonMead, 1) },
					new[] { N("Wood", 50) },
					Misc()
				}
			},
			{
				CityHomes.SmithName, new[]
				{
					new[] { S("Coal", 4) },
					new[] { S("Copper", 1), S("Tin", 1), S("Bronze", 1), S("Iron", 1), S("Silver", 1), S("BlackMetal", 1) },
					new[] { N("Wood", 100) },
					new[] { S("Needle", 2) },
					WithHouseFood(N(VikingHammers.Prefab, CityTools.HammersKept), N(VillageLife.HoePrefab, CityTools.HoesKept), N(CityTools.AxePrefab, CityTools.AxesKept), N("PickaxeIron", 4), N(CapPrefab, 2), N(TankardPrefab, 2))
				}
			},
			{
				"Shop", new[]
				{
					new Entry[0],
					new Entry[0],
					new[] { S("Coins", 1) },
					new Entry[0],
					new Entry[0],
					Misc()
				}
			},
			{
				CityHomes.WeaverName, new[]
				{
					new[] { S("LinenThread", 1) },
					new Entry[0],
					new[] { N(CityCrafts.LoxCape, StartingCapes) },
					new[] { N(CapPrefab, Share(SharedSleepers, CapChests, 0)) },
					new[] { N(CapPrefab, Share(SharedSleepers, CapChests, 1)) },
					Misc()
				}
			},
			{
				CityDesigns.BarracksName, new[]
				{
					new Entry[0],
					new[] { S("ArrowNeedle", 2) },
					new[] { S("ArrowFlint", 2) },
					new[] { F("OnionSoup", BarracksPCs, 0, 0, Slots) },
					new[] { F("CookedLoxMeat", BarracksPCs, 0, 0, Slots) },
					new[] { F(CityFood.CookedDeerMeat, BarracksPCs, 0, 0, Slots) },
					new[] { F("MeadStaminaMedium", BarracksPCs, 0, 0, CityChests.BarracksMeadSlots), F("MeadHealthMedium", BarracksPCs, 0, 0, CityChests.BarracksMeadSlots) },
					new[] { F("MeadStaminaMedium", BarracksPCs, 0, CityChests.BarracksMeadSlots, CityChests.BarracksMoreMeadSlots), F("MeadHealthMedium", BarracksPCs, 0, CityChests.BarracksMeadSlots, CityChests.BarracksMoreMeadSlots), F("OnionSoup", BarracksPCs, 0, Slots, CityChests.BarracksMoreSoupSlots) }
				}
			},
			{
				CityDesigns.TavernName, new[]
				{
					new[] { F("OnionSoup", 0, TavernNPCs), F("Bread", 0, TavernNPCs), F(CityFood.Cloudberry, 0, TavernNPCs), F("MeadStaminaMedium", 0, TavernNPCs), F("MeadHealthMedium", 0, TavernNPCs) },
					new[] { N(TankardPrefab, TavernTankards) }
				}
			}
		};

		/// <summary>
		/// How many slots a chest has - a reinforced chest's
		/// </summary>
		private const int Slots = 24;

		/// <summary>
		/// The Celebratory Cap and Tankard, which the Weaver Shop and the taverns keep one of for each viking who lives
		/// in the barracks and taverns
		/// </summary>
		private const string CapPrefab = "HelmetCelebration";
		private const string TankardPrefab = "Tankard";

		/// <summary>
		/// How many of the Weaver Shop's chests its Celebratory Caps start spread over. Caps and Tankards don't stack, so
		/// these and each tavern's chest of Tankards are black metal chests, whose 32 slots hold enough
		/// </summary>
		internal const int CapChests = 2;

		/// <summary>
		/// Works out one chest's share of items spread as evenly as they go over some chests, the first chests taking one
		/// more each until the rest are shared out
		/// </summary>
		/// <param name="total">How many items there are</param>
		/// <param name="chests">How many chests they're spread over</param>
		/// <param name="index">The chest's index among them</param>
		/// <returns>How many it starts with</returns>
		internal static int Share(int total, int chests, int index)
		{
			return(total / chests + ((index < total % chests) ? 1 : 0));
		}

		/// <summary>
		/// Checks whether a design's piece is a chest that takes a role
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsChest(VillageBlueprints.Part part)
		{
			return(System.Array.IndexOf(ChestPrefabs, part.Prefab) >= 0);
		}

		/// <summary>
		/// Finds which of the buildings with roles a design is, by its file name
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>The building, as Buildings has it, or null when its chests have no roles</returns>
		internal static string BuildingOf(VillageBlueprints.Design design)
		{
			string name = ((design.File != null) ? System.IO.Path.GetFileNameWithoutExtension(design.File) : design.Name);
			foreach (string building in Buildings.Keys)
			{
				if (name != null && CityDesigns.Is(name, building))
				{
					return(building);
				}
			}
			return(null);
		}

		/// <summary>
		/// Lists a design's chests that take a role, in the order they stand (see Compare)
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>The chests</returns>
		internal static List<VillageBlueprints.Part> StandingChests(VillageBlueprints.Design design)
		{
			List<VillageBlueprints.Part> chests = design.Parts.FindAll(IsChest);
			chests.Sort(Compare);
			return(chests);
		}

		/// <summary>
		/// Works out what each of a design's chests starts with - by the signs naming their jobs (see ChestSigns), or with
		/// none, in the order they stand, from the bottom up, then along x and z
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>Each chest of a building with roles, by its piece - those with no role starting empty</returns>
		internal static Dictionary<VillageBlueprints.Part, Chest> ChestsOf(VillageBlueprints.Design design)
		{
			Dictionary<VillageBlueprints.Part, Chest> chests = new Dictionary<VillageBlueprints.Part, Chest>();
			string kind = BuildingOf(design);
			if (kind == null)
			{
				return(chests);
			}
			CityKind city = CityKind.ByFolder(design.City);
			Entry[][] roles = Buildings[kind];
			List<VillageBlueprints.Part> parts = StandingChests(design);
			int[] signed = ChestSigns.Roles(kind, city, parts, design.Parts, new List<string>());
			string[] names = ChestSigns.NamesFor(kind, city);
			List<int> unsigned = new List<int>();
			for (int i = 0; i < names.Length; i++)
			{
				if (names[i] != null)
				{
					unsigned.Add(i);
				}
			}
			int spare = names.Length;
			for (int i = 0; i < parts.Count; i++)
			{
				int given = ((signed != null) ? signed[i] : ((i < unsigned.Count) ? unsigned[i] : -1));
				int place = ((given >= 0) ? given : spare++);
				Entry[] role = ((place < roles.Length) ? roles[place] : new Entry[0]);
				bool treasury = (kind == TreasuryBuilding && System.Array.IndexOf(TreasuryChests, place) >= 0);
				string keeps = ((CityChests.RoleFrom(CityChests.RoleName(kind, place), city) != null) ? CityChests.RoleName(kind, place) : null);
				Chest chest = new Chest { Entries = new List<Entry>(role), Treasury = treasury, Role = keeps };
				chest.Label = LabelFor(kind, place, EntriesFor(city, chest).ToArray()) + (treasury ? " (treasury)" : "");
				chests[parts[i]] = chest;
			}
			return(chests);
		}

		/// <summary>
		/// Orders two chests from the bottom up, then along x and z, taking those within a few centimeters as level - by
		/// where they stand in the blueprint as drawn, so a mirrored building's chests keep their roles (see
		/// BlueprintMirror.DrawnOf)
		/// </summary>
		/// <param name="a">One chest</param>
		/// <param name="b">The other</param>
		/// <returns>Less than zero when a comes first</returns>
		internal static int Compare(VillageBlueprints.Part a, VillageBlueprints.Part b)
		{
			const float Level = 0.1f;
			Vector3 first = BlueprintMirror.DrawnOf(a).Position;
			Vector3 second = BlueprintMirror.DrawnOf(b).Position;
			if (Mathf.Abs(first.y - second.y) > Level)
			{
				return(first.y.CompareTo(second.y));
			}
			if (Mathf.Abs(first.x - second.x) > Level)
			{
				return(first.x.CompareTo(second.x));
			}
			return(first.z.CompareTo(second.z));
		}

		/// <summary>
		/// Works out how many of an item an entry puts in a chest - its count, its full stacks, or for food and mead,
		/// 3 days of it for its vikings (see CityDeliveries.Target), less the slots of it the building's chests before
		/// this one hold, and up to the slots this one keeps
		/// </summary>
		/// <param name="entry">The entry</param>
		/// <param name="stackSize">How many of the item make a stack</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTime">How long the item lasts as food, in seconds</param>
		/// <returns>How many</returns>
		internal static int CountOf(Entry entry, int stackSize, float dayLength, float burnTime)
		{
			if (entry.Household)
			{
				int size = Mathf.Max(1, stackSize);
				int left = Mathf.Max(0, CityDeliveries.Target(entry.Item, entry.PCs, entry.NPCs, dayLength, burnTime, entry.Diet) - entry.SkipSlots * size);
				return(((entry.Slots > 0) ? Mathf.Min(left, entry.Slots * size) : left));
			}
			return((entry.Stacks ? entry.Count * stackSize : entry.Count));
		}

		/// <summary>
		/// What a harbor's chests start with where it isn't a Plains city's items with the harbor's food in their place (see
		/// InCity), by their roles' names - its feasts, 2 stacks of raw fish, 3 days of cooked hare meat for those outside
		/// the barracks, the mages' eitr food beside the Cookhouse's wood, the first grappling hooks, the spare fishing rods
		/// and all the bait it keeps, a stack of each of its mead ingredients but 2 of royal jelly, which its feasts and
		/// mages take too, and nothing in place of the flour and the lox meat for pies
		/// </summary>
		private static readonly Dictionary<string, Entry[]> MistlandsEntries = new Dictionary<string, Entry[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ CityFeasts.Chest, new[] { N(CityFeasts.MistlandsItem, CityFeasts.Mistlands.Starting) } },
			{ "Bakery:1", new Entry[0] },
			{ "Bakery:6", new Entry[0] },
			{ "Cookhouse:0", new[] { S(CityFood.RawFish, 2) } },
			{ CityFood.PantryChest, new[] { F(CityFood.CookedHareMeat, OthersPCs, OthersNPCs).For(CityFood.CookedHareMeat, CityKind.Mistlands) } },
			{ CityMageFood.Chest, new[] { N("Wood", 50), N(CityFood.SeekerAspic, CityMageFood.StartingAspic), N(CityFood.Porridge, CityMageFood.StartingPorridge) } },
			{ CityChests.ToolChest, new[] { N(VikingGear.HookPrefab, HookRules.Starting), N(HarborFishing.Rod, CityChests.RodsKept), N(MistlandsSupplies.Bait, MistlandsSupplies.FromHaldor.Kept) } },
			{ "Brewery:0", new[] { S(MistlandsSupplies.Honey, 1) } },
			{ "Brewery:1", new[] { S(HarborMines.BloodClot, 1), S(HarborMines.RoyalJelly, 2), S("MushroomYellow", 1), S(CityCrafts.CrownIngredient, 1) } }
		};

		/// <summary>
		/// What an Ashlands city's chests start with where it isn't a Plains city's items with the city's food in their
		/// place (see InCity), by their roles' names - its feasts, 3 stacks of vineberries, 2 of onions, 3 days of onion
		/// soup for those outside the barracks with its whole stockpile of it, 3 days of cooked volture meat, the mages'
		/// eitr food beside the Cookhouse's wood, all the sap, magecaps and jotun puffs it keeps and a few days of
		/// fiddleheads and smoke puffs, a stack each of onion and vineberry seeds with its farm tools and all the
		/// charred bones it keeps, all its grausten beside the stone, a stack of each thing its stamina mead takes, and
		/// nothing in place of the lox meat for pies
		/// </summary>
		private static readonly Dictionary<string, Entry[]> AshlandsEntries = new Dictionary<string, Entry[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ CityFeasts.Chest, new[] { N(CityFeasts.AshlandsItem, CityFeasts.Ashlands.Starting) } },
			{ "Bakery:1", new[] { S(CityFood.Vineberry, 3) } },
			{ "Bakery:6", new Entry[0] },
			{ "Cookhouse:1", new[] { F(CityFood.OnionSoup, OthersPCs, OthersNPCs).For(CityFood.OnionSoup, CityKind.Ashlands), N(CityFood.OnionSoup, StartingStockpile(CityKind.Ashlands)) } },
			{ CityFood.PantryChest, new[] { F(CityFood.CookedVolture, OthersPCs, OthersNPCs).For(CityFood.CookedVolture, CityKind.Ashlands) } },
			{ CityMageFood.Chest, new[] { N("Wood", 50), N(CityFood.BerryBroth, CityMageFood.StartingBroth), N(CityFood.MarinatedGreens, CityMageFood.StartingGreens) } },
			{ CityChests.SapChest, new[] { N(SapExtractors.Sap, AshlandsSupplies.SapKept) } },
			{ CityChests.MushroomChest, new[] { N(CityFood.Fiddlehead, 100), N(CityFood.SmokePuff, 50), N(QuestLoot.Magecap, AshlandsSupplies.MagecapsKept), N(QuestLoot.JotunPuffs, AshlandsSupplies.JotunPuffsKept) } },
			{ CityChests.GraustenChest, new[] { S("Stone", 4), N(ReinforcedGrausten.Material, ReinforcedGrausten.MaterialKept) } },
			{ CityChests.FarmingChest, new[] { S("OnionSeeds", 1), S(CityVines.Seeds, 1), N(VillageLife.CultivatorPrefab, CityTools.AshlandsTools), N(VillageLife.ScythePrefab, CityTools.AshlandsTools), N(CityShields.Fuel, CityShields.Kept) } },
			{ "Brewery:0", new[] { S(MistlandsSupplies.Honey, 1) } },
			{ "Brewery:1", new[] { S("MushroomYellow", 1), S(CityCrafts.CrownIngredient, 1) } }
		};

		/// <summary>
		/// What a Deep North city's chests start with where it isn't a Plains city's items with the city's food in their
		/// place (see InCity), by their roles' names - its feasts, 3 stacks of lingonberries, all the poteitr, kale and oats
		/// it keeps, with most of the oats ground, 3 days of Meat in Bread, 3 days of cooked seal blubber for those outside the
		/// barracks with its whole stockpile of it, the mages' eitr food beside the Cookhouse's wood, a stack each of kale
		/// and poteitr seeds with its farm tools and all the charred bones it keeps, and a stack of each thing its stamina
		/// mead takes
		/// </summary>
		private static readonly Dictionary<string, Entry[]> DeepNorthEntries = new Dictionary<string, Entry[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "Bakery:0", new[] { S(CityFood.Lingonberry, 3), S(CityFood.Cloudberry, 1) } },
			{ "Bakery:1", new[] { N(CityFood.OatFlour, 100), N(CityFood.Oat, DeepNorthSupplies.OatsKept - 100) } },
			{ CityFeasts.Chest, new[] { N(CityFeasts.DeepNorthItem, CityFeasts.DeepNorth.Starting) } },
			{ "Bakery:3", new[] { F(CityFood.CookedBlubber, OthersPCs, OthersNPCs).For(CityFood.CookedBlubber, CityKind.DeepNorth), N(CityFood.CookedBlubber, StartingStockpile(CityKind.DeepNorth)) } },
			{ CityFood.BlubberChest, new Entry[0] },
			{ "Cookhouse:0", new[] { N(CityFood.Poteitr, DeepNorthSupplies.PoteitrKept), N(CityFood.Kale, DeepNorthSupplies.KaleKept) } },
			{ "Cookhouse:1", new[] { F(CityFood.MeatInBread, OthersPCs, OthersNPCs).For(CityFood.MeatInBread, CityKind.DeepNorth) } },
			{ CityFood.PantryChest, new Entry[0] },
			{ CityMageFood.Chest, new[] { N("Wood", 50), N(CityFood.Meatballs, CityMageFood.StartingMeatballs), N(CityFood.OvenPancake, CityMageFood.StartingPancakes) } },
			{ CityChests.FarmingChest, new[] { S("KaleSeeds", 1), S("PoteitrSeeds", 1), N(VillageLife.CultivatorPrefab, CityTools.DeepNorthTools), N(VillageLife.ScythePrefab, CityTools.DeepNorthTools), N(CityShields.Fuel, CityShields.Kept) } },
			{ "Brewery:0", new[] { S(MistlandsSupplies.Honey, 1) } },
			{ "Brewery:1", new[] { S("MushroomYellow", 1), S(CityCrafts.CrownIngredient, 1) } }
		};

		/// <summary>
		/// Works out how much of its shared stock a kind of city starts with in its stockpile (see CityFood.SharedStockKept),
		/// for a PC Jarl
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <returns>How much</returns>
		private static int StartingStockpile(CityKind city)
		{
			CityFood.CountDiets(city, false, out int pcs, out int _);
			return(CityFood.SharedStockKept(CityFood.DietFor(city, true), pcs));
		}

		/// <summary>
		/// Gets what the chests of a kind of city past the Plains start with of its own, by their roles' names
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <returns>The entries, only read</returns>
		private static Dictionary<string, Entry[]> OwnEntries(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(AshlandsEntries);
			}
			return((city == CityKind.DeepNorth) ? DeepNorthEntries : MistlandsEntries);
		}

		/// <summary>
		/// Gets the meat of a kind of city past the Plains that its taverns' NPC vikings eat beside what a Plains city's do
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <returns>The meat's prefab name</returns>
		private static string TavernMeat(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(CityFood.CookedAsksvin);
			}
			return((city == CityKind.DeepNorth) ? CityFood.CookedMoose : CityFood.CookedHareMeat);
		}

		/// <summary>
		/// Works out what a chest starts with in a kind of city past the Plains - its own there (see OwnEntries), or a Plains
		/// city's items with the city's food and mead in place of the Plains city's (see CityFood.InPlaceOf), without the
		/// cloudberries for those who live there, and in a tavern the meat its NPC vikings eat too
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <returns>The entries</returns>
		private static List<Entry> InCity(Chest chest, CityKind city)
		{
			List<Entry> entries = new List<Entry>();
			if (chest.Role != null && OwnEntries(city).TryGetValue(chest.Role, out Entry[] own))
			{
				entries.AddRange(own);
				return(entries);
			}
			foreach (Entry entry in chest.Entries)
			{
				string item = CityFood.InPlaceOf(entry.Item, city);
				if (item != null && !(entry.Household && item == CityFood.Cloudberry))
				{
					entries.Add(entry.For(item, city));
				}
			}
			if (chest.Role == CityDesigns.TavernName + ":0")
			{
				string meat = TavernMeat(city);
				entries.Add(F(meat, 0, TavernNPCs).For(meat, city));
			}
			return(entries);
		}

		/// <summary>
		/// Lists all a chest starts with in a kind of city - its own entries, or past the Plains the city's (see InCity)
		/// </summary>
		/// <param name="kind">The kind of city</param>
		/// <param name="chest">The chest</param>
		/// <returns>The entries</returns>
		internal static List<Entry> EntriesFor(CityKind kind, Chest chest)
		{
			return((kind.Base != CityKind.Plains) ? InCity(chest, kind.Base) : new List<Entry>(chest.Entries));
		}

		/// <summary>
		/// Puts a chest's starting items in it as it's built - full stacks at the item's own stack size
		/// </summary>
		/// <param name="container">The chest, just built and owned by this client</param>
		/// <param name="entries">What it starts with</param>
		internal static void Fill(Container container, List<Entry> entries)
		{
			Inventory inventory = container.GetInventory();
			if (inventory == null || ObjectDB.instance == null)
			{
				return;
			}
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			foreach (Entry entry in entries)
			{
				GameObject prefab = ObjectDB.instance.GetItemPrefab(entry.Item);
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				if (drop == null)
				{
					Plugin.Log.LogWarning("City: no item " + entry.Item + " to stock a chest with");
					continue;
				}
				int stackSize = Mathf.Max(1, drop.m_itemData.m_shared.m_maxStackSize);
				int left = CountOf(entry, stackSize, dayLength, drop.m_itemData.m_shared.m_foodBurnTime);
				while (left > 0)
				{
					int stack = Mathf.Min(left, stackSize);
					if (inventory.AddItem(entry.Item, stack, 1, 0, 0L, "", false) == null)
					{
						break;
					}
					left -= stack;
				}
			}
		}
	}
}
