using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of an Ashlands city's diets - who eats what, where it's kept, who makes and delivers it, its
	/// stockpile and what a new one starts with (see CityFood, CityChests.AshlandsRoles, CityDeliveries and CityStock)
	/// </summary>
	public class AshlandsDietsTests
	{
		/// <summary>
		/// An Ashlands city's two diets
		/// </summary>
		private static readonly CityFood.Diet[] Diets = { CityFood.Diet.Ashlands, CityFood.Diet.AshlandsFeast };

		/// <summary>
		/// How long a day lasts, and the cooked meat and onion soup, in seconds
		/// </summary>
		private const float DayLength = 1800f;
		private const float BurnTime = 1200f;

		/// <summary>
		/// Makes the facts of a food a chest is asked about
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="stack">How many a stack holds</param>
		/// <returns>The facts</returns>
		private static CityChests.Facts Food(string prefab, int stack = 20)
		{
			return(new CityChests.Facts { Prefab = prefab, Group = CityChests.Group.Food, MaxStack = stack });
		}

		/// <summary>
		/// Checks what the PC and NPC Vikings keep up with feasts and without them, and that every food counts as the
		/// city's meals
		/// </summary>
		[Fact]
		public void EachEatsTheirDiet()
		{
			Assert.Equal(new[] { CityFood.CookedAsksvin, CityFood.CookedVolture, CityFood.AshlandsFeast }, CityFood.PCDiet(CityFood.Diet.AshlandsFeast));
			Assert.Equal(new[] { CityFood.CookedAsksvin, CityFood.OnionSoup, CityFood.AshlandsFeast }, CityFood.NPCDiet(CityFood.Diet.AshlandsFeast));
			Assert.Equal(new[] { CityFood.CookedAsksvin, CityFood.CookedVolture, CityFood.OnionSoup }, CityFood.PCDiet(CityFood.Diet.Ashlands));
			Assert.Equal(new[] { CityFood.CookedAsksvin, CityFood.OnionSoup }, CityFood.NPCDiet(CityFood.Diet.Ashlands));
			foreach (CityFood.Diet diet in Diets)
			{
				Assert.Equal(CityKind.Ashlands, CityFood.CityOf(diet));
				Assert.Equal(CityFood.NPCDiet(diet), CityFood.NPCMeals(diet));
				foreach (string food in CityFood.PCDiet(diet))
				{
					Assert.True(CityFood.CityMeal(food, diet), food);
					Assert.True(CityFood.DietFood(food), food);
				}
				foreach (string other in new[] { "CookedLoxMeat", "Bread", CityFood.CookedDeerMeat, CityFood.CookedFish, CityFood.CookedHareMeat })
				{
					Assert.False(CityFood.CityMeal(other, diet), other);
				}
			}
			Assert.Equal(CityFood.Diet.AshlandsFeast, CityFood.DietFor(CityKind.Ashlands, true));
			Assert.Equal(CityFood.Diet.Ashlands, CityFood.DietFor(CityKind.Ashlands, false));
			Assert.Equal(CityFood.Diet.Ashlands, CityFood.NextDiet(CityFood.Diet.AshlandsFeast, 0, 0, 20));
			Assert.Equal(CityFood.Diet.AshlandsFeast, CityFood.NextDiet(CityFood.Diet.Ashlands, 0, 40, 20));
		}

		/// <summary>
		/// Checks that an injured Dvergr eats only cooked asksvin tail
		/// </summary>
		[Fact]
		public void DvergrHealOnAsksvin()
		{
			foreach (string food in new[] { CityFood.CookedAsksvin, CityFood.CookedVolture, CityFood.OnionSoup, CityFood.AshlandsFeast })
			{
				Assert.Equal(food == CityFood.CookedAsksvin, CityFood.HealsDvergr(food, CityKind.Ashlands));
			}
			Assert.False(CityFood.HealsDvergr(CityFood.CookedAsksvin, CityKind.Mistlands));
		}

		/// <summary>
		/// Checks that with feasts the city stockpiles 75 onion soup for its 15 vikings on the PC vikings' diet, which they
		/// eat only while food is very low and the NPC vikings leave in the Cookhouse's chest
		/// </summary>
		[Fact]
		public void StockpilesOnionSoup()
		{
			CityFood.CountDiets(CityKind.Ashlands, false, out int pcs, out int _);
			Assert.Equal(75, CityFood.SharedStockKept(CityFood.Diet.AshlandsFeast, pcs));
			Assert.Equal(0, CityFood.SharedStockKept(CityFood.Diet.Ashlands, pcs));
			Assert.Equal(CityFood.OnionSoup, CityFood.Stockpiled(CityKind.Ashlands));
			Assert.Equal(0, CityFood.DeerMeatKept(CityFood.Diet.AshlandsFeast, CityFood.Level.Enough, pcs));
			Assert.Equal(0, CityFood.DeerMeatWanted(CityFood.Diet.Ashlands, 100, pcs));
			Assert.False(CityFood.Eats(CityFood.OnionSoup, false, false, CityFood.Level.Low, CityFood.Diet.AshlandsFeast, CityKind.Ashlands));
			Assert.True(CityFood.Eats(CityFood.OnionSoup, false, false, CityFood.Level.VeryLow, CityFood.Diet.AshlandsFeast, CityKind.Ashlands));
			Assert.Equal(25, CityFood.PastStockpile("Cookhouse:1", CityFood.OnionSoup, 100, 75));
			Assert.Equal(20, CityFood.PastStockpile("Barracks:3", CityFood.OnionSoup, 20, 75));
			Assert.False(CityFood.LeftForPC(CityFood.OnionSoup, CityFood.Level.Low, true, CityFood.Diet.AshlandsFeast));
			Assert.True(CityFood.LeftForPC(CityFood.CookedAsksvin, CityFood.Level.Low, true, CityFood.Diet.AshlandsFeast));
			Assert.True(CityFood.LeftForPC(CityFood.OnionSoup, CityFood.Level.Low, true, CityFood.Diet.Feast));
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.AshlandsFeast };
			ledger.Stored[CityFood.OnionSoup] = 100;
			ledger.HeldBack[CityFood.OnionSoup] = 75;
			Assert.Equal(75, CityFood.SharedStockHeld(ledger));
		}

		/// <summary>
		/// Checks that everything the cooks make and what it's made from has a chest that keeps it by name, and that no
		/// chest keeps another kind of city's food
		/// </summary>
		[Fact]
		public void ChestsKeepTheCitysFood()
		{
			Dictionary<string, string> chests = new Dictionary<string, string>
			{
				{ "Onion", "Cookhouse:0" },
				{ CityFood.OnionSoup, "Cookhouse:1" },
				{ CityFood.CookedVolture, CityFood.PantryChest },
				{ CityFood.VoltureMeat, CityFood.PantryChest },
				{ CityFood.AsksvinTail, CityFood.LoxMeatChest },
				{ CityFood.CookedAsksvin, "Cookhouse:4" },
				{ CityFood.BerryBroth, CityMageFood.Chest },
				{ CityFood.MarinatedGreens, CityMageFood.Chest },
				{ SapExtractors.Sap, CityChests.SapChest },
				{ CityFood.Fiddlehead, CityChests.MushroomChest },
				{ CityFood.SmokePuff, CityChests.MushroomChest },
				{ QuestLoot.Magecap, CityChests.MushroomChest },
				{ QuestLoot.JotunPuffs, CityChests.MushroomChest },
				{ CityFood.Vineberry, "Bakery:1" },
				{ CityFeasts.AshlandsItem, CityFeasts.Chest },
				{ CityFood.ScorchingMedley, CityFeasts.Chest },
				{ ResourceBook.AshlandsSpice, CityFeasts.Chest }
			};
			foreach (KeyValuePair<string, string> chest in chests)
			{
				CityChests.Kept kept = CityChests.KeptBy(CityChests.RoleFrom(chest.Value, CityKind.Ashlands), Food(chest.Key));
				Assert.True(kept != null && kept.Item == chest.Key, chest.Key);
			}
			foreach (KeyValuePair<string, CityChests.Kept[][]> building in CityChests.Roles)
			{
				for (int i = 0; i < building.Value.Length; i++)
				{
					string name = CityChests.RoleName(building.Key, i);
					foreach (CityChests.Kept kept in CityChests.RoleFrom(name, CityKind.Ashlands))
					{
						Assert.False(kept.Item == "CookedLoxMeat" || kept.Item == "Bread" || kept.Item == CityFood.CookedDeerMeat || kept.Item == CityFood.LoxPie || kept.Item == CityFood.CookedFish, name + " " + kept.Item);
					}
				}
			}
			Assert.Equal(32, CityChests.PantryCookedVoltureSlots + CityChests.PantryVoltureSlots + CityChests.PantryBackupSlots);
			foreach (string role in CityChests.AshlandsRoles.Keys)
			{
				string[] parts = role.Split(':');
				Assert.True(int.Parse(parts[1]) < ChestSigns.NamesFor(parts[0], CityKind.Ashlands).Length, role);
			}
		}

		/// <summary>
		/// Checks that the cooks make the city's own food, each put away in the chest it goes in, and that the chest of
		/// feasts gets its Scorching Medleys and asksvin tails first
		/// </summary>
		[Fact]
		public void CooksMakeItsOwnFood()
		{
			foreach (CityProfessions.Profession cook in new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker })
			{
				string[] made = CityWorkOrders.Makes(cook, CityKind.Ashlands);
				Assert.NotEmpty(made);
				foreach (string food in made)
				{
					Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDeliveries.MadeInto(food), CityKind.Ashlands), Food(food, 10)));
				}
			}
			Assert.DoesNotContain("CookedLoxMeat", CityWorkOrders.Makes(CityProfessions.Profession.Chef, CityKind.Ashlands));
			Assert.DoesNotContain("Bread", CityWorkOrders.Makes(CityProfessions.Profession.Baker, CityKind.Ashlands));
			CityChests.Kept[] feasts = CityChests.RoleFrom(CityFeasts.Chest, CityKind.Ashlands);
			Assert.True(CityFeasts.ShortOf(CityFeasts.Chest, feasts, CityFood.CookedAsksvin, CityFeasts.AshlandsAsksvinKept - 1));
			Assert.False(CityFeasts.ShortOf(CityFeasts.Chest, feasts, CityFood.CookedAsksvin, CityFeasts.AshlandsAsksvinKept));
			Assert.True(CityFeasts.ShortOf(CityFeasts.Chest, feasts, CityFood.ScorchingMedley, 0));
		}

		/// <summary>
		/// Checks that the Chefs deliver the city's own meals from the chests that keep them and the Brewer major healing
		/// mead, and that the Baker delivers and no one fetches anything
		/// </summary>
		[Fact]
		public void ChefDeliversIt()
		{
			string[] delivered = CityDeliveries.Delivers(CityProfessions.Profession.Chef, CityKind.Ashlands);
			Assert.Equal(3, delivered.Length);
			foreach (string food in delivered)
			{
				Assert.Equal(CityProfessions.Profession.Chef, CityWorkOrders.Deliverer(food));
				Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDeliveries.Sources[food], CityKind.Ashlands), Food(food)));
				Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDesigns.TavernName + ":0", CityKind.Ashlands), Food(food)));
				Assert.Contains(food, CityFood.Makes(CityProfessions.Profession.Chef, CityKind.Ashlands));
				Assert.Contains(food, CityRespawnAid.Items(CityFood.Diet.Ashlands));
			}
			Assert.Equal(0, CityDeliveries.Target(CityFood.OnionSoup, 2, 0, DayLength, BurnTime, CityFood.Diet.AshlandsFeast));
			Assert.True(CityDeliveries.Target(CityFood.OnionSoup, 0, 2, DayLength, BurnTime, CityFood.Diet.AshlandsFeast) > 0);
			Assert.Empty(CityDeliveries.Delivers(CityProfessions.Profession.Baker, CityKind.Ashlands));
			Assert.Empty(CityDeliveries.Fetches(CityProfessions.Profession.Chef, CityKind.Ashlands));
			Assert.Contains(CityBrewing.HarborHealingMead, CityDeliveries.Delivers(CityProfessions.Profession.Brewer, CityKind.Ashlands));
			Assert.Equal(new[] { CityBrewing.StaminaMead }, CityBrewing.MadeIn(CityKind.Ashlands));
			Assert.Equal(CityBrewing.StartBase(0, CityKind.Ashlands), CityBrewing.StartBase(1, CityKind.Ashlands));
		}

		/// <summary>
		/// Checks that a new city starts with only its own food, all of it in chests that keep it, with some of everything
		/// its Chefs deliver and its stockpile of soup on top of what's delivered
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
					foreach (CityStock.Entry entry in CityStock.EntriesFor(CityKind.Ashlands, chest))
					{
						started.Add(entry.Item);
						if (CityFood.DietFood(entry.Item) && entry.Item != CityFood.Cloudberry)
						{
							Assert.True(CityFood.CityMeal(entry.Item, CityFood.Diet.AshlandsFeast), chest.Role + " " + entry.Item);
							Assert.True(CityChests.KeptBy(CityChests.RoleFrom(chest.Role, CityKind.Ashlands), Food(entry.Item)) != null, chest.Role + " " + entry.Item);
						}
					}
				}
			}
			foreach (string food in CityDeliveries.Delivers(CityProfessions.Profession.Chef, CityKind.Ashlands))
			{
				Assert.Contains(food, started);
			}
			foreach (string other in new[] { "BarleyFlour", CityFood.LoxMeat, CityFood.LoxPie, "Bread", CityFood.DeerMeat, CityFood.SeekerMeat, CityFood.RawFish })
			{
				Assert.DoesNotContain(other, started);
			}
			CityStock.Chest soup = new CityStock.Chest { Role = "Cookhouse:1" };
			Assert.Contains(CityStock.EntriesFor(CityKind.Ashlands, soup), (CityStock.Entry entry) => entry.Item == CityFood.OnionSoup && entry.Count == 75);
		}
	}
}
