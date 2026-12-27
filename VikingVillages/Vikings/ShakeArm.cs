using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One arm a handshake bends (see HandshakePose) - its upper arm, forearm, hand and finger joints, and the spine it
	/// leans with, found on the player's skeleton, which players and every kind of viking share, or on a Dvergr's - with
	/// their local rotations saved before the bend so they can be put back at the end of the frame
	/// </summary>
	internal class ShakeArm
	{
		/// <summary>
		/// How far each finger joint curls toward the palm around the forearm it holds, in degrees, from the knuckle out
		/// </summary>
		private static readonly float[] Curls = { 35f, 55f, 35f };

		/// <summary>
		/// The fingers' names on the player's skeleton and on a Dvergr's, the index finger first and the little finger
		/// last
		/// </summary>
		private static readonly string[] PlayerFingers = { "Index", "Middle", "Ring", "Pinky" };
		private static readonly string[] DvergrFingers = { "index", "middle", "ring", "little" };

		/// <summary>
		/// The spine's bones on the player's skeleton and on a Dvergr's, from the hips up, each a child of the one before,
		/// and how much of a lean each takes
		/// </summary>
		private static readonly string[] PlayerSpine = { "Spine", "Spine1", "Spine2" };
		private static readonly string[] DvergrSpine = { "spine1", "spine2", "spine3" };
		private static readonly float[] LeanShares = { 0.45f, 0.35f, 0.2f };

		/// <summary>
		/// The spine's bones from the hips up, which a lean bends (see Lean), or empty when the skeleton lacks one
		/// </summary>
		private Transform[] spine = new Transform[0];

		/// <summary>
		/// The neck and head on the player's skeleton, which a kneeling viking holds up (see Straighten), or null, and how
		/// each of the spine's bones, the neck and the head was turned against the character as it stood before kneeling,
		/// once that's noted
		/// </summary>
		private Transform neck;
		private Transform head;
		private Quaternion[] spineStanding = new Quaternion[0];
		private Quaternion neckStanding;
		private Quaternion headStanding;
		private bool standingNoted;

		/// <summary>
		/// The arm's bones - the upper arm, which starts at the shoulder, the forearm, which starts at the elbow, and the
		/// hand, which starts at the wrist
		/// </summary>
		public Transform Upper;
		public Transform Fore;
		public Transform Hand;

		/// <summary>
		/// Each finger's joints from the knuckle out, index finger first, null where the skeleton lacks one
		/// </summary>
		private readonly List<Transform[]> fingers = new List<Transform[]>();

		/// <summary>
		/// Every bone it turns, and its local rotation before it was turned this frame
		/// </summary>
		private Transform[] touched;
		private Quaternion[] savedRotations;

		/// <summary>
		/// Whether the bones were turned this frame and need putting back
		/// </summary>
		private bool applied;

		/// <summary>
		/// Finds one of a character's arms - on the player's skeleton by the names it shares with players and every kind
		/// of viking, or else on a Dvergr's
		/// </summary>
		/// <param name="character">The character</param>
		/// <param name="right">True for the right arm, false for the left</param>
		/// <returns>The arm, or null when the skeleton has neither's arm bones</returns>
		public static ShakeArm Find(Character character, bool right)
		{
			Animator animator = ((character != null) ? character.GetComponentInChildren<Animator>() : null);
			if (animator == null)
			{
				return(null);
			}
			// A PC or NPC Dvergr has both, and it's the Dvergr's that shows
			ShakeArm shown = (PCDvergrLook.Wears(character) ? FindDvergrs(animator.transform, right) : null);
			return(shown ?? FindPlayers(animator.transform, right) ?? FindDvergrs(animator.transform, right));
		}

		/// <summary>
		/// Finds an arm on the player's skeleton, from the hips up through the spine
		/// </summary>
		/// <param name="root">The animator's object, under which the skeleton lies</param>
		/// <param name="right">True for the right arm</param>
		/// <returns>The arm, or null</returns>
		private static ShakeArm FindPlayers(Transform root, bool right)
		{
			Transform hips = Utils.FindChild(root, "Hips");
			Transform chest = ((hips != null) ? hips.Find("Spine/Spine1/Spine2") : null);
			string side = (right ? "Right" : "Left");
			Transform shoulder = ((chest != null) ? chest.Find(side + "Shoulder") : null);
			ShakeArm arm = Arm(shoulder, side + "Arm", side + "ForeArm", side + "Hand");
			if (arm != null)
			{
				arm.FindSpine(hips, PlayerSpine);
				arm.neck = chest.Find("Neck");
				arm.head = ((arm.neck != null) ? arm.neck.Find("Head") : null);
				if (arm.head == null)
				{
					arm.neck = null;
				}
				arm.FindFingers(side + "Hand", PlayerFingers);
			}
			return(arm);
		}

		/// <summary>
		/// Finds an arm on a Dvergr's skeleton, from the hips up through the spine
		/// </summary>
		/// <param name="root">The animator's object, under which the skeleton lies</param>
		/// <param name="right">True for the right arm</param>
		/// <returns>The arm, or null</returns>
		private static ShakeArm FindDvergrs(Transform root, bool right)
		{
			Transform hip = Utils.FindChild(root, "hip");
			Transform chest = ((hip != null) ? Utils.FindChild(hip, "spine3") : null);
			string side = (right ? "r." : "l.");
			Transform shoulder = ((chest != null) ? chest.Find(side + "shoulder") : null);
			ShakeArm arm = Arm(shoulder, side + "upperarm", side + "lowerarm", side + "hand");
			if (arm != null)
			{
				arm.FindSpine(hip, DvergrSpine);
				arm.FindFingers(side, DvergrFingers);
			}
			return(arm);
		}

		/// <summary>
		/// Finds an arm's bones under its shoulder by their names
		/// </summary>
		/// <param name="shoulder">The shoulder, or null</param>
		/// <param name="upper">The upper arm's name</param>
		/// <param name="fore">The forearm's name</param>
		/// <param name="hand">The hand's name</param>
		/// <returns>The arm, without its fingers, or null when a bone is missing</returns>
		private static ShakeArm Arm(Transform shoulder, string upper, string fore, string hand)
		{
			Transform upperBone = ((shoulder != null) ? shoulder.Find(upper) : null);
			Transform foreBone = ((upperBone != null) ? upperBone.Find(fore) : null);
			Transform handBone = ((foreBone != null) ? foreBone.Find(hand) : null);
			if (handBone == null)
			{
				return(null);
			}
			return(new ShakeArm { Upper = upperBone, Fore = foreBone, Hand = handBone });
		}

		/// <summary>
		/// Finds the spine's bones from the hips up, each under the one before, leaving the spine empty when one is
		/// missing so it doesn't lean
		/// </summary>
		/// <param name="hips">The hips, or null</param>
		/// <param name="names">The spine's bones' names, from the hips up</param>
		private void FindSpine(Transform hips, string[] names)
		{
			Transform[] found = new Transform[names.Length];
			Transform parent = hips;
			for (int i = 0; i < names.Length; i++)
			{
				found[i] = ((parent != null) ? parent.Find(names[i]) : null);
				if (found[i] == null)
				{
					return;
				}
				parent = found[i];
			}
			spine = found;
		}

		/// <summary>
		/// Leans the body from the waist toward a way, bending each of the spine's bones its share - the shoulders and
		/// arms going with it, so the arm is bent after
		/// </summary>
		/// <param name="degrees">How far it leans</param>
		/// <param name="toward">The way it leans, along the ground</param>
		public void Lean(float degrees, Vector3 toward)
		{
			toward.y = 0f;
			if (spine.Length == 0 || degrees <= 0f || toward.sqrMagnitude < 1e-6f)
			{
				return;
			}
			// Turning about this axis tips what points up toward the way it leans
			Vector3 axis = Vector3.Cross(Vector3.up, toward.normalized);
			for (int i = 0; i < spine.Length; i++)
			{
				spine[i].rotation = Quaternion.AngleAxis(degrees * LeanShares[i], axis) * spine[i].rotation;
			}
		}

		/// <summary>
		/// Notes how the spine, neck and head are turned against the character as it stands, before it kneels, so
		/// Straighten can hold them that way rather than bowed
		/// </summary>
		/// <param name="root">The character</param>
		public void NoteStanding(Transform root)
		{
			if (head == null || spine.Length == 0)
			{
				return;
			}
			Quaternion toCharacter = Quaternion.Inverse(root.rotation);
			spineStanding = new Quaternion[spine.Length];
			for (int i = 0; i < spine.Length; i++)
			{
				spineStanding[i] = toCharacter * spine[i].rotation;
			}
			neckStanding = toCharacter * neck.rotation;
			headStanding = toCharacter * head.rotation;
			standingNoted = true;
		}

		/// <summary>
		/// Straightens a kneeling character's bowed back and head part of the way to how it held them standing (see
		/// NoteStanding) - its back upright, facing a point, and its head looking at it - so it kneels upright rather than
		/// bowing over its knee
		/// </summary>
		/// <param name="root">The character</param>
		/// <param name="at">What it faces and looks at, like the other's eyes</param>
		/// <param name="weight">How far to straighten it, from 0 to 1</param>
		public void Straighten(Transform root, Vector3 at, float weight)
		{
			if (!standingNoted || weight <= 0f)
			{
				return;
			}
			// Facing the point stands in for the character's own facing as it stood
			Vector3 ahead = at - root.position;
			ahead.y = 0f;
			Quaternion facing = ((ahead.sqrMagnitude > 1e-4f) ? Quaternion.LookRotation(ahead.normalized, Vector3.up) : root.rotation);
			// Set from the hips up, since turning a bone turns every bone above it
			for (int i = 0; i < spine.Length; i++)
			{
				spine[i].rotation = Quaternion.Slerp(spine[i].rotation, facing * spineStanding[i], weight);
			}
			Vector3 look = at - head.position;
			Quaternion looking = ((look.sqrMagnitude > 1e-4f) ? Quaternion.LookRotation(look.normalized, Vector3.up) : facing);
			neck.rotation = Quaternion.Slerp(neck.rotation, looking * neckStanding, weight);
			head.rotation = Quaternion.Slerp(head.rotation, looking * headStanding, weight);
		}

		/// <summary>
		/// Finds the hand's four fingers' joints, each named the prefix, the finger and the joint's number from 1 at the
		/// knuckle, and lists every bone the arm turns
		/// </summary>
		/// <param name="prefix">What each finger joint's name starts with</param>
		/// <param name="names">The fingers' names, index finger first</param>
		private void FindFingers(string prefix, string[] names)
		{
			List<Transform> bones = new List<Transform>(spine) { Upper, Fore, Hand };
			if (head != null)
			{
				bones.Add(neck);
				bones.Add(head);
			}
			foreach (string name in names)
			{
				Transform[] joints = new Transform[Curls.Length];
				Transform parent = Hand;
				for (int i = 0; i < Curls.Length && parent != null; i++)
				{
					joints[i] = parent.Find(prefix + name + (i + 1));
					parent = joints[i];
				}
				if (joints[0] == null)
				{
					continue;
				}
				fingers.Add(joints);
				for (int i = 0; i < Curls.Length; i++)
				{
					if (joints[i] != null)
					{
						bones.Add(joints[i]);
					}
				}
			}
			touched = bones.ToArray();
			savedRotations = new Quaternion[touched.Length];
		}

		/// <summary>
		/// How long the upper arm is, from the shoulder to the elbow
		/// </summary>
		public float UpperLength => Vector3.Distance(Upper.position, Fore.position);

		/// <summary>
		/// How long the forearm is, from the elbow to the wrist
		/// </summary>
		public float ForeLength => Vector3.Distance(Fore.position, Hand.position);

		/// <summary>
		/// Saves each bone's rotation before the handshake turns it this frame, for PutBack
		/// </summary>
		public void Save()
		{
			for (int i = 0; i < touched.Length; i++)
			{
				savedRotations[i] = touched[i].localRotation;
			}
			applied = true;
		}

		/// <summary>
		/// Puts back each bone turned this frame, once it's been drawn, so a frame the animator skips doesn't turn them
		/// twice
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
		/// Reaches the wrist to a point, the elbow bending toward another, then turns the hand thumb up, straight along
		/// the forearm, and curls its fingers toward a side, around the forearm they hold - each part of the way
		/// </summary>
		/// <param name="elbow">Where the elbow bends toward</param>
		/// <param name="wrist">Where the wrist goes</param>
		/// <param name="palm">The way the palm faces, toward the forearm it holds</param>
		/// <param name="weight">How far to turn the bones, from 0 to 1</param>
		public void Reach(Vector3 elbow, Vector3 wrist, Vector3 palm, float weight)
		{
			Vector3 shoulder = Upper.position;
			float upper = UpperLength;
			float lower = ForeLength;
			Vector3 bend = ArmPose.Elbow(shoulder, wrist, upper, lower, elbow - (shoulder + wrist) * 0.5f);
			PoseBones.Turn(Upper, Fore.position - shoulder, bend - shoulder, weight);
			PoseBones.Turn(Fore, Hand.position - Fore.position, wrist - Fore.position, weight);
			Vector3 along = Hand.position - Fore.position;
			if (along.sqrMagnitude < 1e-6f)
			{
				return;
			}
			along.Normalize();
			TurnThumbUp(along, weight);
			Transform[] middle = ((fingers.Count > 1) ? fingers[1] : null);
			if (middle != null)
			{
				PoseBones.Turn(Hand, middle[0].position - Hand.position, along, weight);
			}
			Curl(along, palm, weight);
		}

		/// <summary>
		/// Turns the forearm about itself until the hand's index finger lies above its little finger, which has the
		/// thumb up and the palm facing in, as a hand held out to shake does
		/// </summary>
		/// <param name="along">The way the forearm points</param>
		/// <param name="weight">How far to turn it, from 0 to 1</param>
		private void TurnThumbUp(Vector3 along, float weight)
		{
			if (fingers.Count < 2)
			{
				return;
			}
			Vector3 across = Vector3.ProjectOnPlane(fingers[fingers.Count - 1][0].position - fingers[0][0].position, along);
			Vector3 down = Vector3.ProjectOnPlane(Vector3.down, along);
			if (across.sqrMagnitude < 1e-8f || down.sqrMagnitude < 1e-8f)
			{
				return;
			}
			float twist = Vector3.SignedAngle(across, down, along);
			Fore.rotation = Quaternion.AngleAxis(twist * weight, along) * Fore.rotation;
		}

		/// <summary>
		/// Curls each finger toward the palm, joint by joint about the same axis, so the hand closes around the forearm
		/// it holds, the fingertips coming back around it
		/// </summary>
		/// <param name="along">The way the hand points</param>
		/// <param name="palm">The way the palm faces</param>
		/// <param name="weight">How far to curl them, from 0 to 1</param>
		private void Curl(Vector3 along, Vector3 palm, float weight)
		{
			Vector3 axis = Vector3.Cross(along, palm);
			if (axis.sqrMagnitude < 1e-8f)
			{
				return;
			}
			axis.Normalize();
			foreach (Transform[] joints in fingers)
			{
				for (int i = 0; i < Curls.Length; i++)
				{
					if (joints[i] != null)
					{
						// Turning about the cross of the way the finger points and the palm by a positive angle turns it toward
						// the palm
						joints[i].rotation = Quaternion.AngleAxis(Curls[i] * weight, axis) * joints[i].rotation;
					}
				}
			}
		}
	}
}
