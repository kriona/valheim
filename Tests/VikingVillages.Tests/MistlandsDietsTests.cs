using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a harbor's diets - who eats what, where it's kept, who delivers it, what's hunted for it and what
	/// a new harbor starts with (see CityFood, CityChests.MistlandsRoles, CityDeliveries and CityStock)
	/// </summary>
	public class MistlandsDietsTests
	{
		/// <summary>
		/// A harbor's two diets
		/// </summary>
		private static readonly CityFood.Diet[] Diets = { CityFood.Diet.Mistlands, CityFood.Diet.MistlandsFeast };

		/// <summary>
		/// How long a day lasts, and the harbor's cooked meat and fish, in seconds
		/// </summary>
		private const float DayLength = 1800f;
		private const float BurnTime = 1200f;

		/// <summary>
		/// Makes the facts of a food a chest is asked about
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <returns>The facts</returns>
		private static CityChests.Facts Food(string prefab)
		{
			return(new CityChests.Facts { Prefab = prefab, Group = CityChests.Group.Food, MaxStack = 20 });
		}

		/// <summary>
		/// Checks what the PC and NPC Vikings keep up with feasts and without them, and that every food of a harbor's diets
		/// counts as its meals
		/// </summary>
		[Fact]
		public void EachEatsTheirDiet()
		{
			Assert.Equal(new[] { CityFood.CookedSeekerMeat, CityFood.CookedFish, CityFood.MistlandsFeast }, CityFood.PCDiet(CityFood.Diet.MistlandsFeast));
			Assert.Equal(new[] { CityFood.CookedHareMeat, CityFood.CookedFish, CityFood.MistlandsFeast }, CityFood.NPCDiet(CityFood.Diet.MistlandsFeast));
			Assert.Equal(new[] { CityFood.CookedSeekerMeat, CityFood.CookedHareMeat, CityFood.CookedFish }, CityFood.PCDiet(CityFood.Diet.Mistlands));
			Assert.Equal(new[] { CityFood.CookedHareMeat, CityFood.CookedFish }, CityFood.NPCDiet(CityFood.Diet.Mistlands));
			foreach (CityFood.Diet diet in Diets)
			{
				Assert.Equal(CityFood.NPCDiet(diet), CityFood.NPCMeals(diet));
				foreach (string food in CityFood.PCDiet(diet))
				{
					Assert.True(CityFood.CityMeal(food, diet), food);
					Assert.True(CityFood.DietFood(food), food);
				}
				foreach (string plains in new[] { "OnionSoup", "CookedLoxMeat", "Bread", CityFood.CookedDeerMeat })
				{
					Assert.False(CityFood.CityMeal(plains, diet), plains);
				}
			}
		}

		/// <summary>
		/// Checks that an injured Dvergr eats only the cooked seeker and hare meat
		/// </summary>
		[Fact]
		public void DvergrHealOnMeat()
		{
			Assert.True(CityFood.HealsDvergr(CityFood.CookedSeekerMeat, CityKind.Mistlands));
			Assert.True(CityFood.HealsDvergr(CityFood.CookedHareMeat, CityKind.Mistlands));
			foreach (string food in new[] { CityFood.CookedFish, CityFood.MistlandsFeast, CityFood.MisthareSupreme, CityFood.Porridge, "MeatPlatter" })
			{
				Assert.False(CityFood.HealsDvergr(food, CityKind.Mistlands), food);
			}
		}

		/// <summary>
		/// Checks that the NPC Vikings leave the fish and feasts to the PC Vikings while the harbor is low on food, but not
		/// the hare meat until none of the PC Vikings' food is left
		/// </summary>
		[Fact]
		public void NPCsLeaveFishAndFeastsWhileLow()
		{
			CityFood.Diet diet = CityFood.Diet.MistlandsFeast;
			Assert.False(CityFood.LeftForPC(CityFood.CookedFish, CityFood.Level.Enough, true, diet));
			Assert.True(CityFood.LeftForPC(CityFood.CookedFish, CityFood.Level.Low, true, diet));
			Assert.False(CityFood.LeftForPC(CityFood.CookedHareMeat, CityFood.Level.Low, true, diet));
			Assert.False(CityFood.LeftForPC(CityFood.CookedHareMeat, CityFood.Level.Low, true, CityFood.Diet.Mistlands));
			Assert.True(CityFood.LeftForPC(CityFood.CookedHareMeat, CityFood.Level.Low, false, diet));
			Assert.True(CityFood.EatsFeast(CityFood.MistlandsFeast, true, CityFood.Level.Enough, true, diet));
			Assert.False(CityFood.EatsFeast(CityFood.MistlandsFeast, true, CityFood.Level.Low, true, diet));
			Assert.True(CityFood.EatsFeast(CityFood.MistlandsFeast, false, CityFood.Level.VeryLow, true, diet));
			Assert.False(CityFood.EatsFeast(CityFood.MistlandsFeast, false, CityFood.Level.Enough, true, CityFood.Diet.Mistlands));
			Assert.False(CityFood.EatsFeast(CityFood.PlainsFeast, true, CityFood.Level.Enough, true, CityFood.Diet.Feast));
			Assert.True(CityFood.EatsFeast(CityFood.PlainsFeast, false, CityFood.Level.Enough, true, CityFood.Diet.Feast));
		}

		/// <summary>
		/// Checks that each of a harbor's foods, raw and cooked, has a chest that keeps it, and that none keeps the Plains
		/// city's meals by name
		/// </summary>
		[Fact]
		public void ChestsKeepTheHarborsFood()
		{
			Dictionary<string, string> chests = new Dictionary<string, string>
			{
				{ CityFood.RawFish, "Cookhouse:0" },
				{ CityFood.CookedFish, "Cookhouse:1" },
				{ CityFood.CookedHareMeat, CityFood.PantryChest },
				{ CityFood.HareMeat, CityFood.PantryChest },
				{ CityFood.SeekerMeat, "Cookhouse:3" },
				{ CityFood.CookedSeekerMeat, "Cookhouse:4" },
				{ FoodTrade.Barley, "Bakery:1" }
			};
			foreach (KeyValuePair<string, string> chest in chests)
			{
				CityChests.Kept kept = CityChests.KeptBy(CityChests.RoleFrom(chest.Value, CityKind.Mistlands), Food(chest.Key));
				Assert.True(kept != null && kept.Item == chest.Key, chest.Key);
			}
			foreach (KeyValuePair<string, CityChests.Kept[][]> building in CityChests.Roles)
			{
				for (int i = 0; i < building.Value.Length; i++)
				{
					string name = CityChests.RoleName(building.Key, i);
					foreach (CityChests.Kept kept in CityChests.RoleFrom(name, CityKind.Mistlands))
					{
						Assert.False(kept.Item == "OnionSoup" || kept.Item == "CookedLoxMeat" || kept.Item == "Bread" || kept.Item == CityFood.CookedDeerMeat, name + " " + kept.Item);
					}
				}
			}
			Assert.Equal(CityFeasts.MistlandsSeekerKept, CityChests.CountShort(CityChests.RoleFrom(CityFeasts.Chest, CityKind.Mistlands), CityFood.CookedSeekerMeat, 0));
		}

		/// <summary>
		/// Checks that the pantry's shares fit in it with none left over
		/// </summary>
		[Fact]
		public void PantrySharesFillIt()
		{
			Assert.Equal(32, CityChests.PantryCookedHareSlots + CityChests.PantryHareSlots + CityChests.PantryBackupSlots);
		}

		/// <summary>
		/// Checks that cooked seeker meat put away goes in the chest of feasts first, until that has what the feasts take
		/// </summary>
		[Fact]
		public void FeastsGetTheirSeekerMeatFirst()
		{
			CityChests.Kept[] feasts = CityChests.RoleFrom(CityFeasts.Chest, CityKind.Mistlands);
			Assert.True(CityFeasts.ShortOf(CityFeasts.Chest, feasts, CityFood.CookedSeekerMeat, CityFeasts.MistlandsSeekerKept - 1));
			Assert.False(CityFeasts.ShortOf(CityFeasts.Chest, feasts, CityFood.CookedSeekerMeat, CityFeasts.MistlandsSeekerKept));
			Assert.False(CityFeasts.ShortOf(CityFeasts.Chest, feasts, CityFood.CookedHareMeat, 0));
			Assert.False(CityFeasts.ShortOf("Cookhouse:4", CityChests.RoleFrom("Cookhouse:4", CityKind.Mistlands), CityFood.CookedSeekerMeat, 0));
		}

		/// <summary>
		/// Checks that the Chef delivers the harbor's cooked meat and fish, each from the chest that keeps it to chests that
		/// take it, that the Baker delivers nothing, and that no one fetches anything from a farm
		/// </summary>
		[Fact]
		public void ChefDeliversIt()
		{
			string[] delivered = CityDeliveries.Delivers(CityProfessions.Profession.Chef, CityKind.Mistlands);
			Assert.Equal(3, delivered.Length);
			foreach (string food in delivered)
			{
				Assert.Equal(CityProfessions.Profession.Chef, CityWorkOrders.Deliverer(food));
				Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDeliveries.Sources[food], CityKind.Mistlands), Food(food)));
				Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDesigns.TavernName + ":0", CityKind.Mistlands), Food(food)));
				Assert.Contains(food, CityFood.Makes(CityProfessions.Profession.Chef, CityKind.Mistlands));
			}
			Assert.Empty(CityDeliveries.Delivers(CityProfessions.Profession.Baker, CityKind.Mistlands));
			Assert.Empty(CityDeliveries.Fetches(CityProfessions.Profession.Chef, CityKind.Mistlands));
			Assert.NotEmpty(CityDeliveries.Fetches(CityProfessions.Profession.Chef));
		}

		/// <summary>
		/// Checks that each household is delivered 3 days of its own diet's food, with no hare meat for the PC Vikings while
		/// there are feasts, and that a harbor and a Plains city are never delivered each other's food
		/// </summary>
		[Fact]
		public void HouseholdsGetTheirDiet()
		{
			Assert.True(CityDeliveries.Target(CityFood.CookedSeekerMeat, 2, 0, DayLength, BurnTime, CityFood.Diet.MistlandsFeast) > 0);
			Assert.Equal(0, CityDeliveries.Target(CityFood.CookedSeekerMeat, 0, 2, DayLength, BurnTime, CityFood.Diet.MistlandsFeast));
			Assert.Equal(0, CityDeliveries.Target(CityFood.CookedHareMeat, 2, 0, DayLength, BurnTime, CityFood.Diet.MistlandsFeast));
			Assert.True(CityDeliveries.Target(CityFood.CookedHareMeat, 2, 0, DayLength, BurnTime, CityFood.Diet.Mistlands) > 0);
			Assert.True(CityDeliveries.Target(CityFood.CookedHareMeat, 0, 2, DayLength, BurnTime, CityFood.Diet.MistlandsFeast) > 0);
			foreach (string food in CityDeliveries.Delivers(CityProfessions.Profession.Chef, CityKind.Mistlands))
			{
				Assert.Equal(0, CityDeliveries.Target(food, 2, 2, DayLength, BurnTime, CityFood.Diet.Feast));
				Assert.Equal(0, CityDeliveries.Target(food, 2, 2, DayLength, BurnTime, CityFood.Diet.Deer));
			}
			foreach (string food in CityDeliveries.Delivers(CityProfessions.Profession.Chef))
			{
				Assert.Equal(0, CityDeliveries.Target(food, 2, 2, DayLength, BurnTime, CityFood.Diet.MistlandsFeast));
			}
		}

		/// <summary>
		/// Checks that a harbor's cooks are only given orders for the food of its own kind of city
		/// </summary>
		[Fact]
		public void OrdersOnlyItsOwnFood()
		{
			string[] chef = CityWorkOrders.Makes(CityProfessions.Profession.Chef, CityKind.Mistlands);
			Assert.Contains(CityFood.CookedFish, chef);
			Assert.DoesNotContain("OnionSoup", chef);
			Assert.DoesNotContain(CityFood.CookedFish, CityWorkOrders.Makes(CityProfessions.Profession.Chef, CityKind.Plains));
			Assert.DoesNotContain("Bread", CityWorkOrders.Makes(CityProfessions.Profession.Baker, CityKind.Mistlands));
		}

		/// <summary>
		/// Checks that a harbor's Hunters fill the chests of seeker and hare meat, counting both on their way home and
		/// neither for a Plains city
		/// </summary>
		[Fact]
		public void HuntsSeekerAndHareMeat()
		{
			KeyValuePair<string, string>[] hunted = CityFood.Hunted(CityKind.Mistlands);
			Assert.Equal(new[] { CityFood.SeekerMeat, CityFood.HareMeat }, System.Array.ConvertAll(hunted, (KeyValuePair<string, string> meat) => meat.Key));
			Assert.Equal(24 * 20, CityFood.MeatWanted(hunted[0], CityKind.Mistlands, 24, 20));
			Assert.Equal(CityChests.PantryHareSlots * 20, CityFood.MeatWanted(hunted[1], CityKind.Mistlands, 32, 20));
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.MistlandsFeast, LoxMeatShort = 100 };
			ledger.OnTheWay[CityFood.SeekerMeat] = 30;
			ledger.OnTheWay[CityFood.HareMeat] = 20;
			ledger.OnTheWay[CityFood.LoxMeat] = 40;
			Assert.Equal(50, CityNeeds.Hunt(ledger));
			Assert.Equal(0.5f, CityNeeds.LoxMeatShare(ledger), 3);
			Assert.Equal(0, CityNeeds.HuntDeer(ledger));
			ledger.Diet = CityFood.Diet.Feast;
			Assert.Equal(60, CityNeeds.Hunt(ledger));
		}

		/// <summary>
		/// Checks that a new harbor's chests start with only its own food, all of it in chests that keep it, with some of
		/// each food its Chef delivers
		/// </summary>
		[Fact]
		public void StartsWithItsOwnFood()
		{
			HashSet<string> started = new HashSet<string>();
			foreach (KeyValuePair<string, CityStock.Entry[][]> building in CityStock.Buildings)
			{
				for (int i = 0; i < building.Value.Length; i++)
				{
					CityStock.Chest chest = new CityStock.Chest { Role = CityChests.RoleName(building.Key, i) };
					chest.Entries.AddRange(building.Value[i]);
					foreach (CityStock.Entry entry in CityStock.EntriesFor(CityKind.Mistlands, chest))
					{
						started.Add(entry.Item);
						if (CityFood.DietFood(entry.Item) && entry.Item != CityFood.Cloudberry)
						{
							Assert.True(CityFood.CityMeal(entry.Item, CityFood.Diet.MistlandsFeast), chest.Role + " " + entry.Item);
							Assert.True(CityChests.KeptBy(CityChests.RoleFrom(chest.Role, CityKind.Mistlands), Food(entry.Item)) != null, chest.Role + " " + entry.Item);
						}
					}
				}
			}
			foreach (string food in CityDeliveries.Delivers(CityProfessions.Profession.Chef, CityKind.Mistlands))
			{
				Assert.Contains(food, started);
			}
			Assert.Contains(CityFood.RawFish, started);
			foreach (string plains in new[] { "BarleyFlour", CityFood.LoxMeat, CityFood.LoxPie, "Bread", CityFood.DeerMeat })
			{
				Assert.DoesNotContain(plains, started);
			}
		}

		/// <summary>
		/// Checks that a harbor has the food for a Harvest Festival by its own diets, and not without its hare meat
		/// </summary>
		[Fact]
		public void HoldsFestivalsByItsDiets()
		{
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.MistlandsFeast };
			foreach (string food in new[] { CityFood.CookedSeekerMeat, CityFood.CookedHareMeat, CityFood.CookedFish, CityFood.MistlandsFeast })
			{
				ledger.Stored[food] = 500;
			}
			Assert.True(CityFestival.HasFood(ledger, 14, 6, DayLength, (string food) => BurnTime));
			ledger.Stored[CityFood.CookedHareMeat] = 0;
			Assert.False(CityFestival.HasFood(ledger, 14, 6, DayLength, (string food) => BurnTime));
		}
	}
}
