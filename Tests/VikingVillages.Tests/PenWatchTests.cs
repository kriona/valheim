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

		/// <summary>
		/// Checks that an animal's motion is told across the ground and up or down apart, with a slow drift counted as
		/// standing still
		/// </summary>
		[Fact]
		public void TellsMotionAcrossAndUpOrDown()
		{
			Assert.Equal("still", PenWatch.MotionWords(Vector3.zero));
			Assert.Equal("still", PenWatch.MotionWords(new Vector3(0.05f, -0.05f, 0.05f)));
			Assert.Equal("moving " + 5f.ToString("F1") + " m/s across", PenWatch.MotionWords(new Vector3(3f, 0f, 4f)));
			Assert.Equal("moving " + 0f.ToString("F1") + " m/s across and " + 5.6f.ToString("F1") + " m/s down", PenWatch.MotionWords(new Vector3(0f, -5.6f, 0f)));
			Assert.Equal("moving " + 2f.ToString("F1") + " m/s across and " + 1.5f.ToString("F1") + " m/s up", PenWatch.MotionWords(new Vector3(0f, 1.5f, 2f)));
		}

		/// <summary>
		/// Checks that an animal is told as after its target, going for food, walking to a spot in or outside its pen or
		/// standing, and as pushed only when it moves while standing still or against the way it walks
		/// </summary>
		[Fact]
		public void TellsWhereAnAnimalIsGoing()
		{
			Vector3 east = new Vector3(1f, 0f, 0f);
			Assert.Equal("going after its target", PenWatch.GoingWords(true, true, true, east, east));
			Assert.Equal("going for food", PenWatch.GoingWords(false, true, true, east, east));
			Assert.Equal("walking to a spot in its pen", PenWatch.GoingWords(false, false, true, east, east));
			Assert.Equal("walking to a spot outside its pen", PenWatch.GoingWords(false, false, false, east, east));
			Assert.Equal("standing", PenWatch.GoingWords(false, false, true, Vector3.zero, new Vector3(0.3f, -4f, 0f)));
			Assert.Equal("standing, pushed", PenWatch.GoingWords(false, false, true, Vector3.zero, east * 6.8f));
			Assert.Equal("walking to a spot in its pen, pushed", PenWatch.GoingWords(false, false, true, east, -east));
		}

		/// <summary>
		/// Checks that the gap between two bodies is what's left of the distance between their middles past both radii -
		/// two lox side by side a meter apart, or none when they touch or overlap
		/// </summary>
		[Fact]
		public void FindsTheGapBetweenBodies()
		{
			Assert.Equal(1f, PenWatch.Gap(new Vector3(0f, 1.8f, 0f), 1.5f, new Vector3(4f, 1.8f, 0f), 1.5f), 3);
			Assert.Equal(0f, PenWatch.Gap(new Vector3(0f, 1.8f, 0f), 1.5f, new Vector3(3f, 1.8f, 0f), 1.5f), 3);
			Assert.Equal(0f, PenWatch.Gap(new Vector3(0f, 3.5f, 0f), 1.5f, new Vector3(0.5f, 1.8f, 0f), 1.5f), 3);
		}

		/// <summary>
		/// Checks that another animal's feet are told as lower, higher or level with the animal's
		/// </summary>
		[Fact]
		public void TellsHowHighAnotherStands()
		{
			Assert.Equal("level with it", PenWatch.HeightWords(0.05f));
			Assert.Equal(1.4f.ToString("F1") + "m lower", PenWatch.HeightWords(1.4f));
			Assert.Equal(0.6f.ToString("F1") + "m higher", PenWatch.HeightWords(-0.6f));
		}
	}
}
