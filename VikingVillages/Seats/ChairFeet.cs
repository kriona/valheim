using System.Collections;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the feet of a player or a PC or NPC viking sitting in a Dvergr chair or stool on the floor. The game's Dvergr
	/// chair and stool, which a building mod can make seats, are lower than the player's chair pose is made for, so a
	/// foot that would sink through the floor is raised onto it and set flat, the knee bending up to make room (see
	/// LegPose). Every other seat is left to the game's pose
	/// </summary>
	/// <remarks>
	/// Every client that draws the character bends its legs once the animator has posed it, and puts them back at the end
	/// of the frame. It turns itself off on a skeleton without the player's legs, like a dvergr viking's
	/// </remarks>
	[DefaultExecutionOrder(10000)]
	internal class ChairFeet : MonoBehaviour
	{
		/// <summary>
		/// The player's animator bool for sitting in a chair
		/// </summary>
		private static readonly int ChairHash = ZSyncAnimation.GetHash("attach_chair");

		/// <summary>
		/// How high the ankles and the toes rest above the floor, in meters at the character's own size
		/// </summary>
		private const float AnkleHeight = 0.1f;
		private const float ToeHeight = 0.03f;

		/// <summary>
		/// How far the knees spread apart as they rise, as a share of the way along
		/// </summary>
		private const float KneeSpread = 0.1f;

		/// <summary>
		/// The layers the floor under the feet is looked for on, and the hits of a look
		/// </summary>
		private static int floorMask;
		private static readonly RaycastHit[] floorHits = new RaycastHit[16];

		/// <summary>
		/// The Dvergr chair and stool, the only seats it acts in - the game's own, which a building mod can make
		/// buildable and seats
		/// </summary>
		private static readonly int[] DvergrSeats = { "dvergrprops_chair".GetStableHashCode(), "dvergrprops_stool".GetStableHashCode() };

		/// <summary>
		/// How far from a chair's seat the character is when it sits in it, at most, in meters
		/// </summary>
		private const float SeatReach = 0.5f;

		/// <summary>
		/// The layers chairs are looked for on, and the colliders found
		/// </summary>
		private static int chairMask;
		private static readonly Collider[] chairHits = new Collider[32];

		/// <summary>
		/// Whether the chair it sits in has been found since it sat down, and whether it's a Dvergr chair or stool
		/// </summary>
		private bool seatFound;
		private bool onDvergrSeat;

		private Animator animator;

		/// <summary>
		/// Each leg's thigh, shin, foot and toes, left then right
		/// </summary>
		private readonly Transform[] thighs = new Transform[2];
		private readonly Transform[] shins = new Transform[2];
		private readonly Transform[] feet = new Transform[2];
		private readonly Transform[] toes = new Transform[2];

		/// <summary>
		/// The bones it bends, their local rotations before they were bent this frame, and whether they were bent and
		/// need putting back
		/// </summary>
		private Transform[] touched;
		private Quaternion[] savedRotations;
		private bool applied;

		/// <summary>
		/// Gives a player or a viking prefab its chair feet, when it doesn't have them yet
		/// </summary>
		/// <param name="target">The player or the prefab</param>
		public static void AddTo(GameObject target)
		{
			if (target != null && target.GetComponent<ChairFeet>() == null)
			{
				target.AddComponent<ChairFeet>();
			}
		}

		/// <summary>
		/// Finds the leg bones and starts putting them back at the end of each frame, or turns itself off on a dedicated
		/// server or a skeleton without the player's legs
		/// </summary>
		private void Start()
		{
			Character character = GetComponent<Character>();
			animator = ((character != null) ? character.m_animator : null);
			if ((ZNet.instance != null && ZNet.instance.IsDedicated()) || animator == null || !FindBones())
			{
				enabled = false;
				return;
			}
			StartCoroutine(PutBack());
		}

		/// <summary>
		/// Finds each leg's thigh, shin, foot and toes by the player skeleton's names
		/// </summary>
		/// <returns>False when any is missing</returns>
		private bool FindBones()
		{
			Transform hips = Utils.FindChild(animator.transform, "Hips");
			if (hips == null)
			{
				return(false);
			}
			string[] sides = { "Left", "Right" };
			for (int i = 0; i < 2; i++)
			{
				thighs[i] = hips.Find(sides[i] + "UpLeg");
				shins[i] = ((thighs[i] != null) ? thighs[i].Find(sides[i] + "Leg") : null);
				feet[i] = ((shins[i] != null) ? shins[i].Find(sides[i] + "Foot") : null);
				toes[i] = ((feet[i] != null) ? feet[i].Find(sides[i] + "ToeBase") : null);
				if (toes[i] == null)
				{
					return(false);
				}
			}
			touched = new[] { thighs[0], shins[0], feet[0], thighs[1], shins[1], feet[1] };
			savedRotations = new Quaternion[touched.Length];
			return(true);
		}

		/// <summary>
		/// Rests each foot of a character sitting in a chair on the floor where the animator has it sinking through
		/// </summary>
		private void LateUpdate()
		{
			if (!animator.GetBool(ChairHash))
			{
				seatFound = false;
				return;
			}
			// Looked for until it's found, since another client can see the pose start before the character reaches
			// the seat
			if (!seatFound)
			{
				Chair chair = ChairAt(transform.position);
				seatFound = (chair != null);
				onDvergrSeat = (seatFound && IsDvergrSeat(chair.transform));
			}
			if (!onDvergrSeat)
			{
				return;
			}
			for (int i = 0; i < touched.Length; i++)
			{
				savedRotations[i] = touched[i].localRotation;
			}
			applied = true;
			Transform root = transform;
			float size = root.lossyScale.y;
			for (int i = 0; i < 2; i++)
			{
				RestFoot(i, ((i == 0) ? -1f : 1f), root.up, root.forward, root.right, size);
			}
		}

		/// <summary>
		/// Finds the chair whose seat someone at a spot sits in - the one with its seat nearest, within SeatReach
		/// </summary>
		/// <param name="at">Where they are</param>
		/// <returns>The chair, or null when there's none</returns>
		private static Chair ChairAt(Vector3 at)
		{
			if (chairMask == 0)
			{
				chairMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			int count = Physics.OverlapSphereNonAlloc(at, SeatReach * 2f, chairHits, chairMask, QueryTriggerInteraction.Collide);
			Chair best = null;
			float nearest = SeatReach;
			for (int i = 0; i < count; i++)
			{
				Chair chair = chairHits[i].GetComponentInParent<Chair>();
				if (chair == null)
				{
					continue;
				}
				Transform seat = ((chair.m_attachPoint != null) ? chair.m_attachPoint : chair.transform);
				float distance = Vector3.Distance(seat.position, at);
				if (distance < nearest)
				{
					nearest = distance;
					best = chair;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether a seat is part of a Dvergr chair or stool
		/// </summary>
		/// <param name="seat">The seat, or any part of its piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsDvergrSeat(Transform seat)
		{
			ZNetView view = ((seat != null) ? seat.GetComponentInParent<ZNetView>() : null);
			if (view == null)
			{
				return(false);
			}
			int prefab = ((view.IsValid()) ? view.GetZDO().GetPrefab() : Utils.GetPrefabName(view.gameObject).GetStableHashCode());
			return(System.Array.IndexOf(DvergrSeats, prefab) >= 0);
		}

		/// <summary>
		/// Rests a foot flat on the floor when it hangs lower than the floor lets it, bending the knee up and forward to
		/// make room (see LegPose)
		/// </summary>
		/// <param name="i">The side, 0 for the left and 1 for the right</param>
		/// <param name="side">-1 for the left, 1 for the right</param>
		/// <param name="up">The character's up</param>
		/// <param name="forward">Its forward</param>
		/// <param name="right">Its right</param>
		/// <param name="size">Its size</param>
		private void RestFoot(int i, float side, Vector3 up, Vector3 forward, Vector3 right, float size)
		{
			Vector3 ankle = feet[i].position;
			float above = AnkleHeight * size;
			Vector3 hip = thighs[i].position;
			float floor = FindFloor(ankle, hip.y, ankle.y - above, transform);
			if (float.IsNegativeInfinity(floor))
			{
				return;
			}
			Vector3 pole = forward + up + right * (side * KneeSpread);
			if (!LegPose.FootOnFloor(hip, shins[i].position, ankle, floor + above, pole, out Vector3 knee, out Vector3 rested))
			{
				return;
			}
			DvergrSheathe.Turn(thighs[i], shins[i], knee - hip);
			DvergrSheathe.Turn(shins[i], feet[i], rested - knee);
			DvergrSheathe.Turn(feet[i], toes[i], LegPose.FlatFoot(rested, toes[i].position, floor + ToeHeight * size, forward));
		}

		/// <summary>
		/// Finds the floor under a foot - the highest ground, piece or thing between two heights there, leaving out
		/// chairs, so a seat reaching out under the feet isn't taken for the floor, and the character itself
		/// </summary>
		/// <param name="at">Where the foot is</param>
		/// <param name="from">The height it's looked for below</param>
		/// <param name="to">The lowest height that counts</param>
		/// <param name="self">The character</param>
		/// <returns>The floor's height, or negative infinity when there's none between the two</returns>
		internal static float FindFloor(Vector3 at, float from, float to, Transform self)
		{
			if (from <= to)
			{
				return(float.NegativeInfinity);
			}
			if (floorMask == 0)
			{
				floorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
			}
			int count = Physics.RaycastNonAlloc(new Vector3(at.x, from, at.z), Vector3.down, floorHits, from - to, floorMask, QueryTriggerInteraction.Ignore);
			float floor = float.NegativeInfinity;
			for (int i = 0; i < count; i++)
			{
				Collider hit = floorHits[i].collider;
				if (hit.transform.IsChildOf(self) || hit.GetComponentInParent<Chair>() != null)
				{
					continue;
				}
				floor = Mathf.Max(floor, floorHits[i].point.y);
			}
			return(floor);
		}

		/// <summary>
		/// Puts the bones bent this frame back at the end of each frame, once it's been drawn, so a frame the animator
		/// skips doesn't bend them twice
		/// </summary>
		/// <returns>The coroutine's steps</returns>
		private IEnumerator PutBack()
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
		/// Puts the bones back when it's taken off, as when the mod is turned off
		/// </summary>
		private void OnDestroy()
		{
			PutBonesBack();
		}
	}
}
