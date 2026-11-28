using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The talk around a village's fire as its vikings gather at dusk and into the night - one viking at a time saying
	/// something to the ring, now and then answered by one beside it, under their health bars like their other talk.
	/// Run by whoever runs the village, so the vikings on every client take turns. The lines are in DIALOG.md too
	/// </summary>
	internal static class FiresideSpeech
	{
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
				if (!evening || VillageRaids.On(village))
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
		/// nearest it - never the one who spoke last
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
			if (partner != null && Random.value < TalkChance)
			{
				string[] talk = Talks[Random.Range(0, Talks.Length)];
				Queue<Turn> queue = new Queue<Turn>();
				for (int i = 0; i < talk.Length; i++)
				{
					Character says = (((i % 2) == 0) ? speaker : partner);
					Character to = (((i % 2) == 0) ? partner : speaker);
					queue.Enqueue(new Turn { Speaker = says, Line = VikingSpeech.Address(talk[i], VikingNames.CallName(to), "", "", "", villageName), At = Time.time + i * TurnGap });
				}
				turns[id] = queue;
				SayNextTurn(id, gathered);
				return;
			}
			List<string> lines = new List<string>(RingLines);
			if (villageName.Length == 0)
			{
				lines.RemoveAll((string line) => line.Contains(VikingSpeech.VillageToken));
			}
			VikingSpeech.Chatter(speaker, VikingSpeech.Address(lines[Random.Range(0, lines.Count)], "", "", "", "", villageName), VikingSpeech.TalkTime);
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
