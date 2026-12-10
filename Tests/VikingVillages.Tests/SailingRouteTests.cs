using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the search for a Sailing ship's way across the sea - to the edge of the world, around land, out of water that
	/// boils for a ship not made for it, and not at all from a lake with no way out
	/// </summary>
	public class SailingRouteTests
	{
		/// <summary>
		/// A map that's all open sea
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <returns>The square</returns>
		private static TravelRoute.Cell AllSea(float x, float z)
		{
			return(new TravelRoute.Cell { Open = true, Sea = true });
		}

		/// <summary>
		/// Runs a search to its end
		/// </summary>
		/// <param name="route">The search</param>
		/// <returns>The search, done</returns>
		private static SailingRoute Run(SailingRoute route)
		{
			while (!route.Step(5000))
			{
			}
			return(route);
		}

		/// <summary>
		/// Checks that a way from open sea runs out to the edge of the world and on past where the game takes a ship over it
		/// </summary>
		[Fact]
		public void OpenSeaReachesTheEdge()
		{
			SailingRoute route = Run(SailingRoute.ToEdge(new Vector3(9000f, 0f, 0f), false, AllSea));
			Assert.True(route.Found);
			Vector3 last = route.Points[route.Points.Count - 1];
			Assert.True(Mathf.Sqrt(last.x * last.x + last.z * last.z) > SailingRules.EdgeKill);
			Assert.Equal(9000f, route.Points[0].x, 1);
		}

		/// <summary>
		/// Checks that no leg of a way is longer than the longest allowed
		/// </summary>
		[Fact]
		public void LegsAreShort()
		{
			SailingRoute route = Run(SailingRoute.ToEdge(new Vector3(8000f, 0f, 500f), false, AllSea));
			Assert.True(route.Found);
			for (int i = 1; i < route.Points.Count - 1; i++)
			{
				Vector3 a = route.Points[i - 1];
				Vector3 b = route.Points[i];
				Assert.True(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) <= SailingRoute.LegMax + 0.01f);
			}
		}

		/// <summary>
		/// Checks that a lake of sea with land all around it has no way to the edge
		/// </summary>
		[Fact]
		public void AnEnclosedLakeHasNoWayOut()
		{
			System.Func<float, float, TravelRoute.Cell> lake = (float x, float z) => new TravelRoute.Cell { Open = true, Sea = (Mathf.Abs(x - 1000f) < 200f && Mathf.Abs(z) < 200f) };
			SailingRoute route = Run(SailingRoute.ToEdge(new Vector3(1000f, 0f, 0f), false, lake));
			Assert.True(route.Done);
			Assert.False(route.Found);
			Assert.Empty(route.Points);
		}

		/// <summary>
		/// Checks that a start on land with no sea within reach finds nothing
		/// </summary>
		[Fact]
		public void NoSeaNearTheStartFindsNothing()
		{
			System.Func<float, float, TravelRoute.Cell> land = (float x, float z) => new TravelRoute.Cell { Open = true, Sea = false };
			SailingRoute route = SailingRoute.ToEdge(new Vector3(0f, 0f, 0f), false, land);
			Assert.True(route.Done);
			Assert.False(route.Found);
		}

		/// <summary>
		/// Checks that a ship not made for it keeps out of water that boils, going around it, and one made for it sails
		/// straight through
		/// </summary>
		[Fact]
		public void BoilingWaterIsOnlyForAFireproofShip()
		{
			// A band of boiling water straight out from the start, with open sea around its ends
			System.Func<float, float, TravelRoute.Cell> map = (float x, float z) => new TravelRoute.Cell { Open = true, Sea = true, Burning = (x > 9500f && x < 9700f && Mathf.Abs(z) < 300f) };
			SailingRoute plain = Run(SailingRoute.ToEdge(new Vector3(9300f, 0f, 0f), false, map));
			Assert.True(plain.Found);
			foreach (Vector3 point in plain.Points)
			{
				Assert.False(point.x > 9500f && point.x < 9700f && Mathf.Abs(point.z) < 300f);
			}
			SailingRoute fireproof = Run(SailingRoute.ToEdge(new Vector3(9300f, 0f, 0f), true, map));
			Assert.True(fireproof.Found);
			Assert.True(Count(fireproof.Points) < Count(plain.Points) || Length(fireproof.Points) < Length(plain.Points));
		}

		/// <summary>
		/// Checks that a way goes around a wall of land rather than through it, and never cuts across its corner
		/// </summary>
		[Fact]
		public void GoesAroundLand()
		{
			System.Func<float, float, TravelRoute.Cell> map = (float x, float z) => new TravelRoute.Cell { Open = true, Sea = !(x > 9400f && x < 9500f && z > -500f && z < 500f) };
			SailingRoute route = Run(SailingRoute.ToEdge(new Vector3(9200f, 0f, 0f), false, map));
			Assert.True(route.Found);
			for (int i = 1; i < route.Points.Count - 1; i++)
			{
				Assert.True(route.Clear(route.Points[i - 1], route.Points[i]));
			}
		}

		/// <summary>
		/// Checks that a search for the nearest water meeting a test finds the nearer of two
		/// </summary>
		[Fact]
		public void FindsTheNearestGoal()
		{
			Vector3 near = new Vector3(320f, 0f, 0f);
			Vector3 far = new Vector3(-640f, 0f, 0f);
			SailingRoute route = Run(SailingRoute.ToNearest(Vector3.zero, false, AllSea, (Vector3 point) => (point - near).sqrMagnitude < 1f || (point - far).sqrMagnitude < 1f));
			Assert.True(route.Found);
			Vector3 last = route.Points[route.Points.Count - 1];
			Assert.Equal(320f, last.x, 1);
		}

		/// <summary>
		/// Counts a way's points
		/// </summary>
		/// <param name="points">The way</param>
		/// <returns>How many</returns>
		private static int Count(List<Vector3> points)
		{
			return(points.Count);
		}

		/// <summary>
		/// Measures a way's length, leaving out its last leg past the edge
		/// </summary>
		/// <param name="points">The way</param>
		/// <returns>The length, in meters</returns>
		private static float Length(List<Vector3> points)
		{
			float length = 0f;
			for (int i = 1; i < points.Count - 1; i++)
			{
				length += Vector3.Distance(points[i - 1], points[i]);
			}
			return(length);
		}
	}
}
