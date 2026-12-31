using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds and sets up the villages portals lead to - an Ashlands or Deep North village's portal home (see
	/// VillagePortals) and each of a city's hub portals (see CityHub) - in the background, in two passes across the
	/// world. A client asks about a portal while its game is settled (see Ready), and the server takes the questions one
	/// at a time, finding the village on the other side and making its farm (see VillagePortalSites). A city's hub
	/// portal is answered as soon as its village is found, so all of a city's hub portals are joined within seconds of
	/// each other, and its village is set up in the second pass. Once no question waits, the second pass runs the area
	/// around each village found in turn in the game of a player whose game is quiet (see Quiet), the way it runs the
	/// area around a ward (see WardSimulation), until the village's paths are laid, its pieces put right and its vikings
	/// come, and then on while it tries again to put up crafting stations that found no room. An Ashlands or Deep North
	/// village's portal home is answered only once its village is set up, so it opens on a village that's ready, and the
	/// second pass takes those villages first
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
		/// The longest any frame of the last QuietWindow can take for this client's game to count as settled enough to
		/// ask where a portal leads, in seconds - finding a village takes the server a few seconds, with about one long
		/// frame on a player's own server, so a busy game still asks
		/// </summary>
		private const float ReadyFrameMax = 0.5f;

		/// <summary>
		/// How long after a client last asked about a portal the server still starts on it, since a client asks only while
		/// its game is settled, and the most seconds the server runs a village's area waiting for it to be set up and put
		/// up its crafting stations, in seconds
		/// </summary>
		private const float AskAge = AskInterval * 2f + CheckInterval;
		private const float ReadyMax = 600f;

		/// <summary>
		/// The routed RPC a player's game tells the server it's quiet by, the seconds between its telling, and how long
		/// after a player's game last said it was quiet the server still starts something in it
		/// </summary>
		private const string QuietRpc = "vv_CityQuiet";
		private const float QuietInterval = 5f;
		private const float QuietAge = QuietInterval * 2f + CheckInterval;

		/// <summary>
		/// A question the server has about a portal - the question, how to answer it, when its client last asked it, and
		/// whether the server has started on it
		/// </summary>
		private class Job
		{
			public VillagePortals.Request Request;
			public System.Action<VillagePortals.Request, VillagePortals.Answer> Reply;
			public float AskedAt;
			public bool Started;
		}

		/// <summary>
		/// A village found for a portal, waiting for the second pass to set it up - the question's key, the question, how
		/// to answer it once the village is set up, or null for a city's hub portal, answered already, and the answer
		/// </summary>
		private class Setup
		{
			public string Key;
			public VillagePortals.Request Request;
			public System.Action<VillagePortals.Request, VillagePortals.Answer> Reply;
			public VillagePortals.Answer Answer;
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
		/// The villages found waiting to be set up, in the order they were found, the one whose area is running, or null,
		/// whose game runs it, and since when
		/// </summary>
		private static readonly List<Setup> setups = new List<Setup>();
		private static Setup setting;
		private static long runner;
		private static float runSince;

		/// <summary>
		/// Whether the village whose area is running is set up, its area kept running only while it puts up crafting
		/// stations that found no room yet (see VillageFurnishing.StationsSettled)
		/// </summary>
		private static bool waitingOnStations;

		/// <summary>
		/// On the server, when each player's game last said it was quiet, by their session - and on a player's game,
		/// when it next says it's quiet
		/// </summary>
		private static readonly Dictionary<long, float> quietAt = new Dictionary<long, float>();
		private static float nextQuiet;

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
		/// Whether this client's game was quiet enough to set up a portal's village or build a city in the background when
		/// it last looked - settled, with a steady frame rate (see QuietFrames)
		/// </summary>
		public static bool Quiet { get; private set; }

		/// <summary>
		/// Whether this client's game was settled enough to ask where a portal leads when it last looked - settled, with
		/// no frame much too long (see ReadyFrames)
		/// </summary>
		public static bool Ready { get; private set; }

		/// <summary>
		/// Registers the RPC a player's game tells the server it's quiet by, starting the world with no questions
		/// </summary>
		public static void Register()
		{
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.Register(QuietRpc, OnQuiet);
			}
			Forget();
		}

		/// <summary>
		/// Forgets the server's questions, the villages waiting to be set up and the players' quiet games when a world is
		/// joined or left
		/// </summary>
		public static void Forget()
		{
			jobs.Clear();
			jobOrder.Clear();
			current = null;
			setups.Clear();
			setting = null;
			runner = 0L;
			waitingOnStations = false;
			quietAt.Clear();
			nextQuiet = 0f;
			Quiet = false;
			Ready = false;
		}

		/// <summary>
		/// Measures this client's frame rate, and every CheckInterval seconds looks at whether its game is settled and
		/// quiet, telling the server every QuietInterval seconds while it's quiet, and on the server works on the
		/// questions and the villages waiting to be set up - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			MeasureFrame(Time.unscaledDeltaTime);
			if (Time.time < nextCheck || ZNet.instance == null || ZNetScene.instance == null || ZDOMan.instance == null || ZRoutedRpc.instance == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			bool settled = Settled(out string why);
			bool quiet = (settled && QuietFrames(lastFps, lastWorst));
			if (quiet != Quiet && (TestLog.On || Player.m_debugMode))
			{
				string frames = ((lastWorst >= 0f) ? (lastFps.ToString("F0") + " fps over the last " + QuietWindow.ToString("F0") + "s, its slowest frame " + (lastWorst * 1000f).ToString("F0") + "ms") : "no frame rate measured yet");
				Plugin.Log.LogInfo("Quiet: this game is " + (quiet ? "quiet" : "busy") + " - " + (settled ? frames : why));
			}
			Quiet = quiet;
			Ready = (settled && ReadyFrames(lastWorst));
			if (Quiet && Time.time >= nextQuiet)
			{
				nextQuiet = Time.time + QuietInterval;
				if (ZNet.instance.IsServer())
				{
					quietAt[ZDOMan.GetSessionID()] = Time.time;
				}
				else
				{
					ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), QuietRpc);
				}
			}
			if (ZNet.instance.IsServer())
			{
				Work();
				SetUp();
			}
		}

		/// <summary>
		/// Notes that a player's game is quiet, on the server
		/// </summary>
		/// <param name="sender">The player's peer</param>
		private static void OnQuiet(long sender)
		{
			if (ZNet.instance != null && ZNet.instance.IsServer())
			{
				quietAt[sender] = Time.time;
			}
		}

		/// <summary>
		/// Finds a player whose game said it was quiet within QuietAge and who's still in the world, on the server -
		/// the one preferred when their game is, or else the first whose game is free for the work
		/// </summary>
		/// <param name="preferred">The session of the player preferred, or 0 for none</param>
		/// <param name="free">Checks whether a player's game is free for the work, by their session</param>
		/// <returns>Their session, or 0 when there's none</returns>
		internal static long QuietPlayer(long preferred, System.Predicate<long> free)
		{
			if (preferred != 0L && IsQuietPlayer(preferred) && free(preferred))
			{
				return(preferred);
			}
			foreach (long session in quietAt.Keys)
			{
				if (IsQuietPlayer(session) && free(session))
				{
					return(session);
				}
			}
			return(0L);
		}

		/// <summary>
		/// Checks whether a player's game said it was quiet within QuietAge and they're still in the world, on the server
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>True when it did</returns>
		private static bool IsQuietPlayer(long session)
		{
			return(quietAt.TryGetValue(session, out float at) && Time.time - at <= QuietAge && Connected(session));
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
		/// Checks whether this client's game is settled - its player in the world and not teleporting, the ground around
		/// them loaded, and no city it runs still being built
		/// </summary>
		/// <param name="why">Set to why it isn't, for the log, or "" when it is</param>
		/// <returns>True when it is</returns>
		private static bool Settled(out string why)
		{
			why = "";
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				why = "its player isn't in the world";
				return(false);
			}
			if (player.IsTeleporting())
			{
				why = "its player is teleporting";
				return(false);
			}
			if (ZoneSystem.instance == null || !ZoneSystem.instance.IsActiveAreaLoaded())
			{
				why = "the ground around its player is loading";
				return(false);
			}
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				int prefab = instance.Key.GetPrefab();
				if (instance.Value != null && (CityAnchor.IsAnchor(prefab) || CityAnchor.IsLayout(prefab)) && instance.Value.IsOwner() && !CityBuilder.IsBuilt(instance.Key))
				{
					why = "it's building the city at " + Coords.Of(instance.Key.GetPosition());
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a game's frame rate is steady enough to set up a portal's village or build a city - averaging at
		/// least QuietFps frames a second, with none taking longer than QuietFrameMax
		/// </summary>
		/// <param name="fps">The average frames a second, 0 when none has been measured</param>
		/// <param name="worst">The longest frame, in seconds, or -1 when none has been measured</param>
		/// <returns>True when it is</returns>
		internal static bool QuietFrames(float fps, float worst)
		{
			return(worst >= 0f && fps >= QuietFps && worst <= QuietFrameMax);
		}

		/// <summary>
		/// Checks whether a game's frame rate is steady enough to ask where a portal leads - none of its frames taking
		/// longer than ReadyFrameMax, however few a second it has
		/// </summary>
		/// <param name="worst">The longest frame, in seconds, or -1 when none has been measured</param>
		/// <returns>True when it is</returns>
		internal static bool ReadyFrames(float worst)
		{
			return(worst >= 0f && worst <= ReadyFrameMax);
		}

		/// <summary>
		/// Takes a client's question about a portal on the server, noting that its game is settled - a new one goes to the
		/// back of the queue, and one asked already has who asked and the name updated. One whose village is waiting to be
		/// set up has who asked updated, and a city's hub portal's, answered already, is answered again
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
			Setup setup = setups.Find((Setup waiting) => waiting.Key == key);
			if (setup != null)
			{
				setup.Request.Sender = request.Sender;
				if (setup.Reply == null)
				{
					reply(setup.Request, setup.Answer);
				}
				return;
			}
			jobs[key] = new Job { Request = request, Reply = reply, AskedAt = Time.time };
			jobOrder.Add(key);
		}

		/// <summary>
		/// Works on the questions on the server, one at a time - starting on the first asked whose client asked again
		/// within AskAge, so its game is settled, and finding, generating and naming the village on the other side. A
		/// city's hub portal is answered then, and an Ashlands or Deep North village's portal home once its village is set
		/// up, and either way the village waits to be set up (see SetUp). A question its client stopped asking before it
		/// was started on, or whose client left while it was, is dropped, and asked again by the client that runs the
		/// portal's village or city next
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
				if (!waiting.Started && Time.time - waiting.AskedAt > AskAge * 2f)
				{
					Drop(key);
				}
			}
			if (current == null)
			{
				current = jobOrder.Find((string key) => Time.time - jobs[key].AskedAt <= AskAge);
				if (current == null)
				{
					return;
				}
				Job starting = jobs[current];
				starting.Started = true;
				starting.Request.Since = Time.time;
				Plugin.Log.LogInfo("Portal: started finding the village for " + Describe(starting.Request) + " to lead to, with its player's game settled");
			}
			string working = current;
			Job job = jobs[working];
			VillagePortals.Request request = job.Request;
			if (!Connected(request.Sender))
			{
				Plugin.Log.LogInfo("Portal: the player who asked where " + Describe(request) + " leads left, so it waits to be asked again");
				Drop(working);
				return;
			}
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
			Drop(working);
			if (!found.Found)
			{
				job.Reply(request, found);
				return;
			}
			if (request.City)
			{
				job.Reply(request, found);
				Plugin.Log.LogInfo("Portal: found the village " + found.DestinationName + " at " + Coords.Of(found.Destination) + " for " + Describe(request) + ", so it's joined to it now, and the village is set up once no portal waits on its village being found");
			}
			else
			{
				Plugin.Log.LogInfo("Portal: found the village " + found.DestinationName + " at " + Coords.Of(found.Destination) + " for " + Describe(request) + ", which is joined to it once it's set up");
			}
			Queue(new Setup { Key = working, Request = request, Reply = (request.City ? null : job.Reply), Answer = found });
		}

		/// <summary>
		/// Adds a village found for a portal to the villages waiting to be set up, or updates the one already waiting for
		/// the same question
		/// </summary>
		/// <param name="setup">The village</param>
		private static void Queue(Setup setup)
		{
			Setup waiting = setups.Find((Setup other) => other.Key == setup.Key);
			if (waiting == null)
			{
				setups.Add(setup);
				return;
			}
			waiting.Request = setup.Request;
			waiting.Reply = setup.Reply;
			waiting.Answer = setup.Answer;
		}

		/// <summary>
		/// Works on the villages found waiting to be set up, on the server - keeping the one whose area is running going in
		/// its player's game (see RunningFor) until it's set up (see IsSetUp) and done putting up its crafting stations
		/// (see KeepsRunning), its player leaves or it has run ReadyMax seconds, then, once no question waits, starting on
		/// the next, an Ashlands or Deep North village's first, in the game of a player whose game is quiet and isn't
		/// building a city in the background, the player who asked preferred. An Ashlands or Deep North village's portal
		/// home is answered as soon as its village is set up, without waiting on its stations. One set up already is done
		/// with, and one with no village is dropped with a warning (see NoVillage), and either way an Ashlands or Deep
		/// North village's portal home is answered
		/// </summary>
		private static void SetUp()
		{
			if (setting != null)
			{
				Setup running = setting;
				ZDO generator = VillageRespawn.FindGenerator(running.Answer.Destination);
				string none = NoVillage(generator, running.Answer.Destination);
				bool setUp = IsSetUp(generator);
				bool settled = (setUp && VillageFurnishing.StationsSettled(generator));
				float ran = Time.time - runSince;
				if (setUp && !KeepsRunning(settled, ran))
				{
					if (!waitingOnStations)
					{
						Plugin.Log.LogInfo("Portal: the village " + Names(running) + " is set up, " + ran.ToString("F0") + "s after its area started running, " + Joined(running, false));
					}
					else if (settled)
					{
						Plugin.Log.LogInfo("Portal: the village " + Names(running) + " is done putting up its crafting stations, " + ran.ToString("F0") + "s after its area started running, so its area stops running");
					}
					else
					{
						Plugin.Log.LogWarning("Portal: the village " + Names(running) + " was still trying to put up its crafting stations after " + ReadyMax.ToString("F0") + "s of running its area, so it's left to put them up when a player gets there");
					}
					Finish(running);
				}
				else if (none.Length > 0)
				{
					Plugin.Log.LogWarning("Portal: stopped running the area around the village " + Names(running) + " - " + none + " - " + Joined(running, true));
					Finish(running);
				}
				else if (!Connected(runner))
				{
					Plugin.Log.LogInfo("Portal: the player whose game was setting up the village " + Names(running) + " left, so it waits for another quiet game");
					setting = null;
					runner = 0L;
					waitingOnStations = false;
				}
				else if (setUp)
				{
					// Its portal opens now, while its area runs on for the stations
					if (!waitingOnStations)
					{
						waitingOnStations = true;
						Plugin.Log.LogInfo("Portal: the village " + Names(running) + " is set up, " + ran.ToString("F0") + "s after its area started running, " + Joined(running, false) + " - its area keeps running while it tries again to put up the crafting stations that found no room");
						Answer(running);
					}
				}
				else if (Time.time - runSince >= ReadyMax)
				{
					Plugin.Log.LogWarning("Portal: the village " + Names(running) + " wasn't set up after " + ReadyMax.ToString("F0") + "s of running its area, so it's left to set itself up when a player gets there - " + Joined(running, true));
					Finish(running);
				}
				return;
			}
			if (setups.Count == 0 || jobs.Count > 0)
			{
				return;
			}
			foreach (Setup waiting in new List<Setup>(setups))
			{
				ZDO generator = VillageRespawn.FindGenerator(waiting.Answer.Destination);
				string none = NoVillage(generator, waiting.Answer.Destination);
				if (IsSetUp(generator) && VillageFurnishing.StationsSettled(generator))
				{
					Plugin.Log.LogInfo("Portal: the village " + Names(waiting) + " is set up already, " + Joined(waiting, false));
					Finish(waiting);
				}
				else if (none.Length > 0)
				{
					Plugin.Log.LogWarning("Portal: dropped the village " + Names(waiting) + " from those waiting to be set up - " + none + " - " + Joined(waiting, true));
					Finish(waiting);
				}
			}
			Setup next = setups.Find((Setup waiting) => !waiting.Request.City) ?? ((setups.Count > 0) ? setups[0] : null);
			if (next == null)
			{
				return;
			}
			long session = QuietPlayer(next.Request.Sender, (long player) => CitySetupQueue.RunningFor(player).Count == 0);
			if (session == 0L)
			{
				return;
			}
			setting = next;
			runner = session;
			runSince = Time.time;
			waitingOnStations = false;
			Plugin.Log.LogInfo("Portal: running the area around the village " + Names(next) + " in the game of " + ((session == next.Request.Sender) ? "the player who asked" : "a quiet player") + " until it's set up, for " + Describe(next.Request));
		}

		/// <summary>
		/// Finds why a farm, one found for a portal or one a player is coming near (see VillageAhead), has no village to
		/// set up - its generator gone, the farm left abandoned as it was generated, with no farmhouses noted for paths,
		/// or abandoned later for want of room for its bonfire
		/// </summary>
		/// <param name="generator">Its farm's generator, or null when it isn't found</param>
		/// <param name="farm">Where its farm stands</param>
		/// <returns>Why, for the log, or "" when it has a village</returns>
		internal static string NoVillage(ZDO generator, Vector3 farm)
		{
			if (generator == null)
			{
				return("its farm's generator is gone");
			}
			if (generator.GetBool(VillagePaths.AbandonedKey))
			{
				return("it was abandoned for want of room for its bonfire");
			}
			if (FarmSpawns.StaysAbandoned(farm) || generator.GetByteArray(VillagePaths.HousesKey) == null)
			{
				return("its farm was left abandoned, with no village");
			}
			return("");
		}

		/// <summary>
		/// Answers the question of a village found for a portal once it's done with, when it's an Ashlands or Deep North
		/// village's portal home, and drops it from those waiting to be set up
		/// </summary>
		/// <param name="setup">The village</param>
		private static void Finish(Setup setup)
		{
			Answer(setup);
			setups.Remove(setup);
			if (setting == setup)
			{
				setting = null;
				runner = 0L;
				waitingOnStations = false;
			}
		}

		/// <summary>
		/// Answers the question of a village found for a portal, when it's an Ashlands or Deep North village's portal home
		/// not answered yet, so it's answered only once
		/// </summary>
		/// <param name="setup">The village</param>
		private static void Answer(Setup setup)
		{
			if (setup.Reply != null)
			{
				setup.Reply(setup.Request, setup.Answer);
				setup.Reply = null;
			}
		}

		/// <summary>
		/// Checks whether the area of a village a portal leads to keeps running once the village is set up - while it's
		/// still trying again to put up crafting stations that found no room, for no longer than ReadyMax from when its
		/// area started running
		/// </summary>
		/// <param name="stationsSettled">Whether it's done putting up its stations (see VillageFurnishing.StationsSettled)</param>
		/// <param name="ran">How long its area has run, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsRunning(bool stationsSettled, float ran)
		{
			return(!stationsSettled && ran < ReadyMax);
		}

		/// <summary>
		/// Words the name and place of a village found for a portal, for the log
		/// </summary>
		/// <param name="setup">The village</param>
		/// <returns>The words</returns>
		private static string Names(Setup setup)
		{
			return(setup.Answer.DestinationName + " at " + Coords.Of(setup.Answer.Destination));
		}

		/// <summary>
		/// Words how a village found for a portal leaves the portal as it's done with, for the log - joined to it now, for
		/// an Ashlands or Deep North village's portal home, or joined already, for a city's hub portal
		/// </summary>
		/// <param name="setup">The village</param>
		/// <param name="asItIs">Whether the village isn't set up, so the portal is joined to it as it is</param>
		/// <returns>The words</returns>
		private static string Joined(Setup setup, bool asItIs)
		{
			if (setup.Reply == null)
			{
				return(Describe(setup.Request) + " was joined to it already");
			}
			return("so " + Describe(setup.Request) + " is joined to it" + (asItIs ? " as it is" : ""));
		}

		/// <summary>
		/// Words which portal a question is about, for the log
		/// </summary>
		/// <param name="request">The question</param>
		/// <returns>The words</returns>
		private static string Describe(VillagePortals.Request request)
		{
			return(request.City ? ("the " + request.Biome + " hub portal of the city at " + Coords.Of(request.Farm)) : ("the portal of the village at " + Coords.Of(request.Farm)));
		}

		/// <summary>
		/// Checks whether a farm's village is set up - its paths laid, its pieces put right and every viking it starts with
		/// come
		/// </summary>
		/// <param name="generator">Its farm's generator, or null when it isn't found</param>
		/// <returns>True when it is</returns>
		internal static bool IsSetUp(ZDO generator)
		{
			return(generator != null && VillagePaths.Laid(generator) && VillageSupport.Done(generator) && generator.GetBool(VillageRespawn.PopulatedKey));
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
		/// Lists the villages a player's game runs the area around on the server's behalf, to set up a village found for
		/// a portal (see WardSimulation)
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>Where their farms stand, none when the player runs none</returns>
		internal static List<Vector3> RunningFor(long session)
		{
			List<Vector3> farms = new List<Vector3>();
			if (setting != null && runner == session)
			{
				farms.Add(setting.Answer.Destination);
			}
			return(farms);
		}
	}
}
