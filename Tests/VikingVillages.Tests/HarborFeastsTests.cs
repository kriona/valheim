using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a harbor's Mistlands feasts - its diets, who makes what for them, where it's kept and what a new
	/// harbor starts with (see CityFeasts, CityFood and CityChests.MistlandsRoles)
	/// </summary>
	public class HarborFeastsTests
	{
		/// <summary>
		/// Makes the facts of an item a chest is asked about
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="maxStack">How many of it make a stack</param>
		/// <param name="group">Its group</param>
		/// <returns>The facts</returns>
		private static CityChests.Facts Item(string prefab, int maxStack, CityChests.Group group = CityChests.Group.None)
		{
			return(new CityChests.Facts { Prefab = prefab, Group = group, MaxStack = maxStack });
		}

		/// <summary>
		/// Checks that a harbor's PC and NPC Vikings alike have the Mistlands feast on its feast diet, and no one the Plains
		/// feast
		/// </summary>
		[Fact]
		public void EatsTheMistlandsFeast()
		{
			Assert.True(CityFood.InDiet(CityFood.MistlandsFeast, false, CityFood.Diet.MistlandsFeast));
			Assert.True(CityFood.InDiet(CityFood.MistlandsFeast, true, CityFood.Diet.MistlandsFeast));
			Assert.False(CityFood.InDiet(CityFood.MistlandsFeast, false, CityFood.Diet.Mistlands));
			Assert.False(CityFood.InDiet(CityFood.PlainsFeast, true, CityFood.Diet.Feast));
			Assert.False(CityFood.InDiet(CityFood.PlainsFeast, false, CityFood.Diet.MistlandsFeast));
			Assert.False(CityFood.InDiet(CityFood.MistlandsFeast, false, CityFood.Diet.Feast));
			Assert.True(CityFood.DietFood(CityFood.MistlandsFeast));
			Assert.Equal(20, CityFood.Eaten(CityFood.MistlandsFeast, 1f, 14, 6, 1800f, 3000f, CityFood.Diet.MistlandsFeast));
		}

		/// <summary>
		/// Checks that a city's diet only ever changes to its own kind's other one, by the same feasts and spice
		/// </summary>
		/// <param name="harbor">Whether the city is a harbor</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void ChangesDietsWithinItsKind(bool harbor)
		{
			CityKind city = (harbor ? CityKind.Mistlands : CityKind.Plains);
			CityFood.Diet feasts = CityFood.DietFor(city, true);
			CityFood.Diet none = CityFood.DietFor(city, false);
			Assert.True(CityFood.OnFeasts(feasts));
			Assert.False(CityFood.OnFeasts(none));
			Assert.Equal(!harbor, CityFood.OnPlainsDiet(feasts));
			Assert.Equal(!harbor, CityFood.OnPlainsDiet(none));
			Assert.Equal(feasts, CityFood.NextDiet(feasts, 0, 1, 20));
			Assert.Equal(none, CityFood.NextDiet(feasts, 0, 0, 20));
			Assert.Equal(none, CityFood.NextDiet(none, 0, 0, 20));
			Assert.Equal(feasts, CityFood.NextDiet(none, 0, 40, 20));
		}

		/// <summary>
		/// Checks that a harbor keeps, hunts and cooks no deer meat on either of its diets, with feasts or without
		/// </summary>
		[Fact]
		public void KeepsNoDeerMeat()
		{
			foreach (CityFood.Diet diet in new[] { CityFood.Diet.Mistlands, CityFood.Diet.MistlandsFeast })
			{
				Assert.Equal(0, CityFood.DeerMeatKept(diet, CityFood.Level.Enough, 14));
				Assert.Equal(0, CityFood.DeerMeatWanted(diet, 320, 14));
				Assert.Equal(0, CityFood.CookedDeerRoom(diet, 200, 0, 14));
			}
			Assert.True(CityFood.DeerMeatKept(CityFood.Diet.Feast, CityFood.Level.Enough, 14) > 0);
		}

		/// <summary>
		/// Checks that a harbor's Vikings leave the Misthare Supreme for the feasts, but still eat the other Dvergr foods,
		/// while a Plains city's eat them all
		/// </summary>
		[Fact]
		public void LeavesMisthareSupremeForTheFeasts()
		{
			foreach (CityFood.Diet diet in new[] { CityFood.Diet.Mistlands, CityFood.Diet.MistlandsFeast })
			{
				Assert.False(CityFood.InDiet(CityFood.MisthareSupreme, false, diet));
				Assert.False(CityFood.CityMeal(CityFood.MisthareSupreme, diet));
				Assert.False(CityFood.Eats(CityFood.MisthareSupreme, false, false, CityFood.Level.VeryLow, diet, CityKind.Mistlands));
				Assert.True(CityFood.InDiet("MeatPlatter", false, diet));
			}
			Assert.True(CityFood.InDiet(CityFood.MisthareSupreme, false, CityFood.Diet.Feast));
		}

		/// <summary>
		/// Checks that no one eats what's made for the feasts as a harbor's backup food, however low its food is, while a
		/// Plains city still does
		/// </summary>
		[Fact]
		public void KeepsFeastFoodsFromBackupFood()
		{
			foreach (string food in new[] { CityFood.CookedSeekerMeat, CityFood.Porridge, CityFood.MisthareSupreme })
			{
				Assert.False(CityFood.BackupFood(food, CityKind.Mistlands), food);
			}
			Assert.True(CityFood.BackupFood(CityFood.CookedSeekerMeat, CityKind.Plains));
			Assert.True(CityFood.BackupFood(CityFood.Porridge, CityKind.Plains));
			Assert.False(CityFood.BackupFood(CityFood.CookedHareMeat, CityKind.Mistlands));
			Assert.True(CityFood.BackupFood(CityFood.CookedHareMeat, CityKind.Plains));
			Assert.True(CityFood.BackupFood(CityFood.LoxPie, CityKind.Mistlands));
			Assert.False(CityFood.BackupFood(CityFood.LoxPie, CityKind.Plains));
		}

		/// <summary>
		/// Checks that a harbor's Baker makes the Mistlands feasts and bakes the Misthare Supreme for them rather than pies,
		/// that its Chef makes the rest, and that a Plains city's cooks make none of it
		/// </summary>
		[Fact]
		public void CooksMakeTheFeastsFoods()
		{
			Assert.Equal(new[] { CityFeasts.MistlandsItem, CityFood.MisthareSupreme }, CityFood.Makes(CityProfessions.Profession.Baker, CityKind.Mistlands));
			Assert.False(CityFood.AnyMakes(CityFood.LoxPie, CityKind.Mistlands));
			foreach (string food in new[] { CityFood.CookedSeekerMeat, CityFood.Porridge })
			{
				Assert.True(CityFood.Makes(CityProfessions.Profession.Chef, food, CityKind.Mistlands), food);
				Assert.False(CityFood.AnyMakes(food), food);
			}
			Assert.False(CityFood.AnyMakes(CityFood.MisthareSupreme));
			Assert.False(CityFood.HoldsBackFor(true, CityFood.LoxPie, CityKind.Mistlands));
			Assert.True(CityFood.HoldsBackFor(true, CityFood.Porridge, CityKind.Mistlands));
			Assert.Equal(CityFood.MisthareSupreme, CityFood.Unbaked[CityFood.UnbakedMisthare]);
		}

		/// <summary>
		/// Checks that each food a harbor's cooks make has a chest that takes it once it's made, with work orders for it
		/// </summary>
		[Fact]
		public void EachFoodHasItsChest()
		{
			foreach (CityProfessions.Profession profession in new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker })
			{
				foreach (string food in CityFood.Makes(profession, CityKind.Mistlands))
				{
					string role = CityDeliveries.MadeInto(food);
					Assert.True(role != null, food + " has no chest");
					Assert.True(CityChests.Room(CityChests.RoleFrom(role, CityKind.Mistlands), Item(food, 10), 32, 0, 0, 0) > 0, food);
					Assert.True(CityWorkOrders.Made(food), food);
				}
			}
		}

		/// <summary>
		/// Checks that a harbor's chest of feasts keeps the Mistlands feasts, what's made for them and their spice, each in
		/// its own slots, and none of the Plains feasts' things
		/// </summary>
		[Fact]
		public void ChestKeepsTheFeastsAndWhatTheyTake()
		{
			CityChests.Kept[] role = CityChests.RoleFrom(CityFeasts.Chest, CityKind.Mistlands);
			Dictionary<string, int> stacks = new Dictionary<string, int> { { CityFeasts.MistlandsItem, 5 }, { CityFood.MisthareSupreme, 10 }, { CityFood.CookedSeekerMeat, 20 }, { CityFood.Porridge, 10 }, { ResourceBook.MistlandsSpice, 100 } };
			Assert.Equal(stacks.Count, role.Length);
			int slots = 0;
			foreach (KeyValuePair<string, int> stack in stacks)
			{
				CityChests.Kept kept = CityChests.KeptBy(role, Item(stack.Key, stack.Value));
				Assert.True(kept != null, stack.Key);
				slots += (CityChests.Limit(role, kept, 32, stack.Value) + stack.Value - 1) / stack.Value;
			}
			Assert.True(slots <= 32);
			foreach (string plains in new[] { CityFeasts.Item, CityFood.LoxPie, ResourceBook.Spice })
			{
				Assert.Null(CityChests.KeptBy(role, Item(plains, 10)));
			}
			Assert.Equal(CityFeasts.MistlandsKept, CityChests.Limit(role, CityChests.KeptBy(role, Item(CityFeasts.MistlandsItem, 5)), 32, 5));
			Assert.Equal(CitySpice.Mistlands.Stockpile, CityChests.Limit(role, CityChests.KeptBy(role, Item(ResourceBook.MistlandsSpice, 100)), 32, 100));
		}

		/// <summary>
		/// Checks that a Plains city's chest of feasts has no room for a harbor's feasts or what's made for them
		/// </summary>
		[Fact]
		public void PlainsChestTakesNoneOfIt()
		{
			CityChests.Kept[] role = CityChests.RoleFrom(CityFeasts.Chest);
			foreach (string harbor in new[] { CityFeasts.MistlandsItem, CityFood.MisthareSupreme, CityFood.CookedSeekerMeat, CityFood.Porridge })
			{
				Assert.Equal(0, CityChests.Room(role, Item(harbor, 10, CityChests.Group.Food), 32, 0, 0, 0));
			}
		}

		/// <summary>
		/// Checks that in a harbor nothing but the chest of feasts takes Misthare Supreme, and nothing but it and the mages'
		/// chest porridge, while a Plains city keeps a harbor's food in its pantry and the Misthare Supreme where its
		/// Vikings eat
		/// </summary>
		[Fact]
		public void FeastFoodsGoNowhereElse()
		{
			foreach (KeyValuePair<string, CityChests.Kept[][]> building in CityChests.Roles)
			{
				for (int i = 0; i < building.Value.Length; i++)
				{
					string name = CityChests.RoleName(building.Key, i);
					foreach (string food in new[] { CityFood.MisthareSupreme, CityFood.Porridge })
					{
						bool kept = (CityChests.KeptBy(CityChests.RoleFrom(name, CityKind.Mistlands), Item(food, 10, CityChests.Group.Food)) != null);
						Assert.True(kept == (name == CityFeasts.Chest || (food == CityFood.Porridge && name == CityMageFood.Chest)), name + " " + food);
					}
				}
			}
			Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom("Cookhouse:2"), Item(CityFood.CookedSeekerMeat, 20, CityChests.Group.Food)));
			Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDesigns.TavernName + ":0"), Item(CityFood.MisthareSupreme, 10, CityChests.Group.Food)));
		}

		/// <summary>
		/// Checks that a lox meat pie in a harbor, which makes none, goes in the pantry with its backup food, and that a
		/// Plains spice goes with what has no home
		/// </summary>
		[Fact]
		public void PlainsFeastFoodsStillHaveAPlace()
		{
			Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom("Cookhouse:2", CityKind.Mistlands), Item(CityFood.LoxPie, 10, CityChests.Group.Food)));
			Assert.Null(CityChests.KeptBy(CityChests.RoleFrom("Cookhouse:2"), Item(CityFood.LoxPie, 10, CityChests.Group.Food)));
			Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom("Storage_Hall:10", CityKind.Mistlands), Item(ResourceBook.Spice, 100)));
		}

		/// <summary>
		/// Checks that a harbor's chest of wood keeps the unbaked Misthare Supreme waiting for the ovens, and no bread dough
		/// or pies
		/// </summary>
		[Fact]
		public void UnbakedFoodWaitsWithTheWood()
		{
			CityChests.Kept[] wood = CityChests.RoleFrom("Bakery:4", CityKind.Mistlands);
			Assert.True(CityChests.Misplaced(wood, Item("BreadDough", 10)));
			Assert.False(CityChests.Misplaced(wood, Item(CityFood.UnbakedMisthare, 10)));
			Assert.True(CityChests.Misplaced(wood, Item("LoxPieUncooked", 10)));
			Assert.Equal(200, CityChests.WoodShort(wood, 0, out bool _));
		}

		/// <summary>
		/// Checks that a harbor's role is the same one each time it's looked up, apart from a Plains city's, and that every
		/// role in MistlandsRoles is one of the chests of a harbor's buildings
		/// </summary>
		[Fact]
		public void LooksUpMistlandsRolesOnce()
		{
			Assert.Same(CityChests.RoleFrom("Bakery:0", CityKind.Mistlands), CityChests.RoleFrom("Bakery:0", CityKind.Mistlands));
			Assert.NotSame(CityChests.RoleFrom("Bakery:0"), CityChests.RoleFrom("Bakery:0", CityKind.Mistlands));
			Assert.Null(CityChests.RoleFrom("Bakery:0")[0].City);
			Assert.Null(CityChests.RoleFrom("Bakery:7", CityKind.Mistlands));
			foreach (string role in CityChests.MistlandsRoles.Keys)
			{
				string[] parts = role.Split(':');
				Assert.True(int.Parse(parts[1]) < ChestSigns.NamesFor(parts[0], CityKind.Mistlands).Length, role);
			}
		}

		/// <summary>
		/// Checks that a new harbor's Bakery starts with 3 days of Mistlands feasts and no Plains feasts, and a Plains
		/// city's with its own
		/// </summary>
		[Fact]
		public void StartsWithItsOwnFeasts()
		{
			CityStock.Chest chest = new CityStock.Chest { Role = CityFeasts.Chest };
			chest.Entries.AddRange(CityStock.Buildings["Bakery"][2]);
			CityStock.Entry harbor = Assert.Single(CityStock.EntriesFor(CityKind.Mistlands, chest));
			Assert.Equal(CityFeasts.MistlandsItem, harbor.Item);
			Assert.True(CityFeasts.ServingsIn(0, harbor.Count) >= 3 * (CityKind.Mistlands.Population - 20));
			Assert.True(harbor.Count <= CityFeasts.MistlandsKept);
			CityStock.Entry plains = Assert.Single(CityStock.EntriesFor(CityKind.Plains, chest));
			Assert.Equal(CityFeasts.Item, plains.Item);
			Assert.Equal(CityFeasts.StartingFeasts, plains.Count);
			Assert.Single(chest.Entries);
		}

		/// <summary>
		/// Checks that both kinds' feasts are known as ones a city sets out, and nothing else
		/// </summary>
		[Fact]
		public void KnowsBothFeasts()
		{
			Assert.True(CityFeasts.IsServed(CityFood.PlainsFeast.GetStableHashCode()));
			Assert.True(CityFeasts.IsServed(CityFood.MistlandsFeast.GetStableHashCode()));
			Assert.False(CityFeasts.IsServed("FeastMountains".GetStableHashCode()));
		}

		/// <summary>
		/// Checks that Misthare Supreme waiting for the ovens and on its way to its chest counts as under way in a harbor
		/// </summary>
		[Fact]
		public void CountsMisthareSupremeUnderWay()
		{
			CityLedger ledger = new CityLedger();
			ledger.Stored[CityFood.UnbakedMisthare] = 3;
			CityFood.CountUnderWay(ledger, new Dictionary<string, int> { { CityFood.MisthareSupreme, 2 }, { CityFood.CookedSeekerMeat, 5 } }, new Dictionary<string, int> { { CityFood.Porridge, 1 } });
			Assert.Equal(new Dictionary<string, int> { { CityFood.MisthareSupreme, 3 } }, ledger.Brewing);
			Assert.Equal(new Dictionary<string, int> { { CityFood.MisthareSupreme, 2 }, { CityFood.CookedSeekerMeat, 5 }, { CityFood.Porridge, 1 } }, ledger.Coming);
		}
	}
}
