using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a spot on one side of a piece stands mirrored to its other side, for working on a pen's wall from
	/// outside it
	/// </summary>
	public class HammerSidesTests
	{
		/// <summary>
		/// Checks that a point out along the normal comes back as far out on the other side, keeping its height
		/// </summary>
		[Fact]
		public void MirrorsAcrossThePlane()
		{
			Vector3 mirrored = HammerSides.Mirror(new Vector3(10f, 2f, 23f), new Vector3(10f, 0f, 20f), Vector3.forward);
			Assert.Equal(10f, mirrored.x, 3);
			Assert.Equal(2f, mirrored.y, 3);
			Assert.Equal(17f, mirrored.z, 3);
		}

		/// <summary>
		/// Checks that a point to the side of the piece keeps how far along the plane it is, only crossing to the other
		/// side
		/// </summary>
		[Fact]
		public void KeepsTheDistanceAlongThePlane()
		{
			Vector3 mirrored = HammerSides.Mirror(new Vector3(4f, 0f, 1f), Vector3.zero, Vector3.right);
			Assert.Equal(-4f, mirrored.x, 3);
			Assert.Equal(1f, mirrored.z, 3);
		}

		/// <summary>
		/// Checks that a point on the plane stays where it is
		/// </summary>
		[Fact]
		public void LeavesAPointOnThePlane()
		{
			Vector3 mirrored = HammerSides.Mirror(new Vector3(5f, 1f, 0f), Vector3.zero, Vector3.forward);
			Assert.Equal(5f, mirrored.x, 3);
			Assert.Equal(1f, mirrored.y, 3);
			Assert.Equal(0f, mirrored.z, 3);
		}

		/// <summary>
		/// Checks that a tilted normal is taken level, so the mirrored point keeps its height
		/// </summary>
		[Fact]
		public void TakesATiltedNormalLevel()
		{
			Vector3 mirrored = HammerSides.Mirror(new Vector3(0f, 3f, 2f), Vector3.zero, new Vector3(0f, 5f, 2f));
			Assert.Equal(0f, mirrored.x, 3);
			Assert.Equal(3f, mirrored.y, 3);
			Assert.Equal(-2f, mirrored.z, 3);
		}

		/// <summary>
		/// Checks that a turned normal mirrors across the turned plane
		/// </summary>
		[Fact]
		public void MirrorsAcrossATurnedPlane()
		{
			Vector3 mirrored = HammerSides.Mirror(new Vector3(2f, 0f, 2f), Vector3.zero, new Vector3(1f, 0f, 1f));
			Assert.Equal(-2f, mirrored.x, 3);
			Assert.Equal(-2f, mirrored.z, 3);
		}

		/// <summary>
		/// Checks that an upright normal, with no level part, leaves the point where it is
		/// </summary>
		[Fact]
		public void LeavesThePointForAnUprightNormal()
		{
			Vector3 point = new Vector3(1f, 2f, 3f);
			Vector3 mirrored = HammerSides.Mirror(point, Vector3.zero, Vector3.up);
			Assert.Equal(point.x, mirrored.x, 3);
			Assert.Equal(point.y, mirrored.y, 3);
			Assert.Equal(point.z, mirrored.z, 3);
		}
	}
}
