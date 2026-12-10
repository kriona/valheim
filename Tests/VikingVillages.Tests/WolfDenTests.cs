using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a traveler's wolf lies in a city's farmhouse - picking out the floor, ranking the spots by how far they
	/// are from what the vikings use, and which way it faces
	/// </summary>
	public class WolfDenTests
	{
		/// <summary>
		/// Checks that the floor is the height found most often, not the tops of the chests and benches on it
		/// </summary>
		[Fact]
		public void FloorIsTheCommonestHeight()
		{
			List<float> heights = new List<float> { 31f, 31.02f, 30.98f, 31f, 31.6f, 31.6f, 32.1f };
			Assert.True(WolfDen.FloorHeight(heights, out float floor));
			Assert.Equal(31f, floor, 2);
		}

		/// <summary>
		/// Checks that of two heights found as often, the lower is the floor
		/// </summary>
		[Fact]
		public void TiedHeightsTakeTheLower()
		{
			List<float> heights = new List<float> { 32f, 31f, 32f, 31f };
			Assert.True(WolfDen.FloorHeight(heights, out float floor));
			Assert.Equal(31f, floor, 2);
		}

		/// <summary>
		/// Checks that with nothing found there's no floor
		/// </summary>
		[Fact]
		public void NoHeightsNoFloor()
		{
			Assert.False(WolfDen.FloorHeight(new List<float>(), out _));
		}

		/// <summary>
		/// Checks that the spot farthest from the nearest used piece ranks first, across the ground only, and that tied
		/// spots keep their order
		/// </summary>
		[Fact]
		public void FarthestFromUsedRanksFirst()
		{
			List<Vector3> used = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f) };
			List<Vector3> spots = new List<Vector3>
			{
				new Vector3(1f, 0f, 0f),
				new Vector3(5f, 20f, 0f),
				new Vector3(3f, 0f, 0f),
				new Vector3(7f, 0f, 0f)
			};
			List<int> order = WolfDen.Rank(spots, used);
			Assert.Equal(new List<int> { 1, 2, 3, 0 }, order);
		}

		/// <summary>
		/// Checks that with no used pieces every spot is clear, keeping their order
		/// </summary>
		[Fact]
		public void NothingUsedKeepsOrder()
		{
			List<Vector3> spots = new List<Vector3> { new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f) };
			Assert.Equal(float.MaxValue, WolfDen.Clearance(spots[0], new List<Vector3>()));
			Assert.Equal(new List<int> { 0, 1 }, WolfDen.Rank(spots, new List<Vector3>()));
		}

		/// <summary>
		/// Checks that the wolf faces the nearest door, by Unity's yaw - north 0, east 90
		/// </summary>
		[Fact]
		public void FacesTheNearestDoor()
		{
			Vector3 spot = new Vector3(0f, 0f, 0f);
			List<Vector3> doors = new List<Vector3> { new Vector3(4f, 1f, 0f), new Vector3(0f, 1f, -9f) };
			Assert.Equal(90f, WolfDen.FaceNearest(spot, doors), 3);
			doors.Add(new Vector3(0f, 0f, 2f));
			Assert.Equal(0f, WolfDen.FaceNearest(spot, doors), 3);
			Assert.Equal(0f, WolfDen.FaceNearest(spot, new List<Vector3>()), 3);
		}
	}
}
