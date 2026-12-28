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
		/// Checks that there's one ship ladder in each wood, each keeping the skin worlds hold it by
		/// </summary>
		[Fact]
		public void ComesInBothWoods()
		{
			Assert.Equal(new[] { "DvergrWoodShipLadder 80", "DvergrTownShipLadder 180" }, DvergrPieces.Kinds.Where(kind => kind.ShipLadder).Select(kind => kind.PrefabName + " " + kind.Skin));
		}
	}
}
