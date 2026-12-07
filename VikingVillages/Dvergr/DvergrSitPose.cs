using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Dvergr sitting in a chair, faked by bending its bones, since the Dvergr's animations have no sitting - held on
	/// the chair's seat with its AI paused, and each frame, after the animator has posed it standing, its hips dropped
	/// onto the seat, its thighs bent out in front of it and its shins hanging down, with its bones put back at the end
	/// of the frame
	/// </summary>
	/// <remarks>
	/// The bones are turned toward directions worked out from the Dvergr's own up and forward, so the pose doesn't
	/// depend on how the Dvergr's skeleton lays out each bone's axes. Only the client that seats it poses it, so for now
	/// it's for trying the pose out (see DvergrSitCommand)
	/// </remarks>
	internal class DvergrSitPose : MonoBehaviour
	{
		/// <summary>
		/// How high above the seat the hips sit, and how far back from it, in meters at the Dvergr's own size
		/// </summary>
		internal const float DefaultLift = 0.12f;
		internal const float DefaultBack = 0.05f;

		/// <summary>
		/// How far the thighs point down from level, the shins forward from straight down and the feet down from level,
		/// and how far the knees spread apart, each as a share of the way along
		/// </summary>
		private const float ThighDrop = 0.12f;
		private const float ShinReach = 0.12f;
		private const float FootDrop = 0.25f;
		private const float KneeSpread = 0.12f;

		/// <summary>
		/// The chair's seat, and how high above it and how far back from it the hips sit
		/// </summary>
		private Transform seat;
		private float lift = DefaultLift;
		private float back = DefaultBack;

		/// <summary>
		/// The Dvergr, its AI, paused while it sits, and its body, held still
		/// </summary>
		private Character character;
		private BaseAI ai;
		private Rigidbody body;

		/// <summary>
		/// The bones it bends - the hips, and each leg's thigh, shin, foot and front of the foot, left then right
		/// </summary>
		private Transform hip;
		private readonly Transform[] thighs = new Transform[2];
		private readonly Transform[] shins = new Transform[2];
		private readonly Transform[] feet = new Transform[2];
		private readonly Transform[] fronts = new Transform[2];

		/// <summary>
		/// Each bent bone's local rotation, and the hips' local position, before they were bent this frame, and whether
		/// they were bent and need putting back
		/// </summary>
		private Transform[] touched;
		private Quaternion[] savedRotations;
		private Vector3 savedHip;
		private bool applied;

		/// <summary>
		/// Seats a Dvergr in a chair, or moves it to another, taking over its ZDO so where it sits is sent to the others
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <param name="chair">The chair</param>
		/// <param name="lift">How high above the seat its hips sit, in meters at its own size</param>
		/// <param name="back">How far back from the seat its hips sit, in meters at its own size</param>
		/// <returns>False when its skeleton isn't a Dvergr's</returns>
		internal static bool Sit(Character character, Chair chair, float lift, float back)
		{
			DvergrSitPose pose = character.GetComponent<DvergrSitPose>();
			if (pose == null)
			{
				pose = character.gameObject.AddComponent<DvergrSitPose>();
				if (!pose.FindBones(character))
				{
					Object.Destroy(pose);
					return(false);
				}
			}
			pose.seat = ((chair.m_attachPoint != null) ? chair.m_attachPoint : chair.transform);
			pose.lift = lift;
			pose.back = back;
			if (character.m_nview != null && character.m_nview.IsValid())
			{
				character.m_nview.ClaimOwnership();
			}
			return(true);
		}

		/// <summary>
		/// Stands a Dvergr up out of its chair
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <returns>False when it wasn't sitting</returns>
		internal static bool StandUp(Character character)
		{
			DvergrSitPose pose = character.GetComponent<DvergrSitPose>();
			if (pose == null)
			{
				return(false);
			}
			Object.Destroy(pose);
			return(true);
		}

		/// <summary>
		/// Finds the Dvergr skeleton's hips and legs, and pauses its AI
		/// </summary>
		/// <param name="dvergr">The Dvergr</param>
		/// <returns>False when the skeleton has no hips or legs by the Dvergr's names</returns>
		private bool FindBones(Character dvergr)
		{
			character = dvergr;
			Animator animator = dvergr.GetComponentInChildren<Animator>();
			hip = ((animator != null) ? Utils.FindChild(animator.transform, "hip") : null);
			if (hip == null)
			{
				return(false);
			}
			string[] sides = { "l", "r" };
			for (int i = 0; i < 2; i++)
			{
				thighs[i] = hip.Find(sides[i] + ".upperleg");
				shins[i] = ((thighs[i] != null) ? thighs[i].Find(sides[i] + ".lowerleg") : null);
				feet[i] = ((shins[i] != null) ? shins[i].Find(sides[i] + ".foot") : null);
				fronts[i] = ((feet[i] != null) ? feet[i].Find(sides[i] + ".footfront") : null);
				if (fronts[i] == null)
				{
					return(false);
				}
			}
			touched = new[] { thighs[0], shins[0], feet[0], thighs[1], shins[1], feet[1] };
			savedRotations = new Quaternion[touched.Length];
			ai = dvergr.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.StopMoving();
				ai.enabled = false;
			}
			body = dvergr.GetComponent<Rigidbody>();
			if (body != null)
			{
				body.linearVelocity = Vector3.zero;
				body.isKinematic = true;
			}
			return(true);
		}

		/// <summary>
		/// Starts putting the bones back at the end of each frame
		/// </summary>
		private void Start()
		{
			StartCoroutine(PutBack());
		}

		/// <summary>
		/// Holds the Dvergr on the seat, facing the way the chair does
		/// </summary>
		private void FixedUpdate()
		{
			Hold();
		}

		/// <summary>
		/// Holds the Dvergr on the seat, then bends it into a sitting pose over what the animator gave its bones this
		/// frame - standing it up when its chair is gone or it's died
		/// </summary>
		private void LateUpdate()
		{
			if (seat == null || character == null || character.IsDead())
			{
				Destroy(this);
				return;
			}
			Hold();
			for (int i = 0; i < touched.Length; i++)
			{
				savedRotations[i] = touched[i].localRotation;
			}
			savedHip = hip.localPosition;
			applied = true;
			Transform root = character.transform;
			Vector3 up = root.up;
			Vector3 forward = root.forward;
			Vector3 right = root.right;
			float size = root.lossyScale.y;
			hip.position = root.position + up * (lift * size) - forward * (back * size);
			for (int i = 0; i < 2; i++)
			{
				float side = ((i == 0) ? -1f : 1f);
				Turn(thighs[i], shins[i], (forward - up * ThighDrop + right * (side * KneeSpread)).normalized);
				Turn(shins[i], feet[i], (-up + forward * ShinReach).normalized);
				Turn(feet[i], fronts[i], (forward - up * FootDrop).normalized);
			}
		}

		/// <summary>
		/// Turns a bone so its child lies the given way from it, keeping the rest of how it's turned
		/// </summary>
		/// <param name="bone">The bone</param>
		/// <param name="child">The child it points at</param>
		/// <param name="direction">The way the child should lie from it, in the world</param>
		private static void Turn(Transform bone, Transform child, Vector3 direction)
		{
			Vector3 now = child.position - bone.position;
			if (now.sqrMagnitude < 0.0001f)
			{
				return;
			}
			bone.rotation = Quaternion.FromToRotation(now, direction) * bone.rotation;
		}

		/// <summary>
		/// Holds the Dvergr on the seat, still, facing the way the chair does
		/// </summary>
		private void Hold()
		{
			if (seat == null || character == null)
			{
				return;
			}
			Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(seat.forward, Vector3.up).normalized, Vector3.up);
			character.transform.SetPositionAndRotation(seat.position, facing);
			if (body != null)
			{
				body.position = seat.position;
				body.rotation = facing;
				body.linearVelocity = Vector3.zero;
			}
		}

		/// <summary>
		/// Puts the bones bent this frame back at the end of each frame, once it's been drawn, so a frame the animator
		/// skips doesn't bend them twice
		/// </summary>
		/// <returns>The coroutine's steps</returns>
		private System.Collections.IEnumerator PutBack()
		{
			WaitForEndOfFrame wait = new WaitForEndOfFrame();
			while (true)
			{
				yield return wait;
				if (!applied)
				{
					continue;
				}
				applied = false;
				for (int i = 0; i < touched.Length; i++)
				{
					touched[i].localRotation = savedRotations[i];
				}
				hip.localPosition = savedHip;
			}
		}

		/// <summary>
		/// Puts the bones back and lets the Dvergr move and think again
		/// </summary>
		private void OnDestroy()
		{
			if (applied && touched != null)
			{
				for (int i = 0; i < touched.Length; i++)
				{
					if (touched[i] != null)
					{
						touched[i].localRotation = savedRotations[i];
					}
				}
				if (hip != null)
				{
					hip.localPosition = savedHip;
				}
			}
			if (ai != null)
			{
				ai.enabled = true;
			}
			if (body != null)
			{
				body.isKinematic = false;
			}
		}
	}
}
