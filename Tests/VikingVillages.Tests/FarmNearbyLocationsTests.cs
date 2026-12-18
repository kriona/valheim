using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of the game's locations a farm being generated keeps off, and how far
	/// </summary>
	public class FarmNearbyLocationsTests
	{
		/// <summary>
		/// Makes a footprint turned about the vertical axis
		/// </summary>
		/// <param name="x">Where its middle is across</param>
		/// <param name="z">Where its middle is deep</param>
		/// <param name="width">Its full size across</param>
		/// <param name="depth">Its full size deep</param>
		/// <param name="yaw">Which way it faces, in degrees</param>
		/// <returns>The footprint</returns>
		private static VillageLayout.Footprint Footprint(float x, float z, float width, float depth, float yaw)
		{
			// Built by hand, since Quaternion.Euler and AngleAxis call into Unity's engine
			float half = yaw * Mathf.Deg2Rad / 2f;
			Quaternion rotation = new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half));
			return(new VillageLayout.Footprint { Center = new Vector3(x, 0f, z), Rotation = rotation, Half = new Vector2(width / 2f, depth / 2f) });
		}

		/// <summary>
		/// Makes a list of one location
		/// </summary>
		/// <param name="x">Where it stands across</param>
		/// <param name="z">Where it stands deep</param>
		/// <param name="radius">How far around it its ground is cleared, in meters</param>
		/// <returns>The list</returns>
		private static List<FarmNearbyLocations.Spot> OneSpot(float x, float z, float radius)
		{
			return(new List<FarmNearbyLocations.Spot> { new FarmNearbyLocations.Spot { Position = new Vector3(x, 0f, z), Radius = radius, Name = "WoodHouse3" } });
		}

		/// <summary>
		/// Makes a location the world plans
		/// </summary>
		/// <param name="x">Where it stands across</param>
		/// <param name="z">Where it stands deep</param>
		/// <param name="radius">How far around it its ground is cleared, in meters</param>
		/// <param name="farm">Whether it's an abandoned farm</param>
		/// <returns>The location</returns>
		private static FarmNearbyLocations.Candidate Candidate(float x, float z, float radius, bool farm)
		{
			return(new FarmNearbyLocations.Candidate { Position = new Vector3(x, 0f, z), Radius = radius, Farm = farm, Name = (farm ? "WoodFarm1" : "WoodHouse3") });
		}

		/// <summary>
		/// Checks that a pen whose middle stands 2 meters from an abandoned house crowds it, as the Deer pen built on the
		/// house in a test run would have
		/// </summary>
		[Fact]
		public void PenOnAHouseCrowdsIt()
		{
			Assert.True(FarmNearbyLocations.Crowds(Footprint(2f, -1f, 10f, 10f, 27f), 1f, OneSpot(0f, 0f, 10f)));
		}

		/// <summary>
		/// Checks that a footprint keeps off a location's cleared ground up to its edge, turned or not
		/// </summary>
		[Fact]
		public void KeepsOffTheClearedGroundToItsEdge()
		{
			List<FarmNearbyLocations.Spot> spots = OneSpot(0f, 0f, 10f);
			Assert.False(FarmNearbyLocations.Crowds(Footprint(15f, 0f, 10f, 10f, 0f), 1f, spots));
			Assert.True(FarmNearbyLocations.Crowds(Footprint(14.9f, 0f, 10f, 10f, 0f), 1f, spots));
			Assert.True(FarmNearbyLocations.Crowds(Footprint(15f, 0f, 10f, 10f, 45f), 1f, spots));
		}

		/// <summary>
		/// Checks that a fence section's share keeps it off only the middle of a location's cleared ground
		/// </summary>
		[Fact]
		public void FenceKeepsOffOnlyTheMiddle()
		{
			VillageLayout.Footprint section = Footprint(7f, 0f, 1f, 4f, 0f);
			List<FarmNearbyLocations.Spot> spots = OneSpot(0f, 0f, 10f);
			Assert.True(FarmNearbyLocations.Crowds(section, 1f, spots));
			Assert.False(FarmNearbyLocations.Crowds(section, FarmNearbyLocations.FenceShare, spots));
		}

		/// <summary>
		/// Checks that a footprint crowds no locations when there are none
		/// </summary>
		[Fact]
		public void NoLocationsCrowdNothing()
		{
			Assert.False(FarmNearbyLocations.Crowds(Footprint(0f, 0f, 10f, 10f, 0f), 1f, new List<FarmNearbyLocations.Spot>()));
		}

		/// <summary>
		/// Checks that a location is kept off when its cleared ground reaches into the farm, even with its middle past the
		/// farm's reach, and left out when it doesn't
		/// </summary>
		[Fact]
		public void TakesLocationsWhoseGroundReachesIn()
		{
			List<FarmNearbyLocations.Candidate> candidates = new List<FarmNearbyLocations.Candidate> { Candidate(55f, 0f, 10f, false), Candidate(61f, 0f, 10f, false) };
			List<FarmNearbyLocations.Spot> spots = FarmNearbyLocations.Around(Vector3.zero, 50f, 16f, candidates);
			Assert.Single(spots);
			Assert.Equal(55f, spots[0].Position.x);
		}

		/// <summary>
		/// Checks that the farm's own location is left out while another farm farther off is kept off
		/// </summary>
		[Fact]
		public void LeavesOutTheFarmsOwnLocation()
		{
			List<FarmNearbyLocations.Candidate> candidates = new List<FarmNearbyLocations.Candidate> { Candidate(5f, 5f, 32f, true), Candidate(60f, 0f, 32f, true), Candidate(10f, 0f, 10f, false) };
			List<FarmNearbyLocations.Spot> spots = FarmNearbyLocations.Around(Vector3.zero, 50f, 16f, candidates);
			Assert.Equal(2, spots.Count);
			Assert.DoesNotContain(spots, (FarmNearbyLocations.Spot spot) => spot.Position.x == 5f);
		}

		/// <summary>
		/// Checks that a location with no cleared ground set is still kept MinRadius around
		/// </summary>
		[Fact]
		public void KeepsAtLeastTheLeastRadius()
		{
			List<FarmNearbyLocations.Spot> spots = FarmNearbyLocations.Around(Vector3.zero, 50f, 16f, new List<FarmNearbyLocations.Candidate> { Candidate(20f, 0f, 0f, false) });
			Assert.Single(spots);
			Assert.Equal(FarmNearbyLocations.MinRadius, spots[0].Radius);
		}
	}
}
