using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A traveler's animal (see TravelerPets) - keeping by its traveler as they walk in, carrying them in, then waiting
	/// at its spot at the village's edge, or for a wolf, keeping by them wherever they go outdoors and waiting at the
	/// door of a house they go into. A valkyrie flies them in to open ground near the village's middle, then roosts on a
	/// roof, and comes down to them when they call her as they leave. It fights what its traveler fights and its
	/// traveler fights what it fights, turns on a player its traveler is angry at, and a player hurting it angers its
	/// traveler and the village. It goes with its traveler as they leave, and once they're gone it heads off out of
	/// sight too, the way they do, a valkyrie flying. Left to the village when its traveler dies, it's an ordinary tamed
	/// animal from then on. At a city, a wolf keeps to the farmhouse of one of its farms instead, lying down inside and
	/// getting up to fight (see Den), and a valkyrie lands her traveler outside the walls
	/// </summary>
	/// <remarks>
	/// Added to the animal as it loads on any client (see TravelerPetLoadPatch), and run on the client that owns it
	/// </remarks>
	internal class TravelerPet : MonoBehaviour
	{
		/// <summary>
		/// How often the animal looks to its traveler, in seconds
		/// </summary>
		private const float CheckInterval = 0.5f;

		/// <summary>
		/// How far the game's area aggravation reaches when a player hurts a creature, in meters (see
		/// Character.ApplyDamage)
		/// </summary>
		private const float AngerReach = 20f;

		/// <summary>
		/// Every traveler's animal loaded on this client, by its character, so the game's enemy checks find them fast
		/// </summary>
		private static readonly Dictionary<Character, TravelerPet> pets = new Dictionary<Character, TravelerPet>();

		private Character animal;
		private ZNetView nview;
		private MonsterAI ai;
		private float nextCheck;

		/// <summary>
		/// How near its traveler a saddled animal is for the traveler to be riding it - a valkyrie's seat is high on her
		/// back - and how far ahead of it a point it carries its traveler away toward is, walking and flying, in meters
		/// </summary>
		private const float CarryReach = 6f;
		private const float CarryStep = 30f;
		private const float FlyStep = 100f;

		/// <summary>
		/// The animal's traveler as last found, and whether the animal has headed off after it
		/// </summary>
		private Character owner;
		private bool departing;

		/// <summary>
		/// Whether the animal carries its traveler, riding it, where it carries them - into the village as they arrive, and
		/// away from it as they leave - and for a valkyrie, whether she lands there
		/// </summary>
		private bool carrying;
		private Vector3 carryTo;
		private bool carryLands;

		/// <summary>
		/// Whether the animal is a valkyrie, who flies her traveler in and out (see ValkyrieLink), rather than an animal
		/// that walks
		/// </summary>
		private bool flies;

		/// <summary>
		/// For a valkyrie - the open ground near the village's middle she lands her traveler on as they arrive, once it's
		/// been found, and as they leave, whether she's coming down to them when they call her, where she lands, and
		/// where they stood when that was found
		/// </summary>
		private bool hasLanding;
		private Vector3 landing;
		private bool answering;
		private Vector3 answerTo;
		private Vector3 answerFrom;

		/// <summary>
		/// How far a traveler can move from where they called their valkyrie before she finds open ground near them again,
		/// and on a client that doesn't run her, how near them and how near their height she has to have landed to count
		/// as come down, in meters
		/// </summary>
		private const float AnswerMove = 6f;
		private const float AnswerNear = 15f;
		private const float AnswerLevel = 2f;

		/// <summary>
		/// The ZDO key on a traveler noting they've called their valkyrie down as they leave (see VillageLife.LeaveJob)
		/// </summary>
		public static readonly int CalledKey = "vv_valkyrie_called".GetStableHashCode();

		/// <summary>
		/// The ZDO key on a valkyrie noting a viking of the village she flies her traveler into has shouted that she's
		/// coming (see Herald), and how near the village's edge she has to be for it, in meters
		/// </summary>
		private static readonly int HeraldedKey = "vv_valkyrie_heralded".GetStableHashCode();
		private const float HeraldReach = 60f;

		/// <summary>
		/// For a wolf at a city - how often it looks again for its den in the farmhouse when it found none, in seconds, how
		/// near the den across the ground and up or down it counts as there, in meters, how far off it can face from the
		/// den's way and still lie down, in degrees, how long it heads in before lying down wherever it got to, and how
		/// long it stays up after being hurt, in seconds, and how near an enemy gets it up, in meters
		/// </summary>
		private const float DenRetry = 10f;
		private const float DenReach = 0.6f;
		private const float DenLevel = 1f;
		private const float FaceAngle = 20f;
		private const float HeadInMax = 60f;
		private const float HurtWake = 15f;
		private const float WakeReach = 25f;

		/// <summary>
		/// For a wolf at a city - when it next looks for its den, as of this check whether it heads into the farmhouse to
		/// its den, where that is, whether it turns there to face the den's way, which way that is, and whether it lies
		/// down, since when it's been heading in, below 0 while it isn't, and when it was last hurt
		/// </summary>
		private float denLookAt;
		private bool headingIn;
		private Vector3 denTo;
		private bool turning;
		private Vector3 faceTo;
		private bool lieNow;
		private float headingSince = -1f;
		private float hurtAt = -1000f;

		/// <summary>
		/// The wolf's pose lying down on this client, while it's down or getting up, and whether its skeleton turned out
		/// not to take it
		/// </summary>
		private WolfLiePose pose;
		private bool poseFailed;

		/// <summary>
		/// Finds the traveler's animal a character is
		/// </summary>
		/// <param name="character">The character, or null</param>
		/// <returns>Its part as a traveler's animal, or null when it isn't one</returns>
		public static TravelerPet Of(Character character)
		{
			return((character != null && pets.TryGetValue(character, out TravelerPet pet)) ? pet : null);
		}

		/// <summary>
		/// Notes the animal and listens for it being hurt
		/// </summary>
		private void Awake()
		{
			animal = GetComponent<Character>();
			nview = GetComponent<ZNetView>();
			ai = GetComponent<MonsterAI>();
			flies = (Utils.GetPrefabName(gameObject) == ValkyrieLink.PrefabName);
			if (animal != null)
			{
				pets[animal] = this;
				animal.m_onDamaged += OnDamaged;
			}
		}

		/// <summary>
		/// Takes this off every traveler's animal loaded, for when the mod is turned off, leaving each an ordinary tamed
		/// animal
		/// </summary>
		public static void RemoveAll()
		{
			foreach (TravelerPet pet in new List<TravelerPet>(pets.Values))
			{
				if (pet != null)
				{
					Destroy(pet);
				}
			}
		}

		/// <summary>
		/// Puts this on every traveler's animal loaded, for when the mod is turned on, as each lost it when the mod was
		/// turned off, or loaded while it was
		/// </summary>
		public static void AddToLoaded()
		{
			foreach (Tameable tameable in Object.FindObjectsByType<Tameable>(FindObjectsSortMode.None))
			{
				ZNetView view = tameable.GetComponent<ZNetView>();
				if (view != null && view.IsValid() && TravelerPets.IsPet(view.GetZDO()) && tameable.GetComponent<TravelerPet>() == null)
				{
					tameable.gameObject.AddComponent<TravelerPet>();
				}
			}
		}

		/// <summary>
		/// Forgets the animal as it unloads
		/// </summary>
		private void OnDestroy()
		{
			if (animal != null)
			{
				pets.Remove(animal);
				animal.m_onDamaged -= OnDamaged;
			}
			if (pose != null)
			{
				Destroy(pose);
			}
		}

		/// <summary>
		/// Checks whether the animal has been left to the village, its traveler dead
		/// </summary>
		/// <returns>True when it has</returns>
		public bool Orphaned()
		{
			return(nview != null && nview.IsValid() && nview.GetZDO().GetBool(TravelerPets.OrphanKey));
		}

		/// <summary>
		/// Checks whether a player may ride a traveler's valkyrie, in debug mode, though she's still her traveler's - while
		/// she isn't carrying her traveler, coming down to them or heading off after them
		/// </summary>
		/// <returns>True when they may</returns>
		public bool DebugRideable()
		{
			return(Player.m_debugMode && flies && !carrying && !answering && !departing);
		}

		/// <summary>
		/// Checks whether the animal is heading off out of sight after its traveler, which the game's AI leaves to it (see
		/// TravelerPetMovePatch)
		/// </summary>
		/// <returns>True when it is</returns>
		public bool Departing()
		{
			return(departing);
		}

		/// <summary>
		/// Checks whether the animal carries its traveler riding it, which the game's AI leaves to it (see
		/// TravelerPetMovePatch)
		/// </summary>
		/// <param name="to">Set to where it carries them</param>
		/// <returns>True when it does</returns>
		public bool Carrying(out Vector3 to)
		{
			to = carryTo;
			return(carrying && !departing);
		}

		/// <summary>
		/// Checks whether a wolf is lying down, which the game's AI leaves still (see TravelerPetMovePatch)
		/// </summary>
		/// <returns>True when it is</returns>
		public bool Resting()
		{
			return(nview != null && nview.IsValid() && nview.GetZDO().GetBool(TravelerPets.LyingKey));
		}

		/// <summary>
		/// Checks whether a wolf at a city stands at its den turning to face the den's way before it lies down, which the
		/// game's AI leaves to it (see TravelerPetMovePatch)
		/// </summary>
		/// <param name="facing">Set to the way it turns to</param>
		/// <returns>True when it is</returns>
		public bool Turning(out Vector3 facing)
		{
			facing = faceTo;
			return(turning && !departing);
		}

		/// <summary>
		/// Checks whether a wolf at a city heads into the farmhouse to its den, which the game's AI leaves to it (see
		/// TravelerPetMovePatch)
		/// </summary>
		/// <param name="to">Set to its den</param>
		/// <returns>True when it does</returns>
		public bool HeadingIn(out Vector3 to)
		{
			to = denTo;
			return(headingIn && !departing);
		}

		/// <summary>
		/// Checks whether the animal walks through doors the way PC vikings do (see VikingDoors) - a wolf at a city with a
		/// den in a farmhouse, until it's left to the village
		/// </summary>
		/// <returns>True when it does</returns>
		public bool UsesDoors()
		{
			return(nview != null && nview.IsValid() && nview.GetZDO().GetVec3(TravelerPets.DenKey, Vector3.zero) != Vector3.zero && !Orphaned());
		}

		/// <summary>
		/// Flies a valkyrie carrying her traveler toward where she carries them, landing there as they arrive or to let
		/// them fight (see Carries), on the client that owns her, each AI update
		/// </summary>
		/// <param name="to">Where she carries them</param>
		/// <returns>False for an animal that walks</returns>
		public bool FlyTo(Vector3 to)
		{
			if (!flies)
			{
				return(false);
			}
			ValkyrieLink.Pilot(animal, to, carryLands);
			return(true);
		}

		/// <summary>
		/// Checks whether a valkyrie is coming down to her traveler, who's called her as they leave (see Answer), and where
		/// she lands - with nothing to fight, and only until they're on her
		/// </summary>
		/// <param name="to">Set to where she lands</param>
		/// <returns>True when she is</returns>
		public bool Answering(out Vector3 to)
		{
			to = answerTo;
			return(answering && !carrying && !departing && flies && ai != null && ai.m_targetCreature == null);
		}

		/// <summary>
		/// Flies a valkyrie down to where her traveler waits for her as they leave, landing there and staying until they
		/// get on, on the client that owns her, each AI update
		/// </summary>
		/// <param name="to">Where she lands</param>
		public void FlyDown(Vector3 to)
		{
			if (flies)
			{
				ValkyrieLink.Pilot(animal, to, true);
			}
		}

		/// <summary>
		/// Checks whether a valkyrie has come down to where her traveler called her to, for them to get on - landed there,
		/// on the client that runs her, or on another, landed near them on the ground rather than up on a roof
		/// </summary>
		/// <param name="traveler">Her traveler</param>
		/// <returns>True when she has, or for an animal that walks</returns>
		public bool Answered(Character traveler)
		{
			if (!flies)
			{
				return(true);
			}
			if (ValkyrieLink.IsFlying(animal))
			{
				return(false);
			}
			if (answering)
			{
				return(Utils.DistanceXZ(transform.position, answerTo) <= ValkyrieLink.ArriveRadius() + 1f);
			}
			return(traveler != null && Utils.DistanceXZ(transform.position, traveler.transform.position) <= AnswerNear && Mathf.Abs(transform.position.y - traveler.transform.position.y) <= AnswerLevel);
		}

		/// <summary>
		/// Flies a valkyrie off away from the village once her traveler has gone, on the client that owns her, each AI
		/// update - gone once no player is within TravelerPets.FlownGoneReach of her
		/// </summary>
		/// <returns>False for an animal that walks</returns>
		public bool FlyOff()
		{
			if (!flies)
			{
				return(false);
			}
			if (Player.GetClosestPlayer(transform.position, TravelerPets.FlownGoneReach) == null)
			{
				Plugin.Log.LogInfo("A traveler's " + Utils.GetPrefabName(gameObject) + " flew off after its traveler");
				nview.Destroy();
				return(true);
			}
			ValkyrieLink.Pilot(animal, AwayPoint(FlyStep), false);
			return(true);
		}

		/// <summary>
		/// Finds a point ahead of the animal away from the middle of the village its traveler visits, or straight ahead
		/// of it when that isn't loaded
		/// </summary>
		/// <param name="step">How far ahead, in meters</param>
		/// <returns>The point</returns>
		private Vector3 AwayPoint(float step)
		{
			Village village = Village.ForFarm(nview.GetZDO().GetVec3(TravelerPets.HostKey, Vector3.zero));
			Vector3 away = ((village != null) ? transform.position - village.Middle : transform.forward);
			away.y = 0f;
			away = ((away.sqrMagnitude > 0.01f) ? away.normalized : transform.forward);
			return(transform.position + away * step);
		}

		/// <summary>
		/// Checks whether the animal is angry at the players - while its traveler is, and never once it's the village's
		/// </summary>
		/// <returns>True when it is</returns>
		public bool Angry()
		{
			if (owner == null || Orphaned())
			{
				return(false);
			}
			BaseAI ownerAI = owner.GetBaseAI();
			return(ownerAI != null && ownerAI.IsAggravated());
		}

		/// <summary>
		/// Finds the animal's traveler, when it's loaded
		/// </summary>
		/// <returns>The traveler, or null</returns>
		private Character FindOwner()
		{
			ZDO traveler = TravelerPets.OwnerLink.Find(nview.GetZDO(), ZdoLink.LoadedCharacters());
			GameObject found = ((ZNetScene.instance != null && traveler != null) ? ZNetScene.instance.FindInstance(traveler.m_uid) : null);
			Character character = ((found != null) ? found.GetComponent<Character>() : null);
			return((character != null && !character.IsDead()) ? character : null);
		}

		/// <summary>
		/// Poses the animal lying down or standing on every client, as its ZDO says, and looks to the traveler every
		/// CheckInterval seconds on the animal's owner (see Think), noting whether it lies down
		/// </summary>
		private void Update()
		{
			if (animal == null || ai == null || nview == null || !nview.IsValid())
			{
				return;
			}
			Pose();
			if (Time.time < nextCheck || !nview.IsOwner() || animal.IsDead())
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			headingIn = false;
			turning = false;
			lieNow = false;
			Think(nview.GetZDO());
			SetLying(lieNow);
		}

		/// <summary>
		/// Lays the animal down on this client while its ZDO says it's lying (see WolfLiePose), and gets it back up once it
		/// isn't
		/// </summary>
		private void Pose()
		{
			bool down = (nview.GetZDO().GetBool(TravelerPets.LyingKey) && !animal.IsDead());
			if (down && pose == null && !poseFailed)
			{
				pose = WolfLiePose.Lay(animal);
				poseFailed = (pose == null);
			}
			else if (pose != null && !pose.Held)
			{
				pose.Lying = down;
			}
		}

		/// <summary>
		/// Notes in the animal's ZDO whether it's lying down, writing only a change, and stops it as it lies down
		/// </summary>
		/// <param name="down">Whether it's lying down</param>
		private void SetLying(bool down)
		{
			ZDO zdo = nview.GetZDO();
			if (zdo.GetBool(TravelerPets.LyingKey) == down)
			{
				return;
			}
			zdo.Set(TravelerPets.LyingKey, down);
			if (down)
			{
				ai.StopMoving();
			}
		}

		/// <summary>
		/// Looks to the traveler on the animal's owner - naming the animal once its traveler has a name, heading off once
		/// the traveler has gone, fighting what the traveler fights, and otherwise keeping to where it belongs (see Keep)
		/// </summary>
		/// <param name="zdo">The animal's ZDO, owned by this client</param>
		private void Think(ZDO zdo)
		{
			if (zdo.GetBool(TravelerPets.OrphanKey))
			{
				if (owner != null || ai.GetFollowTarget() != null)
				{
					owner = null;
					ai.SetFollowTarget(null);
					ai.SetPatrolPoint();
				}
				return;
			}
			owner = FindOwner();
			GiveName(zdo);
			carrying = Carries(zdo);
			if (carrying)
			{
				if (ai.GetFollowTarget() != null)
				{
					ai.SetFollowTarget(null);
				}
				Herald(zdo);
				return;
			}
			if (owner == null)
			{
				// Its traveler is gone once its time to leave has passed, whether it left in sight or out of reach
				if (NetTime.Now() >= zdo.GetLong(TravelerPets.LeaveAtKey, 0L))
				{
					Depart();
				}
				else
				{
					// A wolf at a city keeps to its den while its traveler is out of reach
					Den(zdo, null, -1, zdo.GetVec3(TravelerPets.SpotKey, transform.position));
				}
				return;
			}
			ShareTarget();
			if (ai.m_targetCreature != null)
			{
				return;
			}
			Keep(zdo);
		}

		/// <summary>
		/// Checks whether the animal's traveler rides it, working out where it carries them - as they arrive, to where the
		/// village's vikings walk back to (see Village.RallyPoint), or for a valkyrie, landing at her spot at the village's
		/// edge, and as they leave, on away from the village's middle, CarryStep ahead at a time, or FlyStep flying. A
		/// valkyrie with an enemy within VillageLife.DismountThreat of her traveler lands where she is, so they can get
		/// off and fight
		/// </summary>
		/// <param name="zdo">The animal's ZDO</param>
		/// <returns>True when its traveler rides it</returns>
		private bool Carries(ZDO zdo)
		{
			if (owner == null || !owner.m_nview.GetZDO().GetBool(TravelerPets.RidingKey) || Vector3.Distance(owner.transform.position, transform.position) > CarryReach)
			{
				return(false);
			}
			Village village = Village.ForFarm(zdo.GetVec3(TravelerPets.HostKey, Vector3.zero));
			if (village == null)
			{
				return(false);
			}
			bool leaving = owner.m_nview.GetZDO().GetBool(TravelerPets.LeavingKey);
			if (flies && Village.FindEnemyNear(owner.transform.position, VillageLife.DismountThreat) != null)
			{
				carryTo = transform.position;
				carryLands = true;
			}
			else if (flies)
			{
				carryTo = (leaving ? AwayPoint(FlyStep) : Landing(village, zdo));
				carryLands = !leaving;
			}
			else
			{
				carryTo = (leaving ? AwayPoint(CarryStep) : village.RallyPoint());
			}
			return(true);
		}

		/// <summary>
		/// Finds where a valkyrie lands her traveler as they arrive - open ground near the village's middle, clear of its
		/// buildings, trees and rocks (see ValkyrieLink.FindOpenGround) - or her spot at the village's edge when there's
		/// none, or always at a city, outside its walls, found once
		/// </summary>
		/// <param name="village">The village they visit</param>
		/// <param name="zdo">Her ZDO</param>
		/// <returns>Where she lands</returns>
		private Vector3 Landing(Village village, ZDO zdo)
		{
			if (!hasLanding)
			{
				hasLanding = true;
				if (village.IsCity() || !ValkyrieLink.FindOpenGround(village.Middle, out landing))
				{
					landing = zdo.GetVec3(TravelerPets.SpotKey, transform.position);
				}
			}
			return(landing);
		}

		/// <summary>
		/// Has a viking of the village a valkyrie flies her traveler into shout that she's coming, and from which way, once
		/// she's within HeraldReach of its edge and before she's in it - the nearest to her who's awake, not fighting and in
		/// the village. Only once, and not as she flies them away again
		/// </summary>
		/// <param name="zdo">Her ZDO, owned by this client</param>
		private void Herald(ZDO zdo)
		{
			if (!flies || zdo.GetBool(HeraldedKey) || !ValkyrieLink.IsFlying(animal) || owner == null || owner.m_nview.GetZDO().GetBool(TravelerPets.LeavingKey))
			{
				return;
			}
			Village village = Village.ForFarm(zdo.GetVec3(TravelerPets.HostKey, Vector3.zero));
			if (village == null)
			{
				return;
			}
			float outside = village.DistanceOutside(transform.position);
			if (outside > HeraldReach)
			{
				return;
			}
			// Once she's in the village, it's too late to see her coming
			if (outside <= 0f)
			{
				zdo.Set(HeraldedKey, true);
				return;
			}
			Character crier = Crier(village);
			if (crier == null)
			{
				return;
			}
			zdo.Set(HeraldedKey, true);
			string line = ValkyrieSightSpeech.Herald(ValkyrieSightSpeech.Direction(village.Middle, transform.position), Random.value);
			VikingSpeech.SayFirst(crier, line, VikingSpeech.CallTime, VikingSpeech.CallCull);
		}

		/// <summary>
		/// Finds the viking of a village nearest a valkyrie flying in, to shout that she's coming - a PC or NPC viking in
		/// the village, awake and not fighting, and not her own traveler
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The viking, or null when there's none</returns>
		private Character Crier(Village village)
		{
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(transform.position, HeraldReach + 80f, near);
			foreach (Character viking in near)
			{
				if (viking == owner || viking.IsDead() || !VikingCore.IsPlayerLikeViking(viking) || !village.Contains(viking.transform.position) || VikingSpeech.Asleep(viking))
				{
					continue;
				}
				BaseAI vikingAI = viking.GetBaseAI();
				if (vikingAI != null && vikingAI.GetTargetCreature() != null)
				{
					continue;
				}
				VillageLife life = viking.GetComponent<VillageLife>();
				if (life != null && life.IsTraveler())
				{
					continue;
				}
				float distance = Vector3.Distance(viking.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = viking;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Has a valkyrie come down to her traveler as they leave, once they've called her (see VillageLife.LeaveJob) - to
		/// open ground near them, found again should they move off from where she was called to
		/// </summary>
		private void Answer()
		{
			if (answering && Utils.DistanceXZ(owner.transform.position, answerFrom) <= AnswerMove)
			{
				return;
			}
			answering = true;
			answerFrom = owner.transform.position;
			if (!ValkyrieLink.FindOpenGround(answerFrom, out answerTo))
			{
				answerTo = answerFrom;
			}
		}

		/// <summary>
		/// Names the animal once its traveler has a name, with one of its kind's names that isn't its traveler's (see
		/// TravelerPets.PickName)
		/// </summary>
		/// <param name="zdo">The animal's ZDO, owned by this client</param>
		private void GiveName(ZDO zdo)
		{
			// A valkyrie has a name of her own from the start, which she tells players herself
			if (zdo.GetString(ZDOVars.s_tamedName).Length > 0 || flies)
			{
				return;
			}
			ZDO ownerZdo = TravelerPets.OwnerLink.Find(zdo, ZdoLink.LoadedCharacters());
			string ownerName = ((ownerZdo != null) ? Traveler.NameOf(ownerZdo) : "");
			TravelerPets.Kind kind = null;
			foreach (TravelerPets.Kind each in TravelerPets.Kinds.Values)
			{
				if (each.Prefab == Utils.GetPrefabName(gameObject))
				{
					kind = each;
				}
			}
			if (kind == null || ownerName.Length == 0)
			{
				return;
			}
			string name = TravelerPets.PickName(kind.Names, ownerName, Random.value);
			if (name.Length > 0)
			{
				zdo.Set(ZDOVars.s_tamedName, name);
				zdo.Set(ZDOVars.s_tamedNameAuthor, "");
			}
		}

		/// <summary>
		/// Has the animal take up the enemy its traveler fights when it has none of its own - however far off - and one
		/// the animal fights is taken up by the traveler in turn (see VillageLife.UpdateTraveler)
		/// </summary>
		private void ShareTarget()
		{
			MonsterAI ownerAI = owner.GetBaseAI() as MonsterAI;
			Character target = ((ownerAI != null) ? ownerAI.m_targetCreature : null);
			if (ai.m_targetCreature == null && target != null && !target.IsDead() && BaseAI.IsEnemy(animal, target))
			{
				ai.m_targetCreature = target;
				ai.SetAlerted(true);
			}
		}

		/// <summary>
		/// Gets the enemy the animal fights, for its traveler to take up
		/// </summary>
		/// <returns>The enemy, or null</returns>
		public Character Target()
		{
			return((ai != null && ai.m_targetCreature != null && !ai.m_targetCreature.IsDead()) ? ai.m_targetCreature : null);
		}

		/// <summary>
		/// Keeps the animal where it belongs while its traveler is in the village and isn't riding it - with the traveler
		/// as they leave, or for one they ride, waiting at its spot for them to get on, and with them as they walk in,
		/// then a wolf keeping by them outdoors and waiting at the door of a house they go into, and any other kind
		/// waiting at its spot at the village's edge. A valkyrie roosts on a roof instead (see ValkyrieLink.RoostSoon),
		/// flying down to defend the village and back up after, and comes down to her traveler when they call her as they
		/// leave (see Answer)
		/// </summary>
		/// <param name="zdo">The animal's ZDO, owned by this client</param>
		private void Keep(ZDO zdo)
		{
			ZDO ownerZdo = owner.m_nview.GetZDO();
			Village village = Village.ForFarm(zdo.GetVec3(TravelerPets.HostKey, Vector3.zero));
			if (flies && village != null)
			{
				zdo.Set(TravelerPets.SettledKey, true);
				if (ai.GetFollowTarget() != null)
				{
					ai.SetFollowTarget(null);
				}
				if (zdo.GetBool(ZDOVars.s_patrol))
				{
					ai.ResetPatrolPoint();
				}
				if (ownerZdo.GetBool(TravelerPets.LeavingKey))
				{
					// She stays where she roosts until they've called her
					if (ownerZdo.GetBool(CalledKey))
					{
						Answer();
					}
				}
				else
				{
					answering = false;
					ValkyrieLink.RoostSoon(animal);
				}
				return;
			}
			if (ownerZdo.GetBool(TravelerPets.LeavingKey) || village == null)
			{
				if (village != null && TravelerPets.IsRidden(animal))
				{
					Stay(zdo.GetVec3(TravelerPets.SpotKey, transform.position));
					return;
				}
				Follow();
				return;
			}
			if (!zdo.GetBool(TravelerPets.SettledKey))
			{
				// A valkyrie goes straight to her spot rather than coming in beside her traveler
				if (!flies && !village.Contains(owner.transform.position))
				{
					Follow();
					return;
				}
				zdo.Set(TravelerPets.SettledKey, true);
			}
			if (!zdo.GetBool(TravelerPets.FollowsKey))
			{
				Stay(zdo.GetVec3(TravelerPets.SpotKey, transform.position));
				return;
			}
			// At a city, a wolf keeps to the farmhouse of one of its farms, outside the walls day and night, rather than by
			// its traveler
			if (FarmSpot(village, zdo, out Vector3 farm))
			{
				Den(zdo, village, farmIndex, farm);
				return;
			}
			if (village.HouseAround(owner.transform.position, 0f, out VillagePaths.House house))
			{
				Stay(NearestDoorstep(house, owner.transform.position));
				return;
			}
			Follow();
		}

		/// <summary>
		/// The spot on a city's farm a wolf keeps to, once found, whether it has been looked for, and the farm's index in
		/// the city's plan, or -1
		/// </summary>
		private Vector3 farmSpot;
		private bool farmLooked;
		private int farmIndex = -1;

		/// <summary>
		/// Finds the spot a wolf visiting a city keeps to - the middle of one of the city's farms, picked by the wolf's ZDO
		/// so it keeps to the same one, on the navmesh - found once
		/// </summary>
		/// <param name="village">The village it visits</param>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when it isn't visiting a city, or the city's plan has no farm</returns>
		private bool FarmSpot(Village village, ZDO zdo, out Vector3 spot)
		{
			spot = farmSpot;
			if (farmLooked)
			{
				return(spot != Vector3.zero);
			}
			if (!village.IsCity())
			{
				return(false);
			}
			farmLooked = true;
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null || plan.Farms.Count == 0)
			{
				return(false);
			}
			farmIndex = (zdo.m_uid.GetHashCode() & 0x7FFFFFFF) % plan.Farms.Count;
			Vector2 middle = plan.Farms[farmIndex].Box.Center;
			Vector3 anchor = village.Zdo.GetPosition();
			spot = new Vector3(anchor.x + middle.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z + middle.y);
			if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, spot, 5f, Pathfinding.AgentType.Humanoid))
			{
				spot = valid;
			}
			farmSpot = spot;
			Plugin.Log.LogInfo("A traveler's " + Utils.GetPrefabName(gameObject) + " keeps to the farm at " + Coords.Of(spot) + " of " + VillageNames.Get(village));
			return(true);
		}

		/// <summary>
		/// Keeps a wolf visiting a city in the farmhouse of the farm it keeps to - heading in through its door to its den
		/// (see WolfDen), turning there to face the den's way and lying down, or lying down wherever it got to when it
		/// can't get there. It gets up to fight an enemy that comes within WakeReach, or once it's hurt, and heads back in
		/// after. Until its den is found, or when the farmhouse has no room for it, it waits around a spot
		/// </summary>
		/// <param name="zdo">The wolf's ZDO, owned by this client</param>
		/// <param name="village">The city, or null when its den isn't to be looked for</param>
		/// <param name="farm">The farm's index in the city's plan, or -1</param>
		/// <param name="fallback">The spot it waits around without a den</param>
		private void Den(ZDO zdo, Village village, int farm, Vector3 fallback)
		{
			if (!FindDen(zdo, village, farm))
			{
				Stay(fallback);
				return;
			}
			Vector3 den = zdo.GetVec3(TravelerPets.DenKey, Vector3.zero);
			if (ai.GetFollowTarget() != null)
			{
				ai.SetFollowTarget(null);
			}
			if (Roused())
			{
				headingSince = -1f;
				Stay(den);
				return;
			}
			if (zdo.GetBool(TravelerPets.LyingKey))
			{
				lieNow = true;
				return;
			}
			if (headingSince < 0f)
			{
				headingSince = Time.time;
			}
			bool there = (Utils.DistanceXZ(transform.position, den) <= DenReach && Mathf.Abs(transform.position.y - den.y) <= DenLevel);
			if (!there && Time.time - headingSince < HeadInMax)
			{
				headingIn = true;
				denTo = den;
				return;
			}
			Vector3 facing = Quaternion.Euler(0f, zdo.GetFloat(TravelerPets.DenYawKey, 0f), 0f) * Vector3.forward;
			if (there && !ai.IsLookingTowards(facing, FaceAngle))
			{
				turning = true;
				faceTo = facing;
				return;
			}
			if (!there)
			{
				Plugin.Log.LogInfo("A traveler's " + Utils.GetPrefabName(gameObject) + " couldn't get to its den at " + Coords.Of(den, "F1") + " in " + HeadInMax.ToString("F0") + "s, and lies down at " + Coords.Of(transform.position, "F1"));
			}
			headingSince = -1f;
			lieNow = true;
		}

		/// <summary>
		/// Finds a wolf's den in the farmhouse of the farm it keeps to, noting it in its ZDO - looking again every DenRetry
		/// seconds while there's none, as the farmhouse may not be loaded or built yet
		/// </summary>
		/// <param name="zdo">The wolf's ZDO, owned by this client</param>
		/// <param name="village">The city, or null when it isn't to be looked for</param>
		/// <param name="farm">The farm's index in the city's plan, or -1</param>
		/// <returns>True when its den is known</returns>
		private bool FindDen(ZDO zdo, Village village, int farm)
		{
			if (zdo.GetVec3(TravelerPets.DenKey, Vector3.zero) != Vector3.zero)
			{
				return(true);
			}
			if (village == null || farm < 0 || Time.time < denLookAt)
			{
				return(false);
			}
			denLookAt = Time.time + DenRetry;
			long start = PerfLog.Start();
			bool found = WolfDen.Find(village, farm, ai.m_pathAgentType, out Vector3 den, out float yaw);
			PerfLog.End(PerfLog.LifeGroup, "wolf den: find", start);
			if (!found)
			{
				return(false);
			}
			zdo.Set(TravelerPets.DenKey, den);
			zdo.Set(TravelerPets.DenYawKey, yaw);
			Plugin.Log.LogInfo("A traveler's " + Utils.GetPrefabName(gameObject) + " lies in the farmhouse at " + Coords.Of(den, "F1") + ", facing " + yaw.ToString("F0") + " degrees, of " + VillageNames.Get(village));
			return(true);
		}

		/// <summary>
		/// Checks whether a wolf at a city is up to fight - hurt within HurtWake seconds, or with an enemy within WakeReach,
		/// prey like a deer included, which it takes up
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Roused()
		{
			if (Time.time - hurtAt < HurtWake)
			{
				return(true);
			}
			Character enemy = Village.FindEnemyNear(transform.position, WakeReach, true);
			if (enemy == null || !BaseAI.IsEnemy(animal, enemy))
			{
				return(false);
			}
			ai.m_targetCreature = enemy;
			ai.SetAlerted(true);
			return(true);
		}

		/// <summary>
		/// Finds the doorstep of a house nearest a point - where a wolf waits for its traveler outside
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="point">The point</param>
		/// <returns>The doorstep, or the point when the house has none</returns>
		private static Vector3 NearestDoorstep(VillagePaths.House house, Vector3 point)
		{
			List<Vector3> steps = Village.Doorsteps(house);
			if (steps.Count == 0)
			{
				return(point);
			}
			steps.Sort((Vector3 a, Vector3 b) => Utils.DistanceXZ(a, point).CompareTo(Utils.DistanceXZ(b, point)));
			return(steps[0]);
		}

		/// <summary>
		/// Has the animal follow its traveler, the way a tamed animal follows a player
		/// </summary>
		private void Follow()
		{
			if (ai.GetFollowTarget() != owner.gameObject)
			{
				ai.ResetPatrolPoint();
				ai.SetFollowTarget(owner.gameObject);
			}
		}

		/// <summary>
		/// Has the animal wait around a spot, the way a tamed animal told to stay does, going back to it after a fight
		/// </summary>
		/// <param name="spot">The spot</param>
		private void Stay(Vector3 spot)
		{
			if (ai.GetFollowTarget() != null)
			{
				ai.SetFollowTarget(null);
			}
			if (!nview.GetZDO().GetBool(ZDOVars.s_patrol) || Utils.DistanceXZ(nview.GetZDO().GetVec3(ZDOVars.s_patrolPoint, Vector3.zero), spot) > 1f)
			{
				ai.SetPatrolPoint(spot);
			}
		}

		/// <summary>
		/// Has the animal head off out of sight now its traveler has gone (see TravelerPetLeavePatch)
		/// </summary>
		private void Depart()
		{
			if (departing)
			{
				return;
			}
			departing = true;
			ai.SetFollowTarget(null);
			ai.ResetPatrolPoint();
			Plugin.Log.LogInfo("A traveler's " + Utils.GetPrefabName(gameObject) + " is leaving after its traveler");
		}

		/// <summary>
		/// Notes when the animal was hurt, which gets a wolf lying in its den up (see Roused), and has a player hurting it
		/// count as hurting its traveler - angering the traveler however far off, and every viking near either of them, the
		/// way the game angers those near a viking a player hurts - on the client the animal is hurt on
		/// </summary>
		/// <param name="damage">The damage dealt</param>
		/// <param name="attacker">Who dealt it, or null</param>
		private void OnDamaged(float damage, Character attacker)
		{
			if (damage > 0f)
			{
				hurtAt = Time.time;
			}
			if (damage <= 0f || attacker == null || !attacker.IsPlayer() || Orphaned())
			{
				return;
			}
			Character traveler = FindOwner();
			if (traveler == null)
			{
				return;
			}
			BaseAI ownerAI = traveler.GetBaseAI();
			if (ownerAI != null)
			{
				ownerAI.SetAggravated(true, BaseAI.AggravatedReason.Damage);
			}
			BaseAI.AggravateAllInArea(traveler.transform.position, AngerReach, BaseAI.AggravatedReason.Damage);
			BaseAI.AggravateAllInArea(transform.position, AngerReach, BaseAI.AggravatedReason.Damage);
		}
	}
}
