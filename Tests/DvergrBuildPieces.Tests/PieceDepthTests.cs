using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how far a piece's meshes are pushed out, how its tie is worked out, how much a mesh is widened along each
	/// axis and where its transform goes so its middle stays put
	/// </summary>
	public class PieceDepthTests
	{
		/// <summary>
		/// A 4mm step, as the Spacing setting has it by default
		/// </summary>
		private const float Spacing = 0.004f;

		/// <summary>
		/// Checks that every piece of one rank is pushed out between a quarter of a step and a whole step past the
		/// steps of the ranks below it, so no piece of one rank reaches one of the next
		/// </summary>
		[Fact]
		public void RanksNeverOverlap()
		{
			Assert.Equal(0.001f, PieceDepth.Lift(0, 0f, Spacing), 6);
			Assert.True(PieceDepth.Lift(0, 0.9999f, Spacing) < Spacing);
			Assert.Equal(0.005f, PieceDepth.Lift(1, 0f, Spacing), 6);
			Assert.True(PieceDepth.Lift(0, 0.9999f, Spacing) < PieceDepth.Lift(1, 0f, Spacing));
			Assert.True(PieceDepth.Lift(2, 0.5f, Spacing) > PieceDepth.Lift(1, 0.5f, Spacing));
		}

		/// <summary>
		/// Checks that a piece gets the same tie every time, whatever the case of its prefab name, and within 0 up to 1
		/// </summary>
		[Fact]
		public void TieIsTheSameEveryTime()
		{
			Vector3 at = new Vector3(2712.31f, 69.8f, -5913.06f);
			float tie = PieceDepth.Tie("piece_dvergr_pole", at);
			Assert.Equal(tie, PieceDepth.Tie("Piece_Dvergr_Pole", at));
			Assert.InRange(tie, 0f, 0.99999f);
		}

		/// <summary>
		/// Checks that two pieces a centimeter apart, or of different prefabs at one spot, get different ties, and that
		/// a piece moved less than half a centimeter keeps its tie
		/// </summary>
		[Fact]
		public void TieDiffersBetweenPieces()
		{
			Vector3 at = new Vector3(100f, 30f, -50f);
			float tie = PieceDepth.Tie("wood_beam", at);
			Assert.NotEqual(tie, PieceDepth.Tie("wood_beam", at + new Vector3(0.01f, 0f, 0f)));
			Assert.NotEqual(tie, PieceDepth.Tie("wood_beam", at + new Vector3(0f, 0f, 0.01f)));
			Assert.NotEqual(tie, PieceDepth.Tie("piece_dvergr_pole", at));
			Assert.Equal(tie, PieceDepth.Tie("wood_beam", at + new Vector3(0.001f, 0f, 0f)));
		}

		/// <summary>
		/// Checks that each side of a pole's mesh moves out by the same distance - its thin sides as much as its ends -
		/// that a mirrored scale widens it the same way, and that a flat side isn't widened
		/// </summary>
		[Fact]
		public void EachSideMovesOutAlike()
		{
			Vector3 extents = new Vector3(0.1f, 1f, 0f);
			Vector3 growth = PieceDepth.Growth(extents, new Vector3(1f, 2f, 1f), Spacing);
			Assert.Equal(0.1f + Spacing, extents.x * growth.x, 5);
			Assert.Equal(2f + Spacing, extents.y * 2f * growth.y, 5);
			Assert.Equal(1f, growth.z);
			Assert.Equal(growth, PieceDepth.Growth(extents, new Vector3(-1f, -2f, 1f), Spacing));
		}

		/// <summary>
		/// Checks that a mesh whose middle lies a meter above its transform, like a pole's, keeps its middle where it was
		/// once widened, standing upright or turned on its side
		/// </summary>
		[Fact]
		public void MiddleStaysPut()
		{
			Vector3 position = new Vector3(0.5f, 0f, -0.25f);
			Vector3 scale = Vector3.one;
			Vector3 grown = new Vector3(1.04f, 1.004f, 1.04f);
			Vector3 center = new Vector3(0f, 1f, 0.02f);
			float half = Mathf.Sqrt(0.5f);
			Quaternion[] turns = { Quaternion.identity, new Quaternion(0f, 0f, half, half), new Quaternion(half, 0f, 0f, half) };
			foreach (Quaternion turn in turns)
			{
				Vector3 moved = PieceDepth.Recentered(position, turn, scale, grown, center);
				Vector3 before = position + turn * Vector3.Scale(scale, center);
				Vector3 after = moved + turn * Vector3.Scale(grown, center);
				Assert.Equal(before.x, after.x, 5);
				Assert.Equal(before.y, after.y, 5);
				Assert.Equal(before.z, after.z, 5);
			}
		}
	}
}
