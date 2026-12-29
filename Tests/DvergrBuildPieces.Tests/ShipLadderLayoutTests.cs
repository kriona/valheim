using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests of where a ship ladder's boards go and where someone using it is looked for room to stand
	/// </summary>
	public class ShipLadderLayoutTests
	{
		/// <summary>
		/// Checks that the boards fill the ladder's height and width and stay inside its collider
		/// </summary>
		[Fact]
		public void BoardsFillTheLadder()
		{
			Vector3 half = new Vector3(ShipLadderLayout.HalfWidth, ShipLadderLayout.HalfHeight, ShipLadderLayout.HalfDepth);
			List<ShipLadderLayout.Board> boards = ShipLadderLayout.Boards();
			for (int axis = 0; axis < 3; axis++)
			{
				Assert.Equal(half[axis], boards.Max(board => board.Center[axis] + board.Size[axis] / 2f), 3);
				Assert.Equal(-half[axis], boards.Min(board => board.Center[axis] - board.Size[axis] / 2f), 3);
			}
		}

		/// <summary>
		/// Checks that the rungs are evenly spaced, the first and last as far from the ends as each other
		/// </summary>
		[Fact]
		public void RungsAreEvenlySpaced()
		{
			List<float> heights = ShipLadderLayout.Boards().Where(board => board.Center.x == 0f).Select(board => board.Center.y).ToList();
			Assert.Equal(8, heights.Count);
			Assert.Equal(0f, heights[0] + heights[7], 3);
			for (int i = 1; i < heights.Count; i++)
			{
				Assert.Equal(0.5f, heights[i - 1] - heights[i], 3);
			}
		}

		/// <summary>
		/// Checks that each side of a board is wound so it's seen from outside, and lies on the board's surface
		/// </summary>
		[Fact]
		public void SidesFaceOutward()
		{
			ShipLadderLayout.Board board = new ShipLadderLayout.Board { Center = new Vector3(1f, 2f, 3f), Size = new Vector3(0.2f, 4f, 0.6f) };
			List<Vector3> positions = new List<Vector3>();
			List<Vector3> normals = new List<Vector3>();
			ShipLadderLayout.Triangles(board, positions, normals);
			Assert.Equal(36, positions.Count);
			for (int i = 0; i < positions.Count; i += 3)
			{
				Vector3 wound = Vector3.Cross(positions[i + 1] - positions[i], positions[i + 2] - positions[i]).normalized;
				Assert.True(Vector3.Dot(wound, normals[i]) > 0.999f);
				Assert.Equal(Mathf.Abs(Vector3.Dot(board.Size, normals[i])) / 2f, Vector3.Dot(positions[i] - board.Center, normals[i]), 3);
			}
		}

		/// <summary>
		/// Checks that a spot to stand is looked for on both faces, the nearest rows first
		/// </summary>
		[Fact]
		public void LooksOnBothFaces()
		{
			List<Vector2> spots = ShipLadderLayout.StandSpots().ToList();
			Assert.Equal(new Vector2(0f, 0.6f), spots[0]);
			Assert.Equal(new Vector2(0f, -0.6f), spots[1]);
			Assert.All(spots, spot => Assert.Contains(new Vector2(spot.x, -spot.y), spots));
			for (int i = 1; i < spots.Count; i++)
			{
				Assert.True(Mathf.Abs(spots[i].y) >= Mathf.Abs(spots[i - 1].y));
			}
		}

		/// <summary>
		/// Checks that a ladder is carried on by one right above it, joined at either face or overlapping it, and not by
		/// itself, one below, one beside it or one with a gap between them
		/// </summary>
		/// <param name="x">Where the other is across the ladder</param>
		/// <param name="y">How much higher it is</param>
		/// <param name="z">Where it is through the ladder</param>
		/// <param name="carries">Whether it carries the ladder on</param>
		[Theory]
		[InlineData(0f, 4f, 0f, true)]
		[InlineData(0f, 4f, 0.17f, true)]
		[InlineData(0f, 4f, -0.17f, true)]
		[InlineData(0.1f, 4.1f, 0f, true)]
		[InlineData(0f, 2f, 0.17f, true)]
		[InlineData(0f, 0f, 0f, false)]
		[InlineData(0f, -4f, 0f, false)]
		[InlineData(0.72f, 4f, 0f, false)]
		[InlineData(0f, 4f, 1f, false)]
		[InlineData(0f, 5f, 0f, false)]
		public void LaddersCarryEachOtherOn(float x, float y, float z, bool carries)
		{
			Assert.Equal(carries, ShipLadderLayout.CarriesOn(new Vector3(x, y, z)));
		}

		/// <summary>
		/// Checks that someone on the deck a ladder leads to is at its top, and someone swimming, a rung down or well over
		/// it isn't
		/// </summary>
		/// <param name="over">How far their feet are over the spot the ladder leads up to</param>
		/// <param name="atTop">Whether they're at the top</param>
		[Theory]
		[InlineData(-0.1f, true)]
		[InlineData(-0.4f, true)]
		[InlineData(0.9f, true)]
		[InlineData(-1f, false)]
		[InlineData(-3.5f, false)]
		[InlineData(2f, false)]
		public void KnowsTheTop(float over, bool atTop)
		{
			Assert.Equal(atTop, ShipLadderLayout.AtTop(over));
		}

		/// <summary>
		/// Checks that the bottom is looked for across the ladder from whoever goes down first, the nearest spot first,
		/// then on their side, leaving no spot out
		/// </summary>
		/// <param name="side">How far out from the ladder they are</param>
		[Theory]
		[InlineData(0.8f)]
		[InlineData(-0.8f)]
		public void LooksAcrossTheLadderFirst(float side)
		{
			List<Vector2> spots = ShipLadderLayout.SpotsAcross(side).ToList();
			int half = spots.Count / 2;
			Assert.Equal(new Vector2(0f, -Mathf.Sign(side) * 0.6f), spots[0]);
			Assert.All(spots.Take(half), spot => Assert.True(spot.y * side < 0f));
			Assert.All(spots.Skip(half), spot => Assert.True(spot.y * side > 0f));
			Assert.Equal(ShipLadderLayout.StandSpots().Count(), spots.Distinct().Count());
			Assert.Equal(spots.Count, ShipLadderLayout.SpotsAcross(0f).Count());
		}

		/// <summary>
		/// Checks where someone going down a ladder ends up, by what's at its bottom
		/// </summary>
		/// <param name="surfaces">The heights that can be stood on, apart by spaces</param>
		/// <param name="bottom">The height of the ladder's bottom</param>
		/// <param name="ground">The height of the ground</param>
		/// <param name="afloat">The height of a swimmer's feet, 1.5 under the water</param>
		/// <param name="best">Where the feet go first</param>
		[Theory]
		// On land, with the ladder's end on the ground, sunk in it and short of it
		[InlineData("10", 10f, 10f, float.NegativeInfinity, 10f)]
		[InlineData("11.5", 10f, 11.5f, float.NegativeInfinity, 11.5f)]
		[InlineData("7", 10f, 7f, float.NegativeInfinity, 7f)]
		// On the floor it ends at rather than one below it, and never on a floor buried in the ground
		[InlineData("10.2 7 5", 10f, 5f, float.NegativeInfinity, 10.2f)]
		[InlineData("12 10", 10f, 12f, float.NegativeInfinity, 12f)]
		// Afloat in deep water, with the ladder's end far under it, near its surface and over it
		[InlineData("20", 24f, 20f, 28.5f, 28.5f)]
		[InlineData("20", 29f, 20f, 28.5f, 28.5f)]
		[InlineData("", 31f, 20f, 28.5f, 28.5f)]
		// On the bottom in water shallow enough to stand in
		[InlineData("29.2", 28f, 29.2f, 28.5f, 29.2f)]
		// On a landing over the water that the ladder ends at
		[InlineData("31", 31f, 20f, 28.5f, 31f)]
		public void GoesDownToTheRightHeight(string surfaces, float bottom, float ground, float afloat, float best)
		{
			List<float> heights = surfaces.Split(' ').Where(height => height.Length > 0).Select(height => float.Parse(height, System.Globalization.CultureInfo.InvariantCulture)).ToList();
			Assert.Equal(best, ShipLadderLayout.BottomFeet(heights, bottom, ground, afloat)[0], 3);
		}

		/// <summary>
		/// Checks how far down something to stand on is looked for - as deep as someone can stand in water within reach, and
		/// never to the ground or seabed far under a ladder that ends high over it
		/// </summary>
		/// <param name="bottom">The height of the ladder's bottom</param>
		/// <param name="ground">The height of the ground</param>
		/// <param name="afloat">The height of a swimmer's feet</param>
		/// <param name="lowest">The lowest height looked at</param>
		[Theory]
		[InlineData(40f, 5f, float.NegativeInfinity, 36f)]
		[InlineData(30f, 30f, float.NegativeInfinity, 26f)]
		[InlineData(33.5f, 29f, 28.5f, 28.95f)]
		[InlineData(33.5f, 5f, 28.5f, 28.45f)]
		[InlineData(28f, 5f, 28.5f, 24f)]
		public void LooksNoDeeperThanItLeads(float bottom, float ground, float afloat, float lowest)
		{
			Assert.Equal(lowest, ShipLadderLayout.LookDownTo(bottom, ground, afloat), 3);
		}

		/// <summary>
		/// Checks that a boat or landing by a ladder in deep water is tried after floating there, for when it's in the way,
		/// and that nothing under a swimmer's feet ever is
		/// </summary>
		[Fact]
		public void TriesABoatInTheWay()
		{
			Assert.Equal(new[] { 28.5f, 30.8f }, ShipLadderLayout.BottomFeet(new[] { 30.8f, 27f, 20f }, 26f, 20f, 28.5f));
			Assert.Empty(ShipLadderLayout.BottomFeet(new float[0], 10f, 10f, float.NegativeInfinity));
		}

		/// <summary>
		/// Checks which of two places by a ladder's bottom someone going down it is put at, the first tried or the second
		/// </summary>
		/// <param name="bottom">The height of the ladder's bottom</param>
		/// <param name="water">The height of the water's surface, or negative infinity with none</param>
		/// <param name="first">The height of their feet at the first place</param>
		/// <param name="second">The height of their feet at the second</param>
		/// <param name="picksSecond">Whether the second is picked</param>
		[Theory]
		// The deck a ladder is sunk in, over the sea or the ground seen through a gap in the deck, whichever is tried first
		[InlineData(33.33f, 30f, 28.5f, 34f, true)]
		[InlineData(33.33f, 30f, 34f, 28.5f, false)]
		[InlineData(33.33f, float.NegativeInfinity, 31.9f, 34f, true)]
		// The first of two on uneven ground
		[InlineData(34f, float.NegativeInfinity, 33.7f, 34f, false)]
		// The first when a ladder ends at the water or under it, whether they'd wade or float at either
		[InlineData(29.95f, 30f, 28.5f, 29.2f, false)]
		[InlineData(29.95f, 30f, 29.2f, 28.5f, false)]
		[InlineData(28f, 30f, 28.5f, 28.5f, false)]
		// The first when both are in the water under a ladder that ends over it
		[InlineData(32f, 30f, 28.5f, 29.2f, false)]
		public void PicksThePlaceTheLadderEndsAt(float bottom, float water, float first, float second, bool picksSecond)
		{
			float best = ShipLadderLayout.OffBottom(first, bottom, water);
			Assert.True(ShipLadderLayout.IsNearer(best, float.PositiveInfinity));
			Assert.Equal(picksSecond, ShipLadderLayout.IsNearer(ShipLadderLayout.OffBottom(second, bottom, water), best));
		}

		/// <summary>
		/// Checks that there's one ship ladder in each wood, each keeping the skin worlds hold it by
		/// </summary>
		[Fact]
		public void ComesInBothWoods()
		{
			Assert.Equal(new[] { "DvergrWoodShipLadder 80", "DvergrTownShipLadder 180" }, DvergrPieces.Kinds.Where(kind => kind.ShipLadder).Select(kind => kind.PrefabName + " " + kind.Skin));
		}
	}
}
