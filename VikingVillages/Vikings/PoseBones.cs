using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The bones of the player's skeleton from the hips up that a pose bends on top of what the animator gave them
	/// each frame - on a PC viking (see VikingPoses) or a player (see PlayerPoses) - with their local rotations saved
	/// before the bend so they can be put back at the end of the frame
	/// </summary>
	internal class PoseBones
	{
		/// <summary>
		/// How much of a turn of the head the neck takes
		/// </summary>
		private const float NeckShare = 0.35f;

		/// <summary>
		/// The character, whose up, right and forward the bones turn about
		/// </summary>
		public readonly Transform Root;

		/// <summary>
		/// The bones - null where the skeleton has none, with the arm bones left then right
		/// </summary>
		public Transform Hips;
		public Transform LeftFoot;
		public Transform RightFoot;
		public Transform[] Spine;
		public Transform Neck;
		public Transform Head;
		public Transform Jaw;
		public readonly Transform[] Shoulders = new Transform[2];
		public readonly Transform[] Arms = new Transform[2];
		public readonly Transform[] ForeArms = new Transform[2];
		public readonly Transform[] Hands = new Transform[2];

		/// <summary>
		/// The fingers' joints, by hand (left then right), finger (in the order of FingerNames) and joint from the
		/// knuckle out - null where the skeleton has none
		/// </summary>
		public readonly Transform[][][] Fingers = new Transform[2][][];

		/// <summary>
		/// The fingers, in the order Fingers holds them, as the skeleton names them, and where each is in that order
		/// </summary>
		private static readonly string[] FingerNames = new string[] { "Thumb", "Index", "Middle", "Ring", "Pinky" };
		public const int Thumb = 0;
		public const int Index = 1;
		public const int Middle = 2;
		public const int Ring = 3;
		public const int Pinky = 4;

		/// <summary>
		/// How much of a finger's curl the thumb takes, since it bends across the palm rather than into it
		/// </summary>
		private const float ThumbCurlShare = 0.5f;

		/// <summary>
		/// Every bone a pose turns, and its local rotation before it was turned this frame
		/// </summary>
		private Transform[] touched;
		private Quaternion[] savedRotations;

		/// <summary>
		/// Whether the bones were turned this frame and need putting back
		/// </summary>
		private bool applied;

		/// <summary>
		/// How the chest has turned about the character's up this frame (see TwistChest), and how far the head has turned
		/// to the right on top of it (see TurnHead), in degrees
		/// </summary>
		private Quaternion twist = Quaternion.identity;
		private float headYaw;

		/// <summary>
		/// Which way the chest faces this frame and which way is right of it - the character's own, turned by TwistChest
		/// </summary>
		public Vector3 Forward => twist * Root.forward;
		public Vector3 Right => twist * Root.right;

		/// <summary>
		/// Which way the face looks this frame and which way is right of it - the chest's, turned by the head's turns to
		/// the right (see TurnHead)
		/// </summary>
		public Vector3 FaceForward => Quaternion.AngleAxis(headYaw, Root.up) * Forward;
		public Vector3 FaceRight => Quaternion.AngleAxis(headYaw, Root.up) * Right;

		/// <summary>
		/// Makes the set for a character
		/// </summary>
		/// <param name="root">The character</param>
		private PoseBones(Transform root)
		{
			Root = root;
		}

		/// <summary>
		/// Finds the player skeleton's hips, feet, spine, neck, head, jaw and arms by their names
		/// </summary>
		/// <param name="animator">The character's animator</param>
		/// <param name="root">The character</param>
		/// <returns>The bones, or null when the skeleton has no spine</returns>
		public static PoseBones Find(Animator animator, Transform root)
		{
			Transform hips = Utils.FindChild(animator.transform, "Hips");
			Transform lowSpine = ((hips != null) ? hips.Find("Spine") : null);
			Transform midSpine = ((lowSpine != null) ? lowSpine.Find("Spine1") : null);
			Transform chest = ((midSpine != null) ? midSpine.Find("Spine2") : null);
			if (chest == null)
			{
				return(null);
			}
			PoseBones bones = new PoseBones(root);
			bones.Hips = hips;
			bones.Spine = new Transform[] { lowSpine, midSpine, chest };
			bones.LeftFoot = Utils.FindChild(hips, "LeftFoot");
			bones.RightFoot = Utils.FindChild(hips, "RightFoot");
			bones.Neck = chest.Find("Neck");
			bones.Head = ((bones.Neck != null) ? bones.Neck.Find("Head") : chest.Find("Head"));
			bones.Jaw = ((bones.Head != null) ? bones.Head.Find("Jaw") : null);
			string[] sides = new string[] { "Left", "Right" };
			for (int i = 0; i < 2; i++)
			{
				bones.Shoulders[i] = chest.Find(sides[i] + "Shoulder");
				bones.Arms[i] = ((bones.Shoulders[i] != null) ? bones.Shoulders[i].Find(sides[i] + "Arm") : null);
				bones.ForeArms[i] = ((bones.Arms[i] != null) ? bones.Arms[i].Find(sides[i] + "ForeArm") : null);
				bones.Hands[i] = ((bones.ForeArms[i] != null) ? bones.ForeArms[i].Find(sides[i] + "Hand") : null);
				bones.Fingers[i] = FindFingers(bones.Hands[i], sides[i]);
			}
			List<Transform> touched = new List<Transform>(bones.Spine);
			foreach (Transform bone in new Transform[] { bones.Neck, bones.Head, bones.Jaw, bones.Shoulders[0], bones.Arms[0], bones.ForeArms[0], bones.Hands[0], bones.Shoulders[1], bones.Arms[1], bones.ForeArms[1], bones.Hands[1] })
			{
				if (bone != null)
				{
					touched.Add(bone);
				}
			}
			for (int i = 0; i < 2; i++)
			{
				foreach (Transform[] finger in bones.Fingers[i])
				{
					foreach (Transform joint in finger)
					{
						if (joint != null)
						{
							touched.Add(joint);
						}
					}
				}
			}
			bones.touched = touched.ToArray();
			bones.savedRotations = new Quaternion[bones.touched.Length];
			return(bones);
		}

		/// <summary>
		/// Finds a hand's finger joints by their names, like LeftHandIndex1 to LeftHandIndex3
		/// </summary>
		/// <param name="hand">The hand, or null</param>
		/// <param name="side">"Left" or "Right"</param>
		/// <returns>The joints by finger, in the order of FingerNames, null where the skeleton has none</returns>
		private static Transform[][] FindFingers(Transform hand, string side)
		{
			Transform[][] fingers = new Transform[FingerNames.Length][];
			for (int f = 0; f < FingerNames.Length; f++)
			{
				fingers[f] = new Transform[3];
				Transform parent = hand;
				for (int j = 0; j < 3; j++)
				{
					Transform joint = ((parent != null) ? parent.Find(side + "Hand" + FingerNames[f] + (j + 1)) : null);
					fingers[f][j] = joint;
					parent = joint;
				}
			}
			return(fingers);
		}

		/// <summary>
		/// Saves each bone's rotation before a pose turns it this frame, for PutBack
		/// </summary>
		public void Save()
		{
			for (int i = 0; i < touched.Length; i++)
			{
				savedRotations[i] = touched[i].localRotation;
			}
			applied = true;
			twist = Quaternion.identity;
			headYaw = 0f;
		}

		/// <summary>
		/// Puts back each bone turned this frame, once it's been drawn, so a frame the animator skips doesn't turn them
		/// twice - call it at the end of every frame
		/// </summary>
		public void PutBack()
		{
			if (!applied)
			{
				return;
			}
			applied = false;
			for (int i = 0; i < touched.Length; i++)
			{
				if (touched[i] != null)
				{
					touched[i].localRotation = savedRotations[i];
				}
			}
		}

		/// <summary>
		/// Checks whether the character's animated pose has it up on its feet, from how high its hips are above its
		/// lower foot
		/// </summary>
		/// <returns>True when it's standing, or when the skeleton has no feet to tell by</returns>
		public bool IsStanding()
		{
			if (LeftFoot == null || RightFoot == null)
			{
				return(true);
			}
			return(PoseCurves.IsStanding(Hips.position, LeftFoot.position, RightFoot.position, Root.up, Root.lossyScale.y));
		}

		/// <summary>
		/// Nods, turns and tilts the head, shared between the neck and the head - nodding and tilting about the way the
		/// face looks now
		/// </summary>
		/// <param name="pitch">Degrees forward</param>
		/// <param name="yaw">Degrees to the right</param>
		/// <param name="roll">Degrees tilted to the right</param>
		public void TurnHead(float pitch, float yaw, float roll)
		{
			Vector3 up = Root.up;
			Vector3 right = FaceRight;
			Vector3 forward = FaceForward;
			headYaw += yaw;
			if (Neck != null)
			{
				Neck.rotation = TurnAbout(pitch * NeckShare, yaw * NeckShare, roll * NeckShare, up, right, forward) * Neck.rotation;
			}
			if (Head != null)
			{
				float share = ((Neck != null) ? 1f - NeckShare : 1f);
				Head.rotation = TurnAbout(pitch * share, yaw * share, roll * share, up, right, forward) * Head.rotation;
			}
		}

		/// <summary>
		/// Arches the spine back, shared between its bones
		/// </summary>
		/// <param name="degrees">Degrees the chest tips back in all</param>
		public void ArchBack(float degrees)
		{
			if (Spine.Length == 0)
			{
				return;
			}
			// Turning about the right axis by a negative angle tips a bone's top backward
			Quaternion bend = Quaternion.AngleAxis(-degrees / Spine.Length, Right);
			foreach (Transform bone in Spine)
			{
				bone.rotation = bend * bone.rotation;
			}
		}

		/// <summary>
		/// Turns the chest about the character's up, shared between the spine's bones, the hips staying put - with the
		/// hands kept where they were, the arms reaching back to them from the turned shoulders, so a seated viking's
		/// hands stay in its lap. Call it before any other bend, which then faces the way the chest does (see Forward)
		/// </summary>
		/// <param name="degrees">Degrees to the right</param>
		public void TwistChest(float degrees)
		{
			if (Spine.Length == 0 || Mathf.Abs(degrees) < 0.01f)
			{
				return;
			}
			Vector3 up = Root.up;
			Vector3 leftWrist = Vector3.zero;
			Vector3 rightWrist = Vector3.zero;
			Vector3 leftElbow = Vector3.zero;
			Vector3 rightElbow = Vector3.zero;
			Quaternion leftHand = Quaternion.identity;
			Quaternion rightHand = Quaternion.identity;
			bool leftArm = HasArm(0);
			bool rightArm = HasArm(1);
			if (leftArm)
			{
				leftWrist = Hands[0].position;
				leftElbow = ForeArms[0].position;
				leftHand = Hands[0].rotation;
			}
			if (rightArm)
			{
				rightWrist = Hands[1].position;
				rightElbow = ForeArms[1].position;
				rightHand = Hands[1].rotation;
			}
			Quaternion turn = Quaternion.AngleAxis(degrees / Spine.Length, up);
			foreach (Transform bone in Spine)
			{
				bone.rotation = turn * bone.rotation;
			}
			twist = Quaternion.AngleAxis(degrees, up) * twist;
			if (leftArm)
			{
				KeepHand(0, leftWrist, leftElbow, leftHand);
			}
			if (rightArm)
			{
				KeepHand(1, rightWrist, rightElbow, rightHand);
			}
		}

		/// <summary>
		/// Checks whether an arm has the bones to reach with
		/// </summary>
		/// <param name="hand">0 for the left arm, 1 for the right</param>
		/// <returns>True when it does</returns>
		private bool HasArm(int hand)
		{
			return(Arms[hand] != null && ForeArms[hand] != null && Hands[hand] != null);
		}

		/// <summary>
		/// Brings a hand back to where it was before the chest turned, its elbow bending the way it did
		/// </summary>
		/// <param name="hand">0 for the left hand, 1 for the right</param>
		/// <param name="wrist">Where the wrist was</param>
		/// <param name="elbow">Where the elbow was</param>
		/// <param name="turned">How the hand was turned</param>
		private void KeepHand(int hand, Vector3 wrist, Vector3 elbow, Quaternion turned)
		{
			Vector3 pole = elbow - (Arms[hand].position + wrist) * 0.5f;
			PlaceWrist(hand, wrist, pole, 1f);
			Hands[hand].rotation = turned;
		}

		/// <summary>
		/// Brings a wrist part of the way to a point, turning the upper arm and forearm the way an arm reaches - the two
		/// keeping their lengths and the elbow bending toward a pole (see YawnPose.ElbowPoint)
		/// </summary>
		/// <param name="hand">0 for the left arm, 1 for the right</param>
		/// <param name="wrist">Where the wrist goes, in world space</param>
		/// <param name="pole">Which way the elbow points, in world space</param>
		/// <param name="t">How far to bring it, from 0 to 1</param>
		public void PlaceWrist(int hand, Vector3 wrist, Vector3 pole, float t)
		{
			Transform arm = Arms[hand];
			Transform foreArm = ForeArms[hand];
			Transform wristBone = Hands[hand];
			if (arm == null || foreArm == null || wristBone == null || t <= 0f)
			{
				return;
			}
			Vector3 shoulder = arm.position;
			Vector3 elbow = foreArm.position;
			float upper = Vector3.Distance(shoulder, elbow);
			float lower = Vector3.Distance(elbow, wristBone.position);
			Vector3 elbowTo = YawnPose.ElbowPoint(shoulder, wrist, upper, lower, pole);
			Turn(arm, elbow - shoulder, elbowTo - shoulder, t);
			Turn(foreArm, wristBone.position - foreArm.position, wrist - foreArm.position, t);
		}

		/// <summary>
		/// Checks whether a hand has the bones to turn it and bend its fingers
		/// </summary>
		/// <param name="hand">0 for the left hand, 1 for the right</param>
		/// <returns>True when it does</returns>
		public bool HasFingers(int hand)
		{
			Transform[] index = Fingers[hand][Index];
			Transform[] middle = Fingers[hand][Middle];
			Transform[] pinky = Fingers[hand][Pinky];
			return(Hands[hand] != null && index[0] != null && middle[0] != null && pinky[0] != null);
		}

		/// <summary>
		/// Gets which way a hand's fingers point, from the wrist to the middle finger's knuckle
		/// </summary>
		/// <param name="hand">0 for the left hand, 1 for the right, with HasFingers</param>
		/// <returns>The direction, of length 1</returns>
		public Vector3 FingersWay(int hand)
		{
			return((Fingers[hand][Middle][0].position - Hands[hand].position).normalized);
		}

		/// <summary>
		/// Gets which way a hand's palm faces
		/// </summary>
		/// <param name="hand">0 for the left hand, 1 for the right, with HasFingers</param>
		/// <returns>The direction, of length 1</returns>
		public Vector3 PalmWay(int hand)
		{
			return(PalmFacing(Hands[hand].position, Fingers[hand][Middle][0].position, Fingers[hand][Index][0].position, Fingers[hand][Pinky][0].position, hand));
		}

		/// <summary>
		/// Works out which way a palm faces from where the wrist and knuckles are - square to the way the fingers point
		/// and the line from the little finger's knuckle to the index finger's, on the palm's side, which is the other
		/// way round for the left hand than the right
		/// </summary>
		/// <param name="wrist">Where the wrist is</param>
		/// <param name="middle">Where the middle finger's knuckle is</param>
		/// <param name="index">Where the index finger's knuckle is</param>
		/// <param name="pinky">Where the little finger's knuckle is</param>
		/// <param name="hand">0 for the left hand, 1 for the right</param>
		/// <returns>The direction, of length 1, or zero when the knuckles are in a line with the wrist</returns>
		internal static Vector3 PalmFacing(Vector3 wrist, Vector3 middle, Vector3 index, Vector3 pinky, int hand)
		{
			Vector3 fingers = middle - wrist;
			Vector3 across = index - pinky;
			Vector3 palm = ((hand == 1) ? Vector3.Cross(fingers, across) : Vector3.Cross(across, fingers));
			return(((palm.sqrMagnitude > 1e-10f) ? palm.normalized : Vector3.zero));
		}

		/// <summary>
		/// Turns a hand part of the way so its fingers point one way and its palm faces another
		/// </summary>
		/// <param name="hand">0 for the left hand, 1 for the right</param>
		/// <param name="fingersTo">Which way the fingers point, in world space</param>
		/// <param name="palmTo">Which way the palm faces, in world space - only its part square to fingersTo counts</param>
		/// <param name="t">How far to turn it, from 0 to 1</param>
		public void TurnHand(int hand, Vector3 fingersTo, Vector3 palmTo, float t)
		{
			if (!HasFingers(hand) || t <= 0f || fingersTo.sqrMagnitude < 1e-6f || palmTo.sqrMagnitude < 1e-6f)
			{
				return;
			}
			Vector3 fingers = FingersWay(hand);
			Vector3 palm = PalmWay(hand);
			if (palm.sqrMagnitude < 1e-6f || Vector3.Cross(fingersTo, palmTo).sqrMagnitude < 1e-6f)
			{
				return;
			}
			Quaternion turn = Quaternion.LookRotation(fingersTo, palmTo) * Quaternion.Inverse(Quaternion.LookRotation(fingers, palm));
			Hands[hand].rotation = Quaternion.Slerp(Quaternion.identity, turn, t) * Hands[hand].rotation;
		}

		/// <summary>
		/// Curls a finger in toward the palm at each of its joints, the thumb by ThumbCurlShare as much
		/// </summary>
		/// <param name="hand">0 for the left hand, 1 for the right</param>
		/// <param name="finger">The finger, like Index</param>
		/// <param name="degrees">Degrees each joint bends</param>
		public void CurlFinger(int hand, int finger, float degrees)
		{
			if (!HasFingers(hand) || Mathf.Abs(degrees) < 0.01f)
			{
				return;
			}
			Vector3 palm = PalmWay(hand);
			float angle = ((finger == Thumb) ? degrees * ThumbCurlShare : degrees);
			Transform[] joints = Fingers[hand][finger];
			for (int j = 0; j < joints.Length; j++)
			{
				Transform joint = joints[j];
				if (joint == null || joint.childCount == 0)
				{
					return;
				}
				Vector3 along = joint.GetChild(0).position - joint.position;
				Vector3 axis = Vector3.Cross(along, palm);
				if (axis.sqrMagnitude < 1e-10f)
				{
					continue;
				}
				// Turning a bone about its direction crossed with the palm's swings it toward the palm
				joint.rotation = Quaternion.AngleAxis(angle, axis.normalized) * joint.rotation;
			}
		}

		/// <summary>
		/// Straightens a finger part of the way, each joint turning to point the way the one before it does, and the
		/// first the way the hand's fingers point
		/// </summary>
		/// <param name="hand">0 for the left hand, 1 for the right</param>
		/// <param name="finger">The finger, like Index - not the thumb, which doesn't point along the hand</param>
		/// <param name="t">How far to straighten it, from 0 to 1</param>
		public void StraightenFinger(int hand, int finger, float t)
		{
			if (!HasFingers(hand) || t <= 0f || finger == Thumb)
			{
				return;
			}
			Vector3 before = FingersWay(hand);
			Transform[] joints = Fingers[hand][finger];
			for (int j = 0; j < joints.Length; j++)
			{
				Transform joint = joints[j];
				if (joint == null || joint.childCount == 0)
				{
					return;
				}
				Vector3 along = joint.GetChild(0).position - joint.position;
				Turn(joint, along, before, t);
				before = (joint.GetChild(0).position - joint.position).normalized;
			}
		}

		/// <summary>
		/// Builds a turn about the character's own axes
		/// </summary>
		/// <param name="pitch">Degrees forward, about its right</param>
		/// <param name="yaw">Degrees to the right, about its up</param>
		/// <param name="roll">Degrees tilted to the right, about its forward</param>
		/// <param name="up">Its up</param>
		/// <param name="right">Its right</param>
		/// <param name="forward">Its forward</param>
		/// <returns>The turn, in world space</returns>
		private static Quaternion TurnAbout(float pitch, float yaw, float roll, Vector3 up, Vector3 right, Vector3 forward)
		{
			// Turning about the forward axis by a negative angle tips a bone's top to the right
			return(Quaternion.AngleAxis(yaw, up) * Quaternion.AngleAxis(pitch, right) * Quaternion.AngleAxis(-roll, forward));
		}

		/// <summary>
		/// Turns a bone part of the way so a direction from it points another way
		/// </summary>
		/// <param name="bone">The bone</param>
		/// <param name="from">The direction as it points now, in world space</param>
		/// <param name="to">The direction to point it, in world space</param>
		/// <param name="t">How far to turn it, from 0 to 1</param>
		public static void Turn(Transform bone, Vector3 from, Vector3 to, float t)
		{
			if (from.sqrMagnitude < 1e-6f || to.sqrMagnitude < 1e-6f)
			{
				return;
			}
			bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), t) * bone.rotation;
		}
	}
}
