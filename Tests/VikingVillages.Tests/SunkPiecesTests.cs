using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking counts as sunk into a building piece, when it's lifted onto the piece's top, and which spot
	/// on the navmesh counts as on that top
	/// </summary>
	public class SunkPiecesTests
	{
		/// <summary>
		/// Checks that a viking counts as sunk only once a piece's top stands more than 0.3m over its feet, so standing
		/// on a floor or stepping onto its edge doesn't count
		/// </summary>
		/// <param name="feet">The height of its feet</param>
		/// <param name="top">The height of the piece's top</param>
		/// <param name="expected">Whether it's sunk</param>
		[Theory]
		[InlineData(47.4f, 48.4f, true)]
		[InlineData(48.4f, 48.4f, false)]
		[InlineData(48.2f, 48.4f, false)]
		[InlineData(48.0f, 48.4f, true)]
		[InlineData(48.5f, 48.4f, false)]
		public void SunkOnlyWellUnderTheTop(float feet, float top, bool expected)
		{
			Assert.Equal(expected, SunkPieces.Sunk(feet, top));
		}

		/// <summary>
		/// Checks that a viking sunk into a floor 1m thick is lifted onto it, while one beside a wall's foot, its top far
		/// above, isn't
		/// </summary>
		/// <param name="feet">The height of its feet</param>
		/// <param name="top">The height of the piece's top</param>
		/// <param name="expected">Whether it's lifted</param>
		[Theory]
		[InlineData(47.4f, 48.4f, true)]
		[InlineData(47.4f, 48.8f, true)]
		[InlineData(47.4f, 49.0f, false)]
		[InlineData(47.4f, 50.4f, false)]
		[InlineData(48.3f, 48.4f, false)]
		public void LiftedOnlyOutOfAFloor(float feet, float top, bool expected)
		{
			Assert.Equal(expected, SunkPieces.Liftable(feet, top));
		}

		/// <summary>
		/// Checks that a spot on the navmesh counts as on a piece's top within half a meter of it, not the ground a
		/// meter below
		/// </summary>
		/// <param name="spot">The height of the spot</param>
		/// <param name="top">The height of the piece's top</param>
		/// <param name="expected">Whether it's on the top</param>
		[Theory]
		[InlineData(48.5f, 48.4f, true)]
		[InlineData(48.8f, 48.4f, true)]
		[InlineData(47.4f, 48.4f, false)]
		[InlineData(49.2f, 48.4f, false)]
		public void SpotOnTheTopWithinHalfAMeter(float spot, float top, bool expected)
		{
			Assert.Equal(expected, SunkPieces.OnTop(spot, top));
		}
	}
}
