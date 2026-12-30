using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shows a PC Dvergr as a Dvergr rogue, and an NPC Dvergr in Haldor's or Hildir's model (see PCDvergr and
	/// PCDvergrModel), on every client - the model over the viking's hidden body, each of its bones turning with the
	/// player's bone it's paired with (see PCDvergrBones), so it does whatever the viking does with the player's own
	/// animations. What the viking holds and slings on its back shows on the Dvergr's hands and back, and what it wears
	/// stays hidden. Its corpse wears the look too
	/// </summary>
	/// <remarks>
	/// It runs after VikingPoses and HandshakePose, which bend the viking's bones in late updates of their own
	/// </remarks>
	[DefaultExecutionOrder(10002)]
	internal class PCDvergrLook : MonoBehaviour
	{
		/// <summary>
		/// The prefabs the player's skeleton and a Dvergr's name come from
		/// </summary>
		private const string PlayerPrefab = "Player";
		private const string DvergrPrefab = "Dverger";

		/// <summary>
		/// The name the model's given on the viking
		/// </summary>
		private const string ModelName = "PCDvergrModel";

		/// <summary>
		/// The start of the names of the cloth components that sway a skirt, the only ones a model keeps
		/// </summary>
		private const string ClothPrefix = "Magica";

		/// <summary>
		/// The player's breath in the cold
		/// </summary>
		private const string BreathChild = "Breath Particles";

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
		/// The body materials of starred Dvergr, by the model's prefab, their level and whether their hair is brown, shared by
		/// every one alike
		/// </summary>
		private static readonly Dictionary<string, Material> StarSkins = new Dictionary<string, Material>();

		/// <summary>
		/// The player's skeleton at rest, and each model's by the prefab it comes from, its bones by a Dvergr's names - measured
		/// the first time each shows
		/// </summary>
		private static Dictionary<string, RestBone> playerRest;
		private static readonly Dictionary<string, Dictionary<string, RestBone>> ModelRests = new Dictionary<string, Dictionary<string, RestBone>>();

		/// <summary>
		/// A bone at rest, from its prefab's root
		/// </summary>
		private struct RestBone
		{
			public Vector3 Position;
			public Quaternion Rotation;
			public float Scale;
		}

		private PCDvergrModel kind;
		private Dictionary<string, RestBone> dvergrRest;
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
		/// Dresses a viking or a corpse as a Dvergr when its ZDO says it's a PC or NPC Dvergr's - on a client that draws it,
		/// once everything on it has woken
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
			if (!look.Dress(view.GetZDO()))
			{
				Plugin.Log.LogWarning("A PC or NPC Dvergr at " + Coords.Of(instance.transform.position) + " couldn't be given a Dvergr's model - it shows as a viking");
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
		/// <param name="zdo">Its ZDO, which says what it looks like (see PCDvergr)</param>
		/// <returns>False when something it needs can't be found</returns>
		private bool Dress(ZDO zdo)
		{
			int mark = zdo.GetInt(PCDvergr.Key, 0);
			int color = zdo.GetInt(PCDvergr.ColorKey, 0);
			int mage = PCDvergrMage.Of(zdo);
			int home = PCDvergr.Home(zdo);
			kind = PCDvergrModel.For(mark);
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
			SkinnedMeshRenderer body = model.transform.Find(kind.Body).GetComponent<SkinnedMeshRenderer>();
			string[] pieces = PCDvergrModel.Wears(mark, mage, home);
			bool dyed = (pieces.Length > 0 && PCDvergr.OfDeepNorth(home));
			for (int i = 0; i < pieces.Length; i++)
			{
				GameObject worn = Wear(body, pieces[i]);
				if (i == 0 && dyed && worn != null)
				{
					DvergrSuits.DyeDeepNorth(worn, mage, color);
					PutBrim(body, worn, mage);
				}
				else if (i == 0 && mage == PCDvergrMage.None && worn != null)
				{
					DvergrSuits.DyeRogue(worn, VikingGear.Biomes[home].Biome, color);
				}
			}
			Color? hair = ((pieces.Length > 0) ? DvergrDyes.HairOf(VikingGear.Biomes[home].Biome) : null);
			if (hair.HasValue)
			{
				DvergrSuits.DyeHair(model, VikingGear.Biomes[home].Biome, hair.Value);
			}
			// Copies the body's skin, so it comes after the eyebrows on it are dyed
			ShowStars(body, zdo.GetInt(ZDOVars.s_level, 1), (hair.HasValue ? home : 0));
			if (mark == PCDvergr.Haldor)
			{
				HaldorRobe.Apply(model, color);
			}
			else if (mark == PCDvergr.Hildir)
			{
				DvergrTraderDress.Apply(model, color, VikingGear.Biomes[home].Biome);
			}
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
		/// Gives a starred Dvergr's body the skin and glowing eyes the game's Dvergr have at its level, the way the game's
		/// LevelEffects.SetupLevelVisualization does - a model whose prefab has none for the level keeps its own
		/// </summary>
		/// <param name="body">The model's body</param>
		/// <param name="level">Its level, 1 with no stars</param>
		/// <param name="hair">The index of the biome its hair and eyebrows are dyed for, or 0 when they aren't</param>
		private void ShowStars(SkinnedMeshRenderer body, int level, int hair)
		{
			if (level <= 1)
			{
				return;
			}
			string key = kind.Prefab + level + " " + hair;
			if (!StarSkins.TryGetValue(key, out Material skin) || skin == null)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(kind.Prefab);
				LevelEffects effects = ((prefab != null) ? prefab.GetComponentInChildren<LevelEffects>(true) : null);
				if (effects == null || effects.m_levelSetups.Count < level - 1)
				{
					return;
				}
				LevelEffects.LevelSetup setup = effects.m_levelSetups[level - 2];
				skin = new Material(body.sharedMaterial);
				skin.SetFloat("_Hue", setup.m_hue);
				skin.SetFloat("_Saturation", setup.m_saturation);
				skin.SetFloat("_Value", setup.m_value);
				if (setup.m_setEmissiveColor)
				{
					skin.SetColor("_EmissionColor", setup.m_emissiveColor);
				}
				StarSkins[key] = skin;
			}
			Material[] materials = body.sharedMaterials;
			materials[0] = skin;
			body.sharedMaterials = materials;
		}

		/// <summary>
		/// Measures the player's and the model's skeletons at rest
		/// </summary>
		/// <returns>False when a prefab or the model's body can't be found</returns>
		private bool MeasureRest()
		{
			if (playerRest == null)
			{
				GameObject player = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(PlayerPrefab) : null);
				if (player == null)
				{
					return(false);
				}
				playerRest = Measure(player.transform);
			}
			if (!ModelRests.TryGetValue(kind.Prefab, out dvergrRest))
			{
				SkinnedMeshRenderer body = SourceBody(out Transform root);
				if (body == null)
				{
					return(false);
				}
				dvergrRest = (kind.RestsInBind ? MeasureBind(root, body, kind) : Measure(root));
				ModelRests[kind.Prefab] = dvergrRest;
			}
			return(true);
		}

		/// <summary>
		/// Finds the body of the model in the prefab it comes from
		/// </summary>
		/// <param name="root">Set to the prefab's root, or null</param>
		/// <returns>The body, or null when it can't be found</returns>
		private SkinnedMeshRenderer SourceBody(out Transform root)
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(kind.Prefab) : null);
			root = ((prefab != null) ? prefab.transform : null);
			Transform visual = ((root != null) ? root.Find(kind.Visual) : null);
			Transform body = ((visual != null) ? visual.Find(kind.Body) : null);
			return((body != null) ? body.GetComponent<SkinnedMeshRenderer>() : null);
		}

		/// <summary>
		/// Measures a body's skeleton as its mesh was fitted to it, from its prefab's root, turned to face ahead
		/// </summary>
		/// <param name="root">The prefab's root</param>
		/// <param name="body">The body</param>
		/// <param name="kind">The model it's part of</param>
		/// <returns>The bones at rest, by a Dvergr's names</returns>
		private static Dictionary<string, RestBone> MeasureBind(Transform root, SkinnedMeshRenderer body, PCDvergrModel kind)
		{
			Dictionary<string, RestBone> rest = new Dictionary<string, RestBone>();
			Matrix4x4 place = root.worldToLocalMatrix * body.transform.localToWorldMatrix;
			Matrix4x4[] binds = body.sharedMesh.bindposes;
			Transform[] bones = body.bones;
			for (int i = 0; i < bones.Length && i < binds.Length; i++)
			{
				if (bones[i] == null)
				{
					continue;
				}
				Matrix4x4 bone = place * binds[i].inverse;
				rest[kind.DvergrName(bones[i].name)] = new RestBone { Position = bone.GetColumn(3), Rotation = Quaternion.LookRotation(bone.GetColumn(2), bone.GetColumn(1)), Scale = bones[i].lossyScale.y / root.lossyScale.y };
			}
			if (FacesBack(rest))
			{
				foreach (string name in new List<string>(rest.Keys))
				{
					RestBone bone = rest[name];
					bone.Position = PCDvergrBones.HalfTurn * bone.Position;
					bone.Rotation = PCDvergrBones.HalfTurn * bone.Rotation;
					rest[name] = bone;
				}
			}
			return(rest);
		}

		/// <summary>
		/// Checks whether a skeleton faces backward, its toes behind its heel
		/// </summary>
		/// <param name="rest">The skeleton at rest, by a Dvergr's names</param>
		/// <returns>True when it does</returns>
		private static bool FacesBack(Dictionary<string, RestBone> rest)
		{
			return(rest.TryGetValue(PCDvergrBones.DvergrFeet[0], out RestBone heel) && rest.TryGetValue(PCDvergrBones.DvergrFeet[1], out RestBone toes) && toes.Position.z < heel.Position.z);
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
		/// Makes a copy of the model under the viking's body, at a Dvergr's own size and with a Dvergr's names for its bones,
		/// with nothing of its own running but the sway of its cloth
		/// </summary>
		/// <returns>The model, or null when it can't be found</returns>
		private GameObject MakeModel()
		{
			SkinnedMeshRenderer sourceBody = SourceBody(out Transform root);
			if (sourceBody == null)
			{
				return(null);
			}
			Transform source = root.Find(kind.Visual);
			// Made under an inactive holder, so none of the copy's components wake up looking for the creature they belong to
			GameObject holder = new GameObject(ModelName + "Holder");
			holder.SetActive(false);
			GameObject model = Instantiate(source.gameObject, holder.transform);
			model.name = ModelName;
			foreach (MonoBehaviour behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
			{
				if (behaviour == null || !behaviour.GetType().Name.StartsWith(ClothPrefix))
				{
					DestroyImmediate(behaviour);
				}
			}
			foreach (LODGroup group in model.GetComponentsInChildren<LODGroup>(true))
			{
				DestroyImmediate(group);
			}
			foreach (Animator animator in model.GetComponentsInChildren<Animator>(true))
			{
				DestroyImmediate(animator);
			}
			Transform without = ((kind.Without != null) ? model.transform.Find(kind.Without) : null);
			if (without != null)
			{
				DestroyImmediate(without.gameObject);
			}
			foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
			{
				bone.name = kind.DvergrName(bone.name);
			}
			Transform visual = gear.m_visual.transform;
			model.transform.localPosition = Vector3.zero;
			model.transform.localRotation = (StandsBackward(model.transform) ? PCDvergrBones.HalfTurn : Quaternion.identity);
			// The viking's body is shown a little smaller than it's built
			model.transform.localScale = source.localScale * (transform.lossyScale.y / visual.lossyScale.y);
			// Its cloth wakes as it's moved out from under the holder, measuring itself by how the model is turned
			model.transform.SetParent(visual, false);
			Destroy(holder);
			if (kind.RestsInBind)
			{
				Rest(model.transform);
			}
			return(model);
		}

		/// <summary>
		/// Checks whether a model's skeleton faces backward from the model
		/// </summary>
		/// <param name="model">The model, its bones by a Dvergr's names</param>
		/// <returns>True when its toes are behind its heel</returns>
		private static bool StandsBackward(Transform model)
		{
			Transform heel = Utils.FindChild(model, PCDvergrBones.DvergrFeet[0]);
			Transform toes = Utils.FindChild(model, PCDvergrBones.DvergrFeet[1]);
			return(heel != null && toes != null && model.InverseTransformPoint(toes.position).z < model.InverseTransformPoint(heel.position).z);
		}

		/// <summary>
		/// Puts each of a model's bones where it rests, so those that follow nothing, like a cape's, stay there
		/// </summary>
		/// <param name="model">The model</param>
		private void Rest(Transform model)
		{
			// Listed parents first, so moving one doesn't move another already placed
			foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
			{
				if (dvergrRest.TryGetValue(bone.name, out RestBone rest))
				{
					bone.position = transform.TransformPoint(rest.Position);
					bone.rotation = transform.rotation * rest.Rotation;
				}
			}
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
		private Quaternion Posed(PCDvergrBones.Pair pair)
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
		/// <returns>The piece on the model, or null when it can't be found</returns>
		private static GameObject Wear(SkinnedMeshRenderer body, string prefab)
		{
			GameObject item = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			Transform skin = ((item != null) ? item.transform.Find(DvergrSuits.SkinChild) : null);
			if (skin == null)
			{
				Plugin.Log.LogWarning("Couldn't find " + prefab + " for a PC Dvergr, who goes without it");
				return(null);
			}
			GameObject worn = Instantiate(skin.gameObject, body.transform.position, body.transform.parent.rotation, body.transform.parent);
			worn.SetActive(true);
			foreach (SkinnedMeshRenderer renderer in worn.GetComponentsInChildren<SkinnedMeshRenderer>())
			{
				renderer.rootBone = body.rootBone;
				renderer.bones = body.bones;
			}
			VisEquipment.CleanupInstance(worn);
			return(worn);
		}

		/// <summary>
		/// Puts the gold band on the brim of a Deep North mage's hat (see DvergrHatBrim)
		/// </summary>
		/// <param name="body">The model's body</param>
		/// <param name="suit">The mage's suit, on the model</param>
		/// <param name="mage">The kind of mage, None for a rogue, whose hood has no brim</param>
		private void PutBrim(SkinnedMeshRenderer body, GameObject suit, int mage)
		{
			if (mage == PCDvergrMage.None)
			{
				return;
			}
			string[] names = DvergrHatBrim.BoneNames;
			Transform[] bones = new Transform[names.Length];
			Matrix4x4[] binds = new Matrix4x4[names.Length];
			for (int i = 0; i < names.Length; i++)
			{
				bones[i] = System.Array.Find(body.bones, (Transform bone) => bone != null && bone.name == names[i]);
				if (bones[i] == null || !dvergrRest.TryGetValue(names[i], out RestBone rest))
				{
					Plugin.Log.LogWarning("Couldn't find the bone " + names[i] + " for a Dvergr mage's hat, which has no gold brim");
					return;
				}
				binds[i] = Matrix4x4.TRS(rest.Position, rest.Rotation, Vector3.one * rest.Scale).inverse;
			}
			DvergrHatBrim.Put(suit, mage, bones, binds);
		}

		/// <summary>
		/// Has the viking's equipment show in the Dvergr's hands and on its back, each spot as far from the Dvergr's bone as
		/// it is from the player's, and its breath leave the Dvergr's mouth
		/// </summary>
		/// <param name="bones">The model's transforms, by name</param>
		private void MoveJoints(Dictionary<string, Transform> bones)
		{
			Vector3 back = Vector3.back * kind.BackOut;
			gear.m_leftHand = Joint(gear.m_leftHand, "LeftHand", "l.hand", Vector3.zero, bones);
			gear.m_rightHand = Joint(gear.m_rightHand, "RightHand", "r.hand", Vector3.zero, bones);
			gear.m_backShield = Joint(gear.m_backShield, "Spine2", "spine3", back, bones);
			gear.m_backMelee = Joint(gear.m_backMelee, "Spine2", "spine3", back, bones);
			gear.m_backTwohandedMelee = Joint(gear.m_backTwohandedMelee, "Spine2", "spine3", back, bones);
			gear.m_backBow = Joint(gear.m_backBow, "Spine2", "spine3", back, bones);
			gear.m_backAtgeir = Joint(gear.m_backAtgeir, "Spine2", "spine3", back, bones);
			gear.m_backTool = Joint(gear.m_backTool, PCDvergrBones.PlayerHip, PCDvergrBones.DvergrHip, Vector3.right * kind.HipOut, bones);
			Transform breath = Utils.FindChild(gear.m_visual.transform, BreathChild);
			if (breath != null)
			{
				Vector3 size = breath.lossyScale;
				Quaternion turn = PCDvergrBones.Undo(dvergrRest["head"].Rotation);
				Quaternion own = (playerRest.TryGetValue(BreathChild, out RestBone rest) ? rest.Rotation : Quaternion.identity);
				breath.SetParent(head, false);
				breath.localPosition = turn * kind.Mouth / dvergrRest["head"].Scale;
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
		/// <param name="farther">How much farther from the bone than on the player it is, in meters, facing ahead</param>
		/// <param name="bones">The model's transforms, by name</param>
		/// <returns>The spot on the model, or the viking's own when the model has none to match it</returns>
		private Transform Joint(Transform joint, string playerBone, string dvergrBone, Vector3 farther, Dictionary<string, Transform> bones)
		{
			if (joint == null || !playerRest.TryGetValue(joint.name, out RestBone spot) || !playerRest.TryGetValue(playerBone, out RestBone onto) || !bones.TryGetValue(dvergrBone, out Transform bone))
			{
				return(joint);
			}
			PCDvergrBones.Pair pair = PCDvergrBones.Pairs().Find((PCDvergrBones.Pair each) => each.Dvergr == dvergrBone);
			Quaternion undo = PCDvergrBones.Undo(Posed(pair));
			Transform made = new GameObject(ModelName + "_" + joint.name).transform;
			made.SetParent(bone, false);
			made.localPosition = undo * (spot.Position - onto.Position + farther) / dvergrRest[dvergrBone].Scale;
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
			Vector3 top = head.position + Vector3.up * (kind.HeadTop * transform.lossyScale.y);
			return((top.y < capsuleTop.y) ? top : capsuleTop);
		}
	}
}
