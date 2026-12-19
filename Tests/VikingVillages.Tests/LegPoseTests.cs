using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests bending a leg hanging from a seat so its foot rests on the floor
	/// </summary>
	public class LegPoseTests
	{
		/// <summary>
		/// Where the thigh starts, the knee hangs and the ankle hangs on a leg sitting with its thigh level and its shin
		/// straight down
		/// </summary>
		private static readonly Vector3 Hip = new Vector3(0f, 0.5f, 0f);
		private static readonly Vector3 Knee = new Vector3(0f, 0.5f, 0.4f);
		private static readonly Vector3 Ankle = new Vector3(0f, 0.1f, 0.4f);

		/// <summary>
		/// Which way the knee bends - up and forward
		/// </summary>
		private static readonly Vector3 Pole = new Vector3(0f, 1f, 1f);

		[Fact]
		public void LeavesAFootClearOfTheFloorAsItHangs()
		{
			Assert.False(LegPose.FootOnFloor(Hip, Knee, Ankle, 0.05f, Pole, out Vector3 knee, out Vector3 ankle));
			Assert.Equal(Knee, knee);
			Assert.Equal(Ankle, ankle);
		}

		[Fact]
		public void RaisesASinkingAnkleStraightUpToTheFloor()
		{
			Assert.True(LegPose.FootOnFloor(Hip, Knee, Ankle, 0.25f, Pole, out Vector3 knee, out Vector3 ankle));
			Assert.Equal(0.25f, ankle.y, 4);
			Assert.Equal(Ankle.x, ankle.x, 4);
			Assert.Equal(Ankle.z, ankle.z, 4);
		}

		[Fact]
		public void RaisesTheKneeKeepingTheLegsLengths()
		{
			LegPose.FootOnFloor(Hip, Knee, Ankle, 0.25f, Pole, out Vector3 knee, out Vector3 ankle);
			Assert.True(knee.y > Knee.y + 0.05f);
			Assert.Equal(0.4f, Vector3.Distance(Hip, knee), 3);
			Assert.Equal(0.4f, Vector3.Distance(knee, ankle), 3);
		}

		[Fact]
		public void ReachesAHangingAnkleDownToTheFloor()
		{
			LegPose.FootToFloor(Hip, Knee, Ankle, -0.05f, Pole, out Vector3 knee, out Vector3 ankle);
			Assert.Equal(-0.05f, ankle.y, 3);
			Assert.Equal(Ankle.z, ankle.z, 3);
			Assert.Equal(0.4f, Vector3.Distance(Hip, knee), 3);
			Assert.Equal(0.4f, Vector3.Distance(knee, ankle), 3);
		}

		[Fact]
		public void StretchesALegTooShortForTheFloorTowardIt()
		{
			LegPose.FootToFloor(Hip, Knee, Ankle, -1f, Pole, out Vector3 knee, out Vector3 ankle);
			Assert.Equal(0.8f, Vector3.Distance(Hip, ankle), 2);
			Assert.Equal(0.4f, Vector3.Distance(knee, ankle), 3);
			Assert.True(ankle.y < Ankle.y);
		}

		[Fact]
		public void LaysTheFootDownToItsToesHeightTurnedTheWayItPoints()
		{
			Vector3 ankle = new Vector3(0f, 0.1f, 0f);
			Vector3 toes = new Vector3(0.1f, -0.05f, 0f);
			Vector3 foot = LegPose.FlatFoot(ankle, toes, 0.03f, Vector3.forward);
			Vector3 placed = ankle + foot;
			Assert.Equal(0.03f, placed.y, 4);
			Assert.Equal(Vector3.Distance(ankle, toes), foot.magnitude, 4);
			Assert.True(placed.x > 0.1f);
			Assert.Equal(0f, placed.z, 4);
		}

		[Fact]
		public void PointsAFootStraightDownWhenItsToesCantReachTheirHeight()
		{
			Vector3 foot = LegPose.FlatFoot(new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, 0.15f), 0f, Vector3.forward);
			Assert.Equal(-0.15f, foot.y, 4);
			Assert.Equal(0f, foot.z, 4);
		}
	}
}
