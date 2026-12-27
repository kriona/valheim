using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which ground points are raised, how far, and how they're kept
	/// </summary>
	public class RaisedGroundTests
	{
		private const int Width = 64;

		/// <summary>
		/// Checks that a circle raises the points inside it, by their row and column
		/// </summary>
		[Fact]
		public void RaisesThePointsInACircle()
		{
			Dictionary<int, float> points = new Dictionary<int, float>();
			RaisedGround.AddCircle(points, new RaisedGround.Mound { Center = new Vector3(103f, 0f, 198f), Radius = 1f, Height = 19f }, new Vector3(100f, 0f, 200f), Width, 1f);
			int middle = 30 * (Width + 1) + 35;
			Assert.Equal(5, points.Count);
			foreach (int index in new[] { middle, middle - 1, middle + 1, middle - Width - 1, middle + Width + 1 })
			{
				Assert.Equal(19f, points[index]);
			}
		}

		/// <summary>
		/// Checks that a point on the edge two zones share is raised in both
		/// </summary>
		[Fact]
		public void RaisesASharedEdgeInBothZones()
		{
			RaisedGround.Mound mound = new RaisedGround.Mound { Center = new Vector3(32f, 0f, 0f), Radius = 0.5f, Height = 19f };
			Dictionary<int, float> west = new Dictionary<int, float>();
			Dictionary<int, float> east = new Dictionary<int, float>();
			RaisedGround.AddCircle(west, mound, Vector3.zero, Width, 1f);
			RaisedGround.AddCircle(east, mound, new Vector3(64f, 0f, 0f), Width, 1f);
			Assert.Equal(32 * (Width + 1) + 64, Assert.Single(west).Key);
			Assert.Equal(32 * (Width + 1), Assert.Single(east).Key);
		}

		/// <summary>
		/// Checks that ground is raised past 8 meters, that higher ground stays, and that a point past the zone's is
		/// passed over
		/// </summary>
		[Fact]
		public void LiftsOnlyLowerGround()
		{
			List<float> heights = new List<float> { -30f, 25f, -30f };
			RaisedGround.Lift(heights, new Dictionary<int, float> { { 0, 19f }, { 1, 19f }, { 7, 19f } }, 2f);
			Assert.Equal(new List<float> { 17f, 25f, -30f }, heights);
		}

		/// <summary>
		/// Checks that raised points come back as they were kept, and none from nothing
		/// </summary>
		[Fact]
		public void KeepsThePoints()
		{
			Dictionary<int, float> points = new Dictionary<int, float> { { 3, 18.5f }, { 4224, -2f } };
			Assert.Equal(points, RaisedGround.Read(RaisedGround.Write(points)));
			Assert.Empty(RaisedGround.Read(null));
			Assert.Empty(RaisedGround.Read(RaisedGround.Write(new Dictionary<int, float>())));
		}
	}
}
