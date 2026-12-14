using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log tells a village's livestock getting out of its pen - when one is inside, when it's out,
	/// and where it crossed the fence
	/// </summary>
	public class PenWatchTests
	{
		/// <summary>
		/// Half a hen pen, inside its fence
		/// </summary>
		private static readonly Vector2 Half = new Vector2(4f, 4f);

		/// <summary>
		/// Checks that an animal is inside up to its pen's fence, and out only once it's past the fence by OutMargin, so
		/// one pressed against the fence from inside, or standing on it, is neither
		/// </summary>
		/// <param name="x">Where it stands across the pen</param>
		/// <param name="y">Where it stands along the pen</param>
		/// <param name="inside">Whether it's inside</param>
		/// <param name="outside">Whether it's out</param>
		[Theory]
		[InlineData(0f, 0f, true, false)]
		[InlineData(4f, -4f, true, false)]
		[InlineData(4.3f, 0f, false, false)]
		[InlineData(0f, -4.7f, false, false)]
		[InlineData(4.8f, 0f, false, true)]
		[InlineData(-1f, 6f, false, true)]
		public void TellsInsideFromOut(float x, float y, bool inside, bool outside)
		{
			Vector2 local = new Vector2(x, y);
			Assert.Equal(inside, PenWatch.Inside(local, Half));
			Assert.Equal(outside, PenWatch.Out(local, Half));
		}

		/// <summary>
		/// Checks that the crossing is where the line from inside to outside meets the fence - on the side it leaves by,
		/// or at the corner it cuts across
		/// </summary>
		[Fact]
		public void FindsWhereItCrossedTheFence()
		{
			Assert.Equal(new Vector2(4f, 1f), PenWatch.FenceCrossing(new Vector2(2f, 1f), new Vector2(6f, 1f), Half));
			Assert.Equal(new Vector2(-1f, 4f), PenWatch.FenceCrossing(new Vector2(-1f, 0f), new Vector2(-1f, 8f), Half));
			Assert.Equal(new Vector2(-4f, -2f), PenWatch.FenceCrossing(new Vector2(0f, 0f), new Vector2(-8f, -4f), Half));
			Assert.Equal(new Vector2(4f, 4f), PenWatch.FenceCrossing(new Vector2(2f, 2f), new Vector2(6f, 6f), Half));
		}

		/// <summary>
		/// Checks that a line that never leaves the fence gives the point it ends at
		/// </summary>
		[Fact]
		public void GivesTheEndOfALineThatStaysInside()
		{
			Assert.Equal(new Vector2(1f, 2f), PenWatch.FenceCrossing(new Vector2(0f, 0f), new Vector2(1f, 2f), Half));
		}

		/// <summary>
		/// Checks that an animal counts as up on something only from PerchRise above the ground under it - a lox on top
		/// of a 2 meter wall is, one standing on a step or a slope isn't
		/// </summary>
		/// <param name="rise">How far its feet are above the ground under it</param>
		/// <param name="expected">Whether it's up on something</param>
		[Theory]
		[InlineData(0f, false)]
		[InlineData(0.4f, false)]
		[InlineData(0.99f, false)]
		[InlineData(1f, true)]
		[InlineData(1.9f, true)]
		[InlineData(-0.5f, false)]
		public void PerchedFromPerchRise(float rise, bool expected)
		{
			Assert.Equal(expected, PenWatch.Perched(rise));
		}
	}
}
