using UnityEngine;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests the way a valkyrie flies across the main menu - from past one side of the camera's view to past the other,
	/// in front of it and in the upper part of it
	/// </summary>
	public class MenuFlyoverTests
	{
		/// <summary>
		/// Checks that she starts and ends out of the view, on either side, Distance in front of the camera and above its
		/// middle, climbing as she goes
		/// </summary>
		[Fact]
		public void FliesAcrossTheView()
		{
			MenuFlyover.Path(Vector3.zero, Vector3.forward, Vector3.right, Vector3.up, 60f, 16f / 9f, true, out Vector3 start, out Vector3 end);
			float halfWidth = MenuFlyover.Distance * Mathf.Tan(30f * Mathf.Deg2Rad) * 16f / 9f;
			Assert.Equal(MenuFlyover.Distance, start.z, 3);
			Assert.Equal(MenuFlyover.Distance, end.z, 3);
			Assert.True(start.x < -halfWidth, "she starts in view at " + start);
			Assert.True(end.x > halfWidth, "she ends in view at " + end);
			Assert.True(start.y > 0f);
			Assert.True(end.y > start.y);
		}

		/// <summary>
		/// Checks that flying the other way swaps the sides she starts and ends on
		/// </summary>
		[Fact]
		public void FliesEitherWay()
		{
			MenuFlyover.Path(Vector3.zero, Vector3.forward, Vector3.right, Vector3.up, 60f, 1.5f, false, out Vector3 start, out Vector3 end);
			Assert.True(start.x > 0f);
			Assert.True(end.x < 0f);
		}

		/// <summary>
		/// Checks that the camera's place and facing carry the way across with it
		/// </summary>
		[Fact]
		public void FollowsTheCamera()
		{
			Vector3 camera = new Vector3(10f, 5f, -20f);
			MenuFlyover.Path(camera, Vector3.right, Vector3.back, Vector3.up, 60f, 1.5f, true, out Vector3 start, out Vector3 end);
			Assert.Equal(camera.x + MenuFlyover.Distance, start.x, 3);
			Assert.Equal(camera.x + MenuFlyover.Distance, end.x, 3);
			Assert.True(start.z > camera.z && end.z < camera.z);
		}

		/// <summary>
		/// Checks that she flies from right to left first, then turns about each time
		/// </summary>
		[Fact]
		public void TurnsAboutEachTime()
		{
			Assert.False(MenuFlyover.LeftToRight(0));
			Assert.True(MenuFlyover.LeftToRight(1));
			Assert.False(MenuFlyover.LeftToRight(2));
			Assert.True(MenuFlyover.LeftToRight(3));
		}

		/// <summary>
		/// Checks that her swoop starts and ends where it's given, passes through the point she swoops on at its middle
		/// point, dives on the way down and climbs on the way up, and is level as she passes the point
		/// </summary>
		[Fact]
		public void SwoopsThroughTheGrab()
		{
			Vector3 start = new Vector3(-30f, 10f, 0f);
			Vector3 grab = new Vector3(0f, 1f, 0f);
			Vector3 end = new Vector3(30f, 15f, 0f);
			System.Collections.Generic.List<Vector3> points = MenuFlyover.Swoop(start, grab, end, 10);
			Assert.Equal(21, points.Count);
			Assert.Equal(start, points[0]);
			Assert.Equal(grab, points[10]);
			Assert.Equal(end, points[20]);
			Assert.True(points[5].y < start.y && points[5].y > grab.y, "she doesn't dive at " + points[5]);
			Assert.True(points[15].y > grab.y && points[15].y < end.y, "she doesn't climb at " + points[15]);
			Assert.True(Mathf.Abs(points[9].y - points[11].y) < 0.5f, "she isn't level as she passes the grab");
			foreach (Vector3 point in points)
			{
				Assert.True(point.y > grab.y - 0.5f, "she dips under the grab at " + point);
			}
		}

		/// <summary>
		/// Checks that her way along a run of points measures and walks the stretches in turn, facing along each
		/// </summary>
		[Fact]
		public void WalksAlongTheRun()
		{
			System.Collections.Generic.List<Vector3> points = new System.Collections.Generic.List<Vector3> { Vector3.zero, new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 5f) };
			Assert.Equal(10f, MenuFlyover.Length(points, 1), 3);
			Assert.Equal(15f, MenuFlyover.Length(points, 2), 3);
			Vector3 at = MenuFlyover.Along(points, 4f, out Vector3 way);
			Assert.Equal(4f, at.x, 3);
			Assert.Equal(1f, way.x, 3);
			at = MenuFlyover.Along(points, 12f, out way);
			Assert.Equal(10f, at.x, 3);
			Assert.Equal(2f, at.z, 3);
			Assert.Equal(1f, way.z, 3);
			at = MenuFlyover.Along(points, 99f, out way);
			Assert.Equal(5f, at.z, 3);
		}

		/// <summary>
		/// Checks that the way across at a distance reaches past the view's sides at that distance
		/// </summary>
		[Fact]
		public void FliesAcrossAtADistance()
		{
			MenuFlyover.Path(Vector3.zero, Vector3.forward, Vector3.right, Vector3.up, 60f, 1.5f, true, 20f, out Vector3 start, out Vector3 end);
			float halfWidth = 20f * Mathf.Tan(30f * Mathf.Deg2Rad) * 1.5f;
			Assert.Equal(20f, start.z, 3);
			Assert.True(start.x < -halfWidth && end.x > halfWidth);
		}

		/// <summary>
		/// Checks that she swoops on the fourth time she sets out, and that it's one of her left to right passes
		/// </summary>
		[Fact]
		public void SwoopsOnTheFourthPass()
		{
			Assert.Equal(3, MenuFlyover.SwoopFlight);
			Assert.True(MenuFlyover.LeftToRight(MenuFlyover.SwoopFlight));
		}

		/// <summary>
		/// Checks that her bob stays within BobHeight of her way
		/// </summary>
		[Fact]
		public void BobsWithinItsHeight()
		{
			for (float time = 0f; time < 10f; time += 0.1f)
			{
				Assert.InRange(MenuFlyover.Bob(time), -MenuFlyover.BobHeight - 0.001f, MenuFlyover.BobHeight + 0.001f);
			}
			Assert.Equal(0f, MenuFlyover.Bob(0f), 3);
		}
	}
}
