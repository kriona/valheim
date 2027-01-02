using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The day of one of a Dvergr envoy in the village it visits (see Envoy) - walking in to its spot by the fire, then
	/// idling there, strolling about, petting the village's animals and talking with the village's vikings, going after
	/// the raiders through a raid and keeping to its spot between them, and in the afternoon its giver handing the
	/// village its gift before the envoy says goodbye and walks off out of every player's sight. It leaves at once when another of the envoy dies, or once the
	/// raid is over when one is on
	/// </summary>
	/// <remarks>
	/// It runs on the client that owns the creature, after the game's AI has had its update (see EnvoyAIPatch), and only
	/// while the creature has nothing to fight - the game's AI fights as it always does, and its wandering is left out
	/// (see EnvoyIdlePatch). A talk with one of the village's
	/// vikings only goes on while this client runs them both (see EnvoyTalk)
	/// </remarks>
	internal partial class EnvoyLife : MonoBehaviour
	{
		/// <summary>
		/// What it's doing
		/// </summary>
		private enum Doing
		{
			Choose,
			Arrive,
			Idle,
			Spot,
			Stroll,
			TavernSit,
			Pet,
			Talk,
			Gift,
			GiftChest,
			Leave,
			Raid,
			FollowEscort
		}

		/// <summary>
		/// How far from the fire the envoy keeps its spots, and how near one has to be to its spot, in meters
		/// </summary>
		private const float SpotRadius = 6f;
		private const float SpotReach = 1.5f;

		/// <summary>
		/// The most of the envoy there are, which its spots are spread out for
		/// </summary>
		private const int SpotCount = 5;

		/// <summary>
		/// How far it looks for one of the village's vikings to talk to, in meters
		/// </summary>
		private const float TalkSearch = 30f;

		/// <summary>
		/// How likely each thing it does by day is, by weight - a Dvergr viking talks far more than the Dvergr
		/// </summary>
		private const float VikingTalkWeight = 100f;
		private const float DvergrTalkWeight = 30f;
		private const float PetWeight = 10f;
		private const float SpotWeight = 20f;
		private const float StrollWeight = 40f;
		private const float IdleWeight = 25f;

		/// <summary>
		/// How long it idles, and stands at its spot, at least and at most, in seconds
		/// </summary>
		private const float IdleTimeMin = 4f;
		private const float IdleTimeMax = 12f;
		private const float SpotTimeMin = 20f;
		private const float SpotTimeMax = 40f;

		/// <summary>
		/// How long the giver looks for one of the village's vikings to hand the gift to, and how long the rest of the
		/// envoy waits for it to be handed over before leaving anyway, in seconds
		/// </summary>
		private const float GiftLookTime = 60f;
		private const float GiftWaitTime = 120f;

		/// <summary>
		/// How far past the village's edge it walks as it leaves before heading off out of sight, in meters
		/// </summary>
		private const float LeaveReach = 25f;

		/// <summary>
		/// How long after it loads it looks at whether the envoy left while no player was near, in seconds, so the
		/// village's vikings have loaded to take its gift
		/// </summary>
		private const float AwayCheckDelay = 3f;

		/// <summary>
		/// On the giver, whether it has handed the gift over, or given up on it
		/// </summary>
		public static readonly int GiftDoneKey = "kriona.VikingVillages.envoyGiftDone".GetStableHashCode();

		/// <summary>
		/// Every envoy loaded on this client, and each by its AI, for the patch that runs it
		/// </summary>
		public static readonly List<EnvoyLife> All = new List<EnvoyLife>();
		private static readonly Dictionary<BaseAI, EnvoyLife> byAI = new Dictionary<BaseAI, EnvoyLife>();

		/// <summary>
		/// The animals the envoy is petting, so two don't go for the same one
		/// </summary>
		private static readonly HashSet<Character> petted = new HashSet<Character>();

		private Character character;
		private MonsterAI ai;
		private ZNetView nview;
		private Village village;

		/// <summary>
		/// What it's doing, since when in Time.time seconds, and until when for something it does a while
		/// </summary>
		private Doing doing = Doing.Choose;
		private float doingSince;
		private float until;

		/// <summary>
		/// Where it's walking to for a stroll, and whether it has somewhere
		/// </summary>
		private Vector3 strollTo;
		private bool hasStroll;

		/// <summary>
		/// The animal it's petting, and when it petted it, or -1 before it has
		/// </summary>
		private Character pet;
		private float pettedAt = -1f;

		/// <summary>
		/// The talk it's in, or null
		/// </summary>
		private EnvoyTalk talk;

		/// <summary>
		/// How its head moves in a talk
		/// </summary>
		private VikingPoses.TalkMode talkMode = VikingPoses.TalkMode.None;

		/// <summary>
		/// Where it walks out to as it leaves, whether it has somewhere, whether it's past it, and whether it has said
		/// goodbye
		/// </summary>
		private Vector3 away;
		private bool hasAway;
		private bool outside;
		private bool saidGoodbye;

		/// <summary>
		/// Whether it has looked at whether the envoy left while no player was near, when it next notes it's loaded, and
		/// when it loaded, in Time.time seconds
		/// </summary>
		private bool awayChecked;
		private float nextSeen;
		private float loadedAt;

		/// <summary>
		/// Whether a Dvergr viking's name has been noted on the village, and whether a walk it just ended couldn't get
		/// there
		/// </summary>
		private bool nameNoted;
		private bool walkFailed;

		/// <summary>
		/// How its walk is getting on, for giving up on it (see Walk)
		/// </summary>
		private readonly EnvoyWalk walk = new EnvoyWalk();

		/// <summary>
		/// When it came to its spot in the middle on this client, in Time.time seconds, or -1 when it hasn't
		/// </summary>
		public float ArrivedAt { get; private set; } = -1f;

		/// <summary>
		/// Puts a life on one of an envoy, when it hasn't one yet
		/// </summary>
		/// <param name="instance">The creature's game object</param>
		public static void Attach(GameObject instance)
		{
			if (instance != null && instance.GetComponent<EnvoyLife>() == null)
			{
				instance.AddComponent<EnvoyLife>();
			}
		}

		/// <summary>
		/// Finds the life of the creature an AI moves, when it's one of an envoy
		/// </summary>
		/// <param name="ai">The AI</param>
		/// <returns>Its life, or null</returns>
		public static EnvoyLife Of(BaseAI ai)
		{
			return((ai != null && byAI.TryGetValue(ai, out EnvoyLife life)) ? life : null);
		}

		/// <summary>
		/// Finds its parts, lists it and listens for another of the envoy dying
		/// </summary>
		private void Awake()
		{
			character = GetComponent<Character>();
			ai = GetComponent<MonsterAI>();
			nview = GetComponent<ZNetView>();
			loadedAt = Time.time;
			All.Add(this);
			if (ai != null)
			{
				byAI[ai] = this;
			}
			if (nview != null && nview.GetZDO() != null)
			{
				nview.Register<Vector3, string>(Envoy.LostRpc, RPC_Lost);
			}
		}

		/// <summary>
		/// Ends its talk, lets go of a tavern chair it claimed, and takes it off the lists
		/// </summary>
		private void OnDestroy()
		{
			EndTalk();
			ReleasePet();
			if (tavernSeatView != null && nview != null && nview.IsValid())
			{
				VillageLife.ReleaseFor(tavernSeatView, nview.GetZDO().m_uid);
			}
			All.Remove(this);
			if (ai != null)
			{
				byAI.Remove(ai);
			}
		}

		/// <summary>
		/// Gets the creature
		/// </summary>
		/// <returns>The creature</returns>
		public Character Body()
		{
			return(character);
		}

		/// <summary>
		/// Gets the creature's ZDO
		/// </summary>
		/// <returns>The ZDO, or null when it's gone</returns>
		private ZDO Zdo()
		{
			return((nview != null && nview.IsValid()) ? nview.GetZDO() : null);
		}

		/// <summary>
		/// Checks whether the envoy comes from the Ashlands, for its lines and its gift (see Envoy.FromAshlands)
		/// </summary>
		/// <returns>True when it does</returns>
		public bool FromAshlands()
		{
			return(Envoy.FromAshlands(Zdo()));
		}

		/// <summary>
		/// Gets the biome one of the envoy's Dvergr is from, which its lines go by (see PCDvergr.Home)
		/// </summary>
		/// <returns>The biome's index, the Mistlands' for a Dvergr viking</returns>
		private int DvergrHome()
		{
			return(PCDvergr.Home(VikingCore.IsVillageDvergr(character) ? Zdo() : null));
		}

		/// <summary>
		/// Checks whether it's one of the envoy's Dvergr, the Ambassador among them, rather than a Dvergr viking
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool IsDvergr()
		{
			return(Role() != Envoy.VikingRole);
		}

		/// <summary>
		/// Gets the lines it says out of some - its own land's Dvergr's in place of the Mistlands' Dvergr's when it's one
		/// of them (see AshlandsDvergrSpeech), with those about the water in a harbor (see MistlandsDvergrSpeech)
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <returns>Its lines</returns>
		internal string[] Own(string[] lines)
		{
			return(MistlandsDvergrSpeech.For(AshlandsDvergrSpeech.For(lines, DvergrHome()), CityKind.IsHarbor(village)));
		}

		/// <summary>
		/// Gets the talks it has out of some, the same way
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <returns>Its talks</returns>
		internal string[][] Own(string[][] talks)
		{
			return(MistlandsDvergrSpeech.For(AshlandsDvergrSpeech.For(talks, DvergrHome()), CityKind.IsHarbor(village)));
		}

		/// <summary>
		/// Gets when the envoy leaves, which tells its visit from another's
		/// </summary>
		/// <returns>When it leaves, in ZNet time ticks, or 0 when it's gone</returns>
		public long VisitId()
		{
			ZDO zdo = Zdo();
			return((zdo != null) ? zdo.GetLong(Envoy.LeaveAtKey, 0L) : 0L);
		}

		/// <summary>
		/// Gets the farm of the village the envoy visits
		/// </summary>
		/// <returns>The farm, or zero when it's gone</returns>
		public Vector3 HostFarm()
		{
			ZDO zdo = Zdo();
			return((zdo != null) ? Envoy.HostOf(zdo) : Vector3.zero);
		}

		/// <summary>
		/// Checks whether it visits a village
		/// </summary>
		/// <param name="other">The village</param>
		/// <returns>True when it does</returns>
		public bool Visits(Village other)
		{
			return(other != null && Utils.DistanceXZ(HostFarm(), other.Farm) < 1f);
		}

		/// <summary>
		/// Checks whether it's dead or gone
		/// </summary>
		/// <returns>True when it is</returns>
		public bool Gone()
		{
			return(character == null || character.IsDead() || Zdo() == null);
		}

		/// <summary>
		/// Gets what it is (see Envoy.RogueRole, MageRole and VikingRole)
		/// </summary>
		/// <returns>Its role</returns>
		public int Role()
		{
			ZDO zdo = Zdo();
			return((zdo != null) ? zdo.GetInt(Envoy.RoleKey, Envoy.RogueRole) : Envoy.RogueRole);
		}

		/// <summary>
		/// Gets a Dvergr viking's background (see Envoy.FormerVillager, OldFriend and BackAmongVikings)
		/// </summary>
		/// <returns>The background</returns>
		public int Background()
		{
			ZDO zdo = Zdo();
			return((zdo != null) ? zdo.GetInt(Envoy.BackgroundKey, Envoy.FormerVillager) : Envoy.FormerVillager);
		}

		/// <summary>
		/// Gets the village it visits, once it's loaded
		/// </summary>
		/// <returns>The village, or null</returns>
		public Village Host()
		{
			if (village == null || village.Zdo == null || !village.Zdo.IsValid())
			{
				village = Village.ForFarm(HostFarm());
			}
			return(village);
		}

		/// <summary>
		/// Checks whether its life steers it through doors (see VikingDoors), on its owner - a rogue or mage of an envoy
		/// visiting a city, which goes into the city's buildings: the Jarl's house, the Merchant's shop and the others.
		/// Its Dvergr vikings' own AI walks them through doors
		/// </summary>
		/// <returns>True when it does</returns>
		public bool UsesDoors()
		{
			if (character == null || VikingCore.IsDvergrViking(character) || nview == null || !nview.IsValid() || !nview.IsOwner())
			{
				return(false);
			}
			Village host = Host();
			return(host != null && host.IsCity());
		}

		/// <summary>
		/// Tells it, on every client, that another of the envoy died, and where - its owner notes it so it leaves
		/// </summary>
		/// <param name="at">Where it died</param>
		/// <param name="name">A Dvergr viking's name, or ""</param>
		public void Told(Vector3 at, string name)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(Envoy.LostRpc, at, name ?? "");
			}
		}

		/// <summary>
		/// Notes, on its owner, that another of the envoy died, ending what it's doing so it leaves - once the raid is over
		/// when one is on
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="at">Where it died</param>
		/// <param name="name">A Dvergr viking's name, or ""</param>
		private void RPC_Lost(long sender, Vector3 at, string name)
		{
			if (!nview.IsOwner() || nview.GetZDO().GetVec3(Envoy.LostKey, Vector3.zero) != Vector3.zero)
			{
				return;
			}
			nview.GetZDO().Set(Envoy.LostKey, at);
			if (doing != Doing.Leave)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Checks whether it's free to talk to one of the village's vikings - it has come to its spot, is standing,
		/// idling or strolling about with nothing to fight, it isn't leaving, and this client runs it
		/// </summary>
		/// <returns>True when it is</returns>
		public bool FreeToTalk()
		{
			ZDO zdo = Zdo();
			if (zdo == null || !nview.IsOwner() || character.IsDead() || ai == null || ai.m_targetCreature != null || talk != null)
			{
				return(false);
			}
			if (!zdo.GetBool(Envoy.ArrivedKey) || zdo.GetVec3(Envoy.LostKey, Vector3.zero) != Vector3.zero || NetTime.Now() >= zdo.GetLong(Envoy.LeaveAtKey, 0L))
			{
				return(false);
			}
			return(doing == Doing.Idle || doing == Doing.Spot || doing == Doing.Stroll || doing == Doing.Choose || (doing == Doing.TavernSit && seated));
		}

		/// <summary>
		/// Starts it talking with one of the village's vikings who has come up to it
		/// </summary>
		/// <param name="session">The talk</param>
		public void JoinTalk(EnvoyTalk session)
		{
			EndTalk();
			talk = session;
			SetDoing(Doing.Talk);
		}

		/// <summary>
		/// Starts a talk one of the village's vikings has with it, picked by what it is - with a Dvergr viking by its
		/// background, the Ambassador or one of the Dvergr, a harbor's Dvergr having their own talks with those two (see
		/// MistlandsDvergrSpeech)
		/// </summary>
		/// <param name="villager">The village's viking</param>
		/// <param name="other">The name of another of the village's vikings, or ""</param>
		/// <returns>The talk, or null when there's none to have</returns>
		public EnvoyTalk TalkFrom(Character villager, string other)
		{
			Host();
			Dictionary<string, string> values = WithJarl(EnvoySpeech.Values("", VillageNames.Get(village), other, "", FromAshlands()));
			string[][] dvergr = (IsAmbassador() ? EnvoySpeech.VillagerAmbassadorTalks : EnvoySpeech.VillagerDvergrTalks);
			if (VillageDvergrSpeech.Is(villager))
			{
				dvergr = (IsAmbassador() ? MistlandsDvergrSpeech.ToAmbassadorTalks : MistlandsDvergrSpeech.ToEnvoyTalks);
			}
			string[] lines = ((Role() == Envoy.VikingRole) ? EnvoySpeech.PickTalk(EnvoySpeech.ByBackground(EnvoySpeech.VillagerVikingTalks, Background()), values) : EnvoySpeech.PickTalk(Own(dvergr), values));
			return((lines != null) ? new EnvoyTalk(character, villager, false, lines) : null);
		}

		/// <summary>
		/// Picks a Dvergr viking's greeting for a player, by its background (see EnvoySpeech.Greeting)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <returns>The line, or null when it isn't a Dvergr viking</returns>
		public string Greeting(Player player, bool known)
		{
			if (Role() != Envoy.VikingRole)
			{
				return(null);
			}
			Host();
			Dictionary<string, string> values = EnvoySpeech.Values(player.GetPlayerName(), VillageNames.Get(village), OtherVillager(null), "", FromAshlands());
			string line = EnvoySpeech.Greeting(Background(), known, VikingNames.Get(character), values);
			return((line.Length > 0) ? line : null);
		}

		/// <summary>
		/// Picks what a Dvergr viking says to a player it knows talking to it, by its background (see
		/// EnvoySpeech.Answer)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null when it isn't a Dvergr viking or none fits</returns>
		public string Answer(Player player)
		{
			if (Role() != Envoy.VikingRole)
			{
				return(null);
			}
			Host();
			Dictionary<string, string> values = EnvoySpeech.Values(player.GetPlayerName(), VillageNames.Get(village), OtherVillager(null), "", FromAshlands());
			return(EnvoySpeech.Answer(Background(), values));
		}

		/// <summary>
		/// Runs its day after the game's AI has had its update, on its owner, while the mod runs
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		public void AfterAI(float dt)
		{
			if (character == null || ai == null || nview == null || !nview.IsValid() || !nview.IsOwner() || character.IsDead() || !ServerCheck.Active)
			{
				return;
			}
			// What it says is picked for it, so it doesn't say the same as last time (see LineMemory)
			Character before = VikingSpeech.Speaker;
			VikingSpeech.Speaker = character;
			long timed = PerfLog.Start();
			try
			{
				Run(dt);
			}
			finally
			{
				VikingSpeech.Speaker = before;
				PerfLog.End(PerfLog.EnvoyGroup, "its day", timed);
			}
		}

		/// <summary>
		/// Runs its day (see AfterAI) - once it has loaded a few seconds, it's gone at once when the envoy left while no
		/// player was near, its giver handing the gift over to one of the village's vikings as it goes - holding still out
		/// of a fight for a viking shaking its hand (see UpdateShaken) or facing a player it answered (see UpdateFacing)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void Run(float dt)
		{
			ZDO zdo = nview.GetZDO();
			long now = NetTime.Now();
			if (!awayChecked)
			{
				if (Time.time - loadedAt < AwayCheckDelay)
				{
					return;
				}
				awayChecked = true;
				if (Traveler.LeftWhileAway(now, zdo.GetLong(Envoy.LeaveAtKey, 0L), zdo.GetLong(Envoy.SeenKey, 0L), NetTime.Ticks(Envoy.UnseenGap)))
				{
					LeaveWhileAway();
					return;
				}
			}
			if (Time.time >= nextSeen)
			{
				nextSeen = Time.time + Envoy.SeenInterval;
				zdo.Set(Envoy.SeenKey, now);
			}
			if (Host() == null)
			{
				LeaveSeat();
				ai.MoveAwayAndDespawn(dt, false);
				return;
			}
			if (!nameNoted && Role() == Envoy.VikingRole)
			{
				nameNoted = Envoy.NoteName(village, zdo);
			}
			if (ai.m_targetCreature != null || ai.m_targetStatic != null)
			{
				LeaveSeat();
				EndTalk();
				ReleasePet();
				if (doing != Doing.Leave)
				{
					SetDoing(Doing.Choose);
				}
				return;
			}
			UpdateChat();
			// Each part is timed for the test log, so a slow update says which part it was
			long part = PerfLog.Start();
			// Through a raid on a village it goes after the raiders, as the village's vikings do
			bool raid = (doing != Doing.Leave && doing != Doing.Arrive && HuntRaid());
			// Through a raid on a city its rogues get up from their tavern chairs, alert with the rest (see AlertInRaid)
			raid = (raid || LeavesTavernForRaid());
			part = PerfLog.Next(PerfLog.EnvoyGroup, "raids", part);
			if (raid)
			{
				LeaveSeat();
				SetDoing(Doing.Choose);
				return;
			}
			bool held = (UpdateShaken() || UpdateFacing());
			part = PerfLog.Next(PerfLog.EnvoyGroup, "handshakes and facing players", part);
			if (held)
			{
				return;
			}
			if (!KeepsSeat())
			{
				LeaveSeat();
			}
			part = PerfLog.Next(PerfLog.EnvoyGroup, "its seat", part);
			Doing was = doing;
			RunDoing(dt);
			PerfLog.End(PerfLog.EnvoyGroup, DoingSection(was), part);
		}

		/// <summary>
		/// The name each thing it does is timed under (see DoingSection), made once each
		/// </summary>
		private static readonly Dictionary<Doing, string> doingSections = new Dictionary<Doing, string>();

		/// <summary>
		/// Names what it does for the test log's PerfLog, like "doing: Stroll"
		/// </summary>
		/// <param name="what">What it does</param>
		/// <returns>The name</returns>
		private static string DoingSection(Doing what)
		{
			if (!doingSections.TryGetValue(what, out string name))
			{
				name = "doing: " + what;
				doingSections[what] = name;
			}
			return(name);
		}

		/// <summary>
		/// Runs what it's doing now (see Run)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunDoing(float dt)
		{
			switch (doing)
			{
				case Doing.Arrive:
					RunArrive(dt);
					break;
				case Doing.Idle:
					RunIdle();
					break;
				case Doing.Spot:
					RunSpot(dt);
					break;
				case Doing.Stroll:
					RunStroll(dt);
					break;
				case Doing.TavernSit:
					RunTavernSit(dt);
					break;
				case Doing.Pet:
					RunPet(dt);
					break;
				case Doing.Talk:
				case Doing.Gift:
					RunTalk(dt);
					break;
				case Doing.GiftChest:
					RunGiftChest(dt);
					break;
				case Doing.Leave:
					RunLeave(dt);
					break;
				case Doing.Raid:
					RunRaid(dt);
					break;
				case Doing.FollowEscort:
					RunFollowEscort(dt);
					break;
				default:
					Choose();
					break;
			}
		}

		/// <summary>
		/// Starts doing something
		/// </summary>
		/// <param name="next">What</param>
		private void SetDoing(Doing next)
		{
			if (doing == Doing.Talk || doing == Doing.Gift)
			{
				EndTalk();
			}
			if (doing == Doing.Pet)
			{
				ReleasePet();
			}
			doing = next;
			doingSince = Time.time;
			walkFailed = false;
			walk.Reset();
		}

		/// <summary>
		/// Picks what it does next - leaving once another of the envoy died or the afternoon comes, and no raid is on,
		/// the giver handing the gift over first and the rest waiting for it, walking in until it has come to its spot,
		/// keeping to its spot through a raid between going after its raiders (see HuntRaid) - or in a city taking a place
		/// at its walls, gate or plaza (see PickRaidPost), the mages keeping with the Jarl keeping with their escorts
		/// instead (see Escort) - and by day talking, petting the village's
		/// animals, going back to its spot, strolling or idling - or in a city, its city day (see ChooseInCity)
		/// </summary>
		private void Choose()
		{
			ZDO zdo = nview.GetZDO();
			bool lost = (zdo.GetVec3(Envoy.LostKey, Vector3.zero) != Vector3.zero);
			bool raid = VillageRaids.On(village);
			// Through a raid it stays to fight, even once another of the envoy has died, and leaves once it's over
			if (Envoy.TimeToLeave(raid, lost, NetTime.Now(), zdo.GetLong(Envoy.LeaveAtKey, 0L)))
			{
				// One leaving counts as arrived even short of its spot, so no one waits for it or walks it in
				zdo.Set(Envoy.ArrivedKey, true);
				ChooseLeaving(zdo, lost);
				return;
			}
			if (!zdo.GetBool(Envoy.ArrivedKey))
			{
				SetDoing(Doing.Arrive);
				return;
			}
			// A mage keeping with the Jarl stays sitting with its escort while they do through a raid, and keeps by them
			// once they're up
			VillageLife escort = ((raid && village.IsCity()) ? Escort() : null);
			if (escort != null)
			{
				if (escort.HostsEnvoyNow())
				{
					ChooseInCity();
					return;
				}
				SetDoing(Doing.FollowEscort);
				return;
			}
			if (raid)
			{
				// In a city it takes a place at the walls or the gate, or in the plaza against fliers
				if (village.IsCity() && PickRaidPost())
				{
					SetDoing(Doing.Raid);
					return;
				}
				KeepSpotInRaid();
				return;
			}
			if (village.IsCity())
			{
				ChooseInCity();
				return;
			}
			VillageLife partner = FindVillager(false);
			Character animal = FindPetAnimal();
			float talkWeight = ((partner != null) ? ((Role() == Envoy.VikingRole) ? VikingTalkWeight : DvergrTalkWeight) : 0f);
			float petWeight = ((animal != null) ? PetWeight : 0f);
			float roll = Random.value * (talkWeight + petWeight + SpotWeight + StrollWeight + IdleWeight);
			if (roll < talkWeight)
			{
				StartTalk(partner);
				return;
			}
			roll -= talkWeight;
			if (roll < petWeight)
			{
				pet = animal;
				pettedAt = -1f;
				petted.Add(animal);
				SetDoing(Doing.Pet);
				return;
			}
			roll -= petWeight;
			if (roll < SpotWeight)
			{
				until = -1f;
				spotFor = -1f;
				SetDoing(Doing.Spot);
				return;
			}
			roll -= SpotWeight;
			if (roll < StrollWeight)
			{
				hasStroll = village.RandomOpenSpot(out strollTo);
				SetDoing(Doing.Stroll);
				return;
			}
			until = Time.time + Random.Range(IdleTimeMin, IdleTimeMax);
			SetDoing(Doing.Idle);
		}

		/// <summary>
		/// Picks what it does as the envoy leaves - the giver looking for one of the village's vikings to hand the gift
		/// to first, the rest of the envoy going on with its day until the gift is handed over or for GiftWaitTime at
		/// most, then leaving - and leaving at once without the gift when another of the envoy died
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="lost">Whether another of the envoy died</param>
		private void ChooseLeaving(ZDO zdo, bool lost)
		{
			if (lost)
			{
				SetDoing(Doing.Leave);
				return;
			}
			EnvoyLife giver = Giver();
			bool given = Envoy.GiftGiven(village, VisitId());
			if (giver == this && !given && !zdo.GetBool(GiftDoneKey))
			{
				SetDoing(Doing.Gift);
				return;
			}
			bool waiting = (!given && giver != null && giver != this && !giver.Gone() && giver.Zdo() != null && !giver.Zdo().GetBool(GiftDoneKey));
			long leaveAt = zdo.GetLong(Envoy.LeaveAtKey, 0L);
			if (waiting && NetTime.Now() - leaveAt < NetTime.Ticks(GiftWaitTime))
			{
				until = Time.time + Random.Range(IdleTimeMin, IdleTimeMax);
				SetDoing(Doing.Spot);
				return;
			}
			SetDoing(Doing.Leave);
		}

		/// <summary>
		/// Finds which of the envoy loaded here gives the gift (see Envoy.GiverIndex)
		/// </summary>
		/// <returns>The giver, or null when none is loaded</returns>
		private EnvoyLife Giver()
		{
			long visit = VisitId();
			Vector3 farm = HostFarm();
			List<KeyValuePair<int, int>> members = new List<KeyValuePair<int, int>>();
			List<EnvoyLife> lives = All.FindAll((EnvoyLife other) => !other.Gone() && other.VisitId() == visit && other.HostFarm() == farm);
			foreach (EnvoyLife other in lives)
			{
				members.Add(new KeyValuePair<int, int>(other.Role(), other.Zdo().GetInt(Envoy.IndexKey, 0)));
			}
			int index = Envoy.GiverIndex(members);
			return(lives.Find((EnvoyLife other) => other.Zdo().GetInt(Envoy.IndexKey, 0) == index));
		}

		/// <summary>
		/// Finds one of the village's vikings this client runs within TalkSearch to talk to - free to talk (see
		/// VillageLife.FreeForEnvoy), or for the gift, any that's up and about with nothing to fight
		/// </summary>
		/// <param name="anyAwake">True to take any that's up and about, not only one free to talk</param>
		/// <param name="gift">Whether it's to hand the gift to, which leaves out a harbor's Dvergr</param>
		/// <returns>The nearest such viking, or null when there's none</returns>
		private VillageLife FindVillager(bool anyAwake, bool gift = false)
		{
			VillageLife nearest = null;
			float nearestDistance = TalkSearch;
			foreach (VillageLife life in VillageLife.All)
			{
				if (life == null || !life.FreeForEnvoy(village, anyAwake, IsDvergr() && !gift))
				{
					continue;
				}
				float distance = Vector3.Distance(life.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = life;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Starts a talk with one of the village's vikings, picked by what it is - a Dvergr viking's by its background,
		/// asking about another of the village's vikings now and then, or one of the Dvergr's - about trade with a city's
		/// Merchant, and about life on the water with a harbor's Dvergr (see MistlandsDvergrSpeech)
		/// </summary>
		/// <param name="partner">The village's viking</param>
		private void StartTalk(VillageLife partner)
		{
			Dictionary<string, string> values = EnvoySpeech.Values("", VillageNames.Get(village), OtherVillager(partner.Body()), "", FromAshlands());
			string[][] dvergr = ((CityProfessions.Of(partner.Body().m_nview.GetZDO()) == CityProfessions.Profession.Merchant) ? EnvoySpeech.MerchantTalks : EnvoySpeech.DvergrTalks);
			if (VillageDvergrSpeech.Is(partner.Body()))
			{
				dvergr = MistlandsDvergrSpeech.FromEnvoyTalks;
			}
			string[] lines = ((Role() == Envoy.VikingRole) ? EnvoySpeech.PickTalk(EnvoySpeech.ByBackground(EnvoySpeech.VikingTalks, Background()), values) : EnvoySpeech.PickTalk(Own(dvergr), values));
			if (lines == null)
			{
				until = Time.time + Random.Range(IdleTimeMin, IdleTimeMax);
				SetDoing(Doing.Idle);
				return;
			}
			EnvoyTalk session = new EnvoyTalk(character, partner.Body(), true, lines);
			partner.JoinEnvoyTalk(session);
			talk = session;
			SetDoing(Doing.Talk);
		}

		/// <summary>
		/// Picks the name of one of the village's vikings, at random, other than one
		/// </summary>
		/// <param name="not">The one to leave out, or null</param>
		/// <returns>Its name, or "" when there's none</returns>
		internal string OtherVillager(Character not)
		{
			List<string> names = new List<string>();
			if (Host() != null)
			{
				foreach (Character fellow in village.Vikings())
				{
					string name = ((fellow != not) ? VikingNames.CallName(fellow) : "");
					if (name.Length > 0)
					{
						names.Add(name);
					}
				}
			}
			return((names.Count > 0) ? names[Random.Range(0, names.Count)] : "");
		}

		/// <summary>
		/// Finds one of the village's animals to pet - its livestock, or an animal a traveler brought or left it (see
		/// TravelerPets.PettableIn) - that no other of the envoy is petting
		/// </summary>
		/// <returns>The animal, or null</returns>
		private Character FindPetAnimal()
		{
			List<Character> animals = new List<Character>();
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other.IsDead() || petted.Contains(other))
				{
					continue;
				}
				bool livestock = (other.IsTamed() && FarmSpawns.IsLivestock(other) && village.Contains(other.transform.position));
				if (livestock || TravelerPets.PettableIn(other, village))
				{
					animals.Add(other);
				}
			}
			return((animals.Count > 0) ? animals[Random.Range(0, animals.Count)] : null);
		}

		/// <summary>
		/// Lets go of the animal it was petting
		/// </summary>
		private void ReleasePet()
		{
			if (pet != null)
			{
				petted.Remove(pet);
				pet = null;
			}
		}

		/// <summary>
		/// Walks toward a spot - shut out of a city at night, calling at a gate to be let in first (see CallAtCityGate) -
		/// giving up once it's getting nowhere or has walked too long (see EnvoyWalk)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="to">The spot</param>
		/// <param name="reach">How near it has to get, in meters</param>
		/// <param name="followsMoving">True for a walk to someone or something that moves</param>
		/// <returns>True once it's there, or it can't get there, noted in walkFailed</returns>
		private bool Walk(float dt, Vector3 to, float reach, bool followsMoving = false)
		{
			if (Utils.DistanceXZ(transform.position, to) <= reach)
			{
				ai.StopMoving();
				return(true);
			}
			if (CallAtCityGate(dt, to))
			{
				return(false);
			}
			bool done = ai.MoveTo(dt, to, reach, false);
			if (GoingInByGate())
			{
				return(false);
			}
			// The game's AI stops and calls it done when it finds no path there
			bool noWay = (done && Utils.DistanceXZ(transform.position, to) > reach + 1f);
			if (noWay || (!done && walk.Note(transform.position, to, Time.time, followsMoving)))
			{
				ai.StopMoving();
				walk.Reset();
				walkFailed = true;
				return(true);
			}
			return(done);
		}

		/// <summary>
		/// Describes for the log how far short of a spot its walk there ended, when it couldn't get there (see Walk)
		/// </summary>
		/// <param name="spot">The spot it walked to</param>
		/// <returns>The words, like ", as near as it could get - stopped at (...), 46.0m from its spot at (...)", or nothing
		/// when it got there</returns>
		private string ShortOf(Vector3 spot)
		{
			if (!walkFailed)
			{
				return("");
			}
			return(", as near as it could get - stopped at " + Coords.Of(transform.position) + ", " + Utils.DistanceXZ(transform.position, spot).ToString("F1") + "m from its spot at " + Coords.Of(spot));
		}

		/// <summary>
		/// Stands still, facing a spot
		/// </summary>
		/// <param name="point">The spot</param>
		private void Face(Vector3 point)
		{
			ai.StopMoving();
			Vector3 look = point;
			look.y = character.GetEyePoint().y;
			ai.LookAt(look);
		}

		/// <summary>
		/// Gets its spot by the village's fire (see Envoy.RingSpot), on ground it can stand on when there's some near - or
		/// in a city, for one keeping with the Merchant or the Jarl, in their house (see CitySpot)
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 Spot()
		{
			if (CitySpot(out Vector3 inHouse))
			{
				return(inHouse);
			}
			Fireplace fire = village.Fire();
			Vector3 center = ((fire != null) ? fire.transform.position : village.Middle);
			ZDO zdo = nview.GetZDO();
			Vector3 spot = Envoy.RingSpot(center, zdo.GetVec3(Envoy.FromKey, transform.position), zdo.GetInt(Envoy.IndexKey, 0), SpotCount, SpotRadius);
			if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, spot, 3f, Pathfinding.AgentType.Humanoid))
			{
				spot = valid;
			}
			return(spot);
		}

		/// <summary>
		/// Walks in to its spot by the fire, then notes it has come to the village's middle - a mage keeping with a city's
		/// Jarl meeting its escort, the Jarl or the Jarl's spouse, at the gate and walking in with them first (see
		/// ArriveWithEscort) - or leaves from where it is once it's time to (see Choose)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunArrive(float dt)
		{
			ZDO zdo = nview.GetZDO();
			bool lost = (zdo.GetVec3(Envoy.LostKey, Vector3.zero) != Vector3.zero);
			if (Envoy.TimeToLeave(VillageRaids.On(village), lost, NetTime.Now(), zdo.GetLong(Envoy.LeaveAtKey, 0L)))
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo(LogName() + " leaves before coming to its spot in " + VillageNames.Get(village) + ", at " + Coords.Of(transform.position) + (lost ? ", another of the envoy having died" : ", as it's time to"));
				}
				TestLog.Count("City", "Dvergr envoy leaving before coming to its spot");
				SetDoing(Doing.Choose);
				return;
			}
			if (ArriveWithEscort(dt))
			{
				return;
			}
			Vector3 spot = Spot();
			if (!Walk(dt, spot, SpotReach))
			{
				return;
			}
			zdo.Set(Envoy.ArrivedKey, true);
			ArrivedAt = Time.time;
			Plugin.Log.LogInfo(LogName() + " came to the middle of " + VillageNames.Get(village) + ShortOf(spot));
			SetDoing(Doing.Choose);
		}

		/// <summary>
		/// Stands about a while
		/// </summary>
		private void RunIdle()
		{
			ai.StopMoving();
			if (Time.time >= until)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Walks back to its spot by the fire, then stands there a while - or one keeping with the Jarl, to its chair in
		/// the Jarl's house (see EnvoySeating), sitting there a while
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunSpot(float dt)
		{
			if (until < 0f)
			{
				Chair seat = HostSeat();
				if (seat != null)
				{
					if (!Seated() && !SitDown(dt, seat))
					{
						return;
					}
				}
				else if (!Walk(dt, Spot(), SpotReach))
				{
					return;
				}
				until = Time.time + ((spotFor >= 0f) ? spotFor : Random.Range(SpotTimeMin, SpotTimeMax));
				spotFor = -1f;
			}
			ai.StopMoving();
			if (Time.time >= until)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Strolls to a spot in the village
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunStroll(float dt)
		{
			if (!hasStroll || Walk(dt, strollTo, 1f))
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Walks up to the animal and pets it, reaching out the way a player does, with the hearts the game shows, then
		/// stands a moment
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunPet(float dt)
		{
			if (pet == null || pet.IsDead())
			{
				SetDoing(Doing.Choose);
				return;
			}
			if (pettedAt >= 0f)
			{
				Face(pet.transform.position);
				if (Time.time - pettedAt >= 2.5f)
				{
					SetDoing(Doing.Choose);
				}
				return;
			}
			if (!Walk(dt, pet.transform.position, 1.6f, true))
			{
				return;
			}
			if (walkFailed)
			{
				SetDoing(Doing.Choose);
				return;
			}
			Face(pet.transform.position);
			VikingPoses.Interact(character);
			VillageSignals.SendEffect(VillageSignals.PetEffect, pet.GetZDOID());
			pettedAt = Time.time;
		}

		/// <summary>
		/// Talks with one of the village's vikings (see EnvoyTalk) - walking up to it when it started the talk, or
		/// standing and facing it as it comes up, then taking turns to speak. The giver, with no talk yet, looks for one
		/// of the village's vikings to hand the gift to, handing it over once their talk ends - and to the nearest of
		/// them where it stands when it finds none to come up to, or none comes, for GiftLookTime, or taking it to a chest
		/// when none is free (see GiveOrStore)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunTalk(float dt)
		{
			if (talk == null)
			{
				if (doing == Doing.Gift)
				{
					LookToGive();
					return;
				}
				SetDoing(Doing.Choose);
				return;
			}
			if (talk.Over || talk.Broken() || Time.time > talk.Until)
			{
				bool gift = (doing == Doing.Gift);
				EndTalk();
				if (gift && !nview.GetZDO().GetBool(GiftDoneKey))
				{
					GiveOrStore();
					return;
				}
				SetDoing(Doing.Choose);
				return;
			}
			Character other = talk.Villager;
			if (!talk.Met)
			{
				if (talk.Leader() == character)
				{
					// Seated with the Jarl, it talks from its chair
					if (Seated() || Walk(dt, other.transform.position, EnvoyTalk.TalkDistance, true))
					{
						if (walkFailed)
						{
							talk.End();
							return;
						}
						talk.Meet();
					}
				}
				else if (Utils.DistanceXZ(other.transform.position, transform.position) < TalkSearch)
				{
					Face(other.transform.position);
				}
				return;
			}
			Face(talk.LookAt(character).transform.position);
			SetTalkMode((talk.Speaker() == character) ? VikingPoses.TalkMode.Speaking : VikingPoses.TalkMode.Listening);
			talk.Tick();
		}

		/// <summary>
		/// Looks for one of the village's vikings to hand the gift to, starting a talk with it - or hands it to the nearest
		/// where it stands once it has looked for GiftLookTime, or takes it to a chest when none is free (see GiveOrStore)
		/// </summary>
		private void LookToGive()
		{
			ai.StopMoving();
			VillageLife partner = FindVillager(false, true) ?? FindVillager(true, true);
			if (partner == null)
			{
				if (Time.time - doingSince > GiftLookTime)
				{
					GiveOrStore();
				}
				return;
			}
			Dictionary<string, string> values = EnvoySpeech.Values("", VillageNames.Get(village), "", "", FromAshlands());
			string[] lines = EnvoySpeech.PickTalk(Own((Role() == Envoy.VikingRole) ? EnvoySpeech.VikingGiftTalks : EnvoySpeech.DvergrGiftTalks), values);
			VillageLife receiver = partner;
			EnvoyTalk session = new EnvoyTalk(character, partner.Body(), true, lines, () => Give(receiver));
			partner.JoinEnvoyTalk(session);
			talk = session;
		}

		/// <summary>
		/// Hands the gift to the nearest of the village's vikings this client runs that's up and about, wherever it is
		/// </summary>
		/// <returns>False when there's none to hand it to</returns>
		private bool GiveNearest()
		{
			VillageLife nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (VillageLife life in VillageLife.All)
			{
				if (life == null || !life.FreeForEnvoy(village, true, false))
				{
					continue;
				}
				float distance = Vector3.Distance(life.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = life;
					nearestDistance = distance;
				}
			}
			Give(nearest);
			return(nearest != null);
		}

		/// <summary>
		/// Hands the gift (see PickGift) to one of the village's vikings, who carries it for the village's chests, and
		/// notes that the gift is given
		/// </summary>
		/// <param name="receiver">The viking</param>
		private void Give(VillageLife receiver)
		{
			ZDO zdo = Zdo();
			if (zdo == null || receiver == null || zdo.GetBool(GiftDoneKey))
			{
				return;
			}
			zdo.Set(GiftDoneKey, true);
			ItemDrop.ItemData item = PickGift();
			if (item == null)
			{
				return;
			}
			int amount = item.m_stack;
			int carried = receiver.TakeGift(item, amount);
			if (carried > 0)
			{
				Envoy.NoteGift(village, VisitId());
			}
			Plugin.Log.LogInfo(LogName() + " handed " + carried + " " + item.m_dropPrefab.name + " to " + VikingNames.Get(receiver.Body()) + " as the envoy's gift to " + VillageNames.Get(village) + ((carried < amount) ? " - they had room for only " + carried + " of " + amount : ""));
		}

		/// <summary>
		/// Leaves - saying goodbye, or for a Dvergr viking when another of the envoy died, why it leaves at once - walking
		/// out past the village's edge on the side the envoy came in from, then heading off out of every player's sight,
		/// the way the game's night monsters leave at dawn, until no player is near and it's gone. A mage keeping with a
		/// city's Jarl walks out to the gate with its escort first, the Jarl or the Jarl's spouse, saying goodbye as they
		/// part (see LeaveWithEscort)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunLeave(float dt)
		{
			if (LeaveWithEscort(dt))
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			if (!saidGoodbye)
			{
				saidGoodbye = true;
				SayGoodbye(zdo);
				Vector3 from = zdo.GetVec3(Envoy.FromKey, transform.position);
				away = Merchant.EdgeSpot(village.Middle, village.Radius + LeaveReach, from, 0f);
				hasAway = (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out away, away, 6f, Pathfinding.AgentType.Humanoid));
				if (!hasAway)
				{
					hasAway = village.ArrivalSpot(out away);
				}
				walk.Reset();
				Plugin.Log.LogInfo(LogName() + " is setting off from " + VillageNames.Get(village));
			}
			if (!outside && hasAway)
			{
				if (Walk(dt, away, 2f) || village.DistanceOutside(transform.position) > LeaveReach)
				{
					outside = true;
				}
				return;
			}
			ai.MoveAwayAndDespawn(dt, false);
		}

		/// <summary>
		/// Says goodbye as the envoy sets off - a Dvergr viking's farewell, or why it leaves at once when another of the
		/// envoy died, or one of the Dvergr's, the Ambassador's said formally
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void SayGoodbye(ZDO zdo)
		{
			bool lost = (zdo.GetVec3(Envoy.LostKey, Vector3.zero) != Vector3.zero);
			string[] dvergr = Own(IsAmbassador() ? EnvoySpeech.AmbassadorFarewells : EnvoySpeech.DvergrFarewells);
			string[] lines = ((Role() == Envoy.VikingRole) ? (lost ? EnvoySpeech.LostLines : EnvoySpeech.VikingFarewells) : (lost ? null : dvergr));
			string line = ((lines != null) ? EnvoySpeech.Pick(lines, WithJarl(EnvoySpeech.Values("", VillageNames.Get(village), "", "", FromAshlands()))) : null);
			if (!string.IsNullOrEmpty(line))
			{
				Say(line, VikingSpeech.TalkTime);
			}
		}

		/// <summary>
		/// Leaves at once, the envoy having gone while no player was near - its giver handing the gift to one of the
		/// village's vikings first, when it hasn't yet, or putting it in a chest when none is free (see StoreGiftAway)
		/// </summary>
		private void LeaveWhileAway()
		{
			Host();
			ZDO zdo = nview.GetZDO();
			if (village != null && zdo.GetVec3(Envoy.LostKey, Vector3.zero) == Vector3.zero && Giver() == this && !Envoy.GiftGiven(village, VisitId()) && !zdo.GetBool(GiftDoneKey) && !GiveNearest())
			{
				StoreGiftAway();
			}
			Plugin.Log.LogInfo(LogName() + " left while no player was near");
			nview.Destroy();
		}

		/// <summary>
		/// Leaves its talk - ending it for the village's viking too, or going on without it when it only joined in (see
		/// EnvoyTalk.Leave)
		/// </summary>
		private void EndTalk()
		{
			if (talk != null)
			{
				talk.Leave(character);
				talk = null;
			}
			SetTalkMode(VikingPoses.TalkMode.None);
		}

		/// <summary>
		/// Sets how its head moves as it talks, when it has changed
		/// </summary>
		/// <param name="next">Speaking, listening or neither</param>
		private void SetTalkMode(VikingPoses.TalkMode next)
		{
			if (next != talkMode)
			{
				talkMode = next;
				VikingPoses.SetTalk(character, talkMode);
			}
		}

		/// <summary>
		/// Names it for the log
		/// </summary>
		/// <returns>Its prefab and name, like "DvergrViking Ragna of the Dvergr envoy" or "PCDvergr Brokkr of the Dvergr
		/// envoy"</returns>
		public string LogName()
		{
			string name = ((character != null) ? VikingNames.Get(character) : "");
			return(((character != null) ? Utils.GetPrefabName(character.gameObject) : "?") + ((name.Length > 0) ? " " + name : "") + " of the Dvergr envoy");
		}

		/// <summary>
		/// Describes what it's doing, for the debug text
		/// </summary>
		/// <returns>What it's doing</returns>
		public string Describe()
		{
			return(doing.ToString() + ((talk != null) ? ", talking with " + VikingNames.Get(talk.Villager) : ""));
		}
	}
}
