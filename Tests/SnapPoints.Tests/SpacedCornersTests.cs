using UnityEngine;
using Xunit;

namespace SnapPoints.Tests
{
	/// <summary>
	/// Tests the spaced corners that leave a gap between pieces laid side by side
	/// </summary>
	public class SpacedCornersTests
	{
		/// <summary>
		/// The Dvergr wood beam's collider box - 6m long along x and 0.8m wide and high
		/// </summary>
		private static readonly Vector3 BeamLow = new Vector3(-3f, -0.4f, -0.4f);
		private static readonly Vector3 BeamHigh = new Vector3(3f, 0.4f, 0.4f);

		/// <summary>
		/// Checks that the beam's spaced corners sit at its ends and half the gap out from its sides, at its bottom
		/// </summary>
		[Fact]
		public void BeamCornersSitHalfTheGapOutFromItsSides()
		{
			Vector3[] corners = Snapping.GetSpacedCorners(BeamLow, BeamHigh, new Vector3(0f, 0f, 0.2f));
			Assert.Equal(4, corners.Length);
			foreach (Vector3 corner in corners)
			{
				Assert.Equal(3f, Mathf.Abs(corner.x), 3);
				Assert.Equal(0.5f, Mathf.Abs(corner.z), 3);
				Assert.Equal(-0.4f, corner.y, 3);
			}
		}

		/// <summary>
		/// Checks that two beams snapped by their spaced corners lie 1m apart center to center, as in the Dvergr harbors,
		/// and still meet end to end
		/// </summary>
		[Fact]
		public void SnappedBeamsLieOneMeterApartAndMeetEndToEnd()
		{
			Vector3[] corners = Snapping.GetSpacedCorners(BeamLow, BeamHigh, new Vector3(0f, 0f, 0.2f));
			// A second beam whose corner 1 (low z) snaps to the first's corner 4 (high z) sits that far along z
			Assert.Equal(1f, corners[3].z - corners[0].z, 3);
			// One whose corner 1 (low x) snaps to the first's corner 2 (high x) sits a beam's length along x
			Assert.Equal(6f, corners[1].x - corners[0].x, 3);
		}
	}
}
