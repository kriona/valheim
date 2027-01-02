using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's chests keep and how much of it (see CityChests)
	/// </summary>
	public class CityChestsTests
	{
		/// <summary>
		/// Makes the facts of an item
		/// </summary>
		/// <param name="prefab">Its prefab</param>
		/// <param name="group">Its group</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <returns>The facts</returns>
		private static CityChests.Facts Item(string prefab, CityChests.Group group = CityChests.Group.None, int maxStack = 50)
		{
			return(new CityChests.Facts { Prefab = prefab, Group = group, MaxStack = maxStack });
		}

		/// <summary>
		/// Checks that the Shop's coin chests, the city's treasury, are reinforced chests, whose 24 slots
		/// CityTreasury.CoinChestHolds counts on, and that only they are its treasury
		/// </summary>
		[Fact]
		public void KeepsCoinsInReinforcedChests()
		{
			VillageBlueprints.Design design = CityLayoutTests.Design(CityTreasury.Building);
			Dictionary<VillageBlueprints.Part, CityStock.Chest> chests = CityStock.ChestsOf(design);
			foreach (KeyValuePair<VillageBlueprints.Part, CityStock.Chest> chest in chests)
			{
				bool coins = System.Array.Exists(CityTreasury.CoinChests, (int index) => chest.Value.Role == CityChests.RoleName(CityTreasury.Building, index));
				Assert.True(!coins || chest.Key.Prefab == "piece_chest");
				Assert.Equal(coins, chest.Value.Treasury);
			}
			Assert.Equal(CityTreasury.CoinChests.Length, new List<CityStock.Chest>(chests.Values).FindAll((CityStock.Chest chest) => chest.Treasury).Count);
		}

		/// <summary>
		/// Checks that each chest a city is built with is found again by its prefab and where it stands, as one built back
		/// is, a few centimeters off - with its role, the Shop's 3 coin chests as the treasury and the Player House's as
		/// the house's
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void FindsChestsBuiltBack(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			int roles = 0;
			int treasury = 0;
			int playerHouse = 0;
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind != CityPlan.ItemKind.Piece || !item.Part.Prefab.StartsWith("piece_chest"))
				{
					continue;
				}
				Assert.True(CityChests.ItemAt(plan, item.Part.Prefab, item.Position + new Vector3(0.02f, -0.02f, 0.02f), out CityPlan.Item found));
				Assert.Equal(item.Position, found.Position);
				Assert.Equal(item.Building, found.Building);
				Assert.Same(item.Stock, found.Stock);
				roles += ((found.Stock != null && found.Stock.Role != null) ? 1 : 0);
				treasury += ((found.Stock != null && found.Stock.Treasury) ? 1 : 0);
				playerHouse += (CityPlayerHouse.Has(plan, found) ? 1 : 0);
			}
			Assert.True(roles > 0);
			Assert.Equal(CityTreasury.CoinChests.Length, treasury);
			Assert.True(playerHouse > 0);
		}

		/// <summary>
		/// Checks that a chest standing where the city was built with none, or with one of another kind, isn't found
		/// </summary>
		[Fact]
		public void FindsNoChestElsewhere()
		{
			CityPlan plan = CityPlanTests.Make(1);
			CityPlan.Item coins = plan.Items.Find((CityPlan.Item item) => item.Stock != null && item.Stock.Treasury);
			Assert.False(CityChests.ItemAt(plan, "piece_chest_wood", coins.Position, out CityPlan.Item _));
			Assert.False(CityChests.ItemAt(plan, coins.Part.Prefab, coins.Position + new Vector3(0.6f, 0f, 0f), out CityPlan.Item _));
		}

		/// <summary>
		/// Checks that each building's blueprint has a chest for every one of its roles, each of those chests gets its role,
		/// and every chest's starting items are among what it keeps - chests past its roles keeping no role and starting
		/// empty
		/// </summary>
		/// <param name="name">The design's file name</param>
		[Theory]
		[InlineData("Bakery")]
		[InlineData("Cookhouse")]
		[InlineData("Farmhouse")]
		[InlineData("Storage_Hall")]
		[InlineData("Jarl")]
		[InlineData("Barracks")]
		[InlineData("Brewery")]
		[InlineData("Shop")]
		[InlineData("Smithy")]
		[InlineData("Tavern")]
		[InlineData("Weaver")]
		public void FitsRolesToBlueprints(string name)
		{
			VillageBlueprints.Design design = CityLayoutTests.Design(name);
			Dictionary<VillageBlueprints.Part, CityStock.Chest> chests = CityStock.ChestsOf(design);
			Assert.True(CityChests.Roles[name].Length <= chests.Count, name + " has " + chests.Count + " chests for " + CityChests.Roles[name].Length + " roles");
			Assert.True(CityStock.Buildings[name].Length <= chests.Count);
			Assert.Equal(CityChests.Roles[name].Length, new List<CityStock.Chest>(chests.Values).FindAll((CityStock.Chest chest) => chest.Role != null).Count);
			foreach (CityStock.Chest chest in chests.Values)
			{
				if (chest.Role == null)
				{
					Assert.Empty(chest.Entries);
					continue;
				}
				CityChests.Kept[] keeps = CityChests.RoleFrom(chest.Role);
				Assert.NotNull(keeps);
				foreach (CityStock.Entry entry in chest.Entries)
				{
					Assert.True(CityChests.KeptBy(keeps, Item(entry.Item)) != null, chest.Label + " doesn't keep " + entry.Item);
				}
			}
		}

		/// <summary>
		/// Checks that a cook reaches every chest with a role in its own building from any of its stations, so it can make
		/// meals from them while its food cooks
		/// </summary>
		/// <param name="name">The design's file name</param>
		/// <param name="station">The prefab of the stations its cook uses</param>
		[Theory]
		[InlineData("Bakery", "piece_oven")]
		[InlineData("Cookhouse", "piece_cookingstation_iron")]
		public void KeepsCooksInReachOfChests(string name, string station)
		{
			VillageBlueprints.Design design = CityLayoutTests.Design(name);
			List<VillageBlueprints.Part> stations = design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == station);
			Assert.NotEmpty(stations);
			foreach (KeyValuePair<VillageBlueprints.Part, CityStock.Chest> chest in CityStock.ChestsOf(design))
			{
				if (chest.Value.Role == null)
				{
					continue;
				}
				foreach (VillageBlueprints.Part from in stations)
				{
					float distance = Vector3.Distance(chest.Key.Position, from.Position);
					Assert.True(distance <= VillageLife.CookChestReach, chest.Value.Label + " is " + distance + "m from the station at " + from.Position);
				}
			}
		}

		/// <summary>
		/// Checks that the Player House's chests take no role
		/// </summary>
		[Fact]
		public void LeavesPlayerHouseOut()
		{
			Assert.Empty(CityStock.ChestsOf(CityLayoutTests.Design("Player_House")));
		}

		/// <summary>
		/// Checks that an item named by a chest goes only to chests naming it, one without a named home to its group's
		/// chest, and anything else to the chests for what has no home
		/// </summary>
		[Fact]
		public void SendsItemsHome()
		{
			CityChests.Kept[] cloudberries = CityChests.RoleFrom("Bakery:0");
			CityChests.Kept[] weapons = CityChests.RoleFrom(CityDesigns.BarracksName + ":0");
			CityChests.Kept[] clothes = CityChests.RoleFrom(CityHomes.WeaverName + ":2");
			CityChests.Kept[] anything = CityChests.RoleFrom("Storage_Hall:10");
			CityChests.Kept[] trophies = CityChests.RoleFrom("Storage_Hall:6");
			Assert.NotNull(CityChests.KeptBy(cloudberries, Item("Cloudberry")));
			Assert.Null(CityChests.KeptBy(cloudberries, Item("Stone")));
			Assert.Null(CityChests.KeptBy(anything, Item("Stone")));
			Assert.NotNull(CityChests.KeptBy(trophies, Item("TrophyLox")));
			Assert.Null(CityChests.KeptBy(anything, Item("TrophyLox")));
			Assert.NotNull(CityChests.KeptBy(weapons, Item("SwordIron", CityChests.Group.Weapons, 1)));
			Assert.Null(CityChests.KeptBy(anything, Item("SwordIron", CityChests.Group.Weapons, 1)));
			Assert.NotNull(CityChests.KeptBy(clothes, Item("ArmorIronChest", CityChests.Group.Clothes, 1)));
			// The Celebratory Cap is named by the Weaver Shop's cap chests, so it's no spare clothing
			Assert.Null(CityChests.KeptBy(clothes, Item("HelmetCelebration", CityChests.Group.Clothes, 1)));
			Assert.NotNull(CityChests.KeptBy(anything, Item("SomethingNew")));
			Assert.False(CityChests.HasHome(Item("SomethingNew")));
			Assert.True(CityChests.HasHome(Item("MeadBaseFrostResist")));
		}

		/// <summary>
		/// Checks that what a chest keeps by name or group, its overflow included, counts as stored at home there, that an
		/// item with no home is stored but not at home, and that a chest an item only passes through or is delivered to
		/// doesn't store it
		/// </summary>
		/// <param name="role">The chest's role</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="group">The item's group, as a CityChests.Group</param>
		/// <param name="stored">Whether the chest stores it</param>
		/// <param name="home">Whether that's its home</param>
		[Theory]
		[InlineData("Storage_Hall:2", "Feathers", (int)CityChests.Group.None, true, true)]
		[InlineData("Storage_Hall:8", "Feathers", (int)CityChests.Group.None, true, true)]
		[InlineData("Storage_Hall:6", "TrophyLox", (int)CityChests.Group.None, true, true)]
		[InlineData("Smithy:3", "LoxPelt", (int)CityChests.Group.None, true, true)]
		[InlineData("Farmhouse:9", "LoxPelt", (int)CityChests.Group.None, false, false)]
		[InlineData("Barracks:0", "SwordIron", (int)CityChests.Group.Weapons, true, true)]
		[InlineData("Barracks:3", "Sausages", (int)CityChests.Group.Food, false, false)]
		[InlineData("Storage_Hall:10", "SomethingNew", (int)CityChests.Group.None, true, false)]
		[InlineData("Storage_Hall:10", "Feathers", (int)CityChests.Group.None, false, false)]
		public void StoresThingsAtHome(string role, string prefab, int group, bool stored, bool home)
		{
			CityChests.Kept[] keeps = CityChests.RoleFrom(role);
			Assert.NotNull(keeps);
			CityChests.Kept kept = CityChests.StoredBy(keeps, Item(prefab, (CityChests.Group)group));
			Assert.Equal(stored, kept != null);
			Assert.Equal(home, CityChests.IsHome(kept));
		}

		/// <summary>
		/// Checks that a city's chests of feathers and lox pelts have room for more once they hold 2 stacks, and none once
		/// they hold all they keep
		/// </summary>
		[Fact]
		public void KeepsMoreThanAVillagesStacks()
		{
			CityChests.Kept[] feathers = CityChests.RoleFrom("Storage_Hall:2");
			CityChests.Kept[] hides = CityChests.RoleFrom("Smithy:3");
			Assert.Equal(22 * 50, CityChests.Room(feathers, Item("Feathers"), 24, 2, 100, 0));
			Assert.Equal(0, CityChests.Room(feathers, Item("Feathers"), 24, 24, 1200, 0));
			Assert.Equal(2 * 50, CityChests.Room(hides, Item("LoxPelt"), 24, 2, 100, 0));
			Assert.Equal(0, CityChests.Room(hides, Item("LoxPelt"), 24, 4, 200, 0));
		}

		/// <summary>
		/// Checks that one of the Storage Hall's chests, while empty, takes all of any gift a city's Dvergr envoy hands over
		/// </summary>
		[Fact]
		public void StorageHallTakesTheEnvoysGift()
		{
			foreach (Envoy.Gift gift in Envoy.GiftsFrom(false))
			{
				Assert.True(System.Array.Exists(CityChests.Roles["Storage_Hall"], (CityChests.Kept[] keeps) => CityChests.Room(keeps, Item(gift.Prefab), 24, 0, 0, 0) >= gift.Max), gift.Prefab);
			}
		}

		/// <summary>
		/// Checks that the city's backup food goes to the Cookhouse's pantry, to the Storage Hall's chests only past it,
		/// and to the households' food chests only as it's delivered, and that a food kept by name never goes there
		/// </summary>
		[Fact]
		public void StoresBackupFoodInThePantry()
		{
			CityChests.Kept[] pantry = CityChests.RoleFrom("Cookhouse:2");
			CityChests.Kept[] anything = CityChests.RoleFrom("Storage_Hall:10");
			CityChests.Kept[] barracks = CityChests.RoleFrom(CityDesigns.BarracksName + ":3");
			CityChests.Kept[] tavern = CityChests.RoleFrom("Tavern:0");
			CityChests.Facts sausages = Item("Sausages", CityChests.Group.Food, 20);
			Assert.True(CityChests.HasHome(sausages));
			Assert.NotNull(CityChests.KeptBy(pantry, sausages));
			Assert.False(CityChests.KeptBy(pantry, sausages).Overflow);
			Assert.True(CityChests.KeptBy(anything, sausages).Overflow);
			Assert.Equal(CityChests.PantryBackupSlots * 20, CityChests.Room(pantry, sausages, 32, 0, 0, 0));
			Assert.True(CityChests.StoresBackupFood(pantry));
			Assert.True(CityChests.StoresBackupFood(anything));
			Assert.False(CityChests.StoresBackupFood(barracks));
			foreach (CityChests.Kept[] served in new[] { barracks, tavern })
			{
				Assert.True(CityChests.TakesBackupFood(served));
				Assert.Equal(0, CityChests.Room(served, sausages, 24, 0, 0, 0));
				Assert.True(CityChests.Room(served, sausages, 24, 0, 0, 0, true) > 0);
			}
			Assert.Null(CityChests.KeptBy(pantry, Item("Bread", CityChests.Group.Food, 20)));
			Assert.NotNull(CityChests.KeptBy(anything, Item("SomethingNew")));
		}

		/// <summary>
		/// Checks that a harbor's Cookhouse keeps 100 jotun puffs and 100 magecaps for the cooks, rather than to eat as
		/// backup food
		/// </summary>
		[Fact]
		public void KeepsMushroomsForTheCooks()
		{
			foreach (string mushroom in new[] { QuestLoot.JotunPuffs, QuestLoot.Magecap })
			{
				Assert.Equal(100, CityChests.Room(CityChests.RoleFrom(CityChests.MushroomChest, CityKind.Mistlands), Item(mushroom, CityChests.Group.Food, 50), 24, 0, 0, 0));
				Assert.False(CityFood.BackupFood(mushroom, CityKind.Mistlands));
			}
		}

		/// <summary>
		/// Checks that each item a harbor has its own chest for goes in that chest and no other, and that a Plains city has
		/// none of those chests, keeping such an item with everything that has no home
		/// </summary>
		/// <param name="role">The chest's role</param>
		/// <param name="prefab">The item</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="most">How many the chest keeps</param>
		[Theory]
		[InlineData(CityChests.SapChest, SapExtractors.Sap, 50, 1200)]
		[InlineData(CityChests.CarapaceChest, HarborSales.Carapace, 50, 1200)]
		[InlineData(CityChests.MushroomChest, QuestLoot.JotunPuffs, 50, 100)]
		[InlineData(CityChests.ToolChest, Kriona.Vikings.VikingGear.HookPrefab, 1, 16)]
		[InlineData(CityChests.ToolChest, HarborFishing.Rod, 1, 2)]
		[InlineData(CityChests.ToolChest, MistlandsSupplies.Bait, 100, 200)]
		public void HarborsHaveTheirOwnChests(string role, string prefab, int maxStack, int most)
		{
			CityChests.Facts item = Item(prefab, CityChests.Group.None, maxStack);
			Assert.Equal(most, CityChests.Room(CityChests.RoleFrom(role, CityKind.Mistlands), item, 24, 0, 0, 0));
			foreach (string other in CityChests.RoleNames(CityKind.Mistlands))
			{
				Assert.True(other == role || CityChests.KeptBy(CityChests.RoleFrom(other, CityKind.Mistlands), item) == null, other + " keeps " + prefab);
			}
			Assert.Null(CityChests.RoleFrom(role));
			Assert.DoesNotContain(role, CityChests.RoleNames(CityKind.Plains));
			Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom("Storage_Hall:10"), item));
		}

		/// <summary>
		/// Checks that the pantry's shares fill its 32 slots - 320 cooked deer meat, 200 raw and 6 slots of backup food
		/// between all of it, whatever else the chest has free - and that the raw meat past its share waits in the Storage
		/// Hall
		/// </summary>
		[Fact]
		public void SharesOutThePantry()
		{
			CityChests.Kept[] pantry = CityChests.RoleFrom("Cookhouse:2");
			CityChests.Facts cooked = Item(CityFood.CookedDeerMeat, CityChests.Group.Food, 20);
			CityChests.Facts raw = Item(CityFood.DeerMeat, CityChests.Group.None, 20);
			CityChests.Facts sausages = Item("Sausages", CityChests.Group.Food, 20);
			Assert.Equal(32, CityChests.PantryCookedDeerSlots + CityChests.PantryDeerSlots + CityChests.PantryBackupSlots);
			Assert.Equal(320, CityChests.Room(pantry, cooked, 32, 0, 0, 0));
			Assert.Equal(200, CityChests.Room(pantry, raw, 32, 0, 0, 0));
			// 4 slots of other backup food leave 2 for the sausages, and 6 leave only what fits on their own stacks
			Assert.Equal(2 * 20, CityChests.Room(pantry, sausages, 32, 4, 0, 0, false, 4));
			Assert.Equal(5, CityChests.Room(pantry, sausages, 32, 6, 15, 5, false, 6));
			// A chest fuller than its shares takes only what its free slots hold
			Assert.Equal(20, CityChests.Room(pantry, sausages, 32, 31, 0, 0, false, 0));
			CityChests.Kept[] anything = CityChests.RoleFrom("Storage_Hall:10");
			Assert.True(CityChests.Room(anything, raw, 24, 0, 0, 0) > 0);
			Assert.True(CityChests.Misplaced(anything, raw));
			Assert.Null(CityChests.KeptBy(anything, cooked));
		}

		/// <summary>
		/// Checks that a building's chests whose shares are worked out from 32 slots are black metal in its blueprint
		/// </summary>
		/// <param name="name">The design's file name</param>
		/// <param name="labels">The chests' roles that are black metal</param>
		[Theory]
		[InlineData("Cookhouse", new[] { 1, 2, 4 })]
		[InlineData("Bakery", new[] { 2 })]
		[InlineData("Tavern", new[] { 1 })]
		public void BigStoresAreBlackMetal(string name, int[] labels)
		{
			Dictionary<VillageBlueprints.Part, CityStock.Chest> chests = CityStock.ChestsOf(CityLayoutTests.Design(name));
			foreach (int index in labels)
			{
				KeyValuePair<VillageBlueprints.Part, CityStock.Chest> chest = Assert.Single(chests, (KeyValuePair<VillageBlueprints.Part, CityStock.Chest> found) => found.Value.Role == CityChests.RoleName(name, index));
				Assert.Equal("piece_chest_blackmetal", chest.Key.Prefab);
			}
		}

		/// <summary>
		/// Checks that an entry ending in "*" names every prefab starting with what comes before it, the bare start
		/// included, and no prefab shorter than it, differing in case or only starting partway in
		/// </summary>
		[Fact]
		public void NamesPrefabsByTheirStart()
		{
			Assert.True(CityChests.IsStart("Trophy*"));
			Assert.True(CityChests.IsStart("*"));
			Assert.False(CityChests.IsStart("Trophy"));
			Assert.False(CityChests.IsStart(""));
			Assert.True(CityChests.StartsWith("TrophyLox", "Trophy*", 6));
			Assert.True(CityChests.StartsWith("Trophy", "Trophy*", 6));
			Assert.True(CityChests.StartsWith("Stone", "*", 0));
			Assert.False(CityChests.StartsWith("Troph", "Trophy*", 6));
			Assert.False(CityChests.StartsWith("trophyLox", "Trophy*", 6));
			Assert.False(CityChests.StartsWith("LoxTrophy", "Trophy*", 6));
			CityChests.Kept[] trophies = CityChests.RoleFrom("Storage_Hall:6");
			Assert.NotNull(CityChests.KeptBy(trophies, Item("Trophy")));
			Assert.Null(CityChests.KeptBy(trophies, Item("Troph")));
			Assert.True(CityChests.HasNamedHome("MeadBase"));
			Assert.False(CityChests.HasNamedHome("MeadBas"));
			Assert.False(CityChests.HasNamedHome("meadBaseFrostResist"));
		}

		/// <summary>
		/// Checks the most a chest keeps - a count, slots' worth, a share of the chest, or the whole chest for a group
		/// </summary>
		[Fact]
		public void LimitsWhatsKept()
		{
			CityChests.Kept[] honey = CityChests.RoleFrom("Brewery:0");
			Assert.Equal(12 * 50, CityChests.Limit(honey, CityChests.KeptBy(honey, Item("Honey")), 24, 50));
			CityChests.Kept[] wood = CityChests.RoleFrom("Bakery:4");
			Assert.Equal(200, CityChests.Limit(wood, CityChests.KeptBy(wood, Item("Wood")), 24, 50));
			CityChests.Kept[] pelts = CityChests.RoleFrom(CityHomes.SmithName + ":3");
			Assert.Equal(4 * 50, CityChests.Limit(pelts, CityChests.KeptBy(pelts, Item("WolfPelt")), 24, 50));
			CityChests.Kept[] weapons = CityChests.RoleFrom(CityDesigns.BarracksName + ":0");
			Assert.Equal(24, CityChests.Limit(weapons, CityChests.KeptBy(weapons, Item("SwordIron", CityChests.Group.Weapons, 1)), 24, 1));
		}

		/// <summary>
		/// Checks that the Brewery keeps the poison resistance mead and its ingredients in the chest the Brewer puts its
		/// meads in and the one beside it, whose slots all fit in a reinforced chest, and delivers none of the mead
		/// </summary>
		[Fact]
		public void KeepsPoisonMeadAtTheBrewery()
		{
			CityChests.Kept[] meads = CityChests.RoleFrom(CityDeliveries.MadeInto(CityBrewing.PoisonMead));
			Assert.Equal(CityBrewing.PoisonMeadKept, CityChests.Limit(meads, CityChests.KeptBy(meads, Item(CityBrewing.PoisonMead)), 24, 10));
			int slots = CityBrewing.PoisonMeadKept / 10;
			foreach (string mead in new[] { "MeadHealthMedium", "MeadStaminaMedium" })
			{
				slots += CityChests.Limit(meads, CityChests.KeptBy(meads, Item(mead)), 24, 10) / 10;
			}
			Assert.Equal(24, slots);
			CityChests.Kept[] ingredients = CityChests.RoleFrom("Brewery:1");
			slots = 0;
			foreach (string ingredient in new[] { "Bloodbag", "Dandelion", "MushroomYellow", "Thistle", ResourceBook.NeckTail })
			{
				slots += CityChests.Limit(ingredients, CityChests.KeptBy(ingredients, Item(ingredient)), 24, 50) / 50;
			}
			Assert.Equal(24, slots);
			Assert.Equal(CityProfessions.Profession.None, CityWorkOrders.Deliverer(CityBrewing.PoisonMead));
			Assert.Null(CityDeliveries.MadeInto("Coal"));
		}

		/// <summary>
		/// Checks that the Bakery's wood chest keeps the bread dough and unbaked lox meat pies waiting for the ovens
		/// beside its 200 wood, so the Baker puts them away in the Bakery
		/// </summary>
		[Fact]
		public void KeepsTheOvensMakingsAtTheBakery()
		{
			CityChests.Kept[] wood = CityChests.RoleFrom("Bakery:4");
			Assert.Equal(200, CityChests.Limit(wood, CityChests.KeptBy(wood, Item("Wood")), 24, 50));
			Assert.Equal(CityChests.BakeWaitSlots * 10, CityChests.Room(wood, Item("BreadDough", CityChests.Group.None, 10), 24, 4, 0, 0));
			Assert.Equal(CityChests.BakeWaitSlots * 10, CityChests.Room(wood, Item("LoxPieUncooked", CityChests.Group.None, 10), 24, 4, 0, 0));
			Assert.False(CityChests.Misplaced(wood, Item("BreadDough", CityChests.Group.None, 10)));
			Assert.True(CityChests.Misplaced(CityChests.RoleFrom("Bakery:3"), Item("BreadDough", CityChests.Group.None, 10)));
			Assert.Equal(200, CityChests.WoodShort(wood, 0, out bool urgent));
			// The wood and both makings fill the chest's 24 slots at most
			Assert.True(200 / 50 + 2 * CityChests.BakeWaitSlots <= 24);
		}

		/// <summary>
		/// Checks that the Bakery's feast chest keeps a full stack of spice beside the feasts and lox meat pies, and no more
		/// </summary>
		[Fact]
		public void KeepsTheSpiceWithTheFeasts()
		{
			CityChests.Kept[] feasts = CityChests.RoleFrom("Bakery:2");
			CityChests.Facts spice = Item(ResourceBook.Spice, CityChests.Group.None, 100);
			Assert.False(CityChests.Misplaced(feasts, spice));
			Assert.Equal(CitySpice.Stockpile, CityChests.Limit(feasts, CityChests.KeptBy(feasts, spice), 24, 100));
			Assert.False(CityChests.Misplaced(feasts, Item("LoxPie")));
		}

		/// <summary>
		/// Checks that a Farmhouse's tool chest keeps only the farm tools it's stocked with, so one the Smith makes fits
		/// only in the Farmhouse short of it, and that the Smithy holds them only on their way there
		/// </summary>
		[Fact]
		public void KeepsFarmToolsAtTheFarm()
		{
			CityChests.Facts scythe = Item(VillageLife.ScythePrefab, CityChests.Group.None, 1);
			CityChests.Facts cultivator = Item(VillageLife.CultivatorPrefab, CityChests.Group.None, 1);
			CityChests.Kept[] tools = CityChests.RoleFrom(CityDesigns.FarmhouseName + ":8");
			Assert.Equal(CityTools.ScythesPerFarm, CityChests.Room(tools, scythe, 10, 3, 0, 0));
			Assert.Equal(0, CityChests.Room(tools, scythe, 10, 4, CityTools.ScythesPerFarm, 0));
			Assert.Equal(CityTools.CultivatorsPerFarm, CityChests.Room(tools, cultivator, 10, 2, 0, 0));
			// Every tool a Farmhouse keeps fits in its 5x2 chest, a slot each
			Assert.True(CityTools.ScythesPerFarm + CityTools.CultivatorsPerFarm + CityTools.KnivesPerFarm <= 10);
			Assert.False(CityChests.Misplaced(tools, scythe));
			CityChests.Kept[] smithy = CityChests.RoleFrom(CityHomes.SmithName + ":4");
			Assert.True(CityChests.Misplaced(smithy, scythe));
			Assert.Equal(1, CityChests.Room(smithy, scythe, 24, 0, 0, 0));
		}

		/// <summary>
		/// Checks that a chest takes what fits up to the most it keeps, and none of what it doesn't keep
		/// </summary>
		[Fact]
		public void TakesUpToLimit()
		{
			CityChests.Kept[] wood = CityChests.RoleFrom("Bakery:4");
			Assert.Equal(150, CityChests.Room(wood, Item("Wood"), 24, 1, 50, 0));
			Assert.Equal(0, CityChests.Room(wood, Item("Wood"), 24, 4, 200, 0));
			Assert.Equal(0, CityChests.Room(wood, Item("Stone"), 24, 0, 0, 0));
			CityChests.Kept[] onions = CityChests.RoleFrom("Cookhouse:0");
			// A nearly full chest takes what fits on its stacks and in its last slot
			Assert.Equal(10 + 50, CityChests.Room(onions, Item("Onion"), 24, 23, 1140, 10));
		}

		/// <summary>
		/// Checks what the Maintenance Worker sorts out of a chest - what it doesn't keep, and what only passes through
		/// the Farmhouse
		/// </summary>
		[Fact]
		public void FindsMisplaced()
		{
			Assert.True(CityChests.Misplaced(CityChests.RoleFrom("Bakery:0"), Item("Stone")));
			Assert.False(CityChests.Misplaced(CityChests.RoleFrom("Bakery:0"), Item("Cloudberry")));
			CityChests.Kept[] passing = CityChests.RoleFrom(CityDesigns.FarmhouseName + ":9");
			Assert.True(CityChests.Misplaced(passing, Item("LoxPelt")));
			Assert.True(CityChests.Misplaced(passing, Item("TrophyLox")));
			Assert.False(CityChests.Misplaced(CityChests.RoleFrom(CityHomes.SmithName + ":3"), Item("LoxPelt")));
			Assert.False(CityChests.Misplaced(CityChests.RoleFrom("Shop:5"), Item("FireworksRocket_White")));
		}

		/// <summary>
		/// Checks how much wood a shop's chest is short of, urgently below 20, and that the Storage Hall's wood chest is
		/// where it's fetched from
		/// </summary>
		[Fact]
		public void StocksShopWood()
		{
			CityChests.Kept[] bakery = CityChests.RoleFrom("Bakery:4");
			Assert.Equal(150, CityChests.WoodShort(bakery, 50, out bool urgent));
			Assert.False(urgent);
			Assert.Equal(190, CityChests.WoodShort(bakery, 10, out urgent));
			Assert.True(urgent);
			Assert.Equal(0, CityChests.WoodShort(bakery, 200, out urgent));
			Assert.Equal(300, CityChests.WoodShort(CityChests.RoleFrom(CityHomes.SmithName + ":2"), 100, out urgent));
			Assert.Equal(0, CityChests.WoodShort(CityChests.RoleFrom("Storage_Hall:0"), 0, out urgent));
			Assert.True(CityChests.WoodStore(CityChests.RoleFrom("Storage_Hall:0")));
			Assert.False(CityChests.WoodStore(bakery));
		}

		/// <summary>
		/// Checks that the Bakery's lox meat chest keeps lox meat for the Baker's pies, short by what it's missing of
		/// BakeryLoxMeat, stocked from the Cookhouse's lox meat chest and never from the Farmhouse's, which only passes it
		/// through - and that no cook takes it from the Bakery
		/// </summary>
		[Fact]
		public void StocksBakeryLoxMeat()
		{
			CityChests.Kept[] bakery = CityChests.RoleFrom("Bakery:6");
			Assert.Equal(CityChests.BakeryLoxMeat, CityChests.CountShort(bakery, CityFood.LoxMeat, 0));
			Assert.Equal(CityChests.BakeryLoxMeat - 15, CityChests.CountShort(bakery, CityFood.LoxMeat, 15));
			Assert.Equal(0, CityChests.CountShort(bakery, CityFood.LoxMeat, CityChests.BakeryLoxMeat + 5));
			Assert.True(CityChests.KeepsCount(bakery, CityFood.LoxMeat));
			Assert.False(CityChests.Misplaced(bakery, Item(CityFood.LoxMeat)));
			CityChests.Kept[] cookhouse = CityChests.RoleFrom("Cookhouse:3");
			Assert.Equal(0, CityChests.CountShort(cookhouse, CityFood.LoxMeat, 0));
			Assert.False(CityChests.KeepsCount(cookhouse, CityFood.LoxMeat));
			Assert.True(CityChests.StoreOf(cookhouse, CityFood.LoxMeat));
			Assert.False(CityChests.StoreOf(bakery, CityFood.LoxMeat));
			Assert.False(CityChests.StoreOf(CityChests.RoleFrom(CityDesigns.FarmhouseName + ":9"), CityFood.LoxMeat));
		}

		/// <summary>
		/// Checks that stocking the Bakery's lox meat is urgent only below one batch of pies' worth, half what it keeps,
		/// and never for anything else
		/// </summary>
		[Fact]
		public void StocksBakeryLoxMeatUrgentlyBelowABatch()
		{
			Assert.Equal(CityChests.BakeryLoxMeat / 2, CityChests.BakeryLoxMeatUrgent);
			Assert.True(CityChests.StockUrgent(CityFood.LoxMeat, 0));
			Assert.True(CityChests.StockUrgent(CityFood.LoxMeat, CityChests.BakeryLoxMeatUrgent - 1));
			Assert.False(CityChests.StockUrgent(CityFood.LoxMeat, CityChests.BakeryLoxMeatUrgent));
			Assert.False(CityChests.StockUrgent(CityFood.LoxMeat, CityChests.BakeryLoxMeat));
			Assert.False(CityChests.StockUrgent("Wood", 0));
		}

		/// <summary>
		/// Checks that the overflow chests keep the resources only as overflow, and a bad role name has no role
		/// </summary>
		[Fact]
		public void ReadsRoles()
		{
			CityChests.Kept[] overflow = CityChests.RoleFrom("Storage_Hall:8");
			Assert.True(CityChests.KeptBy(overflow, Item("Wood")).Overflow);
			Assert.False(CityChests.KeptBy(CityChests.RoleFrom("Storage_Hall:0"), Item("Wood")).Overflow);
			Assert.Null(CityChests.RoleFrom(null));
			Assert.Null(CityChests.RoleFrom("Bakery"));
			Assert.Null(CityChests.RoleFrom("Bakery:7"));
			Assert.Null(CityChests.RoleFrom("Nowhere:0"));
			Assert.Null(CityChests.RoleFrom(""));
			Assert.Equal("Bakery:2", CityChests.RoleName("Bakery", 2));
		}

		/// <summary>
		/// Checks that a role looked up again is the same one found the first time, and a bad name stays without one
		/// </summary>
		[Fact]
		public void FindsRolesAgain()
		{
			Assert.Same(CityChests.Roles["Bakery"][0], CityChests.RoleFrom("Bakery:0"));
			Assert.Same(CityChests.RoleFrom("Bakery:0"), CityChests.RoleFrom("Bakery:0"));
			Assert.Same(CityChests.Roles["Bakery"][0], CityChests.RoleFrom("bakery:0"));
			Assert.Null(CityChests.RoleFrom("Bakery:7"));
			Assert.Null(CityChests.RoleFrom("Bakery:7"));
		}

		/// <summary>
		/// Checks that the Storage Hall's chest of other materials keeps up to 400 tar, leaving its other items their
		/// share of its slots
		/// </summary>
		[Fact]
		public void StorageHallKeepsTheTar()
		{
			CityChests.Kept[] materials = CityChests.RoleFrom("Storage_Hall:7");
			CityChests.Kept tar = CityChests.KeptBy(materials, Item("Tar", CityChests.Group.None, 100));
			Assert.NotNull(tar);
			Assert.Equal(400, CityChests.Limit(materials, tar, 32, 100));
			CityChests.Kept obsidian = CityChests.KeptBy(materials, Item("Obsidian"));
			Assert.Equal(100, CityChests.Limit(materials, obsidian, 32, 50));
		}
	}
}
