using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;
using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests the rules behind the zz_levelground command - reading its words, the square or circle, the stone floors that
	/// cover it and how far the ground at a spot moves
	/// </summary>
	public class LevelGroundRulesTests
	{
		/// <summary>
		/// Checks that the meters, circle, floor and confirm are read in any order and any case
		/// </summary>
		[Fact]
		public void ReadsTheWordsInAnyOrder()
		{
			Assert.True(LevelGroundRules.TryParse(new List<string> { "Floor", "12", "CONFIRM", "Circle" }, out LevelGroundRules.Request request, out string error));
			Assert.Equal("", error);
			Assert.Equal(12, request.Reach);
			Assert.True(request.HasReach);
			Assert.True(request.Circle);
			Assert.True(request.Floor);
			Assert.True(request.Confirm);
		}

		/// <summary>
		/// Checks that confirm on its own asks for nothing else
		/// </summary>
		[Fact]
		public void ReadsConfirmAlone()
		{
			Assert.True(LevelGroundRules.TryParse(new List<string> { "confirm" }, out LevelGroundRules.Request request, out _));
			Assert.False(request.HasReach);
			Assert.False(request.Circle);
			Assert.False(request.Floor);
			Assert.True(request.Confirm);
		}

		/// <summary>
		/// Checks that meters out of range, fractions and other words are turned down
		/// </summary>
		/// <param name="word">The word given</param>
		[Theory]
		[InlineData("0")]
		[InlineData("-3")]
		[InlineData("65")]
		[InlineData("2.5")]
		[InlineData("floors")]
		public void TurnsDownOtherWords(string word)
		{
			Assert.False(LevelGroundRules.TryParse(new List<string> { word }, out _, out string error));
			Assert.NotEqual("", error);
		}

		/// <summary>
		/// Checks that what the Ashlands' ruins and fortresses are built of is told from the rocks, trees and ships named
		/// after the Ashlands
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <param name="expected">Whether it's one of their pieces</param>
		[Theory]
		[InlineData("Ashlands_Wall_2x2", true)]
		[InlineData("Ashlands_Wall_2x2_cornerL_top", true)]
		[InlineData("Ashlands_Fortress_Gate_Door", true)]
		[InlineData("Ashlands_floor_large", true)]
		[InlineData("Ashlands_Pillar4", true)]
		[InlineData("Ashland_Steepstair", true)]
		[InlineData("ashland_pot3_red", true)]
		[InlineData("MountainKit_brazier_purple", true)]
		[InlineData("asksvin_carrion2", true)]
		[InlineData("Ashlands_rock1", false)]
		[InlineData("Ashlands_rock2", false)]
		[InlineData("AshlandsTree1", false)]
		[InlineData("VikingShip_Ashlands", false)]
		[InlineData("TreasureChest_ashland_stone", false)]
		[InlineData("", false)]
		public void TellsTheAshlandsPieces(string prefab, bool expected)
		{
			Assert.Equal(expected, LevelGroundRules.IsAshlandsPiece(prefab));
		}

		/// <summary>
		/// Checks that the square's middle is put on the nearest whole meter, keeping the height
		/// </summary>
		[Fact]
		public void SnapsTheMiddleToAWholeMeter()
		{
			Vector3 center = LevelGroundRules.SnapCenter(new Vector3(10.4f, 33.3f, -7.6f));
			Assert.Equal(10f, center.x);
			Assert.Equal(33.3f, center.y);
			Assert.Equal(-8f, center.z);
		}

		/// <summary>
		/// Checks that the square takes in its edges and nothing past them, at any height
		/// </summary>
		/// <param name="x">The spot, east of the middle</param>
		/// <param name="z">The spot, north of the middle</param>
		/// <param name="expected">Whether it's in the square</param>
		[Theory]
		[InlineData(0f, 0f, true)]
		[InlineData(5f, -5f, true)]
		[InlineData(-5f, 4.2f, true)]
		[InlineData(5.5f, 0f, false)]
		[InlineData(0f, -6f, false)]
		public void SquareTakesInItsEdges(float x, float z, bool expected)
		{
			Vector3 center = new Vector3(100f, 20f, 200f);
			Assert.Equal(expected, LevelGroundRules.InArea(center, 5, false, center + new Vector3(x, 40f, z)));
		}

		/// <summary>
		/// Checks that the circle takes in its edge and leaves out the square's corners, at any height
		/// </summary>
		/// <param name="x">The spot, east of the middle</param>
		/// <param name="z">The spot, north of the middle</param>
		/// <param name="expected">Whether it's in the circle</param>
		[Theory]
		[InlineData(0f, 0f, true)]
		[InlineData(5f, 0f, true)]
		[InlineData(-3f, 4f, true)]
		[InlineData(4f, 4f, false)]
		[InlineData(5f, -5f, false)]
		[InlineData(0f, -5.5f, false)]
		public void CircleLeavesOutTheCorners(float x, float z, bool expected)
		{
			Vector3 center = new Vector3(100f, 20f, 200f);
			Assert.Equal(expected, LevelGroundRules.InArea(center, 5, true, center + new Vector3(x, 40f, z)));
		}

		/// <summary>
		/// Checks that the stone floors cover the square edge to edge, reach of them along each side, each 2 meters from
		/// the next and none past the edge
		/// </summary>
		[Fact]
		public void FloorsCoverTheSquare()
		{
			Vector3 center = new Vector3(10f, 30f, -4f);
			List<Vector3> spots = LevelGroundRules.FloorSpots(center, 3, false);
			Assert.Equal(9, spots.Count);
			Assert.Contains(new Vector3(8f, 30f, -6f), spots);
			Assert.Contains(new Vector3(10f, 30f, -4f), spots);
			Assert.Contains(new Vector3(12f, 30f, -2f), spots);
			foreach (Vector3 spot in spots)
			{
				Assert.True(Mathf.Abs(spot.x - center.x) + LevelGroundRules.FloorHalf <= 3f);
				Assert.True(Mathf.Abs(spot.z - center.z) + LevelGroundRules.FloorHalf <= 3f);
			}
		}

		/// <summary>
		/// Checks that an even reach puts a floor's edge, not its middle, on the square's middle
		/// </summary>
		[Fact]
		public void FloorsMeetAtTheMiddleForAnEvenReach()
		{
			List<Vector3> spots = LevelGroundRules.FloorSpots(Vector3.zero, 2, false);
			Assert.Equal(4, spots.Count);
			Assert.Contains(new Vector3(-1f, 0f, -1f), spots);
			Assert.Contains(new Vector3(1f, 0f, 1f), spots);
		}

		/// <summary>
		/// Checks that a circle's floors are the square's without those whose middles lie past its edge
		/// </summary>
		[Fact]
		public void CircleFloorsLeaveOutTheCorners()
		{
			List<Vector3> spots = LevelGroundRules.FloorSpots(Vector3.zero, 4, true);
			Assert.Equal(12, spots.Count);
			Assert.Contains(new Vector3(3f, 0f, 1f), spots);
			Assert.DoesNotContain(new Vector3(3f, 0f, 3f), spots);
			Assert.Single(LevelGroundRules.FloorSpots(Vector3.zero, 1, true));
		}

		/// <summary>
		/// Checks that a player in the corner a circle's floors leave out isn't caught inside them, and one over its
		/// outermost floor is
		/// </summary>
		[Fact]
		public void FindsAPlayerInsideACirclesFloors()
		{
			Assert.False(LevelGroundRules.InsideFloors(Vector3.zero, 4, true, new Vector3(3f, 0f, 3f)));
			Assert.True(LevelGroundRules.InsideFloors(Vector3.zero, 4, false, new Vector3(3f, 0f, 3f)));
			Assert.True(LevelGroundRules.InsideFloors(Vector3.zero, 4, true, new Vector3(3.8f, 0f, 1f)));
		}

		/// <summary>
		/// Checks that a player standing on the leveled ground, or with their body over the square's edge, is caught
		/// inside the floors, and that one on top of them, out past the edge or far below isn't
		/// </summary>
		/// <param name="x">Where they stand, east of the middle</param>
		/// <param name="y">Where they stand, above the leveled ground</param>
		/// <param name="z">Where they stand, north of the middle</param>
		/// <param name="expected">Whether they're caught inside</param>
		[Theory]
		[InlineData(0f, 0f, 0f, true)]
		[InlineData(2.5f, 0.6f, -1f, true)]
		[InlineData(4.3f, 0f, 0f, true)]
		[InlineData(0f, -1f, 0f, true)]
		[InlineData(0f, 1f, 0f, false)]
		[InlineData(0f, 1.4f, 0f, false)]
		[InlineData(4.6f, 0f, 0f, false)]
		[InlineData(0f, 0f, -5f, false)]
		[InlineData(0f, -3f, 0f, false)]
		public void FindsAPlayerInsideTheFloors(float x, float y, float z, bool expected)
		{
			Vector3 center = new Vector3(100f, 20f, 200f);
			Assert.Equal(expected, LevelGroundRules.InsideFloors(center, 4, false, center + new Vector3(x, y, z)));
		}

		/// <summary>
		/// Checks that the floors' top lies a floor's thickness above the leveled ground, with their middles half that
		/// </summary>
		[Fact]
		public void FloorsRestOnTheGround()
		{
			Assert.Equal(21f, LevelGroundRules.FloorTop(new Vector3(0f, 20f, 0f)), 3);
			Assert.Equal(LevelGroundRules.FloorHeight, LevelGroundRules.FloorLift * 2f, 3);
		}

		/// <summary>
		/// Checks that each column of a zone's ground paint is placed at the middle of the meter the game reads it for -
		/// Heightmap.IsCleared reads column floor(x + 32) at x meters east of a 64 meter zone's middle
		/// </summary>
		/// <param name="pixel">The paint's column</param>
		/// <param name="expected">The middle of its meter, east of the zone's middle</param>
		[Theory]
		[InlineData(0, -31.5f)]
		[InlineData(32, 0.5f)]
		[InlineData(64, 32.5f)]
		public void PaintCellsSitWhereTheGameReadsThem(int pixel, float expected)
		{
			float offset = GroundRules.MaskCellOffset(pixel, 32, 1f);
			Assert.Equal(expected, offset, 3);
			Assert.Equal(pixel, Mathf.FloorToInt(offset + 32f));
		}

		/// <summary>
		/// Checks that the paint columns found between two coordinates are the ones whose middles lie from the first up
		/// to but not including the second, as checking each column does, across edges on and between the middles, in
		/// zones away from the world's middle
		/// </summary>
		/// <param name="middle">The zone's middle, in meters</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(3136f)]
		[InlineData(-1856f)]
		public void PaintSpanMatchesEachCellsMiddle(float middle)
		{
			const int half = 32;
			const int count = 65;
			for (float from = -40f; from <= 40f; from += 0.25f)
			{
				for (float width = 0f; width <= 6f; width += 0.75f)
				{
					float start = middle + from;
					float end = start + width;
					bool any = GroundRules.MaskCellSpan(start, end, middle, half, 1f, count, out int first, out int last);
					List<int> expected = new List<int>();
					for (int pixel = 0; pixel < count; pixel++)
					{
						float cell = middle + GroundRules.MaskCellOffset(pixel, half, 1f);
						if (cell >= start && cell < end)
						{
							expected.Add(pixel);
						}
					}
					Assert.Equal(expected.Count > 0, any);
					List<int> found = new List<int>();
					for (int pixel = first; pixel <= last; pixel++)
					{
						found.Add(pixel);
					}
					Assert.Equal(expected, found);
				}
			}
		}

		/// <summary>
		/// Checks that a span past a zone's edge stops at its last column, and one wholly outside it finds none
		/// </summary>
		[Fact]
		public void PaintSpanStaysInTheZone()
		{
			Assert.True(GroundRules.MaskCellSpan(30f, 100f, 0f, 32, 1f, 65, out int first, out int last));
			Assert.Equal(62, first);
			Assert.Equal(64, last);
			Assert.True(GroundRules.MaskCellSpan(-100f, -31f, 0f, 32, 1f, 65, out first, out last));
			Assert.Equal(0, first);
			Assert.Equal(0, last);
			Assert.False(GroundRules.MaskCellSpan(40f, 50f, 0f, 32, 1f, 65, out first, out last));
			Assert.True(first > last);
			Assert.False(GroundRules.MaskCellSpan(-50f, -40f, 0f, 32, 1f, 65, out first, out last));
			Assert.True(first > last);
		}

		/// <summary>
		/// Checks that a span narrower than a meter lying between two cells' middles finds none, and one reaching just
		/// onto a middle takes that cell in
		/// </summary>
		[Fact]
		public void PaintSpanBetweenMiddlesFindsNone()
		{
			Assert.False(GroundRules.MaskCellSpan(0.6f, 1.4f, 0f, 32, 1f, 65, out _, out _));
			Assert.True(GroundRules.MaskCellSpan(0.6f, 1.6f, 0f, 32, 1f, 65, out int first, out int last));
			Assert.Equal(33, first);
			Assert.Equal(33, last);
			Assert.False(GroundRules.MaskCellSpan(0.5f, 0.5f, 0f, 32, 1f, 65, out _, out _));
		}

		/// <summary>
		/// Checks that a spot's level change takes it to the height asked for, folding in its smoothing
		/// </summary>
		[Fact]
		public void LevelsToTheHeight()
		{
			// At 12 with 1 raised and 0.5 smoothed, it stands on ground the world made at 10.5
			float delta = GroundRules.LevelDelta(1f, 0.5f, 12f, 9f, out bool reached);
			Assert.True(reached);
			Assert.Equal(-1.5f, delta, 3);
		}

		/// <summary>
		/// Checks that a spot can't be moved more than 8 meters from the ground the world made, and says so
		/// </summary>
		[Fact]
		public void StopsEightMetersFromTheWorldsGround()
		{
			float dug = GroundRules.LevelDelta(-2f, 0f, 20f, 5f, out bool dugAll);
			Assert.False(dugAll);
			Assert.Equal(-8f, dug, 3);
			float raised = GroundRules.LevelDelta(0f, 0f, 0f, 9f, out bool raisedAll);
			Assert.False(raisedAll);
			Assert.Equal(8f, raised, 3);
		}
	}
}
