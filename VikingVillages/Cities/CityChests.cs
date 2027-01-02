using System.Collections.Generic;
using System.Linq;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What each of a city's chests keeps and how much of it (see PLAINS_CITIES.md's Buildings and Who Keeps Each Item
	/// Stocked) - by building, its chests in the order CityStock takes them. An item named by a chest has its home there,
	/// and goes in no other city chest; one with no named home goes to a chest keeping its group, like the barracks'
	/// chest of extra weapons or the Cookhouse's pantry of backup food, and anything else to the Storage Hall's chests
	/// for everything with no home. A chest marked as overflow, like the Storage Hall's chests of resources beyond their
	/// own chests, only takes what its main chests have no room for
	/// </summary>
	internal static class CityChests
	{
		/// <summary>
		/// A kind of item a chest keeps by what it is rather than its name - gear worn or wielded, food, or anything with
		/// no home of its own
		/// </summary>
		internal enum Group
		{
			None = 0,
			Weapons,
			Clothes,
			Anything,
			Food
		}

		/// <summary>
		/// One thing a chest keeps - an item by its prefab, or every item whose prefab starts with a name ending in "*",
		/// or a group - and how much: a count, a number of slots, or with neither, its share of the chest's slots. One
		/// marked delivered takes only what's delivered to it (see RoomIn), and keeps it there
		/// </summary>
		internal class Kept
		{
			public string Item;
			public Group Group;
			public int Count;
			public int Slots;
			public bool Overflow;
			public bool Passing;
			public bool Delivered;

			/// <summary>
			/// The kind of city whose chest it's in, so what has a home goes by that city's chests (see OwnRoles), or null for
			/// a Plains city's
			/// </summary>
			public CityKind City;

			/// <summary>
			/// Copies it for another kind of city's chest
			/// </summary>
			/// <param name="city">The kind of city</param>
			/// <returns>The copy</returns>
			public Kept For(CityKind city)
			{
				Kept copy = (Kept)MemberwiseClone();
				copy.City = city;
				return(copy);
			}
		}

		/// <summary>
		/// What decides where an item goes - its prefab, its group and how many make a stack
		/// </summary>
		internal struct Facts
		{
			public string Prefab;
			public Group Group;
			public int MaxStack;
		}

		/// <summary>
		/// On a city's chest, its role, as "building:index" into Roles
		/// </summary>
		public static readonly int RoleKey = "kriona.VikingVillages.cityChestKeeps".GetStableHashCode();

		/// <summary>
		/// On every chest a city was built with, roles or none - the houses' private chests and barrels among them
		/// </summary>
		public static readonly int BuiltKey = "kriona.VikingVillages.cityChestBuilt".GetStableHashCode();

		/// <summary>
		/// The meals and mead the Chef, Baker and Brewer deliver, which every misc chest and tavern keeps a share of (see
		/// Served), and the barracks' food chests all but the bread, which its PC vikings don't eat. The cloudberries the
		/// Baker delivers too are kept as a count instead (see ServedCloudberries). The chests of the other kinds of
		/// city keep their own meals in their place (see InCity)
		/// </summary>
		internal static readonly string[] DeliveredFood = { "Bread", "OnionSoup", "CookedLoxMeat", CityFood.CookedDeerMeat, "MeadStaminaMedium", "MeadHealthMedium" };

		/// <summary>
		/// The most cloudberries for the NPC vikings who live there a misc chest or tavern keeps - 2 stacks, past the 3
		/// days the Baker delivers to a tavern (see CityDeliveries.Target)
		/// </summary>
		internal const int ServedCloudberries = 100;

		/// <summary>
		/// The most of each Dvergr food the Merchant buys from a Dvergr envoy (see CityEnvoyTrade) a misc chest, tavern or
		/// the barracks keeps - 2 stacks
		/// </summary>
		internal const int DvergrFoodKept = 20;

		/// <summary>
		/// The prefab of the Celebratory Cap and Tankard each house keeps 2 of
		/// </summary>
		private const string Cap = "HelmetCelebration";
		private const string Tankard = "Tankard";

		/// <summary>
		/// The chests only the buildings past the Plains have, beside those of Roles (see OwnRoles) - the Cookhouse's of sap
		/// and of mushrooms, the Storage Hall's of a harbor's tools or of an Ashlands or Deep North city's seeds, farm tools
		/// and the bones for its shield generators
		/// </summary>
		internal const string SapChest = "Cookhouse:7";
		internal const string MushroomChest = "Cookhouse:8";
		internal const string ToolChest = "Storage_Hall:12";
		internal const string FarmingChest = ToolChest;

		/// <summary>
		/// The Storage Hall's chest of stone, where an Ashlands city keeps the grausten for its walls too
		/// </summary>
		internal const string GraustenChest = "Storage_Hall:1";

		/// <summary>
		/// The Smithy's chest of a harbor's carapace, an Ashlands city's asksvin hides or a Deep North city's moose hides and
		/// sinew and seal pelts
		/// </summary>
		internal const string CarapaceChest = CityHomes.SmithName + ":5";

		/// <summary>
		/// How many grappling hooks a harbor's chest of tools keeps, a slot each, which is all it wants (see
		/// HookRules.Wanted), and how many spare fishing rods, for those standing in for its Fishers
		/// </summary>
		internal const int HooksKept = 16;
		internal const int RodsKept = 2;

		/// <summary>
		/// How many jotun puffs and how many magecaps a harbor's Cookhouse keeps - 2 stacks of each, which last its feasts
		/// and its mages' food about 2 weeks
		/// </summary>
		internal const int MushroomsKept = 100;

		/// <summary>
		/// Keeps an item, sharing the chest's slots evenly with the other items it keeps that way
		/// </summary>
		/// <param name="item">The item's prefab, or the start of it followed by "*"</param>
		/// <returns>What's kept</returns>
		private static Kept K(string item)
		{
			return(new Kept { Item = item });
		}

		/// <summary>
		/// Keeps up to a count of an item
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="count">The most kept</param>
		/// <returns>What's kept</returns>
		private static Kept N(string item, int count)
		{
			return(new Kept { Item = item, Count = count });
		}

		/// <summary>
		/// Keeps an item in up to a number of slots
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="slots">The most slots it fills</param>
		/// <returns>What's kept</returns>
		private static Kept S(string item, int slots)
		{
			return(new Kept { Item = item, Slots = slots });
		}

		/// <summary>
		/// Keeps an item only past what its main chests take
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <returns>What's kept</returns>
		private static Kept O(string item)
		{
			return(new Kept { Item = item, Overflow = true });
		}

		/// <summary>
		/// Keeps an item only on its way to the chest it belongs in, which the Maintenance Worker carries it to
		/// </summary>
		/// <param name="item">The item's prefab, or the start of it followed by "*"</param>
		/// <returns>What's kept</returns>
		private static Kept P(string item)
		{
			return(new Kept { Item = item, Passing = true });
		}

		/// <summary>
		/// Keeps up to a count of an item only on its way to the chest it belongs in, like a farm tool the Smith has made
		/// that no Farmhouse has room for yet
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="count">The most kept</param>
		/// <returns>What's kept</returns>
		private static Kept PN(string item, int count)
		{
			return(new Kept { Item = item, Count = count, Passing = true });
		}

		/// <summary>
		/// Keeps a group of items with no home of their own
		/// </summary>
		/// <param name="group">The group</param>
		/// <returns>What's kept</returns>
		private static Kept G(Group group)
		{
			return(new Kept { Group = group });
		}

		/// <summary>
		/// Keeps a group of items with no home of their own in up to a number of slots between them
		/// </summary>
		/// <param name="group">The group</param>
		/// <param name="slots">The most slots they all fill together</param>
		/// <returns>What's kept</returns>
		private static Kept GS(Group group, int slots)
		{
			return(new Kept { Group = group, Slots = slots });
		}

		/// <summary>
		/// Keeps a group of items with no home of their own only past what its main chests take
		/// </summary>
		/// <param name="group">The group</param>
		/// <returns>What's kept</returns>
		private static Kept GO(Group group)
		{
			return(new Kept { Group = group, Overflow = true });
		}

		/// <summary>
		/// Keeps the city's backup food (see CityFood.BackupFood) delivered to a chest those who live there eat from,
		/// while the city is low on food (see VillageLife.PlanBackupDeliveries)
		/// </summary>
		/// <returns>What's kept</returns>
		private static Kept BackupServed()
		{
			return(new Kept { Group = Group.Food, Delivered = true });
		}

		/// <summary>
		/// Keeps each of a list of items, sharing the chest's slots
		/// </summary>
		/// <param name="items">The items' prefabs</param>
		/// <returns>What's kept</returns>
		private static Kept[] All(params string[] items)
		{
			return(System.Array.ConvertAll(items, K));
		}

		/// <summary>
		/// What every misc chest and tavern keeps for those who live there to eat - a share of the chest for each
		/// delivered food and mead, and the cloudberries, the Dvergr foods and the backup food delivered while the city
		/// is low on food outside the shares (see ServedCloudberries, DvergrFood and BackupServed)
		/// </summary>
		/// <returns>What it keeps</returns>
		private static Kept[] Served()
		{
			return(All(DeliveredFood).Concat(new[] { N(CityFood.Cloudberry, ServedCloudberries), BackupServed() }).Concat(DvergrFood()).ToArray());
		}

		/// <summary>
		/// Up to DvergrFoodKept of each Dvergr food, which a chest the PC vikings eat from keeps
		/// </summary>
		/// <returns>What it keeps</returns>
		private static Kept[] DvergrFood()
		{
			return(System.Array.ConvertAll(CityFood.DvergrFoods, (string food) => N(food, DvergrFoodKept)));
		}

		/// <summary>
		/// The slots of the Cookhouse's pantry, a black metal chest of 32, that the cooked deer meat, the raw deer meat and
		/// the backup food each fill at most, so none takes another's
		/// </summary>
		internal const int PantryCookedDeerSlots = 16;
		internal const int PantryDeerSlots = 10;
		internal const int PantryBackupSlots = 6;

		/// <summary>
		/// The slots of a harbor's pantry that the cooked and the raw hare meat each fill at most, beside the backup food's
		/// </summary>
		internal const int PantryCookedHareSlots = 10;
		internal const int PantryHareSlots = 16;

		/// <summary>
		/// The slots of an Ashlands city's pantry that the cooked and the raw volture meat each fill at most, beside the
		/// backup food's
		/// </summary>
		internal const int PantryCookedVoltureSlots = 13;
		internal const int PantryVoltureSlots = 13;

		/// <summary>
		/// The raw deer meat each of the Storage Hall's chests for anything keeps until the pantry has room for it
		/// </summary>
		private const int DeerMeatPassing = 100;

		/// <summary>
		/// The slots of the barracks' chest of meads and its chest of mixed food, which with its chests of onion soup,
		/// cooked lox meat and cooked deer meat hold 3 days of food and mead for its PC vikings (see CityStock) - each mead
		/// filling half its chest, and the rest of each mead and of the onion soup in the mixed food
		/// </summary>
		internal const int BarracksMeadSlots = 12;
		internal const int BarracksMoreMeadSlots = 2;
		internal const int BarracksMoreSoupSlots = 11;

		/// <summary>
		/// A building's misc chest - 2 Celebratory Caps, 2 Tankards, the food delivered to it (see Served) and anything
		/// else given
		/// </summary>
		/// <param name="more">What else it keeps</param>
		/// <returns>What it keeps</returns>
		private static Kept[] Misc(params Kept[] more)
		{
			List<Kept> keeps = new List<Kept> { N(Cap, 2), N(Tankard, 2) };
			keeps.AddRange(Served());
			keeps.AddRange(more);
			return(keeps.ToArray());
		}

		/// <summary>
		/// The slots the Bakery's wood chest keeps for each of the bread dough and unbaked lox meat pies the Baker makes
		/// ahead of the ovens - a batch of either waits there when the ovens are full or the Baker breaks off
		/// </summary>
		internal const int BakeWaitSlots = 10;

		/// <summary>
		/// The lox meat the Bakery's lox meat chest keeps for the Baker's lox meat pies - two batches of 10 pies at 2 lox meat
		/// each - which the Maintenance Worker brings over from the Cookhouse (see VillageLife.FindStockWork) and the
		/// Chef leaves alone
		/// </summary>
		internal const int BakeryLoxMeat = 40;

		/// <summary>
		/// The lox meat the Bakery's lox meat chest holds below which stocking it comes ahead of the Maintenance Worker's loot -
		/// one batch of 10 pies at 2 lox meat each
		/// </summary>
		internal const int BakeryLoxMeatUrgent = 20;

		/// <summary>
		/// Checks whether a chest keeping a set count of an item holds so little that stocking it comes ahead of the
		/// Maintenance Worker's loot - the Bakery's lox meat below BakeryLoxMeatUrgent
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="held">How much of it the chest holds</param>
		/// <returns>True when stocking it is urgent</returns>
		internal static bool StockUrgent(string item, int held)
		{
			return(item == CityFood.LoxMeat && held < BakeryLoxMeatUrgent);
		}

		/// <summary>
		/// The cloudberries the Baker delivers none of, kept in the Bakery's cloudberry chest for their lox meat pies -
		/// five batches of 10 pies at 2 cloudberries each, the 2 stacks the chest starts with
		/// </summary>
		internal const int BakeryCloudberries = 100;

		/// <summary>
		/// The Storage Hall's resources, each with a chest of its own and kept past it in the overflow chests
		/// </summary>
		private static readonly string[] Resources = { "Wood", "Stone", "Feathers", "Resin", "FineWood", "RoundLog" };

		/// <summary>
		/// Each building's chests' roles in order, by its design's file name, as many as its blueprint has chests
		/// </summary>
		internal static readonly Dictionary<string, Kept[][]> Roles = new Dictionary<string, Kept[][]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{
				"Bakery", new[]
				{
					All("Cloudberry"),
					All("BarleyFlour"),
					// The feasts with the pies and spice they're made from, each kept by count so none takes another's slots
					new[] { N(CityFeasts.Item, CityFeasts.Kept), N(CityFood.LoxPie, CityFeasts.PiesKept), N(ResourceBook.Spice, CitySpice.Stockpile) },
					All("Bread"),
					// The dough and unbaked pies waiting for the ovens, kept beside the wood, which fills only 4 of the slots
					new[] { N("Wood", 200), S("BreadDough", BakeWaitSlots), S("LoxPieUncooked", BakeWaitSlots) },
					// The spare Serving Tray, and the Baker's own when it's lost with them
					Misc(N(CityFeasts.TrayPrefab, 2)),
					new[] { N(CityFood.LoxMeat, BakeryLoxMeat) }
				}
			},
			{
				"Cookhouse", new[]
				{
					All("Onion"),
					All("OnionSoup"),
					// The pantry, keeping the deer meat and the city's backup food (see CityFood.BackupFood)
					new[] { S(CityFood.CookedDeerMeat, PantryCookedDeerSlots), S(CityFood.DeerMeat, PantryDeerSlots), GS(Group.Food, PantryBackupSlots) },
					All("LoxMeat"),
					All("CookedLoxMeat"),
					new[] { N("Wood", 200) },
					Misc()
				}
			},
			{
				CityDesigns.FarmhouseName, new[]
				{
					All("Onion"),
					All("Onion"),
					All("OnionSeeds"),
					All("OnionSeeds"),
					All("Barley"),
					All("Barley"),
					All("Flax"),
					All("Flax"),
					new[] { N(VillageLife.ButcherKnifePrefab, CityTools.KnivesPerFarm), N(VillageLife.CultivatorPrefab, CityTools.CultivatorsPerFarm), N(VillageLife.ScythePrefab, CityTools.ScythesPerFarm) },
					new[] { P("LoxMeat"), P("LoxPelt"), P("Trophy*") }
				}
			},
			{
				"Storage_Hall", new[]
				{
					All("Wood"),
					All("Stone"),
					All("Feathers"),
					All("Resin"),
					All("FineWood"),
					All("RoundLog"),
					All("Trophy*"),
					All("Obsidian", "Crystal", "WolfFang", "JuteRed", "LeatherScraps", "ElderBark", "Entrails", "Ooze", "Chain", "ArrowFlint", "BoneFragments", "Ectoplasm").Concat(new[] { N(CityExcess.TarPrefab, CityExcess.TarWanted), N(CityEnvoyTrade.MarblePrefab, CityEnvoyTrade.StockKept), N(CityEnvoyTrade.YggdrasilPrefab, CityEnvoyTrade.StockKept) }).ToArray(),
					System.Array.ConvertAll(Resources, O),
					System.Array.ConvertAll(Resources, O),
					// With the deer meat and backup food the pantry has no room for
					new[] { G(Group.Anything), GO(Group.Food), PN(CityFood.DeerMeat, DeerMeatPassing) },
					new[] { G(Group.Anything), GO(Group.Food), PN(CityFood.DeerMeat, DeerMeatPassing) }
				}
			},
			{
				"Jarl", new[]
				{
					// With room for the crown the Weaver crafts for a Jarl with none
					Misc(N(CityCrafts.Crown, CityCrafts.CrownsWanted(true)), N("TankardAnniversary", 1))
				}
			},
			{
				"Brewery", new[]
				{
					All("Honey", "Raspberry"),
					// The poison mead's thistle and neck tails, which a base takes few of, in the slots the rest leave
					new[] { S("Bloodbag", 7), S("Dandelion", 7), S("MushroomYellow", 7), S("Thistle", 2), S(ResourceBook.NeckTail, 1) },
					All("MeadBase*"),
					// The poison mead has the 2 slots the others leave
					new[] { S("MeadStaminaMedium", 11), S("MeadHealthMedium", 11), N(CityBrewing.PoisonMead, CityBrewing.PoisonMeadKept) },
					new[] { N("Wood", 200) },
					Misc(K("QueenBee"))
				}
			},
			{
				CityHomes.SmithName, new[]
				{
					All("CopperOre", "TinOre", "IronScrap", "IronOre", "SilverOre", "BlackMetalScrap", "CopperScrap", "Coal"),
					All("Copper", "Tin", "Bronze", "Iron", "Silver", "BlackMetal"),
					new[] { N("Wood", 400), N("FineWood", 100), N("RoundLog", 100) },
					new[] { S("DeerHide", 4), S("LeatherScraps", 4), S("TrollHide", 4), S("WolfPelt", 4), S("LoxPelt", 4), S("Needle", 4) },
					Misc(N(VikingHammers.Prefab, CityTools.HammersKept), N(VillageLife.HoePrefab, CityTools.HoesKept), N(CityTools.AxePrefab, CityTools.AxesKept), N(CityTools.PickaxePrefab, 4), PN(VillageLife.ButcherKnifePrefab, 1), PN(VillageLife.CultivatorPrefab, 1), PN(VillageLife.ScythePrefab, 1))
				}
			},
			{
				"Shop", new[]
				{
					All("Ruby", "Amber", "AmberPearl", "SilverNecklace", "Upgrader*", "SurtlingCore"),
					All("Ruby", "Amber", "AmberPearl", "SilverNecklace", "Upgrader*", "SurtlingCore"),
					All("Coins"),
					All("Coins"),
					All("Coins"),
					Misc(All("Fireworks*", "Thunderstone"))
				}
			},
			{
				CityHomes.WeaverName, new[]
				{
					All("LinenThread"),
					All("LinenThread"),
					new[] { N(CityCrafts.LoxCape, CityCrafts.Target(CityKind.Plains, CityCrafts.LoxCape)), K(CityCrafts.LinenCape), K("ArmorHarvester1"), K("ArmorHarvester2"), G(Group.Clothes) },
					All(Cap),
					All(Cap),
					Misc()
				}
			},
			{
				CityDesigns.BarracksName, new[]
				{
					new[] { G(Group.Weapons) },
					All("ArrowNeedle", "ArrowPoison", "ArrowObsidian", "ArrowIron", "ArrowSilver", "ArrowFire", "ArrowFrost", "ArrowCarapace", "ArrowCharred"),
					All("ArrowFlint", "ArrowWood", "ArrowBronze"),
					All("OnionSoup").Concat(new[] { BackupServed() }).ToArray(),
					All("CookedLoxMeat").Concat(new[] { BackupServed() }).ToArray(),
					All(CityFood.CookedDeerMeat).Concat(new[] { BackupServed() }).ToArray(),
					new[] { S("MeadStaminaMedium", BarracksMeadSlots), S("MeadHealthMedium", BarracksMeadSlots) },
					new[] { S("MeadStaminaMedium", BarracksMoreMeadSlots), S("MeadHealthMedium", BarracksMoreMeadSlots), S("OnionSoup", BarracksMoreSoupSlots) }.Concat(DvergrFood()).ToArray()
				}
			},
			{
				CityDesigns.TavernName, new[]
				{
					Served(),
					All(Tankard)
				}
			}
		};

		/// <summary>
		/// The chests that keep something else in a harbor than Roles has, by their roles' names - the Bakery's chest of
		/// feasts, with the Mistlands feasts and what's made for them alone, its chest of wood, with unbaked Misthare
		/// Supreme waiting for the ovens, and its chest of flour, with the barley for the porridge, and the Cookhouse's
		/// chest of raw fish, its pantry, with the hare meat, and its chest of wood, with the mages' eitr food (see
		/// CityMageFood). The Brewery's chest of honey has no raspberries, and its chest of mead ingredients has the blood
		/// clots and royal jelly of the major healing mead, with a stack of dandelions for the Midsummer Crowns. The Bakery's
		/// chest of lox meat for pies keeps nothing. Any other chest keeps a harbor's food and healing mead in place of a
		/// Plains city's (see InCity). The chests only a harbor's buildings have are here too (see SapChest)
		/// </summary>
		internal static readonly Dictionary<string, Kept[]> MistlandsRoles = new Dictionary<string, Kept[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{
				CityFeasts.Chest,
				new[]
				{
					N(CityFeasts.MistlandsItem, CityFeasts.MistlandsKept),
					N(CityFood.MisthareSupreme, CityFeasts.MistlandsMisthareKept),
					N(CityFood.CookedSeekerMeat, CityFeasts.MistlandsSeekerKept),
					N(CityFood.Porridge, CityFeasts.MistlandsPorridgeKept),
					N(ResourceBook.MistlandsSpice, CitySpice.Mistlands.Stockpile)
				}
			},
			{ "Bakery:1", All(FoodTrade.Barley) },
			{ "Bakery:4", new[] { N("Wood", 200), S(CityFood.UnbakedMisthare, BakeWaitSlots) } },
			{ "Bakery:6", new Kept[0] },
			{ "Cookhouse:0", All(CityFood.RawFish) },
			{ CityFood.PantryChest, new[] { S(CityFood.CookedHareMeat, PantryCookedHareSlots), S(CityFood.HareMeat, PantryHareSlots), GS(Group.Food, PantryBackupSlots) } },
			{ CityMageFood.Chest, new[] { N("Wood", 200), S(CityFood.SeekerAspic, CityMageFood.Slots), S(CityFood.Porridge, CityMageFood.Slots) } },
			{ SapChest, All(SapExtractors.Sap) },
			{ MushroomChest, new[] { N(QuestLoot.JotunPuffs, MushroomsKept), N(QuestLoot.Magecap, MushroomsKept) } },
			{ ToolChest, new[] { N(VikingGear.HookPrefab, HooksKept), N(HarborFishing.Rod, RodsKept), N(MistlandsSupplies.Bait, MistlandsSupplies.FromHaldor.Kept) } },
			{ CarapaceChest, All(HarborSales.Carapace) },
			{ "Brewery:0", new[] { S(MistlandsSupplies.Honey, 12) } },
			{ "Brewery:1", new[] { N(HarborMines.BloodClot, HarborMines.KeptOf(HarborMines.BloodClot)), N(HarborMines.RoyalJelly, HarborMines.KeptOf(HarborMines.RoyalJelly)), S("MushroomYellow", 7), S(CityCrafts.CrownIngredient, 1) } }
		};

		/// <summary>
		/// The chests that keep something else in an Ashlands city than Roles has, by their roles' names - the Bakery's
		/// chest of feasts, with the Ashlands feasts and what the Chefs make for them, its chest of flour, with the
		/// vineberries, and its chest of wood, with no dough, since its Baker bakes nothing. The Cookhouse's pantry has the
		/// volture meat, and its chest of wood the mages' eitr food (see CityMageFood). The Brewery has what the medium
		/// stamina mead takes, with a stack of dandelions for the Midsummer Crowns. The Bakery's chest of lox meat for pies
		/// keeps nothing. Any other chest keeps the city's food and healing mead in place of a Plains city's (see InCity).
		/// The chests only its buildings have are here too (see SapChest)
		/// </summary>
		internal static readonly Dictionary<string, Kept[]> AshlandsRoles = new Dictionary<string, Kept[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{
				CityFeasts.Chest,
				new[]
				{
					N(CityFeasts.AshlandsItem, CityFeasts.AshlandsKept),
					N(CityFood.CookedAsksvin, CityFeasts.AshlandsAsksvinKept),
					N(CityFood.ScorchingMedley, CityFeasts.AshlandsMedleyKept),
					N(ResourceBook.AshlandsSpice, CitySpice.Ashlands.Stockpile)
				}
			},
			{ "Bakery:1", All(CityFood.Vineberry) },
			{ "Bakery:4", new[] { N("Wood", 200) } },
			{ "Bakery:6", new Kept[0] },
			{ CityFood.PantryChest, new[] { S(CityFood.CookedVolture, PantryCookedVoltureSlots), S(CityFood.VoltureMeat, PantryVoltureSlots), GS(Group.Food, PantryBackupSlots) } },
			{ CityMageFood.Chest, new[] { N("Wood", 200), S(CityFood.BerryBroth, CityMageFood.Slots), S(CityFood.MarinatedGreens, CityMageFood.Slots) } },
			{ SapChest, new[] { N(SapExtractors.Sap, AshlandsSupplies.SapKept) } },
			{
				MushroomChest,
				new[]
				{
					N(CityFood.Fiddlehead, AshlandsSupplies.FiddleheadsKept),
					N(CityFood.SmokePuff, AshlandsSupplies.SmokePuffsKept),
					N(QuestLoot.Magecap, AshlandsSupplies.MagecapsKept),
					N(QuestLoot.JotunPuffs, AshlandsSupplies.JotunPuffsKept)
				}
			},
			{ GraustenChest, new[] { S("Stone", 20), N(ReinforcedGrausten.Material, ReinforcedGrausten.MaterialKept) } },
			{ FarmingChest, new[] { S("OnionSeeds", 6), S(CityVines.Seeds, 4), N(VillageLife.CultivatorPrefab, CityTools.AshlandsTools), N(VillageLife.ScythePrefab, CityTools.AshlandsTools), N(CityShields.Fuel, CityShields.Kept) } },
			{ CarapaceChest, All(AshlandsSupplies.AsksvinHide) },
			{ "Brewery:0", new[] { S(MistlandsSupplies.Honey, 12) } },
			{ "Brewery:1", new[] { S("MushroomYellow", 7), S(CityCrafts.CrownIngredient, 1) } }
		};

		/// <summary>
		/// The slots of a Deep North city's chests of lingonberries and of raw seal blubber that each fills at most, 10 or so
		/// days of either, so its Foragers and Hunters don't go on bringing them home for weeks ahead, and those of the
		/// cloudberries beside the lingonberries, which only its stamina mead takes
		/// </summary>
		internal const int LingonberrySlots = 8;
		internal const int MeadCloudberrySlots = 4;
		internal const int BlubberSlots = 12;

		/// <summary>
		/// The chests that keep something else in a Deep North city than Roles has, by their roles' names - the Cookhouse's
		/// chest of onions, with the poteitr and kale of its farm, its chest of onion soup, with the Meat in Bread, its
		/// pantry, with only backup food, and its chest of wood, with the mages' eitr food (see CityMageFood). The Bakery's
		/// chest of cloudberries has the lingonberries too, its chest of flour the oats, from seeds to flour, its chest of feasts
		/// the Deep North feasts and the moose meat for them, its chest of bread the cooked seal blubber, its chest of wood
		/// the oven pancakes waiting for the ovens, and its chest of lox meat for pies the raw blubber. The Brewery has what
		/// the medium stamina mead takes, with a stack of dandelions for the Midsummer Crowns. Any other chest keeps the
		/// city's food and healing mead in place of a Plains city's (see InCity). The chests only its buildings have are here
		/// too (see ToolChest)
		/// </summary>
		internal static readonly Dictionary<string, Kept[]> DeepNorthRoles = new Dictionary<string, Kept[]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "Bakery:0", new[] { S(CityFood.Lingonberry, LingonberrySlots), S(CityFood.Cloudberry, MeadCloudberrySlots) } },
			{ "Bakery:1", All(CityFood.OatFlour, CityFood.Oat, CityFood.OatSeeds) },
			{
				CityFeasts.Chest,
				new[]
				{
					N(CityFeasts.DeepNorthItem, CityFeasts.DeepNorthKept),
					N(CityFood.CookedMoose, CityFeasts.DeepNorthMooseKept),
					N(ResourceBook.DeepNorthSpice, CitySpice.DeepNorth.Stockpile)
				}
			},
			{ "Bakery:3", All(CityFood.CookedBlubber) },
			{ "Bakery:4", new[] { N("Wood", 200), S(CityFood.UnbakedPancake, BakeWaitSlots) } },
			{ CityFood.BlubberChest, new[] { S(CityFood.SealBlubber, BlubberSlots) } },
			{ "Cookhouse:0", All(CityFood.Poteitr, CityFood.Kale) },
			{ "Cookhouse:1", All(CityFood.MeatInBread) },
			{ CityFood.PantryChest, new[] { G(Group.Food) } },
			{ CityMageFood.Chest, new[] { N("Wood", 200), S(CityFood.Meatballs, CityMageFood.Slots), S(CityFood.OvenPancake, CityMageFood.Slots) } },
			{ FarmingChest, new[] { S("KaleSeeds", 4), S("PoteitrSeeds", 4), N(VillageLife.CultivatorPrefab, CityTools.DeepNorthTools), N(VillageLife.ScythePrefab, CityTools.DeepNorthTools), N(CityShields.Fuel, CityShields.Kept) } },
			{ CarapaceChest, All(DeepNorthSupplies.MooseHide, DeepNorthSupplies.MooseSinew, DeepNorthSupplies.SealPelt) },
			{ "Brewery:0", new[] { S(MistlandsSupplies.Honey, 12) } },
			{ "Brewery:1", new[] { S("MushroomYellow", 7), S(CityCrafts.CrownIngredient, 1) } }
		};

		/// <summary>
		/// What has a home in one kind of city's chests - the prefabs and prefab starts some chest names, and the groups
		/// some chest keeps
		/// </summary>
		private class Homes
		{
			public readonly HashSet<string> Named = new HashSet<string>();
			public readonly List<string> Starts = new List<string>();
			public readonly HashSet<Group> Groups = new HashSet<Group>();
		}

		/// <summary>
		/// The homes of each kind of city, by its Id, each worked out the first time it's needed. They're read and written
		/// as volatile, so a thread that sees one sees it whole
		/// </summary>
		private static readonly Homes[] homesFound = new Homes[CityKind.All.Length];

		/// <summary>
		/// Gets the roles of the chests a kind of city has its own of (see MistlandsRoles, AshlandsRoles and DeepNorthRoles)
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The roles by their names, only read, or null for a Plains city</returns>
		internal static Dictionary<string, Kept[]> OwnRoles(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(AshlandsRoles);
			}
			if (city == CityKind.DeepNorth)
			{
				return(DeepNorthRoles);
			}
			return((city == CityKind.Mistlands) ? MistlandsRoles : null);
		}

		/// <summary>
		/// Gets what has a home in a kind of city's chests
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The homes, only read</returns>
		private static Homes HomesIn(CityKind city)
		{
			int id = ((city != null) ? city.Id : CityKind.Plains.Id);
			Homes homes = System.Threading.Volatile.Read(ref homesFound[id]);
			if (homes == null)
			{
				homes = ListHomes(city);
				System.Threading.Volatile.Write(ref homesFound[id], homes);
			}
			return(homes);
		}

		/// <summary>
		/// Lists what a kind of city's chests name and group (see RoleNames), as its chests have them
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The homes</returns>
		private static Homes ListHomes(CityKind city)
		{
			Homes homes = new Homes();
			foreach (string role in RoleNames(city))
			{
				foreach (Kept kept in RoleFrom(role, city))
				{
					if (kept.Item == null)
					{
						homes.Groups.Add(kept.Group);
					}
					else if (kept.Item.EndsWith("*"))
					{
						homes.Starts.Add(kept.Item.Substring(0, kept.Item.Length - 1));
					}
					else
					{
						homes.Named.Add(kept.Item);
					}
				}
			}
			return(homes);
		}

		/// <summary>
		/// Lists the names of all the roles a kind of city's chests have - those of Roles, and those only its own buildings
		/// have too (see OwnRoles)
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The names (see RoleName)</returns>
		internal static HashSet<string> RoleNames(CityKind city)
		{
			HashSet<string> names = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
			foreach (KeyValuePair<string, Kept[][]> building in Roles)
			{
				for (int i = 0; i < building.Value.Length; i++)
				{
					names.Add(RoleName(building.Key, i));
				}
			}
			Dictionary<string, Kept[]> own = OwnRoles(city);
			if (own != null)
			{
				names.UnionWith(own.Keys);
			}
			return(names);
		}

		/// <summary>
		/// Checks whether a chest's role stores the city's backup food (see CityFood.BackupFood) - the Cookhouse's pantry
		/// and the Storage Hall's chests taking what it has no room for
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <returns>True when it does</returns>
		internal static bool StoresBackupFood(Kept[] keeps)
		{
			return(System.Array.Exists(keeps, (Kept kept) => kept.Item == null && kept.Group == Group.Food && !kept.Delivered));
		}

		/// <summary>
		/// Checks whether a chest's role takes the city's backup food delivered to it (see BackupServed)
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <returns>True when it does</returns>
		internal static bool TakesBackupFood(Kept[] keeps)
		{
			return(System.Array.Exists(keeps, (Kept kept) => kept.Item == null && kept.Group == Group.Food && kept.Delivered));
		}

		/// <summary>
		/// Checks whether some city chest keeps an item by its name
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when it does</returns>
		internal static bool HasNamedHome(string prefab, CityKind city = null)
		{
			Homes homes = HomesIn(city);
			if (homes.Named.Contains(prefab))
			{
				return(true);
			}
			foreach (string start in homes.Starts)
			{
				if (StartsWith(prefab, start, start.Length))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether some city chest keeps an item, by its name or its group - everything but what only the
		/// Storage Hall's chests for anything with no home take
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when it does</returns>
		internal static bool HasHome(Facts item, CityKind city = null)
		{
			return(HasNamedHome(item.Prefab, city) || (item.Group != Group.None && HomesIn(city).Groups.Contains(item.Group)));
		}

		/// <summary>
		/// Checks whether a kept entry names an item - its prefab, or a start of it ending in "*"
		/// </summary>
		/// <param name="kept">The entry</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>True when it does</returns>
		private static bool Names(Kept kept, string prefab)
		{
			if (kept.Item == null)
			{
				return(false);
			}
			if (IsStart(kept.Item))
			{
				return(StartsWith(prefab, kept.Item, kept.Item.Length - 1));
			}
			return(kept.Item == prefab);
		}

		/// <summary>
		/// Checks whether a kept entry's item is the start of a prefab followed by "*", naming every prefab starting with it
		/// </summary>
		/// <remarks>
		/// Looks at the last character rather than calling EndsWith, which compares by culture and is slow for something
		/// asked of every entry of every chest the vikings weigh
		/// </remarks>
		/// <param name="item">The entry's item</param>
		/// <returns>True when it is</returns>
		internal static bool IsStart(string item)
		{
			return(item.Length > 0 && item[item.Length - 1] == '*');
		}

		/// <summary>
		/// Checks whether a prefab starts with the first characters of a name, compared character by character
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <param name="start">The name</param>
		/// <param name="length">How many of the name's characters the prefab starts with</param>
		/// <returns>True when it does</returns>
		internal static bool StartsWith(string prefab, string start, int length)
		{
			return(prefab.Length >= length && string.CompareOrdinal(prefab, 0, start, 0, length) == 0);
		}

		/// <summary>
		/// Finds what of a chest's role takes an item - the entry naming it, or for an item with no named home the
		/// entry keeping its group, or for one with no home at all, an entry keeping anything
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="item">The item</param>
		/// <returns>The entry, or null when the chest doesn't keep the item</returns>
		internal static Kept KeptBy(Kept[] keeps, Facts item)
		{
			foreach (Kept kept in keeps)
			{
				if (Names(kept, item.Prefab))
				{
					return(kept);
				}
			}
			CityKind city = ((keeps.Length > 0) ? keeps[0].City : null);
			if (HasNamedHome(item.Prefab, city))
			{
				return(null);
			}
			bool home = HasHome(item, city);
			foreach (Kept kept in keeps)
			{
				if ((kept.Group != Group.None && kept.Group == item.Group) || (kept.Group == Group.Anything && !home))
				{
					return(kept);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds what of a chest's role stores an item for good (see KeptBy), its overflow included - not an entry the
		/// item only passes through on its way to another chest, or one that takes only what's delivered to it
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="item">The item</param>
		/// <returns>The entry, or null when the chest doesn't store the item</returns>
		internal static Kept StoredBy(Kept[] keeps, Facts item)
		{
			Kept kept = KeptBy(keeps, item);
			return((kept != null && !kept.Passing && !kept.Delivered) ? kept : null);
		}

		/// <summary>
		/// Checks whether what stores an item is a home for it, keeping it by its name or its group - not one of the
		/// Storage Hall's chests for everything with no home, which such items share
		/// </summary>
		/// <param name="kept">What stores it (see StoredBy), or null for nothing</param>
		/// <returns>True when it is</returns>
		internal static bool IsHome(Kept kept)
		{
			return(kept != null && kept.Group != Group.Anything);
		}

		/// <summary>
		/// Works out the most of an item a chest keeps - its count, its slots' worth, or its share of the chest's slots
		/// with the other items kept by share, and a group's, the whole chest
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="kept">The entry taking the item</param>
		/// <param name="slots">How many slots the chest has</param>
		/// <param name="maxStack">How many of the item make a stack</param>
		/// <returns>The most kept</returns>
		internal static int Limit(Kept[] keeps, Kept kept, int slots, int maxStack)
		{
			if (kept.Count > 0)
			{
				return(kept.Count);
			}
			if (kept.Slots > 0)
			{
				return(kept.Slots * Mathf.Max(1, maxStack));
			}
			if (kept.Item == null)
			{
				return(slots * Mathf.Max(1, maxStack));
			}
			int shares = 0;
			foreach (Kept other in keeps)
			{
				if (other.Item != null && other.Count == 0 && other.Slots == 0)
				{
					shares++;
				}
			}
			return(Mathf.Max(1, slots / Mathf.Max(1, shares)) * Mathf.Max(1, maxStack));
		}

		/// <summary>
		/// Works out how many of an item a chest with a role takes - none when it doesn't keep it, or keeps it only as
		/// it's delivered and it isn't, otherwise what fits on its stacks and in its empty slots, up to the most it keeps,
		/// a group kept in so many slots counting all its items' together
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="item">The item</param>
		/// <param name="slots">How many slots the chest has</param>
		/// <param name="used">How many of them hold something</param>
		/// <param name="held">How many of the item it holds</param>
		/// <param name="stackRoom">How many more its unfinished stacks of the item take</param>
		/// <param name="delivering">Whether the item is being delivered to the chest</param>
		/// <param name="groupUsed">How many of its slots hold items of the group the item is kept by</param>
		/// <returns>How many fit</returns>
		internal static int Room(Kept[] keeps, Facts item, int slots, int used, int held, int stackRoom, bool delivering = false, int groupUsed = 0)
		{
			Kept kept = KeptBy(keeps, item);
			if (kept == null || (kept.Delivered && !delivering))
			{
				return(0);
			}
			int free = (LimitsGroup(kept) ? Mathf.Min(slots - used, kept.Slots - groupUsed) : slots - used);
			int fits = stackRoom + Mathf.Max(0, free) * Mathf.Max(1, item.MaxStack);
			return(Mathf.Max(0, Mathf.Min(fits, Limit(keeps, kept, slots, item.MaxStack) - held)));
		}

		/// <summary>
		/// Checks whether an entry keeps a group in a number of slots its items share, like the pantry's backup food
		/// </summary>
		/// <param name="kept">The entry</param>
		/// <returns>True when it does</returns>
		private static bool LimitsGroup(Kept kept)
		{
			return(kept.Item == null && kept.Slots > 0);
		}

		/// <summary>
		/// Checks whether an item in a chest belongs somewhere else - it isn't kept there, or only on its way
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		internal static bool Misplaced(Kept[] keeps, Facts item)
		{
			Kept kept = KeptBy(keeps, item);
			return(kept == null || kept.Passing);
		}

		/// <summary>
		/// The wood a shop's wood chest holds below which stocking it comes ahead of the Maintenance Worker's repairs
		/// </summary>
		internal const int WoodUrgent = 20;

		/// <summary>
		/// Works out how much wood a chest keeping a set count of it, like a shop's 200, is short of
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="held">How much wood it holds</param>
		/// <param name="urgent">Set to whether it holds less than WoodUrgent</param>
		/// <returns>How much more it keeps, or 0 for a chest that's full or doesn't keep a count of wood</returns>
		internal static int WoodShort(Kept[] keeps, int held, out bool urgent)
		{
			urgent = false;
			foreach (Kept kept in keeps)
			{
				if (kept.Item == "Wood" && kept.Count > 0)
				{
					urgent = (held < WoodUrgent);
					return(Mathf.Max(0, kept.Count - held));
				}
			}
			return(0);
		}

		/// <summary>
		/// Works out how much of an item a chest keeping a set count of it, like the Bakery's lox meat, is short of
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="held">How much of it the chest holds</param>
		/// <returns>How much more it keeps, or 0 for a chest that's full or doesn't keep a count of it</returns>
		internal static int CountShort(Kept[] keeps, string item, int held)
		{
			foreach (Kept kept in keeps)
			{
				if (kept.Item == item && kept.Count > 0)
				{
					return(Mathf.Max(0, kept.Count - held));
				}
			}
			return(0);
		}

		/// <summary>
		/// Checks whether a chest keeps a set count of an item for its building's own use, like the Bakery's lox meat for
		/// the Baker's pies, which no cook takes to cook
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsCount(Kept[] keeps, string item)
		{
			return(System.Array.Exists(keeps, (Kept kept) => kept.Item == item && kept.Count > 0));
		}

		/// <summary>
		/// Checks whether a chest is one a chest keeping a set count of an item is stocked from - keeping the item by its
		/// share for good, like the Cookhouse's lox meat chest, rather than only on its way through
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool StoreOf(Kept[] keeps, string item)
		{
			foreach (Kept kept in keeps)
			{
				if (kept.Item == item && kept.Count == 0 && !kept.Passing)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a chest is one the shops' wood is fetched from - keeping wood by its share, like the Storage
		/// Hall's
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <returns>True when it is</returns>
		internal static bool WoodStore(Kept[] keeps)
		{
			return(System.Array.Exists(keeps, (Kept kept) => kept.Item == "Wood" && kept.Count == 0));
		}

		/// <summary>
		/// Names a chest's role for its ZDO
		/// </summary>
		/// <param name="building">The building's design name, as Roles has it</param>
		/// <param name="index">The chest's place among the building's</param>
		/// <returns>The role's name</returns>
		internal static string RoleName(string building, int index)
		{
			return(building + ":" + index);
		}

		/// <summary>
		/// The roles found by their names so far for each kind of city, by its Id, null for a name that names none - a
		/// chest's role is looked up for every chest the vikings weigh, many times a second, and Roles never changes.
		/// Concurrent, as the unit tests look roles up from several threads at once
		/// </summary>
		private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Kept[]>[] rolesFound = System.Array.ConvertAll(CityKind.All, (CityKind _) => new System.Collections.Concurrent.ConcurrentDictionary<string, Kept[]>());

		/// <summary>
		/// Finds a role by its name, from those found before when it has been (see ParseRole)
		/// </summary>
		/// <param name="role">The role's name (see RoleName)</param>
		/// <param name="city">The kind of city the chest is in (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>What the chest keeps, or null for no role</returns>
		internal static Kept[] RoleFrom(string role, CityKind city = null)
		{
			if (string.IsNullOrEmpty(role))
			{
				return(null);
			}
			System.Collections.Concurrent.ConcurrentDictionary<string, Kept[]> found = rolesFound[(city != null) ? city.Id : CityKind.Plains.Id];
			if (!found.TryGetValue(role, out Kept[] keeps))
			{
				keeps = ParseRole(role);
				// Every caller gets the first one added, since an entry is told from the others by being the same one
				keeps = found.GetOrAdd(role, ((OwnRoles(city) != null) ? InCity(role, keeps, city) : keeps));
			}
			return(keeps);
		}

		/// <summary>
		/// Works out what a chest keeps in a kind of city but the Plains' - its own there (see OwnRoles), or what a Plains
		/// city's does with the other city's food in place of the Plains city's (see CityFood.InPlaceOf), without the
		/// cloudberries served, which no one there has in their diet, and in a harbor without the Misthare Supreme, which
		/// only the chest of feasts keeps there
		/// </summary>
		/// <param name="role">The role's name (see RoleName)</param>
		/// <param name="keeps">What it keeps in a Plains city, or null when a Plains city has no such chest</param>
		/// <param name="city">The kind of city</param>
		/// <returns>What it keeps, marked as that city's, or null when it has no such chest either</returns>
		private static Kept[] InCity(string role, Kept[] keeps, CityKind city)
		{
			if (OwnRoles(city).TryGetValue(role, out Kept[] own))
			{
				return(System.Array.ConvertAll(own, (Kept entry) => entry.For(city)));
			}
			if (keeps == null)
			{
				return(null);
			}
			List<Kept> kept = new List<Kept>();
			foreach (Kept entry in keeps)
			{
				bool served = (entry.Item == CityFood.Cloudberry && entry.Count == ServedCloudberries);
				bool forFeasts = (city == CityKind.Mistlands && entry.Item == CityFood.MisthareSupreme);
				string item = CityFood.InPlaceOf(entry.Item, city);
				if (forFeasts || served || (entry.Item != null && item == null))
				{
					continue;
				}
				Kept copy = entry.For(city);
				copy.Item = item;
				kept.Add(copy);
			}
			return(kept.ToArray());
		}

		/// <summary>
		/// Works out a role from its name - the building's design and the chest's place among its chests
		/// </summary>
		/// <param name="role">The role's name (see RoleName)</param>
		/// <returns>What the chest keeps, or null for no role</returns>
		private static Kept[] ParseRole(string role)
		{
			int colon = (string.IsNullOrEmpty(role) ? -1 : role.LastIndexOf(':'));
			if (colon < 0 || !int.TryParse(role.Substring(colon + 1), out int index) || !Roles.TryGetValue(role.Substring(0, colon), out Kept[][] chests) || index < 0 || index >= chests.Length)
			{
				return(null);
			}
			return(chests[index]);
		}

		/// <summary>
		/// Finds what a chest keeps, when it's one of a city's with a role
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>What it keeps, or null</returns>
		internal static Kept[] KeepsOf(Container chest)
		{
			ZNetView view = chest.m_nview;
			return((view != null && view.IsValid()) ? RoleFrom(view.GetZDO().GetString(RoleKey), CityKind.BaseOf(view.GetZDO())) : null);
		}

		/// <summary>
		/// Reads the kind of city a chest was built with
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>The kind, one of CityKind.All, the Plains city for a chest no city was built with</returns>
		internal static CityKind CityOf(Container chest)
		{
			ZNetView view = chest.m_nview;
			return(CityKind.BaseOf((view != null && view.IsValid()) ? view.GetZDO() : null));
		}

		/// <summary>
		/// Reads the name of a city chest's role (see RoleName)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>Its role's name, or "" for none</returns>
		internal static string RoleNameOf(Container chest)
		{
			ZNetView view = chest.m_nview;
			return((view != null && view.IsValid()) ? view.GetZDO().GetString(RoleKey) : "");
		}

		/// <summary>
		/// Checks whether a chest is one a city was built with
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		internal static bool CityBuilt(Container chest)
		{
			ZNetView view = chest.m_nview;
			return(view != null && view.IsValid() && view.GetZDO().GetBool(BuiltKey));
		}

		/// <summary>
		/// Marks a chest as one a city was built with (see BuiltKey) and with the city's kind, and one that takes a role
		/// with what it's for, what it keeps and whether it's the city's treasury
		/// </summary>
		/// <param name="zdo">The chest's ZDO, owned by this client</param>
		/// <param name="stock">What the design gives the chest, or null for one that takes no role</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		internal static void Mark(ZDO zdo, CityStock.Chest stock, CityKind city)
		{
			zdo.Set(BuiltKey, true);
			city.Note(zdo);
			if (stock == null)
			{
				return;
			}
			zdo.Set(CityStock.RoleKey, stock.Label);
			if (stock.Role != null)
			{
				zdo.Set(RoleKey, stock.Role);
			}
			if (stock.Treasury)
			{
				zdo.Set(CityPlayerHouse.TreasuryKey, true);
			}
		}

		/// <summary>
		/// Finds the piece of a city's designs that a piece standing in the city is, the nearest of its prefab within
		/// VillageRecords.MatchReach
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="at">Where it stands, from the city's anchor across the ground and from the city's level in
		/// height</param>
		/// <param name="found">Set to the design's piece</param>
		/// <returns>False when the designs have none there</returns>
		internal static bool ItemAt(CityPlan plan, string prefab, Vector3 at, out CityPlan.Item found)
		{
			found = default(CityPlan.Item);
			bool any = false;
			float nearest = VillageRecords.MatchReach;
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind != CityPlan.ItemKind.Piece || item.Part.Prefab != prefab)
				{
					continue;
				}
				float distance = Vector3.Distance(item.Position, at);
				if (distance <= nearest)
				{
					found = item;
					nearest = distance;
					any = true;
				}
			}
			return(any);
		}

		/// <summary>
		/// Marks a chest of a city's just built back the way the city built it - with its role, as the treasury's when
		/// it's one of the Shop's coin chests (see Mark), and as the Player House's when it's one of its chests, until the
		/// house is sold - but leaves it empty
		/// </summary>
		/// <param name="instance">The piece just built back, owned by this client</param>
		/// <param name="village">Its village</param>
		/// <returns>True when it was a chest the city was built with</returns>
		public static bool Restore(GameObject instance, Village village)
		{
			if (village == null || !village.IsCity() || village.Zdo == null || instance.GetComponent<Container>() == null)
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			ZNetView view = instance.GetComponent<ZNetView>();
			if (plan == null || view == null || view.GetZDO() == null)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector3 origin = new Vector3(anchor.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z);
			if (!ItemAt(plan, Utils.GetPrefabName(instance), instance.transform.position - origin, out CityPlan.Item item))
			{
				return(false);
			}
			Mark(view.GetZDO(), item.Stock, CityKind.BaseOf(village));
			if (CityPlayerHouse.Has(plan, item) && !CityPlayerHouse.IsSold(village))
			{
				CityPlayerHouse.Mark(instance, view.GetZDO());
			}
			return(true);
		}

		/// <summary>
		/// Finds the city whose missing chest the local player builds back by placing a piece (see RebuildGhosts)
		/// </summary>
		/// <param name="prefab">The piece's prefab</param>
		/// <param name="at">Where it's about to be placed</param>
		/// <returns>The city, or null when it isn't a chest or none of a city's is missing there</returns>
		public static Village MissingFrom(GameObject prefab, Vector3 at)
		{
			if (prefab.GetComponent<Container>() == null)
			{
				return(null);
			}
			int hash = prefab.name.GetStableHashCode();
			foreach (Village village in Village.Loaded())
			{
				if (village.IsCity() && village.Zdo != null && VillageRecords.Find(village, (PieceRecord record) => record.Prefab == hash && Vector3.Distance(record.Position, at) <= VillageRecords.MatchReach).Exists((PieceRecord record) => !VillageRecords.StandsAt(record)))
				{
					return(village);
				}
			}
			return(null);
		}

		/// <summary>
		/// Makes a chest the local player has just built back the city's own, marked as the city built it (see Restore) and
		/// as built by no player, so it's kept from players the city doesn't welcome like its other chests (see
		/// ViewOnlyChests)
		/// </summary>
		/// <param name="village">The city whose chest was missing there (see MissingFrom)</param>
		/// <param name="prefab">The chest's prefab</param>
		/// <param name="at">Where it was placed</param>
		public static void NotePlaced(Village village, GameObject prefab, Vector3 at)
		{
			int hash = prefab.name.GetStableHashCode();
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(at, VillageRecords.MatchReach, zdos);
			ZDO zdo = zdos.Find((ZDO near) => near.GetPrefab() == hash && near.IsOwner() && Vector3.Distance(near.GetPosition(), at) <= VillageRecords.MatchReach);
			ZNetView view = ((zdo != null) ? ZNetScene.instance.FindInstance(zdo) : null);
			if (view == null || !Restore(view.gameObject, village))
			{
				return;
			}
			VillageRecords.MarkBuilt(view.gameObject);
			zdo.Set(ZDOVars.s_creator, 0L);
			zdo.Set(ZDOVars.s_creatorIndex, -1);
			Piece piece = view.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_creator = 0L;
				piece.m_creatorPlatformUserIDIndex = -1;
			}
			Plugin.Log.LogInfo("You built back the " + prefab.name + " at " + Coords.Of(at, "F1") + " of the city at " + Coords.Of(village.Farm));
		}

		/// <summary>
		/// Reads what decides where an item goes
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>Its facts</returns>
		internal static Facts FactsOf(ItemDrop.ItemData item)
		{
			Group group = Group.None;
			switch (item.m_shared.m_itemType)
			{
				case ItemDrop.ItemData.ItemType.OneHandedWeapon:
				case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
				case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
				case ItemDrop.ItemData.ItemType.Bow:
				case ItemDrop.ItemData.ItemType.Shield:
				case ItemDrop.ItemData.ItemType.Trinket:
					group = Group.Weapons;
					break;
				case ItemDrop.ItemData.ItemType.Helmet:
				case ItemDrop.ItemData.ItemType.Chest:
				case ItemDrop.ItemData.ItemType.Legs:
				case ItemDrop.ItemData.ItemType.Shoulder:
				case ItemDrop.ItemData.ItemType.Utility:
					group = Group.Clothes;
					break;
				case ItemDrop.ItemData.ItemType.Consumable:
					group = (VikingFood.IsFood(item) ? Group.Food : Group.None);
					break;
			}
			return(new Facts { Prefab = ((item.m_dropPrefab != null) ? PrefabNames.Of(item.m_dropPrefab) : item.m_shared.m_name), Group = group, MaxStack = Mathf.Max(1, item.m_shared.m_maxStackSize) });
		}

		/// <summary>
		/// Works out how many of an item a chest with a role takes (see Room)
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item</param>
		/// <param name="delivering">Whether the item is being delivered to the chest</param>
		/// <returns>How many fit</returns>
		internal static int RoomIn(Kept[] keeps, Container chest, ItemDrop.ItemData item, bool delivering = false)
		{
			Facts facts = FactsOf(item);
			// A chest that doesn't keep the item has no room for it, so its contents aren't looked through
			Kept kept = KeptBy(keeps, facts);
			if (kept == null || (kept.Delivered && !delivering))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			string prefab = ((item.m_dropPrefab != null) ? PrefabNames.Of(item.m_dropPrefab) : null);
			int held = 0;
			int stackRoom = 0;
			int groupUsed = 0;
			foreach (ItemDrop.ItemData stored in store.GetAllItems())
			{
				groupUsed += ((LimitsGroup(kept) && KeptBy(keeps, FactsOf(stored)) == kept) ? 1 : 0);
				if (StackMerge.SameStack(stored, item))
				{
					held += stored.m_stack;
					stackRoom += Mathf.Max(0, facts.MaxStack - stored.m_stack);
				}
				else if (prefab != null && stored.m_dropPrefab != null && PrefabNames.Of(stored.m_dropPrefab) == prefab)
				{
					held += stored.m_stack;
				}
			}
			return(Room(keeps, facts, store.m_width * store.m_height, store.m_inventory.Count, held, stackRoom, delivering, groupUsed));
		}

		/// <summary>
		/// Counts how many of an item a chest holds, by its prefab, leaving out what's carried for something
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>How many</returns>
		internal static int Held(Container chest, string prefab)
		{
			int count = 0;
			foreach (ItemDrop.ItemData stored in chest.GetInventory().GetAllItems())
			{
				if (stored.m_dropPrefab != null && PrefabNames.Of(stored.m_dropPrefab) == prefab && !VikingItems.IsCarried(stored))
				{
					count += stored.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Checks whether a chest with a role keeps an item only once its main chests are full - as overflow, or only on
		/// its way to the chest it belongs in
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		internal static bool RanksLast(Kept[] keeps, ItemDrop.ItemData item)
		{
			Kept kept = KeptBy(keeps, FactsOf(item));
			return(kept != null && (kept.Overflow || kept.Passing));
		}

		/// <summary>
		/// Describes what a chest keeps and how much of it, for its hover in debug mode
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="chest">The chest</param>
		/// <returns>The words, a line per thing kept</returns>
		internal static string Describe(Kept[] keeps, Container chest)
		{
			Inventory store = chest.GetInventory();
			int slots = store.m_width * store.m_height;
			List<string> lines = new List<string>();
			foreach (Kept kept in keeps)
			{
				if (kept.Item == null)
				{
					lines.Add("keeps " + ((kept.Group == Group.Anything) ? "anything with no home" : kept.Group.ToString().ToLowerInvariant()) + (kept.Delivered ? ", delivered while food is low" : (kept.Overflow ? ", past its main chest" : "")));
					continue;
				}
				int held = 0;
				int maxStack = 1;
				foreach (ItemDrop.ItemData stored in store.GetAllItems())
				{
					if (stored.m_dropPrefab != null && Names(kept, PrefabNames.Of(stored.m_dropPrefab)))
					{
						held += stored.m_stack;
						maxStack = Mathf.Max(maxStack, stored.m_shared.m_maxStackSize);
					}
				}
				GameObject prefab = ((ObjectDB.instance != null && !kept.Item.EndsWith("*")) ? ObjectDB.instance.GetItemPrefab(kept.Item) : null);
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				if (drop != null)
				{
					maxStack = Mathf.Max(1, drop.m_itemData.m_shared.m_maxStackSize);
				}
				lines.Add("keeps " + kept.Item + " " + held + "/" + Limit(keeps, kept, slots, maxStack) + (kept.Overflow ? " (overflow)" : ""));
			}
			return(string.Join("\n", lines));
		}
	}
}
