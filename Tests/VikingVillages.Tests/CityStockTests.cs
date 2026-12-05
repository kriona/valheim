using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the food a new city's chests start with (see CityStock)
	/// </summary>
	public class CityStockTests
	{
		/// <summary>
		/// How long a day lasts, in seconds
		/// </summary>
		private const float DayLength = 1800f;

		/// <summary>
		/// How many of each of the city's meals make a stack, and how long each lasts, in seconds, as the game has them
		/// </summary>
		private static readonly Dictionary<string, int> StackSizes = new Dictionary<string, int>
		{
			{ "Bread", 20 },
			{ "CookedLoxMeat", 20 },
			{ "LoxPie", 10 },
			{ "OnionSoup", 10 }
		};
		private static readonly Dictionary<string, float> BurnTimes = new Dictionary<string, float>
		{
			{ "Bread", 1500f },
			{ "CookedLoxMeat", 1200f },
			{ "LoxPie", 1800f },
			{ "OnionSoup", 1200f }
		};

		/// <summary>
		/// The houses whose misc chests start with their vikings' food - the Jarl's and the six shopkeepers'
		/// </summary>
		private static readonly string[] Houses = { "Jarl", "Bakery", "Cookhouse", "Brewery", CityHomes.SmithName, "Shop", CityHomes.WeaverName };

		/// <summary>
		/// Works out how many of a meal an entry puts in a chest
		/// </summary>
		/// <param name="entry">The entry, of one of the city's meals</param>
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
						meals += (CityFood.CityMeal(entry.Item) ? copies * Meals(entry) : 0);
					}
				}
			}
			// Every slot's viking, and the Jarl, an NPC viking
			int pcs = 0;
			int npcs = 1;
			foreach (CityProfessions.Slot slot in CityProfessions.Slots)
			{
				pcs += (slot.NPC ? 0 : slot.Count);
				npcs += (slot.NPC ? slot.Count : 0);
			}
			Assert.Equal(CityBuilder.Population, pcs + npcs);
			float pcMeals = CityFood.MealsPerDay(DayLength, System.Array.ConvertAll(CityFood.PCDiet, (string food) => BurnTimes[food]));
			float npcMeals = CityFood.MealsPerDay(DayLength, System.Array.ConvertAll(CityFood.NPCDiet, (string food) => BurnTimes[food]));
			float days = CityFood.Days(meals, pcs * pcMeals + npcs * npcMeals);
			Assert.Equal(CityFood.Level.Enough, CityFood.LevelFor(days, CityFood.Level.VeryLow));
			Assert.True(days >= CityFood.LowDays + 0.5f, "a new city starts with " + days.ToString("F1") + " days of meals");
		}

		/// <summary>
		/// Checks that no chest starts with more of a meal than it keeps, so each of its meals and meads has room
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
						if (!CityFood.CityMeal(entry.Item))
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
		/// Checks that each house's misc chest starts with 3 days of each of the city's meals for its 2 vikings - as much
		/// as the Chef and Baker deliver to it
		/// </summary>
		[Fact]
		public void StocksHousesThreeDays()
		{
			foreach (string house in Houses)
			{
				List<CityStock.Entry> entries = new List<CityStock.Entry>();
				foreach (CityStock.Entry[] chest in CityStock.Buildings[house])
				{
					entries.AddRange(chest);
				}
				foreach (string food in StackSizes.Keys)
				{
					CityStock.Entry entry = entries.Find((CityStock.Entry found) => found.Item == food && found.Household);
					Assert.True(entry != null, house + " starts with no " + food);
					Assert.Equal(CityDeliveries.Target(food, CityStock.HousePCs, CityStock.HouseNPCs, DayLength, BurnTimes[food]), Meals(entry));
				}
			}
			// 3 days of onion soup for both, eaten every 720 seconds of an 1800-second day
			Assert.Equal(15, CityStock.CountOf(new CityStock.Entry { Item = "OnionSoup", Household = true }, 10, DayLength, 1200f));
			Assert.Equal(40, CityStock.CountOf(new CityStock.Entry { Item = "OnionSoup", Count = 4, Stacks = true }, 10, DayLength, 1200f));
			Assert.Equal(4, CityStock.CountOf(new CityStock.Entry { Item = "Tankard", Count = 4 }, 10, DayLength, 0f));
		}
	}
}
