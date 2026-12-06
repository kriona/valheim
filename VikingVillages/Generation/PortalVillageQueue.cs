using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sets up the villages portals lead to - an Ashlands or Deep North village's portal home (see VillagePortals) and
	/// each of a city's hub portals (see CityHub) - one at a time across the world, in the background, so a portal opens
	/// on a village that's ready. A client asks about a portal only while its game is quiet (see Quiet), and the server
	/// starts on it only then: it finds the village on the other side and makes its farm (see VillagePortalSites), then
	/// runs the area around it in that client's game, the way it runs the area around a ward (see WardSimulation), until
	/// the village's paths are laid, its pieces put right and its vikings come - and only then answers
	/// </summary>
	internal static class PortalVillageQueue
	{
		/// <summary>
		/// Seconds between a client's questions about the same portal, and between the server's and the client's looks
		/// </summary>
		internal const float AskInterval = 5f;
		private const float CheckInterval = 1f;

		/// <summary>
		/// How long the frame rate is measured over for this client's game to count as quiet, in seconds, the fewest
		/// frames a second it has to average over that time, and the longest any one of them can take, in seconds
		/// </summary>
		private const float QuietWindow = 10f;
		private const float QuietFps = 30f;
		private const float QuietFrameMax = 0.2f;

		/// <summary>
		/// How long after a client last asked about a portal the server still starts on it, since a client asks only while
		/// its game is quiet, and the most seconds the server runs a village's area waiting for it to be set up before it
		/// answers anyway, in seconds
		/// </summary>
		private const float QuietAskAge = AskInterval * 2f + CheckInterval;
		private const float ReadyMax = 600f;

		/// <summary>
		/// A question the server has about a portal - the question, how to answer it, when its client last asked it,
		/// whether the server has started on it, and whether the village on its other side has been found and its farm
		/// made, with the answer and when its area started running
		/// </summary>
		private class Job
		{
			public VillagePortals.Request Request;
			public System.Action<VillagePortals.Request, VillagePortals.Answer> Reply;
			public float AskedAt;
			public bool Started;
			public bool Found;
			public VillagePortals.Answer Answer;
			public float RunSince;
		}

		/// <summary>
		/// The questions the server has, by their key, in the order they were first asked, and the one it's working on,
		/// or null
		/// </summary>
		private static readonly Dictionary<string, Job> jobs = new Dictionary<string, Job>();
		private static readonly List<string> jobOrder = new List<string>();
		private static string current;
		private static float nextCheck;

		/// <summary>
		/// This client's frame rate - the frames and seconds of the time being measured and its longest frame, and the
		/// average frames a second and longest frame of the last QuietWindow measured, or 0 and -1 before one has been
		/// </summary>
		private static int windowFrames;
		private static float windowTime;
		private static float windowWorst;
		private static float lastFps;
		private static float lastWorst = -1f;

		/// <summary>
		/// Whether this client's game was quiet enough to ask about a portal when it last looked (see IsQuiet)
		/// </summary>
		public static bool Quiet { get; private set; }

		/// <summary>
		/// Forgets the server's questions when a world is joined or left
		/// </summary>
		public static void Forget()
		{
			jobs.Clear();
			jobOrder.Clear();
			current = null;
			Quiet = false;
		}

		/// <summary>
		/// Measures this client's frame rate, and every CheckInterval seconds looks at whether its game is quiet and, on
		/// the server, works on the questions - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			MeasureFrame(Time.unscaledDeltaTime);
			if (Time.time < nextCheck || ZNet.instance == null || ZNetScene.instance == null || ZDOMan.instance == null || ZRoutedRpc.instance == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			Quiet = IsQuiet();
			if (ZNet.instance.IsServer())
			{
				Work();
			}
		}

		/// <summary>
		/// Adds a frame to this client's measure of its frame rate, noting the average and longest frame of each
		/// QuietWindow as it ends
		/// </summary>
		/// <param name="seconds">How long the frame took</param>
		private static void MeasureFrame(float seconds)
		{
			windowFrames++;
			windowTime += seconds;
			windowWorst = Mathf.Max(windowWorst, seconds);
			if (windowTime < QuietWindow)
			{
				return;
			}
			lastFps = windowFrames / windowTime;
			lastWorst = windowWorst;
			windowFrames = 0;
			windowTime = 0f;
			windowWorst = 0f;
		}

		/// <summary>
		/// Checks whether this client's game is quiet enough to start on a portal's village - its player in the world and
		/// not teleporting, the ground around them loaded, no city it runs still being built, and its frame rate steady
		/// over the last QuietWindow (see QuietFrames), which a village laying its paths or anything else that holds up a
		/// frame breaks
		/// </summary>
		/// <returns>True when it is</returns>
		private static bool IsQuiet()
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.IsTeleporting() || ZoneSystem.instance == null || !ZoneSystem.instance.IsActiveAreaLoaded() || !QuietFrames(lastFps, lastWorst))
			{
				return(false);
			}
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				int prefab = instance.Key.GetPrefab();
				if (instance.Value != null && (CityAnchor.IsAnchor(prefab) || CityAnchor.IsLayout(prefab)) && instance.Value.IsOwner() && !CityBuilder.IsBuilt(instance.Key))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a game's frame rate is steady enough to start on a portal's village - averaging at least
		/// QuietFps frames a second, with none taking longer than QuietFrameMax
		/// </summary>
		/// <param name="fps">The average frames a second, 0 when none has been measured</param>
		/// <param name="worst">The longest frame, in seconds, or -1 when none has been measured</param>
		/// <returns>True when it is</returns>
		internal static bool QuietFrames(float fps, float worst)
		{
			return(worst >= 0f && fps >= QuietFps && worst <= QuietFrameMax);
		}

		/// <summary>
		/// Takes a client's question about a portal on the server, noting that its game is quiet - a new one goes to the
		/// back of the queue, and one asked already has who asked and the name updated
		/// </summary>
		/// <param name="key">What the question is about, the same each time it's asked</param>
		/// <param name="request">The question</param>
		/// <param name="reply">Sends the answer to whoever asked</param>
		public static void Ask(string key, VillagePortals.Request request, System.Action<VillagePortals.Request, VillagePortals.Answer> reply)
		{
			if (jobs.TryGetValue(key, out Job job))
			{
				job.Request.Sender = request.Sender;
				job.Request.Name = request.Name;
				job.AskedAt = Time.time;
				return;
			}
			jobs[key] = new Job { Request = request, Reply = reply, AskedAt = Time.time };
			jobOrder.Add(key);
		}

		/// <summary>
		/// Works on the questions on the server, one at a time - starting on the first asked whose client asked again
		/// within QuietAskAge, so its game is quiet, finding, generating and naming the village on the other side, then
		/// running the area around it in that client's game (see RunningFor) until it's set up (see IsSetUp), or for
		/// ReadyMax seconds at most, and answering. A question its client stopped asking before it was started on, or
		/// whose client left while it was, is dropped, and asked again by the client that runs the portal's village next
		/// </summary>
		private static void Work()
		{
			if (jobs.Count == 0 || ZoneSystem.instance == null || WorldGenerator.instance == null || Game.instance == null)
			{
				return;
			}
			foreach (string key in new List<string>(jobOrder))
			{
				Job waiting = jobs[key];
				if (!waiting.Started && Time.time - waiting.AskedAt > QuietAskAge * 2f)
				{
					Drop(key);
				}
			}
			if (current == null)
			{
				current = jobOrder.Find((string key) => Time.time - jobs[key].AskedAt <= QuietAskAge);
				if (current == null)
				{
					return;
				}
				Job starting = jobs[current];
				starting.Started = true;
				starting.Request.Since = Time.time;
				Plugin.Log.LogInfo("Portal: started finding the village for " + Describe(starting.Request) + " to lead to, with its player's game quiet");
			}
			Job job = jobs[current];
			VillagePortals.Request request = job.Request;
			if (!Connected(request.Sender))
			{
				Plugin.Log.LogInfo("Portal: the player whose game was setting up the village for " + Describe(request) + " left, so it waits to be asked again");
				Drop(current);
				return;
			}
			if (!job.Found)
			{
				VillagePortals.Answer found;
				bool done;
				try
				{
					done = VillagePortalSites.Advance(request, out found);
				}
				catch (System.Exception exception)
				{
					Plugin.Log.LogWarning("Couldn't find where " + Describe(request) + " leads: " + exception);
					found = new VillagePortals.Answer();
					done = true;
				}
				if (!done)
				{
					return;
				}
				if (!found.Found)
				{
					job.Reply(request, found);
					Drop(current);
					return;
				}
				job.Found = true;
				job.Answer = found;
				job.RunSince = Time.time;
				Plugin.Log.LogInfo("Portal: running the area around the village " + found.DestinationName + " at " + found.Destination.ToString("F0") + " in the game of the player who asked until it's set up, for " + Describe(request));
			}
			ZDO generator = VillageRespawn.FindGenerator(job.Answer.Destination);
			bool ready = IsSetUp(generator);
			if (!ready && Time.time - job.RunSince < ReadyMax)
			{
				return;
			}
			if (ready)
			{
				Plugin.Log.LogInfo("Portal: the village " + job.Answer.DestinationName + " at " + job.Answer.Destination.ToString("F0") + " is set up, " + (Time.time - job.RunSince).ToString("F0") + "s after its area started running, so " + Describe(request) + " is joined to it");
			}
			else
			{
				Plugin.Log.LogWarning("Portal: the village " + job.Answer.DestinationName + " at " + job.Answer.Destination.ToString("F0") + " wasn't set up after " + ReadyMax.ToString("F0") + "s of running its area, so " + Describe(request) + " is joined to it as it is");
			}
			job.Reply(request, job.Answer);
			Drop(current);
		}

		/// <summary>
		/// Words which portal a question is about, for the log
		/// </summary>
		/// <param name="request">The question</param>
		/// <returns>The words</returns>
		private static string Describe(VillagePortals.Request request)
		{
			return(request.City ? ("the " + request.Biome + " hub portal of the city at " + request.Farm.ToString("F0")) : ("the portal of the village at " + request.Farm.ToString("F0")));
		}

		/// <summary>
		/// Checks whether a village a portal leads to is set up - its paths laid, its pieces put right and every viking it
		/// starts with come
		/// </summary>
		/// <param name="generator">Its farm's generator, or null when it isn't found</param>
		/// <returns>True when it is</returns>
		private static bool IsSetUp(ZDO generator)
		{
			return(generator != null && VillagePaths.Laid(generator) && FarmSupport.Done(generator) && generator.GetBool(VillageRespawn.PopulatedKey));
		}

		/// <summary>
		/// Checks whether a player is in the world on the server - the host's own game or a peer connected
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>True when they are</returns>
		private static bool Connected(long session)
		{
			return((!ZNet.instance.IsDedicated() && session == ZDOMan.GetSessionID()) || ZNet.instance.GetPeer(session) != null);
		}

		/// <summary>
		/// Forgets one of the server's questions, and that it was working on it
		/// </summary>
		/// <param name="key">The question's key</param>
		private static void Drop(string key)
		{
			jobs.Remove(key);
			jobOrder.Remove(key);
			if (current == key)
			{
				current = null;
			}
		}

		/// <summary>
		/// Lists the villages a player's game runs the area around on the server's behalf, for a portal waiting on them
		/// to be set up (see WardSimulation)
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>Where their farms stand, none when the player runs none</returns>
		internal static List<Vector3> RunningFor(long session)
		{
			List<Vector3> farms = new List<Vector3>();
			if (current != null && jobs.TryGetValue(current, out Job job) && job.Found && job.Request.Sender == session)
			{
				farms.Add(job.Answer.Destination);
			}
			return(farms);
		}
	}
}
