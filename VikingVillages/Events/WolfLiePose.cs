using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A wolf lying down, faked by bending its bones, since the wolf's animations have no lying - each frame, after the
	/// animator has posed it, its body lowered onto the ground, its forelegs reaching forward along the ground from
	/// elbows tucked under its chest, its hind legs folded under it with their paws forward beside its knees, and its
	/// tail laid out behind it, curling to one side, with its bones put back at the end of the frame. It eases down and
	/// back up over EaseTime
	/// </summary>
	/// <remarks>
	/// The bones are turned toward directions worked out from the wolf's own up and forward, as DvergrSitPose turns the
	/// Dvergr's, so the pose doesn't depend on how the skeleton lays out each bone's axes. Each paw keeps the way the
	/// animator turned it, flat on the ground as it stands, while its leg folds above it. The animator's idles still play
	/// over its head and neck. Whether a wolf lies is kept in its ZDO (see TravelerPets.LyingKey), and every client poses
	/// it from there (see TravelerPet)
	/// </remarks>
	internal class WolfLiePose : MonoBehaviour
	{
		/// <summary>
		/// How long the wolf takes to lie down or get up, in seconds
		/// </summary>
		private const float EaseTime = 0.6f;

		/// <summary>
		/// How long the wolf's thigh is, from its hip to its knee, in meters at a wolf's own size - what the pose's heights
		/// are measured against for a bigger wolf
		/// </summary>
		private const float ThighLength = 0.406f;

		/// <summary>
		/// How high above the ground its pelvis lies, its elbows, front paws, knees, hocks and hind paws rest, and the tip
		/// of its first tail bone lies, in meters at a wolf's own size
		/// </summary>
		internal const float PelvisHeight = 0.38f;
		private const float ElbowHeight = 0.1f;
		private const float HandHeight = 0.13f;
		private const float KneeHeight = 0.16f;
		private const float HockHeight = 0.08f;
		private const float FootHeight = 0.13f;
		private const float TailHeight = 0.12f;

		/// <summary>
		/// Which way each leg's bones reach along the ground, as shares of the wolf's forward or back and outward - the
		/// elbows back under the chest, the forelegs forward, the knees forward and out past the belly, the shins back
		/// and the hind feet forward beside the knees
		/// </summary>
		private const float ElbowOut = 0.15f;
		private const float ForearmOut = 0.1f;
		private const float KneeOut = 0.45f;
		private const float ShinOut = 0.35f;
		private const float FootOut = 0.25f;

		/// <summary>
		/// How far the tail's bones curl to the side past its first, each more than the last, as a share of the way back
		/// </summary>
		private const float TailCurl = 0.35f;

		/// <summary>
		/// The animator's movement parameters, kept still while it lies - in a class of their own, looked up the first
		/// time they're used, since looking them up calls the engine
		/// </summary>
		private static class Hashes
		{
			public static readonly int ForwardSpeed = ZSyncAnimation.GetHash("forward_speed");
			public static readonly int SidewaySpeed = ZSyncAnimation.GetHash("sideway_speed");
			public static readonly int TurnSpeed = ZSyncAnimation.GetHash("turn_speed");
		}

		/// <summary>
		/// Whether the wolf lies, or is getting up, and how far down it is, from 0 standing to 1 lying
		/// </summary>
		public bool Lying = true;
		private float weight;

		/// <summary>
		/// How high above the ground its pelvis lies, in meters at a wolf's own size
		/// </summary>
		internal float Height = PelvisHeight;

		/// <summary>
		/// Whether the wolf is held lying by the kri_vv_wolflie command (see WolfLieCommand), whatever its ZDO says, and its
		/// AI, paused while it's held
		/// </summary>
		internal bool Held;
		private BaseAI pausedAI;

		/// <summary>
		/// The wolf
		/// </summary>
		private Character character;

		/// <summary>
		/// The bones it bends - the pelvis, each foreleg's upper arm, forearm and paw, each hind leg's thigh, shin, hock
		/// and paw, left then right, and the tail's bones from the body out. The last tail bone turns with the one before
		/// it, as the leaf at its end stands off to one side of it
		/// </summary>
		private Transform pelvis;
		private readonly Transform[] upperArms = new Transform[2];
		private readonly Transform[] foreArms = new Transform[2];
		private readonly Transform[] hands = new Transform[2];
		private readonly Transform[] thighs = new Transform[2];
		private readonly Transform[] calves = new Transform[2];
		private readonly Transform[] hocks = new Transform[2];
		private readonly Transform[] feet = new Transform[2];
		private readonly Transform[] tail = new Transform[4];

		/// <summary>
		/// The way each paw was turned by the animator this frame, before its leg was bent, front then hind, left then right
		/// </summary>
		private readonly Quaternion[] paws = new Quaternion[4];

		/// <summary>
		/// Each bent bone's local rotation, and the pelvis' local position, before they were bent this frame, and whether
		/// they were bent and need putting back
		/// </summary>
		private Transform[] touched;
		private Quaternion[] savedRotations;
		private Vector3 savedPelvis;
		private bool applied;

		/// <summary>
		/// Lays a wolf down on this client, or keeps it down when it's lying or getting up already
		/// </summary>
		/// <param name="wolf">The wolf</param>
		/// <returns>Its pose, or null when its skeleton isn't a wolf's</returns>
		internal static WolfLiePose Lay(Character wolf)
		{
			WolfLiePose pose = wolf.GetComponent<WolfLiePose>();
			if (pose == null)
			{
				pose = wolf.gameObject.AddComponent<WolfLiePose>();
				if (!pose.FindBones(wolf))
				{
					Destroy(pose);
					return(null);
				}
			}
			pose.Lying = true;
			return(pose);
		}

		/// <summary>
		/// Lays a wolf down on this client and holds it there, its AI paused, whatever its ZDO says, for the kri_vv_wolflie
		/// command
		/// </summary>
		/// <param name="wolf">The wolf</param>
		/// <param name="height">How high above the ground its pelvis lies, in meters at a wolf's own size</param>
		/// <returns>Its pose, or null when its skeleton isn't a wolf's</returns>
		internal static WolfLiePose Hold(Character wolf, float height)
		{
			WolfLiePose pose = Lay(wolf);
			if (pose == null)
			{
				return(null);
			}
			pose.Held = true;
			pose.Height = height;
			BaseAI ai = wolf.GetBaseAI();
			if (ai != null && ai.enabled)
			{
				ai.StopMoving();
				ai.enabled = false;
				pose.pausedAI = ai;
			}
			return(pose);
		}

		/// <summary>
		/// Lets go of a wolf held lying by the kri_vv_wolflie command, getting it up unless its ZDO has it lying, and
		/// letting its AI run again
		/// </summary>
		/// <param name="wolf">The wolf</param>
		/// <returns>False when it wasn't held</returns>
		internal static bool Release(Character wolf)
		{
			WolfLiePose pose = wolf.GetComponent<WolfLiePose>();
			if (pose == null || !pose.Held)
			{
				return(false);
			}
			pose.Held = false;
			pose.Height = PelvisHeight;
			pose.Lying = false;
			pose.ResumeAI();
			return(true);
		}

		/// <summary>
		/// Lets the wolf's AI run again, when holding it paused it
		/// </summary>
		private void ResumeAI()
		{
			if (pausedAI != null)
			{
				pausedAI.enabled = true;
				pausedAI = null;
			}
		}

		/// <summary>
		/// Finds the wolf skeleton's pelvis, legs and tail
		/// </summary>
		/// <param name="wolf">The wolf</param>
		/// <returns>False when the skeleton has no pelvis, legs or tail by the wolf's names</returns>
		private bool FindBones(Character wolf)
		{
			character = wolf;
			Animator animator = wolf.GetComponentInChildren<Animator>();
			pelvis = ((animator != null) ? Utils.FindChild(animator.transform, "Pelvis") : null);
			Transform spine = ((pelvis != null) ? pelvis.Find("Spine") : null);
			Transform neck = ((spine != null) ? Utils.FindChild(spine, "Neck") : null);
			if (neck == null)
			{
				return(false);
			}
			string[] sides = { "L", "R" };
			for (int i = 0; i < 2; i++)
			{
				Transform clavicle = neck.Find(sides[i] + " Clavicle");
				upperArms[i] = ((clavicle != null) ? clavicle.Find(sides[i] + " UpperArm") : null);
				foreArms[i] = ((upperArms[i] != null) ? upperArms[i].Find(sides[i] + " Forearm") : null);
				hands[i] = ((foreArms[i] != null) ? foreArms[i].Find(sides[i] + " Hand") : null);
				thighs[i] = spine.Find(sides[i] + " Thigh");
				calves[i] = ((thighs[i] != null) ? thighs[i].Find(sides[i] + " Calf") : null);
				hocks[i] = ((calves[i] != null) ? calves[i].Find(sides[i] + " HorseLink") : null);
				feet[i] = ((hocks[i] != null) ? hocks[i].Find(sides[i] + " Foot") : null);
				if (hands[i] == null || feet[i] == null)
				{
					return(false);
				}
			}
			string[] tailNames = { "Tail", "Tail1", "Tail2", "Tail3" };
			Transform parent = spine;
			for (int i = 0; i < tailNames.Length; i++)
			{
				tail[i] = ((parent != null) ? parent.Find(tailNames[i]) : null);
				parent = tail[i];
			}
			if (tail[tail.Length - 1] == null)
			{
				return(false);
			}
			touched = new[] { upperArms[0], foreArms[0], hands[0], upperArms[1], foreArms[1], hands[1], thighs[0], calves[0], hocks[0], feet[0], thighs[1], calves[1], hocks[1], feet[1], tail[0], tail[1], tail[2] };
			savedRotations = new Quaternion[touched.Length];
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
		/// Keeps the wolf's animator standing still while it's down, so it plays no walking under the pose
		/// </summary>
		private void Update()
		{
			ZSyncAnimation zanim = ((character != null) ? character.m_zanim : null);
			if (zanim == null || !Lying)
			{
				return;
			}
			zanim.SetFloat(Hashes.ForwardSpeed, 0f);
			zanim.SetFloat(Hashes.SidewaySpeed, 0f);
			zanim.SetFloat(Hashes.TurnSpeed, 0f);
		}

		/// <summary>
		/// Eases the wolf down or up, then bends it toward lying over what the animator gave its bones this frame -
		/// taking the pose off once it's all the way up, or when it's died
		/// </summary>
		private void LateUpdate()
		{
			if (character == null || character.IsDead())
			{
				Destroy(this);
				return;
			}
			weight = Mathf.MoveTowards(weight, (Lying ? 1f : 0f), Time.deltaTime / EaseTime);
			if (weight <= 0f && !Lying)
			{
				Destroy(this);
				return;
			}
			float w = Mathf.SmoothStep(0f, 1f, weight);
			for (int i = 0; i < touched.Length; i++)
			{
				savedRotations[i] = touched[i].localRotation;
			}
			savedPelvis = pelvis.localPosition;
			applied = true;
			Transform root = character.transform;
			Vector3 up = root.up;
			Vector3 forward = root.forward;
			Vector3 right = root.right;
			Vector3 ground = root.position;
			float size = Vector3.Distance(thighs[0].position, calves[0].position) / ThighLength;
			float rise = Vector3.Dot(pelvis.position - ground, up);
			pelvis.position -= up * (Mathf.Max(0f, rise - Height * size) * w);
			for (int i = 0; i < 2; i++)
			{
				paws[i] = hands[i].rotation;
				paws[i + 2] = feet[i].rotation;
			}
			for (int i = 0; i < 2; i++)
			{
				float side = ((i == 0) ? -1f : 1f);
				Vector3 outward = right * side;
				Bend(upperArms[i], foreArms[i], Toward(upperArms[i], foreArms[i], ElbowHeight * size, (-forward + outward * ElbowOut).normalized, ground, up), w);
				Bend(foreArms[i], hands[i], Toward(foreArms[i], hands[i], HandHeight * size, (forward + outward * ForearmOut).normalized, ground, up), w);
				hands[i].rotation = Quaternion.Slerp(hands[i].rotation, paws[i], w);
				Bend(thighs[i], calves[i], Toward(thighs[i], calves[i], KneeHeight * size, (forward + outward * KneeOut).normalized, ground, up), w);
				Bend(calves[i], hocks[i], Toward(calves[i], hocks[i], HockHeight * size, (-forward + outward * ShinOut).normalized, ground, up), w);
				Bend(hocks[i], feet[i], Toward(hocks[i], feet[i], FootHeight * size, (forward + outward * FootOut).normalized, ground, up), w);
				feet[i].rotation = Quaternion.Slerp(feet[i].rotation, paws[i + 2], w);
			}
			Bend(tail[0], tail[1], Toward(tail[0], tail[1], TailHeight * size, -forward, ground, up), w);
			for (int i = 1; i < tail.Length - 1; i++)
			{
				// Tail1 toward Tail2, then Tail2 toward Tail3
				Bend(tail[i], tail[i + 1], (-forward + right * (TailCurl * i)).normalized, w);
			}
		}

		/// <summary>
		/// Works out the way a bone points so its child rests at a height above the ground, reaching the given way across
		/// it (see Reach)
		/// </summary>
		/// <param name="bone">The bone</param>
		/// <param name="child">The child it points at</param>
		/// <param name="height">How high above the ground the child rests, in meters</param>
		/// <param name="across">The way across the ground it reaches, level and of length 1</param>
		/// <param name="ground">A point on the ground</param>
		/// <param name="up">The wolf's up</param>
		/// <returns>The way, of length 1</returns>
		private static Vector3 Toward(Transform bone, Transform child, float height, Vector3 across, Vector3 ground, Vector3 up)
		{
			float rise = Vector3.Dot(bone.position - ground, up);
			return(Reach(rise, Vector3.Distance(bone.position, child.position), height, across, up));
		}

		/// <summary>
		/// Works out the way a bone of a length points from a joint at one height so its far end rests at another, reaching
		/// across the ground the rest of its length - straight down, or straight across, when the heights are farther
		/// apart than it's long
		/// </summary>
		/// <param name="rise">How high above the ground the joint is, in meters</param>
		/// <param name="length">How long the bone is, in meters</param>
		/// <param name="height">How high above the ground its far end rests, in meters</param>
		/// <param name="across">The way across the ground it reaches, level and of length 1</param>
		/// <param name="up">Which way is up</param>
		/// <returns>The way, of length 1</returns>
		internal static Vector3 Reach(float rise, float length, float height, Vector3 across, Vector3 up)
		{
			if (length <= 0.0001f)
			{
				return(across);
			}
			float drop = Mathf.Clamp(rise - height, -length, length);
			float flat = Mathf.Sqrt(Mathf.Max(0f, length * length - drop * drop));
			return(((across * flat) - (up * drop)) / length);
		}

		/// <summary>
		/// Turns a bone part of the way so its child lies the given way from it, keeping the rest of how it's turned
		/// </summary>
		/// <param name="bone">The bone</param>
		/// <param name="child">The child it points at</param>
		/// <param name="direction">The way the child should lie from it, in the world</param>
		/// <param name="weight">How far to turn it, from 0 not at all to 1 all the way</param>
		private static void Bend(Transform bone, Transform child, Vector3 direction, float weight)
		{
			Vector3 now = child.position - bone.position;
			if (now.sqrMagnitude < 0.0001f)
			{
				return;
			}
			bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, direction), weight) * bone.rotation;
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
			if (pelvis != null)
			{
				pelvis.localPosition = savedPelvis;
			}
		}

		/// <summary>
		/// Puts the bones back as the pose comes off, and lets the wolf's AI run again when holding it paused it
		/// </summary>
		private void OnDestroy()
		{
			PutBonesBack();
			ResumeAI();
		}
	}
}
