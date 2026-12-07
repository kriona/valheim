using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Dvergr sitting in a chair, faked by bending its bones, since the Dvergr's animations have no sitting - held on
	/// the chair's seat with its AI paused and its animator kept standing still on the ground, and each frame, after the
	/// animator has posed it standing, its hips dropped onto the seat, its thighs bent out in front of it and its shins
	/// hanging down, with its bones put back at the end of the frame. A Dvergr with a weapon in hand - a rogue's
	/// crossbow or a mage's staff - slings it on its back while it sits, and rests its hands on its thighs
	/// </summary>
	/// <remarks>
	/// The bones are turned toward directions worked out from the Dvergr's own up and forward, so the pose doesn't
	/// depend on how the Dvergr's skeleton lays out each bone's axes, and the weapon is laid across the back by its
	/// own length and width, read from its biggest mesh. Only the client that seats it poses it, so for now it's for trying the
	/// pose out (see DvergrSitCommand)
	/// </remarks>
	internal class DvergrSitPose : MonoBehaviour
	{
		/// <summary>
		/// How high above the seat the hips sit, and how far back from it, in meters at the Dvergr's own size
		/// </summary>
		internal const float DefaultLift = 0.55f;
		internal const float DefaultBack = -0.04f;

		/// <summary>
		/// How far the thighs point down from level, the shins forward from straight down and the feet down from level,
		/// and how far the knees spread apart, each as a share of the way along
		/// </summary>
		private const float ThighDrop = 0.12f;
		private const float ShinReach = 0.12f;
		private const float FootDrop = 0.25f;
		private const float KneeSpread = 0.12f;

		/// <summary>
		/// Where a wrist rests on its thigh - how far along it from the hip to the knee, as a share of its length, and how
		/// far above the thigh bone, in meters at the Dvergr's own size
		/// </summary>
		private const float WristAlong = 0.5f;
		private const float WristAbove = 0.18f;

		/// <summary>
		/// Which way the elbows bend, as shares of the Dvergr's back and outward, and how far down from level the fingers
		/// point along the thigh, as a share of the way along
		/// </summary>
		private const float ElbowBack = 1f;
		private const float ElbowOut = 0.6f;
		private const float FingerDrop = 0.1f;

		/// <summary>
		/// How far the weapon on the back leans toward the right shoulder from straight up, as a share of the way along,
		/// and how far behind the upper spine its middle lies, in meters at the Dvergr's own size
		/// </summary>
		private const float SlingLean = 0.45f;
		private const float SlingGap = 0.22f;

		/// <summary>
		/// The start of the name of what an item hangs on one of the Dvergr's bones, like its weapon on its hand
		/// </summary>
		private const string BoneAttachPrefix = "attach_";

		/// <summary>
		/// The animator's movement and ground parameters, kept still while it sits
		/// </summary>
		private static readonly int ForwardSpeedHash = ZSyncAnimation.GetHash("forward_speed");
		private static readonly int SidewaySpeedHash = ZSyncAnimation.GetHash("sideway_speed");
		private static readonly int TurnSpeedHash = ZSyncAnimation.GetHash("turn_speed");
		private static readonly int InWaterHash = ZSyncAnimation.GetHash("inWater");
		private static readonly int OnGroundHash = ZSyncAnimation.GetHash("onGround");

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
		/// The bones it bends - the hips, each leg's thigh, shin, foot and front of the foot, and each arm's upper arm,
		/// forearm and hand, left then right - and the upper spine the weapon is slung from
		/// </summary>
		private Transform hip;
		private Transform chest;
		private readonly Transform[] thighs = new Transform[2];
		private readonly Transform[] shins = new Transform[2];
		private readonly Transform[] feet = new Transform[2];
		private readonly Transform[] fronts = new Transform[2];
		private readonly Transform[] arms = new Transform[2];
		private readonly Transform[] foreArms = new Transform[2];
		private readonly Transform[] hands = new Transform[2];

		/// <summary>
		/// Each hand's first bones of its middle, index and little fingers, which tell which way it points and faces, or
		/// null where the hand has none
		/// </summary>
		private readonly Transform[] middleFingers = new Transform[2];
		private readonly Transform[] indexFingers = new Transform[2];
		private readonly Transform[] littleFingers = new Transform[2];

		/// <summary>
		/// The weapon slung on the back while it sits, or null, and where it hung on the hand to put it back
		/// </summary>
		private Transform slung;
		private Transform slungFrom;
		private Vector3 slungPosition;
		private Quaternion slungRotation;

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
			pose.Hold();
			if (pose.slung == null)
			{
				pose.Sling();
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
		/// Finds the Dvergr skeleton's hips, legs, upper spine and arms, and pauses its AI
		/// </summary>
		/// <param name="dvergr">The Dvergr</param>
		/// <returns>False when the skeleton has no hips, legs or arms by the Dvergr's names</returns>
		private bool FindBones(Character dvergr)
		{
			character = dvergr;
			Animator animator = dvergr.GetComponentInChildren<Animator>();
			hip = ((animator != null) ? Utils.FindChild(animator.transform, "hip") : null);
			chest = ((hip != null) ? Utils.FindChild(hip, "spine3") : null);
			if (chest == null)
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
				Transform shoulder = chest.Find(sides[i] + ".shoulder");
				arms[i] = ((shoulder != null) ? shoulder.Find(sides[i] + ".upperarm") : null);
				foreArms[i] = ((arms[i] != null) ? arms[i].Find(sides[i] + ".lowerarm") : null);
				hands[i] = ((foreArms[i] != null) ? foreArms[i].Find(sides[i] + ".hand") : null);
				if (fronts[i] == null || hands[i] == null)
				{
					return(false);
				}
				middleFingers[i] = hands[i].Find(sides[i] + ".middle1");
				indexFingers[i] = hands[i].Find(sides[i] + ".index1");
				littleFingers[i] = hands[i].Find(sides[i] + ".little1");
			}
			touched = new[] { thighs[0], shins[0], feet[0], thighs[1], shins[1], feet[1], arms[0], foreArms[0], hands[0], arms[1], foreArms[1], hands[1] };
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
		/// Slings what hangs on the Dvergr's right hand, a rogue's crossbow or a mage's staff, across its back - its length
		/// leaning from straight up toward the right shoulder and its width flat across the back, its middle SlingGap
		/// behind the upper spine, which it then moves with
		/// </summary>
		private void Sling()
		{
			Transform hand = hands[1];
			Transform held = null;
			MeshFilter mesh = null;
			foreach (Transform child in hand)
			{
				if (child.name.StartsWith(BoneAttachPrefix))
				{
					mesh = BiggestMesh(child);
					if (mesh != null)
					{
						held = child;
						break;
					}
				}
			}
			if (held == null)
			{
				return;
			}
			Bounds bounds = mesh.sharedMesh.bounds;
			Transform meshAt = mesh.transform;
			// The mesh's axes in the world, as long as the mesh is along each, longest first
			Vector3[] axes = { meshAt.TransformVector(new Vector3(bounds.size.x, 0f, 0f)), meshAt.TransformVector(new Vector3(0f, bounds.size.y, 0f)), meshAt.TransformVector(new Vector3(0f, 0f, bounds.size.z)) };
			System.Array.Sort(axes, (Vector3 a, Vector3 b) => b.sqrMagnitude.CompareTo(a.sqrMagnitude));
			Transform root = character.transform;
			Vector3 along = (root.up + root.right * SlingLean).normalized;
			Vector3 across = Vector3.Cross(root.forward, along).normalized;
			Quaternion lengthwise = Quaternion.FromToRotation(axes[0], along);
			Vector3 width = Vector3.ProjectOnPlane(lengthwise * axes[1], along);
			Quaternion flat = ((width.sqrMagnitude > 0.0001f) ? Quaternion.FromToRotation(width, across) : Quaternion.identity);
			slung = held;
			slungFrom = hand;
			slungPosition = held.localPosition;
			slungRotation = held.localRotation;
			held.rotation = flat * lengthwise * held.rotation;
			Vector3 middle = meshAt.TransformPoint(bounds.center);
			Vector3 target = chest.position - root.forward * (SlingGap * root.lossyScale.y);
			held.position += target - middle;
			held.SetParent(chest, true);
		}

		/// <summary>
		/// Finds the biggest shown mesh in what hangs on a bone - the weapon itself, rather than a part beside it like
		/// the support staff's hull, or a hidden one like the crossbow's cube
		/// </summary>
		/// <param name="item">What hangs on the bone</param>
		/// <returns>The mesh, or null when it has none</returns>
		private static MeshFilter BiggestMesh(Transform item)
		{
			MeshFilter biggest = null;
			float most = 0f;
			foreach (MeshFilter mesh in item.GetComponentsInChildren<MeshFilter>())
			{
				if (mesh.sharedMesh == null)
				{
					continue;
				}
				float size = mesh.transform.TransformVector(mesh.sharedMesh.bounds.size).sqrMagnitude;
				if (size > most)
				{
					most = size;
					biggest = mesh;
				}
			}
			return(biggest);
		}

		/// <summary>
		/// Puts what was slung on the back back in the Dvergr's hand, as it hung there
		/// </summary>
		private void Unsling()
		{
			if (slung == null || slungFrom == null)
			{
				return;
			}
			slung.SetParent(slungFrom, false);
			slung.localPosition = slungPosition;
			slung.localRotation = slungRotation;
			slung = null;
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
		/// Keeps the Dvergr's animator standing still on the ground, after its physics has set it this frame, so it plays
		/// no walking, swimming or falling under the sitting pose
		/// </summary>
		private void Update()
		{
			if (character == null)
			{
				return;
			}
			character.m_lastGroundTouch = 0f;
			ZSyncAnimation zanim = character.m_zanim;
			if (zanim == null)
			{
				return;
			}
			zanim.SetFloat(ForwardSpeedHash, 0f);
			zanim.SetFloat(SidewaySpeedHash, 0f);
			zanim.SetFloat(TurnSpeedHash, 0f);
			zanim.SetBool(InWaterHash, false);
			zanim.SetBool(OnGroundHash, true);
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
				// With nothing in hand, the hands rest on the thighs, now they're bent
				if (slung != null)
				{
					RestHand(i, side, up, forward, right, size);
				}
			}
		}

		/// <summary>
		/// Rests a hand on its thigh - the arm reaching its wrist to a point on top of the thigh, its elbow bending back
		/// and out, and the hand turned palm down with its fingers along the thigh and its thumb inward
		/// </summary>
		/// <param name="i">The side, 0 for the left and 1 for the right</param>
		/// <param name="side">-1 for the left, 1 for the right</param>
		/// <param name="up">The Dvergr's up</param>
		/// <param name="forward">Its forward</param>
		/// <param name="right">Its right</param>
		/// <param name="size">Its size</param>
		private void RestHand(int i, float side, Vector3 up, Vector3 forward, Vector3 right, float size)
		{
			Vector3 wrist = Vector3.Lerp(thighs[i].position, shins[i].position, WristAlong) + up * (WristAbove * size);
			Vector3 shoulder = arms[i].position;
			float upper = Vector3.Distance(shoulder, foreArms[i].position);
			float lower = Vector3.Distance(foreArms[i].position, hands[i].position);
			Vector3 elbow = ArmPose.Elbow(shoulder, wrist, upper, lower, -forward * ElbowBack + right * (side * ElbowOut));
			Turn(arms[i], foreArms[i], elbow - shoulder);
			Turn(foreArms[i], hands[i], wrist - elbow);
			if (middleFingers[i] == null || indexFingers[i] == null || littleFingers[i] == null)
			{
				return;
			}
			Vector3 along = (forward - up * FingerDrop).normalized;
			Turn(hands[i], middleFingers[i], along);
			// The little finger lies outward of the index finger, which turns the palm down
			Vector3 across = Vector3.ProjectOnPlane(littleFingers[i].position - indexFingers[i].position, along);
			Vector3 outward = Vector3.ProjectOnPlane(right * side, along);
			if (across.sqrMagnitude > 0.000001f && outward.sqrMagnitude > 0.000001f)
			{
				hands[i].rotation = Quaternion.AngleAxis(Vector3.SignedAngle(across, outward, along), along) * hands[i].rotation;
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
				PutBonesBack();
			}
		}

		/// <summary>
		/// Puts back the bones bent this frame, when they were
		/// </summary>
		private void PutBonesBack()
		{
			if (!applied || touched == null)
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
			if (hip != null)
			{
				hip.localPosition = savedHip;
			}
		}

		/// <summary>
		/// Puts the bones and what was slung on the back back, and lets the Dvergr move and think again
		/// </summary>
		private void OnDestroy()
		{
			PutBonesBack();
			Unsling();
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
