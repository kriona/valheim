using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a Deep North city's diets - who eats what, where it's kept, who makes and delivers it, its
	/// stockpile and what a new one starts with (see CityFood, CityChests.DeepNorthRoles, CityDeliveries and CityStock)
	/// </summary>
	public class DeepNorthDietsTests
	{
		/// <summary>
		/// A Deep North city's two diets
		/// </summary>
		private static readonly CityFood.Diet[] Diets = { CityFood.Diet.DeepNorth, CityFood.Diet.DeepNorthFeast };

		/// <summary>
		/// How long a day lasts, and the cooked meat and blubber, in seconds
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
			Assert.Equal(new[] { CityFood.CookedMoose, CityFood.MeatInBread, CityFood.DeepNorthFeast }, CityFood.PCDiet(CityFood.Diet.DeepNorthFeast));
			Assert.Equal(new[] { CityFood.CookedMoose, CityFood.CookedBlubber, CityFood.DeepNorthFeast }, CityFood.NPCDiet(CityFood.Diet.DeepNorthFeast));
			Assert.Equal(new[] { CityFood.CookedMoose, CityFood.MeatInBread, CityFood.CookedBlubber }, CityFood.PCDiet(CityFood.Diet.DeepNorth));
			Assert.Equal(new[] { CityFood.CookedMoose, CityFood.CookedBlubber }, CityFood.NPCDiet(CityFood.Diet.DeepNorth));
			foreach (CityFood.Diet diet in Diets)
			{
				Assert.Equal(CityKind.DeepNorth, CityFood.CityOf(diet));
				Assert.Equal(CityFood.NPCDiet(diet), CityFood.NPCMeals(diet));
				foreach (string food in CityFood.PCDiet(diet))
				{
					Assert.True(CityFood.CityMeal(food, diet), food);
					Assert.True(CityFood.DietFood(food), food);
				}
				foreach (string other in new[] { "CookedLoxMeat", "Bread", CityFood.CookedDeerMeat, CityFood.CookedFish, CityFood.OnionSoup, CityFood.CookedAsksvin })
				{
					Assert.False(CityFood.CityMeal(other, diet), other);
				}
			}
			Assert.Equal(CityFood.Diet.DeepNorthFeast, CityFood.DietFor(CityKind.DeepNorth, true));
			Assert.Equal(CityFood.Diet.DeepNorth, CityFood.DietFor(CityKind.DeepNorth, false));
			Assert.Equal(CityFood.Diet.DeepNorth, CityFood.NextDiet(CityFood.Diet.DeepNorthFeast, 0, 0, 20));
			Assert.Equal(CityFood.Diet.DeepNorthFeast, CityFood.NextDiet(CityFood.Diet.DeepNorth, 0, 40, 20));
		}

		/// <summary>
		/// Checks that an injured Dvergr eats only cooked seal blubber
		/// </summary>
		[Fact]
		public void DvergrHealOnBlubber()
		{
			foreach (string food in new[] { CityFood.CookedMoose, CityFood.MeatInBread, CityFood.CookedBlubber, CityFood.DeepNorthFeast })
			{
				Assert.Equal(food == CityFood.CookedBlubber, CityFood.HealsDvergr(food, CityKind.DeepNorth));
			}
			Assert.False(CityFood.HealsDvergr(CityFood.CookedBlubber, CityKind.Ashlands));
		}

		/// <summary>
		/// Checks that a PC Viking with none of its own food eats the lingonberries the cooks make things from only in a Deep
		/// North city, and that an NPC Viking leaves them
		/// </summary>
		[Fact]
		public void EatsLingonberriesWithNoFoodOfItsOwn()
		{
			Assert.True(CityFood.Eats(CityFood.Lingonberry, false, true, CityFood.Level.Enough, CityFood.Diet.DeepNorthFeast, CityKind.DeepNorth));
			Assert.False(CityFood.Eats(CityFood.Lingonberry, false, false, CityFood.Level.Enough, CityFood.Diet.DeepNorthFeast, CityKind.DeepNorth));
			Assert.False(CityFood.Eats(CityFood.Lingonberry, true, true, CityFood.Level.Enough, CityFood.Diet.DeepNorthFeast, CityKind.DeepNorth));
			Assert.False(CityFood.Eats(CityFood.Lingonberry, false, true, CityFood.Level.Enough, CityFood.Diet.AshlandsFeast, CityKind.Ashlands));
		}

		/// <summary>
		/// Checks that with feasts the city stockpiles 75 cooked seal blubber for its 15 vikings on the PC vikings' diet,
		/// which they eat only while food is very low and the NPC vikings leave in the Bakery's chest
		/// </summary>
		[Fact]
		public void StockpilesBlubber()
		{
			CityFood.CountDiets(CityKind.DeepNorth, false, out int pcs, out int _);
			Assert.Equal(75, CityFood.SharedStockKept(CityFood.Diet.DeepNorthFeast, pcs));
			Assert.Equal(0, CityFood.SharedStockKept(CityFood.Diet.DeepNorth, pcs));
			Assert.Equal(CityFood.CookedBlubber, CityFood.Stockpiled(CityKind.DeepNorth));
			Assert.Equal(0, CityFood.DeerMeatKept(CityFood.Diet.DeepNorthFeast, CityFood.Level.Enough, pcs));
			Assert.False(CityFood.Eats(CityFood.CookedBlubber, false, false, CityFood.Level.Low, CityFood.Diet.DeepNorthFeast, CityKind.DeepNorth));
			Assert.True(CityFood.Eats(CityFood.CookedBlubber, false, false, CityFood.Level.VeryLow, CityFood.Diet.DeepNorthFeast, CityKind.DeepNorth));
			Assert.Equal(25, CityFood.PastStockpile("Bakery:3", CityFood.CookedBlubber, 100, 75));
			Assert.Equal(20, CityFood.PastStockpile("Barracks:3", CityFood.CookedBlubber, 20, 75));
			Assert.False(CityFood.LeftForPC(CityFood.CookedBlubber, CityFood.Level.Low, true, CityFood.Diet.DeepNorthFeast));
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.DeepNorthFeast };
			ledger.Stored[CityFood.CookedBlubber] = 100;
			ledger.HeldBack[CityFood.CookedBlubber] = 75;
			Assert.Equal(75, CityFood.SharedStockHeld(ledger));
		}

		/// <summary>
		/// Checks that everything the cooks make and what it's made from has a chest that keeps it by name, that no chest
		/// keeps another kind of city's food, and that every chest's sign has a name
		/// </summary>
		[Fact]
		public void ChestsKeepTheCitysFood()
		{
			Dictionary<string, string> chests = new Dictionary<string, string>
			{
				{ CityFood.Poteitr, "Cookhouse:0" },
				{ CityFood.Kale, "Cookhouse:0" },
				{ CityFood.MeatInBread, "Cookhouse:1" },
				{ CityFood.MooseMeat, CityFood.LoxMeatChest },
				{ CityFood.CookedMoose, "Cookhouse:4" },
				{ CityFood.Meatballs, CityMageFood.Chest },
				{ CityFood.OvenPancake, CityMageFood.Chest },
				{ CityFood.Lingonberry, "Bakery:0" },
				{ CityFood.OatFlour, "Bakery:1" },
				{ CityFood.Oat, "Bakery:1" },
				{ CityFood.OatSeeds, "Bakery:1" },
				{ CityFeasts.DeepNorthItem, CityFeasts.Chest },
				{ ResourceBook.DeepNorthSpice, CityFeasts.Chest },
				{ CityFood.CookedBlubber, "Bakery:3" },
				{ CityFood.UnbakedPancake, "Bakery:4" },
				{ CityFood.SealBlubber, CityFood.BlubberChest },
				{ "KaleSeeds", CityChests.FarmingChest },
				{ "PoteitrSeeds", CityChests.FarmingChest },
				{ DeepNorthSupplies.MooseHide, CityChests.CarapaceChest },
				{ DeepNorthSupplies.MooseSinew, CityChests.CarapaceChest },
				{ DeepNorthSupplies.SealPelt, CityChests.CarapaceChest }
			};
			foreach (KeyValuePair<string, string> chest in chests)
			{
				CityChests.Kept kept = CityChests.KeptBy(CityChests.RoleFrom(chest.Value, CityKind.DeepNorth), Food(chest.Key));
				Assert.True(kept != null && kept.Item == chest.Key, chest.Key);
			}
			foreach (KeyValuePair<string, string> hunted in CityFood.Hunted(CityKind.DeepNorth))
			{
				Assert.Equal(chests[hunted.Key], hunted.Value);
			}
			foreach (KeyValuePair<string, CityChests.Kept[][]> building in CityChests.Roles)
			{
				for (int i = 0; i < building.Value.Length; i++)
				{
					string name = CityChests.RoleName(building.Key, i);
					foreach (CityChests.Kept kept in CityChests.RoleFrom(name, CityKind.DeepNorth))
					{
						Assert.False(kept.Item == "CookedLoxMeat" || kept.Item == "Bread" || kept.Item == CityFood.CookedDeerMeat || kept.Item == CityFood.LoxPie || kept.Item == CityFood.OnionSoup, name + " " + kept.Item);
					}
				}
			}
			foreach (string role in CityChests.DeepNorthRoles.Keys)
			{
				string[] parts = role.Split(':');
				string[] names = ChestSigns.NamesFor(parts[0], CityKind.DeepNorth);
				Assert.True(int.Parse(parts[1]) < names.Length && names[int.Parse(parts[1])] != null, role);
			}
		}

		/// <summary>
		/// Checks that the chests of crops have room for what the city keeps of them
		/// </summary>
		[Fact]
		public void CropsFitTheirChests()
		{
			CityChests.Kept[] crops = CityChests.RoleFrom("Cookhouse:0", CityKind.DeepNorth);
			Assert.True(CityChests.Limit(crops, CityChests.KeptBy(crops, Food(CityFood.Poteitr, 50)), 24, 50) >= DeepNorthSupplies.PoteitrKept);
			Assert.True(CityChests.Limit(crops, CityChests.KeptBy(crops, Food(CityFood.Kale, 50)), 24, 50) >= DeepNorthSupplies.KaleKept);
			CityChests.Kept[] oats = CityChests.RoleFrom("Bakery:1", CityKind.DeepNorth);
			Assert.True(CityChests.Limit(oats, CityChests.KeptBy(oats, Food(CityFood.OatFlour, 50)), 24, 50) >= DeepNorthSupplies.OatsKept);
		}

		/// <summary>
		/// Checks that the cooks make the city's own food, each put away in the chest it goes in, and that the chest of
		/// feasts gets its moose meat first
		/// </summary>
		[Fact]
		public void CooksMakeItsOwnFood()
		{
			foreach (CityProfessions.Profession cook in new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker })
			{
				string[] made = CityWorkOrders.Makes(cook, CityKind.DeepNorth);
				Assert.NotEmpty(made);
				foreach (string food in made)
				{
					Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDeliveries.MadeInto(food), CityKind.DeepNorth), Food(food, 10)));
				}
			}
			Assert.Contains(CityFood.Meatballs, CityFood.Makes(CityProfessions.Profession.Chef, CityKind.DeepNorth));
			Assert.Contains(CityFood.OvenPancake, CityFood.Makes(CityProfessions.Profession.Baker, CityKind.DeepNorth));
			Assert.DoesNotContain("Bread", CityWorkOrders.Makes(CityProfessions.Profession.Baker, CityKind.DeepNorth));
			CityChests.Kept[] feasts = CityChests.RoleFrom(CityFeasts.Chest, CityKind.DeepNorth);
			Assert.True(CityFeasts.ShortOf(CityFeasts.Chest, feasts, CityFood.CookedMoose, CityFeasts.DeepNorthMooseKept - 1));
			Assert.False(CityFeasts.ShortOf(CityFeasts.Chest, feasts, CityFood.CookedMoose, CityFeasts.DeepNorthMooseKept));
		}

		/// <summary>
		/// Checks that the Chef and the Baker each deliver the meals they make from the chests that keep them, that they're
		/// what's brought to a player, and that the Brewer makes only stamina mead
		/// </summary>
		[Fact]
		public void CooksDeliverIt()
		{
			foreach (CityProfessions.Profession cook in new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker })
			{
				foreach (string food in CityDeliveries.Delivers(cook, CityKind.DeepNorth))
				{
					Assert.Equal(cook, CityWorkOrders.Deliverer(food));
					Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDeliveries.Sources[food], CityKind.DeepNorth), Food(food)));
					Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDesigns.TavernName + ":0", CityKind.DeepNorth), Food(food)));
					Assert.Contains(food, CityFood.Makes(cook, CityKind.DeepNorth));
					Assert.Contains(food, CityRespawnAid.Items(CityFood.Diet.DeepNorth));
				}
			}
			Assert.Equal(new[] { CityFood.CookedMoose, CityFood.MeatInBread }, CityDeliveries.Delivers(CityProfessions.Profession.Chef, CityKind.DeepNorth));
			Assert.Equal(new[] { CityFood.CookedBlubber }, CityDeliveries.Delivers(CityProfessions.Profession.Baker, CityKind.DeepNorth));
			Assert.Equal(0, CityDeliveries.Target(CityFood.CookedBlubber, 2, 0, DayLength, BurnTime, CityFood.Diet.DeepNorthFeast));
			Assert.True(CityDeliveries.Target(CityFood.CookedBlubber, 0, 2, DayLength, BurnTime, CityFood.Diet.DeepNorthFeast) > 0);
			Assert.Equal(new[] { CityBrewing.StaminaMead }, CityBrewing.MadeIn(CityKind.DeepNorth));
		}

		/// <summary>
		/// Checks that a new city starts with only its own food, all of it in chests that keep it, with some of everything
		/// its cooks deliver and its stockpile of blubber on top of what's delivered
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
					foreach (CityStock.Entry entry in CityStock.EntriesFor(CityKind.DeepNorth, chest))
					{
						started.Add(entry.Item);
						if (CityFood.DietFood(entry.Item) && entry.Item != CityFood.Cloudberry)
						{
							Assert.True(CityFood.CityMeal(entry.Item, CityFood.Diet.DeepNorthFeast), chest.Role + " " + entry.Item);
							Assert.True(CityChests.KeptBy(CityChests.RoleFrom(chest.Role, CityKind.DeepNorth), Food(entry.Item)) != null, chest.Role + " " + entry.Item);
						}
					}
				}
			}
			foreach (string food in new[] { CityFood.CookedMoose, CityFood.MeatInBread, CityFood.CookedBlubber, CityFood.Lingonberry, CityFood.Poteitr, CityFood.Kale, CityFood.OatFlour })
			{
				Assert.Contains(food, started);
			}
			foreach (string other in new[] { "BarleyFlour", CityFood.LoxMeat, CityFood.LoxPie, "Bread", CityFood.DeerMeat, CityFood.OnionSoup })
			{
				Assert.DoesNotContain(other, started);
			}
			CityStock.Chest blubber = new CityStock.Chest { Role = "Bakery:3" };
			Assert.Contains(CityStock.EntriesFor(CityKind.DeepNorth, blubber), (CityStock.Entry entry) => entry.Item == CityFood.CookedBlubber && entry.Count == 75);
		}
	}
}
