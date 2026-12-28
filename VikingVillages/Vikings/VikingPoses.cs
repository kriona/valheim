using System.Collections;
using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC viking's everyday body language - a morning stretch, a yawn, a kiss, the head and hands moving as it speaks or
	/// listens, the player's conversational emotes and emotes of grief, any of the player's emotes in answer to theirs, sitting on the floor, lying in bed, sitting in a chair, a roar with a shout, a
	/// hammer swing and the player's short reach to use something - and on any seat, a sip from a tankard within reach,
	/// a stretch, a hand to its hair, a reach out in front of it and a glance around now and then (see SeatIdles)
	/// </summary>
	/// <remarks>
	/// The viking's owner, which runs its AI, starts each of them through the static calls, which keep the state in the
	/// viking's ZDO so every client plays it, including one that loads the viking later. The emotes are driven the way
	/// the player's are - each client watches an emote counter in the ZDO and sets the emote's trigger or bool on its own
	/// animator - while the bed and chair poses are the animator bools the player's ZSyncAnimation already syncs. The
	/// stretch (see StretchPose), the yawn (see YawnPose), the kiss (see KissPose), the sip (see DrinkPose), the talking head and hands (see
	/// TalkHands) and the seated glances (see SeatGlance) are bent onto the bones (see PoseBones) on
	/// every client once the animator has run, and put back at the end of the frame like ZombieLurch's. A client that becomes the viking's owner starts
	/// it standing, since its AI starts afresh
	/// </remarks>
	[DefaultExecutionOrder(10000)]
	internal class VikingPoses : MonoBehaviour
	{
		/// <summary>
		/// How the viking's head moves in a conversation
		/// </summary>
		public enum TalkMode
		{
			None,
			Speaking,
			Listening
		}

		/// <summary>
		/// On a PC viking, when its stretch started in ZNet time ticks, or 0
		/// </summary>
		private static readonly int StretchKey = "kriona.VikingVillages.vikingStretch".GetStableHashCode();

		/// <summary>
		/// On a PC viking, whether its stretch is one it does seated, which plays without standing up
		/// </summary>
		private static readonly int StretchSeatedKey = "kriona.VikingVillages.vikingStretchSeated".GetStableHashCode();

		/// <summary>
		/// On a PC viking, when its sip from a tankard started in ZNet time ticks, or 0, and where the tankard's stand is
		/// </summary>
		private static readonly int DrinkKey = "kriona.VikingVillages.vikingDrink".GetStableHashCode();
		private static readonly int DrinkAtKey = "kriona.VikingVillages.vikingDrinkAt".GetStableHashCode();

		/// <summary>
		/// On a PC viking, when its yawn started in ZNet time ticks, or 0
		/// </summary>
		private static readonly int YawnKey = "kriona.VikingVillages.vikingYawn".GetStableHashCode();

		/// <summary>
		/// On a PC viking, when its kiss started in ZNet time ticks, or 0, and who it kisses
		/// </summary>
		private static readonly int KissKey = "kriona.VikingVillages.vikingKiss".GetStableHashCode();
		private static readonly KeyValuePair<int, int> KissPartnerKey = ZDO.GetHashZDOID("kriona.VikingVillages.vikingKissPartner");

		/// <summary>
		/// The hearts a tamed boar shows when it's petted, without its sound, which a kiss shows one of, and how long
		/// it's kept before it's removed, in seconds, since it isn't networked
		/// </summary>
		private const string HeartEffect = "vfx_boar_love";
		private const float HeartLifetime = 5f;

		/// <summary>
		/// On a PC viking, its TalkMode
		/// </summary>
		private static readonly int TalkKey = "kriona.VikingVillages.vikingTalk".GetStableHashCode();

		/// <summary>
		/// On a PC viking, where the one it talks with was when its talk mode last changed, for it to turn toward them on
		/// a seat (see SeatTalk), or zero when it doesn't know
		/// </summary>
		private static readonly int TalkAtKey = "kriona.VikingVillages.vikingTalkAt".GetStableHashCode();

		/// <summary>
		/// On a PC viking, its emote - its name without "emote_", or "" for none - whether it plays once, when it
		/// started in ZNet time ticks, and a counter that goes up each time it changes
		/// </summary>
		private static readonly int EmoteKey = "kriona.VikingVillages.vikingEmote".GetStableHashCode();
		private static readonly int EmoteOneshotKey = "kriona.VikingVillages.vikingEmoteOneshot".GetStableHashCode();
		private static readonly int EmoteTimeKey = "kriona.VikingVillages.vikingEmoteTime".GetStableHashCode();
		private static readonly int EmoteIdKey = "kriona.VikingVillages.vikingEmoteId".GetStableHashCode();

		/// <summary>
		/// What ZSyncAnimation adds to an animator parameter's hash for the ZDO key it syncs the parameter in
		/// </summary>
		private const int AnimationSalt = 438569;

		/// <summary>
		/// The player's animator bools for lying in a bed and sitting in a chair, which the player's ZSyncAnimation syncs
		/// </summary>
		private const string BedBool = "attach_bed";
		private const string ChairBool = "attach_chair";

		/// <summary>
		/// The player's animator int for working at a crafting station, set to the station's animation while crafting
		/// </summary>
		public const string CraftingInt = "crafting";
		private static readonly int CraftingHash = ZSyncAnimation.GetHash(CraftingInt);
		private static readonly int BedHash = ZSyncAnimation.GetHash(BedBool);
		private static readonly int ChairHash = ZSyncAnimation.GetHash(ChairBool);

		/// <summary>
		/// The player's animator states for lying down on a bed and getting up from one, and how long the fade into
		/// getting up takes, in seconds, as the game's own fade from sleeping does. The lie-down only goes on to sleeping
		/// at one moment near its end, and only while the bed bool is still on - a viking that gets up before then would
		/// stay in it for good, its "freeze" tag keeping the game from moving or turning it (see Character.CanMove), so
		/// it's stood up from there (see UpdateCutLyingDown)
		/// </summary>
		private static readonly int LaydownState = Animator.StringToHash("Laydown");
		private static readonly int StandUpState = Animator.StringToHash("standup");
		private const float StandUpFade = 0.5f;

		/// <summary>
		/// The player's animator states tagged to hold a character still (see Character.CanMove), by their hash, named
		/// for the log
		/// </summary>
		private static readonly Dictionary<int, string> HoldingStates = StateNames("Laydown", "Sleeping", "standup", "standup 0", "sit down", "Emote_sit", "SitChair", "SitShip", "SitThrone", "SitDivan", "RideLox", "RideAsksvin", "RideMoose", "Interact", "eat", "equip_hip", "equip_head", "uneqip_hip", "gpower", "Stagger");

		/// <summary>
		/// The player's animator states for sitting and lying down, getting into them and getting up from them, by their
		/// hash, in which the viking's top is taken from its head (see TopPoint)
		/// </summary>
		private static readonly Dictionary<int, string> SettledStates = StateNames("Laydown", "Sleeping", "standup", "standup 0", "sit down", "Emote_sit", "SitChair", "SitShip", "SitThrone", "SitDivan");

		/// <summary>
		/// The player's animator states for riding in a saddle, by their hash (see OffFeet)
		/// </summary>
		private static readonly Dictionary<int, string> SaddleStates = StateNames("RideLox", "RideAsksvin", "RideMoose");

		/// <summary>
		/// How far the top of the player's body's capsule is above their head bone standing, in meters at their own size
		/// </summary>
		private const float HeadTop = 0.18f;

		/// <summary>
		/// The player's animator bools for sitting on a ship's stool or at its helm and holding on to its mast, which the
		/// player's ZSyncAnimation syncs too (see Chair.m_attachAnimation), and the pose a viking sits on a ship's deck in
		/// where it has no seat - the floor sit
		/// </summary>
		public const string SitShipBool = "attach_sitship";
		public const string MastBool = "attach_mast";
		public const string FloorPose = "sit";
		private static readonly int SitShipHash = ZSyncAnimation.GetHash(SitShipBool);
		private static readonly int MastHash = ZSyncAnimation.GetHash(MastBool);

		/// <summary>
		/// The player's emotes the viking uses - the looping floor sit, the roar, the wave and the conversational gestures - and
		/// the trigger that ends an emote
		/// </summary>
		private const string SitEmote = "sit";
		private const string RoarEmote = "roar";
		private const string WaveEmote = "wave";
		private static readonly string[] Gestures = new string[] { "point", "shrug", "laugh", "thumbsup", "nonono", "comehere" };

		/// <summary>
		/// The player's emotes a viking mourns with - kneeling, crying, despairing and bowing its head
		/// </summary>
		private static readonly string[] Griefs = new string[] { "kneel", "cry", "despair", "bow" };
		internal const string KneelEmote = "kneel";

		/// <summary>
		/// The player's emotes whose animation goes on until it's ended, which a viking keeps up until it moves or the
		/// emote is ended (see Hold)
		/// </summary>
		internal static readonly HashSet<string> HeldEmotes = new HashSet<string> { "dance", "headbang", "vibe", "relax", "rest" };
		private const string EmotePrefix = "emote_";
		private const string EmoteStop = "emote_stop";

		/// <summary>
		/// The player's trigger for reaching out to pick up or use something
		/// </summary>
		private const string InteractTrigger = "interact";

		/// <summary>
		/// The player's trigger for putting on a helmet, a hand up to the head, which a seated viking touches its hair
		/// with - it plays on the animator's upper body layer, over a seat's pose, as the reach does
		/// </summary>
		private const string TouchHairTrigger = "equip_head";

		/// <summary>
		/// The upper body layer's state while it plays nothing, so the talking hands wait for a reach or the like to end
		/// </summary>
		private const int UpperLayer = 1;
		private static readonly int UpperIdleState = Animator.StringToHash("None");

		/// <summary>
		/// Seconds the talking hands keep off after one of the player's one-shot emotes starts, while it plays
		/// </summary>
		private const float EmoteHandsWait = 3f;

		/// <summary>
		/// The animator float for how fast the viking walks forward, which ZSyncAnimation syncs
		/// </summary>
		private static readonly int ForwardSpeedHash = ZSyncAnimation.GetHash("forward_speed");

		/// <summary>
		/// The item whose attack animation is the swing the player builds and repairs with, and that swing's trigger
		/// when the item can't be read
		/// </summary>
		private const string HammerPrefab = "Hammer";
		private const string HammerSwingFallback = "swing_hammer";

		/// <summary>
		/// The fuling berserker's shout, a man's scream played deep, pitched up to a viking's war cry, and the dvergr's
		/// battle cry when it isn't loaded
		/// </summary>
		private const string ShoutSound = "sfx_goblinbrute_shout";
		private const string FallbackShoutSound = "sfx_dverger_vo_attack";
		private const float ShoutPitchMin = 0.75f;
		private const float ShoutPitchMax = 0.85f;

		/// <summary>
		/// Seconds into the roar emote the shout starts
		/// </summary>
		private const float ShoutDelay = 0.2f;

		/// <summary>
		/// Seconds a shout is kept before it's removed, since it isn't networked
		/// </summary>
		private const float ShoutLifetime = 6f;

		/// <summary>
		/// How late a client can see a one-shot emote or a stretch start and still play it, in seconds
		/// </summary>
		internal const float LateLimit = 3f;

		/// <summary>
		/// How high a character's hips have to be above its lower foot for it to count as standing, in meters
		/// </summary>
		internal const float StandingHipHeight = 0.7f;

		/// <summary>
		/// Seconds the talking head takes to fade in and out
		/// </summary>
		private const float TalkFadeTime = 0.4f;

		/// <summary>
		/// How fast a seated viking turns toward the one it talks with and back, in degrees a second
		/// </summary>
		private const float TalkTurnSpeed = 90f;

		/// <summary>
		/// The speaker's small, steady head motion - degrees of nod, turn and tilt, and how fast it wanders
		/// </summary>
		private const float SpeakNoisePitch = 2.5f;
		private const float SpeakNoiseYaw = 5f;
		private const float SpeakNoiseRoll = 3f;
		private const float SpeakNoiseSpeed = 0.8f;

		/// <summary>
		/// The speaker's emphasis - seconds between them and how long each takes, how likely each is to be a nod rather
		/// than a tilt, and the degrees of each
		/// </summary>
		private const float SpeakBeatIntervalMin = 0.7f;
		private const float SpeakBeatIntervalMax = 2.2f;
		private const float SpeakBeatTimeMin = 0.35f;
		private const float SpeakBeatTimeMax = 0.6f;
		private const float SpeakNodChance = 0.6f;
		private const float SpeakNodMin = 5f;
		private const float SpeakNodMax = 9f;
		private const float SpeakTiltMin = 4f;
		private const float SpeakTiltMax = 8f;

		/// <summary>
		/// The listener's head motion - degrees of drift and how fast it wanders, and the degrees of the tilt it holds
		/// </summary>
		private const float ListenNoisePitch = 1.5f;
		private const float ListenNoiseYaw = 2.5f;
		private const float ListenNoiseSpeed = 0.4f;
		private const float ListenTiltMin = 2f;
		private const float ListenTiltMax = 5f;

		/// <summary>
		/// The listener's slow nods - seconds between them and how long each takes, how likely one is to be a double
		/// nod, and its degrees
		/// </summary>
		private const float ListenNodIntervalMin = 2.5f;
		private const float ListenNodIntervalMax = 6f;
		private const float ListenNodTimeMin = 0.9f;
		private const float ListenNodTimeMax = 1.4f;
		private const float ListenDoubleChance = 0.3f;
		private const float ListenNodMin = 5f;
		private const float ListenNodMax = 8f;

		/// <summary>
		/// The hammer's swing, once it has been read
		/// </summary>
		private static string swingAnimation;

		private static bool loggedShoutFallback;

		private Humanoid humanoid;
		private ZNetView nview;
		private Animator animator;

		/// <summary>
		/// Whether this client draws nothing, being a dedicated server
		/// </summary>
		private bool dedicated;

		/// <summary>
		/// Whether this client has cleared what an earlier owner left in the ZDO since it became the owner
		/// </summary>
		private bool claimed;

		/// <summary>
		/// The bones the poses bend, or null where the viking isn't drawn or its skeleton has no spine
		/// </summary>
		private PoseBones bones;

		/// <summary>
		/// The yawn this client is playing
		/// </summary>
		private readonly YawnPose yawn = new YawnPose();

		/// <summary>
		/// The kiss this client is playing, the partner it's with, when this client has them loaded, and whether this
		/// viking shows the kiss's heart - only one of the two does
		/// </summary>
		private readonly KissPose kiss = new KissPose();
		private Transform kissPartner;
		private bool kissHeart;

		/// <summary>
		/// The emote counter this client has played up to, whether it has read it yet, and the looping emote it has on
		/// </summary>
		private int emoteId;
		private bool emoteSeen;
		private string emoteState = "";

		/// <summary>
		/// The stretch this client is playing, and whether it's one done seated
		/// </summary>
		private readonly StretchPose stretch = new StretchPose();
		private bool stretchSeated;

		/// <summary>
		/// The sip from a tankard, the talking hands and the seated glances this client is playing
		/// </summary>
		private readonly DrinkPose drink = new DrinkPose();
		private readonly TalkHands hands = new TalkHands();
		private readonly SeatGlance glance = new SeatGlance();

		/// <summary>
		/// Until when, by the game's time, a one-shot emote this client started keeps the talking hands off
		/// </summary>
		private float emoteBusyUntil;

		/// <summary>
		/// On the owner, when the seated viking next does something on its seat (see SeatIdles), or a negative number
		/// while it isn't seated
		/// </summary>
		private float nextSeatIdle = -1f;

		/// <summary>
		/// The PC vikings' poses loaded on this client, which the owner looks through for a tankard another viking is
		/// drinking from
		/// </summary>
		private static readonly List<VikingPoses> loaded = new List<VikingPoses>();

		/// <summary>
		/// The talk mode in the ZDO, the last one other than None, which the head keeps moving with as it fades out,
		/// and how much of it is shown, from 0 to 1
		/// </summary>
		private TalkMode talkMode;
		private TalkMode talkShape;
		private float talkWeight;

		/// <summary>
		/// Where the one it talks with is, from the ZDO, and how far a seated viking has turned toward them, in degrees to
		/// the right
		/// </summary>
		private Vector3 talkAt;
		private float talkTurn;

		/// <summary>
		/// The nod or tilt the head is making - when it started, how long it takes, its degrees of nod and tilt, whether
		/// it's a double nod - and when the next one starts
		/// </summary>
		private float beatStart;
		private float beatTime = 1f;
		private float beatPitch;
		private float beatRoll;
		private bool beatDouble;
		private float nextBeat;

		/// <summary>
		/// The degrees the listener holds its head tilted
		/// </summary>
		private float listenTilt;

		/// <summary>
		/// Where this viking's head motion starts in the noise, so vikings side by side don't move together
		/// </summary>
		private float noiseSeed;

		/// <summary>
		/// Gets a PC viking's prefab ready for the poses, making sure its ZSyncAnimation syncs the bed and chair
		/// bools and the crafting int, and adds them, with the station use the crafting int drives (see VikingStationUse),
		/// its handshake (see HandshakePose) and its feet kept on the floor in a low chair (see ChairFeet)
		/// </summary>
		/// <param name="prefab">The PC viking's prefab, before its parts wake</param>
		public static void AddTo(GameObject prefab)
		{
			ZSyncAnimation sync = prefab.GetComponent<ZSyncAnimation>();
			if (sync != null)
			{
				foreach (string name in new string[] { BedBool, ChairBool })
				{
					if (!sync.m_syncBools.Contains(name))
					{
						sync.m_syncBools.Add(name);
					}
				}
				// A viking crafting at a workbench works at it the way a player does, seen by every client
				if (!sync.m_syncInts.Contains(CraftingInt))
				{
					sync.m_syncInts.Add(CraftingInt);
				}
			}
			if (prefab.GetComponent<VikingPoses>() == null)
			{
				prefab.AddComponent<VikingPoses>();
			}
			if (prefab.GetComponent<VikingStationUse>() == null)
			{
				prefab.AddComponent<VikingStationUse>();
			}
			if (prefab.GetComponent<HandshakePose>() == null)
			{
				prefab.AddComponent<HandshakePose>();
			}
			ChairFeet.AddTo(prefab);
		}

		/// <summary>
		/// Starts a stretch, as in the morning or by the fire - the arms reach overhead, the back arches and the head
		/// tilts back - once the viking is standing
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void Stretch(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed())
			{
				return;
			}
			ZDO zdo = poses.nview.GetZDO();
			zdo.Set(StretchSeatedKey, false);
			zdo.Set(StretchKey, NetTime.Now());
		}

		/// <summary>
		/// Starts a stretch where the viking sits, without getting up - on a chair, a ship's stool or the floor
		/// </summary>
		private void StretchSeated()
		{
			EndDrink();
			ZDO zdo = nview.GetZDO();
			zdo.Set(StretchSeatedKey, true);
			zdo.Set(StretchKey, NetTime.Now());
		}

		/// <summary>
		/// Has the viking yawn, covering its mouth (see YawnPose) - standing, sitting or in a chair, but not lying in
		/// bed, in a dance or the like, or while it's still finishing a yawn
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void Yawn(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null)
			{
				return;
			}
			ZDO zdo = poses.nview.GetZDO();
			if (zdo.GetInt(AnimationSalt + BedHash) != 0 || HeldEmotes.Contains(zdo.GetString(EmoteKey)) || YawnPose.Going(zdo.GetLong(YawnKey), NetTime.Now()))
			{
				return;
			}
			poses.EndStretch();
			poses.EndDrink();
			zdo.Set(YawnKey, NetTime.Now());
		}

		/// <summary>
		/// Has the viking kiss its partner, who stands facing it (see KissPose) - leaning in with its hands on their arms -
		/// ending any yawn or stretch. The partner kisses back only when they're told to as well
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="partner">Who it kisses</param>
		public static void Kiss(Character viking, Character partner)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || partner == null || partner.m_nview == null || !partner.m_nview.IsValid())
			{
				return;
			}
			poses.EndStretch();
			poses.EndYawn();
			poses.EndDrink();
			ZDO zdo = poses.nview.GetZDO();
			zdo.Set(KissPartnerKey, partner.m_nview.GetZDO().m_uid);
			zdo.Set(KissKey, NetTime.Now());
		}

		/// <summary>
		/// Ends the viking's yawn and stretch, when it has either, fading them away on every client
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void EndYawnAndStretch(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null)
			{
				return;
			}
			poses.EndStretch();
			poses.EndYawn();
		}

		/// <summary>
		/// Sets how the viking's head moves in a conversation, until it's set back to None, and where the one it talks
		/// with is, which it turns toward while seated
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="mode">Speaking, listening or neither</param>
		/// <param name="toward">Where the one it talks with is, or zero to leave it facing the way it does</param>
		public static void SetTalk(Character viking, TalkMode mode, Vector3 toward = default(Vector3))
		{
			VikingPoses poses = Owned(viking);
			if (poses == null)
			{
				return;
			}
			ZDO zdo = poses.nview.GetZDO();
			if (zdo.GetInt(TalkKey) != (int)mode)
			{
				zdo.Set(TalkKey, (int)mode);
			}
			if (mode == TalkMode.None)
			{
				toward = Vector3.zero;
			}
			if (zdo.GetVec3(TalkAtKey, Vector3.zero) != toward)
			{
				zdo.Set(TalkAtKey, toward);
			}
		}

		/// <summary>
		/// Plays one of the player's conversational emotes at random - point, shrug, laugh, thumbs up, no no no or come
		/// here - unless the viking is sitting, lying or in a chair
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void Gesture(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed())
			{
				return;
			}
			poses.EndStretch();
			poses.SetEmote(Gestures[Random.Range(0, Gestures.Length)], true);
		}

		/// <summary>
		/// Plays one of the player's emotes of grief - kneeling, or else one of kneel, cry, despair or bow at random -
		/// unless the viking is sitting, lying or in a chair
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="kneel">True to kneel, as a viking does first when it mourns</param>
		public static void Grieve(Character viking, bool kneel = false)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed())
			{
				return;
			}
			poses.EndStretch();
			poses.SetEmote((kneel ? KneelEmote : Griefs[Random.Range(0, Griefs.Length)]), true);
		}

		/// <summary>
		/// Plays one of the player's emotes once, like their wave, cheer or flex - or, for one of the HeldEmotes, keeps it
		/// up until the viking moves or it's ended (see EndEmote) - unless the viking is sitting, lying or in a chair
		/// </summary>
		/// <param name="viking">The viking, owned by this client</param>
		/// <param name="emote">The emote's name, as the player's emotes go by, like "thumbsup"</param>
		public static void Emote(Character viking, string emote)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed() || string.IsNullOrEmpty(emote) || emote == SitEmote)
			{
				return;
			}
			poses.EndStretch();
			poses.SetEmote(emote, true);
		}

		/// <summary>
		/// Ends one of the HeldEmotes the viking keeps up, when it's the one it has on
		/// </summary>
		/// <param name="viking">The viking, owned by this client</param>
		/// <param name="emote">The emote</param>
		public static void EndEmote(Character viking, string emote)
		{
			VikingPoses poses = Owned(viking);
			if (poses != null && poses.nview.GetZDO().GetString(EmoteKey) == emote)
			{
				poses.SetEmote("", false);
			}
		}

		/// <summary>
		/// Gets the emote a viking last started, as every client sees it - which, for one of the HeldEmotes or the floor
		/// sit, it's still doing
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The emote's name, or "" for none</returns>
		public static string CurrentEmote(Character viking)
		{
			ZDO zdo = ((viking != null && viking.m_nview != null && viking.m_nview.IsValid()) ? viking.m_nview.GetZDO() : null);
			return((zdo != null) ? zdo.GetString(EmoteKey) : "");
		}

		/// <summary>
		/// Checks whether a viking lies on a bed, or sits on a chair or the floor, as every client sees it
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="lying">Set to whether it lies on a bed</param>
		/// <returns>True when it lies or sits</returns>
		public static bool SettledDown(Character viking, out bool lying)
		{
			lying = false;
			ZDO zdo = ((viking != null && viking.m_nview != null && viking.m_nview.IsValid()) ? viking.m_nview.GetZDO() : null);
			if (zdo == null)
			{
				return(false);
			}
			lying = (zdo.GetInt(AnimationSalt + BedHash) != 0);
			return(lying || zdo.GetInt(AnimationSalt + ChairHash) != 0 || zdo.GetString(EmoteKey) == SitEmote);
		}

		/// <summary>
		/// Sits the viking on the floor with the player's sit emote, or stands it back up
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="sitting">Whether it sits</param>
		public static void SetSitting(Character viking, bool sitting)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null)
			{
				return;
			}
			if (!sitting)
			{
				poses.EndSitting();
				return;
			}
			poses.EndStretch();
			poses.SetPoseBool(BedHash, false);
			poses.SetPoseBool(ChairHash, false);
			if (!poses.IsSitting())
			{
				poses.SetEmote(SitEmote, false);
			}
		}

		/// <summary>
		/// Lays the viking down in the player's bed pose, or gets it back up - its position on the bed is the caller's
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="lying">Whether it lies down</param>
		public static void SetLying(Character viking, bool lying)
		{
			SetAttachPose(viking, BedHash, ChairHash, lying);
		}

		/// <summary>
		/// Sits the viking in a saddle's riding pose - the player's own for that saddle (see Sadle.m_attachAnimation), like
		/// the lox's - or gets it out of it, out of every other seat's pose first. Its place in the saddle is the caller's
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="animation">The saddle's animation</param>
		/// <param name="riding">Whether it rides</param>
		public static void SetRidePose(Character viking, string animation, bool riding)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || string.IsNullOrEmpty(animation))
			{
				return;
			}
			if (riding)
			{
				poses.EndStretch();
				poses.EndSitting();
				poses.ClearAttachPoses();
			}
			poses.SetPoseBool(ZSyncAnimation.GetHash(animation), riding);
		}

		/// <summary>
		/// Sits the viking in the player's chair pose, or gets it back up - its position on the chair is the caller's
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="seated">Whether it sits</param>
		public static void SetChair(Character viking, bool seated)
		{
			SetAttachPose(viking, ChairHash, BedHash, seated);
		}

		/// <summary>
		/// Puts the viking in the pose of a seat on a ship - the seat's own animation, like the stool's sit or the mast's
		/// hold (see Chair.m_attachAnimation), or the floor sit for a spot on the deck - or takes it out of every ship pose
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="pose">The seat's animation, or FloorPose, or "" to take it out of every ship pose</param>
		/// <param name="on">Whether it takes the pose, or comes out of it</param>
		public static void SetShipPose(Character viking, string pose, bool on)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null)
			{
				return;
			}
			if (!on || string.IsNullOrEmpty(pose))
			{
				poses.EndSitting();
				poses.ClearAttachPoses();
				return;
			}
			poses.EndStretch();
			if (pose == FloorPose)
			{
				poses.ClearAttachPoses();
				if (!poses.IsSitting())
				{
					poses.SetEmote(SitEmote, false);
				}
				return;
			}
			poses.EndSitting();
			int hash = ((pose == SitShipBool) ? SitShipHash : ((pose == MastBool) ? MastHash : ChairHash));
			foreach (int other in new[] { BedHash, ChairHash, SitShipHash, MastHash })
			{
				if (other != hash)
				{
					poses.SetPoseBool(other, false);
				}
			}
			poses.SetPoseBool(hash, true);
		}

		/// <summary>
		/// Checks whether the viking is in the pose of a seat on a ship (see SetShipPose)
		/// </summary>
		/// <param name="viking">The PC viking</param>
		/// <param name="pose">The seat's animation, or FloorPose</param>
		/// <returns>True when it is</returns>
		public static bool InShipPose(Character viking, string pose)
		{
			ZDO zdo = ((viking != null && viking.m_nview != null && viking.m_nview.IsValid()) ? viking.m_nview.GetZDO() : null);
			if (zdo == null)
			{
				return(false);
			}
			if (pose == FloorPose)
			{
				return(zdo.GetString(EmoteKey) == SitEmote);
			}
			int hash = ((pose == SitShipBool) ? SitShipHash : ((pose == MastBool) ? MastHash : ChairHash));
			return(zdo.GetInt(AnimationSalt + hash) != 0);
		}

		/// <summary>
		/// Gets the viking out of every pose it holds on to something in - a bed, a chair, a ship's stool or its mast
		/// </summary>
		private void ClearAttachPoses()
		{
			SetPoseBool(BedHash, false);
			SetPoseBool(ChairHash, false);
			SetPoseBool(SitShipHash, false);
			SetPoseBool(MastHash, false);
		}

		/// <summary>
		/// Has the viking wave with the player's wave emote, unless it's sitting, lying or in a chair
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void Wave(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed())
			{
				return;
			}
			poses.EndStretch();
			poses.SetEmote(WaveEmote, true);
		}

		/// <summary>
		/// Has the viking throw its head back in the player's roar emote with a war cry every client nearby hears,
		/// unless it's sitting, lying or in a chair
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void Roar(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed())
			{
				return;
			}
			poses.EndStretch();
			poses.SetEmote(RoarEmote, true);
		}

		/// <summary>
		/// Swings the viking's arm once the way the player swings a hammer to build and repair, unless it's sitting,
		/// lying or in a chair
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void Swing(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed())
			{
				return;
			}
			poses.EndStretch();
			poses.humanoid.m_zanim.SetTrigger(SwingAnimation());
		}

		/// <summary>
		/// Swings a tool the viking holds once the way the player swings it, like a hoe making a path - or the way the
		/// player swings a hammer, for a tool with no swing of its own - unless it's sitting, lying or in a chair
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="tool">The tool</param>
		public static void Swing(Character viking, ItemDrop.ItemData tool)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed())
			{
				return;
			}
			poses.EndStretch();
			Attack attack = ((tool != null) ? tool.m_shared.m_attack : null);
			bool own = (attack != null && !string.IsNullOrEmpty(attack.m_attackAnimation));
			// A weapon whose swings follow on from each other, like an axe, numbers its animations from 0
			string number = ((own && tool.IsWeapon() && attack.m_attackChainLevels > 1) ? "0" : "");
			poses.humanoid.m_zanim.SetTrigger((own ? attack.m_attackAnimation + number : SwingAnimation()));
		}

		/// <summary>
		/// Has the viking reach out the way the player does to pick something up or use it, unless it's sitting, lying
		/// or in a chair
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void Interact(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null || poses.IsPosed())
			{
				return;
			}
			poses.EndStretch();
			poses.humanoid.m_zanim.SetTrigger(InteractTrigger);
		}

		/// <summary>
		/// Ends at once whatever pose, emote, talk or stretch the viking is in, standing it up
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		public static void StopAll(Character viking)
		{
			VikingPoses poses = Owned(viking);
			if (poses != null)
			{
				poses.ClearAll();
			}
		}

		/// <summary>
		/// Finds a PC or dvergr viking's poses when this client owns it and it's alive, clearing what an earlier owner
		/// left first
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>Its poses, or null</returns>
		private static VikingPoses Owned(Character viking)
		{
			if (viking == null || !VikingCore.IsLivingViking(viking) || !viking.m_nview.IsOwner() || viking.IsDead())
			{
				return(null);
			}
			VikingPoses poses = viking.GetComponent<VikingPoses>();
			if (poses == null || poses.nview == null || poses.humanoid == null)
			{
				return(null);
			}
			poses.Claim();
			return(poses);
		}

		/// <summary>
		/// Turns the bed or chair pose on or off, taking the viking out of the other pose, the floor sit and a stretch
		/// as it goes into one
		/// </summary>
		/// <param name="viking">The PC viking, owned by this client</param>
		/// <param name="hash">The pose's animator bool</param>
		/// <param name="otherHash">The other attach pose's animator bool</param>
		/// <param name="on">Whether the pose is on</param>
		private static void SetAttachPose(Character viking, int hash, int otherHash, bool on)
		{
			VikingPoses poses = Owned(viking);
			if (poses == null)
			{
				return;
			}
			if (on)
			{
				poses.EndStretch();
				poses.EndSitting();
				poses.SetPoseBool(otherHash, false);
			}
			poses.SetPoseBool(hash, on);
		}

		/// <summary>
		/// Reads the hammer's swing from the item database, falling back to the player's hammer swing trigger until
		/// it's loaded
		/// </summary>
		/// <returns>The swing's animator trigger</returns>
		private static string SwingAnimation()
		{
			if (swingAnimation != null)
			{
				return(swingAnimation);
			}
			GameObject hammer = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(HammerPrefab) : null);
			ItemDrop item = ((hammer != null) ? hammer.GetComponent<ItemDrop>() : null);
			Attack attack = ((item != null) ? item.m_itemData.m_shared.m_attack : null);
			if (attack == null || string.IsNullOrEmpty(attack.m_attackAnimation))
			{
				return(HammerSwingFallback);
			}
			swingAnimation = attack.m_attackAnimation;
			return(swingAnimation);
		}

		/// <summary>
		/// Finds the viking's parts
		/// </summary>
		private void Awake()
		{
			humanoid = GetComponent<Humanoid>();
			nview = GetComponent<ZNetView>();
			noiseSeed = Random.Range(0f, 100f);
		}

		/// <summary>
		/// Finds the bones, and starts putting them back at the end of each frame, except on a dedicated server
		/// </summary>
		private void Start()
		{
			animator = ((humanoid != null) ? humanoid.m_animator : null);
			dedicated = (ZNet.instance != null && ZNet.instance.IsDedicated());
			if (dedicated || animator == null)
			{
				return;
			}
			bones = PoseBones.Find(animator, transform);
			if (bones != null)
			{
				StartCoroutine(PutBack());
			}
		}

		/// <summary>
		/// Lists the viking among those loaded on this client
		/// </summary>
		private void OnEnable()
		{
			loaded.Add(this);
		}

		/// <summary>
		/// Takes the viking off the list of those loaded, putting back a tankard it holds
		/// </summary>
		private void OnDisable()
		{
			loaded.Remove(this);
			drink.Release();
		}

		/// <summary>
		/// On the owner, clears what an earlier owner left and stands the viking up when it moves, attacks or is
		/// staggered, and on every client, plays the emotes, stands the viking up from a lie-down cut short and starts
		/// the stretches, yawns, kisses and sips in the ZDO
		/// </summary>
		private void Update()
		{
			if (nview == null || !nview.IsValid() || humanoid == null)
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			if (nview.IsOwner())
			{
				Claim();
				UpdateOwner(zdo);
			}
			else
			{
				claimed = false;
			}
			UpdateEmote(zdo);
			UpdateCutLyingDown();
			stretchSeated = zdo.GetBool(StretchSeatedKey);
			stretch.Notice(zdo.GetLong(StretchKey));
			yawn.Notice(zdo.GetLong(YawnKey));
			if (bones != null)
			{
				drink.Notice(zdo.GetLong(DrinkKey), zdo.GetVec3(DrinkAtKey, Vector3.zero), humanoid);
			}
			if (kiss.Notice(zdo.GetLong(KissKey)))
			{
				FindKissPartner(zdo.GetZDOID(KissPartnerKey));
			}
			talkMode = (TalkMode)zdo.GetInt(TalkKey);
			talkAt = zdo.GetVec3(TalkAtKey, Vector3.zero);
		}

		/// <summary>
		/// Finds the partner of a kiss that just started, when this client has them loaded, and whether this viking shows
		/// its heart - the one of the two with the lower ID, so the pair shows one
		/// </summary>
		/// <param name="partner">The partner's ZDO's ID</param>
		private void FindKissPartner(ZDOID partner)
		{
			GameObject found = ((partner != ZDOID.None && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(partner) : null);
			kissPartner = ((found != null) ? found.transform : null);
			kissHeart = KissPose.ShowsHeart(nview.GetZDO().m_uid, partner);
		}

		/// <summary>
		/// Shows one of a petted animal's hearts rising from a spot, on this client only, since every client plays the kiss
		/// </summary>
		/// <param name="at">Where it rises from</param>
		internal static void ShowHeart(Vector3 at)
		{
			GameObject prefab = GamePrefabs.Find(HeartEffect);
			if (prefab == null)
			{
				return;
			}
			GameObject heart = GamePrefabs.SpawnLocal(prefab, at, Quaternion.identity);
			foreach (ParticleSystem particles in heart.GetComponentsInChildren<ParticleSystem>())
			{
				ParticleSystem.MainModule main = particles.main;
				main.maxParticles = 1;
			}
			Destroy(heart, HeartLifetime);
		}

		/// <summary>
		/// Stands the viking up when it got up from a bed partway through lying down on it - its animator still in the
		/// player's lie-down with the bed bool off, which it would never leave on its own (see LaydownState) - fading
		/// into the player's getting up the way the game does from sleeping, and on the owner, in test or debug mode,
		/// writing it to the log
		/// </summary>
		private void UpdateCutLyingDown()
		{
			if (animator == null || animator.IsInTransition(0) || animator.GetCurrentAnimatorStateInfo(0).shortNameHash != LaydownState)
			{
				return;
			}
			// Asked only in the lie-down, which only the player's animator has, so another kind's isn't asked for a bool
			// it lacks
			if (animator.GetBool(BedHash))
			{
				return;
			}
			animator.CrossFadeInFixedTime(StandUpState, StandUpFade, 0);
			if (!nview.IsOwner())
			{
				return;
			}
			TestLog.Count("Troubles", "got up partway through lying down on a bed");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Pose: " + TestLog.Name(humanoid, "F1") + " got up partway through lying down on its bed, so it stands up");
			}
		}

		/// <summary>
		/// The top of the viking as it's posed, where the game's health bar and other mods' markers go - just above its
		/// head while it sits or lies down, and the top of its body's capsule otherwise
		/// </summary>
		/// <param name="capsuleTop">The top of its body's capsule</param>
		/// <returns>The point just above its head while it sits or lies down, never higher than the capsule's top</returns>
		public Vector3 TopPoint(Vector3 capsuleTop)
		{
			Transform head = ((humanoid != null) ? humanoid.m_head : null);
			if (dedicated || head == null || animator == null || !InSettledState())
			{
				return(capsuleTop);
			}
			Vector3 top = head.position + Vector3.up * (HeadTop * transform.lossyScale.y);
			return(((top.y < capsuleTop.y) ? top : capsuleTop));
		}

		/// <summary>
		/// Checks whether the viking's animator is sitting or lying down, getting into it or getting up from it
		/// </summary>
		/// <returns>True when it is</returns>
		private bool InSettledState()
		{
			if (SettledStates.ContainsKey(animator.GetCurrentAnimatorStateInfo(0).shortNameHash))
			{
				return(true);
			}
			return(animator.IsInTransition(0) && SettledStates.ContainsKey(animator.GetNextAnimatorStateInfo(0).shortNameHash));
		}

		/// <summary>
		/// Checks whether something other than the viking's feet holds it up, as this client shows it - a seat, a bed, the
		/// floor it sits on or a saddle (see PCDvergrLook)
		/// </summary>
		/// <returns>True when it does</returns>
		public bool OffFeet()
		{
			if (animator == null)
			{
				return(false);
			}
			return(InSettledState() || SaddleStates.ContainsKey(animator.GetCurrentAnimatorStateInfo(0).shortNameHash));
		}

		/// <summary>
		/// Describes for the log whether the game lets a character move and turn, and when it doesn't, the animator
		/// state holding it still (see Character.CanMove)
		/// </summary>
		/// <param name="character">The character</param>
		/// <returns>The words, like "free to move" or "held still by its animator's Laydown"</returns>
		internal static string MoveHold(Character character)
		{
			if (character == null || character.CanMove())
			{
				return("free to move");
			}
			Animator held = character.m_animator;
			if (held == null)
			{
				return("held still, with no animator");
			}
			AnimatorStateInfo state = (held.IsInTransition(0) ? held.GetNextAnimatorStateInfo(0) : held.GetCurrentAnimatorStateInfo(0));
			string name = (HoldingStates.TryGetValue(state.shortNameHash, out string known) ? known : "state " + state.shortNameHash);
			return("held still by its animator's " + name + (held.IsInTransition(0) ? ", fading into it" : ""));
		}

		/// <summary>
		/// Looks up the hash of each of some animator states' names
		/// </summary>
		/// <param name="names">The states' names</param>
		/// <returns>Each name by its hash</returns>
		private static Dictionary<int, string> StateNames(params string[] names)
		{
			Dictionary<int, string> byHash = new Dictionary<int, string>();
			foreach (string name in names)
			{
				byHash[Animator.StringToHash(name)] = name;
			}
			return(byHash);
		}

		/// <summary>
		/// Clears what an earlier owner left in the ZDO, once each time this client becomes the owner, since the
		/// viking's AI starts afresh with it
		/// </summary>
		private void Claim()
		{
			if (claimed || nview == null || !nview.IsValid() || !nview.IsOwner())
			{
				return;
			}
			claimed = true;
			ClearAll();
			ClearCrafting();
		}

		/// <summary>
		/// Ends the crafting animation an earlier owner left the viking in - unloading or losing the viking, its owner can
		/// no longer clear what's synced in its ZDO, which keeps the station it worked at in use (see VikingStationUse)
		/// </summary>
		private void ClearCrafting()
		{
			if (humanoid.m_zanim != null)
			{
				humanoid.m_zanim.SetInt(CraftingInt, 0);
			}
			// SetInt writes nothing when the animator, new as the viking loads, is already out of it
			ZDO zdo = nview.GetZDO();
			if (zdo.GetInt(AnimationSalt + CraftingHash) != 0)
			{
				zdo.Set(AnimationSalt + CraftingHash, 0);
			}
		}

		/// <summary>
		/// Gets the viking up off the floor as it moves, as a player does, and out of any pose and stretch as it attacks
		/// or is staggered
		/// </summary>
		/// <param name="zdo">The viking's ZDO, owned by this client</param>
		private void UpdateOwner(ZDO zdo)
		{
			if (humanoid.IsDead())
			{
				return;
			}
			if (humanoid.m_moveDir.sqrMagnitude > 0.01f)
			{
				EndSitting();
				// A dance or the like goes on until it's ended, as the player's does until they move
				if (HeldEmotes.Contains(nview.GetZDO().GetString(EmoteKey)))
				{
					SetEmote("", false);
				}
			}
			if (humanoid.InAttack() || humanoid.IsStaggering())
			{
				EndStretch();
				EndSitting();
				ClearAttachPoses();
			}
			UpdateSeatIdles(zdo);
		}

		/// <summary>
		/// Has the viking do something on its seat now and then while it sits (see SeatIdles), ending a sip once it's
		/// up from its seat
		/// </summary>
		/// <param name="zdo">The viking's ZDO, owned by this client</param>
		private void UpdateSeatIdles(ZDO zdo)
		{
			if (!SeatedNow(zdo) || humanoid.InAttack() || humanoid.IsStaggering() || humanoid.IsSwimming())
			{
				nextSeatIdle = -1f;
				EndDrink();
				return;
			}
			float now = Time.time;
			if (nextSeatIdle < 0f)
			{
				nextSeatIdle = now + Random.Range(SeatIdles.FirstMin, SeatIdles.FirstMax);
				return;
			}
			if (now < nextSeatIdle)
			{
				return;
			}
			nextSeatIdle = now + Random.Range(SeatIdles.GapMin, SeatIdles.GapMax);
			TalkMode mode = (TalkMode)zdo.GetInt(TalkKey);
			long ticks = NetTime.Now();
			if (mode == TalkMode.Speaking || DrinkPose.Going(zdo.GetLong(DrinkKey), ticks) || YawnPose.Going(zdo.GetLong(YawnKey), ticks) || StretchPose.Going(zdo.GetLong(StretchKey), ticks))
			{
				return;
			}
			ItemStand tankard = ((humanoid.RightItem == null) ? TankardStands.Find(humanoid, TankardTaken) : null);
			SeatIdles.Idle idle = SeatIdles.Pick(Random.value, tankard != null, mode == TalkMode.Listening);
			switch (idle)
			{
				case SeatIdles.Idle.Drink:
					zdo.Set(DrinkAtKey, tankard.transform.position);
					zdo.Set(DrinkKey, ticks);
					break;
				case SeatIdles.Idle.Yawn:
					Yawn(humanoid);
					break;
				case SeatIdles.Idle.Stretch:
					StretchSeated();
					break;
				case SeatIdles.Idle.TouchHair:
				case SeatIdles.Idle.Reach:
					if (humanoid.m_zanim != null)
					{
						humanoid.m_zanim.SetTrigger(((idle == SeatIdles.Idle.Reach) ? InteractTrigger : TouchHairTrigger));
					}
					break;
			}
		}

		/// <summary>
		/// Checks whether the viking sits on a seat, as its ZDO has it - a chair, a bench, a ship's stool or the floor,
		/// but not a bed or a ship's mast
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it does</returns>
		private static bool SeatedNow(ZDO zdo)
		{
			if (zdo.GetInt(AnimationSalt + BedHash) != 0 || zdo.GetInt(AnimationSalt + MastHash) != 0)
			{
				return(false);
			}
			return(zdo.GetInt(AnimationSalt + ChairHash) != 0 || zdo.GetInt(AnimationSalt + SitShipHash) != 0 || zdo.GetString(EmoteKey) == SitEmote);
		}

		/// <summary>
		/// Checks whether another viking loaded on this client is drinking from the tankard on the stand at a spot
		/// </summary>
		/// <param name="spot">Where the stand is</param>
		/// <returns>True when one is</returns>
		private bool TankardTaken(Vector3 spot)
		{
			long now = NetTime.Now();
			foreach (VikingPoses other in loaded)
			{
				if (other == this || other.nview == null || !other.nview.IsValid())
				{
					continue;
				}
				ZDO zdo = other.nview.GetZDO();
				if (DrinkPose.Going(zdo.GetLong(DrinkKey), now) && TankardStands.SameStand(zdo.GetVec3(DrinkAtKey, Vector3.zero), spot))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Ends every pose, emote, talk, stretch, yawn, kiss, sip and handshake, writing only what isn't already cleared
		/// </summary>
		private void ClearAll()
		{
			HandshakePose.End(humanoid);
			ZDO zdo = nview.GetZDO();
			if (zdo.GetString(EmoteKey) != "")
			{
				SetEmote("", false);
			}
			if (zdo.GetInt(TalkKey) != 0)
			{
				zdo.Set(TalkKey, 0);
			}
			if (zdo.GetVec3(TalkAtKey, Vector3.zero) != Vector3.zero)
			{
				zdo.Set(TalkAtKey, Vector3.zero);
			}
			EndYawn();
			EndStretch();
			EndKiss();
			EndDrink();
			ClearAttachPoses();
		}

		/// <summary>
		/// Checks whether the viking is sitting on the floor, lying in bed, sitting in a chair or on a ship
		/// </summary>
		/// <returns>True when it is</returns>
		private bool IsPosed()
		{
			ZDO zdo = nview.GetZDO();
			return(IsSitting() || zdo.GetInt(AnimationSalt + BedHash) != 0 || zdo.GetInt(AnimationSalt + ChairHash) != 0 || zdo.GetInt(AnimationSalt + SitShipHash) != 0 || zdo.GetInt(AnimationSalt + MastHash) != 0);
		}

		/// <summary>
		/// Checks whether the viking is sitting on the floor
		/// </summary>
		/// <returns>True when its emote is the sit</returns>
		private bool IsSitting()
		{
			return(nview.GetZDO().GetString(EmoteKey) == SitEmote);
		}

		/// <summary>
		/// Gets the viking up off the floor when it's sitting there
		/// </summary>
		private void EndSitting()
		{
			if (IsSitting())
			{
				SetEmote("", false);
			}
		}

		/// <summary>
		/// Ends the viking's yawn when it has one
		/// </summary>
		private void EndYawn()
		{
			ZDO zdo = nview.GetZDO();
			if (zdo.GetLong(YawnKey) != 0L)
			{
				zdo.Set(YawnKey, 0L);
			}
		}

		/// <summary>
		/// Ends the viking's kiss when it has one
		/// </summary>
		private void EndKiss()
		{
			ZDO zdo = nview.GetZDO();
			if (zdo.GetLong(KissKey) != 0L)
			{
				zdo.Set(KissKey, 0L);
			}
		}

		/// <summary>
		/// Ends the viking's sip from a tankard when it has one, putting the tankard back on every client
		/// </summary>
		private void EndDrink()
		{
			ZDO zdo = nview.GetZDO();
			if (zdo.GetLong(DrinkKey) != 0L)
			{
				zdo.Set(DrinkKey, 0L);
			}
		}

		/// <summary>
		/// Ends the viking's stretch when it has one
		/// </summary>
		private void EndStretch()
		{
			ZDO zdo = nview.GetZDO();
			if (zdo.GetLong(StretchKey) != 0L)
			{
				zdo.Set(StretchKey, 0L);
			}
		}

		/// <summary>
		/// Starts an emote for every client, or ends the current one
		/// </summary>
		/// <param name="emote">The emote's name without "emote_", or "" to end it</param>
		/// <param name="oneshot">Whether it plays once rather than looping until it's ended</param>
		private void SetEmote(string emote, bool oneshot)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(EmoteKey, emote);
			zdo.Set(EmoteOneshotKey, oneshot);
			zdo.Set(EmoteTimeKey, NetTime.Now());
			zdo.Set(EmoteIdKey, zdo.GetInt(EmoteIdKey) + 1);
		}

		/// <summary>
		/// Sets one of the synced pose bools, writing it to the ZDO even when this client's animator already has it,
		/// since a viking loaded from the world keeps the last value an earlier owner wrote
		/// </summary>
		/// <param name="hash">The animator bool's hash</param>
		/// <param name="value">Its value</param>
		private void SetPoseBool(int hash, bool value)
		{
			if (humanoid.m_zanim != null)
			{
				humanoid.m_zanim.SetBool(hash, value);
			}
			ZDO zdo = nview.GetZDO();
			int stored = (value ? 1 : 0);
			if (zdo.GetInt(AnimationSalt + hash) != stored)
			{
				zdo.Set(AnimationSalt + hash, stored);
			}
		}

		/// <summary>
		/// Plays the emote in the ZDO on this client's animator when it has changed, the way the player's emotes are
		/// played - a one-shot only while it's fresh, and a looping one whenever it's on
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		private void UpdateEmote(ZDO zdo)
		{
			int id = zdo.GetInt(EmoteIdKey);
			if (emoteSeen && id == emoteId)
			{
				return;
			}
			bool first = !emoteSeen;
			emoteSeen = true;
			emoteId = id;
			if (animator == null)
			{
				return;
			}
			if (emoteState != "")
			{
				animator.SetBool(EmotePrefix + emoteState, false);
			}
			emoteState = "";
			string emote = zdo.GetString(EmoteKey);
			PoseCurves.EmoteStep step = PoseCurves.EmoteAction(first, emote, zdo.GetBool(EmoteOneshotKey), zdo.GetLong(EmoteTimeKey), NetTime.Now());
			if (step == PoseCurves.EmoteStep.None)
			{
				return;
			}
			if (step == PoseCurves.EmoteStep.Stop)
			{
				animator.SetTrigger(EmoteStop);
				return;
			}
			animator.ResetTrigger(EmoteStop);
			if (step == PoseCurves.EmoteStep.Loop)
			{
				emoteState = emote;
				animator.SetBool(EmotePrefix + emote, true);
				return;
			}
			animator.SetTrigger(EmotePrefix + emote);
			emoteBusyUntil = Time.time + EmoteHandsWait;
			if (emote == RoarEmote)
			{
				Shout();
			}
		}

		/// <summary>
		/// Checks whether the viking can start stretching - alive, standing still on its feet and doing nothing else
		/// </summary>
		/// <returns>True when it can, and always false on a client that doesn't draw the viking</returns>
		private bool CanStretch()
		{
			if (bones == null || !IsFree() || humanoid.IsSwimming() || emoteState != "")
			{
				return(false);
			}
			if (animator.GetBool(BedHash) || animator.GetBool(ChairHash) || animator.GetBool(SitShipHash) || animator.GetBool(MastHash) || animator.IsInTransition(0))
			{
				return(false);
			}
			if (animator.GetFloat(ForwardSpeedHash) > StretchPose.MaxSpeed)
			{
				return(false);
			}
			return(bones.IsStanding());
		}

		/// <summary>
		/// Checks whether the viking's animator has it on a seat - a chair, a bench, a ship's stool or the floor, but
		/// not a bed or a ship's mast
		/// </summary>
		/// <returns>True when it does</returns>
		private bool SeatedInAnimator()
		{
			if (animator.GetBool(BedHash) || animator.GetBool(MastHash))
			{
				return(false);
			}
			return(animator.GetBool(ChairHash) || animator.GetBool(SitShipHash) || emoteState == SitEmote);
		}

		/// <summary>
		/// Checks whether the viking's arms are free for the talking hands - not walking, swimming, in bed, at a mast,
		/// in a dance or one of the player's other emotes, or in a reach, a bite of food or the like on the animator's
		/// upper body layer
		/// </summary>
		/// <param name="free">Whether it's alive and neither attacking nor staggering</param>
		/// <param name="swimming">Whether it's swimming</param>
		/// <returns>True when they are</returns>
		private bool HandsFree(bool free, bool swimming)
		{
			if (!free || swimming || Time.time < emoteBusyUntil || (emoteState != "" && emoteState != SitEmote))
			{
				return(false);
			}
			if (animator.GetBool(BedHash) || animator.GetBool(MastHash) || animator.GetFloat(ForwardSpeedHash) > StretchPose.MaxSpeed)
			{
				return(false);
			}
			if (animator.layerCount > UpperLayer && (animator.IsInTransition(UpperLayer) || animator.GetCurrentAnimatorStateInfo(UpperLayer).shortNameHash != UpperIdleState))
			{
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether one of the viking's hands holds nothing, as this client shows it
		/// </summary>
		/// <param name="hand">0 for the left hand, 1 for the right</param>
		/// <returns>True when it holds nothing</returns>
		private bool HandEmpty(int hand)
		{
			VisEquipment equipment = humanoid.m_visEquipment;
			if (equipment == null)
			{
				return(true);
			}
			return(((hand == 0) ? equipment.m_leftItemInstance : equipment.m_rightItemInstance) == null);
		}

		/// <summary>
		/// Checks whether the viking is alive and neither attacking nor staggering
		/// </summary>
		/// <returns>True when it is</returns>
		private bool IsFree()
		{
			return(!humanoid.IsDead() && !humanoid.InAttack() && !humanoid.IsStaggering());
		}

		/// <summary>
		/// Plays the war cry at the viking's head, on this client only, since every client plays the roar
		/// </summary>
		private void Shout()
		{
			if (dedicated)
			{
				return;
			}
			GameObject prefab = GamePrefabs.Find(ShoutSound);
			bool fallback = (prefab == null);
			if (fallback)
			{
				if (!loggedShoutFallback)
				{
					loggedShoutFallback = true;
					Plugin.Log.LogInfo(ShoutSound + " isn't loaded, so PC vikings shout with " + FallbackShoutSound);
				}
				prefab = GamePrefabs.Find(FallbackShoutSound);
				if (prefab == null)
				{
					return;
				}
			}
			Vector3 position = ((humanoid.m_eye != null) ? humanoid.m_eye.position : humanoid.GetCenterPoint());
			GameObject sound = GamePrefabs.SpawnLocal(prefab, position, Quaternion.identity);
			ZSFX sfx = sound.GetComponent<ZSFX>();
			if (sfx != null)
			{
				// Read when the sound plays, after its Awake
				sfx.m_delay = ShoutDelay;
				sfx.m_closedCaptionToken = humanoid.GetHoverName();
				if (!fallback)
				{
					sfx.m_minPitch = ShoutPitchMin;
					sfx.m_maxPitch = ShoutPitchMax;
				}
			}
			Destroy(sound, ShoutLifetime);
		}

		/// <summary>
		/// Bends the turn toward the one a seated viking talks with, the stretch, the talking head and hands, the seated
		/// glances, the sip, the kiss and the yawn onto the bones, on top of the pose the animator gave them this frame -
		/// the turn first, so the rest face the way the chest does, and the yawn last, so its hand finds the mouth
		/// wherever the head has turned - with the kiss's heart rising as the faces meet
		/// </summary>
		private void LateUpdate()
		{
			if (bones == null)
			{
				return;
			}
			float dt = Time.deltaTime;
			bool free = IsFree();
			bool swimming = humanoid.IsSwimming();
			bool seated = SeatedInAnimator();
			bool canStart = (stretch.Waiting && (stretchSeated ? (free && !swimming && seated && !animator.IsInTransition(0)) : CanStretch()));
			bool canGoOn = (stretch.Playing && free && !swimming && (stretchSeated ? seated : (animator.GetFloat(ForwardSpeedHash) <= StretchPose.MaxSpeed && bones.IsStanding())));
			bool stretching = stretch.Advance(canStart, canGoOn, dt);
			UpdateTalkShape();
			talkWeight = Mathf.MoveTowards(talkWeight, ((free && talkMode != TalkMode.None) ? 1f : 0f), dt / TalkFadeTime);
			bool yawning = yawn.Advance(free && !swimming && !animator.GetBool(BedHash), dt);
			bool kissing = kiss.Advance(free && !swimming && !animator.GetBool(BedHash) && animator.GetFloat(ForwardSpeedHash) <= KissPose.MaxSpeed && bones.IsStanding(), dt);
			bool drinking = drink.Advance(free && !swimming && seated, dt);
			bool armsTaken = (stretching || yawning || kissing || drinking);
			bool talking = (talkMode != TalkMode.None);
			bool facesTalker = (talking && seated && free && !swimming && talkAt != Vector3.zero && !stretching && !yawning && !kissing);
			talkTurn = Mathf.MoveTowards(talkTurn, (facesTalker ? SeatTalk.TurnTo(transform.position, transform.forward, talkAt) : 0f), TalkTurnSpeed * dt);
			bool turning = (Mathf.Abs(talkTurn) > 0.01f);
			bool gesturing = hands.Advance(talkMode, talking && !armsTaken && HandsFree(free, swimming), !talking || HandEmpty(0), !talking || HandEmpty(1), dt);
			bool glancing = glance.Advance(seated && free && talkMode == TalkMode.None && talkWeight <= 0f && !armsTaken && !gesturing, dt);
			if (!stretching && talkWeight <= 0f && !turning && !yawning && !kissing && !drinking && !gesturing && !glancing)
			{
				return;
			}
			bones.Save();
			// The chest turns first, so every other bend faces the way it does
			float headTurn = 0f;
			if (turning)
			{
				SeatTalk.SplitTurn(talkTurn, out float chestTurn, out headTurn);
				bones.TwistChest(chestTurn);
			}
			if (stretching)
			{
				stretch.Bend(bones);
			}
			if (talkWeight > 0f)
			{
				TurnTalkingHead(talkWeight, headTurn);
			}
			else if (turning)
			{
				bones.TurnHead(0f, headTurn, 0f);
			}
			if (glancing)
			{
				glance.Bend(bones);
			}
			if (gesturing)
			{
				hands.Bend(bones);
			}
			if (drinking)
			{
				drink.Bend(bones);
			}
			if (kissing)
			{
				kiss.Bend(bones, kissPartner);
				if (kiss.TakeHeart() && kissHeart)
				{
					ShowHeart(KissPose.HeartSpot(bones, kissPartner));
				}
			}
			if (yawning)
			{
				yawn.Bend(bones);
			}
		}

		/// <summary>
		/// Keeps the talk mode the head moves with, picking a new listener's tilt and the timing of the first nod as a
		/// new mode starts
		/// </summary>
		private void UpdateTalkShape()
		{
			if (talkMode == TalkMode.None || talkMode == talkShape)
			{
				return;
			}
			talkShape = talkMode;
			listenTilt = Random.Range(ListenTiltMin, ListenTiltMax) * ((Random.value < 0.5f) ? -1f : 1f);
			beatStart = -1f;
			nextBeat = Time.time + ((talkShape == TalkMode.Speaking) ? Random.Range(0.2f, SpeakBeatIntervalMin) : Random.Range(0.5f, ListenNodIntervalMin));
		}

		/// <summary>
		/// Moves the head as the viking speaks - small wandering turns with a nod or tilt every second or two - or as it
		/// listens - a held tilt with a slow nod now and then - on top of a turn toward the one it talks with
		/// </summary>
		/// <param name="weight">How much of the motion is shown, from 0 to 1</param>
		/// <param name="look">Degrees to the right the head turns toward the one it talks with</param>
		private void TurnTalkingHead(float weight, float look)
		{
			float now = Time.time;
			if (now >= nextBeat)
			{
				StartBeat(now);
			}
			float pitch;
			float yaw;
			float roll;
			if (talkShape == TalkMode.Speaking)
			{
				float x = now * SpeakNoiseSpeed;
				pitch = SpeakNoisePitch * Noise(x, 0);
				yaw = SpeakNoiseYaw * Noise(x, 1);
				roll = SpeakNoiseRoll * Noise(x, 2);
			}
			else
			{
				float x = now * ListenNoiseSpeed;
				pitch = ListenNoisePitch * Noise(x, 0);
				yaw = ListenNoiseYaw * Noise(x, 1);
				roll = listenTilt;
			}
			float beat = PoseCurves.BeatShape(now, beatStart, beatTime, beatDouble);
			pitch += beatPitch * beat;
			roll += beatRoll * beat;
			bones.TurnHead(pitch * weight, yaw * weight + look, roll * weight);
		}

		/// <summary>
		/// Starts the head's next nod or tilt and picks when the one after it starts
		/// </summary>
		/// <param name="now">The time</param>
		private void StartBeat(float now)
		{
			beatStart = now;
			if (talkShape == TalkMode.Speaking)
			{
				beatDouble = false;
				beatTime = Random.Range(SpeakBeatTimeMin, SpeakBeatTimeMax);
				if (Random.value < SpeakNodChance)
				{
					beatPitch = Random.Range(SpeakNodMin, SpeakNodMax);
					beatRoll = Random.Range(-2f, 2f);
				}
				else
				{
					beatPitch = Random.Range(-2f, 3f);
					beatRoll = Random.Range(SpeakTiltMin, SpeakTiltMax) * ((Random.value < 0.5f) ? -1f : 1f);
				}
				nextBeat = now + beatTime + Random.Range(SpeakBeatIntervalMin, SpeakBeatIntervalMax);
				return;
			}
			beatDouble = (Random.value < ListenDoubleChance);
			beatTime = Random.Range(ListenNodTimeMin, ListenNodTimeMax) * (beatDouble ? 1.5f : 1f);
			beatPitch = Random.Range(ListenNodMin, ListenNodMax);
			beatRoll = 0f;
			nextBeat = now + beatTime + Random.Range(ListenNodIntervalMin, ListenNodIntervalMax);
		}

		/// <summary>
		/// Reads this viking's smooth noise on one channel
		/// </summary>
		/// <param name="x">Where along the noise, which wanders as it grows</param>
		/// <param name="channel">Which of the head's turns it's for</param>
		/// <returns>From -1 to 1</returns>
		private float Noise(float x, int channel)
		{
			return((Mathf.PerlinNoise(x, noiseSeed + channel * 17.3f) - 0.5f) * 2f);
		}

		/// <summary>
		/// Puts back each bone the poses turned at the end of every frame, once it's been drawn
		/// </summary>
		/// <returns>The coroutine</returns>
		private IEnumerator PutBack()
		{
			WaitForEndOfFrame wait = new WaitForEndOfFrame();
			while (true)
			{
				yield return wait;
				HandshakePose.PutBackFor(humanoid);
				bones.PutBack();
			}
		}
	}

	/// <summary>
	/// The timing and shape of a PC viking's poses - how its stretch reaches up and eases out, how its head nods, what a
	/// client does with the emote in the ZDO, when a stretch is fresh enough to play, and when it's on its feet
	/// </summary>
	internal static class PoseCurves
	{
		/// <summary>
		/// What a client does with its animator when the emote in the ZDO changes
		/// </summary>
		internal enum EmoteStep
		{
			/// <summary>
			/// Nothing
			/// </summary>
			None,

			/// <summary>
			/// Ends the emote playing
			/// </summary>
			Stop,

			/// <summary>
			/// Turns on the emote's looping bool
			/// </summary>
			Loop,

			/// <summary>
			/// Sets the emote's trigger to play it once
			/// </summary>
			Trigger
		}

		/// <summary>
		/// Works out how much of the stretch is shown at a moment in it - reaching StretchPose.ReachAtHalf of it half
		/// way through the reach up and creeping through the rest over the other half, then easing out
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <returns>The weight, from 0 to 1</returns>
		internal static float StretchCurve(float time)
		{
			if (time <= 0f || time >= StretchPose.Duration)
			{
				return(0f);
			}
			float rise = StretchPose.Duration - StretchPose.EaseOut;
			if (time < rise)
			{
				float exponent = Mathf.Log(1f - StretchPose.ReachAtHalf) / Mathf.Log(0.5f);
				return(1f - Mathf.Pow(1f - time / rise, exponent));
			}
			return(Mathf.SmoothStep(0f, 1f, (StretchPose.Duration - time) / StretchPose.EaseOut));
		}

		/// <summary>
		/// Works out how far the arms have swung from reaching up in front of the head to pointing straight up, which
		/// they do over the second half of the reach up and keep through easing out
		/// </summary>
		/// <param name="time">Seconds since the stretch started</param>
		/// <returns>From 0 in front to 1 straight up</returns>
		internal static float StretchArmsUp(float time)
		{
			float half = (StretchPose.Duration - StretchPose.EaseOut) / 2f;
			return(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - half) / half)));
		}

		/// <summary>
		/// Works out how far through its nod or tilt the head is, rising and falling smoothly, twice for a double nod
		/// </summary>
		/// <param name="now">The time</param>
		/// <param name="start">When the nod or tilt started, or a negative number when there's none</param>
		/// <param name="time">How long it takes, in seconds</param>
		/// <param name="isDouble">Whether it's a double nod</param>
		/// <returns>From 0 at rest to 1 at the deepest</returns>
		internal static float BeatShape(float now, float start, float time, bool isDouble)
		{
			if (start < 0f)
			{
				return(0f);
			}
			float progress = (now - start) / time;
			if (progress < 0f || progress > 1f)
			{
				return(0f);
			}
			float wave = Mathf.Sin(Mathf.PI * progress * (isDouble ? 2f : 1f));
			return(wave * wave);
		}

		/// <summary>
		/// Checks whether something that started at a moment is recent enough for a client that sees it now to play it -
		/// no more than LateLimit ago
		/// </summary>
		/// <param name="started">When it started, in ZNet time ticks</param>
		/// <param name="now">The time, in ZNet time ticks</param>
		/// <returns>True when it is</returns>
		internal static bool IsFresh(long started, long now)
		{
			return(now - started <= NetTime.Ticks(VikingPoses.LateLimit));
		}

		/// <summary>
		/// Works out what a client does with its animator when the emote in the ZDO changes, the way the player's emotes
		/// are played - a one-shot only while it's fresh, a looping one whenever it's on, and otherwise the emote playing
		/// ends, unless the client has only just read the ZDO, when nothing was playing
		/// </summary>
		/// <param name="first">Whether this is the first time the client reads the emote</param>
		/// <param name="emote">The emote's name without "emote_", or "" for none</param>
		/// <param name="oneshot">Whether it plays once</param>
		/// <param name="started">When it started, in ZNet time ticks</param>
		/// <param name="now">The time, in ZNet time ticks</param>
		/// <returns>What to do</returns>
		internal static EmoteStep EmoteAction(bool first, string emote, bool oneshot, long started, long now)
		{
			if (emote == "" || (oneshot && !IsFresh(started, now)))
			{
				return((first ? EmoteStep.None : EmoteStep.Stop));
			}
			return((oneshot ? EmoteStep.Trigger : EmoteStep.Loop));
		}

		/// <summary>
		/// Checks whether a stretch in the ZDO is one to play - there is one, and it's fresh
		/// </summary>
		/// <param name="started">When it started, in ZNet time ticks, or 0 for none</param>
		/// <param name="now">The time, in ZNet time ticks</param>
		/// <returns>True when it is</returns>
		internal static bool StretchFresh(long started, long now)
		{
			return(started != 0L && IsFresh(started, now));
		}

		/// <summary>
		/// Checks whether a pose has the viking up on its feet, from how high its hips are above its lower foot
		/// </summary>
		/// <param name="hips">Where its hips are</param>
		/// <param name="leftFoot">Where its left foot is</param>
		/// <param name="rightFoot">Where its right foot is</param>
		/// <param name="up">The viking's up, of length 1</param>
		/// <param name="scale">How much the viking is scaled up along its up</param>
		/// <returns>True when its hips are StandingHipHeight, scaled, above its lower foot or higher</returns>
		internal static bool IsStanding(Vector3 hips, Vector3 leftFoot, Vector3 rightFoot, Vector3 up, float scale)
		{
			float foot = Mathf.Min(Vector3.Dot(leftFoot, up), Vector3.Dot(rightFoot, up));
			return(Vector3.Dot(hips, up) - foot >= VikingPoses.StandingHipHeight * scale);
		}
	}
}
