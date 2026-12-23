using UnityEngine;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests how big a subtitle's arrow is
	/// </summary>
	public class BearingTests
	{
		[Theory]
		[InlineData(0f, 1f)]
		[InlineData(5f, 1f)]
		[InlineData(27.5f, 0.8f)]
		[InlineData(50f, 0.6f)]
		[InlineData(200f, 0.6f)]
		public void ArrowShrinksWithDistance(float distance, float size)
		{
			Vector3 player = new Vector3(100f, 30f, -40f);
			Assert.Equal(size, Bearing.Size(player, player + new Vector3(0f, 0f, distance)), 3);
		}
	}
}
