using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking's hands as it talks, bent onto the bones over whatever its animator plays, seated or standing - the
	/// speaker beats time, opens its palms, points, counts on its fingers, sweeps a hand out or touches its chest, and
	/// the listener now and then rests its chin on a hand, lifts a palm or crosses its arms. Each client picks the
	/// gestures itself, as it does the head's nods, since only the talk mode is in the ZDO (see VikingPoses.TalkMode)
	/// </summary>
	internal class TalkHands
	{
		/// <summary>
		/// A gesture of the hands, or None for a pause between them
		/// </summary>
		internal enum Gesture
		{
			None,
			Beat,
			OpenPalms,
			Point,
			Count,
			Sweep,
			ChestTouch,
			Chin,
			PalmLift,
			ArmsCrossed
		}

		/// <summary>
		/// The speaker's gestures and how likely each is to come next, against the others' weights
		/// </summary>
		private static readonly Gesture[] SpeakerGestures = new Gesture[] { Gesture.Beat, Gesture.OpenPalms, Gesture.Point, Gesture.Count, Gesture.Sweep, Gesture.ChestTouch, Gesture.None };
		private static readonly float[] SpeakerWeights = new float[] { 3f, 2f, 1.5f, 1f, 1.5f, 1f, 1.5f };

		/// <summary>
		/// The listener's gestures and how likely each is to come next - mostly a pause
		/// </summary>
		private static readonly Gesture[] ListenerGestures = new Gesture[] { Gesture.Chin, Gesture.PalmLift, Gesture.ArmsCrossed, Gesture.None };
		private static readonly float[] ListenerWeights = new float[] { 1.5f, 1.5f, 1f, 6f };

		/// <summary>
		/// Seconds the hands take to fade in as a talk starts, and out as it ends or something else takes the arms
		/// </summary>
		private const float FadeTime = 0.35f;

		/// <summary>
		/// Seconds a gesture takes to ease in and out - longer for the ones held a while
		/// </summary>
		internal const float EaseIn = 0.35f;
		internal const float EaseOut = 0.4f;
		internal const float SlowEaseIn = 0.6f;
		internal const float SlowEaseOut = 0.6f;

		/// <summary>
		/// How many strokes a beat makes in a second, and how far each drops the hand, in meters
		/// </summary>
		private const float BeatsPerSecond = 2.2f;
		private const float BeatDrop = 0.035f;

		/// <summary>
		/// How far a point jabs forward, in meters, and how many jabs it makes
		/// </summary>
		private const float PointJab = 0.04f;
		private const int PointJabs = 2;

		/// <summary>
		/// When each finger after the first comes out as the viking counts, as a share of the gesture, and how long each
		/// takes to come out
		/// </summary>
		internal const float CountFirst = 0.2f;
		internal const float CountStep = 0.25f;
		internal const float CountRamp = 0.1f;

		/// <summary>
		/// Degrees a finger curls in a fist, as when pointing or counting, and in a loose fist under the chin
		/// </summary>
		private const float FistCurl = 75f;
		private const float LooseCurl = 50f;

		/// <summary>
		/// The gesture playing, the hand it uses (0 left, 1 right, or Both), when it started by the game's time, how long
		/// it lasts, and how much of the hands is shown, from 0 to 1, as they fade in and out
		/// </summary>
		private Gesture gesture = Gesture.None;
		private int hand;
		private const int Both = -1;
		private float start;
		private float duration;
		private float weight;

		/// <summary>
		/// The talk mode the gesture playing was picked for
		/// </summary>
		private VikingPoses.TalkMode pickedFor = VikingPoses.TalkMode.None;

		/// <summary>
		/// Picks a gesture from a table by its weights
		/// </summary>
		/// <param name="mode">Speaking or Listening</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The gesture, or None for a pause</returns>
		internal static Gesture Pick(VikingPoses.TalkMode mode, float roll)
		{
			if (mode == VikingPoses.TalkMode.None)
			{
				return(Gesture.None);
			}
			Gesture[] gestures = ((mode == VikingPoses.TalkMode.Speaking) ? SpeakerGestures : ListenerGestures);
			float[] weights = ((mode == VikingPoses.TalkMode.Speaking) ? SpeakerWeights : ListenerWeights);
			float total = 0f;
			foreach (float each in weights)
			{
				total += each;
			}
			float at = Mathf.Clamp01(roll) * total;
			for (int i = 0; i < gestures.Length; i++)
			{
				at -= weights[i];
				if (at < 0f)
				{
					return(gestures[i]);
				}
			}
			return(gestures[gestures.Length - 1]);
		}

		/// <summary>
		/// Works out how long a gesture lasts, or a pause between them
		/// </summary>
		/// <param name="gesture">The gesture</param>
		/// <param name="mode">Speaking or Listening, for a pause</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>Seconds</returns>
		internal static float DurationOf(Gesture gesture, VikingPoses.TalkMode mode, float roll)
		{
			float min;
			float max;
			switch (gesture)
			{
				case Gesture.Beat:
					min = 1.2f;
					max = 2f;
					break;
				case Gesture.OpenPalms:
				case Gesture.ChestTouch:
					min = 1f;
					max = 1.6f;
					break;
				case Gesture.Point:
				case Gesture.PalmLift:
					min = 0.9f;
					max = 1.3f;
					break;
				case Gesture.Count:
					min = 1.8f;
					max = 2.4f;
					break;
				case Gesture.Sweep:
					min = 1.1f;
					max = 1.5f;
					break;
				case Gesture.Chin:
					min = 3f;
					max = 6f;
					break;
				case Gesture.ArmsCrossed:
					min = 4f;
					max = 8f;
					break;
				default:
					min = ((mode == VikingPoses.TalkMode.Speaking) ? 0.4f : 2f);
					max = ((mode == VikingPoses.TalkMode.Speaking) ? 1.2f : 4f);
					break;
			}
			return(Mathf.Lerp(min, max, Mathf.Clamp01(roll)));
		}

		/// <summary>
		/// Checks whether a gesture uses both hands
		/// </summary>
		/// <param name="gesture">The gesture</param>
		/// <returns>True when it does</returns>
		internal static bool TwoHanded(Gesture gesture)
		{
			return(gesture == Gesture.OpenPalms || gesture == Gesture.ArmsCrossed);
		}

		/// <summary>
		/// Checks whether a gesture is one held a while, which eases in and out more slowly
		/// </summary>
		/// <param name="gesture">The gesture</param>
		/// <returns>True when it is</returns>
		private static bool Slow(Gesture gesture)
		{
			return(gesture == Gesture.Chin || gesture == Gesture.ArmsCrossed);
		}

		/// <summary>
		/// Works out how much of a gesture is shown at a moment in it, easing in and out, with the eases shortened to
		/// fit a short one
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <param name="duration">How long it lasts</param>
		/// <param name="easeIn">Seconds it takes to ease in</param>
		/// <param name="easeOut">Seconds it takes to ease out</param>
		/// <returns>From 0 to 1</returns>
		internal static float Envelope(float time, float duration, float easeIn, float easeOut)
		{
			if (time <= 0f || time >= duration)
			{
				return(0f);
			}
			float fit = Mathf.Min(1f, duration / (easeIn + easeOut));
			return(YawnPose.Ease(time, 0f, easeIn * fit, duration - easeOut * fit, duration));
		}

		/// <summary>
		/// Works out how far a stroke has the hand from rest - rising and falling smoothly a number of times over a span
		/// </summary>
		/// <param name="progress">How far through the span, from 0 to 1</param>
		/// <param name="strokes">How many strokes it makes</param>
		/// <returns>From 0 at rest to 1 at the deepest</returns>
		internal static float Stroke(float progress, float strokes)
		{
			float wave = Mathf.Sin(Mathf.PI * strokes * Mathf.Clamp01(progress));
			return(wave * wave);
		}

		/// <summary>
		/// Works out how far out a finger is as the viking counts - the first at CountFirst of the way through, each
		/// next CountStep later
		/// </summary>
		/// <param name="progress">How far through the count, from 0 to 1</param>
		/// <param name="nth">Which finger counted, from 0 for the first</param>
		/// <returns>From 0 curled to 1 out</returns>
		internal static float CountOut(float progress, int nth)
		{
			float at = CountFirst + CountStep * nth;
			return(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - at) / CountRamp)));
		}

		/// <summary>
		/// Moves the hands on to this frame - fading them in while the viking talks and they're free, out otherwise, and
		/// picking the next gesture as each ends, with one-handed ones on a hand that holds nothing
		/// </summary>
		/// <param name="mode">How the viking talks now</param>
		/// <param name="allowed">Whether its arms are free for the hands - not walking, fighting, or in another pose that
		/// moves them</param>
		/// <param name="leftFree">Whether its left hand holds nothing</param>
		/// <param name="rightFree">Whether its right hand holds nothing</param>
		/// <param name="dt">Seconds since the last frame</param>
		/// <returns>True when there's some of a gesture to bend onto the bones this frame</returns>
		public bool Advance(VikingPoses.TalkMode mode, bool allowed, bool leftFree, bool rightFree, float dt)
		{
			bool on = (allowed && mode != VikingPoses.TalkMode.None && (leftFree || rightFree));
			weight = Mathf.MoveTowards(weight, (on ? 1f : 0f), dt / FadeTime);
			if (weight <= 0f)
			{
				gesture = Gesture.None;
				pickedFor = VikingPoses.TalkMode.None;
				duration = 0f;
				return(false);
			}
			float now = Time.time;
			float time = now - start;
			if (on && mode != pickedFor && gesture != Gesture.None)
			{
				// A gesture picked for the other side of the talk eases out early
				duration = Mathf.Min(duration, time + (Slow(gesture) ? SlowEaseOut : EaseOut));
				pickedFor = mode;
			}
			if (time >= duration && on)
			{
				PickNext(mode, leftFree, rightFree, now);
			}
			return(gesture != Gesture.None);
		}

		/// <summary>
		/// Picks the next gesture, or a pause, with the hand it uses
		/// </summary>
		/// <param name="mode">Speaking or Listening</param>
		/// <param name="leftFree">Whether the left hand holds nothing</param>
		/// <param name="rightFree">Whether the right hand holds nothing</param>
		/// <param name="now">The game's time</param>
		private void PickNext(VikingPoses.TalkMode mode, bool leftFree, bool rightFree, float now)
		{
			Gesture next = Pick(mode, Random.value);
			if (next == gesture && next != Gesture.None && mode == VikingPoses.TalkMode.Listening)
			{
				// A listener doesn't cross its arms or rest its chin twice running
				next = Gesture.None;
			}
			if (TwoHanded(next))
			{
				hand = Both;
				if (!leftFree || !rightFree)
				{
					next = Gesture.None;
				}
			}
			else
			{
				hand = ((leftFree && rightFree) ? ((Random.value < 0.5f) ? 0 : 1) : (rightFree ? 1 : 0));
			}
			gesture = next;
			pickedFor = mode;
			start = now;
			duration = DurationOf(next, mode, Random.value);
		}

		/// <summary>
		/// Bends this frame's share of the gesture onto the hand or hands it uses
		/// </summary>
		/// <param name="bones">The viking's bones, saved for this frame</param>
		public void Bend(PoseBones bones)
		{
			if (gesture == Gesture.None || bones.Spine.Length == 0)
			{
				return;
			}
			float time = Time.time - start;
			float shown = weight * (Slow(gesture) ? Envelope(time, duration, SlowEaseIn, SlowEaseOut) : Envelope(time, duration, EaseIn, EaseOut));
			if (shown <= 0f)
			{
				return;
			}
			float progress = Mathf.Clamp01(time / duration);
			for (int i = 0; i < 2; i++)
			{
				if (hand == Both || hand == i)
				{
					BendHand(bones, i, progress, time, shown);
				}
			}
		}

		/// <summary>
		/// Brings one hand to where the gesture has it now, turns it and bends its fingers
		/// </summary>
		/// <param name="bones">The viking's bones</param>
		/// <param name="i">0 for the left hand, 1 for the right</param>
		/// <param name="progress">How far through the gesture, from 0 to 1</param>
		/// <param name="time">Seconds since it started</param>
		/// <param name="shown">How much of it is shown, from 0 to 1</param>
		private void BendHand(PoseBones bones, int i, float progress, float time, float shown)
		{
			Transform root = bones.Root;
			Vector3 up = root.up;
			Vector3 right = bones.Right;
			Vector3 forward = bones.Forward;
			float scale = root.lossyScale.y;
			float side = ((i == 0) ? -1f : 1f);
			Vector3 chest = bones.Spine[bones.Spine.Length - 1].position;
			Vector3 pole = right * (side * 0.7f) - up * 0.7f - forward * 0.15f;
			Vector3 wrist;
			Vector3 fingers;
			Vector3 palm;
			switch (gesture)
			{
				case Gesture.Beat:
				{
					float drop = BeatDrop * Stroke(progress, BeatsPerSecond * duration);
					wrist = Spot(chest, bones, 0.3f, -0.14f - drop, side * 0.14f, scale);
					fingers = forward + right * (side * 0.3f) - up * 0.2f;
					palm = -right * side - up * 0.4f;
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					Curl(bones, i, new float[] { 10f, 10f, 15f, 20f, 25f }, shown);
					return;
				}
				case Gesture.OpenPalms:
				{
					float open = Mathf.SmoothStep(0f, 1f, progress);
					wrist = Spot(chest, bones, 0.3f, -0.18f + 0.03f * open, side * (0.16f + 0.08f * open), scale);
					fingers = forward + right * (side * 0.6f);
					palm = up + right * (side * 0.3f);
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					Straighten(bones, i, 0.7f * shown);
					bones.CurlFinger(i, PoseBones.Thumb, -10f * shown);
					return;
				}
				case Gesture.Point:
				{
					float jab = PointJab * Stroke(progress, PointJabs);
					wrist = Spot(chest, bones, 0.3f + jab, -0.08f, side * 0.1f, scale);
					fingers = forward + right * (side * 0.15f);
					palm = -right * side;
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					bones.StraightenFinger(i, PoseBones.Index, shown);
					Curl(bones, i, new float[] { 40f, 0f, FistCurl, FistCurl, FistCurl }, shown);
					return;
				}
				case Gesture.Count:
				{
					wrist = Spot(chest, bones, 0.26f, -0.04f, side * 0.1f, scale);
					fingers = up + forward * 0.2f;
					palm = -forward;
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					int[] counted = new int[] { PoseBones.Index, PoseBones.Middle, PoseBones.Ring };
					for (int n = 0; n < counted.Length; n++)
					{
						float extended = CountOut(progress, n);
						bones.CurlFinger(i, counted[n], FistCurl * (1f - extended) * shown);
						bones.StraightenFinger(i, counted[n], extended * shown);
					}
					Curl(bones, i, new float[] { 50f, 0f, 0f, 0f, FistCurl }, shown);
					return;
				}
				case Gesture.Sweep:
				{
					float across = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - 0.15f) / 0.7f));
					wrist = Spot(chest, bones, 0.3f - 0.06f * across, -0.12f, side * (0.04f + 0.34f * across), scale);
					fingers = forward + right * (side * (0.3f + 0.7f * across));
					palm = -up;
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					Straighten(bones, i, 0.6f * shown);
					return;
				}
				case Gesture.ChestTouch:
				{
					wrist = Spot(chest, bones, 0.13f, -0.06f, side * 0.06f, scale);
					fingers = -right * side + up * 0.3f;
					palm = -forward;
					pole = right * side - up * 0.6f;
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					Curl(bones, i, new float[] { 10f, 10f, 10f, 10f, 10f }, shown);
					return;
				}
				case Gesture.Chin:
				{
					if (bones.Head == null)
					{
						return;
					}
					// The chin is wherever the face looks, which may be turned from the chest toward the one it talks with
					Vector3 face = bones.FaceForward;
					Vector3 faceRight = bones.FaceRight;
					Vector3 chin = bones.Head.position + (face * 0.09f - up * 0.07f) * scale;
					wrist = chin + (face * 0.03f - up * 0.1f + faceRight * (side * 0.02f)) * scale;
					fingers = up + face * 0.3f;
					palm = -face - faceRight * (side * 0.3f);
					pole = -up + faceRight * (side * 0.5f) + face * 0.3f;
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					Curl(bones, i, new float[] { LooseCurl, LooseCurl, LooseCurl, LooseCurl, LooseCurl }, shown);
					return;
				}
				case Gesture.PalmLift:
				{
					float lift = Stroke(progress, 1f);
					wrist = Spot(chest, bones, 0.26f, -0.24f + 0.06f * lift, side * 0.16f, scale);
					fingers = forward + right * (side * 0.4f);
					palm = up;
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					Straighten(bones, i, 0.5f * shown);
					return;
				}
				case Gesture.ArmsCrossed:
				{
					// The right forearm lies over the left, each hand tucked by the other arm
					float over = ((i == 1) ? 0.03f : 0f);
					wrist = Spot(chest, bones, 0.17f + over, -0.2f + over, -side * 0.12f, scale);
					fingers = -right * side + up * 0.15f;
					palm = -forward;
					pole = right * (side * 0.6f) - up * 0.8f;
					Bend(bones, i, wrist, pole, fingers, palm, shown);
					Curl(bones, i, new float[] { 30f, 30f, 30f, 30f, 30f }, shown);
					return;
				}
			}
		}

		/// <summary>
		/// Works out a spot in front of the chest, along the way the chest faces
		/// </summary>
		/// <param name="chest">The top of the spine</param>
		/// <param name="bones">The viking's bones</param>
		/// <param name="forward">Meters forward</param>
		/// <param name="up">Meters up</param>
		/// <param name="right">Meters to the right</param>
		/// <param name="scale">How much the viking is scaled up</param>
		/// <returns>The spot, in world space</returns>
		private static Vector3 Spot(Vector3 chest, PoseBones bones, float forward, float up, float right, float scale)
		{
			return(chest + (bones.Forward * forward + bones.Root.up * up + bones.Right * right) * scale);
		}

		/// <summary>
		/// Brings a hand's wrist to a spot and turns the hand to point its fingers and face its palm the given ways
		/// </summary>
		/// <param name="bones">The viking's bones</param>
		/// <param name="i">0 for the left hand, 1 for the right</param>
		/// <param name="wrist">Where the wrist goes</param>
		/// <param name="pole">Which way the elbow points</param>
		/// <param name="fingers">Which way the fingers point</param>
		/// <param name="palm">Which way the palm faces</param>
		/// <param name="shown">How much of it is shown, from 0 to 1</param>
		private static void Bend(PoseBones bones, int i, Vector3 wrist, Vector3 pole, Vector3 fingers, Vector3 palm, float shown)
		{
			bones.PlaceWrist(i, wrist, pole, shown);
			bones.TurnHand(i, fingers, palm, shown);
		}

		/// <summary>
		/// Curls each of a hand's fingers, from the thumb to the little finger
		/// </summary>
		/// <param name="bones">The viking's bones</param>
		/// <param name="i">0 for the left hand, 1 for the right</param>
		/// <param name="degrees">Degrees each finger's joints bend, by finger</param>
		/// <param name="shown">How much of it is shown, from 0 to 1</param>
		private static void Curl(PoseBones bones, int i, float[] degrees, float shown)
		{
			for (int f = 0; f < degrees.Length; f++)
			{
				bones.CurlFinger(i, f, degrees[f] * shown);
			}
		}

		/// <summary>
		/// Straightens the four fingers of a hand part of the way, leaving the thumb as it is
		/// </summary>
		/// <param name="bones">The viking's bones</param>
		/// <param name="i">0 for the left hand, 1 for the right</param>
		/// <param name="t">How far to straighten them, from 0 to 1</param>
		private static void Straighten(PoseBones bones, int i, float t)
		{
			for (int f = PoseBones.Index; f <= PoseBones.Pinky; f++)
			{
				bones.StraightenFinger(i, f, t);
			}
		}
	}
}
