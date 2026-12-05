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
		[InlineData("Hunter", "Hunt", true)]
		[InlineData("Adventurer", "Hunt", false)]
		[InlineData("Forager", "Forage", true)]
		[InlineData("Woodcutter", "Stock", true)]
		[InlineData("MaintenanceWorker", "Repair", true)]
		[InlineData("MaintenanceWorker", "Lights", true)]
		[InlineData("Brewer", "Hive", true)]
		[InlineData("Merchant", "Trade", true)]
		[InlineData("Smith", "Goal", true)]
		[InlineData("Jarl", "Repair", false)]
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
	}
}
