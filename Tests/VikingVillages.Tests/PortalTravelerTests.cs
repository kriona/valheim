namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of the Portal Traveler event - when it comes and goes, how often, the lines it has, and whether
	/// the village talks about it over a Traveling Viking
	/// </summary>
	public class PortalTravelerTests
	{
		/// <summary>
		/// How long a day is in the tests, in seconds - the game's own
		/// </summary>
		private const long Day = 1800L;

		/// <summary>
		/// Checks that it always happens once it's off its cooldown, on every third day
		/// </summary>
		[Fact]
		public void ComesEveryThreeDays()
		{
			Assert.True(EventRules.Happens(PortalTravelerEvent.Chance, 0.9999f));
			Assert.True(EventRules.OffCooldown(-1L, PortalTravelerEvent.CooldownDays, 10L));
			Assert.False(EventRules.OffCooldown(10L, PortalTravelerEvent.CooldownDays, 12L));
			Assert.True(EventRules.OffCooldown(10L, PortalTravelerEvent.CooldownDays, 13L));
		}

		/// <summary>
		/// Checks that its cooldown is kept apart from the Traveling Viking's
		/// </summary>
		[Fact]
		public void KeepsItsOwnCooldown()
		{
			Assert.NotEqual(TravelerEvent.Event.LastDayKey, PortalTravelerEvent.Event.LastDayKey);
		}

		/// <summary>
		/// Checks that one coming in the morning leaves in the evening of the same day, before nightfall
		/// </summary>
		/// <param name="arrives">The time of day it arrives</param>
		/// <param name="leaves">The time of day it's to leave</param>
		[Theory]
		[InlineData(PortalTravelerEvent.ArriveFrom, PortalTravelerEvent.LeaveFrom)]
		[InlineData(PortalTravelerEvent.ArriveUntil, PortalTravelerEvent.LeaveFrom)]
		[InlineData(PortalTravelerEvent.ArriveUntil, PortalTravelerEvent.LeaveUntil)]
		public void LeavesTheSameEvening(float arrives, float leaves)
		{
			double start = 40.0 * Day;
			double leaveAt = EventRules.LeaveAt(start + DayClock.Unscaled(arrives) * Day, Day, leaves, PortalTravelerEvent.StayAtLeastHours);
			Assert.Equal(start + DayClock.Unscaled(leaves) * Day, leaveAt, 2);
		}

		/// <summary>
		/// Checks that it has its own lines at a village, whatever its biome, and a city's portal guest keeps its own
		/// </summary>
		[Fact]
		public void HasItsOwnLines()
		{
			for (int origin = 0; origin <= 7; origin++)
			{
				Assert.Same(TravelerSpeech.VillagePortalLines, TravelerSpeech.Lines(false, true, origin));
				Assert.Same(TravelerSpeech.CityPortalLines, TravelerSpeech.Lines(true, true, origin));
			}
		}

		/// <summary>
		/// Checks that only a village still talking about a Traveling Viking goes on doing so when one comes through its
		/// portal
		/// </summary>
		[Fact]
		public void DoesNotTakeOverTheTravelersTalk()
		{
			Traveler.Visit byRoad = new Traveler.Visit { ByPortal = false };
			Traveler.Visit byPortal = new Traveler.Visit { ByPortal = true };
			Assert.True(Traveler.KeepsTalk(false, true, byRoad));
			Assert.False(Traveler.KeepsTalk(false, true, byPortal));
			Assert.False(Traveler.KeepsTalk(false, true, null));
			Assert.False(Traveler.KeepsTalk(false, false, byRoad));
			Assert.False(Traveler.KeepsTalk(true, true, byRoad));
		}
	}
}
