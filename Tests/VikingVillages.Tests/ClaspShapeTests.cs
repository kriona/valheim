using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a handshake eases in and out, how its hands shake, which hand it picks, and where the elbows and wrists
	/// go for two people of the same build or of different builds to clasp forearms
	/// </summary>
	public class ClaspShapeTests
	{
		/// <summary>
		/// A player's upper arm and forearm, how far in front of the other's elbow the wrist stops, and how high the
		/// shoulders are, in meters
		/// </summary>
		private const float Upper = 0.318f;
		private const float Lower = 0.26f;
		private const float Grip = 0.13f;
		private const float ShoulderHeight = 1.45f;

		/// <summary>
		/// Checks that nothing of the handshake shows before it starts or once it's over
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		[Theory]
		[InlineData(-1f)]
		[InlineData(0f)]
		[InlineData(ClaspShape.Duration)]
		[InlineData(ClaspShape.Duration + 1f)]
		public void WeightIsZeroOutsideTheHandshake(float time)
		{
			Assert.Equal(0f, ClaspShape.Weight(time), 4);
		}

		/// <summary>
		/// Checks that the arms are all the way in through the shaking
		/// </summary>
		[Fact]
		public void WeightHoldsThroughTheShaking()
		{
			Assert.Equal(1f, ClaspShape.Weight(ClaspShape.ShakeStart + ClaspShape.PumpTime), 4);
		}

		/// <summary>
		/// Checks that the hands only shake between the start of the shaking and the end of the last time up and down
		/// </summary>
		[Fact]
		public void PumpOnlyMovesWhileShaking()
		{
			float end = ClaspShape.ShakeStart + ClaspShape.Pumps * ClaspShape.PumpTime;
			Assert.Equal(0f, ClaspShape.Pump(ClaspShape.ShakeStart - 0.1f), 4);
			Assert.Equal(0f, ClaspShape.Pump(end + 0.1f), 4);
			Assert.True(ClaspShape.Pump(ClaspShape.ShakeStart + ClaspShape.PumpTime * 0.25f) > 0f);
			Assert.True(ClaspShape.Pump(ClaspShape.ShakeStart + ClaspShape.PumpTime * 0.75f) < 0f);
		}

		/// <summary>
		/// Checks that the hands never go farther up or down than all the way
		/// </summary>
		[Fact]
		public void PumpStaysWithinItsReach()
		{
			for (float time = 0f; time < ClaspShape.Duration; time += 0.01f)
			{
				Assert.InRange(ClaspShape.Pump(time), -1f, 1f);
			}
		}

		/// <summary>
		/// Checks how far apart two stand to shake hands - the same 0.75 meters two vikings always have, and farther for
		/// each of the Dvergr, whose cloaks stand out wider
		/// </summary>
		/// <param name="firstDvergr">Whether the first is one of the Dvergr</param>
		/// <param name="secondDvergr">Whether the second is</param>
		/// <param name="apart">How far apart they stand</param>
		[Theory]
		[InlineData(false, false, 0.75f)]
		[InlineData(true, false, 0.85f)]
		[InlineData(false, true, 0.85f)]
		[InlineData(true, true, 0.95f)]
		public void StandsApartByBodies(bool firstDvergr, bool secondDvergr, float apart)
		{
			Assert.Equal(apart, ClaspShape.Apart(firstDvergr, secondDvergr), 4);
			Assert.Equal(apart + ClaspShape.KneelRoom, ClaspShape.Apart(firstDvergr, secondDvergr, true), 4);
		}

		/// <summary>
		/// Checks that a kneeling viking is left to the kneel's bow as it starts kneeling, upright by the time the handshake
		/// starts, through the shaking and until the hands have let go, and left to the kneel again as it stands back up
		/// </summary>
		[Fact]
		public void KneelsUprightForTheShake()
		{
			Assert.Equal(0f, ClaspShape.Upright(-ClaspShape.KneelLead), 4);
			Assert.InRange(ClaspShape.Upright(-ClaspShape.KneelLead * 0.5f), 0.1f, 0.9f);
			Assert.Equal(1f, ClaspShape.Upright(0f), 4);
			Assert.Equal(1f, ClaspShape.Upright(ClaspShape.ShakeStart + ClaspShape.Pumps * ClaspShape.PumpTime), 4);
			Assert.Equal(1f, ClaspShape.Upright(ClaspShape.Duration), 4);
			Assert.Equal(0f, ClaspShape.Weight(ClaspShape.Duration), 4);
			Assert.InRange(ClaspShape.Upright(ClaspShape.Duration + ClaspShape.StandTime * 0.5f), 0.1f, 0.9f);
			Assert.Equal(0f, ClaspShape.Upright(ClaspShape.Duration + ClaspShape.StandTime), 4);
		}

		/// <summary>
		/// Checks that two of about the same height don't lean, and that the taller leans more the higher its shoulder
		/// is, up to MostLean
		/// </summary>
		[Fact]
		public void LeansByHowMuchTaller()
		{
			Assert.Equal(0f, ClaspShape.Lean(0f), 4);
			Assert.Equal(0f, ClaspShape.Lean(ClaspShape.LeanFrom), 4);
			Assert.Equal(ClaspShape.MostLean * 0.5f, ClaspShape.Lean((ClaspShape.LeanFrom + ClaspShape.LeanFull) * 0.5f), 3);
			Assert.Equal(ClaspShape.MostLean, ClaspShape.Lean(ClaspShape.LeanFull), 4);
			Assert.Equal(ClaspShape.MostLean, ClaspShape.Lean(1f), 4);
		}

		/// <summary>
		/// Checks that a viking leaning down to one of the Dvergr brings the Dvergr's upper arm well below level with its
		/// shoulder, where standing straight has it reach as high as it goes, past its head - the viking's right shoulder
		/// 1.45 meters up with a 0.318 meter upper arm and a 0.26 meter forearm, leaning about 0.58 meters below it, and
		/// the Dvergr's 1.1 meters up, the two 0.85 meters apart
		/// </summary>
		[Fact]
		public void VikingLeansSoTheDvergrArmStaysLow()
		{
			const float dvergrShoulder = 1.1f;
			const float dvergrUpper = 0.386f;
			Vector3 dvergr = new Vector3(0.2f, dvergrShoulder, 0f);
			float lean = ClaspShape.Lean(1.45f - dvergrShoulder) * Mathf.Deg2Rad;
			Vector3 leaning = new Vector3(-0.2f, 1.45f - 0.58f * (1f - Mathf.Cos(lean)), 0.85f - 0.58f * Mathf.Sin(lean));
			Vector3 straight = new Vector3(-0.2f, 1.45f, 0.85f);
			ClaspShape.Solve(dvergr, straight, dvergrUpper, 0.318f, 0.253f, 0.26f, Grip, out Vector3 elbowStraight, out Vector3 _, out Vector3 _, out Vector3 _);
			ClaspShape.Solve(dvergr, leaning, dvergrUpper, 0.318f, 0.253f, 0.26f, Grip, out Vector3 elbowLeaning, out Vector3 _, out Vector3 wristLeaning, out Vector3 _);
			Assert.True(elbowStraight.y > dvergrShoulder - 0.01f);
			// Its upper arm swings no more than 45 degrees forward, and its hand stays below its shoulder
			Assert.True(elbowLeaning.y < dvergrShoulder - dvergrUpper * Mathf.Cos(45f * Mathf.Deg2Rad));
			Assert.True(wristLeaning.y < dvergrShoulder);
		}

		/// <summary>
		/// Checks that one stepping in to shake hands walks at full pace while it's far, slows as it nears, never below
		/// the slowest step, and stops just short of where it stands
		/// </summary>
		[Fact]
		public void StepsInSlowingToAStop()
		{
			Assert.Equal(1f, ClaspShape.StepPace(2f, 0.75f), 4);
			Assert.Equal(0.6f, ClaspShape.StepPace(1.05f, 0.75f), 4);
			Assert.Equal(ClaspShape.SlowestStep, ClaspShape.StepPace(0.75f + ClaspShape.StepShort + 0.01f, 0.75f), 4);
			Assert.Equal(0f, ClaspShape.StepPace(0.75f + ClaspShape.StepShort, 0.75f), 4);
			Assert.Equal(0f, ClaspShape.StepPace(0.5f, 0.75f), 4);
		}

		/// <summary>
		/// Checks that two Dvergr standing as far apart as they do can still clasp, their elbows coming up no higher than
		/// their shoulders - a Dvergr's upper arm being 0.386 meters, its forearm 0.253 and its shoulders 0.2 out from its
		/// middle
		/// </summary>
		[Fact]
		public void DvergrReachAcrossTheirCloaks()
		{
			const float upper = 0.386f;
			const float lower = 0.253f;
			float apart = ClaspShape.Apart(true, true);
			Vector3 shoulderA = new Vector3(0.2f, 1.1f, 0f);
			Vector3 shoulderB = new Vector3(-0.2f, 1.1f, apart);
			ClaspShape.Solve(shoulderA, shoulderB, upper, upper, lower, lower, Grip, out Vector3 elbowA, out Vector3 elbowB, out Vector3 wristA, out Vector3 _);
			Assert.True(elbowA.y < 1.1f - 0.01f);
			Assert.Equal(lower + Grip, Vector3.Distance(elbowA, elbowB), 3);
			Assert.Equal(Grip, Vector3.Distance(elbowB, wristA), 3);
		}

		/// <summary>
		/// Checks that the handshake is with the hand both have free when only one is, and either otherwise
		/// </summary>
		/// <param name="rightFree">Whether both have their right hand free</param>
		/// <param name="leftFree">Whether both have their left hand free</param>
		/// <param name="roll">The random roll</param>
		/// <param name="right">Whether the right hand is picked</param>
		[Theory]
		[InlineData(true, false, 0.9f, true)]
		[InlineData(false, true, 0.1f, false)]
		[InlineData(true, true, 0.3f, true)]
		[InlineData(true, true, 0.7f, false)]
		[InlineData(false, false, 0.3f, true)]
		[InlineData(false, false, 0.7f, false)]
		public void PicksTheFreeHand(bool rightFree, bool leftFree, float roll, bool right)
		{
			Assert.Equal(right, ClaspShape.PicksRight(rightFree, leftFree, roll));
		}

		/// <summary>
		/// Checks that two of the same build standing 0.75 meters apart, facing each other, clasp with their elbows level,
		/// their upper arms keeping their length, and each wrist a forearm from its own elbow and Grip in front of the
		/// other's
		/// </summary>
		[Fact]
		public void SameBuildsGripInFrontOfEachOthersElbows()
		{
			Vector3 shoulderA = new Vector3(0.225f, ShoulderHeight, 0f);
			Vector3 shoulderB = new Vector3(-0.225f, ShoulderHeight, 0.75f);
			ClaspShape.Solve(shoulderA, shoulderB, Upper, Upper, Lower, Lower, Grip, out Vector3 elbowA, out Vector3 elbowB, out Vector3 wristA, out Vector3 wristB);
			Assert.Equal(elbowA.y, elbowB.y, 3);
			Assert.True(elbowA.y < ShoulderHeight);
			Assert.Equal(Upper, Vector3.Distance(shoulderA, elbowA), 3);
			Assert.Equal(Upper, Vector3.Distance(shoulderB, elbowB), 3);
			Assert.Equal(Lower + Grip, Vector3.Distance(elbowA, elbowB), 3);
			Assert.Equal(Lower, Vector3.Distance(elbowA, wristA), 3);
			Assert.Equal(Grip, Vector3.Distance(elbowB, wristA), 3);
			Assert.Equal(Lower, Vector3.Distance(elbowB, wristB), 3);
			Assert.Equal(Grip, Vector3.Distance(elbowA, wristB), 3);
		}

		/// <summary>
		/// Checks that with a shorter forearm, the longer one still grips in front of the shorter one's elbow, and the
		/// shorter one reaches its own forearm's length along the longer
		/// </summary>
		[Fact]
		public void ShorterForearmReachesAsFarAsItGoes()
		{
			const float shortLower = 0.2f;
			Vector3 shoulderA = new Vector3(0.225f, ShoulderHeight, 0f);
			Vector3 shoulderB = new Vector3(-0.2f, ShoulderHeight - 0.2f, 0.7f);
			ClaspShape.Solve(shoulderA, shoulderB, Upper, 0.3f, Lower, shortLower, Grip, out Vector3 elbowA, out Vector3 elbowB, out Vector3 wristA, out Vector3 wristB);
			Assert.Equal(Grip, Vector3.Distance(elbowB, wristA), 3);
			Assert.Equal(shortLower, Vector3.Distance(elbowB, wristB), 3);
			Assert.Equal(Lower + Grip - shortLower, Vector3.Distance(elbowA, wristB), 3);
		}

		/// <summary>
		/// Checks that the shorter one is found whichever of the two it is
		/// </summary>
		[Fact]
		public void ShorterForearmCanBeTheFirst()
		{
			const float shortLower = 0.2f;
			Vector3 shoulderA = new Vector3(0.2f, ShoulderHeight - 0.2f, 0f);
			Vector3 shoulderB = new Vector3(-0.225f, ShoulderHeight, 0.7f);
			ClaspShape.Solve(shoulderA, shoulderB, 0.3f, Upper, shortLower, Lower, Grip, out Vector3 elbowA, out Vector3 elbowB, out Vector3 wristA, out Vector3 wristB);
			Assert.Equal(Grip, Vector3.Distance(elbowA, wristB), 3);
			Assert.Equal(shortLower, Vector3.Distance(elbowA, wristA), 3);
		}

		/// <summary>
		/// Checks that two standing too far apart to clasp reach their upper arms out level with their shoulders
		/// </summary>
		[Fact]
		public void TooFarApartReachesAsHighAsTheArmsGo()
		{
			Vector3 shoulderA = new Vector3(0.225f, ShoulderHeight, 0f);
			Vector3 shoulderB = new Vector3(-0.225f, ShoulderHeight, 5f);
			ClaspShape.Solve(shoulderA, shoulderB, Upper, Upper, Lower, Lower, Grip, out Vector3 elbowA, out Vector3 elbowB, out Vector3 _, out Vector3 _);
			Assert.Equal(ShoulderHeight, elbowA.y, 3);
			Assert.Equal(ShoulderHeight, elbowB.y, 3);
		}

		/// <summary>
		/// Checks that two standing too close to clasp let their upper arms hang as low as they go
		/// </summary>
		[Fact]
		public void TooCloseHangsAsLowAsTheArmsGo()
		{
			Vector3 shoulderA = new Vector3(0.1f, ShoulderHeight, 0f);
			Vector3 shoulderB = new Vector3(-0.1f, ShoulderHeight, 0.1f);
			ClaspShape.Solve(shoulderA, shoulderB, Upper, Upper, Lower, Lower, Grip, out Vector3 elbowA, out Vector3 _, out Vector3 _, out Vector3 _);
			Assert.Equal(ShoulderHeight - Upper * Mathf.Cos(ClaspShape.LowestRaise * Mathf.Deg2Rad), elbowA.y, 3);
		}

		/// <summary>
		/// Checks that one much taller than the other clasps across a gap along the ground, rather than holding the
		/// other's forearm from above
		/// </summary>
		[Fact]
		public void VeryDifferentHeightsKeepTheElbowsApart()
		{
			Vector3 shoulderA = new Vector3(0.225f, ShoulderHeight, 0f);
			Vector3 shoulderB = new Vector3(-0.15f, 0.8f, 0.7f);
			ClaspShape.Solve(shoulderA, shoulderB, Upper, 0.25f, Lower, 0.2f, Grip, out Vector3 elbowA, out Vector3 elbowB, out Vector3 _, out Vector3 _);
			Vector3 level = elbowB - elbowA;
			level.y = 0f;
			Assert.True(level.magnitude >= (Lower + Grip) * ClaspShape.LeastLevelGap - 0.001f);
		}
	}
}
