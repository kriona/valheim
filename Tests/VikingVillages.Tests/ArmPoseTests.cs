using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests bending an arm to reach a point
	/// </summary>
	public class ArmPoseTests
	{
		[Fact]
		public void KeepsTheArmsLengthsAndReachesThePoint()
		{
			Vector3 shoulder = new Vector3(0f, 1f, 0f);
			Vector3 wrist = new Vector3(0.3f, 0.6f, 0.2f);
			Vector3 elbow = ArmPose.Elbow(shoulder, wrist, 0.3f, 0.28f, Vector3.back);
			Assert.Equal(0.3f, Vector3.Distance(shoulder, elbow), 3);
			Assert.Equal(0.28f, Vector3.Distance(elbow, wrist), 3);
		}

		[Fact]
		public void BendsTheElbowTowardItsSide()
		{
			Vector3 shoulder = Vector3.zero;
			Vector3 wrist = new Vector3(0f, -0.4f, 0f);
			Assert.True(ArmPose.Elbow(shoulder, wrist, 0.3f, 0.3f, Vector3.back).z < -0.1f);
			Assert.True(ArmPose.Elbow(shoulder, wrist, 0.3f, 0.3f, Vector3.right).x > 0.1f);
		}

		[Fact]
		public void StraightensTowardAPointOutOfReach()
		{
			Vector3 elbow = ArmPose.Elbow(Vector3.zero, new Vector3(0f, -2f, 0f), 0.3f, 0.3f, Vector3.back);
			// Short of locked straight by a hair, so the elbow still bends its own way
			Assert.Equal(-0.3f, elbow.y, 3);
			Assert.True(Mathf.Abs(elbow.z) < 0.01f);
		}
	}
}
