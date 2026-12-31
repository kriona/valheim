using UnityEngine;

namespace ZombieApocalypse.Tests
{
	/// <summary>
	/// Tests the safe circle's math - what's inside it, the points around its edge and the warding light's pulse
	/// </summary>
	public class CircleMathTests
	{
		/// <summary>
		/// Checks that a point counts as inside by its flat distance from the center, whatever its height
		/// </summary>
		[Fact]
		public void InsideByFlatDistance()
		{
			Vector3 center = new Vector3(100f, 30f, -50f);
			Assert.True(CircleMath.Within(center, 500f, new Vector3(100f, 30f, -50f)));
			Assert.True(CircleMath.Within(center, 500f, new Vector3(599f, 200f, -50f)));
			Assert.False(CircleMath.Within(center, 500f, new Vector3(601f, 30f, -50f)));
			Assert.False(CircleMath.Within(center, 500f, new Vector3(100f, 30f, 450f)));
			Assert.True(CircleMath.Within(center, 500f, new Vector3(400f, 30f, 300f)));
			Assert.False(CircleMath.Within(center, 500f, new Vector3(500f, 30f, 300f)));
		}

		/// <summary>
		/// Checks that a point in a dungeon, high above the surface, is never inside
		/// </summary>
		[Fact]
		public void DungeonsAreOutside()
		{
			Vector3 center = Vector3.zero;
			Assert.False(CircleMath.Within(center, 500f, new Vector3(10f, 5000f, 10f)));
			Assert.True(CircleMath.Within(center, 500f, new Vector3(10f, 2999f, 10f)));
		}

		/// <summary>
		/// Checks that a circle with no radius holds nothing, not even its center
		/// </summary>
		[Fact]
		public void NoRadiusHoldsNothing()
		{
			Assert.False(CircleMath.Within(Vector3.zero, 0f, Vector3.zero));
		}

		/// <summary>
		/// Checks that the edge is split into pieces about the length asked, kept between the fewest and most
		/// </summary>
		[Fact]
		public void SegmentsFitTheLength()
		{
			Assert.Equal(629, CircleMath.Segments(500f, 5f, 64, 4000));
			Assert.Equal(64, CircleMath.Segments(10f, 5f, 64, 4000));
			Assert.Equal(4000, CircleMath.Segments(5000f, 5f, 64, 4000));
		}

		/// <summary>
		/// Checks that the edge points start due north and go clockwise seen from above, each at the radius
		/// </summary>
		[Fact]
		public void EdgePointsGoClockwiseFromNorth()
		{
			Vector3 center = new Vector3(10f, 40f, 20f);
			AssertNear(new Vector3(10f, 40f, 120f), CircleMath.EdgePoint(center, 100f, 0, 4));
			AssertNear(new Vector3(110f, 40f, 20f), CircleMath.EdgePoint(center, 100f, 1, 4));
			AssertNear(new Vector3(10f, 40f, -80f), CircleMath.EdgePoint(center, 100f, 2, 4));
			AssertNear(new Vector3(-90f, 40f, 20f), CircleMath.EdgePoint(center, 100f, 3, 4));
			AssertNear(CircleMath.EdgePoint(center, 100f, 0, 4), CircleMath.EdgePoint(center, 100f, 4, 4));
		}

		/// <summary>
		/// Checks that a point's angle from the center finds the edge point in its direction
		/// </summary>
		[Fact]
		public void AngleFindsTheEdgeTowardAPoint()
		{
			Vector3 center = new Vector3(10f, 40f, 20f);
			Assert.Equal(0f, CircleMath.AngleOf(center, new Vector3(10f, 0f, 500f)), 4);
			Assert.Equal(Mathf.PI / 2f, CircleMath.AngleOf(center, new Vector3(60f, 0f, 20f)), 4);
			Vector3 point = new Vector3(-30f, 90f, -10f);
			Vector3 edge = CircleMath.EdgePointAt(center, 200f, CircleMath.AngleOf(center, point));
			AssertNear(new Vector3(-150f, 40f, -100f), edge);
		}

		/// <summary>
		/// Checks that an angle finds the nearest place around the circle, wrapping past a full turn either way
		/// </summary>
		[Fact]
		public void AngleFindsTheNearestPlace()
		{
			Assert.Equal(0, CircleMath.PlaceAt(0f, 100));
			Assert.Equal(25, CircleMath.PlaceAt(Mathf.PI / 2f, 100));
			Assert.Equal(75, CircleMath.PlaceAt(-Mathf.PI / 2f, 100));
			Assert.Equal(0, CircleMath.PlaceAt(2f * Mathf.PI, 100));
			Assert.Equal(99, CircleMath.PlaceAt(-0.07f, 100));
		}

		/// <summary>
		/// Checks that place numbers wrap around the circle both ways
		/// </summary>
		[Fact]
		public void PlacesWrap()
		{
			Assert.Equal(0, CircleMath.Wrap(100, 100));
			Assert.Equal(98, CircleMath.Wrap(-2, 100));
			Assert.Equal(5, CircleMath.Wrap(205, 100));
		}

		/// <summary>
		/// Checks that the distance to the edge is measured flat, the same from inside and outside
		/// </summary>
		[Fact]
		public void DistanceToEdgeFromEitherSide()
		{
			Vector3 center = Vector3.zero;
			Assert.Equal(50f, CircleMath.DistanceToEdge(center, 200f, new Vector3(150f, 70f, 0f)), 3);
			Assert.Equal(50f, CircleMath.DistanceToEdge(center, 200f, new Vector3(0f, -5f, -250f)), 3);
			Assert.Equal(200f, CircleMath.DistanceToEdge(center, 200f, Vector3.zero), 3);
		}

		/// <summary>
		/// Checks that a line crosses the circle when it goes through or ends inside, and not when it passes beside it or
		/// stops short
		/// </summary>
		[Fact]
		public void LineCrossesCircle()
		{
			Vector3 center = new Vector3(10f, 40f, -20f);
			Vector3 west = center + new Vector3(-150f, 0f, 0f);
			Assert.True(CircleMath.Crosses(center, 100f, west, center + new Vector3(150f, 9f, 0f)));
			Assert.True(CircleMath.Crosses(center, 100f, west, center + new Vector3(-90f, 0f, 0f)));
			Assert.True(CircleMath.Crosses(center, 100f, center, west));
			Assert.False(CircleMath.Crosses(center, 100f, west, center + new Vector3(-110f, 0f, 0f)));
			Assert.False(CircleMath.Crosses(center, 100f, west + new Vector3(0f, 0f, 101f), center + new Vector3(150f, 0f, 101f)));
			Assert.False(CircleMath.Crosses(center, 100f, west, west));
		}

		/// <summary>
		/// Checks that walking around the circle reaches the spot nearest a point inside without going in, the shorter
		/// way around, for small and large circles
		/// </summary>
		/// <param name="radius">The circle's radius</param>
		/// <param name="steps">The most steps it may take</param>
		[Theory]
		[InlineData(10f, 10)]
		[InlineData(100f, 15)]
		[InlineData(1000f, 120)]
		public void WayAroundStaysOutside(float radius, int steps)
		{
			Vector3 center = new Vector3(10f, 40f, -20f);
			Vector3 to = CircleMath.EdgePointAt(center, radius * 0.5f, -3f);
			Vector3 goal = CircleMath.EdgePointAt(center, radius + 5f, -3f);
			Vector3 at = CircleMath.EdgePointAt(center, radius + 5f, 3f - Mathf.PI * 0.5f);
			for (int i = 0; i < steps; i++)
			{
				Vector3 next = CircleMath.WayAround(center, radius + 5f, 30f, at, to);
				Assert.False(CircleMath.Crosses(center, radius, at, next));
				Assert.True(CircleMath.AngleOf(center, next) > 1.4f || CircleMath.AngleOf(center, next) < -2.9f);
				at = next;
			}
			Assert.True(Vector3.Distance(goal, at) < 0.1f, "Expected " + goal + " but got " + at);
		}

		/// <summary>
		/// Checks that one inside the circle heads out of it
		/// </summary>
		[Fact]
		public void WayAroundLeadsOut()
		{
			Vector3 point = CircleMath.WayAround(Vector3.zero, 105f, 30f, new Vector3(0f, 0f, 95f), new Vector3(0f, 0f, 50f));
			AssertNear(new Vector3(0f, 0f, 105f), point);
		}

		/// <summary>
		/// Checks that the pulse starts at its least, peaks halfway through its period and comes back
		/// </summary>
		[Fact]
		public void PulseSwingsBetweenLeastAndMost()
		{
			Assert.Equal(4f, CircleMath.Pulse(0f, 3f, 4f, 5f), 4);
			Assert.Equal(4.5f, CircleMath.Pulse(0.75f, 3f, 4f, 5f), 4);
			Assert.Equal(5f, CircleMath.Pulse(1.5f, 3f, 4f, 5f), 4);
			Assert.Equal(4f, CircleMath.Pulse(3f, 3f, 4f, 5f), 4);
		}

		/// <summary>
		/// Checks that two points are within a hundredth of a meter of each other
		/// </summary>
		/// <param name="expected">The point expected</param>
		/// <param name="actual">The point found</param>
		private static void AssertNear(Vector3 expected, Vector3 actual)
		{
			Assert.True(Vector3.Distance(expected, actual) < 0.01f, "Expected " + expected + " but got " + actual);
		}
	}
}
