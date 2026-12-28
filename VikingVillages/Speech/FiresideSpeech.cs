using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The talk around a village's fire as its vikings gather at dusk and into the night, or by day while a player rests
	/// there (see SendRest) - one viking at a time saying something to the ring, now and then answered by one beside it,
	/// telling one beside it about a player who praised its work that day, or telling a story to those at its fire, which
	/// they hush for (see Hushed) and say what they made of once it's over (see FiresideStories) - under their health
	/// bars like their other talk - with one yawning or stretching now and then while it's quiet or a story goes on
	/// (see QuietMoment). While a city gathers in its taverns, its evening's story is told in one of them instead (see
	/// InTaverns). Run by whoever runs the village, so the vikings on every client take turns. The lines are in DIALOG.md
	/// too
	/// </summary>
	internal static class FiresideSpeech
	{
		/// <summary>
		/// On a village's generator, until when a story is told at one of its fires, in network ticks (see NetTime), the
		/// position of the fire, or of the middle of the tavern it's told in, and the viking telling it, so the vikings of
		/// every client keep quiet there meanwhile
		/// </summary>
		private static readonly int StoryUntilKey = "kriona.VikingVillages.storyUntil".GetStableHashCode();
		private static readonly int StoryFireKey = "kriona.VikingVillages.storyFire".GetStableHashCode();
		private static readonly KeyValuePair<int, int> StoryTellerKey = ZDO.GetHashZDOID("kriona.VikingVillages.storyTeller");

		/// <summary>
		/// The fewest others at the teller's fire to tell a story to
		/// </summary>
		private const int StoryListenersLeast = 2;

		/// <summary>
		/// How long each line of a story shows, in seconds, and how long after one the next is said
		/// </summary>
		private const float StoryLineTime = 7f;
		private const float StoryTurnGap = StoryLineTime + 0.5f;

		/// <summary>
		/// The fewest and most of those listening who say what they made of a story once it's over
		/// </summary>
		private const int CommentsLeast = 1;
		private const int CommentsMost = 3;

		/// <summary>
		/// How long past its last comment stops showing a story keeps the fire hushed, in seconds
		/// </summary>
		private const float HushSlack = 1f;

		/// <summary>
		/// For each village, by its generator's ZDO, the first lines of the stories told there lately, latest last, the
		/// villages that have had their story while they've been talking by the fire, which is one an evening and one
		/// each time a player rests there by day, and those with a story going on now
		/// </summary>
		private static readonly Dictionary<ZDOID, List<string>> toldLately = new Dictionary<ZDOID, List<string>>();
		private static readonly HashSet<ZDOID> storyHad = new HashSet<ZDOID>();
		private static readonly HashSet<ZDOID> telling = new HashSet<ZDOID>();

		/// <summary>
		/// True while a line of a story, its comments or a hush is being said, so it isn't hushed itself
		/// </summary>
		private static bool storySpeaking;

		/// <summary>
		/// The routed RPC a player resting at a village's fire sends every client, with the village's generator ZDO, so
		/// the village talks there by day for RestTalkTime
		/// </summary>
		private const string RestRpc = Plugin.PluginGuid + ".FiresideRest";

		/// <summary>
		/// How long a village talks by its fire by day once a player rests there, in seconds, and how long after the
		/// first talk starts, for those joining the player to sit down
		/// </summary>
		private const float RestTalkTime = 120f;
		private const float RestTalkDelay = 10f;

		/// <summary>
		/// How likely a viking praised that day talks about it when it's its turn at the fire
		/// </summary>
		private const float PraiseChance = 0.5f;

		/// <summary>
		/// Until when each village talks by its fire by day, by its generator's ZDO, in Time.time seconds, those that start
		/// with a talk rather than a line to the ring, and the praise each viking has already talked about, by when it
		/// was praised
		/// </summary>
		private static readonly Dictionary<ZDOID, float> restUntil = new Dictionary<ZDOID, float>();
		private static readonly HashSet<ZDOID> restTalk = new HashSet<ZDOID>();
		private static readonly HashSet<long> praiseTold = new HashSet<long>();

		/// <summary>
		/// The most vikings of a village saying goodnight as they leave the fire for bed at once (see Goodnight), and
		/// until when each of those showing now shows, by the village's generator ZDO, in Time.time seconds
		/// </summary>
		internal const int GoodnightMost = 2;
		private static readonly Dictionary<ZDOID, List<float>> goodnights = new Dictionary<ZDOID, List<float>>();

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID>(RestRpc, OnRest);
			restUntil.Clear();
			restTalk.Clear();
			goodnights.Clear();
			toldLately.Clear();
			storyHad.Clear();
			telling.Clear();
		}

		/// <summary>
		/// Tells every client a player is resting at a village's fire, so the village talks there though it's day
		/// </summary>
		/// <param name="village">The village</param>
		public static void SendRest(Village village)
		{
			if (ZRoutedRpc.instance != null && village != null && village.Zdo != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, RestRpc, village.Zdo.m_uid);
			}
		}

		/// <summary>
		/// Has a village talk by its fire for RestTalkTime, starting with a talk once those joining the player have sat
		/// down
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="id">The village's generator ZDO</param>
		private static void OnRest(long sender, ZDOID id)
		{
			bool talking = (restUntil.TryGetValue(id, out float until) && Time.time < until);
			restUntil[id] = Time.time + RestTalkTime;
			if (!talking)
			{
				restTalk.Add(id);
				nextLineAt[id] = Time.time + RestTalkDelay;
			}
		}
		/// <summary>
		/// How near one of the village's fires a viking has to be to be gathered at it, in meters, and the fewest gathered
		/// for any of them to speak
		/// </summary>
		private const float GatherReach = 10f;
		private const int GatheredLeast = 2;

		/// <summary>
		/// The least and most time between one line said at the fire and the next, in seconds, how often the villages are
		/// looked at, and how likely a line is a talk with the one beside the speaker rather than said to the ring
		/// </summary>
		private const float LineGapMin = 12f;
		private const float LineGapMax = 25f;
		private const float CheckInterval = 1f;
		private const float TalkChance = 0.35f;

		/// <summary>
		/// The least and most time between one viking at the fire yawning or stretching while no one there is speaking
		/// and the next, in seconds, the share of that time it is at night, when they're sleepier, and how likely one
		/// standing is to stretch rather than yawn
		/// </summary>
		private const float QuietGapMin = 15f;
		private const float QuietGapMax = 40f;
		private const float NightQuietShare = 0.6f;
		private const float QuietStretchChance = 0.3f;

		/// <summary>
		/// How long after one line of a talk the next is said, in seconds - just past the time a line shows
		/// </summary>
		private const float TurnGap = VikingSpeech.TalkTime + 0.5f;

		/// <summary>
		/// What a viking says to the ring around the fire
		/// </summary>
		internal static readonly string[] RingLines =
		{
			"Another day done. The gods were kind to {village}.",
			"Pass the mead this way, would you?",
			"My grandmother used to say the fire remembers every story told beside it.",
			"Listen to that wood crackle. Best sound there is.",
			"I could sit here until the stars go out.",
			"Who's telling a story tonight? Not the one about the boar again.",
			"The fire's warm and my belly's full. What more is there?",
			"Oden's ravens are up there somewhere, watching us eat.",
			"Somebody sing something. Anything but a dirge.",
			"Tomorrow's work can wait until tomorrow.",
			"Did anyone else see that falling star? That's luck, that is.",
			"Look at the smoke go up. Straight to the gods.",
			"I'm too tired to tell a story and too awake to sleep.",
			"A toast - to {village}, and everyone around this fire.",
			"The nights are getting longer. Or I'm getting older.",
			"I swear this fire burns brighter than any other village's."
		};

		/// <summary>
		/// What a viking says to those still at the fire as it leaves for bed
		/// </summary>
		internal static readonly string[] GoodnightLines =
		{
			"I'm off to bed. Don't stay up too late.",
			"That's me done for the night. Sleep well, all.",
			"My bed's calling. Goodnight.",
			"Bed for me. Keep the fire going without me.",
			"I can barely keep my eyes open. Goodnight, everyone.",
			"Goodnight. Save me some mead for tomorrow.",
			"Time for bed. Oden keep you all tonight.",
			"Early start tomorrow. Goodnight, {village}."
		};

		/// <summary>
		/// The talks a viking has with the one beside it at the fire, a line each in turn, "{name}" being the one spoken to
		/// </summary>
		internal static readonly string[][] Talks =
		{
			new[] { "Tell me a story, {name}.", "Once there was a Viking who asked too many questions...", "Fine, fine. I'll be quiet." },
			new[] { "Do you think the gods sit around a fire like this, {name}?", "A bigger one. With better mead." },
			new[] { "Move over, {name}. You're hogging the warm side.", "There's no warm side. It's a fire." },
			new[] { "Smell that, {name}? Someone's cooking.", "That's just the smoke.", "Then the smoke smells delicious." },
			new[] { "Are you asleep already, {name}?", "Not with you talking." },
			new[] { "If you could go anywhere, {name}, where would you go?", "Right here. By this fire.", "Fair answer." },
			new[] { "If you could go anywhere, {name}, where would you go?", "Valhalla. But not for a long while yet.", "I'll drink to that." },
			new[] { "If you could go anywhere, {name}, where would you go?", "Across the sea, to see where the world ends.", "Bring me back something shiny." },
			new[] { "If you could go anywhere, {name}, where would you go?", "Back home, to see my mother's face.", "I hope you get there someday." },
			new[] { "If you could go anywhere, {name}, where would you go?", "Somewhere with no trolls. Is there such a place?", "If you find it, tell me." },
			new[] { "If you could go anywhere, {name}, where would you go?", "To bed. It's been a long day.", "Ha! Mine too." },
			new[] { "If you could go anywhere, {name}, where would you go?", "Up the mountains, to see the whole world below.", "Take a warm cloak." }
		};

		/// <summary>
		/// A line waiting to be said at the fire - who says it, what, and when, in Time.time seconds, how long it shows,
		/// whether it's a line of a story or a comment on one, and the emote that goes with it, or ""
		/// </summary>
		private class Turn
		{
			public Character Speaker;
			public string Line;
			public float At;
			public float ShowTime = VikingSpeech.TalkTime;
			public bool StoryLine;
			public bool Comment;
			public string Emote = "";
		}

		/// <summary>
		/// For each village, by its generator's ZDO, when its next line is said at the fire, the lines of a talk still to
		/// be said, and who said the last line, so the same viking doesn't speak twice in a row
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextLineAt = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, Queue<Turn>> turns = new Dictionary<ZDOID, Queue<Turn>>();
		private static readonly Dictionary<ZDOID, Character> lastSpeaker = new Dictionary<ZDOID, Character>();

		/// <summary>
		/// For each village, by its generator's ZDO, when one of those at its fire next yawns or stretches while it's
		/// quiet there, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextQuietAt = new Dictionary<ZDOID, float>();

		/// <summary>
		/// When the villages are next looked at, in Time.time seconds
		/// </summary>
		private static float nextCheck;

		/// <summary>
		/// Has one viking at a time speak at each village's fire this client runs, while its vikings gather there - call
		/// it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck || EnvMan.instance == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			bool evening = (VillageLife.IsDusk() || EnvMan.IsNight());
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || !village.Zdo.IsOwner())
				{
					continue;
				}
				ZDOID id = village.Zdo.m_uid;
				// While a city gathers in its taverns, a player resting at its fire has no one talk there
				bool inTaverns = InTaverns(village);
				bool resting = (!inTaverns && restUntil.TryGetValue(id, out float until) && Time.time < until);
				if (!evening && !resting)
				{
					storyHad.Remove(id);
					nextQuietAt.Remove(id);
				}
				if ((!evening && !resting) || VillageRaids.On(village))
				{
					EndTurns(village, true);
					continue;
				}
				List<VillagePaths.House> taverns = (inTaverns ? Taverns(village) : null);
				List<Character> gathered = ((taverns != null) ? GatheredIn(village, taverns) : Gathered(village));
				// Danger at the fire ends a story, so those there can call it out
				if (telling.Contains(id) && gathered.Exists(Alerted))
				{
					EndTurns(village, true);
				}
				bool turnGoing = SayNextTurn(village, gathered);
				if (telling.Contains(id))
				{
					QuietMoment(village, gathered);
					continue;
				}
				// In a tavern only the story is told here, over the talks those at its tables have (see
				// VillageLife.GatherJob), which stop for it
				if (taverns != null)
				{
					// A rest at the fire that's over may not have had its talk, which a story there waits for
					restTalk.Remove(id);
					if (!turnGoing)
					{
						TryStory(village, gathered, taverns.ConvertAll((VillagePaths.House tavern) => tavern.Center));
					}
					continue;
				}
				if (turnGoing || gathered.Exists((Character viking) => VikingSpeech.Chattering(viking, out string _)))
				{
					continue;
				}
				// Out of a story, a quiet moment comes only once nothing is started instead, so a teller isn't picked to yawn
				// as their story starts
				if (gathered.Count < GatheredLeast)
				{
					QuietMoment(village, gathered);
					continue;
				}
				if (TryStory(village, gathered, village.GatherFires().FindAll((Fireplace fire) => fire != null).ConvertAll((Fireplace fire) => fire.transform.position)))
				{
					continue;
				}
				if (!nextLineAt.TryGetValue(id, out float at))
				{
					nextLineAt[id] = Time.time + Random.Range(LineGapMin, LineGapMax) / 2f;
					QuietMoment(village, gathered);
					continue;
				}
				if (Time.time < at)
				{
					QuietMoment(village, gathered);
					continue;
				}
				nextLineAt[id] = Time.time + Random.Range(LineGapMin, LineGapMax);
				Speak(village, id, gathered);
			}
		}

		/// <summary>
		/// Says the next line of a talk or story at a village's fire once its time comes, with the emote that goes with
		/// it - dropping the rest of a talk when either of the two has left the fire, and of a story when its teller has,
		/// who says they'll finish it another time, while one of those listening who has left just doesn't comment
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="gathered">The vikings gathered at its fire</param>
		/// <returns>True while a talk or story is still going on, so no one else starts</returns>
		private static bool SayNextTurn(Village village, List<Character> gathered)
		{
			ZDOID id = village.Zdo.m_uid;
			if (!turns.TryGetValue(id, out Queue<Turn> queue) || queue.Count == 0)
			{
				// A story told to its end keeps the fire hushed until its last comment stops showing
				EndTurns(village, false);
				return(false);
			}
			Turn turn = queue.Peek();
			if (turn.Speaker == null || !gathered.Contains(turn.Speaker))
			{
				if (turn.Comment)
				{
					queue.Dequeue();
					return(true);
				}
				if (turn.StoryLine && turn.Speaker != null && !turn.Speaker.IsDead())
				{
					Say(turn.Speaker, LineMemory.ChooseFor(turn.Speaker, FiresideStories.PartingLines), VikingSpeech.TalkTime);
				}
				EndTurns(village, true);
				return(false);
			}
			if (Time.time >= turn.At)
			{
				queue.Dequeue();
				Say(turn.Speaker, turn.Line, turn.ShowTime);
				if (turn.Emote.Length > 0)
				{
					VikingPoses.Emote(turn.Speaker, turn.Emote);
				}
			}
			return(true);
		}

		/// <summary>
		/// Has one of the vikings at a village's fire yawn or stretch now and then - more often at night - while no one
		/// there is speaking, or through a story, by those listening to it. Never the story's teller, one saying
		/// something or one that has noticed danger. One sitting down always yawns, since a stretch needs it standing
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="gathered">The vikings gathered at its fire</param>
		private static void QuietMoment(Village village, List<Character> gathered)
		{
			if (gathered.Count == 0)
			{
				return;
			}
			ZDOID id = village.Zdo.m_uid;
			float gap = Random.Range(QuietGapMin, QuietGapMax) * (EnvMan.IsNight() ? NightQuietShare : 1f);
			if (!nextQuietAt.TryGetValue(id, out float at))
			{
				nextQuietAt[id] = Time.time + gap;
				return;
			}
			if (Time.time < at)
			{
				return;
			}
			nextQuietAt[id] = Time.time + gap;
			ZDOID teller = (telling.Contains(id) ? village.Zdo.GetZDOID(StoryTellerKey) : ZDOID.None);
			List<Character> quiet = gathered.FindAll((Character viking) => viking.GetZDOID() != teller && !VikingSpeech.Chattering(viking, out string _) && !Alerted(viking));
			if (quiet.Count == 0)
			{
				return;
			}
			Character chosen = quiet[Random.Range(0, quiet.Count)];
			if (Random.value < QuietStretchChance && !VikingPoses.SettledDown(chosen, out bool _))
			{
				VikingPoses.Stretch(chosen);
				return;
			}
			VikingPoses.Yawn(chosen);
		}

		/// <summary>
		/// Has a viking say a line at the fire, under its health bar, past the hush a story keeps (see Hushed)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="line">The line</param>
		/// <param name="time">How long it shows, in seconds</param>
		private static void Say(Character viking, string line, float time)
		{
			storySpeaking = true;
			try
			{
				VikingSpeech.Chatter(viking, line, time);
			}
			finally
			{
				storySpeaking = false;
			}
		}

		/// <summary>
		/// Drops the rest of the talk or story going on at a village's fire, lifting the hush of a story at once when
		/// asked to - the client running the village being the one to write it - or leaving it to run out otherwise
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="lift">Whether to lift a story's hush now</param>
		private static void EndTurns(Village village, bool lift)
		{
			ZDOID id = village.Zdo.m_uid;
			turns.Remove(id);
			if (telling.Remove(id) && lift && village.Zdo.IsOwner())
			{
				village.Zdo.Set(StoryUntilKey, 0L);
			}
		}

		/// <summary>
		/// Checks whether a viking has noticed danger, so a story at its fire stops for it
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when its AI is alerted</returns>
		private static bool Alerted(Character viking)
		{
			BaseAI ai = ((viking != null) ? viking.GetBaseAI() : null);
			return(ai != null && ai.IsAlerted());
		}

		/// <summary>
		/// Has one of the vikings gathered at a village's fire say something to the ring, or start a talk with the one
		/// nearest it - now and then about a player who praised its work that day (see VillageLife.Praised), once for
		/// each time it was praised, and always a talk first when a player has come to rest at the fire by day - never the
		/// one who spoke last, nor a PC or NPC Dvergr, who only listens
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="id">Its generator's ZDO</param>
		/// <param name="gathered">The vikings gathered at its fire</param>
		private static void Speak(Village village, ZDOID id, List<Character> gathered)
		{
			lastSpeaker.TryGetValue(id, out Character last);
			List<Character> vikings = gathered.FindAll((Character viking) => !VillageDvergrSpeech.Is(viking));
			List<Character> speakers = vikings.FindAll((Character viking) => viking != last);
			if (speakers.Count == 0)
			{
				return;
			}
			Character speaker = speakers[Random.Range(0, speakers.Count)];
			lastSpeaker[id] = speaker;
			string villageName = VillageNames.Get(village);
			Character partner = Nearest(speaker, vikings);
			// A rest a player starts at the fire by day opens with a talk
			bool opening = restTalk.Remove(id);
			if (partner != null && VillageLife.Praised(speaker, out string player, out string work, out long praisedAt) && !praiseTold.Contains(praisedAt) && Random.value < PraiseChance)
			{
				praiseTold.Add(praisedAt);
				QueueTalk(village, speaker, partner, EmoteSpeech.PraiseTalk(player, work, Random.value), villageName, gathered);
				return;
			}
			if (partner != null && (opening || Random.value < TalkChance))
			{
				QueueTalk(village, speaker, partner, LineMemory.ChooseFor(speaker, Talks, VikingSpeech.FirstLine), villageName, gathered);
				return;
			}
			List<string> lines = new List<string>(RingLines);
			if (villageName.Length == 0)
			{
				lines.RemoveAll((string line) => line.Contains(VikingSpeech.VillageToken));
			}
			VikingSpeech.Chatter(speaker, VikingSpeech.Address(LineMemory.ChooseFor(speaker, lines), "", "", "", "", villageName), VikingSpeech.TalkTime);
		}

		/// <summary>
		/// Starts a talk at a village's fire between the viking speaking and the one nearest it, a line a turn
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="speaker">The viking speaking first</param>
		/// <param name="partner">The one it talks to</param>
		/// <param name="talk">The talk's lines, with "{name}" for the one spoken to, or null for none</param>
		/// <param name="villageName">The village's name, or ""</param>
		/// <param name="gathered">The vikings gathered at its fire</param>
		private static void QueueTalk(Village village, Character speaker, Character partner, string[] talk, string villageName, List<Character> gathered)
		{
			if (talk == null)
			{
				return;
			}
			ZDOID id = village.Zdo.m_uid;
			Queue<Turn> queue = new Queue<Turn>();
			for (int i = 0; i < talk.Length; i++)
			{
				Character says = (((i % 2) == 0) ? speaker : partner);
				Character to = (((i % 2) == 0) ? partner : speaker);
				queue.Enqueue(new Turn { Speaker = says, Line = VikingSpeech.Address(talk[i], VikingNames.CallName(to), "", "", "", villageName), At = Time.time + i * TurnGap });
			}
			turns[id] = queue;
			SayNextTurn(village, gathered);
		}

		/// <summary>
		/// Has one of the vikings at a village's fire, or in a city's tavern, tell a story to the others there as soon as
		/// StoryListenersLeast others are with it - once an evening, and once each time a player rests at the fire by day,
		/// after the talk that starts it - a story the village hasn't heard lately (see FiresideStories.Tellable), told by
		/// the one it's about in their own words when they're there (see FiresideStories.Tellers), a line at a time, then a
		/// comment each from one to three of those listening, and from every namesake who always comments on it, those
		/// there hushed from its first line until the last comment stops showing, with the next line at the fire said a
		/// while after that. A PC or NPC Dvergr only listens, and isn't counted
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="gathered">The vikings gathered at its fires or in its taverns</param>
		/// <param name="spots">Where its fires, or the middles of its taverns, are</param>
		/// <returns>True when one starts</returns>
		private static bool TryStory(Village village, List<Character> gathered, List<Vector3> spots)
		{
			ZDOID id = village.Zdo.m_uid;
			if (storyHad.Contains(id) || restTalk.Contains(id))
			{
				return(false);
			}
			List<Character> there = null;
			Vector3 at = Vector3.zero;
			foreach (Vector3 spot in spots)
			{
				List<Character> near = gathered.FindAll((Character viking) => Utils.DistanceXZ(spot, viking.transform.position) <= GatherReach && !VillageDvergrSpeech.Is(viking));
				if (near.Count > StoryListenersLeast)
				{
					there = near;
					at = spot;
					break;
				}
			}
			if (there == null)
			{
				return(false);
			}
			List<string> names = there.ConvertAll((Character viking) => VikingNames.CallName(VikingNames.Get(viking)));
			List<bool> npcs = there.ConvertAll((Character viking) => VikingCore.IsNPCViking(viking));
			string villageName = VillageNames.Get(village);
			if (!toldLately.TryGetValue(id, out List<string> lately))
			{
				lately = new List<string>();
				toldLately[id] = lately;
			}
			List<FiresideStories.Story> tellable = FiresideStories.Tellable(lately, villageName, names, npcs);
			if (tellable.Count == 0)
			{
				return(false);
			}
			FiresideStories.Story story = tellable[Random.Range(0, tellable.Count)];
			List<int> tellers = FiresideStories.Tellers(story, names, npcs);
			int tellerAt = tellers[Random.Range(0, tellers.Count)];
			Character teller = there[tellerAt];
			FiresideStories.Telling told = FiresideStories.TellingFor(story, names[tellerAt]);
			FiresideStories.Told(lately, story);
			storyHad.Add(id);
			lastSpeaker[id] = teller;
			bool swamp = (WorldGenerator.instance != null && WorldGenerator.instance.GetBiome(at) == Heightmap.Biome.Swamp);
			Queue<Turn> queue = new Queue<Turn>();
			float when = Time.time;
			float ends = when;
			foreach (string line in told.Lines)
			{
				queue.Enqueue(new Turn { Speaker = teller, Line = FiresideStories.Fill(line, villageName), At = when, ShowTime = StoryLineTime, StoryLine = true });
				ends = when + StoryLineTime;
				when += StoryTurnGap;
			}
			List<int> order = CommentOrder(story, names, tellerAt);
			int namesakes = order.FindAll((int i) => FiresideStories.Namesake(story, names[i]) != null).Count;
			int comments = Mathf.Max(namesakes, Mathf.Min(Random.Range(CommentsLeast, CommentsMost + 1), order.Count));
			HashSet<string> used = new HashSet<string>();
			foreach (int i in order)
			{
				if (used.Count >= comments)
				{
					break;
				}
				string comment = FiresideStories.CommentFor(story, told, names[i], npcs[i], swamp, used, Random.value, Random.value);
				if (comment == null)
				{
					continue;
				}
				used.Add(comment);
				queue.Enqueue(new Turn { Speaker = there[i], Line = comment, At = when, Comment = true, Emote = FiresideStories.EmoteFor(comment) });
				ends = when + VikingSpeech.TalkTime;
				when += TurnGap;
			}
			turns[id] = queue;
			telling.Add(id);
			nextLineAt[id] = ends + HushSlack + Random.Range(LineGapMin, LineGapMax) / 2f;
			village.Zdo.Set(StoryUntilKey, NetTime.Now() + NetTime.Ticks(ends + HushSlack - Time.time));
			village.Zdo.Set(StoryFireKey, at);
			village.Zdo.Set(StoryTellerKey, teller.GetZDOID());
			VikingPoses.EndYawnAndStretch(teller);
			SayNextTurn(village, gathered);
			return(true);
		}

		/// <summary>
		/// Puts those listening to a story in the order they comment on it - the namesakes who always comment first (see
		/// FiresideStories.Namesake), then the rest at random
		/// </summary>
		/// <param name="story">The story</param>
		/// <param name="names">The first names of the vikings at the fire</param>
		/// <param name="tellerAt">The teller's place in the list, left out</param>
		/// <returns>The listeners' places in the list</returns>
		private static List<int> CommentOrder(FiresideStories.Story story, List<string> names, int tellerAt)
		{
			List<int> first = new List<int>();
			List<int> rest = new List<int>();
			for (int i = 0; i < names.Count; i++)
			{
				if (i == tellerAt)
				{
					continue;
				}
				if (FiresideStories.Namesake(story, names[i]) != null)
				{
					first.Add(i);
				}
				else
				{
					rest.Add(i);
				}
			}
			for (int i = 0; i < rest.Count; i++)
			{
				int pick = Random.Range(i, rest.Count);
				int swap = rest[pick];
				rest[pick] = rest[i];
				rest[i] = swap;
			}
			first.AddRange(rest);
			return(first);
		}

		/// <summary>
		/// Checks whether a viking keeps quiet for a story told at its village's fire - one of the village's within
		/// GatherReach of the fire while the story goes on, on whichever client runs it, unless it has noticed danger - so
		/// it says nothing but the story and the comments on it (see VikingSpeech.Say and Chatter)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it keeps quiet</returns>
		public static bool Hushed(Character viking)
		{
			if (storySpeaking)
			{
				return(false);
			}
			return(HushedAt(viking, out Village _) && !Alerted(viking));
		}

		/// <summary>
		/// Checks whether a story is going on at the fire of a viking's village that the viking is within GatherReach of
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="village">Set to its village, or null</param>
		/// <returns>True when there is one</returns>
		private static bool HushedAt(Character viking, out Village village)
		{
			village = null;
			if (viking == null || viking.m_nview == null || !viking.m_nview.IsValid())
			{
				return(false);
			}
			village = Village.Of(viking.m_nview.GetZDO());
			if (village == null || village.Zdo == null || village.Zdo.GetLong(StoryUntilKey, 0L) <= NetTime.Now())
			{
				return(false);
			}
			Vector3 fire = village.Zdo.GetVec3(StoryFireKey, Vector3.zero);
			return(Utils.DistanceXZ(fire, viking.transform.position) <= GatherReach);
		}

		/// <summary>
		/// Has a viking keeping quiet for a story answer a player talking to it with a hush of its own over its head - the
		/// teller asking them to sit and listen, and one listening asking them to keep quiet
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it's keeping quiet, and has answered</returns>
		public static bool Shush(Character viking)
		{
			if (!Hushed(viking) || !HushedAt(viking, out Village village))
			{
				return(false);
			}
			bool teller = (village.Zdo.GetZDOID(StoryTellerKey) == viking.GetZDOID());
			storySpeaking = true;
			try
			{
				if (!VillageDvergrSpeech.Say(viking, DvergrMoment.Hush, VikingSpeech.QuickTime, VikingSpeech.TalkCull, false))
				{
					VikingSpeech.Say(viking, LineMemory.ChooseFor(viking, (teller ? FiresideStories.TellerShushes : FiresideStories.ListenerShushes)), VikingSpeech.QuickTime, VikingSpeech.TalkCull);
				}
			}
			finally
			{
				storySpeaking = false;
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a viking is at a story told at its village's fire - within GatherReach of the fire while it goes
		/// on, on whichever client runs it - so it puts off going to bed until the story's over
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it is</returns>
		public static bool AtStory(Character viking)
		{
			return(HushedAt(viking, out Village _));
		}

		/// <summary>
		/// Has a viking leaving the fire for bed say goodnight to those still gathered there, under its health bar - only
		/// when another viking is still gathered, no story is being told there (see Hushed), and no more than
		/// GoodnightMost of the village at once, so the vikings heading to bed together don't all speak over each other
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="village">Its village</param>
		public static void Goodnight(Character viking, Village village)
		{
			if (viking == null || village == null || village.Zdo == null || VillageRaids.On(village) || Hushed(viking))
			{
				return;
			}
			if (!Gathered(village).Exists((Character other) => other != viking))
			{
				return;
			}
			ZDOID id = village.Zdo.m_uid;
			if (!goodnights.TryGetValue(id, out List<float> showing))
			{
				showing = new List<float>();
				goodnights[id] = showing;
			}
			if (!HasGoodnightRoom(showing, Time.time))
			{
				return;
			}
			if (VillageDvergrSpeech.Goodnight(viking))
			{
				showing.Add(Time.time + VikingSpeech.TalkTime);
				return;
			}
			string villageName = VillageNames.Get(village);
			List<string> lines = new List<string>(AddedLines.All.With(VikingMoment.Goodnight, GoodnightLines, AddedLines.KindOf(viking)));
			if (villageName.Length == 0)
			{
				lines.RemoveAll((string line) => line.Contains(VikingSpeech.VillageToken));
			}
			showing.Add(Time.time + VikingSpeech.TalkTime);
			VikingSpeech.Chatter(viking, VikingSpeech.Address(LineMemory.ChooseFor(viking, lines), "", "", "", "", villageName), VikingSpeech.TalkTime);
		}

		/// <summary>
		/// Checks whether another viking of a village can say goodnight now, forgetting the goodnights that have stopped
		/// showing
		/// </summary>
		/// <param name="showing">Until when each of the village's goodnights shows, in seconds, which those done showing
		/// are taken out of</param>
		/// <param name="now">The time now, in the same seconds</param>
		/// <returns>True when fewer than GoodnightMost still show</returns>
		internal static bool HasGoodnightRoom(List<float> showing, float now)
		{
			showing.RemoveAll((float until) => now >= until);
			return(showing.Count < GoodnightMost);
		}

		/// <summary>
		/// Checks whether a village is a city gathering in its taverns now (see CitySchedule.GathersInTaverns)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it is</returns>
		internal static bool InTaverns(Village village)
		{
			return(village.IsCity() && CitySchedule.GathersInTaverns(CityCelebration.Of(village), EnvMan.instance.GetDayFraction() * 24f));
		}

		/// <summary>
		/// Lists a city's taverns
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The taverns</returns>
		private static List<VillagePaths.House> Taverns(Village village)
		{
			return(CityHomes.Places(village).FindAll((CityHomes.Place place) => CityDesigns.Is(place.Design, CityDesigns.TavernName)).ConvertAll((CityHomes.Place place) => place.House));
		}

		/// <summary>
		/// Lists a city's vikings in its taverns - awake, alive and on the ground floor of one of them
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="taverns">Its taverns</param>
		/// <returns>The vikings</returns>
		private static List<Character> GatheredIn(Village village, List<VillagePaths.House> taverns)
		{
			List<Character> gathered = new List<Character>();
			foreach (Character viking in village.Vikings())
			{
				if (viking != null && !viking.IsDead() && !VikingSpeech.Asleep(viking) && taverns.Exists((VillagePaths.House tavern) => CityMusicCrowd.OnFirstFloor(tavern, viking.transform.position)))
				{
					gathered.Add(viking);
				}
			}
			return(gathered);
		}

		/// <summary>
		/// Lists the village's vikings gathered at one of its fires - awake, alive and within GatherReach of it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The vikings</returns>
		private static List<Character> Gathered(Village village)
		{
			List<Character> gathered = new List<Character>();
			List<Fireplace> fires = village.GatherFires();
			if (fires.Count == 0)
			{
				return(gathered);
			}
			foreach (Character viking in village.Vikings())
			{
				if (viking == null || viking.IsDead() || VikingSpeech.Asleep(viking))
				{
					continue;
				}
				if (fires.Exists((Fireplace fire) => fire != null && Utils.DistanceXZ(fire.transform.position, viking.transform.position) <= GatherReach))
				{
					gathered.Add(viking);
				}
			}
			return(gathered);
		}

		/// <summary>
		/// Finds the viking gathered at the fire nearest another
		/// </summary>
		/// <param name="viking">The other</param>
		/// <param name="gathered">The vikings gathered at the fire</param>
		/// <returns>The nearest, or null when there's none</returns>
		private static Character Nearest(Character viking, List<Character> gathered)
		{
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character other in gathered)
			{
				float distance = Utils.DistanceXZ(other.transform.position, viking.transform.position);
				if (other != viking && distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}
	}
}
