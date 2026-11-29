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
		/// Every bone a pose turns, and its local rotation before it was turned this frame
		/// </summary>
		private Transform[] touched;
		private Quaternion[] savedRotations;

		/// <summary>
		/// Whether the bones were turned this frame and need putting back
		/// </summary>
		private bool applied;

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
			}
			List<Transform> touched = new List<Transform>(bones.Spine);
			foreach (Transform bone in new Transform[] { bones.Neck, bones.Head, bones.Jaw, bones.Shoulders[0], bones.Arms[0], bones.ForeArms[0], bones.Shoulders[1], bones.Arms[1], bones.ForeArms[1] })
			{
				if (bone != null)
				{
					touched.Add(bone);
				}
			}
			bones.touched = touched.ToArray();
			bones.savedRotations = new Quaternion[bones.touched.Length];
			return(bones);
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
		/// Nods, turns and tilts the head, shared between the neck and the head
		/// </summary>
		/// <param name="pitch">Degrees forward</param>
		/// <param name="yaw">Degrees to the right</param>
		/// <param name="roll">Degrees tilted to the right</param>
		public void TurnHead(float pitch, float yaw, float roll)
		{
			Vector3 up = Root.up;
			Vector3 right = Root.right;
			Vector3 forward = Root.forward;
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
			Quaternion bend = Quaternion.AngleAxis(-degrees / Spine.Length, Root.right);
			foreach (Transform bone in Spine)
			{
				bone.rotation = bend * bone.rotation;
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
