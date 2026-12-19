using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city's Farmers and Farm Guards work late, and which gate guards go out with them (see CityLateWork)
	/// </summary>
	public class CityLateWorkTests
	{
		/// <summary>
		/// Checks that only a Farmer or Farm Guard whose plots aren't done starts working late, and only as work gives way
		/// to time off
		/// </summary>
		[Fact]
		public void StartsOnlyForFarmersAndFarmGuardsWithPlotsLeft()
		{
			Assert.True(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Work, CitySchedule.Activity.Free, false));
			Assert.True(CityLateWork.StartsLate(CityProfessions.Profession.FarmGuard, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Hunter, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Free, CitySchedule.Activity.Tavern, true));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Work, CitySchedule.Activity.Work, true));
		}

		/// <summary>
		/// Checks that working late lasts through free time, the tavern and sleep while plots are left, and ends with
		/// the plots done or the next day's wake-up
		/// </summary>
		[Fact]
		public void KeepsUntilDoneOrMorning()
		{
			Assert.True(CityLateWork.KeepsLate(CitySchedule.Activity.Free, true));
			Assert.True(CityLateWork.KeepsLate(CitySchedule.Activity.Tavern, true));
			Assert.True(CityLateWork.KeepsLate(CitySchedule.Activity.Sleep, true));
			Assert.False(CityLateWork.KeepsLate(CitySchedule.Activity.Sleep, false));
			Assert.False(CityLateWork.KeepsLate(CitySchedule.Activity.WakeUp, true));
			Assert.False(CityLateWork.KeepsLate(CitySchedule.Activity.Work, true));
		}

		/// <summary>
		/// Checks that working late leaves only the fields and the farm's drops, and that each gate has 2 guards' places
		/// </summary>
		[Fact]
		public void LimitsChoresAndGates()
		{
			Assert.True(CityLateWork.LateChore(CityChores.Chore.Farm));
			Assert.True(CityLateWork.LateChore(CityChores.Chore.FarmDrops));
			Assert.False(CityLateWork.LateChore(CityChores.Chore.Mill));
			Assert.Equal(0, CityLateWork.GateOf(0));
			Assert.Equal(0, CityLateWork.GateOf(1));
			Assert.Equal(1, CityLateWork.GateOf(2));
			Assert.Equal(1, CityLateWork.GateOf(3));
		}
	}
}
