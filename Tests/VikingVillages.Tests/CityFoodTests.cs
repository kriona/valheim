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
			CityFood.CountDiets(CityKind.Plains, false, out int pcs, out int npcs);
			Assert.Equal(CityKind.Plains.NPCs - 4, npcs);
			Assert.Equal(CityKind.Plains.Population, pcs + npcs);
			CityFood.CountDiets(CityKind.Plains, true, out int pcsBesideJarl, out int npcsWithJarl);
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
			Assert.True(CityFood.Eats("CookedMeat", false, false, CityFood.Level.Low, CityFood.Diet.Deer));
			Assert.False(CityFood.Eats("CookedMeat", false, false, CityFood.Level.Enough, CityFood.Diet.Deer));
			Assert.False(CityFood.Eats("CookedMeat", true, false, CityFood.Level.Low, CityFood.Diet.Deer));
			Assert.False(CityFood.Eats("Onion", false, false, CityFood.Level.Low, CityFood.Diet.Deer));
			Assert.False(CityFood.Eats("Bread", false, false, CityFood.Level.Low, CityFood.Diet.Deer));
			Assert.True(CityFood.Eats(CityFood.CookedDeerMeat, false, false, CityFood.Level.Low, CityFood.Diet.Deer));
		}

		/// <summary>
		/// Checks that the deer diet eats the cooked deer meat as a meal, that the feast diet eats the Plains feast in its
		/// place and stockpiles it, and that neither has lox meat pies as a meal
		/// </summary>
		[Fact]
		public void EachDietHasItsThirdFood()
		{
			Assert.Equal(new[] { "OnionSoup", "CookedLoxMeat", CityFood.CookedDeerMeat }, CityFood.PCDiet(CityFood.Diet.Deer));
			Assert.Equal(new[] { "OnionSoup", "CookedLoxMeat", CityFood.PlainsFeast }, CityFood.PCDiet(CityFood.Diet.Feast));
			Assert.Equal(CityFood.Diet.Feast, CityFood.StartingDiet);
			Assert.True(CityFood.CityMeal(CityFood.CookedDeerMeat, CityFood.Diet.Deer));
			Assert.False(CityFood.CityMeal(CityFood.CookedDeerMeat, CityFood.Diet.Feast));
			Assert.False(CityFood.BackupFood(CityFood.CookedDeerMeat));
			Assert.Equal(0, CityFood.Eaten(CityFood.CookedDeerMeat, 1f, 52, 16, 1800f, 1200f, CityFood.Diet.Feast));
			Assert.Equal(130, CityFood.Eaten(CityFood.CookedDeerMeat, 1f, 52, 16, 1800f, 1200f, CityFood.Diet.Deer));
			foreach (CityFood.Diet diet in new[] { CityFood.Diet.Deer, CityFood.Diet.Feast })
			{
				Assert.False(CityFood.CityMeal("LoxPie", diet));
				Assert.True(CityFood.InDiet("Bread", true, diet));
			}
		}

		/// <summary>
		/// Checks that a city's diet changes only once its counts have called for it for half a minute without a break,
		/// and that a count made long after the last, as when the city was unloaded between, starts over
		/// </summary>
		[Fact]
		public void ChangesDietsOnceCountsSettle()
		{
			CityFood.DietCall? call = null;
			for (float now = 100f; now < 130f; now += 5f)
			{
				call = CityFood.CallFor(call, now);
				Assert.False(call.Value.Settled);
			}
			Assert.True(CityFood.CallFor(call, 130f).Settled);
			CityFood.DietCall late = CityFood.CallFor(call, 3000f);
			Assert.Equal(3000f, late.Since);
			Assert.False(late.Settled);
		}

		/// <summary>
		/// Checks that a city leaves the feast diet only with under a day of feasts and no spice, that it goes back with 3
		/// days of feasts and spice between them, and that it stays on either in between
		/// </summary>
		[Fact]
		public void ChangesDietsByFeastsAndSpice()
		{
			const CityFood.Diet Deer = CityFood.Diet.Deer;
			const CityFood.Diet Feast = CityFood.Diet.Feast;
			Assert.Equal(Feast, CityFood.NextDiet(Feast, 52, 0, 52));
			Assert.Equal(Deer, CityFood.NextDiet(Feast, 51, 0, 52));
			Assert.Equal(Feast, CityFood.NextDiet(Feast, 0, 1, 52));
			Assert.Equal(Deer, CityFood.NextDiet(Deer, 0, 15, 52));
			Assert.Equal(Feast, CityFood.NextDiet(Deer, 0, 16, 52));
			Assert.Equal(Feast, CityFood.NextDiet(Deer, 156, 0, 52));
			Assert.Equal(Deer, CityFood.NextDiet(Deer, 100, 5, 52));
			Assert.Equal(Feast, CityFood.NextDiet(Deer, 100, 6, 52));
			// Nothing changes back right after a change
			for (int servings = 0; servings < 200; servings++)
			{
				for (int spice = 0; spice < 20; spice++)
				{
					CityFood.Diet now = CityFood.NextDiet(Feast, servings, spice, 52);
					Assert.Equal(now, CityFood.NextDiet(now, servings, spice, 52));
					now = CityFood.NextDiet(Deer, servings, spice, 52);
					Assert.Equal(now, CityFood.NextDiet(now, servings, spice, 52));
				}
			}
		}

		/// <summary>
		/// Checks that each of the PC diet's vikings eats one serving of a feast a day
		/// </summary>
		[Fact]
		public void EatsAServingADay()
		{
			Assert.Equal(52, CityFood.Eaten(CityFood.PlainsFeast, 1f, 52, 11, 1800f, 3000f, CityFood.Diet.Feast));
			Assert.Equal(0, CityFood.Eaten(CityFood.PlainsFeast, 1f, 52, 11, 1800f, 3000f, CityFood.Diet.Deer));
		}

		/// <summary>
		/// Checks that a city on the feast diet keeps 5 cooked deer meat for each viking on the PC vikings' diet, eaten
		/// only once its food is very low, and that the deer diet keeps none back
		/// </summary>
		[Fact]
		public void StockpilesDeerMeatOnTheFeastDiet()
		{
			Assert.Equal(260, CityFood.DeerMeatKept(CityFood.Diet.Feast, CityFood.Level.Enough, 52));
			Assert.Equal(260, CityFood.DeerMeatKept(CityFood.Diet.Feast, CityFood.Level.Low, 52));
			Assert.Equal(0, CityFood.DeerMeatKept(CityFood.Diet.Feast, CityFood.Level.VeryLow, 52));
			Assert.Equal(0, CityFood.DeerMeatKept(CityFood.Diet.Deer, CityFood.Level.Enough, 52));
			Assert.False(CityFood.Eats(CityFood.CookedDeerMeat, false, false, CityFood.Level.Low, CityFood.Diet.Feast));
			Assert.True(CityFood.Eats(CityFood.CookedDeerMeat, false, false, CityFood.Level.VeryLow, CityFood.Diet.Feast));
			Assert.False(CityFood.Eats(CityFood.CookedDeerMeat, true, false, CityFood.Level.VeryLow, CityFood.Diet.Feast));
		}

		/// <summary>
		/// Checks that the Chef cooks deer meat only up to the emergency stockpile on the feast diet, however much more the
		/// pantry has room for, and until the pantry is full on the deer diet
		/// </summary>
		[Fact]
		public void CooksDeerMeatUpToTheStockpile()
		{
			Assert.Equal(0, CityFood.CookedDeerRoom(CityFood.Diet.Feast, 60, 260, 52));
			Assert.Equal(0, CityFood.CookedDeerRoom(CityFood.Diet.Feast, 40, 280, 52));
			Assert.Equal(100, CityFood.CookedDeerRoom(CityFood.Diet.Feast, 160, 160, 52));
			Assert.Equal(30, CityFood.CookedDeerRoom(CityFood.Diet.Feast, 30, 160, 52));
			Assert.Equal(60, CityFood.CookedDeerRoom(CityFood.Diet.Deer, 60, 260, 52));
		}

		/// <summary>
		/// Checks that a cook picks the foods the city has the least of, all of them when they're even
		/// </summary>
		[Fact]
		public void PicksTheScarcestFoods()
		{
			Assert.Equal(new List<int> { 1 }, CityFood.Scarcest(new List<int> { 200, 50, 120 }));
			Assert.Equal(new List<int> { 0, 2 }, CityFood.Scarcest(new List<int> { 50, 120, 50 }));
			Assert.Empty(CityFood.Scarcest(new List<int>()));
		}

		/// <summary>
		/// Checks that a cook makes a meal ahead of cooking once the city is a quarter day further behind on it, goes on
		/// until it has caught up, and cooks on while food is low or no one eats what it would cook
		/// </summary>
		/// <param name="level">The city's food level</param>
		/// <param name="mealDays">How many days of the meal the city has</param>
		/// <param name="cookedDays">How many days it has of the food the cook would cook next</param>
		/// <param name="catchingUp">Whether the cook is making the meal ahead of cooking already</param>
		/// <param name="expected">Whether it makes the meal first</param>
		[Theory]
		[InlineData("Enough", 0.5f, 7.9f, false, true)]
		[InlineData("Enough", 2.7f, 3f, false, true)]
		[InlineData("Enough", 2.8f, 3f, false, false)]
		[InlineData("Enough", 2.8f, 3f, true, true)]
		[InlineData("Enough", 3f, 3f, true, false)]
		[InlineData("Enough", 5f, 3f, false, false)]
		[InlineData("Low", 0.5f, 7.9f, false, false)]
		[InlineData("Low", 0.5f, 7.9f, true, false)]
		[InlineData("VeryLow", 0f, 2f, false, false)]
		[InlineData("Enough", 0.5f, float.MaxValue, false, false)]
		public void MakesTheMealFirstWhileItIsBehind(string level, float mealDays, float cookedDays, bool catchingUp, bool expected)
		{
			Assert.Equal(expected, CityFood.MealFirst((CityFood.Level)System.Enum.Parse(typeof(CityFood.Level), level), mealDays, cookedDays, catchingUp));
		}

		/// <summary>
		/// Checks that the days a food lasts go by who eats it - as much onion soup, which the whole city eats, lasts
		/// fewer days than cooked lox meat, which only those on the PC vikings' diet do
		/// </summary>
		[Fact]
		public void DaysGoByWhoEatsTheFood()
		{
			float soup = CityFood.Days(520, CityFood.Eaten("OnionSoup", 1f, 52, 11, 1800f, 1200f, CityFood.Diet.Deer));
			float lox = CityFood.Days(520, CityFood.Eaten("CookedLoxMeat", 1f, 52, 11, 1800f, 1200f, CityFood.Diet.Deer));
			Assert.Equal(3.29f, soup, 0.01f);
			Assert.Equal(4f, lox, 0.01f);
			Assert.Equal(float.MaxValue, CityFood.Days(260, CityFood.Eaten(CityFood.CookedDeerMeat, 1f, 52, 11, 1800f, 1200f, CityFood.Diet.Feast)));
		}

		/// <summary>
		/// Checks that NPC vikings keep up cloudberries as their third food, which PC vikings eat only with none of their
		/// own, and that the city's food is counted without them
		/// </summary>
		[Fact]
		public void CloudberriesForNPCsAndPCsWithout()
		{
			Assert.True(CityFood.InDiet(CityFood.Cloudberry, true, CityFood.Diet.Deer));
			Assert.False(CityFood.InDiet(CityFood.Cloudberry, false, CityFood.Diet.Deer));
			Assert.True(CityFood.Eats(CityFood.Cloudberry, true, false, CityFood.Level.Enough, CityFood.Diet.Deer));
			Assert.False(CityFood.Eats(CityFood.Cloudberry, false, false, CityFood.Level.Enough, CityFood.Diet.Deer));
			Assert.True(CityFood.Eats(CityFood.Cloudberry, false, true, CityFood.Level.Enough, CityFood.Diet.Deer));
			Assert.False(CityFood.Eats("Bread", false, true, CityFood.Level.Enough, CityFood.Diet.Deer));
			Assert.True(CityFood.Eats(CityFood.CookedDeerMeat, false, false, CityFood.Level.Enough, CityFood.Diet.Deer));
			Assert.False(CityFood.CityMeal(CityFood.Cloudberry, CityFood.Diet.Deer));
			Assert.True(CityFood.DietFood(CityFood.Cloudberry));
			Assert.True(CityFood.DietFood(CityFood.CookedDeerMeat));
			Assert.False(CityFood.DietFood("MeadHealthMedium"));
			Assert.Equal(3, CityFood.NPCDiet(CityFood.Diet.Deer).Length);
			Assert.DoesNotContain(CityFood.Cloudberry, CityFood.NPCMeals(CityFood.Diet.Deer));
		}

		/// <summary>
		/// Checks each diet, and that an NPC viking leaves the onion soup to the PC vikings while the city is low, and
		/// every food once the PC vikings' is gone
		/// </summary>
		[Fact]
		public void PutsPCFirst()
		{
			Assert.True(CityFood.InDiet(CityFood.CookedDeerMeat, false, CityFood.Diet.Deer));
			Assert.False(CityFood.InDiet(CityFood.CookedDeerMeat, true, CityFood.Diet.Deer));
			Assert.True(CityFood.InDiet("Bread", true, CityFood.Diet.Deer));
			Assert.False(CityFood.InDiet("Bread", false, CityFood.Diet.Deer));
			Assert.True(CityFood.CityMeal("Bread", CityFood.Diet.Deer));
			Assert.False(CityFood.CityMeal("Raspberry", CityFood.Diet.Deer));
			Assert.False(CityFood.LeftForPC("OnionSoup", CityFood.Level.Enough, true, CityFood.Diet.Deer));
			Assert.True(CityFood.LeftForPC("OnionSoup", CityFood.Level.Low, true, CityFood.Diet.Deer));
			Assert.False(CityFood.LeftForPC("Bread", CityFood.Level.Low, true, CityFood.Diet.Deer));
			Assert.True(CityFood.LeftForPC("Bread", CityFood.Level.VeryLow, false, CityFood.Diet.Deer));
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
		/// Checks that the Chef and Baker each make their own foods, each with a chest it goes in, and no one
		/// else makes any
		/// </summary>
		[Fact]
		public void ChefAndBakerMakeOwnFoods()
		{
			Assert.Equal(new[] { "CookedLoxMeat", CityFood.CookedDeerMeat, "OnionSoup" }, CityFood.Makes(CityProfessions.Profession.Chef));
			Assert.Equal(new[] { CityFeasts.Item, CityFood.LoxPie, "Bread" }, CityFood.Makes(CityProfessions.Profession.Baker));
			Assert.Empty(CityFood.Makes(CityProfessions.Profession.Farmer));
			foreach (CityProfessions.Profession profession in new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker })
			{
				foreach (string food in CityFood.Makes(profession))
				{
					Assert.True(CityDeliveries.MadeInto(food) != null, food + " has no chest");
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
			Assert.True(CityFood.Makes(CityProfessions.Profession.Chef, CityFood.CookedDeerMeat));
			Assert.True(CityFood.Makes(CityProfessions.Profession.Baker, CityFood.LoxPie));
			Assert.False(CityFood.Makes(CityProfessions.Profession.Baker, "CookedLoxMeat"));
			Assert.False(CityFood.Makes(CityProfessions.Profession.Farmer, "CookedLoxMeat"));
			Assert.False(CityFood.Makes(CityProfessions.Profession.Chef, (string)null));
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
			Assert.True(CityFood.HoldsBackFor(true, CityFood.LoxPie));
			Assert.True(CityFood.HoldsBackFor(true, "Bread"));
			Assert.False(CityFood.HoldsBackFor(true, "FishAndBread"));
			Assert.False(CityFood.HoldsBackFor(true, "Sausages"));
			Assert.True(CityFood.HoldsBackFor(false, "FishAndBread"));
			Assert.True(CityFood.HoldsBackFor(false, "Sausages"));
		}

		/// <summary>
		/// Checks that the Chef's and Baker's foods under way are counted once - unbaked food as what it bakes into, and
		/// feasts and food on the stations or out of the chests - leaving out flour, raw meat, food in the chests already
		/// and what the ledger counts as carried or lying but isn't on its way to a chest
		/// </summary>
		[Fact]
		public void CountsFoodUnderWayOnce()
		{
			CityLedger ledger = new CityLedger();
			ledger.Stored["LoxPieUncooked"] = 8;
			ledger.Stored[CityFood.LoxPie] = 17;
			ledger.Stored["BarleyFlour"] = 100;
			ledger.Stored["LoxMeat"] = 400;
			ledger.Carried["Bread"] = 30;
			ledger.Lying["LoxPieUncooked"] = 5;
			Dictionary<string, int> onStations = new Dictionary<string, int> { { CityFood.LoxPie, 4 }, { "CookedLoxMeat", 5 }, { "Coal", 1 } };
			Dictionary<string, int> outOfChests = new Dictionary<string, int> { { CityFood.LoxPie, 6 }, { "LoxPieUncooked", 2 }, { "BreadDough", 10 }, { "BarleyFlour", 50 }, { "LoxMeat", 20 }, { CityFeasts.Item, 4 } };
			CityFood.CountUnderWay(ledger, onStations, outOfChests);
			Assert.Equal(new Dictionary<string, int> { { "Bread", 10 }, { CityFood.LoxPie, 10 } }, ledger.Brewing);
			Assert.Equal(new Dictionary<string, int> { { CityFood.LoxPie, 10 }, { "CookedLoxMeat", 5 }, { CityFeasts.Item, 4 } }, ledger.Coming);
		}

		/// <summary>
		/// Checks that the Baker's order for feasts closes once those it carries fill the chest
		/// </summary>
		[Fact]
		public void MakesNoFeastsPastThoseCarried()
		{
			CityLedger ledger = new CityLedger();
			ledger.Room[CityFeasts.Item] = 4;
			CityFood.CountUnderWay(ledger, new Dictionary<string, int>(), new Dictionary<string, int> { { CityFeasts.Item, 4 } });
			Assert.Equal(0, CityWorkOrders.MakeRoom(ledger, CityFeasts.Item, 4));
		}

		/// <summary>
		/// Checks that a city wants as much lox meat as fills the Cookhouse's chest of it, and that only the Hunters hunt
		/// for food while the Farmers and Farm Guards slaughter
		/// </summary>
		[Fact]
		public void WantsChestOfLoxMeat()
		{
			KeyValuePair<string, string> lox = Assert.Single(CityFood.Hunted(CityKind.Plains));
			Assert.Equal(CityFood.LoxMeat, lox.Key);
			Assert.Equal(24 * 20, CityFood.MeatWanted(lox, CityKind.Plains, 24, 20));
			Assert.True(CityChores.Takes(CityProfessions.Profession.Hunter, CityChores.Chore.Food));
			Assert.False(CityChores.Takes(CityProfessions.Profession.FarmGuard, CityChores.Chore.Food));
			Assert.True(CityChores.Takes(CityProfessions.Profession.FarmGuard, CityChores.Chore.Butcher));
			Assert.True(CityChores.Takes(CityProfessions.Profession.Farmer, CityChores.Chore.Butcher));
		}
	}
}
