using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which city professions take on which chores (see CityChores)
	/// </summary>
	public class CityChoresTests
	{
		/// <summary>
		/// Checks a profession's chores against CITIES.md's Professions
		/// </summary>
		/// <param name="profession">The profession's name</param>
		/// <param name="chore">The chore's name</param>
		/// <param name="takes">Whether it takes it on</param>
		[Theory]
		[InlineData("Chef", "Cook", true)]
		[InlineData("Baker", "Meal", true)]
		[InlineData("Baker", "Mill", true)]
		[InlineData("Watch", "Cook", false)]
		[InlineData("Farmer", "Farm", true)]
		[InlineData("FarmGuard", "Farm", true)]
		[InlineData("FarmGuard", "Cart", true)]
		[InlineData("MaintenanceWorker", "Boats", true)]
		[InlineData("FarmGuard", "Boats", false)]
		[InlineData("Hunter", "Hunt", true)]
		[InlineData("Adventurer", "Hunt", false)]
		[InlineData("Forager", "Forage", true)]
		[InlineData("Woodcutter", "ShopWood", true)]
		[InlineData("Woodcutter", "Stock", false)]
		[InlineData("MaintenanceWorker", "Stock", false)]
		[InlineData("MaintenanceWorker", "Repair", true)]
		[InlineData("MaintenanceWorker", "Lights", true)]
		[InlineData("MaintenanceWorker", "Trees", true)]
		[InlineData("MaintenanceWorker", "RefineryGate", true)]
		[InlineData("Smith", "RefineryGate", false)]
		[InlineData("MaintenanceWorker", "FeedValkyrie", true)]
		[InlineData("Watch", "FeedValkyrie", false)]
		[InlineData("MaintenanceWorker", "FuelShield", true)]
		[InlineData("Farmer", "FuelShield", false)]
		[InlineData("Woodcutter", "Trees", false)]
		[InlineData("MaintenanceWorker", "Flour", true)]
		[InlineData("MaintenanceWorker", "Mill", false)]
		[InlineData("Farmer", "Flour", false)]
		[InlineData("Brewer", "Hive", true)]
		[InlineData("Brewer", "Honey", true)]
		[InlineData("Forager", "Honey", false)]
		[InlineData("Merchant", "Trade", true)]
		[InlineData("Smith", "Goal", true)]
		[InlineData("Jarl", "Repair", false)]
		[InlineData("Jarl", "IdleDeliver", true)]
		[InlineData("Jarl", "Deliver", false)]
		[InlineData("MaintenanceWorker", "IdleDeliver", false)]
		[InlineData("MaintenanceWorker", "Torch", false)]
		[InlineData("MaintenanceWorker", "Chests", false)]
		[InlineData("MaintenanceWorker", "TakeDown", false)]
		public void TakesOwnChores(string profession, string chore, bool takes)
		{
			CityProfessions.Profession who = (CityProfessions.Profession)System.Enum.Parse(typeof(CityProfessions.Profession), profession);
			CityChores.Chore what = (CityChores.Chore)System.Enum.Parse(typeof(CityChores.Chore), chore);
			Assert.Equal(takes, CityChores.Takes(who, what));
		}

		/// <summary>
		/// Checks that a profession takes on its chores only in its work time
		/// </summary>
		[Fact]
		public void ChoresOnlyAtWork()
		{
			Assert.True(CityChores.TakesNow(CityProfessions.Profession.Chef, CitySchedule.Activity.Work, CityChores.Chore.Cook));
			Assert.False(CityChores.TakesNow(CityProfessions.Profession.Chef, CitySchedule.Activity.Free, CityChores.Chore.Cook));
			Assert.False(CityChores.TakesNow(CityProfessions.Profession.Chef, CitySchedule.Activity.WakeUp, CityChores.Chore.Cook));
		}

		/// <summary>
		/// Checks that a city's vikings leave its wild plants growing but for one thing crafting is short of, and a
		/// village's pick them all
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="only">The one thing the viking is after, or null</param>
		/// <param name="picks">Whether it picks wild plants</param>
		[Theory]
		[InlineData(true, null, false)]
		[InlineData(true, "Flint", true)]
		[InlineData(false, null, true)]
		[InlineData(false, "Flint", true)]
		public void LeavesACitysWildPlants(bool city, string only, bool picks)
		{
			Assert.Equal(picks, CityChores.PicksWild(city, only));
		}

		/// <summary>
		/// Checks that a city's Foragers leave the honey to a living Brewer, and take it themselves with none about
		/// </summary>
		[Fact]
		public void ForagersTakeTheHoneyOnlyWithoutABrewer()
		{
			Assert.True(CityChores.LeavesHoney(new List<CityProfessions.Profession> { CityProfessions.Profession.Forager, CityProfessions.Profession.Brewer }));
			Assert.False(CityChores.LeavesHoney(new List<CityProfessions.Profession> { CityProfessions.Profession.Forager, CityProfessions.Profession.Chef }));
			Assert.False(CityChores.LeavesHoney(new List<CityProfessions.Profession>()));
		}

		/// <summary>
		/// Checks that the Farmers and the Baker grind at the windmills but don't spin, the Weaver spins but doesn't
		/// grind, and no other profession works either
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="station">The station's prefab name</param>
		/// <param name="works">Whether it works there</param>
		[Theory]
		[InlineData("Farmer", "windmill", true)]
		[InlineData("Baker", "windmill", true)]
		[InlineData("Weaver", "windmill", false)]
		[InlineData("Farmer", "piece_spinningwheel", false)]
		[InlineData("Baker", "piece_spinningwheel", false)]
		[InlineData("Weaver", "piece_spinningwheel", true)]
		[InlineData("Chef", "windmill", false)]
		[InlineData("None", "piece_spinningwheel", false)]
		[InlineData("Farmer", "smelter", false)]
		public void MillsOnlyAtOwnStations(string profession, string station, bool works)
		{
			CityProfessions.Profession who = (CityProfessions.Profession)System.Enum.Parse(typeof(CityProfessions.Profession), profession);
			Assert.Equal(works, CityChores.MillsAt(who, station));
		}
	}
}
