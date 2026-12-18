using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a viking stands to work at a crafting station, and how it steps on to that spot once its walk has
	/// stopped by it
	/// </summary>
	public class StationReachTests
	{
		/// <summary>
		/// Checks that a station with floor in front of it is worked at from the front, whether or not there's floor
		/// behind it
		/// </summary>
		[Fact]
		public void FloorInFrontKeepsTheFront()
		{
			Assert.False(VillageLife.StationFrontBehind(0.2f, 0.1f));
			Assert.False(VillageLife.StationFrontBehind(VillageLife.StationFrontFloor, float.MaxValue));
		}

		/// <summary>
		/// Checks that a station facing a wall, like a mirrored Smithy's forge with no floor in front of it and the
		/// raised yard behind it, is worked at from behind
		/// </summary>
		[Fact]
		public void NoFloorInFrontTurnsToTheBack()
		{
			Assert.True(VillageLife.StationFrontBehind(float.MaxValue, 0.2f));
			Assert.True(VillageLife.StationFrontBehind(1.5f, VillageLife.StationFrontFloor));
		}

		/// <summary>
		/// Checks that a station with no floor on either side is still worked at from the front
		/// </summary>
		[Fact]
		public void NoFloorEitherSideKeepsTheFront()
		{
			Assert.False(VillageLife.StationFrontBehind(float.MaxValue, float.MaxValue));
			Assert.False(VillageLife.StationFrontBehind(1.5f, 1.2f));
		}

		/// <summary>
		/// Checks that a viking stopped a meter short of the spot in front of a forge, 2 meters from it and past the
		/// 1.7 meters it's used within, steps on toward the spot
		/// </summary>
		[Fact]
		public void StoppedShortOfTheFrontStepsOn()
		{
			Assert.True(VillageLife.StationStepGoesOn(1f, 0f));
			Assert.True(VillageLife.StationStepGoesOn(0.5f, 1.5f));
		}

		/// <summary>
		/// Checks that a viking stops stepping on once it's on the spot in front of the station, or has stepped on for 2
		/// seconds, so one held back from the spot gives up
		/// </summary>
		[Fact]
		public void OnTheFrontOrSteppedLongEnoughStops()
		{
			Assert.False(VillageLife.StationStepGoesOn(0.2f, 0.5f));
			Assert.False(VillageLife.StationStepGoesOn(0.8f, 2f));
		}
	}
}
