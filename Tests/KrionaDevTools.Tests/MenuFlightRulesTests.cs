using UnityEngine;
using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests where the main menu's camera looks and how fast it flies
	/// </summary>
	public class MenuFlightRulesTests
	{
		/// <summary>
		/// Checks that the angles match the way the camera faces, so a flight starts without a jump
		/// </summary>
		/// <param name="x">The way it faces, east</param>
		/// <param name="y">The way it faces, up</param>
		/// <param name="z">The way it faces, north</param>
		/// <param name="turn">The turn to the right expected</param>
		/// <param name="tilt">The tilt down expected</param>
		[Theory]
		[InlineData(0f, 0f, 1f, 0f, 0f)]
		[InlineData(1f, 0f, 0f, 90f, 0f)]
		[InlineData(-1f, 0f, 0f, -90f, 0f)]
		[InlineData(0f, -1f, 1f, 0f, 45f)]
		[InlineData(1f, 1f, 0f, 90f, -45f)]
		public void FindsTheAnglesOfADirection(float x, float y, float z, float turn, float tilt)
		{
			Vector2 angles = MenuFlightRules.LookAngles(new Vector3(x, y, z));
			Assert.Equal(turn, angles.x, 3);
			Assert.Equal(tilt, angles.y, 3);
		}

		/// <summary>
		/// Checks that moving the mouse right turns right and moving it up looks up
		/// </summary>
		[Fact]
		public void TurnsWithTheMouse()
		{
			Vector2 angles = MenuFlightRules.Turn(new Vector2(350f, 10f), new Vector2(20f, 5f));
			Assert.Equal(10f, angles.x, 3);
			Assert.Equal(5f, angles.y, 3);
		}

		/// <summary>
		/// Checks that the camera can't tip over backward or forward
		/// </summary>
		[Fact]
		public void StopsShortOfThePoles()
		{
			Assert.Equal(-89f, MenuFlightRules.Turn(Vector2.zero, new Vector2(0f, 500f)).y);
			Assert.Equal(89f, MenuFlightRules.Turn(Vector2.zero, new Vector2(0f, -500f)).y);
		}

		/// <summary>
		/// Checks that the wheel speeds up and slows down within limits, and leaves the speed alone when still
		/// </summary>
		[Fact]
		public void ChangesSpeedWithinLimits()
		{
			Assert.Equal(10f, MenuFlightRules.ChangeSpeed(10f, 0f));
			Assert.Equal(12.5f, MenuFlightRules.ChangeSpeed(10f, 0.1f), 3);
			Assert.Equal(8f, MenuFlightRules.ChangeSpeed(10f, -0.1f), 3);
			Assert.Equal(100f, MenuFlightRules.ChangeSpeed(100f, 1f));
			Assert.Equal(1f, MenuFlightRules.ChangeSpeed(1f, -1f));
		}
	}
}
