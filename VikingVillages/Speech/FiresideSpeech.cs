using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The talk around a village's fire as its vikings gather at dusk and into the night, or by day while a player rests
	/// there (see SendRest) - one viking at a time saying something to the ring, now and then answered by one beside it,
	/// or telling one beside it about a player who praised its work that day, under their health bars like their other
	/// talk. Run by whoever runs the village, so the vikings on every client take turns. The lines are in DIALOG.md too
	/// </summary>
	internal static class FiresideSpeech
	{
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
			"Odin's ravens are up there somewhere, watching us eat.",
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
			"Time for bed. Odin keep you all tonight.",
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
		/// A line waiting to be said at the fire - who says it, what, and when, in Time.time seconds
		/// </summary>
		private class Turn
		{
			public Character Speaker;
			public string Line;
			public float At;
		}

		/// <summary>
		/// For each village, by its generator's ZDO, when its next line is said at the fire, the lines of a talk still to
		/// be said, and who said the last line, so the same viking doesn't speak twice in a row
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextLineAt = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, Queue<Turn>> turns = new Dictionary<ZDOID, Queue<Turn>>();
		private static readonly Dictionary<ZDOID, Character> lastSpeaker = new Dictionary<ZDOID, Character>();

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
				bool resting = (restUntil.TryGetValue(id, out float until) && Time.time < until);
				if ((!evening && !resting) || VillageRaids.On(village))
				{
					turns.Remove(id);
					continue;
				}
				List<Character> gathered = Gathered(village);
				if (SayNextTurn(id, gathered) || gathered.Count < GatheredLeast || gathered.Exists((Character viking) => VikingSpeech.Chattering(viking, out string _)))
				{
					continue;
				}
				if (!nextLineAt.TryGetValue(id, out float at))
				{
					nextLineAt[id] = Time.time + Random.Range(LineGapMin, LineGapMax) / 2f;
					continue;
				}
				if (Time.time < at)
				{
					continue;
				}
				nextLineAt[id] = Time.time + Random.Range(LineGapMin, LineGapMax);
				Speak(village, id, gathered);
			}
		}

		/// <summary>
		/// Says the next line of a talk at a village's fire once its time comes - dropping the rest when either of the two
		/// has left the fire
		/// </summary>
		/// <param name="id">The village's generator's ZDO</param>
		/// <param name="gathered">The vikings gathered at its fire</param>
		/// <returns>True while a talk is still going on, so no one else starts</returns>
		private static bool SayNextTurn(ZDOID id, List<Character> gathered)
		{
			if (!turns.TryGetValue(id, out Queue<Turn> queue) || queue.Count == 0)
			{
				return(false);
			}
			Turn turn = queue.Peek();
			if (turn.Speaker == null || !gathered.Contains(turn.Speaker))
			{
				turns.Remove(id);
				return(false);
			}
			if (Time.time >= turn.At)
			{
				queue.Dequeue();
				VikingSpeech.Chatter(turn.Speaker, turn.Line, VikingSpeech.TalkTime);
			}
			return(true);
		}

		/// <summary>
		/// Has one of the vikings gathered at a village's fire say something to the ring, or start a talk with the one
		/// nearest it - now and then about a player who praised its work that day (see VillageLife.Praised), once for
		/// each time it was praised, and always a talk first when a player has come to rest at the fire by day - never the
		/// one who spoke last
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="id">Its generator's ZDO</param>
		/// <param name="gathered">The vikings gathered at its fire</param>
		private static void Speak(Village village, ZDOID id, List<Character> gathered)
		{
			lastSpeaker.TryGetValue(id, out Character last);
			List<Character> speakers = gathered.FindAll((Character viking) => viking != last);
			if (speakers.Count == 0)
			{
				return;
			}
			Character speaker = speakers[Random.Range(0, speakers.Count)];
			lastSpeaker[id] = speaker;
			string villageName = VillageNames.Get(village);
			Character partner = Nearest(speaker, gathered);
			// A rest a player starts at the fire by day opens with a talk
			bool opening = restTalk.Remove(id);
			if (partner != null && VillageLife.Praised(speaker, out string player, out string work, out long praisedAt) && !praiseTold.Contains(praisedAt) && Random.value < PraiseChance)
			{
				praiseTold.Add(praisedAt);
				QueueTalk(id, speaker, partner, EmoteSpeech.PraiseTalk(player, work, Random.value), villageName, gathered);
				return;
			}
			if (partner != null && (opening || Random.value < TalkChance))
			{
				QueueTalk(id, speaker, partner, LineMemory.ChooseFor(speaker, Talks, VikingSpeech.FirstLine), villageName, gathered);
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
		/// <param name="id">The village's generator's ZDO</param>
		/// <param name="speaker">The viking speaking first</param>
		/// <param name="partner">The one it talks to</param>
		/// <param name="talk">The talk's lines, with "{name}" for the one spoken to</param>
		/// <param name="villageName">The village's name, or ""</param>
		/// <param name="gathered">The vikings gathered at its fire</param>
		private static void QueueTalk(ZDOID id, Character speaker, Character partner, string[] talk, string villageName, List<Character> gathered)
		{
			Queue<Turn> queue = new Queue<Turn>();
			for (int i = 0; i < talk.Length; i++)
			{
				Character says = (((i % 2) == 0) ? speaker : partner);
				Character to = (((i % 2) == 0) ? partner : speaker);
				queue.Enqueue(new Turn { Speaker = says, Line = VikingSpeech.Address(talk[i], VikingNames.CallName(to), "", "", "", villageName), At = Time.time + i * TurnGap });
			}
			turns[id] = queue;
			SayNextTurn(id, gathered);
		}

		/// <summary>
		/// Has a viking leaving the fire for bed say goodnight to those still gathered there, under its health bar - only
		/// when another viking is still gathered, and no more than GoodnightMost of the village at once, so the vikings
		/// heading to bed together don't all speak over each other
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="village">Its village</param>
		public static void Goodnight(Character viking, Village village)
		{
			if (viking == null || village == null || village.Zdo == null || VillageRaids.On(village))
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
			string villageName = VillageNames.Get(village);
			List<string> lines = new List<string>(GoodnightLines);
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
