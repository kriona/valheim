using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Dvergr sitting in a chair, faked by bending its bones, since the Dvergr's animations have no sitting - held on
	/// the chair's seat with its animator kept standing still on the ground, and each frame, after the
	/// animator has posed it standing, its hips dropped onto the seat, its thighs bent out in front of it and its shins
	/// hanging down - or, in a Dvergr chair or stool, its feet flat on the floor - with its bones put back at the end of
	/// the frame. A Dvergr with a weapon in hand - a rogue's
	/// crossbow or a mage's staff - slings it on its back while it sits (see DvergrSheathe), and rests its hands on its
	/// thighs. A Dvergr riding a saddled animal - a Dvergr traveler on its asksvin or valkyrie - sits its saddle the same
	/// way, straddling it with its knees spread wide and its legs hanging down the animal's sides, the animal's colliders
	/// left out of its own while it rides
	/// </summary>
	/// <remarks>
	/// The bones are turned toward directions worked out from the Dvergr's own up and forward, so the pose doesn't
	/// depend on how the Dvergr's skeleton lays out each bone's axes. Where it sits is kept in its ZDO (see SetSeat and
	/// SetMount), and every client seats it from there (see DvergrSheathe), so all of them see it sitting. One of a Dvergr
	/// envoy keeps its AI running while it sits, so it still sees its enemies and its life gets it up for them (see
	/// EnvoyLife)
	/// </remarks>
	internal class DvergrSitPose : MonoBehaviour
	{
		/// <summary>
		/// How high above the seat the hips sit, and how far back from it, in meters at the Dvergr's own size
		/// </summary>
		internal const float DefaultLift = 0.55f;
		internal const float DefaultBack = -0.04f;

		/// <summary>
		/// The Dvergr's ZDO keys for the chair it sits in, ZDOID.None while it stands, and how high above its seat and how
		/// far back from it its hips sit
		/// </summary>
		internal const string SeatKey = "kriona.VikingVillages.dvergrSeat";
		private static readonly int LiftKey = "kriona.VikingVillages.dvergrSeatLift".GetStableHashCode();
		private static readonly int BackKey = "kriona.VikingVillages.dvergrSeatBack".GetStableHashCode();

		/// <summary>
		/// The Dvergr's ZDO key for the saddled animal it rides, ZDOID.None while it doesn't
		/// </summary>
		internal const string MountKey = "kriona.VikingVillages.dvergrMount";

		/// <summary>
		/// How far the thighs point down from level, the shins forward from straight down and the feet down from level,
		/// and how far the knees spread apart, each as a share of the way along - sitting in a chair
		/// </summary>
		private const float ThighDrop = 0.12f;
		private const float ShinReach = 0.12f;
		private const float FootDrop = 0.25f;
		private const float KneeSpread = 0.12f;

		/// <summary>
		/// How high its ankles and the fronts of its feet are above the ground standing, in meters at the Dvergr's own
		/// size - the heights they're taken as when the ones measured as it sits down are outside the least and most
		/// </summary>
		private const float DefaultAnkleHeight = 0.1f;
		private const float LeastAnkleHeight = 0.03f;
		private const float MostAnkleHeight = 0.25f;
		private const float DefaultFrontHeight = 0.03f;
		private const float MostFrontHeight = 0.15f;

		/// <summary>
		/// How far past what its legs reach a floor is still looked for under a chair, in meters at the Dvergr's own size -
		/// a floor any lower leaves its legs hanging
		/// </summary>
		private const float FloorSearchPast = 0.3f;

		/// <summary>
		/// How far from a ridden animal's middle the Dvergr stands as it gets off, at least, and how far past the animal's
		/// side for one wider than that, in meters
		/// </summary>
		private const float DismountSide = 1.5f;
		private const float DismountGap = 0.5f;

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
		/// How high its ankles and the fronts of its feet are above the ground standing, in meters at its own size
		/// </summary>
		private float ankleHeight = DefaultAnkleHeight;
		private float frontHeight = DefaultFrontHeight;

		/// <summary>
		/// Whether the seat is a Dvergr chair or stool, the only seats its feet are put on the floor in
		/// </summary>
		private bool dvergrSeat;

		/// <summary>
		/// How its legs bend (see ThighDrop and DvergrRideShape) - a chair's way or a saddle's
		/// </summary>
		private float thighDrop = ThighDrop;
		private float shinReach = ShinReach;
		private float footDrop = FootDrop;
		private float kneeSpread = KneeSpread;

		/// <summary>
		/// The animal it rides and the colliders of it left out of the Dvergr's own while it does, or null in a chair
		/// </summary>
		private Character mount;
		private Collider[] mountColliders;

		/// <summary>
		/// The Dvergr, its AI, paused while it sits unless it's one of an envoy, and its body, held still
		/// </summary>
		private Character character;
		private BaseAI ai;
		private bool aiPaused;
		private Rigidbody body;

		/// <summary>
		/// The bones it bends - the hips, each leg's thigh, shin, foot and front of the foot, and each arm's upper arm,
		/// forearm and hand, left then right - and the upper spine the arms hang from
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
		/// The Dvergr's sheathing, which slings its weapon on its back while it sits, or null
		/// </summary>
		private DvergrSheathe sheathe;

		/// <summary>
		/// Each bent bone's local rotation, and the hips' local position, before they were bent this frame, and whether
		/// they were bent and need putting back
		/// </summary>
		private Transform[] touched;
		private Quaternion[] savedRotations;
		private Vector3 savedHip;
		private bool applied;

		/// <summary>
		/// Sets the chair a Dvergr sits in, in its ZDO, for every client to seat it there - or stands it up - writing only
		/// what changed. Only the Dvergr's owner writes it
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <param name="chair">The chair, or null to stand it up</param>
		/// <param name="lift">How high above the seat its hips sit, in meters at its own size</param>
		/// <param name="back">How far back from the seat its hips sit, in meters at its own size</param>
		/// <returns>False when the Dvergr or the chair has no ZDO, or this client doesn't own the Dvergr</returns>
		internal static bool SetSeat(Character character, Chair chair, float lift, float back)
		{
			ZNetView view = ((character != null) ? character.m_nview : null);
			if (view == null || !view.IsValid() || !view.IsOwner())
			{
				return(false);
			}
			ZDOID seat = ZDOID.None;
			if (chair != null)
			{
				ZNetView chairView = chair.GetComponentInParent<ZNetView>();
				if (chairView == null || !chairView.IsValid())
				{
					return(false);
				}
				seat = chairView.GetZDO().m_uid;
			}
			ZDO zdo = view.GetZDO();
			if (zdo.GetZDOID(SeatKey) != seat)
			{
				zdo.Set(SeatKey, seat);
			}
			if (seat != ZDOID.None && (zdo.GetFloat(LiftKey, DefaultLift) != lift || zdo.GetFloat(BackKey, DefaultBack) != back))
			{
				zdo.Set(LiftKey, lift);
				zdo.Set(BackKey, back);
			}
			return(true);
		}

		/// <summary>
		/// Gets the chair a Dvergr sits in, from its ZDO
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <returns>The chair's ZDO, or ZDOID.None while it stands</returns>
		internal static ZDOID SeatOf(Character character)
		{
			ZNetView view = ((character != null) ? character.m_nview : null);
			return((view != null && view.IsValid()) ? view.GetZDO().GetZDOID(SeatKey) : ZDOID.None);
		}

		/// <summary>
		/// Sets the saddled animal a Dvergr rides, in its ZDO, for every client to seat it in the saddle - or gets it off -
		/// writing only a change. Only the Dvergr's owner writes it
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <param name="animal">The animal, or null to get it off</param>
		/// <returns>False when the Dvergr or the animal has no ZDO, or this client doesn't own the Dvergr</returns>
		internal static bool SetMount(Character character, Character animal)
		{
			ZNetView view = ((character != null) ? character.m_nview : null);
			if (view == null || !view.IsValid() || !view.IsOwner())
			{
				return(false);
			}
			ZDOID ridden = ZDOID.None;
			if (animal != null)
			{
				if (animal.m_nview == null || !animal.m_nview.IsValid())
				{
					return(false);
				}
				ridden = animal.m_nview.GetZDO().m_uid;
			}
			ZDO zdo = view.GetZDO();
			if (zdo.GetZDOID(MountKey) != ridden)
			{
				zdo.Set(MountKey, ridden);
			}
			return(true);
		}

		/// <summary>
		/// Gets the saddled animal a Dvergr rides, from its ZDO
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <returns>The animal's ZDO, or ZDOID.None while it doesn't ride one</returns>
		internal static ZDOID MountOf(Character character)
		{
			ZNetView view = ((character != null) ? character.m_nview : null);
			return((view != null && view.IsValid()) ? view.GetZDO().GetZDOID(MountKey) : ZDOID.None);
		}

		/// <summary>
		/// Gets the saddle of an animal a Dvergr can ride - on, with somewhere to sit
		/// </summary>
		/// <param name="animal">The animal's game object, or null</param>
		/// <returns>The saddle, or null when it has none on</returns>
		internal static Sadle SaddleOf(GameObject animal)
		{
			Sadle saddle = ((animal != null) ? animal.GetComponentInChildren<Sadle>() : null);
			return((saddle != null && saddle.m_attachPoint != null && saddle.gameObject.activeInHierarchy) ? saddle : null);
		}

		/// <summary>
		/// Seats a Dvergr in the chair or saddle its ZDO says, or moves it there (see SetSeat and SetMount)
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <param name="seat">The chair's or the ridden animal's ZDO</param>
		/// <returns>False when the chair or animal isn't loaded, the animal has no saddle on, or the Dvergr's skeleton
		/// isn't a Dvergr's</returns>
		internal static bool SitFromZDO(Character character, ZDOID seat)
		{
			GameObject found = ((ZNetScene.instance != null && seat != ZDOID.None) ? ZNetScene.instance.FindInstance(seat) : null);
			Chair chair = ((found != null) ? found.GetComponentInChildren<Chair>() : null);
			if (chair == null)
			{
				Sadle saddle = SaddleOf(found);
				return(saddle != null && Ride(character, saddle, found.GetComponent<Character>()));
			}
			ZDO zdo = character.m_nview.GetZDO();
			return(Sit(character, chair, zdo.GetFloat(LiftKey, DefaultLift), zdo.GetFloat(BackKey, DefaultBack)));
		}

		/// <summary>
		/// Checks whether a Dvergr is posed riding on this client
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <returns>True when it is</returns>
		internal static bool Riding(Character character)
		{
			DvergrSitPose pose = ((character != null) ? character.GetComponent<DvergrSitPose>() : null);
			return(pose != null && pose.mount != null);
		}

		/// <summary>
		/// Checks whether a Dvergr is posed sitting on this client
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <returns>True when it is</returns>
		internal static bool Sitting(Character character)
		{
			return(character != null && character.GetComponent<DvergrSitPose>() != null);
		}

		/// <summary>
		/// Poses a Dvergr sitting in a chair, or moves it to another
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <param name="chair">The chair</param>
		/// <param name="lift">How high above the seat its hips sit, in meters at its own size</param>
		/// <param name="back">How far back from the seat its hips sit, in meters at its own size</param>
		/// <returns>False when its skeleton isn't a Dvergr's</returns>
		private static bool Sit(Character character, Chair chair, float lift, float back)
		{
			DvergrSitPose pose = PoseOf(character);
			if (pose == null)
			{
				return(false);
			}
			pose.LetGoOfMount();
			pose.thighDrop = ThighDrop;
			pose.shinReach = ShinReach;
			pose.footDrop = FootDrop;
			pose.kneeSpread = KneeSpread;
			pose.Seat((chair.m_attachPoint != null) ? chair.m_attachPoint : chair.transform, lift, back);
			return(true);
		}

		/// <summary>
		/// Poses a Dvergr riding a saddled animal, straddling its saddle, with the animal's colliders left out of its own
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <param name="saddle">The animal's saddle</param>
		/// <param name="animal">The animal</param>
		/// <returns>False when the Dvergr's skeleton isn't a Dvergr's</returns>
		private static bool Ride(Character character, Sadle saddle, Character animal)
		{
			DvergrSitPose pose = PoseOf(character);
			if (pose == null)
			{
				return(false);
			}
			if (pose.mount != animal)
			{
				pose.LetGoOfMount();
				pose.mount = animal;
				pose.mountColliders = ((animal != null) ? animal.GetComponentsInChildren<Collider>() : null);
				pose.IgnoreMount(true);
			}
			float[] shape = DvergrRideShape.For((animal != null) ? Utils.GetPrefabName(animal.gameObject) : "");
			pose.thighDrop = shape[2];
			pose.shinReach = shape[3];
			pose.footDrop = shape[4];
			pose.kneeSpread = shape[5];
			pose.Seat(saddle.m_attachPoint, shape[DvergrRideShape.LiftIndex], shape[1]);
			return(true);
		}

		/// <summary>
		/// Poses every Dvergr riding now on this client again in the shape for its animal, after vv_dvergrride pose has
		/// changed it (see DvergrRideShape)
		/// </summary>
		internal static void PoseRidersAgain()
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (Riding(character))
				{
					SitFromZDO(character, MountOf(character));
				}
			}
		}

		/// <summary>
		/// Gets a Dvergr's pose, adding it when it has none
		/// </summary>
		/// <param name="character">The Dvergr</param>
		/// <returns>The pose, or null when its skeleton isn't a Dvergr's</returns>
		private static DvergrSitPose PoseOf(Character character)
		{
			DvergrSitPose pose = character.GetComponent<DvergrSitPose>();
			if (pose == null)
			{
				pose = character.gameObject.AddComponent<DvergrSitPose>();
				if (!pose.FindBones(character))
				{
					Object.Destroy(pose);
					return(null);
				}
			}
			return(pose);
		}

		/// <summary>
		/// Holds the Dvergr on a seat, its hips lift above it and back behind it, slinging its weapon on its back
		/// </summary>
		/// <param name="point">The seat</param>
		/// <param name="hipLift">How high above the seat its hips sit, in meters at its own size</param>
		/// <param name="hipBack">How far back from the seat its hips sit, in meters at its own size</param>
		private void Seat(Transform point, float hipLift, float hipBack)
		{
			seat = point;
			lift = hipLift;
			back = hipBack;
			dvergrSeat = ChairFeet.IsDvergrSeat(point);
			Hold();
			sheathe = DvergrSheathe.Of(character);
			if (sheathe != null)
			{
				sheathe.Seated = true;
			}
		}

		/// <summary>
		/// Leaves the ridden animal's colliders out of the Dvergr's own, or lets them meet again
		/// </summary>
		/// <param name="ignore">True to leave them out</param>
		private void IgnoreMount(bool ignore)
		{
			if (mountColliders == null || character == null || character.m_collider == null)
			{
				return;
			}
			foreach (Collider collider in mountColliders)
			{
				if (collider != null)
				{
					Physics.IgnoreCollision(character.m_collider, collider, ignore);
				}
			}
		}

		/// <summary>
		/// Lets go of the animal it rides, its colliders meeting the Dvergr's again
		/// </summary>
		private void LetGoOfMount()
		{
			IgnoreMount(false);
			mount = null;
			mountColliders = null;
		}

		/// <summary>
		/// Stands a Dvergr up out of its chair on this client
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
		/// Finds the Dvergr skeleton's hips, legs, upper spine and arms, and pauses its AI unless it's one of an envoy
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
			MeasureFeet(dvergr.transform);
			ai = dvergr.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.StopMoving();
				if (EnvoyLife.Of(ai) == null)
				{
					ai.enabled = false;
					aiPaused = true;
				}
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
		/// Measures how high the Dvergr's ankles and the fronts of its feet are above the ground standing, from its lower
		/// foot as the animator has it before it sits, keeping the defaults for heights out of bounds
		/// </summary>
		/// <param name="root">The Dvergr's transform, on the ground</param>
		private void MeasureFeet(Transform root)
		{
			float size = root.lossyScale.y;
			if (size <= 0f)
			{
				return;
			}
			int lower = ((Vector3.Dot(feet[0].position - root.position, root.up) <= Vector3.Dot(feet[1].position - root.position, root.up)) ? 0 : 1);
			float ankle = Vector3.Dot(feet[lower].position - root.position, root.up) / size;
			float front = Vector3.Dot(fronts[lower].position - root.position, root.up) / size;
			if (ankle >= LeastAnkleHeight && ankle <= MostAnkleHeight)
			{
				ankleHeight = ankle;
			}
			if (front >= 0f && front <= MostFrontHeight)
			{
				frontHeight = front;
			}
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
		/// frame, its feet on the floor in a Dvergr chair or stool - standing it up when its chair is gone or it's died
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
				DvergrSheathe.Turn(thighs[i], shins[i], (forward - up * thighDrop + right * (side * kneeSpread)).normalized);
				DvergrSheathe.Turn(shins[i], feet[i], (-up + forward * shinReach).normalized);
				if (mount != null || !dvergrSeat || !PlaceFoot(i, side, up, forward, right, size))
				{
					DvergrSheathe.Turn(feet[i], fronts[i], (forward - up * footDrop).normalized);
				}
				// With nothing in hand, the hands rest on the thighs, now they're bent
				if (sheathe != null && sheathe.Slung)
				{
					RestHand(i, side, up, forward, right, size);
				}
			}
		}

		/// <summary>
		/// Puts a foot flat on the floor under a Dvergr chair or stool, reaching down for it or bending the knee up for it
		/// (see LegPose) - a leg too short for the floor stretching toward it, and one over no floor it could reach left
		/// hanging
		/// </summary>
		/// <param name="i">The side, 0 for the left and 1 for the right</param>
		/// <param name="side">-1 for the left, 1 for the right</param>
		/// <param name="up">The Dvergr's up</param>
		/// <param name="forward">Its forward</param>
		/// <param name="right">Its right</param>
		/// <param name="size">Its size</param>
		/// <returns>True when the leg is bent to the floor, false when it's left hanging</returns>
		private bool PlaceFoot(int i, float side, Vector3 up, Vector3 forward, Vector3 right, float size)
		{
			Vector3 hip = thighs[i].position;
			Vector3 knee = shins[i].position;
			Vector3 ankle = feet[i].position;
			float above = ankleHeight * size;
			float reach = Vector3.Distance(hip, knee) + Vector3.Distance(knee, ankle);
			float floor = ChairFeet.FindFloor(ankle, hip.y, hip.y - reach - above - FloorSearchPast * size, transform);
			if (float.IsNegativeInfinity(floor))
			{
				return(false);
			}
			Vector3 pole = forward + up + right * (side * kneeSpread);
			LegPose.FootToFloor(hip, knee, ankle, floor + above, pole, out Vector3 newKnee, out Vector3 newAnkle);
			DvergrSheathe.Turn(thighs[i], shins[i], newKnee - hip);
			DvergrSheathe.Turn(shins[i], feet[i], newAnkle - newKnee);
			DvergrSheathe.Turn(feet[i], fronts[i], LegPose.FlatFoot(newAnkle, fronts[i].position, floor + frontHeight * size, forward));
			return(true);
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
			DvergrSheathe.Turn(arms[i], foreArms[i], elbow - shoulder);
			DvergrSheathe.Turn(foreArms[i], hands[i], wrist - elbow);
			if (middleFingers[i] == null || indexFingers[i] == null || littleFingers[i] == null)
			{
				return;
			}
			Vector3 along = (forward - up * FingerDrop).normalized;
			DvergrSheathe.Turn(hands[i], middleFingers[i], along);
			// The little finger lies outward of the index finger, which turns the palm down
			Vector3 across = Vector3.ProjectOnPlane(littleFingers[i].position - indexFingers[i].position, along);
			Vector3 outward = Vector3.ProjectOnPlane(right * side, along);
			if (across.sqrMagnitude > 0.000001f && outward.sqrMagnitude > 0.000001f)
			{
				hands[i].rotation = Quaternion.AngleAxis(Vector3.SignedAngle(across, outward, along), along) * hands[i].rotation;
			}
		}

		/// <summary>
		/// Holds the Dvergr on the seat, facing the way the chair does - its body is kinematic, so it has no velocity to stop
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
		/// Puts the bones back, stands the Dvergr beside the animal it rode, or beside its chair when there's room (see
		/// ChairStand), lets the animal's colliders meet its own again, lets its sheathing go by its rules again, and lets
		/// it move and think again
		/// </summary>
		private void OnDestroy()
		{
			PutBonesBack();
			if (mount != null && character != null && !character.IsDead())
			{
				Vector3 off = mount.transform.position + mount.transform.right * Mathf.Max(DismountSide, mount.GetRadius() + DismountGap) + Vector3.up * 0.5f;
				character.transform.position = off;
				if (body != null)
				{
					body.position = off;
				}
			}
			else if (seat != null && character != null && !character.IsDead() && ChairStand.FindSpot(seat, character.GetComponent<CapsuleCollider>(), out Vector3 beside))
			{
				character.transform.position = beside;
				if (body != null)
				{
					body.position = beside;
				}
			}
			LetGoOfMount();
			if (sheathe != null)
			{
				sheathe.Seated = false;
			}
			if (ai != null && aiPaused)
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
