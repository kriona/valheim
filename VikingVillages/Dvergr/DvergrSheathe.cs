using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Dvergr's weapon - a rogue's crossbow or a mage's staff - slung on its back while it's inside a village or city
	/// and not fighting, or while it sits (see DvergrSitPose) or shakes hands (see HandshakePose), and drawn again the
	/// moment it's alerted or attacks, unless it sits or shakes hands. The Dvergr's animations have no sheathing, so what
	/// hangs on its right hand is moved onto its upper spine, and while it stands its arms are bent to hang at its sides,
	/// swinging as it walks, over what the animator gave them - as they are anywhere while it holds nothing, like a
	/// trader, whose walk would otherwise grip a crossbow
	/// </summary>
	/// <remarks>
	/// Every client works it out for itself from what every client sees - where the Dvergr stands, whether it's alerted
	/// (kept in its ZDO) and whether it's attacking (its animation) - so it's slung on every client alike. The weapon is
	/// laid across the back by its own length and width, read from its biggest mesh, and the arms bent toward directions
	/// worked out from the Dvergr's own up and forward, so neither depends on how the models lay out their axes. A
	/// Dvergr Viking carries its gear the way PC Vikings do, so it's left alone
	/// </remarks>
	internal class DvergrSheathe : MonoBehaviour
	{
		/// <summary>
		/// Holding the weapon one way from the console (see DvergrSheatheCommand) - by the rules, slung or drawn
		/// </summary>
		internal enum Hold
		{
			Rules,
			Slung,
			Drawn
		}

		/// <summary>
		/// The start of every Dvergr's prefab name
		/// </summary>
		internal const string DvergrPrefix = "Dverger";

		/// <summary>
		/// How often a Dvergr looks whether it's in a village or city, in seconds
		/// </summary>
		private const float PlaceCheck = 1f;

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
		/// How the empty arms hang - how far out to the side and forward the upper arms point from straight down, and
		/// how far forward the forearms do, each as a share of the way along
		/// </summary>
		private const float ArmOut = 0.12f;
		private const float ArmForward = 0.05f;
		private const float ForeArmForward = 0.3f;

		/// <summary>
		/// How the arms swing as it walks - how far forward and back at a run, as a share of the way along, and how many
		/// swings a meter
		/// </summary>
		private const float SwingMost = 0.45f;
		private const float SwingsPerMeter = 0.9f;

		/// <summary>
		/// How a hanging hand's fingers curl toward its palm at their first and second joints, and how far its thumb
		/// points forward and in toward the palm, each as a share of the way along
		/// </summary>
		private const float FingerCurl = 0.45f;
		private const float FingerTipCurl = 1f;
		private const float ThumbForward = 0.6f;
		private const float ThumbIn = 0.3f;

		/// <summary>
		/// The hand's fingers by their bones' names - the four fingers, then the thumb - each with 3 joints
		/// </summary>
		private static readonly string[] FingerNames = { "index", "middle", "ring", "little", "thumb" };
		private const int Joints = 3;
		private const int Thumb = 4;

		/// <summary>
		/// The animator's forward speed
		/// </summary>
		private static readonly int ForwardSpeedHash = ZSyncAnimation.GetHash("forward_speed");

		/// <summary>
		/// How the weapon is held from the console, and whether the Dvergr is sitting, which always slings it
		/// </summary>
		internal Hold Held = Hold.Rules;
		internal bool Seated;

		/// <summary>
		/// The Dvergr, its AI and animator, and what it's seen holding
		/// </summary>
		private Humanoid humanoid;
		private BaseAI ai;
		private Animator animator;
		private VisEquipment gear;

		/// <summary>
		/// The bones it bends - each arm's upper arm, forearm and hand, left then right - and the upper spine the weapon
		/// is slung from, or null when the skeleton isn't a Dvergr's
		/// </summary>
		private Transform chest;
		private readonly Transform[] arms = new Transform[2];
		private readonly Transform[] foreArms = new Transform[2];
		private readonly Transform[] hands = new Transform[2];

		/// <summary>
		/// Each hand's finger joints, Joints to a finger in FingerNames' order, or null where the hand has none
		/// </summary>
		private readonly Transform[][] fingers = new Transform[2][];

		/// <summary>
		/// Whether the rules have the weapon slung this frame, which hangs the arms at the sides
		/// </summary>
		private bool sheathed;

		/// <summary>
		/// The weapon slung on the back, or null, and where it hung on the hand to put it back
		/// </summary>
		private Transform slung;
		private Transform slungFrom;
		private Vector3 slungPosition;
		private Quaternion slungRotation;

		/// <summary>
		/// The haze around a mage's staff, hidden while the staff is slung
		/// </summary>
		private readonly DvergrStaffHaze haze = new DvergrStaffHaze();

		/// <summary>
		/// When it last fought, whether it was in a village or city when last looked, and when to look again, in
		/// Time.time seconds
		/// </summary>
		private float lastFight = float.MinValue;
		private bool inPlace;
		private float nextPlaceCheck;

		/// <summary>
		/// The chair or ridden animal it's seated on on this client, ZDOID.None while it stands, and when to look again for
		/// one its ZDO names that isn't loaded, in Time.time seconds (see FollowSeat)
		/// </summary>
		private ZDOID seatShown = ZDOID.None;
		private float nextSeatLook;

		/// <summary>
		/// How far along its arms' swing it is, in swings
		/// </summary>
		private float swing;

		/// <summary>
		/// The arm, hand and finger bones it bends, each one's local rotation before it was bent this frame, and whether
		/// they were bent and need putting back
		/// </summary>
		private Transform[] touched;
		private Quaternion[] savedRotations;
		private bool applied;

		/// <summary>
		/// Gets whether a weapon is slung on the Dvergr's back now
		/// </summary>
		internal bool Slung => (slung != null);

		/// <summary>
		/// Whether its arms hang at its sides this frame (see DvergrSheatheRules.HangsArms)
		/// </summary>
		internal bool Hanging => sheathed;

		/// <summary>
		/// Checks whether a character is a Dvergr whose weapon is slung on its back by these rules - a Dvergr of the
		/// game's, rather than a Dvergr Viking
		/// </summary>
		/// <param name="character">The character</param>
		/// <returns>True when it is</returns>
		internal static bool IsFor(Character character)
		{
			return(character != null && Utils.GetPrefabName(character.gameObject).StartsWith(DvergrPrefix) && !VikingCore.IsDvergrViking(character));
		}

		/// <summary>
		/// Gets a Dvergr's sheathing, adding it when it has none
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <returns>Its sheathing, or null when its skeleton isn't a Dvergr's</returns>
		internal static DvergrSheathe Of(Character character)
		{
			DvergrSheathe sheathe = character.GetComponent<DvergrSheathe>();
			if (sheathe == null)
			{
				sheathe = character.gameObject.AddComponent<DvergrSheathe>();
			}
			return((sheathe.chest != null) ? sheathe : null);
		}

		/// <summary>
		/// Finds the Dvergr's arms and upper spine
		/// </summary>
		private void Awake()
		{
			humanoid = GetComponent<Humanoid>();
			ai = GetComponent<BaseAI>();
			animator = GetComponentInChildren<Animator>();
			gear = GetComponent<VisEquipment>();
			Transform spine = ((animator != null) ? FindArms(animator.transform, arms, foreArms, hands, fingers) : null);
			if (spine == null)
			{
				return;
			}
			chest = spine;
			List<Transform> bent = new List<Transform>();
			for (int i = 0; i < 2; i++)
			{
				bent.Add(arms[i]);
				bent.Add(foreArms[i]);
				bent.Add(hands[i]);
				for (int k = 0; k < fingers[i].Length; k++)
				{
					// The last joint has no bone past it to point, so it keeps its bend from the one before
					if (fingers[i][k] != null && k % Joints < Joints - 1)
					{
						bent.Add(fingers[i][k]);
					}
				}
			}
			touched = bent.ToArray();
			savedRotations = new Quaternion[touched.Length];
		}

		/// <summary>
		/// Finds a Dvergr's arms, hands and fingers under its body, left then right, each finger's joints from the hand
		/// out
		/// </summary>
		/// <param name="visual">The Dvergr's body, holding its animator</param>
		/// <param name="arms">Filled with the upper arms</param>
		/// <param name="foreArms">Filled with the forearms</param>
		/// <param name="hands">Filled with the hands</param>
		/// <param name="fingers">Filled with each hand's finger joints, null where one is missing</param>
		/// <returns>The upper spine the arms hang from, or null when the skeleton isn't a Dvergr's</returns>
		internal static Transform FindArms(Transform visual, Transform[] arms, Transform[] foreArms, Transform[] hands, Transform[][] fingers)
		{
			Transform hip = Utils.FindChild(visual, "hip");
			Transform spine = ((hip != null) ? Utils.FindChild(hip, "spine3") : null);
			if (spine == null)
			{
				return(null);
			}
			string[] sides = { "l", "r" };
			for (int i = 0; i < 2; i++)
			{
				Transform shoulder = spine.Find(sides[i] + ".shoulder");
				arms[i] = ((shoulder != null) ? shoulder.Find(sides[i] + ".upperarm") : null);
				foreArms[i] = ((arms[i] != null) ? arms[i].Find(sides[i] + ".lowerarm") : null);
				hands[i] = ((foreArms[i] != null) ? foreArms[i].Find(sides[i] + ".hand") : null);
				if (hands[i] == null)
				{
					return(null);
				}
			}
			for (int i = 0; i < 2; i++)
			{
				fingers[i] = new Transform[FingerNames.Length * Joints];
				for (int f = 0; f < FingerNames.Length; f++)
				{
					Transform joint = hands[i];
					for (int j = 0; j < Joints; j++)
					{
						joint = ((joint != null) ? joint.Find(sides[i] + "." + FingerNames[f] + (j + 1)) : null);
						fingers[i][f * Joints + j] = joint;
					}
				}
			}
			return(spine);
		}

		/// <summary>
		/// Hangs a Dvergr's empty arms at its sides on a body found by FindArms, standing still
		/// </summary>
		/// <param name="root">The Dvergr, whose up, right and forward they hang by</param>
		/// <param name="visual">The Dvergr's body, holding its animator</param>
		/// <returns>False when the skeleton isn't a Dvergr's</returns>
		internal static bool HangStill(Transform root, Transform visual)
		{
			Transform[] arms = new Transform[2];
			Transform[] foreArms = new Transform[2];
			Transform[] hands = new Transform[2];
			Transform[][] fingers = new Transform[2][];
			if (FindArms(visual, arms, foreArms, hands, fingers) == null)
			{
				return(false);
			}
			Hang(root, arms, foreArms, hands, fingers, 0f);
			return(true);
		}

		/// <summary>
		/// Starts putting the arms back at the end of each frame
		/// </summary>
		private void Start()
		{
			if (chest != null)
			{
				StartCoroutine(PutBack());
			}
		}

		/// <summary>
		/// Slings the weapon or draws it, as the Dvergr's place, fights, sitting and the console call for
		/// </summary>
		private void Update()
		{
			if (chest == null || humanoid == null)
			{
				return;
			}
			if (humanoid.IsDead())
			{
				sheathed = false;
				Unsling();
				return;
			}
			FollowSeat();
			if ((ai != null && ai.IsAlerted()) || humanoid.InAttack())
			{
				lastFight = Time.time;
			}
			if (Time.time >= nextPlaceCheck)
			{
				nextPlaceCheck = Time.time + PlaceCheck;
				inPlace = InVillage(transform.position);
			}
			bool shaking = (HandshakePose.Involves(humanoid) || ForcedShake.Has(humanoid));
			bool sling = DvergrSheatheRules.Slings(Held, Seated, shaking, ModSwitch.IsOn, inPlace, Time.time - lastFight);
			// Every client sees what it holds through its gear, which only its owner's inventory has
			bool emptyHanded = (gear != null && gear.m_currentRightItemHash == 0 && gear.m_currentLeftItemHash == 0);
			sheathed = DvergrSheatheRules.HangsArms(sling, emptyHanded, ModSwitch.IsOn, humanoid.InAttack());
			// A weapon swapped on the hand leaves the slung one destroyed, and the new one is slung in its turn
			if (sling && slung == null)
			{
				Sling();
			}
			else if (!sling && slung != null)
			{
				Unsling();
			}
		}

		/// <summary>
		/// Seats the Dvergr in the chair or saddle its ZDO says, or stands it up when the ZDO has it standing or the mod is
		/// off (see DvergrSitPose.SetSeat and SetMount) - looking for a chair or animal that isn't loaded yet once every
		/// PlaceCheck seconds
		/// </summary>
		private void FollowSeat()
		{
			ZDOID seat = (ModSwitch.IsOn ? DvergrSitPose.SeatOf(humanoid) : ZDOID.None);
			if (seat == ZDOID.None && ModSwitch.IsOn)
			{
				seat = DvergrSitPose.MountOf(humanoid);
			}
			if (seat == ZDOID.None)
			{
				if (seatShown != ZDOID.None)
				{
					seatShown = ZDOID.None;
					DvergrSitPose.StandUp(humanoid);
				}
				return;
			}
			if ((seat == seatShown && DvergrSitPose.Sitting(humanoid)) || Time.time < nextSeatLook)
			{
				return;
			}
			nextSeatLook = Time.time + PlaceCheck;
			if (DvergrSitPose.SitFromZDO(humanoid, seat))
			{
				seatShown = seat;
			}
		}

		/// <summary>
		/// Checks whether a point is inside any loaded village or city
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool InVillage(Vector3 point)
		{
			foreach (Village village in Village.Loaded())
			{
				if (village.Contains(point))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Hangs the empty arms at the Dvergr's sides while its weapon is slung, swinging as it walks, over what the
		/// animator gave them this frame - left to the sitting pose while it sits
		/// </summary>
		private void LateUpdate()
		{
			if (!sheathed || Seated || chest == null || humanoid.IsDead())
			{
				return;
			}
			for (int i = 0; i < touched.Length; i++)
			{
				savedRotations[i] = touched[i].localRotation;
			}
			applied = true;
			Transform root = transform;
			float speed = Mathf.Max(0f, animator.GetFloat(ForwardSpeedHash));
			swing += speed * Time.deltaTime * SwingsPerMeter;
			float reach = SwingMost * Mathf.Clamp01(speed / Mathf.Max(humanoid.m_runSpeed, 0.1f)) * Mathf.Sin(swing * Mathf.PI * 2f);
			Hang(root, arms, foreArms, hands, fingers, reach);
		}

		/// <summary>
		/// Hangs both arms at the Dvergr's sides, each swung forward against the other by a reach
		/// </summary>
		/// <param name="root">The Dvergr, whose up, right and forward they hang by</param>
		/// <param name="arms">The upper arms, left then right</param>
		/// <param name="foreArms">The forearms</param>
		/// <param name="hands">The hands</param>
		/// <param name="fingers">Each hand's finger joints (see FindArms)</param>
		/// <param name="reach">How far the left arm swings forward and the right back, as a share of straight down</param>
		internal static void Hang(Transform root, Transform[] arms, Transform[] foreArms, Transform[] hands, Transform[][] fingers, float reach)
		{
			for (int i = 0; i < 2; i++)
			{
				float side = ((i == 0) ? -1f : 1f);
				// Each arm swings against the other
				float forward = ArmForward + reach * side;
				Turn(arms[i], foreArms[i], (-root.up + root.right * (side * ArmOut) + root.forward * forward).normalized);
				Turn(foreArms[i], hands[i], (-root.up + root.forward * (ForeArmForward + forward)).normalized);
				HangHand(hands[i], foreArms[i], fingers[i], side, root);
			}
		}

		/// <summary>
		/// Hangs a hand on from its forearm, its palm toward the thigh and its thumb forward, its fingers loosely curled
		/// rather than gripping a weapon
		/// </summary>
		/// <param name="hand">The hand</param>
		/// <param name="foreArm">Its forearm</param>
		/// <param name="joints">Its finger joints (see FindArms)</param>
		/// <param name="side">-1 for the left, 1 for the right</param>
		/// <param name="root">The Dvergr</param>
		private static void HangHand(Transform hand, Transform foreArm, Transform[] joints, float side, Transform root)
		{
			Transform index = joints[0];
			Transform middle = joints[Joints];
			Transform little = joints[3 * Joints];
			if (index == null || middle == null || little == null)
			{
				return;
			}
			Vector3 along = (hand.position - foreArm.position).normalized;
			Vector3 palm = Vector3.ProjectOnPlane(root.right * -side, along).normalized;
			Turn(hand, middle, along);
			// The little finger lies behind the index finger, which turns the palm in toward the thigh
			Vector3 across = Vector3.ProjectOnPlane(little.position - index.position, along);
			Vector3 back = Vector3.ProjectOnPlane(-root.forward, along);
			if (across.sqrMagnitude > 0.000001f && back.sqrMagnitude > 0.000001f)
			{
				hand.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(across, back, along), along) * hand.rotation;
			}
			Vector3 ahead = Vector3.ProjectOnPlane(root.forward, along).normalized;
			for (int f = 0; f < FingerNames.Length; f++)
			{
				for (int j = 0; j < Joints - 1; j++)
				{
					Transform joint = joints[f * Joints + j];
					Transform next = joints[f * Joints + j + 1];
					if (joint == null || next == null)
					{
						continue;
					}
					Vector3 way = ((f == Thumb) ? along + ahead * (ThumbForward / (j + 1)) + palm * ThumbIn : along + palm * ((j == 0) ? FingerCurl : FingerTipCurl));
					Turn(joint, next, way.normalized);
				}
			}
		}

		/// <summary>
		/// Turns a bone so its child lies the given way from it, keeping the rest of how it's turned
		/// </summary>
		/// <param name="bone">The bone</param>
		/// <param name="child">The child it points at</param>
		/// <param name="direction">The way the child should lie from it, in the world</param>
		internal static void Turn(Transform bone, Transform child, Vector3 direction)
		{
			Vector3 now = child.position - bone.position;
			if (now.sqrMagnitude < 0.0001f)
			{
				return;
			}
			bone.rotation = Quaternion.FromToRotation(now, direction) * bone.rotation;
		}

		/// <summary>
		/// Slings what hangs on the Dvergr's right hand across its back - its length leaning from straight up toward the
		/// right shoulder and its width flat across the back, its middle SlingGap behind the upper spine, which it then
		/// moves with - hiding the haze around a mage's staff (see DvergrStaffHaze)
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
			Transform root = transform;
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
			haze.Hide(GetComponent<VisEquipment>());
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
		/// Puts the slung weapon back in the Dvergr's hand, as it hung there, with the haze around a mage's staff
		/// </summary>
		private void Unsling()
		{
			haze.Show();
			if (slung != null && slungFrom != null)
			{
				slung.SetParent(slungFrom, false);
				slung.localPosition = slungPosition;
				slung.localRotation = slungRotation;
			}
			slung = null;
		}

		/// <summary>
		/// Puts the arms bent this frame back at the end of each frame, once it's been drawn, so a frame the animator
		/// skips doesn't bend them twice
		/// </summary>
		/// <returns>The coroutine's steps</returns>
		private System.Collections.IEnumerator PutBack()
		{
			WaitForEndOfFrame wait = new WaitForEndOfFrame();
			while (true)
			{
				yield return wait;
				PutArmsBack();
			}
		}

		/// <summary>
		/// Puts back the arms bent this frame, when they were
		/// </summary>
		private void PutArmsBack()
		{
			if (!applied)
			{
				return;
			}
			applied = false;
			HandshakePose.PutBackFor(humanoid);
			for (int i = 0; i < touched.Length; i++)
			{
				if (touched[i] != null)
				{
					touched[i].localRotation = savedRotations[i];
				}
			}
		}

		/// <summary>
		/// Puts the arms and the weapon back
		/// </summary>
		private void OnDestroy()
		{
			PutArmsBack();
			Unsling();
		}
	}

	/// <summary>
	/// When a Dvergr's weapon is slung on its back (see DvergrSheathe)
	/// </summary>
	internal static class DvergrSheatheRules
	{
		/// <summary>
		/// How long after its last fight a Dvergr slings its weapon again, in seconds
		/// </summary>
		internal const float SheatheDelay = 5f;

		/// <summary>
		/// Works out whether a Dvergr's weapon is slung - always while it sits or shakes hands, as the console holds it,
		/// and otherwise by the rules while the mod is on: inside a village or city, SheatheDelay after its last fight
		/// </summary>
		/// <param name="held">How the console holds it</param>
		/// <param name="seated">Whether it's sitting</param>
		/// <param name="shaking">Whether it's shaking hands, or taken over to (see HandshakePose.Involves)</param>
		/// <param name="on">Whether the mod is on</param>
		/// <param name="inVillage">Whether it's inside a village or city</param>
		/// <param name="sinceFight">How long since it last fought, in seconds</param>
		/// <returns>True when it's slung</returns>
		internal static bool Slings(DvergrSheathe.Hold held, bool seated, bool shaking, bool on, bool inVillage, float sinceFight)
		{
			if (seated || shaking || held == DvergrSheathe.Hold.Slung)
			{
				return(true);
			}
			if (held == DvergrSheathe.Hold.Drawn)
			{
				return(false);
			}
			return(on && inVillage && sinceFight >= SheatheDelay);
		}

		/// <summary>
		/// Works out whether a Dvergr's arms hang at its sides - while its weapon is slung, and while the mod is on and it
		/// holds nothing, as a trader does, whose walk would otherwise grip a crossbow it doesn't have, unless it's
		/// attacking
		/// </summary>
		/// <param name="slings">Whether its weapon is slung (see Slings)</param>
		/// <param name="emptyHanded">Whether it holds nothing in either hand</param>
		/// <param name="on">Whether the mod is on</param>
		/// <param name="attacking">Whether it's attacking</param>
		/// <returns>True when they hang</returns>
		internal static bool HangsArms(bool slings, bool emptyHanded, bool on, bool attacking)
		{
			return(slings || (on && emptyHanded && !attacking));
		}
	}
}
