using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Joins the four portals of a city's portal hub each to a village of its own biome - the Meadows, the Black
	/// Forest, the Swamp and the Mountains - the way an Ashlands or Deep North village's portal home is joined to its
	/// village (see VillagePortals): the server finds or makes the village, puts its portal up named after that village
	/// with a sign naming the city, and the client that owns the city's anchor names the hub's portal the same and hangs
	/// a sign on its frame naming the village on its other side
	/// </summary>
	/// <remarks>
	/// Until it's joined, each hub portal goes by the city's name and its number, like "Ravensholm #1" (see
	/// WaitingTag), which no other portal has, so it leads nowhere. The hub's portals are taken in the order of where
	/// they stand in its design, so each city's are joined the same way, one at a time, and the server works on one
	/// portal of all the cities' at a time. A client only asks about a portal while its game is quiet (see Quiet), and
	/// the server starts on it only then. Once the village's farm is made, the server runs the area around it in that
	/// client's game, the way it runs the area around a ward (see WardSimulation), until the village's paths are laid,
	/// its pieces put right and its vikings come - and only then answers, so the portal opens on a village that's ready.
	/// A biome the server finds no village for leaves its portal unjoined
	/// </remarks>
	internal static class CityHub
	{
		/// <summary>
		/// The biomes the hub's portals lead to, in the order of its portals
		/// </summary>
		internal static readonly Heightmap.Biome[] Biomes = { Heightmap.Biome.Meadows, Heightmap.Biome.BlackForest, Heightmap.Biome.Swamp, Heightmap.Biome.Mountain };

		/// <summary>
		/// The design the hub is built from, and its portal
		/// </summary>
		internal const string HubDesign = "Portal_Hub";
		internal const string HubPortal = VillagePortals.WoodPortal;

		/// <summary>
		/// On a city's anchor, which of its hub's portals are joined or have been given up on, a bit for each of Biomes
		/// </summary>
		public static readonly int DoneKey = "kriona.VikingVillages.cityHubDone".GetStableHashCode();

		/// <summary>
		/// The routed RPCs - a client asking the server where one of a city's hub portals leads, with the city's anchor,
		/// where it stands, its name and the biome, and the server's answer, with the anchor, the biome and what it found
		/// </summary>
		private const string AskRpc = Plugin.PluginGuid + ".CityHubAsk";
		private const string AnswerRpc = Plugin.PluginGuid + ".CityHubAnswer";

		/// <summary>
		/// Seconds between a client's questions about the same portal, and between the server's and the client's looks
		/// </summary>
		private const float AskInterval = 5f;
		private const float CheckInterval = 1f;

		/// <summary>
		/// How near where the plan puts a hub portal the built one has to be, in meters
		/// </summary>
		private const float PortalMatch = 0.5f;

		/// <summary>
		/// On a hub portal not yet joined, the city name its waiting name was made from (see KeepWaiting)
		/// </summary>
		private static readonly int WaitingNameKey = "kriona.VikingVillages.cityHubWaitingName".GetStableHashCode();

		/// <summary>
		/// The name a hub portal's waiting name is made from while its city has none yet
		/// </summary>
		private const string FallbackName = "City";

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
		/// The server's answers about each city's portals, by the anchor and biome, and when this client last asked
		/// </summary>
		private static readonly Dictionary<string, VillagePortals.Answer> answers = new Dictionary<string, VillagePortals.Answer>();
		private static readonly Dictionary<string, float> askedAt = new Dictionary<string, float>();

		/// <summary>
		/// A question the server has about one of a city's portals - the question, when its client last asked it, whether
		/// the server has started on it, and whether the village on its other side has been found and its farm made, with
		/// the answer and when its area started running
		/// </summary>
		private class Job
		{
			public VillagePortals.Request Request;
			public float AskedAt;
			public bool Started;
			public bool Found;
			public VillagePortals.Answer Answer;
			public float RunSince;
		}

		/// <summary>
		/// The questions the server has, by the anchor and biome, in the order they were first asked, and the one it's
		/// working on, or null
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
		/// Registers the RPCs with a world's routed RPC, starting the world with no questions
		/// </summary>
		public static void Register()
		{
			if (ZRoutedRpc.instance == null)
			{
				return;
			}
			ZRoutedRpc.instance.Register<ZDOID, Vector3, string, int>(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<ZDOID, int, ZPackage>(AnswerRpc, OnAnswer);
			ForgetJobs();
		}

		/// <summary>
		/// Forgets the server's answers when leaving a world
		/// </summary>
		public static void Forget()
		{
			answers.Clear();
			askedAt.Clear();
			ForgetJobs();
		}

		/// <summary>
		/// Forgets the questions the server has
		/// </summary>
		private static void ForgetJobs()
		{
			jobs.Clear();
			jobOrder.Clear();
			current = null;
		}

		/// <summary>
		/// Makes the key of a question about a city's portal
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="biome">The biome</param>
		/// <returns>The key</returns>
		private static string Key(ZDOID anchor, int biome)
		{
			return(anchor + "/" + biome);
		}

		/// <summary>
		/// Works on the server's questions, and joins the hub portals of the built cities this client owns - call it from
		/// the plugin's Update
		/// </summary>
		public static void Update()
		{
			MeasureFrame(Time.unscaledDeltaTime);
			if (Time.time < nextCheck || ZNet.instance == null || ZNetScene.instance == null || ZDOMan.instance == null || ZRoutedRpc.instance == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if (ZNet.instance.IsServer())
			{
				Answer();
			}
			List<ZDO> anchors = new List<ZDO>();
			bool building = false;
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				int prefab = instance.Key.GetPrefab();
				if (instance.Value == null || !instance.Value.IsOwner() || !(CityAnchor.IsAnchor(prefab) || CityAnchor.IsLayout(prefab)))
				{
					continue;
				}
				if (!CityBuilder.IsBuilt(instance.Key))
				{
					building = true;
				}
				else if (CityAnchor.IsAnchor(prefab))
				{
					anchors.Add(instance.Key);
				}
			}
			bool quiet = (!building && Quiet());
			// Joining a portal hangs a sign on it, which adds to the scene's instances
			foreach (ZDO anchor in anchors)
			{
				Join(anchor, quiet);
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
		/// Checks whether this client's game is quiet enough to start on a hub portal's village - its player in the world
		/// and not teleporting, the ground around them loaded, and its frame rate steady over the last QuietWindow (see
		/// QuietFrames), which a village laying its paths or anything else that holds up a frame breaks
		/// </summary>
		/// <returns>True when it is</returns>
		private static bool Quiet()
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.IsTeleporting() || ZoneSystem.instance == null || !ZoneSystem.instance.IsActiveAreaLoaded())
			{
				return(false);
			}
			return(QuietFrames(lastFps, lastWorst));
		}

		/// <summary>
		/// Checks whether a game's frame rate is steady enough to start on a hub portal's village - averaging at least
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
		/// Joins the next of a city's hub portals not yet joined - asking the server where it leads while this client's
		/// game is quiet, and once it has answered, naming the portal and hanging its sign - once the city is named, since
		/// the sign on each village's portal names it. Until then each portal not yet joined keeps its waiting name (see
		/// KeepWaiting)
		/// </summary>
		/// <param name="zdo">The city's anchor's ZDO, owned by this client</param>
		/// <param name="quiet">Whether this client's game is quiet enough to ask</param>
		private static void Join(ZDO zdo, bool quiet)
		{
			int done = zdo.GetInt(DoneKey);
			int next = 0;
			while (next < Biomes.Length && (done & (1 << next)) != 0)
			{
				next++;
			}
			if (next >= Biomes.Length)
			{
				return;
			}
			CityPlan plan = CityBuilder.PlanOf(zdo);
			if (plan == null)
			{
				return;
			}
			Vector3 anchor = zdo.GetPosition();
			List<Vector3> spots = PortalSpots(plan);
			VillageNames.TryAutoName(zdo, anchor);
			string name = (VillageNames.At(zdo, out string named, out string _) ? named : "");
			if (name.Length > 0)
			{
				for (int i = next; i < Mathf.Min(Biomes.Length, spots.Count); i++)
				{
					if ((done & (1 << i)) == 0)
					{
						KeepWaiting(FindPortal(anchor + spots[i]), name, i);
					}
				}
			}
			if (next >= spots.Count)
			{
				zdo.Set(DoneKey, done | (1 << next));
				return;
			}
			ZNetView portal = FindPortal(anchor + spots[next]);
			if (portal == null)
			{
				return;
			}
			string key = Key(zdo.m_uid, next);
			if (answers.TryGetValue(key, out VillagePortals.Answer answer))
			{
				if (answer.Found)
				{
					portal.ClaimOwnership();
					portal.GetZDO().Set(ZDOVars.s_tag, answer.Tag);
					// The hub's portals face its middle, where each sign hangs, so it's turned round to be read from there
					VillagePortals.PutSign(portal.gameObject, HubPortal, answer.DestinationName, out Vector3 _, true);
					Plugin.Log.LogInfo("City: the portal " + answer.Tag + " of the city at " + anchor.ToString("F0") + " leads to " + answer.DestinationName + " in the " + Biomes[next] + " at " + answer.Destination.ToString("F0"));
				}
				else
				{
					Plugin.Log.LogInfo("City: found no village in the " + Biomes[next] + " for the city at " + anchor.ToString("F0") + "'s portal to lead to");
				}
				zdo.Set(DoneKey, done | (1 << next));
				return;
			}
			if (name.Length == 0 || !quiet)
			{
				return;
			}
			if (!askedAt.TryGetValue(key, out float asked) || Time.time - asked >= AskInterval)
			{
				askedAt[key] = Time.time;
				ZRoutedRpc.instance.InvokeRoutedRPC(AskRpc, zdo.m_uid, anchor, name, next);
			}
		}

		/// <summary>
		/// Gives a hub portal just built the name it goes by until it's joined (see KeepWaiting) - after the city's name,
		/// naming the city first when it can be, or FallbackName until it is
		/// </summary>
		/// <param name="city">The city's anchor's ZDO, owned by this client</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="item">The item just built</param>
		/// <param name="portal">What was built for it</param>
		internal static void NameBuilt(ZDO city, CityPlan plan, CityPlan.Item item, ZNetView portal)
		{
			if (item.Part == null || item.Part.Prefab != HubPortal || portal == null)
			{
				return;
			}
			Vector3 at = new Vector3(item.Position.x, 0f, item.Position.z);
			int index = PortalSpots(plan).FindIndex((Vector3 spot) => Utils.DistanceXZ(spot, at) <= PortalMatch);
			if (index < 0 || index >= Biomes.Length)
			{
				return;
			}
			VillageNames.TryAutoName(city, city.GetPosition());
			KeepWaiting(portal, (VillageNames.At(city, out string name, out string _) && name.Length > 0) ? name : FallbackName, index);
		}

		/// <summary>
		/// Names a hub portal not yet joined after its city and its number (see WaitingTag), so the game joins it to no
		/// other portal, unless it already goes by one made from that name
		/// </summary>
		/// <param name="portal">The portal, or null when it isn't loaded</param>
		/// <param name="city">The city's name</param>
		/// <param name="index">The portal's index into Biomes</param>
		private static void KeepWaiting(ZNetView portal, string city, int index)
		{
			ZDO zdo = ((portal != null && portal.IsValid()) ? portal.GetZDO() : null);
			if (zdo == null || (zdo.GetString(WaitingNameKey) == city && zdo.GetString(ZDOVars.s_tag).Length > 0))
			{
				return;
			}
			List<string> taken = new List<string>();
			foreach (ZDO other in ZDOMan.instance.GetPortalList())
			{
				if (other != zdo)
				{
					taken.Add(other.GetString(ZDOVars.s_tag));
				}
			}
			string tag = WaitingTag(city, index, taken);
			portal.ClaimOwnership();
			zdo.Set(ZDOVars.s_tag, tag);
			zdo.Set(WaitingNameKey, city);
			Plugin.Log.LogInfo("City: named the hub portal to the " + Biomes[index] + " at " + zdo.GetPosition().ToString("F0") + " " + tag + " until it's joined");
		}

		/// <summary>
		/// Makes the name a hub portal goes by until it's joined - its city's name and its number, counting from 1, cut
		/// short to fit a portal's name (see VillagePortals.FitTag) - or, when another portal has that name, the city's
		/// name with the first number past the hub's portals no portal has
		/// </summary>
		/// <param name="city">The city's name</param>
		/// <param name="index">The portal's index into Biomes</param>
		/// <param name="taken">The names of the world's other portals</param>
		/// <returns>The name</returns>
		internal static string WaitingTag(string city, int index, ICollection<string> taken)
		{
			HashSet<string> used = new HashSet<string>(taken, System.StringComparer.OrdinalIgnoreCase);
			string tag = VillagePortals.FitTag(city, " #" + (index + 1));
			for (int number = Biomes.Length + 1; used.Contains(tag); number++)
			{
				tag = VillagePortals.FitTag(city, " #" + number);
			}
			return(tag);
		}

		/// <summary>
		/// Lists where a city's hub portals stand, from its anchor, in the order they're joined - by where they stand in
		/// the hub's design, west to east and then south to north
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>Where they stand</returns>
		internal static List<Vector3> PortalSpots(CityPlan plan)
		{
			int hub = plan.Buildings.FindIndex((CityPlan.Building building) => CityDesigns.Is(System.IO.Path.GetFileNameWithoutExtension(building.Design.File), HubDesign));
			List<KeyValuePair<Vector3, Vector3>> portals = new List<KeyValuePair<Vector3, Vector3>>();
			if (hub < 0)
			{
				return(new List<Vector3>());
			}
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind == CityPlan.ItemKind.Piece && item.Building == hub && item.Part.Prefab == HubPortal)
				{
					portals.Add(new KeyValuePair<Vector3, Vector3>(item.Part.Position, item.Position));
				}
			}
			portals.Sort((KeyValuePair<Vector3, Vector3> a, KeyValuePair<Vector3, Vector3> b) =>
			{
				int byX = a.Key.x.CompareTo(b.Key.x);
				return((byX != 0) ? byX : a.Key.z.CompareTo(b.Key.z));
			});
			return(portals.ConvertAll((KeyValuePair<Vector3, Vector3> portal) => new Vector3(portal.Value.x, 0f, portal.Value.z)));
		}

		/// <summary>
		/// How far from where a village's quest is planned from the city's anchor can stand, and how far from the far end
		/// of a hub portal the village it leads to can stand, in meters
		/// </summary>
		private const float CityReach = 150f;
		private const float VillageReach = 100f;

		/// <summary>
		/// Lists the villages a city's hub portals lead to, from the server's ZDOs, so only on the server - each the farm
		/// of the village nearest the portal's far end, or the far end itself with no village found by it
		/// </summary>
		/// <param name="from">Where the city stands</param>
		/// <returns>Where they stand, none when no city stands there or none of its portals is joined</returns>
		internal static List<Vector3> VillagesThrough(Vector3 from)
		{
			List<Vector3> villages = new List<Vector3>();
			if (ZDOMan.instance == null)
			{
				return(villages);
			}
			ZDO anchor = NearestZdo(CityAnchor.PrefabName, from, CityReach);
			CityPlan plan = ((anchor != null) ? CityBuilder.PlanOf(anchor) : null);
			if (plan == null)
			{
				return(villages);
			}
			List<ZDO> portals = ZDOMan.instance.GetPortalList();
			foreach (Vector3 spot in PortalSpots(plan))
			{
				Vector3 at = anchor.GetPosition() + spot;
				ZDO portal = portals.Find((ZDO candidate) => Utils.DistanceXZ(candidate.GetPosition(), at) <= PortalMatch);
				ZDOID joined = ((portal != null) ? portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal) : ZDOID.None);
				ZDO other = (joined.IsNone() ? null : ZDOMan.instance.GetZDO(joined));
				if (other == null)
				{
					continue;
				}
				ZDO village = NearestZdo(VillagePaths.GeneratorPrefab, other.GetPosition(), VillageReach);
				villages.Add((village != null) ? village.GetPosition() : other.GetPosition());
			}
			return(villages);
		}

		/// <summary>
		/// Finds the ZDO of a prefab nearest a spot, from the server's ZDOs
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <param name="spot">The spot</param>
		/// <param name="reach">How far from the spot it can stand, in meters</param>
		/// <returns>The ZDO, or null when none stands that near</returns>
		private static ZDO NearestZdo(string prefab, Vector3 spot, float reach)
		{
			List<ZDO> found = new List<ZDO>();
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(prefab, found, ref index))
			{
			}
			ZDO nearest = null;
			float nearestDistance = reach;
			foreach (ZDO zdo in found)
			{
				float distance = Utils.DistanceXZ(zdo.GetPosition(), spot);
				if (distance <= nearestDistance)
				{
					nearest = zdo;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// How far in front of a hub portal a traveler comes out of it and walks into it, in meters - out past the portal's
		/// own exit, where a player comes out (see TeleportWorld.Teleport)
		/// </summary>
		private const float FrontReach = 2f;

		/// <summary>
		/// Finds a city's hub portal to a biome, when it's loaded and joined to a portal on its other side - the spot in
		/// front of it, on the navmesh, and its name, which is the village on its other side
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="biome">The biome, by its index in VikingGear's tables</param>
		/// <param name="front">Set to the spot in front of it</param>
		/// <param name="name">Set to its name</param>
		/// <returns>False when the hub has no such portal loaded and joined</returns>
		internal static bool JoinedPortal(Village city, int biome, out Vector3 front, out string name)
		{
			front = Vector3.zero;
			name = "";
			int index = System.Array.IndexOf(Biomes, ((biome >= 0 && biome < VikingGear.Biomes.Length) ? VikingGear.Biomes[biome].Biome : Heightmap.Biome.None));
			CityPlan plan = ((city != null && city.IsCity() && ZNetScene.instance != null && index >= 0) ? CityBuilder.PlanOf(city.Zdo) : null);
			List<Vector3> spots = ((plan != null) ? PortalSpots(plan) : new List<Vector3>());
			if (index >= spots.Count)
			{
				return(false);
			}
			ZNetView view = FindPortal(city.Zdo.GetPosition() + spots[index]);
			TeleportWorld portal = ((view != null) ? view.GetComponent<TeleportWorld>() : null);
			if (portal == null || !portal.HaveTarget())
			{
				return(false);
			}
			front = portal.transform.position + portal.transform.forward * FrontReach;
			if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, front, 1.5f, Pathfinding.AgentType.Humanoid))
			{
				front = valid;
			}
			name = view.GetZDO().GetString(ZDOVars.s_tag);
			return(true);
		}

		/// <summary>
		/// Lists the biomes a city's hub has a loaded, joined portal to
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>The biomes, by their indexes in VikingGear's tables</returns>
		internal static List<int> JoinedBiomes(Village city)
		{
			List<int> joined = new List<int>();
			foreach (Heightmap.Biome biome in Biomes)
			{
				int index = VikingGear.IndexOf(biome);
				if (JoinedPortal(city, index, out Vector3 _, out string _))
				{
					joined.Add(index);
				}
			}
			return(joined);
		}

		/// <summary>
		/// Finds the built portal standing at a spot
		/// </summary>
		/// <param name="spot">The spot, its height ignored</param>
		/// <returns>The portal, or null when it isn't loaded or doesn't stand</returns>
		private static ZNetView FindPortal(Vector3 spot)
		{
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value != null && instance.Value.IsValid() && Game.instance.PortalPrefabHash.Contains(instance.Key.GetPrefab()) && Utils.DistanceXZ(instance.Key.GetPosition(), spot) <= PortalMatch)
				{
					return(instance.Value);
				}
			}
			return(null);
		}

		/// <summary>
		/// Takes a client's question about one of a city's portals, on the server
		/// </summary>
		/// <param name="sender">The client</param>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="spot">Where it stands</param>
		/// <param name="name">The city's name</param>
		/// <param name="biome">The portal's index into Biomes</param>
		private static void OnAsk(long sender, ZDOID anchor, Vector3 spot, string name, int biome)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || biome < 0 || biome >= Biomes.Length)
			{
				return;
			}
			string key = Key(anchor, biome);
			if (jobs.TryGetValue(key, out Job job))
			{
				job.Request.Sender = sender;
				job.Request.Name = name;
				job.AskedAt = Time.time;
				return;
			}
			jobs[key] = new Job { Request = new VillagePortals.Request { Sender = sender, Generator = anchor, Farm = spot, Name = name, Since = Time.time, Biome = Biomes[biome], City = true }, AskedAt = Time.time };
			jobOrder.Add(key);
		}

		/// <summary>
		/// Works on the questions about the cities' portals on the server, one at a time - starting on the first asked
		/// whose client asked again within QuietAskAge, so its game is quiet, finding, generating and naming the village
		/// on the other side, then running the area around it in that client's game (see RunningFor) until it's set up
		/// (see IsSetUp), or for ReadyMax seconds at most, and answering. A question its client stopped asking before it
		/// was started on, or whose client left while it was, is dropped, and asked again by the client that owns the city
		/// next
		/// </summary>
		private static void Answer()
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
				Plugin.Log.LogInfo("City: started finding the village in the " + starting.Request.Biome + " for the hub portal of the city at " + starting.Request.Farm.ToString("F0") + " to lead to, with its player's game quiet");
			}
			Job job = jobs[current];
			VillagePortals.Request request = job.Request;
			if (!Connected(request.Sender))
			{
				Plugin.Log.LogInfo("City: the player whose game was setting up the village for the " + request.Biome + " hub portal of the city at " + request.Farm.ToString("F0") + " left, so it waits to be asked again");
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
					Plugin.Log.LogWarning("Couldn't find where the " + request.Biome + " portal of the city at " + request.Farm.ToString("F0") + " leads: " + exception);
					found = new VillagePortals.Answer();
					done = true;
				}
				if (!done)
				{
					return;
				}
				if (!found.Found)
				{
					Send(request, found);
					Drop(current);
					return;
				}
				job.Found = true;
				job.Answer = found;
				job.RunSince = Time.time;
				Plugin.Log.LogInfo("City: running the area around the village " + found.DestinationName + " at " + found.Destination.ToString("F0") + " in the game of the player who owns the city at " + request.Farm.ToString("F0") + " until it's set up, for its " + request.Biome + " hub portal");
			}
			ZDO generator = VillageRespawn.FindGenerator(job.Answer.Destination);
			bool ready = IsSetUp(generator);
			if (!ready && Time.time - job.RunSince < ReadyMax)
			{
				return;
			}
			if (ready)
			{
				Plugin.Log.LogInfo("City: the village " + job.Answer.DestinationName + " at " + job.Answer.Destination.ToString("F0") + " is set up, " + (Time.time - job.RunSince).ToString("F0") + "s after its area started running, so the city at " + request.Farm.ToString("F0") + "'s " + request.Biome + " hub portal is joined to it");
			}
			else
			{
				Plugin.Log.LogWarning("City: the village " + job.Answer.DestinationName + " at " + job.Answer.Destination.ToString("F0") + " wasn't set up after " + ReadyMax.ToString("F0") + "s of running its area, so the city at " + request.Farm.ToString("F0") + "'s " + request.Biome + " hub portal is joined to it as it is");
			}
			Send(request, job.Answer);
			Drop(current);
		}

		/// <summary>
		/// Checks whether a village a hub portal leads to is set up - its paths laid, its pieces put right and every
		/// viking it starts with come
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
		/// Sends a client the server's answer about one of a city's portals
		/// </summary>
		/// <param name="request">The client's question</param>
		/// <param name="answer">What the server found</param>
		private static void Send(VillagePortals.Request request, VillagePortals.Answer answer)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(answer.Found);
			pkg.Write(answer.Tag ?? "");
			pkg.Write(answer.Destination);
			pkg.Write(answer.DestinationName ?? "");
			ZRoutedRpc.instance.InvokeRoutedRPC(request.Sender, AnswerRpc, request.Generator, System.Array.IndexOf(Biomes, request.Biome), pkg);
		}

		/// <summary>
		/// Lists the villages a player's game runs the area around on the server's behalf, for a hub portal waiting on
		/// them to be set up (see WardSimulation)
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

		/// <summary>
		/// Keeps the server's answer about one of a city's portals
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="biome">The portal's index into Biomes</param>
		/// <param name="pkg">What the server found</param>
		private static void OnAnswer(long sender, ZDOID anchor, int biome, ZPackage pkg)
		{
			try
			{
				VillagePortals.Answer answer = new VillagePortals.Answer();
				answer.Found = pkg.ReadBool();
				answer.Tag = pkg.ReadString();
				answer.Destination = pkg.ReadVector3();
				answer.DestinationName = pkg.ReadString();
				answers[Key(anchor, biome)] = answer;
			}
			catch (System.Exception exception)
			{
				Plugin.Log.LogWarning("Couldn't read the server's answer about the portal of the city with the anchor " + anchor + ": " + exception.Message);
			}
		}
	}
}
