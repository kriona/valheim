using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a village's stations a viking repairs an item at, among those that can repair it
	/// </summary>
	public class RepairStationRulesTests
	{
		/// <summary>
		/// Makes a station the viking can get to
		/// </summary>
		/// <param name="place">Where it stands</param>
		/// <param name="distance">How far it is from the viking, in meters</param>
		/// <param name="inRange">Whether the viking's profession lets it go there</param>
		/// <param name="pastGates">Whether the walls stand between them for the night</param>
		/// <returns>The station</returns>
		private static RepairStationRules.Station At(RepairStationRules.Place place, float distance, bool inRange = true, bool pastGates = false)
		{
			return(new RepairStationRules.Station { Place = place, Distance = distance, InRange = inRange, PastGates = pastGates });
		}

		/// <summary>
		/// Checks that gear goes to the Smithy's station past a nearer farm's or another inside the walls
		/// </summary>
		[Fact]
		public void GearGoesToTheSmithy()
		{
			List<RepairStationRules.Station> stations = new List<RepairStationRules.Station>
			{
				At(RepairStationRules.Place.Farm, 5f),
				At(RepairStationRules.Place.InWalls, 10f),
				At(RepairStationRules.Place.Smithy, 90f)
			};
			Assert.Equal(2, RepairStationRules.Pick(stations, false));
		}

		/// <summary>
		/// Checks that gear goes to another station inside the walls when the Smithy has none for it, and never to a
		/// farm's
		/// </summary>
		[Fact]
		public void GearNeverGoesToAFarm()
		{
			RepairStationRules.Station farm = At(RepairStationRules.Place.Farm, 5f);
			Assert.Equal(1, RepairStationRules.Pick(new List<RepairStationRules.Station> { farm, At(RepairStationRules.Place.InWalls, 50f) }, false));
			Assert.Equal(-1, RepairStationRules.Pick(new List<RepairStationRules.Station> { farm }, false));
			Assert.False(RepairStationRules.RepairsAt(RepairStationRules.Place.Farm, false));
			Assert.True(RepairStationRules.RepairsAt(RepairStationRules.Place.Farm, true));
		}

		/// <summary>
		/// Checks that a farm tool goes to the nearest farm's station, past a nearer one in the Smithy
		/// </summary>
		[Fact]
		public void AFarmToolGoesToTheNearestFarm()
		{
			List<RepairStationRules.Station> stations = new List<RepairStationRules.Station>
			{
				At(RepairStationRules.Place.Smithy, 5f),
				At(RepairStationRules.Place.Farm, 120f),
				At(RepairStationRules.Place.Farm, 80f)
			};
			Assert.Equal(2, RepairStationRules.Pick(stations, true));
		}

		/// <summary>
		/// Checks that a farm tool goes to the Smithy's station when no farm's is left, or the viking's profession or the
		/// gates at night keep it from them
		/// </summary>
		/// <param name="inRange">Whether the viking's profession lets it go to the farm</param>
		/// <param name="pastGates">Whether the walls stand between it and the farm for the night</param>
		/// <param name="expected">The station picked</param>
		[Theory]
		[InlineData(true, false, 0)]
		[InlineData(false, false, 2)]
		[InlineData(true, true, 2)]
		public void AFarmToolFallsBackToTheSmithy(bool inRange, bool pastGates, int expected)
		{
			List<RepairStationRules.Station> stations = new List<RepairStationRules.Station>
			{
				At(RepairStationRules.Place.Farm, 5f, inRange, pastGates),
				At(RepairStationRules.Place.InWalls, 10f),
				At(RepairStationRules.Place.Smithy, 90f)
			};
			Assert.Equal(expected, RepairStationRules.Pick(stations, true));
			Assert.Equal(0, RepairStationRules.Pick(new List<RepairStationRules.Station> { At(RepairStationRules.Place.Smithy, 90f) }, true));
		}

		/// <summary>
		/// Checks that a village that isn't a city repairs everything at the nearest station
		/// </summary>
		/// <param name="farmTool">Whether the item is a farm tool</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AVillageUsesTheNearest(bool farmTool)
		{
			List<RepairStationRules.Station> stations = new List<RepairStationRules.Station>
			{
				At(RepairStationRules.Place.Village, 30f),
				At(RepairStationRules.Place.Village, 12f),
				At(RepairStationRules.Place.Village, 20f)
			};
			Assert.Equal(1, RepairStationRules.Pick(stations, farmTool));
		}

		/// <summary>
		/// Checks that nothing is picked when there's no station the viking can go to
		/// </summary>
		[Fact]
		public void NoneInReachPicksNone()
		{
			Assert.Equal(-1, RepairStationRules.Pick(new List<RepairStationRules.Station>(), true));
			Assert.Equal(-1, RepairStationRules.Pick(new List<RepairStationRules.Station> { At(RepairStationRules.Place.Smithy, 5f, false) }, false));
		}
	}
}
