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
