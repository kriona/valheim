using System.Collections.Generic;
using System.Linq;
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
		/// Makes a zone's level ground
		/// </summary>
		/// <param name="height">Its height</param>
		/// <returns>The heights of its points</returns>
		private static List<float> Level(float height)
		{
			return(Enumerable.Repeat(height, (Width + 1) * (Width + 1)).ToList());
		}

		/// <summary>
		/// Finds the index of a point in a zone whose middle is at 0
		/// </summary>
		/// <param name="x">Where it is along x</param>
		/// <param name="z">Along z</param>
		/// <returns>The index</returns>
		private static int At(int x, int z)
		{
			return((z + Width / 2) * (Width + 1) + x + Width / 2);
		}

		/// <summary>
		/// Checks that a round mound raises the points inside it, by their row and column, its sides adding none where
		/// they're under the ground
		/// </summary>
		[Fact]
		public void RaisesThePointsInACircle()
		{
			Dictionary<int, float> points = new Dictionary<int, float>();
			RaisedGround.AddMound(points, new RaisedGround.Mound { Center = new Vector3(103f, 0f, 198f), Along = Vector3.right, Radius = 1f, Height = 19f }, new Vector3(100f, 0f, 200f), Width, 1f, Level(19f));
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
			RaisedGround.Mound mound = new RaisedGround.Mound { Center = new Vector3(32f, 0f, 0f), Along = Vector3.right, Radius = 0.5f, Height = 19f };
			Dictionary<int, float> west = new Dictionary<int, float>();
			Dictionary<int, float> east = new Dictionary<int, float>();
			RaisedGround.AddMound(west, mound, Vector3.zero, Width, 1f, Level(19f));
			RaisedGround.AddMound(east, mound, new Vector3(64f, 0f, 0f), Width, 1f, Level(19f));
			Assert.Equal(32 * (Width + 1) + 64, Assert.Single(west).Key);
			Assert.Equal(32 * (Width + 1), Assert.Single(east).Key);
		}

		/// <summary>
		/// Checks that a mound is level under its whole top and comes down a meter for each meter out from it, until it
		/// meets the ground, counting the height the zone's ground is from
		/// </summary>
		[Fact]
		public void SlopesDownToTheGround()
		{
			Dictionary<int, float> points = new Dictionary<int, float>();
			RaisedGround.AddMound(points, new RaisedGround.Mound { Center = Vector3.zero, Along = Vector3.right, Half = new Vector2(9f, 6f), Radius = 2f, Height = 20f }, new Vector3(0f, 5f, 0f), Width, 1f, Level(11f));
			Assert.Equal(20f, points[At(0, 0)]);
			Assert.Equal(20f, points[At(11, 0)]);
			Assert.Equal(20f, points[At(9, -8)]);
			Assert.Equal(19f, points[At(12, 0)], 3);
			Assert.Equal(17f, points[At(-14, 6)], 3);
			Assert.Equal(17f, points[At(0, 11)], 3);
			Assert.DoesNotContain(At(15, 0), points.Keys);
			Assert.DoesNotContain(At(0, 12), points.Keys);
			Assert.Equal(20f - (5f - 2f), points[At(12, 10)], 3);
		}

		/// <summary>
		/// Checks that a turned mound's top turns with it
		/// </summary>
		[Fact]
		public void TurnsWithTheBuilding()
		{
			Dictionary<int, float> points = new Dictionary<int, float>();
			float half = Mathf.Sqrt(0.5f);
			RaisedGround.AddMound(points, new RaisedGround.Mound { Center = Vector3.zero, Along = new Vector3(half, 0f, half), Half = new Vector2(10f, 2f), Radius = 0.5f, Height = 20f }, Vector3.zero, Width, 1f, Level(20f));
			Assert.Contains(At(7, 7), points.Keys);
			Assert.Contains(At(-7, -7), points.Keys);
			Assert.DoesNotContain(At(7, -7), points.Keys);
			Assert.DoesNotContain(At(10, 0), points.Keys);
		}

		/// <summary>
		/// Checks that a mound's sides go no farther out than MostSlope over ground deeper than that, and its top is kept
		/// from being dug out where the ground is already as high
		/// </summary>
		[Fact]
		public void KeepsTheTopAndEndsTheSides()
		{
			RaisedGround.Mound mound = new RaisedGround.Mound { Center = Vector3.zero, Along = Vector3.right, Radius = 1f, Height = 20f };
			Dictionary<int, float> deep = new Dictionary<int, float>();
			RaisedGround.AddMound(deep, mound, Vector3.zero, Width, 1f, Level(-100f));
			Assert.Equal(20f - RaisedGround.MostSlope, deep[At(26, 0)], 3);
			Assert.DoesNotContain(At(27, 0), deep.Keys);
			Dictionary<int, float> high = new Dictionary<int, float>();
			RaisedGround.AddMound(high, mound, Vector3.zero, Width, 1f, Level(30f));
			Assert.Equal(5, high.Count);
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
