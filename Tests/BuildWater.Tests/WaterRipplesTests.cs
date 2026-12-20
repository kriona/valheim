using System;
using UnityEngine;
using Xunit;

namespace BuildWater.Tests
{
	/// <summary>
	/// Tests of how far the ripples around a character in built water may reach
	/// </summary>
	public class WaterRipplesTests
	{
		/// <summary>
		/// Water filling a 4 m square from (0, 0) to (4, 4)
		/// </summary>
		private static readonly Func<Vector2, bool> Square = (Vector2 point) => point.x >= 0f && point.x <= 4f && point.y >= 0f && point.y <= 4f;

		/// <summary>
		/// Checks that the reach stops short of the nearest side, rounded down to the rings looked at
		/// </summary>
		/// <param name="x">The middle's x</param>
		/// <param name="y">The middle's y</param>
		/// <param name="expected">How far the water reaches all around it</param>
		[Theory]
		[InlineData(2f, 2f, 2f)]
		[InlineData(1f, 2f, 1f)]
		[InlineData(0.6f, 2f, 0.5f)]
		[InlineData(0.1f, 2f, 0f)]
		public void StopsAtTheNearestSide(float x, float y, float expected)
		{
			Assert.Equal(expected, WaterRipples.Reach(Square, new Vector2(x, y), 2.5f), 4);
		}

		/// <summary>
		/// Checks that water reaching past the farthest worth looking gives that, and a point out of water gives nothing
		/// </summary>
		[Fact]
		public void KeepsWithinTheFarthest()
		{
			Assert.Equal(2.5f, WaterRipples.Reach((Vector2 point) => true, Vector2.zero, 2.5f), 4);
			Assert.Equal(0f, WaterRipples.Reach(Square, new Vector2(-1f, 2f), 2.5f), 4);
		}
	}
}
