using UnityEngine;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests where on the screen the subtitles go
	/// </summary>
	public class PlacementTests
	{
		private const float Spacing = 55f;

		[Theory]
		[InlineData("BottomRight", -20f, 100f)]
		[InlineData("BottomLeft", 225f, 58f)]
		[InlineData("TopLeft", 40f, -345f)]
		[InlineData("UnderMap", -40f, -246f)]
		[InlineData("UnderEffects", -271f, -45f)]
		public void EachLocationIsInsideItsCorner(string name, float x, float y)
		{
			SubtitleLocation location = System.Enum.Parse<SubtitleLocation>(name);
			Vector2 position = Placement.FromCorner(Placement.Corner(location), Placement.Inset(location, false, 0, Spacing));
			Assert.Equal(x, position.x, 3);
			Assert.Equal(y, position.y, 3);
		}

		[Theory]
		[InlineData(0, 45f)]
		[InlineData(1, 150f)]
		[InlineData(2, 205f)]
		[InlineData(3, 260f)]
		public void MovesDownForEachRowOfEffects(int rows, float down)
		{
			Assert.Equal(down, Placement.Inset(SubtitleLocation.UnderEffects, false, rows, Spacing).y, 3);
		}

		[Fact]
		public void MovesBelowTheShipControlsOnlyUnderTheMap()
		{
			Assert.Equal(530f, Placement.Inset(SubtitleLocation.UnderMap, true, 0, Spacing).y, 3);
			Assert.Equal(100f, Placement.Inset(SubtitleLocation.BottomRight, true, 0, Spacing).y, 3);
		}

		[Theory]
		[InlineData(0f, 0, 60f)]
		[InlineData(0f, 2, 0f)]
		[InlineData(1f, 0, 0f)]
		[InlineData(1f, 2, -60f)]
		public void NewestLineIsAtTheBottom(float cornerY, int index, float offset)
		{
			Assert.Equal(offset, Placement.LineOffset(new Vector2(1f, cornerY), index, 3, 30f), 3);
		}
	}
}
