using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a yawn eases its body, jaw and hand in and out, how long it holds off another, where its elbow goes
	/// to bring the hand to the mouth, and how likely a viking is to catch a player's
	/// </summary>
	public class YawnPoseTests
	{
		/// <summary>
		/// A moment in ZNet time ticks yawns are read at
		/// </summary>
		private const long Now = 1000000000L;

		/// <summary>
		/// Checks that the body, jaw and hand show nothing before the yawn starts and once it's over
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		[Theory]
		[InlineData(-1f)]
		[InlineData(0f)]
		[InlineData(YawnPose.Duration)]
		[InlineData(YawnPose.Duration + 1f)]
		public void CurvesAreZeroOutsideTheYawn(float time)
		{
			Assert.Equal(0f, YawnPose.BodyCurve(time), 4);
			Assert.Equal(0f, YawnPose.JawCurve(time), 4);
			Assert.Equal(0f, YawnPose.HandCurve(time), 4);
		}

		/// <summary>
		/// Checks that the body, jaw and hand are all the way in together in the middle of the yawn
		/// </summary>
		[Fact]
		public void CurvesHoldTogetherInTheMiddle()
		{
			float middle = YawnPose.HandStart + YawnPose.HandIn + 0.1f;
			Assert.Equal(1f, YawnPose.BodyCurve(middle), 4);
			Assert.Equal(1f, YawnPose.JawCurve(middle), 4);
			Assert.Equal(1f, YawnPose.HandCurve(middle), 4);
		}

		/// <summary>
		/// Checks that the jaw opens after the body starts to lean back and is shut before the hand has dropped
		/// </summary>
		[Fact]
		public void JawOpensLateAndShutsEarly()
		{
			Assert.Equal(0f, YawnPose.JawCurve(YawnPose.JawStart - 0.05f), 4);
			Assert.True(YawnPose.BodyCurve(YawnPose.JawStart - 0.05f) > 0f);
			Assert.Equal(0f, YawnPose.JawCurve(YawnPose.JawEnd), 4);
			Assert.True(YawnPose.HandCurve(YawnPose.JawEnd) > 0f);
		}

		/// <summary>
		/// Checks that the curves stay between none and all of it from before the yawn to after it
		/// </summary>
		[Fact]
		public void CurvesStayWithinZeroAndOne()
		{
			for (float time = -0.5f; time <= YawnPose.Duration + 0.5f; time += 0.05f)
			{
				foreach (float weight in new[] { YawnPose.BodyCurve(time), YawnPose.JawCurve(time), YawnPose.HandCurve(time) })
				{
					Assert.InRange(weight, 0f, 1f);
				}
			}
		}

		/// <summary>
		/// Checks that a yawn holds off another while it lasts, and that no yawn holds off nothing
		/// </summary>
		[Fact]
		public void GoingLastsTheYawn()
		{
			Assert.True(YawnPose.Going(Now, Now));
			Assert.True(YawnPose.Going(Now - NetTime.Ticks(YawnPose.Duration - 0.1f), Now));
			Assert.False(YawnPose.Going(Now - NetTime.Ticks(YawnPose.Duration), Now));
			Assert.False(YawnPose.Going(0L, Now));
		}

		/// <summary>
		/// Checks that a stretch holds off another while it lasts, and that no stretch holds off nothing
		/// </summary>
		[Fact]
		public void StretchGoingLastsTheStretch()
		{
			Assert.True(StretchPose.Going(Now, Now));
			Assert.True(StretchPose.Going(Now - NetTime.Ticks(StretchPose.Duration - 0.1f), Now));
			Assert.False(StretchPose.Going(Now - NetTime.Ticks(StretchPose.Duration), Now));
			Assert.False(StretchPose.Going(0L, Now));
		}

		/// <summary>
		/// Checks that the elbow keeps both arm bones their lengths for a point in reach, and bends toward the pole
		/// </summary>
		[Fact]
		public void ElbowKeepsTheArmsLengths()
		{
			Vector3 shoulder = new Vector3(0.2f, 1.4f, 0f);
			Vector3 target = new Vector3(0.05f, 1.55f, 0.2f);
			Vector3 pole = new Vector3(0.6f, -1f, 0.3f);
			Vector3 elbow = YawnPose.ElbowPoint(shoulder, target, 0.28f, 0.26f, pole);
			Assert.Equal(0.28f, Vector3.Distance(shoulder, elbow), 3);
			Assert.Equal(0.26f, Vector3.Distance(elbow, target), 3);
			Vector3 middle = (shoulder + target) / 2f;
			Assert.True(Vector3.Dot(elbow - middle, pole) > 0f);
		}

		/// <summary>
		/// Checks that a point out of reach has the arm reach straight for it
		/// </summary>
		[Fact]
		public void ElbowReachesStraightPastReach()
		{
			Vector3 shoulder = Vector3.zero;
			Vector3 target = new Vector3(0f, 0f, 2f);
			Vector3 elbow = YawnPose.ElbowPoint(shoulder, target, 0.3f, 0.3f, Vector3.down);
			Assert.InRange(elbow.x, -0.001f, 0.001f);
			Assert.InRange(elbow.y, -0.02f, 0.02f);
			Assert.InRange(elbow.z, 0.29f, 0.31f);
		}

		/// <summary>
		/// Checks that the elbow still finds a place when the pole lies along the arm
		/// </summary>
		[Fact]
		public void ElbowCopesWithAPoleAlongTheArm()
		{
			Vector3 shoulder = Vector3.zero;
			Vector3 target = new Vector3(0f, 0f, 0.4f);
			Vector3 elbow = YawnPose.ElbowPoint(shoulder, target, 0.3f, 0.3f, Vector3.forward);
			Assert.Equal(0.3f, Vector3.Distance(shoulder, elbow), 3);
			Assert.Equal(0.3f, Vector3.Distance(elbow, target), 3);
		}

		/// <summary>
		/// Checks that the viking faced is likeliest to catch a yawn, and those around less the farther they are
		/// </summary>
		[Fact]
		public void YawnCatchesLessFartherOff()
		{
			Assert.Equal(EmoteRules.YawnFacedChance, EmoteRules.YawnChance(true, 15f), 3);
			Assert.Equal(EmoteRules.YawnNearChance, EmoteRules.YawnChance(false, 1f), 3);
			Assert.Equal(EmoteRules.YawnFarChance, EmoteRules.YawnChance(false, 30f), 3);
			Assert.True(EmoteRules.YawnChance(false, 8f) > EmoteRules.YawnChance(false, 15f));
			Assert.True(EmoteRules.YawnChance(true, 2f) > EmoteRules.YawnChance(false, 2f));
		}
	}
}
