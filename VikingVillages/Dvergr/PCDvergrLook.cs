using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shows a PC Dvergr (see PCDvergr) as a Dvergr rogue, on every client - a Dvergr's model over the viking's hidden
	/// body, each of its bones turning with the player's bone it's paired with (see PCDvergrBones), so it does whatever
	/// the viking does with the player's own animations. What the viking holds and slings on its back shows on the
	/// Dvergr's hands and back, and what it wears stays hidden under the rogue's suit. Its corpse wears the look too
	/// </summary>
	/// <remarks>
	/// It runs after VikingPoses and HandshakePose, which bend the viking's bones in late updates of their own
	/// </remarks>
	[DefaultExecutionOrder(10002)]
	internal class PCDvergrLook : MonoBehaviour
	{
		/// <summary>
		/// The prefabs the skeletons, the model, its suit and its hair come from
		/// </summary>
		private const string PlayerPrefab = "Player";
		private const string DvergrPrefab = "Dverger";
		private const string SuitPrefab = "DvergerSuitArbalest";
		private const string MansHairPrefab = "DvergerHairMale";
		private const string WomansHairPrefab = "DvergerHairFemale";

		/// <summary>
		/// The child of the Dvergr's prefab holding its model, the mesh of its body, the child of a piece of its gear that
		/// it wears, and the name the model's given on the viking
		/// </summary>
		private const string VisualChild = "Visual";
		private const string BodyMesh = "dvergr";
		private const string SkinChild = "attach_skin";
		private const string ModelName = "PCDvergrModel";

		/// <summary>
		/// The player's breath in the cold, and where it leaves a Dvergr's mouth, from its head bone, in meters
		/// </summary>
		private const string BreathChild = "Breath Particles";
		private static readonly Vector3 BreathSpot = new Vector3(0f, 0.04f, 0.2f);

		/// <summary>
		/// How far the top of a Dvergr's head is above its head bone, in meters
		/// </summary>
		private const float HeadTop = 0.25f;

		/// <summary>
		/// How fast the hips move between standing on the Dvergr's own legs and staying where the viking's are, as a share a
		/// second
		/// </summary>
		private const float OffFeetRate = 4f;

		/// <summary>
		/// How near the camera the feet are set on the ground, how far above each the look for the ground starts, both in
		/// meters, and the layers that are ground, the ones the game places a player's feet on (see
		/// CharacterAnimEvent.UpdateFootIK)
		/// </summary>
		private const float GroundedReach = 64f;
		private const float GroundLookUp = 0.4f;
		private static int groundMask;

		/// <summary>
		/// The equipment visuals of every body wearing the look, whose armor and hair stay hidden (see PCDvergrGearPatch)
		/// </summary>
		private static readonly HashSet<VisEquipment> Dressed = new HashSet<VisEquipment>();

		/// <summary>
		/// The two skeletons at rest, measured from their prefabs the first time a PC Dvergr shows
		/// </summary>
		private static Dictionary<string, RestBone> playerRest;
		private static Dictionary<string, RestBone> dvergrRest;

		/// <summary>
		/// A bone at rest, from its prefab's root
		/// </summary>
		private struct RestBone
		{
			public Vector3 Position;
			public Quaternion Rotation;
			public float Scale;
		}

		private VisEquipment gear;
		private Character character;
		private VikingPoses poses;
		private Transform[] from;
		private Transform[] to;
		private Quaternion[] offsets;
		private Transform hip;
		private Transform head;
		private Transform[] playerThighs;
		private Transform[] thighs;
		private Transform[] shins;
		private Transform[] playerFeet;
		private Transform[] feet;
		private int posedFrame = -1;
		private float scale = 1f;
		private float offFeet;
		private bool dressed;

		/// <summary>
		/// Checks whether a body wears the look
		/// </summary>
		/// <param name="visual">The body's equipment visuals</param>
		/// <returns>True when it does</returns>
		public static bool Wears(VisEquipment visual)
		{
			return(Dressed.Count > 0 && Dressed.Contains(visual));
		}

		/// <summary>
		/// Dresses a viking or a corpse as a Dvergr when its ZDO says it's a PC Dvergr's - on a client that draws it, once
		/// everything on it has woken
		/// </summary>
		/// <param name="instance">Its game object</param>
		public static void Attach(GameObject instance)
		{
			ZNetView view = instance.GetComponent<ZNetView>();
			if (view == null || !PCDvergr.HasLook(view.GetZDO()) || ZNet.instance == null || ZNet.instance.IsDedicated() || instance.GetComponent<PCDvergrLook>() != null)
			{
				return;
			}
			PCDvergrLook look = instance.AddComponent<PCDvergrLook>();
			if (!look.Dress(view.GetZDO().GetInt(PCDvergr.Key, 0)))
			{
				Plugin.Log.LogWarning("A PC Dvergr at " + Coords.Of(instance.transform.position) + " couldn't be given a Dvergr's model - it shows as a viking");
				Destroy(look);
			}
		}

		/// <summary>
		/// Forgets the body as it unloads
		/// </summary>
		private void OnDestroy()
		{
			if (!ReferenceEquals(gear, null))
			{
				Dressed.Remove(gear);
			}
		}

		/// <summary>
		/// Puts the model on over the viking's body, hiding the body
		/// </summary>
		/// <param name="mark">Whether it's a man or a woman (see PCDvergr.Key)</param>
		/// <returns>False when something it needs can't be found</returns>
		private bool Dress(int mark)
		{
			gear = GetComponent<VisEquipment>();
			character = GetComponent<Character>();
			poses = GetComponent<VikingPoses>();
			if (gear == null || gear.m_bodyModel == null || gear.m_visual == null || !MeasureRest())
			{
				return(false);
			}
			GameObject model = MakeModel();
			if (model == null)
			{
				return(false);
			}
			if (!PairBones(model))
			{
				Destroy(model);
				return(false);
			}
			SkinnedMeshRenderer body = model.transform.Find(BodyMesh).GetComponent<SkinnedMeshRenderer>();
			Wear(body, SuitPrefab);
			Wear(body, ((mark == PCDvergr.Woman) ? WomansHairPrefab : MansHairPrefab));
			MoveJoints(BonesByName(model.transform));
			gear.m_bodyModel.enabled = false;
			Dressed.Add(gear);
			if (character != null)
			{
				Character dvergr = ZNetScene.instance.GetPrefab(DvergrPrefab).GetComponent<Character>();
				character.m_name = ((dvergr != null) ? dvergr.m_name : character.m_name);
				if (character.m_animator != null)
				{
					// Its body is hidden, so it would stop animating as though it were out of sight of the camera
					character.m_animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				}
			}
			// The model is hidden from afar with the rest of the viking
			gear.UpdateLodgroup();
			dressed = true;
			Follow();
			return(true);
		}

		/// <summary>
		/// Measures the player's and the Dvergr's skeletons at rest, from their prefabs
		/// </summary>
		/// <returns>False when a prefab can't be found</returns>
		private static bool MeasureRest()
		{
			if (playerRest != null && dvergrRest != null)
			{
				return(true);
			}
			GameObject player = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(PlayerPrefab) : null);
			GameObject dvergr = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(DvergrPrefab) : null);
			if (player == null || dvergr == null)
			{
				return(false);
			}
			playerRest = Measure(player.transform);
			dvergrRest = Measure(dvergr.transform);
			return(true);
		}

		/// <summary>
		/// Measures every transform under a prefab, from its root
		/// </summary>
		/// <param name="root">The prefab's root</param>
		/// <returns>The transforms at rest, by name, the first of each name</returns>
		private static Dictionary<string, RestBone> Measure(Transform root)
		{
			Dictionary<string, RestBone> rest = new Dictionary<string, RestBone>();
			Quaternion undo = Quaternion.Inverse(root.rotation);
			foreach (KeyValuePair<string, Transform> bone in BonesByName(root))
			{
				rest[bone.Key] = new RestBone { Position = root.InverseTransformPoint(bone.Value.position), Rotation = undo * bone.Value.rotation, Scale = bone.Value.lossyScale.y / root.lossyScale.y };
			}
			return(rest);
		}

		/// <summary>
		/// Makes a copy of the Dvergr's model under the viking's body, at a Dvergr's own size, with nothing of its own
		/// running
		/// </summary>
		/// <returns>The model, or null when it can't be found</returns>
		private GameObject MakeModel()
		{
			Transform source = ZNetScene.instance.GetPrefab(DvergrPrefab).transform.Find(VisualChild);
			if (source == null || source.Find(BodyMesh) == null || source.Find(BodyMesh).GetComponent<SkinnedMeshRenderer>() == null)
			{
				return(null);
			}
			// Made under an inactive holder, so none of the copy's components wake up looking for the creature they belong to
			GameObject holder = new GameObject(ModelName + "Holder");
			holder.SetActive(false);
			GameObject model = Instantiate(source.gameObject, holder.transform);
			model.name = ModelName;
			foreach (MonoBehaviour behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
			{
				DestroyImmediate(behaviour);
			}
			foreach (LODGroup group in model.GetComponentsInChildren<LODGroup>(true))
			{
				DestroyImmediate(group);
			}
			foreach (Animator animator in model.GetComponentsInChildren<Animator>(true))
			{
				DestroyImmediate(animator);
			}
			Transform visual = gear.m_visual.transform;
			model.transform.SetParent(visual, false);
			model.transform.localPosition = Vector3.zero;
			model.transform.localRotation = Quaternion.identity;
			// The viking's body is shown a little smaller than it's built
			model.transform.localScale = source.localScale * (transform.lossyScale.y / visual.lossyScale.y);
			Destroy(holder);
			return(model);
		}

		/// <summary>
		/// Pairs the model's bones with the viking's, with the turn between each two at rest
		/// </summary>
		/// <param name="model">The model</param>
		/// <returns>False when one the model can't be placed without is missing</returns>
		private bool PairBones(GameObject model)
		{
			Dictionary<string, Transform> player = new Dictionary<string, Transform>();
			foreach (Transform bone in gear.m_bodyModel.bones)
			{
				if (bone != null)
				{
					player[bone.name] = bone;
				}
			}
			Dictionary<string, Transform> dvergr = BonesByName(model.transform);
			List<Transform> fromList = new List<Transform>();
			List<Transform> toList = new List<Transform>();
			List<Quaternion> offsetList = new List<Quaternion>();
			foreach (PCDvergrBones.Pair pair in PCDvergrBones.Pairs())
			{
				if (player.TryGetValue(pair.Player, out Transform follows) && dvergr.TryGetValue(pair.Dvergr, out Transform bone) && playerRest.ContainsKey(pair.Player) && dvergrRest.ContainsKey(pair.Dvergr))
				{
					fromList.Add(follows);
					toList.Add(bone);
					offsetList.Add(PCDvergrBones.Undo(playerRest[pair.Player].Rotation) * Posed(pair));
				}
			}
			from = fromList.ToArray();
			to = toList.ToArray();
			offsets = offsetList.ToArray();
			playerThighs = Find(player, PCDvergrBones.PlayerThighs);
			thighs = Find(dvergr, PCDvergrBones.DvergrThighs);
			shins = Find(dvergr, PCDvergrBones.DvergrShins);
			playerFeet = Find(player, PCDvergrBones.PlayerFeet);
			feet = Find(dvergr, PCDvergrBones.DvergrFeet);
			dvergr.TryGetValue(PCDvergrBones.DvergrHip, out hip);
			dvergr.TryGetValue("head", out head);
			if (playerThighs == null || thighs == null || shins == null || playerFeet == null || feet == null || hip == null || head == null)
			{
				return(false);
			}
			scale = RestHeight(dvergrRest, PCDvergrBones.DvergrThighs) / RestHeight(playerRest, PCDvergrBones.PlayerThighs);
			return(true);
		}

		/// <summary>
		/// Gets how a Dvergr's bone is turned when it stands the way the player's body rests
		/// </summary>
		/// <param name="pair">The bone and the player's it follows</param>
		/// <returns>Its turn, from the character's root</returns>
		private static Quaternion Posed(PCDvergrBones.Pair pair)
		{
			Quaternion rest = dvergrRest[pair.Dvergr].Rotation;
			if (pair.PlayerFrom == null || !playerRest.TryGetValue(pair.PlayerFrom, out RestBone playerStart) || !playerRest.TryGetValue(pair.PlayerTo, out RestBone playerEnd) || !dvergrRest.TryGetValue(pair.DvergrFrom, out RestBone dvergrStart) || !dvergrRest.TryGetValue(pair.DvergrTo, out RestBone dvergrEnd))
			{
				return(rest);
			}
			return(PCDvergrBones.Turn(dvergrEnd.Position - dvergrStart.Position, playerEnd.Position - playerStart.Position) * rest);
		}

		/// <summary>
		/// Gets the average height of some bones at rest
		/// </summary>
		/// <param name="rest">The skeleton at rest</param>
		/// <param name="names">The bones' names</param>
		/// <returns>The height, in meters</returns>
		private static float RestHeight(Dictionary<string, RestBone> rest, string[] names)
		{
			float sum = 0f;
			foreach (string name in names)
			{
				sum += rest[name].Position.y;
			}
			return(sum / names.Length);
		}

		/// <summary>
		/// Finds bones by name
		/// </summary>
		/// <param name="bones">The skeleton's bones, by name</param>
		/// <param name="names">The names</param>
		/// <returns>The bones in the names' order, or null when one is missing</returns>
		private static Transform[] Find(Dictionary<string, Transform> bones, string[] names)
		{
			Transform[] found = new Transform[names.Length];
			for (int i = 0; i < names.Length; i++)
			{
				if (!bones.TryGetValue(names[i], out found[i]))
				{
					return(null);
				}
			}
			return(found);
		}

		/// <summary>
		/// Lists every transform under one by name, the first of each name found
		/// </summary>
		/// <param name="root">The transform</param>
		/// <returns>The transforms, by name</returns>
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
		/// Puts a piece of a Dvergr's gear on the model, the way the game puts on what's fitted to a body's bones (see
		/// VisEquipment.AttachArmor)
		/// </summary>
		/// <param name="body">The model's body</param>
		/// <param name="prefab">The piece's prefab name</param>
		private static void Wear(SkinnedMeshRenderer body, string prefab)
		{
			GameObject item = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			Transform skin = ((item != null) ? item.transform.Find(SkinChild) : null);
			if (skin == null)
			{
				Plugin.Log.LogWarning("Couldn't find " + prefab + " for a PC Dvergr, who goes without it");
				return;
			}
			GameObject worn = Instantiate(skin.gameObject, body.transform.position, body.transform.parent.rotation, body.transform.parent);
			worn.SetActive(true);
			foreach (SkinnedMeshRenderer renderer in worn.GetComponentsInChildren<SkinnedMeshRenderer>())
			{
				renderer.rootBone = body.rootBone;
				renderer.bones = body.bones;
			}
			VisEquipment.CleanupInstance(worn);
		}

		/// <summary>
		/// Has the viking's equipment show in the Dvergr's hands and on its back, each spot as far from the Dvergr's bone as
		/// it is from the player's, and its breath leave the Dvergr's mouth
		/// </summary>
		/// <param name="bones">The model's transforms, by name</param>
		private void MoveJoints(Dictionary<string, Transform> bones)
		{
			gear.m_leftHand = Joint(gear.m_leftHand, "LeftHand", "l.hand", bones);
			gear.m_rightHand = Joint(gear.m_rightHand, "RightHand", "r.hand", bones);
			gear.m_backShield = Joint(gear.m_backShield, "Spine2", "spine3", bones);
			gear.m_backMelee = Joint(gear.m_backMelee, "Spine2", "spine3", bones);
			gear.m_backTwohandedMelee = Joint(gear.m_backTwohandedMelee, "Spine2", "spine3", bones);
			gear.m_backBow = Joint(gear.m_backBow, "Spine2", "spine3", bones);
			gear.m_backAtgeir = Joint(gear.m_backAtgeir, "Spine2", "spine3", bones);
			gear.m_backTool = Joint(gear.m_backTool, PCDvergrBones.PlayerHip, PCDvergrBones.DvergrHip, bones);
			Transform breath = Utils.FindChild(gear.m_visual.transform, BreathChild);
			if (breath != null)
			{
				Vector3 size = breath.lossyScale;
				Quaternion turn = PCDvergrBones.Undo(dvergrRest["head"].Rotation);
				Quaternion own = (playerRest.TryGetValue(BreathChild, out RestBone rest) ? rest.Rotation : Quaternion.identity);
				breath.SetParent(head, false);
				breath.localPosition = turn * BreathSpot / dvergrRest["head"].Scale;
				breath.localRotation = turn * own;
				breath.localScale = Vector3.one * (size.y / head.lossyScale.y);
			}
		}

		/// <summary>
		/// Makes the spot on the model for one of the places equipment shows on the viking, moving what already shows there
		/// </summary>
		/// <param name="joint">The place on the viking, or null</param>
		/// <param name="playerBone">The player's bone it's on</param>
		/// <param name="dvergrBone">The Dvergr's bone that follows it</param>
		/// <param name="bones">The model's transforms, by name</param>
		/// <returns>The spot on the model, or the viking's own when the model has none to match it</returns>
		private static Transform Joint(Transform joint, string playerBone, string dvergrBone, Dictionary<string, Transform> bones)
		{
			if (joint == null || !playerRest.TryGetValue(joint.name, out RestBone spot) || !playerRest.TryGetValue(playerBone, out RestBone onto) || !bones.TryGetValue(dvergrBone, out Transform bone))
			{
				return(joint);
			}
			PCDvergrBones.Pair pair = PCDvergrBones.Pairs().Find((PCDvergrBones.Pair each) => each.Dvergr == dvergrBone);
			Quaternion undo = PCDvergrBones.Undo(Posed(pair));
			Transform made = new GameObject(ModelName + "_" + joint.name).transform;
			made.SetParent(bone, false);
			made.localPosition = undo * (spot.Position - onto.Position) / dvergrRest[dvergrBone].Scale;
			made.localRotation = undo * spot.Rotation;
			made.localScale = Vector3.one * (spot.Scale / dvergrRest[dvergrBone].Scale);
			for (int i = joint.childCount - 1; i >= 0; i--)
			{
				joint.GetChild(i).SetParent(made, false);
			}
			return(made);
		}

		/// <summary>
		/// Poses the model as the viking is posed, once everything else has had its say in the viking's pose this frame
		/// </summary>
		private void LateUpdate()
		{
			Pose();
		}

		/// <summary>
		/// Checks whether a character wears the look, so it's the Dvergr's bones that show
		/// </summary>
		/// <param name="who">The character, or null</param>
		/// <returns>True when it does</returns>
		public static bool Wears(Character who)
		{
			return(who != null && who.TryGetComponent(out PCDvergrLook look) && look.dressed);
		}

		/// <summary>
		/// Poses a character's model for this frame ahead of its time, when it wears the look, so what's posed over it can
		/// be, like a handshake (see HandshakePose)
		/// </summary>
		/// <param name="who">The character, or null</param>
		public static void PoseNow(Character who)
		{
			if (who != null && who.TryGetComponent(out PCDvergrLook look))
			{
				look.Pose();
			}
		}

		/// <summary>
		/// Poses the model as the viking is posed, once a frame
		/// </summary>
		private void Pose()
		{
			if (!dressed || posedFrame == Time.frameCount)
			{
				return;
			}
			posedFrame = Time.frameCount;
			// A corpse lies where its bones fell
			bool off = (character == null || character.IsSwimming() || (poses != null && poses.OffFeet()));
			offFeet = Mathf.MoveTowards(offFeet, (off ? 1f : 0f), ((character == null) ? 1f : OffFeetRate * Time.deltaTime));
			Follow();
		}

		/// <summary>
		/// Turns each of the model's bones with the viking's and places its hips (see PCDvergrBones.HipSpot), with its feet
		/// on the ground when the viking's are
		/// </summary>
		private void Follow()
		{
			for (int i = 0; i < to.Length; i++)
			{
				to[i].rotation = from[i].rotation * offsets[i];
			}
			Vector3 playerMiddle = transform.InverseTransformPoint((playerThighs[0].position + playerThighs[1].position) * 0.5f);
			Vector3 target = transform.TransformPoint(PCDvergrBones.HipSpot(playerMiddle, scale, offFeet));
			hip.position += target - (thighs[0].position + thighs[1].position) * 0.5f;
			if (offFeet < 1f)
			{
				float shift = PCDvergrBones.FootShift(Sole(playerFeet, PCDvergrBones.PlayerFeet, playerRest), Sole(feet, PCDvergrBones.DvergrFeet, dvergrRest), scale, offFeet);
				hip.position += transform.TransformVector(new Vector3(0f, shift, 0f));
				StandOnGround();
			}
		}

		/// <summary>
		/// Lifts each of the Dvergr's feet that's in the ground onto it, bending its leg - the game sets the viking's feet
		/// on the ground under them, but the Dvergr's come down nearer together, where a slope or a step may be higher.
		/// Only as near the camera as the game places a player's feet
		/// </summary>
		private void StandOnGround()
		{
			Camera camera = Utils.GetMainCamera();
			if (character == null || !character.IsOnGround() || camera == null || Vector3.Distance(transform.position, camera.transform.position) > GroundedReach)
			{
				return;
			}
			for (int side = 0; side < thighs.Length; side++)
			{
				Transform heel = feet[side * 2];
				float sunk = Mathf.Max(Sunk(side * 2), Sunk(side * 2 + 1));
				float lift = PCDvergrBones.FootLift(sunk, offFeet);
				if (lift <= 0f)
				{
					continue;
				}
				Quaternion level = heel.rotation;
				Vector3 target = heel.position + Vector3.up * lift;
				Vector3 knee = PCDvergrBones.Knee(thighs[side].position, shins[side].position, heel.position, target, transform.forward);
				thighs[side].rotation = PCDvergrBones.Turn(shins[side].position - thighs[side].position, knee - thighs[side].position) * thighs[side].rotation;
				shins[side].rotation = PCDvergrBones.Turn(heel.position - shins[side].position, target - shins[side].position) * shins[side].rotation;
				heel.rotation = level;
			}
		}

		/// <summary>
		/// Measures how far one of the Dvergr's heels or toes is under the ground
		/// </summary>
		/// <param name="index">Its index in the feet's bones</param>
		/// <returns>How far, in meters, negative for over it or with no ground there</returns>
		private float Sunk(int index)
		{
			if (groundMask == 0)
			{
				groundMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			Vector3 spot = feet[index].position;
			if (!Physics.Raycast(spot + Vector3.up * GroundLookUp, Vector3.down, out RaycastHit hit, GroundLookUp * 2f, groundMask))
			{
				return(-1f);
			}
			return(hit.point.y + dvergrRest[PCDvergrBones.DvergrFeet[index]].Position.y * transform.lossyScale.y - spot.y);
		}

		/// <summary>
		/// Measures how far the lowest heel or toes are above where they rest
		/// </summary>
		/// <param name="bones">The feet's bones</param>
		/// <param name="names">Their names</param>
		/// <param name="rest">The skeleton at rest</param>
		/// <returns>How far, in meters, negative for below</returns>
		private float Sole(Transform[] bones, string[] names, Dictionary<string, RestBone> rest)
		{
			float lowest = float.MaxValue;
			for (int i = 0; i < bones.Length; i++)
			{
				lowest = Mathf.Min(lowest, transform.InverseTransformPoint(bones[i].position).y - rest[names[i]].Position.y);
			}
			return(lowest);
		}

		/// <summary>
		/// The top of the Dvergr, just above its head, where its health bar and speech bubbles go
		/// </summary>
		/// <param name="capsuleTop">The top of the viking's body's capsule</param>
		/// <returns>The point, never higher than the capsule's top</returns>
		public Vector3 TopPoint(Vector3 capsuleTop)
		{
			if (!dressed)
			{
				return(capsuleTop);
			}
			Vector3 top = head.position + Vector3.up * (HeadTop * transform.lossyScale.y);
			return((top.y < capsuleTop.y) ? top : capsuleTop);
		}
	}
}
