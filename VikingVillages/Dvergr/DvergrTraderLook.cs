using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Dresses a wandering trader who's one of the game's Dvergr in Haldor's or Hildir's model (see Merchant.ModelKey), on
	/// every client - the Dvergr's own body hidden under it, still animated, since neither model has a walk or a run of
	/// its own. Standing still, the model plays its own animations: Haldor standing about, greeting, talking, buying and
	/// selling, and sitting down only where the Dvergr sits, and Hildir only standing about, her arms hung at her sides
	/// as a Dvergr's hang with nothing in hand, since her idle and gestures have her hands on her hips. Moving, its bones
	/// follow the hidden Dvergr's walk and run (see DvergrTraderBones), blending from one to the other over a moment.
	/// Hildir's skeleton is the Dvergr's own, bone for bone, so her bones take the Dvergr's turns as they are - sitting
	/// too, her head turned toward a player near. Haldor's has bones of its own,
	/// so each is turned from his standing pose as far as the Dvergr's is turned from the Dvergr's standing pose, keeping
	/// his own build and stoop
	/// </summary>
	/// <remarks>
	/// Haldor's standing pose is found as he's dressed, by running his animator ahead to it, and the Dvergr's by running
	/// a spare copy of its body ahead to its own, empty-handed - not from the Dvergr itself, which loads holding the
	/// rogue's knives until its life puts them away (see EnvoyLife.Disarm), and may never stand still on its way in. A
	/// sitting Dvergr (see DvergrSitPose) has Haldor's model sit in its own way, and Hildir's, which has no sitting of
	/// its own, sit as the Dvergr does. Through a handshake the model follows the Dvergr's pose as it
	/// does its walk, so it runs after HandshakePose, which bends the Dvergr's arm and back in its own late update
	/// </remarks>
	[DefaultExecutionOrder(10002)]
	internal class DvergrTraderLook : MonoBehaviour
	{
		/// <summary>
		/// The RPC every client is told by to have the model play a gesture (see Gesture)
		/// </summary>
		private const string GestureRpc = "vv_TraderGesture";

		/// <summary>
		/// The model's animator's gestures and whether it stands, by the names the game gives them (see Trader)
		/// </summary>
		internal const string GreetGesture = "Greet";
		internal const string TalkGesture = "Talk";
		internal const string BuyGesture = "Buy";
		internal const string SellGesture = "Sell";
		private const string StandParameter = "Stand";

		/// <summary>
		/// The model's animator's idle state, in which Hildir's arms hang at her sides (see HangArms), and the bones her
		/// head turns by toward a player near while she sits as the Dvergr (see LookAtNear)
		/// </summary>
		private static readonly int IdleState = Animator.StringToHash("Idle");
		private const string NeckBone = "neck";
		private const string HeadBone = "head";

		/// <summary>
		/// How far Hildir's head turns from straight ahead toward a player near at most, and how fast, in degrees and
		/// degrees a second, and the share of the turn her neck takes, the head taking the rest
		/// </summary>
		private const float HeadTurnMost = 70f;
		private const float HeadTurnRate = 180f;
		private const float NeckShare = 0.4f;

		/// <summary>
		/// How fast the model blends into following the Dvergr's walk and back out, as a share a second
		/// </summary>
		private const float BlendRate = 5f;

		/// <summary>
		/// How near a player has to be for the model to look at them while it stands still, in meters
		/// </summary>
		private const float StandReach = 6f;

		/// <summary>
		/// How long the model's animator is run ahead to find its standing pose, and in how many steps, in seconds
		/// </summary>
		private const float SettleTime = 6f;
		private const int SettleSteps = 24;

		/// <summary>
		/// How often the Dvergr's own body is hidden again, in seconds - its gear is shown anew as it changes
		/// </summary>
		private const float HideInterval = 0.5f;

		/// <summary>
		/// Whether every trader's Dvergr shows beside its model on this client, and how far to its right the model stands
		/// while it does, in meters (see TraderLookCommand)
		/// </summary>
		internal static bool Reveal;
		internal const float RevealGap = 1.2f;

		/// <summary>
		/// What the model did on its last update, for TraderLookCommand
		/// </summary>
		private bool wasSitting;
		private bool wasMoving;
		private bool wasShaking;
		private bool wasFollowing;

		private Character character;
		private VisEquipment gear;
		private ZNetView nview;
		private int model;
		private GameObject dressed;
		private Animator modelAnimator;
		private LookAt lookAt;
		private Transform[] dvergrBones;
		private Transform[] modelBones;
		private Quaternion[] dvergrRestInverse;
		private Quaternion[] modelRest;
		private Transform dvergrHip;
		private Transform modelHip;
		private Vector3 dvergrHipRest;
		private Vector3 modelHipRest;
		private float hipScale = 1f;
		private float walkWeight;
		private Transform modelNeck;
		private Transform modelHead;
		private float headTurn;

		/// <summary>
		/// Hildir's arms, hands and fingers, hung at her sides as she stands (see HangArms) - each side's, every bone
		/// they turn, and those bones' turns as her animator left them - and how far they hang
		/// </summary>
		private readonly Transform[] upperArms = new Transform[2];
		private readonly Transform[] foreArms = new Transform[2];
		private readonly Transform[] hands = new Transform[2];
		private readonly Transform[][] fingers = new Transform[2][];
		private Transform[] armBones;
		private Quaternion[] armSaved;
		private bool armsFound;
		private float armWeight;

		/// <summary>
		/// Whether the Dvergr walks, and how long it has been slow, in seconds (see DvergrTraderPace)
		/// </summary>
		private bool movingNow;
		private float slowFor;

		/// <summary>
		/// What was last logged while the Dvergr is shown beside the model, how many lines have been, where the Dvergr
		/// stood and faced on the last frame, and its sheathing (see Trace)
		/// </summary>
		private string lastTrace = "";
		private int traced;
		private int traceRound;

		/// <summary>
		/// How many times the Dvergr has been shown beside the model, each starting the log afresh (see Trace)
		/// </summary>
		internal static int TraceRound;
		private float lastYaw;
		private Vector3 lastPosition;
		private DvergrSheathe sheathe;
		private EnvoyLife life;

		/// <summary>
		/// The most lines logged for one trader each time the Dvergr is shown beside the model, and how far it turns or
		/// steps in a frame, in degrees and meters, to be logged as a sudden turn or step
		/// </summary>
		private const int TraceMost = 400;
		private const float TraceTurn = 1.5f;
		private const float TraceStep = 0.05f;
		private float nextHide;
		private bool ready;

		/// <summary>
		/// Every dressed Dvergr trader on this client
		/// </summary>
		private static readonly List<DvergrTraderLook> All = new List<DvergrTraderLook>();

		/// <summary>
		/// Dresses every loaded Dvergr trader in its model, as when the mod is turned on
		/// </summary>
		public static void AddToLoaded()
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (DvergrNames.IsGameDvergr(character))
				{
					Attach(character.gameObject);
				}
			}
		}

		/// <summary>
		/// Takes every Dvergr trader's model off, showing the Dvergr again, as when the mod is turned off
		/// </summary>
		public static void RemoveAll()
		{
			foreach (DvergrTraderLook look in new List<DvergrTraderLook>(All))
			{
				Destroy(look);
			}
		}

		/// <summary>
		/// Dresses a Dvergr trader in its model, when its ZDO says it wears one and it isn't dressed yet
		/// </summary>
		/// <param name="instance">The creature's game object</param>
		public static void Attach(GameObject instance)
		{
			ZNetView view = ((instance != null) ? instance.GetComponent<ZNetView>() : null);
			if (view == null || view.GetZDO() == null || view.GetZDO().GetInt(Merchant.ModelKey, Merchant.NoModel) == Merchant.NoModel || instance.GetComponent<DvergrTraderLook>() != null)
			{
				return;
			}
			instance.AddComponent<DvergrTraderLook>();
		}

		/// <summary>
		/// Finds its creature and listens for gestures
		/// </summary>
		private void Awake()
		{
			character = GetComponent<Character>();
			gear = GetComponent<VisEquipment>();
			nview = GetComponent<ZNetView>();
			All.Add(this);
			if (nview != null && nview.GetZDO() != null)
			{
				model = nview.GetZDO().GetInt(Merchant.ModelKey, Merchant.NoModel);
				nview.Register<string>(GestureRpc, RPC_Gesture);
			}
		}

		/// <summary>
		/// Dresses the creature in its model
		/// </summary>
		private void Start()
		{
			ready = Dress();
			if (!ready)
			{
				Plugin.Log.LogWarning("A Dvergr trader at " + Coords.Of(transform.position) + " couldn't be dressed in its model - it stays a Dvergr");
			}
		}

		/// <summary>
		/// Takes the model off, showing the Dvergr again, as when the mod is turned off - and stops listening for gestures,
		/// so the trader can be dressed again once the mod is turned back on, which registers them afresh (see Awake)
		/// </summary>
		private void OnDestroy()
		{
			All.Remove(this);
			if (nview != null)
			{
				nview.Unregister(GestureRpc);
			}
			if (dressed != null)
			{
				Destroy(dressed);
			}
			ShowDvergr(true);
		}

		/// <summary>
		/// Has every client's model of a Dvergr trader play a gesture
		/// </summary>
		/// <param name="trader">The trader</param>
		/// <param name="gesture">The gesture (see GreetGesture, TalkGesture, BuyGesture and SellGesture)</param>
		public static void Gesture(Character trader, string gesture)
		{
			DvergrTraderLook look = ((trader != null) ? trader.GetComponent<DvergrTraderLook>() : null);
			if (look != null && look.nview != null && look.nview.IsValid())
			{
				look.nview.InvokeRPC(ZNetView.Everybody, GestureRpc, gesture);
			}
		}

		/// <summary>
		/// Plays a gesture on this client's model
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="gesture">The gesture</param>
		private void RPC_Gesture(long sender, string gesture)
		{
			// Hildir's gestures put her hands on her hips, so she keeps to her idle, her arms hanging at her sides
			if (ready && modelAnimator != null && !string.IsNullOrEmpty(gesture) && model != Merchant.HildirModel)
			{
				modelAnimator.SetBool(StandParameter, true);
				modelAnimator.SetTrigger(gesture);
			}
		}

		/// <summary>
		/// Puts the model on - a copy of Haldor's or Hildir's, under the creature where its own body stands, playing its
		/// own animations without moving itself - hides the Dvergr's own body, keeping it animated, and pairs up their
		/// bones with each one's standing pose
		/// </summary>
		/// <returns>False when the model or a bone it needs can't be found</returns>
		private bool Dress()
		{
			string prefab = DvergrTraderBones.PrefabOf(model, out string visualName);
			GameObject source = ((prefab != null && ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			Transform visual = null;
			if (source != null)
			{
				foreach (Transform child in source.transform)
				{
					if (child.name == visualName && child.gameObject.activeSelf && child.GetComponent<Animator>() != null)
					{
						visual = child;
						break;
					}
				}
			}
			if (visual == null || character == null || character.m_animator == null)
			{
				return(false);
			}
			dressed = Instantiate(visual.gameObject, transform);
			dressed.name = visualName;
			dressed.transform.localPosition = Vector3.zero;
			dressed.transform.localRotation = Quaternion.identity;
			dressed.transform.localScale = visual.localScale;
			if (model == Merchant.HildirModel)
			{
				DvergrTraderDress.Apply(dressed, nview.GetZDO());
			}
			modelAnimator = dressed.GetComponent<Animator>();
			modelAnimator.applyRootMotion = false;
			modelAnimator.logWarnings = false;
			// The game's culls its bones while its renderers aren't seen, which a model made this frame hasn't been yet, so
			// running it ahead to its standing pose would leave the bones in the mesh's bind pose, its arms held straight out
			modelAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			lookAt = dressed.GetComponent<LookAt>();
			// It's hidden, so it would stop animating out of sight of the camera
			character.m_animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			Dictionary<string, Transform> dvergrByName = BonesByName(character.m_animator.transform);
			Dictionary<string, Transform> modelByName = BonesByName(dressed.transform);
			List<Transform> fromList = new List<Transform>();
			List<Transform> toList = new List<Transform>();
			foreach (KeyValuePair<string, string> pair in DvergrTraderBones.Pairs(model))
			{
				if (dvergrByName.TryGetValue(pair.Key, out Transform from) && modelByName.TryGetValue(pair.Value, out Transform to))
				{
					fromList.Add(from);
					toList.Add(to);
					if (pair.Key == DvergrTraderBones.HipBone)
					{
						dvergrHip = from;
						modelHip = to;
					}
				}
			}
			if (dvergrHip == null || fromList.Count < 10)
			{
				Destroy(dressed);
				dressed = null;
				return(false);
			}
			dvergrBones = fromList.ToArray();
			modelBones = toList.ToArray();
			modelByName.TryGetValue(NeckBone, out modelNeck);
			modelByName.TryGetValue(HeadBone, out modelHead);
			if (model == Merchant.HildirModel)
			{
				FindArms();
			}
			modelAnimator.SetBool(StandParameter, true);
			for (int i = 0; i < SettleSteps; i++)
			{
				modelAnimator.Update(SettleTime / SettleSteps);
			}
			FaceForward();
			if (model == Merchant.HaldorModel)
			{
				NoteModelRest();
				if (!NoteDvergrRest())
				{
					Destroy(dressed);
					dressed = null;
					return(false);
				}
			}
			ShowDvergr(false);
			return(true);
		}

		/// <summary>
		/// Turns the model around when it stands facing backwards under the creature - neither model faces the way the
		/// Dvergr does inside its own prefab, Hildir's skeleton turned about in hers and Haldor's built facing back, which
		/// the game hides by turning their camps around. Which way it faces is told by its feet in its standing pose,
		/// toes ahead of heels, so it's checked once its animator has run ahead to it
		/// </summary>
		private void FaceForward()
		{
			Vector3 toes = Vector3.zero;
			Transform heel = null;
			for (int i = 0; i < dvergrBones.Length; i++)
			{
				string name = dvergrBones[i].name;
				if (name == "l.foot" || name == "r.foot")
				{
					heel = modelBones[i];
				}
				else if ((name == "l.footfront" || name == "r.footfront") && heel != null)
				{
					toes += transform.InverseTransformDirection(modelBones[i].position - heel.position);
					heel = null;
				}
			}
			if (toes.z < 0f)
			{
				dressed.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
			}
		}

		/// <summary>
		/// Finds Hildir's arms, hands and fingers, her skeleton being a Dvergr's, and lists every bone hanging them turns
		/// </summary>
		private void FindArms()
		{
			armsFound = (DvergrSheathe.FindArms(dressed.transform, upperArms, foreArms, hands, fingers) != null);
			if (!armsFound)
			{
				return;
			}
			List<Transform> bones = new List<Transform>();
			for (int i = 0; i < 2; i++)
			{
				bones.Add(upperArms[i]);
				bones.Add(foreArms[i]);
				bones.Add(hands[i]);
				foreach (Transform joint in fingers[i])
				{
					if (joint != null)
					{
						bones.Add(joint);
					}
				}
			}
			armBones = bones.ToArray();
			armSaved = new Quaternion[armBones.Length];
		}

		/// <summary>
		/// Notes each of Haldor's paired bones' standing pose as turns from the creature, and where his hips stand, once
		/// his animator has run ahead until he stands about
		/// </summary>
		private void NoteModelRest()
		{
			Quaternion rootInverse = Quaternion.Inverse(transform.rotation);
			modelRest = new Quaternion[modelBones.Length];
			for (int i = 0; i < modelBones.Length; i++)
			{
				modelRest[i] = rootInverse * modelBones[i].rotation;
			}
			modelHipRest = transform.InverseTransformPoint(modelHip.position);
		}

		/// <summary>
		/// Notes the Dvergr's standing pose for Haldor's model to follow it by - from a spare copy of its prefab's body,
		/// out of sight and with nothing of its own running but its animator, which plays the creature's animations and
		/// runs ahead until it stands about with empty hands, then is thrown away
		/// </summary>
		/// <returns>False when its prefab's body or a paired bone can't be found</returns>
		private bool NoteDvergrRest()
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(Utils.GetPrefabName(gameObject)) : null);
			Transform visual = ((prefab != null) ? prefab.transform.Find(character.m_animator.name) : null);
			if (visual == null || visual.GetComponent<Animator>() == null)
			{
				return(false);
			}
			// Made under an inactive holder, so none of the copy's components wake up looking for the creature they belong to
			GameObject holder = new GameObject("DvergrTraderRest");
			holder.SetActive(false);
			try
			{
				GameObject copy = Instantiate(visual.gameObject, holder.transform);
				copy.transform.localPosition = visual.localPosition;
				copy.transform.localRotation = visual.localRotation;
				copy.transform.localScale = visual.localScale;
				foreach (MonoBehaviour behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
				{
					DestroyImmediate(behaviour);
				}
				foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true))
				{
					renderer.enabled = false;
				}
				Animator animator = copy.GetComponent<Animator>();
				animator.runtimeAnimatorController = character.m_animator.runtimeAnimatorController;
				animator.applyRootMotion = false;
				animator.logWarnings = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				holder.SetActive(true);
				for (int i = 0; i < SettleSteps; i++)
				{
					animator.Update(SettleTime / SettleSteps);
				}
				// The Dvergr's own idle grips a crossbow, and the trader's empty arms hang at its sides (see DvergrSheathe)
				DvergrSheathe.HangStill(holder.transform, copy.transform);
				Dictionary<string, Transform> copyByName = BonesByName(copy.transform);
				dvergrRestInverse = new Quaternion[dvergrBones.Length];
				for (int i = 0; i < dvergrBones.Length; i++)
				{
					if (!copyByName.TryGetValue(dvergrBones[i].name, out Transform bone))
					{
						return(false);
					}
					dvergrRestInverse[i] = Quaternion.Inverse(bone.rotation);
				}
				dvergrHipRest = copyByName[dvergrHip.name].position;
				hipScale = ((dvergrHipRest.y > 0.05f) ? modelHipRest.y / dvergrHipRest.y : 1f);
				return(true);
			}
			finally
			{
				Destroy(holder);
			}
		}

		/// <summary>
		/// Checks whether the Dvergr wears nothing in either hand, by what every client shows it holding
		/// </summary>
		/// <returns>True when it doesn't</returns>
		private bool EmptyHanded()
		{
			return(gear == null || (gear.m_currentRightItemHash == 0 && gear.m_currentLeftItemHash == 0));
		}

		/// <summary>
		/// Lists every bone under a transform by name, the first of each name found
		/// </summary>
		/// <param name="root">The transform</param>
		/// <returns>The bones, by name</returns>
		private static Dictionary<string, Transform> BonesByName(Transform root)
		{
			Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
			foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
			{
				if (!bones.ContainsKey(bone.name))
				{
					bones[bone.name] = bone;
				}
			}
			return(bones);
		}

		/// <summary>
		/// Shows or hides the Dvergr's own body and the gear it wears
		/// </summary>
		/// <param name="show">Whether it shows</param>
		private void ShowDvergr(bool show)
		{
			if (character == null || character.m_visual == null)
			{
				return;
			}
			foreach (Renderer renderer in character.m_visual.GetComponentsInChildren<Renderer>(true))
			{
				if (renderer.enabled != show)
				{
					renderer.enabled = show;
				}
			}
		}

		/// <summary>
		/// Poses the model after both animators have had their update - its own animation standing still, sitting where
		/// the Dvergr sits, the Dvergr's walk followed while it moves and its pose through a handshake, and blending
		/// between them
		/// </summary>
		private void LateUpdate()
		{
			if (!ready || dressed == null || character == null)
			{
				return;
			}
			if (Time.time >= nextHide)
			{
				nextHide = Time.time + HideInterval;
				ShowDvergr(Reveal);
			}
			dressed.transform.localPosition = (Reveal ? Vector3.right * RevealGap : Vector3.zero);
			Vector3 velocity = character.GetVelocity();
			velocity.y = 0f;
			bool sitting = DvergrSitPose.Sitting(character);
			float speed = velocity.magnitude;
			slowFor = ((speed > DvergrTraderPace.StopSpeed) ? 0f : slowFor + Time.deltaTime);
			movingNow = (!sitting && DvergrTraderPace.Moving(movingNow, speed, slowFor));
			bool moving = movingNow;
			// A handshake poses the Dvergr's arm and back (see HandshakePose), so the model follows it through one too
			bool shaking = (!sitting && HandshakePose.Involves(character));
			// Hildir's model stands about in her own idle, standing up straight, with her arms hanging at her sides rather
			// than her hands on her hips. Her animator has no sitting, only leaning over a map, so she sits as the Dvergr sits
			bool hildir = (model == Merchant.HildirModel);
			bool sitsAsDvergr = (hildir && sitting);
			bool armsHang = (hildir && armsFound && !sitting && !moving && !shaking && InOwnIdle());
			walkWeight = Mathf.MoveTowards(walkWeight, ((moving || shaking || sitsAsDvergr) ? 1f : 0f), BlendRate * Time.deltaTime);
			armWeight = Mathf.MoveTowards(armWeight, (armsHang ? 1f : 0f), BlendRate * Time.deltaTime);
			Player near = Player.GetClosestPlayer(transform.position, StandReach);
			// Haldor's model sits only where the Dvergr sits, as in a tavern chair - never on the ground wherever it stops,
			// as he does at his camp with no one near
			bool stand = (hildir || !sitting);
			modelAnimator.SetBool(StandParameter, stand);
			if (lookAt != null)
			{
				if (near != null && !moving && !shaking && (!sitting || hildir))
				{
					lookAt.SetLoockAtTarget(near.GetHeadPoint());
				}
				else
				{
					lookAt.ResetTarget();
				}
			}
			wasSitting = sitting;
			wasMoving = moving;
			wasShaking = shaking;
			wasFollowing = sitsAsDvergr;
			if (walkWeight > 0.001f)
			{
				FollowWalk(walkWeight);
			}
			if (armWeight > 0.001f)
			{
				HangArms(armWeight);
			}
			LookAtNear(sitsAsDvergr, near);
			if (Reveal)
			{
				Trace(speed, armsHang);
			}
		}

		/// <summary>
		/// Logs each change in what poses the model and the Dvergr while they're shown side by side (see Reveal), frame by
		/// frame, to find what makes them twitch - whether it walks, sits or shakes hands, whether each one's arms hang,
		/// what it holds, the clips each plays, and any sudden turn or step of the Dvergr itself
		/// </summary>
		/// <param name="speed">How fast the Dvergr moves over the ground, in meters a second</param>
		/// <param name="armsHang">Whether Hildir's arms hang this frame</param>
		private void Trace(float speed, bool armsHang)
		{
			if (traceRound != TraceRound)
			{
				traceRound = TraceRound;
				traced = 0;
				lastTrace = "";
			}
			if (traced >= TraceMost)
			{
				return;
			}
			if (sheathe == null)
			{
				sheathe = GetComponent<DvergrSheathe>();
			}
			if (life == null)
			{
				life = GetComponent<EnvoyLife>();
			}
			MonsterAI ai = character.GetBaseAI() as MonsterAI;
			string driver = (nview.IsOwner() ? "owned here" : "owned elsewhere") + ", " + ((life != null) ? life.DoingName : "no life") + ", look " + Yaw(character.m_lookDir) + ", move " + ((character.m_moveDir.sqrMagnitude > 0.0001f) ? Yaw(character.m_moveDir) : "none") + ((ai != null && ai.IsAlerted()) ? ", alerted" : "") + ((ai != null && ai.m_targetCreature != null) ? ", after " + ai.m_targetCreature.m_name : "") + " | ";
			string state = driver + "moving " + movingNow + ", sitting " + wasSitting + ", shaking " + wasShaking + ", Dvergr's arms " + ((sheathe != null && sheathe.Hanging) ? "hang" : "as animated") + ", Hildir's arms " + (armsHang ? "hang" : "as animated") + ", hands " + (EmptyHanded() ? "empty" : "holding") + ", following " + ((walkWeight >= 0.999f) ? "fully" : ((walkWeight <= 0.001f) ? "not" : "partly")) + " - Dvergr " + Clips(character.m_animator) + "; model " + Clips(modelAnimator);
			float yaw = transform.eulerAngles.y;
			float turn = Mathf.DeltaAngle(lastYaw, yaw);
			float step = Vector3.Distance(lastPosition, transform.position);
			string jump = ((Mathf.Abs(turn) > TraceTurn) ? " turned " + turn.ToString("F1") + " degrees to " + Mathf.RoundToInt(Mathf.Repeat(yaw, 360f)) : "") + ((step > TraceStep && !movingNow) ? " stepped " + step.ToString("F2") + " m" : "");
			lastYaw = yaw;
			lastPosition = transform.position;
			if (state == lastTrace && jump.Length == 0)
			{
				return;
			}
			lastTrace = state;
			traced++;
			Plugin.Log.LogInfo("vv_traderlook frame " + Time.frameCount + " speed " + speed.ToString("F2") + ": " + state + jump);
		}

		/// <summary>
		/// Hangs Hildir's arms at her sides as a Dvergr's hang with nothing in hand (see DvergrSheathe), blended over her
		/// own animation's arms by a weight
		/// </summary>
		/// <param name="weight">How far they hang, from 0 to 1</param>
		private void HangArms(float weight)
		{
			for (int i = 0; i < armBones.Length; i++)
			{
				armSaved[i] = armBones[i].localRotation;
			}
			DvergrSheathe.Hang(transform, upperArms, foreArms, hands, fingers, 0f);
			if (weight >= 0.999f)
			{
				return;
			}
			for (int i = 0; i < armBones.Length; i++)
			{
				armBones[i].localRotation = Quaternion.Slerp(armSaved[i], armBones[i].localRotation, weight);
			}
		}

		/// <summary>
		/// Turns Hildir's head toward a player near while she sits as the Dvergr - her LookAt turns it in her own
		/// animator's pass, which taking on the Dvergr's pose undoes - from side to side only, keeping the Dvergr's lift
		/// of the head, and easing round. Split between neck and head
		/// </summary>
		/// <param name="following">Whether she sits as the Dvergr</param>
		/// <param name="near">The player near, or null</param>
		private void LookAtNear(bool following, Player near)
		{
			if (!following || modelNeck == null || modelHead == null)
			{
				headTurn = 0f;
				return;
			}
			float target = 0f;
			if (near != null)
			{
				Vector3 toward = Vector3.ProjectOnPlane(near.GetHeadPoint() - modelHead.position, transform.up);
				if (toward.sqrMagnitude > 0.01f)
				{
					target = Mathf.Clamp(Vector3.SignedAngle(transform.forward, toward, transform.up), -HeadTurnMost, HeadTurnMost);
				}
			}
			headTurn = Mathf.MoveTowards(headTurn, target, HeadTurnRate * Time.deltaTime);
			if (Mathf.Abs(headTurn) < 0.01f)
			{
				return;
			}
			modelNeck.rotation = Quaternion.AngleAxis(headTurn * NeckShare, transform.up) * modelNeck.rotation;
			modelHead.rotation = Quaternion.AngleAxis(headTurn * (1f - NeckShare), transform.up) * modelHead.rotation;
		}

		/// <summary>
		/// Gives the way a direction points across the ground, in whole degrees clockwise from north, for Trace
		/// </summary>
		/// <param name="direction">The direction</param>
		/// <returns>The degrees</returns>
		private static string Yaw(Vector3 direction)
		{
			return(Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 360f)).ToString());
		}

		/// <summary>
		/// Describes what the model and the Dvergr under it are doing, for TraderLookCommand - the model, whether the
		/// Dvergr sits, moves or shakes hands, how far the model follows it, and the clips each animator plays
		/// </summary>
		/// <returns>The description</returns>
		internal string Describe()
		{
			if (!ready || dressed == null || character == null)
			{
				return("not dressed");
			}
			string what = ((model == Merchant.HildirModel) ? "Hildir" : "Haldor");
			string flags = (wasSitting ? " sitting" : "") + (wasMoving ? " moving" : "") + (wasShaking ? " shaking hands" : "") + (wasFollowing ? " sitting as the Dvergr" : "") + ((armWeight > 0.001f) ? " arms hanging " + armWeight.ToString("F2") : "") + (EmptyHanded() ? "" : " holding something");
			return(what + "," + ((flags.Length > 0) ? flags : " standing") + ", following " + walkWeight.ToString("F2") + " - Dvergr playing " + Clips(character.m_animator) + ", model playing " + Clips(modelAnimator) + (modelAnimator.IsInTransition(0) ? " (in a transition)" : ""));
		}

		/// <summary>
		/// Lists the clips an animator plays on its first layer, with their weights
		/// </summary>
		/// <param name="animator">The animator</param>
		/// <returns>The clips</returns>
		private static string Clips(Animator animator)
		{
			if (animator == null)
			{
				return("nothing");
			}
			List<string> names = new List<string>();
			for (int layer = 0; layer < animator.layerCount; layer++)
			{
				foreach (AnimatorClipInfo clip in animator.GetCurrentAnimatorClipInfo(layer))
				{
					if (clip.clip != null && clip.weight > 0.05f)
					{
						names.Add(clip.clip.name + " " + clip.weight.ToString("F2") + ((layer > 0) ? " (layer " + layer + " at " + animator.GetLayerWeight(layer).ToString("F2") + ")" : ""));
					}
				}
			}
			return((names.Count > 0) ? string.Join(", ", names) : "nothing");
		}

		/// <summary>
		/// Checks whether the model's animator plays its own idle, or is going into it - not a gesture
		/// </summary>
		/// <returns>True when it does</returns>
		private bool InOwnIdle()
		{
			AnimatorStateInfo state = (modelAnimator.IsInTransition(0) ? modelAnimator.GetNextAnimatorStateInfo(0) : modelAnimator.GetCurrentAnimatorStateInfo(0));
			return(state.shortNameHash == IdleState);
		}

		/// <summary>
		/// Poses the model as the Dvergr is posed, blended over the model's own pose by a weight - Hildir's bones turned
		/// and her hips placed as the Dvergr's own, and Haldor's each turned from his standing pose as far as the Dvergr's
		/// is turned from the Dvergr's, parents first, his hips moving up and down as the Dvergr's move, to scale
		/// </summary>
		/// <param name="weight">How far to follow, from 0 to 1</param>
		private void FollowWalk(float weight)
		{
			// Where the model stands from the Dvergr, beside it while it's shown (see Reveal)
			Vector3 shift = dressed.transform.position - transform.position;
			if (model == Merchant.HildirModel)
			{
				// Her hips take the Dvergr's place and turn as they stand under the creature, since the skeleton above them is
				// turned about in her model, and the bones below take the Dvergr's own turns
				modelHip.position = Vector3.Lerp(modelHip.position, dvergrHip.position + shift, weight);
				modelHip.rotation = ((weight >= 0.999f) ? dvergrHip.rotation : Quaternion.Slerp(modelHip.rotation, dvergrHip.rotation, weight));
				for (int i = 0; i < modelBones.Length; i++)
				{
					if (modelBones[i] == modelHip)
					{
						continue;
					}
					modelBones[i].localRotation = ((weight >= 0.999f) ? dvergrBones[i].localRotation : Quaternion.Slerp(modelBones[i].localRotation, dvergrBones[i].localRotation, weight));
				}
				return;
			}
			Quaternion root = transform.rotation;
			Quaternion rootInverse = Quaternion.Inverse(root);
			Vector3 hipShift = (transform.InverseTransformPoint(dvergrHip.position) - dvergrHipRest) * hipScale;
			Vector3 hipTarget = transform.TransformPoint(modelHipRest + hipShift) + shift;
			modelHip.position = Vector3.Lerp(modelHip.position, hipTarget, weight);
			for (int i = 0; i < modelBones.Length; i++)
			{
				Quaternion turned = rootInverse * dvergrBones[i].rotation * dvergrRestInverse[i];
				Quaternion target = root * turned * modelRest[i];
				modelBones[i].rotation = ((weight >= 0.999f) ? target : Quaternion.Slerp(modelBones[i].rotation, target, weight));
			}
		}
	}

	/// <summary>
	/// When a Dvergr trader's model follows the Dvergr's walk (see DvergrTraderLook)
	/// </summary>
	internal static class DvergrTraderPace
	{
		/// <summary>
		/// How fast the Dvergr has to move for the model to start following its walk, how slow before it stops, in
		/// meters a second, and how long it has to stay that slow, in seconds - apart, so a Dvergr shuffling as it turns,
		/// or a speed other clients work out from its moves, doesn't flick the model between its own pose and the walk
		/// </summary>
		internal const float StartSpeed = 0.6f;
		internal const float StopSpeed = 0.2f;
		internal const float StopHold = 0.5f;

		/// <summary>
		/// Works out whether the Dvergr walks, for the model to follow it - starting once it's faster than StartSpeed, and
		/// stopping once it has been no faster than StopSpeed for StopHold
		/// </summary>
		/// <param name="was">Whether it walked on the last update</param>
		/// <param name="speed">How fast it moves over the ground, in meters a second</param>
		/// <param name="slowFor">How long it has been no faster than StopSpeed, in seconds</param>
		/// <returns>True while it walks</returns>
		internal static bool Moving(bool was, float speed, float slowFor)
		{
			if (was)
			{
				return(speed > StopSpeed || slowFor < StopHold);
			}
			return(speed > StartSpeed);
		}
	}
}
