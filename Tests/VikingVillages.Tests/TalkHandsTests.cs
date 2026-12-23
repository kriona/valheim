using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which gestures a speaker and a listener pick, how long each lasts, how each eases in and out, the strokes
	/// of a beat, the fingers coming out as a viking counts, and which way a palm faces
	/// </summary>
	public class TalkHandsTests
	{
		/// <summary>
		/// Checks that a viking that isn't talking makes no gesture
		/// </summary>
		/// <param name="roll">The random number</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(0.5f)]
		[InlineData(1f)]
		public void NoGestureOutsideATalk(float roll)
		{
			Assert.Equal(TalkHands.Gesture.None, TalkHands.Pick(VikingPoses.TalkMode.None, roll));
		}

		/// <summary>
		/// Checks that a speaker picks only the speaker's gestures and a listener only the listener's
		/// </summary>
		[Fact]
		public void EachSidePicksItsOwnGestures()
		{
			for (int i = 0; i <= 100; i++)
			{
				float roll = i / 100f;
				TalkHands.Gesture speaking = TalkHands.Pick(VikingPoses.TalkMode.Speaking, roll);
				TalkHands.Gesture listening = TalkHands.Pick(VikingPoses.TalkMode.Listening, roll);
				Assert.DoesNotContain(speaking, new[] { TalkHands.Gesture.Chin, TalkHands.Gesture.PalmLift, TalkHands.Gesture.ArmsCrossed });
				Assert.Contains(listening, new[] { TalkHands.Gesture.Chin, TalkHands.Gesture.PalmLift, TalkHands.Gesture.ArmsCrossed, TalkHands.Gesture.None });
			}
		}

		/// <summary>
		/// Checks that a speaker uses every one of its gestures across the rolls, and that a listener mostly pauses
		/// </summary>
		[Fact]
		public void SpeakerGesturesMoreThanListener()
		{
			int speakerPauses = 0;
			int listenerPauses = 0;
			System.Collections.Generic.HashSet<TalkHands.Gesture> seen = new System.Collections.Generic.HashSet<TalkHands.Gesture>();
			for (int i = 0; i < 1000; i++)
			{
				float roll = (i + 0.5f) / 1000f;
				TalkHands.Gesture speaking = TalkHands.Pick(VikingPoses.TalkMode.Speaking, roll);
				seen.Add(speaking);
				speakerPauses += ((speaking == TalkHands.Gesture.None) ? 1 : 0);
				listenerPauses += ((TalkHands.Pick(VikingPoses.TalkMode.Listening, roll) == TalkHands.Gesture.None) ? 1 : 0);
			}
			Assert.Equal(7, seen.Count);
			Assert.True(speakerPauses < 200);
			Assert.True(listenerPauses > 500);
		}

		/// <summary>
		/// Checks that a listener's held gestures last longer than a speaker's quick ones, and a pause is shorter for a
		/// speaker
		/// </summary>
		[Fact]
		public void HeldGesturesLastLonger()
		{
			Assert.True(TalkHands.DurationOf(TalkHands.Gesture.ArmsCrossed, VikingPoses.TalkMode.Listening, 0f) > TalkHands.DurationOf(TalkHands.Gesture.Beat, VikingPoses.TalkMode.Speaking, 1f));
			Assert.True(TalkHands.DurationOf(TalkHands.Gesture.Chin, VikingPoses.TalkMode.Listening, 0f) > TalkHands.DurationOf(TalkHands.Gesture.Point, VikingPoses.TalkMode.Speaking, 1f));
			Assert.True(TalkHands.DurationOf(TalkHands.Gesture.None, VikingPoses.TalkMode.Speaking, 1f) < TalkHands.DurationOf(TalkHands.Gesture.None, VikingPoses.TalkMode.Listening, 0f));
		}

		/// <summary>
		/// Checks that only the open palms and crossed arms take both hands
		/// </summary>
		[Fact]
		public void TwoHandedGestures()
		{
			Assert.True(TalkHands.TwoHanded(TalkHands.Gesture.OpenPalms));
			Assert.True(TalkHands.TwoHanded(TalkHands.Gesture.ArmsCrossed));
			Assert.False(TalkHands.TwoHanded(TalkHands.Gesture.Point));
			Assert.False(TalkHands.TwoHanded(TalkHands.Gesture.Chin));
		}

		/// <summary>
		/// Checks that a gesture shows nothing at its ends, all of it in its middle, and fits its eases into a short one
		/// </summary>
		[Fact]
		public void EnvelopeEasesInAndOut()
		{
			Assert.Equal(0f, TalkHands.Envelope(0f, 2f, TalkHands.EaseIn, TalkHands.EaseOut), 4);
			Assert.Equal(0f, TalkHands.Envelope(2f, 2f, TalkHands.EaseIn, TalkHands.EaseOut), 4);
			Assert.Equal(1f, TalkHands.Envelope(1f, 2f, TalkHands.EaseIn, TalkHands.EaseOut), 4);
			float shortPeak = TalkHands.Envelope(0.25f, 0.5f, TalkHands.EaseIn, TalkHands.EaseOut);
			Assert.True(shortPeak > 0.9f);
		}

		/// <summary>
		/// Checks that strokes start and end at rest and reach their deepest between
		/// </summary>
		[Fact]
		public void StrokesRiseAndFall()
		{
			Assert.Equal(0f, TalkHands.Stroke(0f, 2f), 4);
			Assert.Equal(0f, TalkHands.Stroke(1f, 2f), 4);
			Assert.Equal(1f, TalkHands.Stroke(0.25f, 2f), 4);
			Assert.Equal(0f, TalkHands.Stroke(0.5f, 2f), 4);
		}

		/// <summary>
		/// Checks that the fingers come out one after another as the viking counts, and all three are out by the end
		/// </summary>
		[Fact]
		public void CountingBringsFingersOutInTurn()
		{
			Assert.Equal(0f, TalkHands.CountOut(0.1f, 0), 4);
			Assert.Equal(1f, TalkHands.CountOut(TalkHands.CountFirst + TalkHands.CountRamp, 0), 4);
			Assert.Equal(0f, TalkHands.CountOut(TalkHands.CountFirst + TalkHands.CountRamp, 1), 4);
			for (int n = 0; n < 3; n++)
			{
				Assert.Equal(1f, TalkHands.CountOut(1f, n), 4);
			}
		}

		/// <summary>
		/// Checks that a hand held palm down, fingers forward, faces down, for the left hand and the right, with each
		/// one's index finger toward the body's middle
		/// </summary>
		[Fact]
		public void PalmFacesDownForAHandHeldPalmDown()
		{
			Vector3 wrist = Vector3.zero;
			Vector3 middle = new Vector3(0f, 0f, 0.1f);
			// The right hand's index finger is on its left, the left hand's on its right
			Vector3 rightPalm = PoseBones.PalmFacing(wrist, middle, new Vector3(-0.03f, 0f, 0.1f), new Vector3(0.03f, 0f, 0.09f), 1);
			Vector3 leftPalm = PoseBones.PalmFacing(wrist, middle, new Vector3(0.03f, 0f, 0.1f), new Vector3(-0.03f, 0f, 0.09f), 0);
			Assert.True(Vector3.Dot(rightPalm, Vector3.down) > 0.99f);
			Assert.True(Vector3.Dot(leftPalm, Vector3.down) > 0.99f);
		}

		/// <summary>
		/// Checks that knuckles in a line with the wrist give no palm direction
		/// </summary>
		[Fact]
		public void NoPalmForKnucklesInALine()
		{
			Vector3 palm = PoseBones.PalmFacing(Vector3.zero, Vector3.forward, Vector3.forward * 2f, Vector3.forward * 3f, 1);
			Assert.Equal(Vector3.zero, palm);
		}
	}
}
