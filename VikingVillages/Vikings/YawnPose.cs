using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A yawn bent onto the bones - the upper body leans back, the head tips back further, the jaw drops open, the
	/// shoulders lift and one hand comes up to cover the mouth - played by a PC viking (see VikingPoses.Yawn) and by a
	/// player with the yawn command (see PlayerPoses). Its owner writes when it started to the character's ZDO, and
	/// every client that sees it while it's fresh plays it, fading it out early when the character attacks, staggers,
	/// swims, dies or lies down
	/// </summary>
	internal class YawnPose
	{
		/// <summary>
		/// How long a yawn lasts, in seconds
		/// </summary>
		public const float Duration = 3.6f;

		/// <summary>
		/// Seconds the body takes to lean into the yawn and back out of it
		/// </summary>
		internal const float BodyIn = 1f;
		internal const float BodyOut = 1.1f;

		/// <summary>
		/// When the jaw starts to drop, how long it takes to open, when it's shut again and how long it takes to shut,
		/// in seconds into the yawn
		/// </summary>
		internal const float JawStart = 0.3f;
		internal const float JawIn = 0.8f;
		internal const float JawEnd = 2.9f;
		internal const float JawOut = 0.7f;

		/// <summary>
		/// When the hand starts up to the mouth, how long it takes to get there, and how long it takes to drop back by
		/// the end of the yawn, in seconds
		/// </summary>
		internal const float HandStart = 0.4f;
		internal const float HandIn = 0.8f;
		internal const float HandOut = 1f;

		/// <summary>
		/// Seconds a yawn takes to fade away when it's cut short
		/// </summary>
		private const float CancelTime = 0.3f;

		/// <summary>
		/// Degrees the head tips back and tilts away from the hand, the chest arches back and the jaw drops at the
		/// height of the yawn, and how much the jaw trembles there, as a share of how far it's open, and how fast
		/// </summary>
		private const float HeadAngle = 24f;
		private const float HeadRoll = 4f;
		private const float ArchAngle = 12f;
		private const float JawAngle = 14f;
		private const float JawTremble = 0.06f;
		private const float JawTrembleSpeed = 2.5f;

		/// <summary>
		/// How far the shoulders lift, against the way they point
		/// </summary>
		private const float Shrug = 0.15f;

		/// <summary>
		/// Where the mouth is from the head bone, in meters forward and up from it along the head's own axes, and where
		/// the wrist goes from it to cover it with the hand - in front of it, below it and toward the hand's side
		/// </summary>
		private const float MouthForward = 0.12f;
		private const float MouthUp = 0.05f;
		private const float WristForward = 0.07f;
		private const float WristDown = 0.06f;
		private const float WristSide = 0.02f;

		/// <summary>
		/// Which way the elbow points as the hand comes up - out to its side, raised up and a little forward, so it
		/// shows from behind
		/// </summary>
		private const float ElbowOut = 1f;
		private const float ElbowUp = 0.35f;
		private const float ElbowForward = 0.1f;

		/// <summary>
		/// The yawn start this client has seen, in ZNet time ticks, when it started on this client, by the game's time,
		/// or a negative number once it's over or cut short, how far into it it got, and how much of it is shown, from 1
		/// while it plays down to 0 as it fades
		/// </summary>
		private long seen;
		private float start = -1f;
		private float time;
		private float fade;

		/// <summary>
		/// The hand that covers the mouth, 0 for the left and 1 for the right
		/// </summary>
		private int hand;

		/// <summary>
		/// Checks whether a yawn started at a moment is still going on, so another isn't started over it
		/// </summary>
		/// <param name="started">When it started, in ZNet time ticks, or 0 for none</param>
		/// <param name="now">The time, in ZNet time ticks</param>
		/// <returns>True when it is</returns>
		internal static bool Going(long started, long now)
		{
			return(started != 0L && now - started < NetTime.Ticks(Duration));
		}

		/// <summary>
		/// Notices a new yawn in the ZDO and starts it when it's fresh enough to play - with the hand that covers the
		/// mouth picked from when it started, so every client uses the same one - or fades the one playing away when
		/// the yawn in the ZDO is ended
		/// </summary>
		/// <param name="started">When the yawn in the ZDO started, in ZNet time ticks, or 0 for none</param>
		public void Notice(long started)
		{
			if (started == seen)
			{
				return;
			}
			seen = started;
			if (!PoseCurves.StretchFresh(started, NetTime.Now()))
			{
				start = -1f;
				return;
			}
			start = Time.time;
			time = 0f;
			fade = 1f;
			hand = (int)((started / 10000L) & 1L);
		}

		/// <summary>
		/// Moves the yawn on to this frame, cutting it short when it isn't allowed now
		/// </summary>
		/// <param name="allowed">Whether the character can yawn now</param>
		/// <param name="dt">Seconds since the last frame</param>
		/// <returns>True when there's some of a yawn to bend onto the bones this frame</returns>
		public bool Advance(bool allowed, float dt)
		{
			if (start >= 0f)
			{
				time = Time.time - start;
				if (time >= Duration)
				{
					start = -1f;
					fade = 0f;
				}
				else if (!allowed)
				{
					start = -1f;
				}
			}
			else if (fade > 0f)
			{
				fade = Mathf.MoveTowards(fade, 0f, dt / CancelTime);
			}
			return(fade > 0f);
		}

		/// <summary>
		/// Bends this frame's share of the yawn onto the bones - on top of any other pose, so the hand finds the mouth
		/// wherever it has turned
		/// </summary>
		/// <param name="bones">The character's bones, saved for this frame</param>
		public void Bend(PoseBones bones)
		{
			float body = BodyCurve(time) * fade;
			float jaw = JawCurve(time) * fade;
			float lift = HandCurve(time) * fade;
			Transform root = bones.Root;
			Vector3 up = root.up;
			Vector3 right = bones.Right;
			float side = ((hand == 0) ? -1f : 1f);
			bones.ArchBack(ArchAngle * body);
			Vector3 bodyUp = Quaternion.AngleAxis(-ArchAngle * body, right) * up;
			for (int i = 0; i < 2; i++)
			{
				if (bones.Shoulders[i] != null && bones.Arms[i] != null)
				{
					Vector3 toArm = bones.Arms[i].position - bones.Shoulders[i].position;
					PoseBones.Turn(bones.Shoulders[i], toArm, toArm.normalized + bodyUp * Shrug, body);
				}
			}
			float tip = HeadAngle * body;
			bones.TurnHead(-tip, 0f, -side * HeadRoll * body);
			if (bones.Jaw != null && jaw > 0f)
			{
				float tremble = 1f + JawTremble * jaw * Mathf.Sin(2f * Mathf.PI * JawTrembleSpeed * time);
				// Turning about the right axis by a positive angle tips a forward-pointing bone's end down
				bones.Jaw.rotation = Quaternion.AngleAxis(JawAngle * jaw * tremble, bones.FaceRight) * bones.Jaw.rotation;
			}
			if (lift > 0f)
			{
				CoverMouth(bones, lift, ArchAngle * body + tip, side);
			}
		}

		/// <summary>
		/// Brings the hand up to cover the mouth, raising the elbow out to the side
		/// </summary>
		/// <param name="bones">The character's bones</param>
		/// <param name="lift">How far to bring it, from 0 to 1</param>
		/// <param name="tip">Degrees the head has tipped back, with the lean of the upper body under it</param>
		/// <param name="side">-1 for the left hand, 1 for the right</param>
		private void CoverMouth(PoseBones bones, float lift, float tip, float side)
		{
			Transform arm = bones.Arms[hand];
			Transform foreArm = bones.ForeArms[hand];
			Transform wristBone = bones.Hands[hand];
			if (arm == null || foreArm == null || wristBone == null || bones.Head == null)
			{
				return;
			}
			// The mouth is wherever the face looks, which may be turned from the chest toward the one it talks with
			Transform root = bones.Root;
			Vector3 up = root.up;
			Vector3 right = bones.FaceRight;
			Vector3 forward = bones.FaceForward;
			float scale = root.lossyScale.y;
			Quaternion tipped = Quaternion.AngleAxis(-tip, right);
			Vector3 mouth = bones.Head.position + (tipped * forward) * (MouthForward * scale) + (tipped * up) * (MouthUp * scale);
			Vector3 wrist = mouth + forward * (WristForward * scale) - up * (WristDown * scale) + right * (side * WristSide * scale);
			Vector3 shoulder = arm.position;
			Vector3 elbow = foreArm.position;
			float upper = Vector3.Distance(shoulder, elbow);
			float lower = Vector3.Distance(elbow, wristBone.position);
			Vector3 pole = right * (side * ElbowOut) + up * ElbowUp + forward * ElbowForward;
			Vector3 elbowTo = ElbowPoint(shoulder, wrist, upper, lower, pole);
			PoseBones.Turn(arm, elbow - shoulder, elbowTo - shoulder, lift);
			PoseBones.Turn(foreArm, wristBone.position - foreArm.position, wrist - foreArm.position, lift);
		}

		/// <summary>
		/// Works out how much of the body's lean into the yawn is shown at a moment in it
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <returns>From 0 to 1</returns>
		internal static float BodyCurve(float time)
		{
			return(Ease(time, 0f, BodyIn, Duration - BodyOut, Duration));
		}

		/// <summary>
		/// Works out how far open the jaw is at a moment in the yawn
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <returns>From 0 shut to 1 wide open</returns>
		internal static float JawCurve(float time)
		{
			return(Ease(time, JawStart, JawStart + JawIn, JawEnd - JawOut, JawEnd));
		}

		/// <summary>
		/// Works out how far up to the mouth the hand is at a moment in the yawn
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <returns>From 0 down to 1 at the mouth</returns>
		internal static float HandCurve(float time)
		{
			return(Ease(time, HandStart, HandStart + HandIn, Duration - HandOut, Duration));
		}

		/// <summary>
		/// Eases smoothly in over one span and back out over a later one, holding at 1 between them
		/// </summary>
		/// <param name="time">The moment</param>
		/// <param name="inStart">When it starts easing in</param>
		/// <param name="inEnd">When it's all the way in</param>
		/// <param name="outStart">When it starts easing out</param>
		/// <param name="outEnd">When it's all the way out</param>
		/// <returns>From 0 to 1</returns>
		internal static float Ease(float time, float inStart, float inEnd, float outStart, float outEnd)
		{
			float easeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - inStart) / (inEnd - inStart)));
			float easeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((outEnd - time) / (outEnd - outStart)));
			return(Mathf.Min(easeIn, easeOut));
		}

		/// <summary>
		/// Works out where an elbow goes for the hand to reach a point - the two bones of the arm keeping their lengths,
		/// bending toward a pole, and reaching straight for a point out of reach
		/// </summary>
		/// <param name="shoulder">Where the upper arm starts</param>
		/// <param name="target">Where the wrist goes</param>
		/// <param name="upper">The upper arm's length</param>
		/// <param name="lower">The forearm's length, to the wrist</param>
		/// <param name="pole">Which way the elbow points</param>
		/// <returns>Where the elbow goes</returns>
		internal static Vector3 ElbowPoint(Vector3 shoulder, Vector3 target, float upper, float lower, Vector3 pole)
		{
			Vector3 toTarget = target - shoulder;
			float distance = toTarget.magnitude;
			if (distance < 1e-4f)
			{
				return(shoulder + pole.normalized * upper);
			}
			Vector3 along = toTarget / distance;
			float reach = Mathf.Clamp(distance, Mathf.Abs(upper - lower) + 1e-4f, upper + lower - 1e-4f);
			float a = (upper * upper - lower * lower + reach * reach) / (2f * reach);
			float h = Mathf.Sqrt(Mathf.Max(0f, upper * upper - a * a));
			Vector3 bend = pole - along * Vector3.Dot(pole, along);
			if (bend.sqrMagnitude < 1e-8f)
			{
				bend = Vector3.Cross(along, ((Mathf.Abs(along.y) < 0.9f) ? Vector3.up : Vector3.right));
			}
			return(shoulder + along * a + bend.normalized * h);
		}
	}
}
