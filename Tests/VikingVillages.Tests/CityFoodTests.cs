using System.Collections.Generic;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's diets and food levels (see CityFood)
	/// </summary>
	public class CityFoodTests
	{
		/// <summary>
		/// Checks that a food eaten again once it's 60% worn off is eaten a day's length over 60% of its burn time
		/// times a day, summed over the diet
		/// </summary>
		[Fact]
		public void CountsMealsPerDay()
		{
			Assert.Equal(1800f / 600f, CityFood.MealsPerDay(1800f, new[] { 1000f }), 3);
			Assert.Equal(1800f / 600f + 1800f / 1200f, CityFood.MealsPerDay(1800f, new[] { 1000f, 2000f }), 3);
			// An item that's no food adds nothing
			Assert.Equal(0f, CityFood.MealsPerDay(1800f, new[] { 0f }));
		}

		/// <summary>
		/// Checks the food levels - very low below 2 days and staying so until 3, low below 3
		/// </summary>
		[Fact]
		public void KeepsVeryLowUntilRecovered()
		{
			Assert.Equal(CityFood.Level.Enough, CityFood.LevelFor(3f, CityFood.Level.Enough));
			Assert.Equal(CityFood.Level.Low, CityFood.LevelFor(2.5f, CityFood.Level.Enough));
			Assert.Equal(CityFood.Level.VeryLow, CityFood.LevelFor(1.9f, CityFood.Level.Low));
			Assert.Equal(CityFood.Level.VeryLow, CityFood.LevelFor(2.5f, CityFood.Level.VeryLow));
			Assert.Equal(CityFood.Level.Enough, CityFood.LevelFor(3f, CityFood.Level.VeryLow));
			Assert.Equal(2f, CityFood.Days(200, 100f));
			Assert.Equal(float.MaxValue, CityFood.Days(5, 0f));
		}

		/// <summary>
		/// Checks that a city keeps the food level it last worked out between counts and while none of its vikings are
		/// loaded, and has enough before its first
		/// </summary>
		[Fact]
		public void KeepsLevelWithoutVikings()
		{
			Assert.Equal(CityFood.Level.VeryLow, CityFood.KeptLevel(true, CityFood.Level.VeryLow));
			Assert.Equal(CityFood.Level.Low, CityFood.KeptLevel(true, CityFood.Level.Low));
			Assert.Equal(CityFood.Level.Enough, CityFood.KeptLevel(false, CityFood.Level.VeryLow));
		}

		/// <summary>
		/// Checks that the Farmers eat the PC vikings' diet, working out in the fields, and every other NPC viking the
		/// NPC vikings'
		/// </summary>
		[Fact]
		public void FarmersEatThePCDiet()
		{
			Assert.False(CityFood.OnNPCDiet(true, CityProfessions.Profession.Farmer));
			Assert.True(CityFood.OnNPCDiet(true, CityProfessions.Profession.FarmGuard));
			Assert.True(CityFood.OnNPCDiet(true, CityProfessions.Profession.Tavernkeeper));
			Assert.True(CityFood.OnNPCDiet(true, CityProfessions.Profession.None));
			Assert.False(CityFood.OnNPCDiet(false, CityProfessions.Profession.Hunter));
		}

		/// <summary>
		/// Checks that a full city's vikings are counted by the diet they eat - its 4 Farmers with the PC vikings, and an
		/// NPC Jarl with the other NPC vikings
		/// </summary>
		[Fact]
		public void CountsAFullCitysDiets()
		{
			CityFood.CountDiets(false, out int pcs, out int npcs);
			Assert.Equal(CityBuilder.NPCs - 4, npcs);
			Assert.Equal(CityBuilder.Population, pcs + npcs);
			CityFood.CountDiets(true, out int pcsBesideJarl, out int npcsWithJarl);
			Assert.Equal(npcs + 1, npcsWithJarl);
			Assert.Equal(pcs - 1, pcsBesideJarl);
		}

		/// <summary>
		/// Checks that while the city is low on food, those on the PC vikings' diet eat its backup food - any food no
		/// chest keeps by name - and those on the NPC vikings' diet never do
		/// </summary>
		[Fact]
		public void EatsBackupFoodWhileLow()
		{
			Assert.True(CityFood.BackupFood("CookedMeat"));
			Assert.True(CityFood.BackupFood("Sausages"));
			Assert.False(CityFood.BackupFood("Bread"));
			Assert.False(CityFood.BackupFood("Onion"));
			Assert.False(CityFood.BackupFood(CityFood.Cloudberry));
			Assert.True(CityFood.Eats("CookedMeat", false, false, true));
			Assert.False(CityFood.Eats("CookedMeat", false, false, false));
			Assert.False(CityFood.Eats("CookedMeat", true, false, true));
			Assert.False(CityFood.Eats("Onion", false, false, true));
			Assert.False(CityFood.Eats("Bread", false, false, true));
			Assert.True(CityFood.Eats("LoxPie", false, false, true));
		}

		/// <summary>
		/// Checks that NPC vikings keep up cloudberries as their third food, which PC vikings eat only with none of their
		/// own, and that the city's food is counted without them
		/// </summary>
		[Fact]
		public void CloudberriesForNPCsAndPCsWithout()
		{
			Assert.True(CityFood.InDiet(CityFood.Cloudberry, true));
			Assert.False(CityFood.InDiet(CityFood.Cloudberry, false));
			Assert.True(CityFood.Eats(CityFood.Cloudberry, true, false, false));
			Assert.False(CityFood.Eats(CityFood.Cloudberry, false, false, false));
			Assert.True(CityFood.Eats(CityFood.Cloudberry, false, true, false));
			Assert.False(CityFood.Eats("Bread", false, true, false));
			Assert.True(CityFood.Eats("LoxPie", false, false, false));
			Assert.False(CityFood.CityMeal(CityFood.Cloudberry));
			Assert.True(CityFood.DietFood(CityFood.Cloudberry));
			Assert.True(CityFood.DietFood("LoxPie"));
			Assert.False(CityFood.DietFood("MeadHealthMedium"));
			Assert.Equal(3, CityFood.NPCDiet.Length);
			Assert.DoesNotContain(CityFood.Cloudberry, CityFood.NPCMeals);
		}

		/// <summary>
		/// Checks each diet, and that an NPC viking leaves the onion soup to the PC vikings while the city is low, and
		/// every food once the PC vikings' is gone
		/// </summary>
		[Fact]
		public void PutsPCFirst()
		{
			Assert.True(CityFood.InDiet("LoxPie", false));
			Assert.False(CityFood.InDiet("LoxPie", true));
			Assert.True(CityFood.InDiet("Bread", true));
			Assert.False(CityFood.InDiet("Bread", false));
			Assert.True(CityFood.CityMeal("Bread"));
			Assert.False(CityFood.CityMeal("Raspberry"));
			Assert.False(CityFood.LeftForPC("OnionSoup", CityFood.Level.Enough, true));
			Assert.True(CityFood.LeftForPC("OnionSoup", CityFood.Level.Low, true));
			Assert.False(CityFood.LeftForPC("Bread", CityFood.Level.Low, true));
			Assert.True(CityFood.LeftForPC("Bread", CityFood.Level.VeryLow, false));
		}

		/// <summary>
		/// Checks that a city's viking on the PC vikings' diet eats the Dvergr foods ahead of a weaker food while the
		/// city has enough food, and ahead of a stronger one while it's low, with the rest and the Dvergr foods among
		/// themselves in the usual order
		/// </summary>
		[Fact]
		public void EatsDvergrFoodsFirst()
		{
			foreach (string dvergr in CityFood.DvergrFoods)
			{
				Assert.True(CityFood.KeepUpOrder(dvergr, 80f, 5f, "OnionSoup", 12f, 1f, false, true) < 0);
				Assert.True(CityFood.KeepUpOrder("OnionSoup", 12f, 1f, dvergr, 80f, 5f, false, true) > 0);
				Assert.True(CityFood.KeepUpOrder(dvergr, 80f, 5f, "Backup", 95f, 6f, true, true) < 0);
				Assert.True(CityFood.KeepUpOrder("Backup", 95f, 6f, dvergr, 80f, 5f, true, true) > 0);
			}
			Assert.True(CityFood.KeepUpOrder("OnionSoup", 12f, 1f, "LoxPie", 75f, 4f, false, true) < 0);
			Assert.True(CityFood.KeepUpOrder("OnionSoup", 12f, 1f, "LoxPie", 75f, 4f, true, true) > 0);
			Assert.True(CityFood.KeepUpOrder("MeatPlatter", 80f, 5f, "MisthareSupreme", 85f, 5f, false, true) < 0);
			Assert.True(CityFood.KeepUpOrder("MeatPlatter", 80f, 5f, "MisthareSupreme", 85f, 5f, true, true) > 0);
			Assert.Equal(0, CityFood.KeepUpOrder("MeatPlatter", 80f, 5f, "MeatPlatter", 80f, 5f, false, true));
		}

		/// <summary>
		/// Checks that a city's viking on the PC vikings' diet eats the strongest food first only while the city is low or
		/// very low on food, and that one on the NPC vikings' diet and a traveler never do
		/// </summary>
		[Fact]
		public void EatsTheStrongestFirstOnlyWhileLow()
		{
			Assert.False(CityFood.StrongestFirst(false, false, CityFood.Level.Enough));
			Assert.True(CityFood.StrongestFirst(false, false, CityFood.Level.Low));
			Assert.True(CityFood.StrongestFirst(false, false, CityFood.Level.VeryLow));
			foreach (CityFood.Level level in new[] { CityFood.Level.Enough, CityFood.Level.Low, CityFood.Level.VeryLow })
			{
				Assert.False(CityFood.StrongestFirst(true, false, level));
				Assert.False(CityFood.StrongestFirst(false, true, level));
			}
		}

		/// <summary>
		/// Checks that any other viking keeps to the weakest food first, the Dvergr foods with the rest, or the strongest
		/// </summary>
		[Fact]
		public void OthersEatDvergrFoodsInTurn()
		{
			Assert.True(CityFood.KeepUpOrder("MeatPlatter", 80f, 5f, "OnionSoup", 12f, 1f, false, false) > 0);
			Assert.True(CityFood.KeepUpOrder("MeatPlatter", 80f, 5f, "Backup", 95f, 6f, true, false) > 0);
		}

		/// <summary>
		/// Checks that only a city's PC vikings and Farmers are on the PC vikings' diet, never a village's vikings
		/// </summary>
		[Fact]
		public void OnlyCitysVikingsAreOnThePCDiet()
		{
			Assert.True(CityFood.OnPCDiet(true, false, CityProfessions.Profession.Hunter));
			Assert.True(CityFood.OnPCDiet(true, true, CityProfessions.Profession.Farmer));
			Assert.False(CityFood.OnPCDiet(true, true, CityProfessions.Profession.Tavernkeeper));
			Assert.False(CityFood.OnPCDiet(false, false, CityProfessions.Profession.None));
		}

		/// <summary>
		/// Checks that a viking on its road is told apart by the values it's kept with - by the profession it stands in
		/// for ahead of its own
		/// </summary>
		[Fact]
		public void ReadsTheDietOnTheRoad()
		{
			Assert.False(TripFood.DvergrFoodsFirst(new VillageDeparted.VikingValues()));
			Assert.True(TripFood.DvergrFoodsFirst(OnTheRoad(false, CityProfessions.Profession.Hunter, CityProfessions.Profession.None)));
			Assert.False(TripFood.DvergrFoodsFirst(OnTheRoad(true, CityProfessions.Profession.Tavernkeeper, CityProfessions.Profession.None)));
			Assert.True(TripFood.DvergrFoodsFirst(OnTheRoad(true, CityProfessions.Profession.Farmer, CityProfessions.Profession.None)));
			Assert.True(TripFood.DvergrFoodsFirst(OnTheRoad(true, CityProfessions.Profession.Tavernkeeper, CityProfessions.Profession.Farmer)));
		}

		/// <summary>
		/// Makes the values a city's viking is kept with on its road
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="own">Its own profession</param>
		/// <param name="standIn">The profession it stands in for, or None</param>
		/// <returns>The values</returns>
		private static VillageDeparted.VikingValues OnTheRoad(bool npc, CityProfessions.Profession own, CityProfessions.Profession standIn)
		{
			VillageDeparted.VikingValues values = new VillageDeparted.VikingValues();
			values.Ints.Add(new KeyValuePair<int, int>(CityFolk.TownsfolkKey, 1));
			values.Ints.Add(new KeyValuePair<int, int>(CityProfessions.ProfessionKey, (int)own));
			values.Ints.Add(new KeyValuePair<int, int>(VillageDeparted.PrefabValueKey, (npc ? VikingCore.NPCPrefabHash : VikingCore.PCPrefabHash)));
			if (standIn != CityProfessions.Profession.None)
			{
				values.Ints.Add(new KeyValuePair<int, int>(CityStandIns.StandInKey, (int)standIn + 1));
			}
			return(values);
		}

		/// <summary>
		/// Checks that the Chef and Baker each make their own foods, each with a chest it's delivered from, and no one
		/// else makes any
		/// </summary>
		[Fact]
		public void ChefAndBakerMakeOwnFoods()
		{
			Assert.Equal(new[] { "CookedLoxMeat", "OnionSoup" }, CityFood.Makes(CityProfessions.Profession.Chef));
			Assert.Equal(new[] { "Bread", "LoxPie" }, CityFood.Makes(CityProfessions.Profession.Baker));
			Assert.Empty(CityFood.Makes(CityProfessions.Profession.Farmer));
			foreach (CityProfessions.Profession profession in new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker })
			{
				foreach (string food in CityFood.Makes(profession))
				{
					Assert.True(CityDeliveries.Sources.ContainsKey(food), food + " has no chest");
				}
			}
		}

		/// <summary>
		/// Checks that the Chef sees only to the stations that cook lox meat and the Baker only to the oven, and that no
		/// one else sees to any
		/// </summary>
		[Fact]
		public void CooksSeeOnlyToOwnStations()
		{
			Assert.True(CityFood.Makes(CityProfessions.Profession.Chef, "CookedLoxMeat"));
			Assert.False(CityFood.Makes(CityProfessions.Profession.Chef, "CookedMeat"));
			Assert.False(CityFood.Makes(CityProfessions.Profession.Chef, "Bread"));
			Assert.True(CityFood.Makes(CityProfessions.Profession.Baker, "Bread"));
			Assert.True(CityFood.Makes(CityProfessions.Profession.Baker, "LoxPie"));
			Assert.False(CityFood.Makes(CityProfessions.Profession.Baker, "CookedLoxMeat"));
			Assert.False(CityFood.Makes(CityProfessions.Profession.Farmer, "CookedLoxMeat"));
			Assert.False(CityFood.Makes(CityProfessions.Profession.Chef, null));
		}

		/// <summary>
		/// Checks that a city's chests hold back raw food only for the meals its Chef and Baker make, and a village's for
		/// every meal
		/// </summary>
		[Fact]
		public void HoldsBackOnlyForCityMeals()
		{
			Assert.True(CityFood.AnyMakes("OnionSoup"));
			Assert.True(CityFood.AnyMakes("Bread"));
			Assert.False(CityFood.AnyMakes("FishAndBread"));
			Assert.False(CityFood.AnyMakes(null));
			Assert.True(CityFood.HoldsBackFor(true, "LoxPie"));
			Assert.True(CityFood.HoldsBackFor(true, "Bread"));
			Assert.False(CityFood.HoldsBackFor(true, "FishAndBread"));
			Assert.False(CityFood.HoldsBackFor(true, "Sausages"));
			Assert.True(CityFood.HoldsBackFor(false, "FishAndBread"));
			Assert.True(CityFood.HoldsBackFor(false, "Sausages"));
		}

		/// <summary>
		/// Checks that a city wants as much lox meat as fills the Cookhouse's chest of it, and that only the Hunters hunt
		/// for food while the Farmers and Farm Guards slaughter
		/// </summary>
		[Fact]
		public void WantsChestOfLoxMeat()
		{
			Assert.Equal(24 * 20, CityFood.LoxMeatWanted(24, 20));
			Assert.True(CityChores.Takes(CityProfessions.Profession.Hunter, CityChores.Chore.Food));
			Assert.False(CityChores.Takes(CityProfessions.Profession.FarmGuard, CityChores.Chore.Food));
			Assert.True(CityChores.Takes(CityProfessions.Profession.FarmGuard, CityChores.Chore.Butcher));
			Assert.True(CityChores.Takes(CityProfessions.Profession.Farmer, CityChores.Chore.Butcher));
		}
	}
}
