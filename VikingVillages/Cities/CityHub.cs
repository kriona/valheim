using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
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
	/// Until it's joined, each hub portal goes by the city's name and its number, like "Ravensh #1" (see
	/// VillagePortals.WaitingTag), which no other portal has, so it leads nowhere. The client asks about all of the hub's
	/// portals at once, in the order of where they stand in its design, so each city's are joined the same way, and the
	/// server finds the village each leads to in the background, one portal of the world's at a time, answering as soon
	/// as it's found and setting it up after (see PortalVillageQueue). A portal the server finds no village for is asked
	/// about again RetryDelay later, each search drawing new spots, up to MaxTries times while the world runs, and again
	/// each time it's loaded (see AsksAgain)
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
		/// On a city's anchor, which of its hub's portals are joined, or missing from the hub's design, a bit for each of
		/// Biomes
		/// </summary>
		public static readonly int DoneKey = "kriona.VikingVillages.cityHubDone".GetStableHashCode();

		/// <summary>
		/// The routed RPCs - a client asking the server where one of a city's hub portals leads, with the city's anchor,
		/// where it stands, its name and the biome, and the server's answer, with the anchor, the biome and what it found
		/// </summary>
		private const string AskRpc = Plugin.PluginGuid + ".CityHubAsk";
		private const string AnswerRpc = Plugin.PluginGuid + ".CityHubAnswer";

		/// <summary>
		/// Seconds between this client's looks at its cities' hub portals
		/// </summary>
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
		/// The server's answers about each city's portals, by the anchor and biome, and when this client last asked
		/// </summary>
		private static readonly Dictionary<string, VillagePortals.Answer> answers = new Dictionary<string, VillagePortals.Answer>();
		private static readonly Dictionary<string, float> askedAt = new Dictionary<string, float>();
		private static float nextCheck;

		/// <summary>
		/// Seconds after the server finds no village for a portal before it's asked about again, and how many times it's
		/// asked about at most while the world runs
		/// </summary>
		internal const float RetryDelay = 600f;
		internal const int MaxTries = 3;

		/// <summary>
		/// How many times the server found no village for each city's portal while the world runs, by the anchor and
		/// biome, and when it's next asked about
		/// </summary>
		private static readonly Dictionary<string, int> failures = new Dictionary<string, int>();
		private static readonly Dictionary<string, float> retryAt = new Dictionary<string, float>();

		/// <summary>
		/// Registers the RPCs with a world's routed RPC, starting the world with no questions
		/// </summary>
		public static void Register()
		{
			if (ZRoutedRpc.instance == null)
			{
				return;
			}
			farEnds.Clear();
			ZRoutedRpc.instance.Register<ZDOID, Vector3, string, int>(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<ZDOID, int, ZPackage>(AnswerRpc, OnAnswer);
		}

		/// <summary>
		/// Forgets the server's answers and the portals it found no village for when leaving a world
		/// </summary>
		public static void Forget()
		{
			answers.Clear();
			askedAt.Clear();
			failures.Clear();
			retryAt.Clear();
			farEnds.Clear();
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
		/// Joins the hub portals of the built cities this client owns - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck || ZNet.instance == null || ZNetScene.instance == null || ZDOMan.instance == null || ZRoutedRpc.instance == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			List<ZDO> anchors = new List<ZDO>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value != null && CityAnchor.IsAnchor(instance.Key.GetPrefab()) && instance.Value.IsOwner() && CityBuilder.IsBuilt(instance.Key))
				{
					anchors.Add(instance.Key);
				}
			}
			// Joining a portal hangs a sign on it, which adds to the scene's instances
			foreach (ZDO anchor in anchors)
			{
				Join(anchor);
			}
		}

		/// <summary>
		/// Joins a city's hub portals not yet joined - asking the server where each leads while this client's game is
		/// settled (see PortalVillageQueue.Ready), and as it answers about each, naming that portal and hanging its sign -
		/// once the city is named, since the sign on each village's portal names it. Until then each portal not yet
		/// joined keeps its waiting name (see KeepWaiting)
		/// </summary>
		/// <param name="zdo">The city's anchor's ZDO, owned by this client</param>
		private static void Join(ZDO zdo)
		{
			int done = zdo.GetInt(DoneKey);
			List<int> unjoined = Unjoined(done, Biomes.Length);
			if (unjoined.Count == 0)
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
			int joined = done;
			foreach (int index in unjoined)
			{
				if (index >= spots.Count)
				{
					joined |= 1 << index;
					continue;
				}
				ZNetView portal = FindPortal(anchor + spots[index]);
				if (name.Length > 0)
				{
					KeepWaiting(portal, name, index);
				}
				if (portal == null)
				{
					continue;
				}
				string key = Key(zdo.m_uid, index);
				if (answers.TryGetValue(key, out VillagePortals.Answer answer))
				{
					if (answer.Found)
					{
						portal.ClaimOwnership();
						portal.GetZDO().Set(ZDOVars.s_tag, answer.Tag);
						portal.GetZDO().Set(VillagePortals.SignTextKey, answer.DestinationName ?? "");
						// A portal built back may have its sign still standing
						if (!VillagePortals.HasSign(portal.gameObject, HubPortal))
						{
							VillagePortals.PutSign(portal.gameObject, HubPortal, answer.DestinationName, out Vector3 _);
						}
						Plugin.Log.LogInfo("City: the portal " + answer.Tag + " of the city at " + Coords.Of(anchor) + " leads to " + answer.DestinationName + " in the " + Biomes[index] + " at " + Coords.Of(answer.Destination));
					}
					else
					{
						answers.Remove(key);
						NoVillage(key, anchor, index);
						continue;
					}
					joined |= 1 << index;
					continue;
				}
				if (name.Length == 0 || !PortalVillageQueue.Ready)
				{
					continue;
				}
				failures.TryGetValue(key, out int failed);
				retryAt.TryGetValue(key, out float due);
				if (!AsksAgain(failed, due, Time.time))
				{
					continue;
				}
				if (!askedAt.TryGetValue(key, out float asked) || Time.time - asked >= PortalVillageQueue.AskInterval)
				{
					askedAt[key] = Time.time;
					ZRoutedRpc.instance.InvokeRoutedRPC(AskRpc, zdo.m_uid, anchor, name, index);
				}
			}
			if (joined != done)
			{
				zdo.Set(DoneKey, joined);
			}
		}

		/// <summary>
		/// Notes that the server found no village for a city's portal, counting it and putting off asking again by
		/// RetryDelay - unless it's waiting to ask again already, when the answer is to a question sent before the last
		/// one came back
		/// </summary>
		/// <param name="key">The question's key</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="index">The portal's index into Biomes</param>
		private static void NoVillage(string key, Vector3 anchor, int index)
		{
			if (retryAt.TryGetValue(key, out float due) && Time.time < due)
			{
				return;
			}
			failures.TryGetValue(key, out int failed);
			failed++;
			failures[key] = failed;
			retryAt[key] = Time.time + RetryDelay;
			string next = ((failed < MaxTries) ? "it's asked about again in " + (RetryDelay / 60f).ToString("F0") + " minutes" : "it's given up on until the world is loaded again");
			Plugin.Log.LogInfo("City: found no village in the " + Biomes[index] + " for the city at " + Coords.Of(anchor) + "'s portal to lead to, " + failed + " of " + MaxTries + " tries, so " + next);
		}

		/// <summary>
		/// Checks whether this client asks the server about a city's portal it found no village for - never asked about
		/// yet, or asked fewer than MaxTries times and RetryDelay past the last
		/// </summary>
		/// <param name="failed">How many times the server found no village for it while the world runs</param>
		/// <param name="due">When it's next asked about, on Time.time's clock</param>
		/// <param name="now">The time now, on Time.time's clock</param>
		/// <returns>True when it asks</returns>
		internal static bool AsksAgain(int failed, float due, float now)
		{
			return(failed == 0 || (failed < MaxTries && now >= due));
		}

		/// <summary>
		/// Lists a city's hub portals not yet joined, in the order they're joined
		/// </summary>
		/// <param name="done">The bits of those joined (see DoneKey)</param>
		/// <param name="count">How many portals the hub has</param>
		/// <returns>Their indexes into Biomes</returns>
		internal static List<int> Unjoined(int done, int count)
		{
			List<int> unjoined = new List<int>();
			for (int i = 0; i < count; i++)
			{
				if ((done & (1 << i)) == 0)
				{
					unjoined.Add(i);
				}
			}
			return(unjoined);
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
		/// Gives a hub portal the vikings just built back the city's color and the name it goes by until it's joined, and
		/// notes on the city's anchor that it isn't joined, so it's joined again to the village it led to (see Join)
		/// </summary>
		/// <param name="instance">The piece just built back, owned by this client</param>
		/// <param name="village">Its village</param>
		/// <returns>True when it was a city's hub portal</returns>
		internal static bool Restore(GameObject instance, Village village)
		{
			ZNetView view = instance.GetComponent<ZNetView>();
			if (village == null || village.Zdo == null || !village.IsCity() || view == null || view.GetZDO() == null || instance.GetComponent<TeleportWorld>() == null)
			{
				return(false);
			}
			ZDO city = village.Zdo;
			CityPlan plan = CityBuilder.PlanOf(city);
			if (plan == null)
			{
				return(false);
			}
			Vector3 at = instance.transform.position - city.GetPosition();
			int index = PortalSpots(plan).FindIndex((Vector3 spot) => Utils.DistanceXZ(spot, at) <= PortalMatch);
			if (index < 0 || index >= Biomes.Length)
			{
				return(false);
			}
			CityColors.Tint(instance, view.GetZDO(), CityColors.Of(city));
			KeepWaiting(view, (VillageNames.At(city, out string name, out string _) && name.Length > 0) ? name : FallbackName, index);
			if (!city.IsOwner())
			{
				city.SetOwner(ZDOMan.GetSessionID());
			}
			city.Set(DoneKey, city.GetInt(DoneKey) & ~(1 << index));
			return(true);
		}

		/// <summary>
		/// Names a hub portal not yet joined after its city and its number, counting on past the hub's portals when another
		/// portal has that name (see VillagePortals.WaitingTag), so the game joins it to no other portal, unless it
		/// already goes by one made from that name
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
			string tag = VillagePortals.WaitingTag(city, index + 1, Biomes.Length + 1, VillagePortals.PortalTags(zdo));
			portal.ClaimOwnership();
			zdo.Set(ZDOVars.s_tag, tag);
			zdo.Set(WaitingNameKey, city);
			Plugin.Log.LogInfo("City: named the hub portal to the " + Biomes[index] + " at " + Coords.Of(zdo.GetPosition()) + " " + tag + " until it's joined");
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
		/// The far end of one of a city's joined portals - the spots in front of the portal in the city and of the one it
		/// leads to, and whether it leads to a Meadows village
		/// </summary>
		internal struct FarEnd
		{
			public Vector3 Entry;
			public Vector3 Exit;
			public bool Meadows;
		}

		/// <summary>
		/// How near a city's anchor a quest's village has to stand to be the city, how many of its portals' far ends its
		/// quests look for places from at the most, how far apart those have to be, how near the exit a portal back has to
		/// stand to be the same one, in meters, and how long the list of them is kept, in seconds
		/// </summary>
		private const float AnchorReach = 5f;
		internal const int MostFarEnds = 6;
		internal const float FarEndsApart = 100f;
		private const float SamePortal = 0.5f;
		private const float FarEndsKeep = 60f;

		/// <summary>
		/// The far ends listed for each spot a quest was planned from, null where no city stands, and until when each list
		/// is kept, by the spot and whether the quest brings home what most portals won't take (see FarEnds)
		/// </summary>
		private static readonly Dictionary<(Vector3, bool), KeyValuePair<float, List<FarEnd>>> farEnds = new Dictionary<(Vector3, bool), KeyValuePair<float, List<FarEnd>>>();

		/// <summary>
		/// Lists the far ends of the portals inside a city's walls that its quests can go out and come home through, from
		/// the server's ZDOs, so only on the server - its hub's portals first, then those nearest its middle. Leaves out
		/// portals in a Player House or leading to one, all of them in a world with portals turned off, and for a quest
		/// bringing home what portals won't take, those that don't take it (see TravelPlanner.UsablePortals). Kept for
		/// FarEndsKeep seconds
		/// </summary>
		/// <param name="from">Where the village stands</param>
		/// <param name="unteleportable">Whether the quest brings home what most portals won't take</param>
		/// <returns>The far ends, or null when no city stands there - not to be changed</returns>
		internal static List<FarEnd> FarEnds(Vector3 from, bool unteleportable)
		{
			if (farEnds.TryGetValue((from, unteleportable), out KeyValuePair<float, List<FarEnd>> kept) && Time.time < kept.Key)
			{
				return(kept.Value);
			}
			ZDO anchor = ((ZDOMan.instance != null) ? NearestZdo(CityAnchor.PrefabName, from, AnchorReach) : null);
			CityPlan plan = ((anchor != null) ? CityBuilder.PlanOf(anchor) : null);
			List<FarEnd> ends = null;
			if (plan != null)
			{
				Vector3 middle = anchor.GetPosition();
				TravelParty party = new TravelParty { Unteleportable = unteleportable };
				List<TravelRoute.Portal> usable = TravelPlanner.UsablePortals(party, true);
				List<TravelRoute.Portal> inside = usable.FindAll((TravelRoute.Portal portal) => plan.Walls.Line.Contains(new Vector2(portal.Entry.x - middle.x, portal.Entry.z - middle.z)));
				// They come home through it too, so the way back has to be usable
				inside.RemoveAll((TravelRoute.Portal portal) => !usable.Exists((TravelRoute.Portal back) => TravelRoad.Flat(back.Entry, portal.Exit) <= SamePortal && TravelRoad.Flat(back.Exit, portal.Entry) <= SamePortal));
				List<Vector3> hub = PortalSpots(plan).ConvertAll((Vector3 spot) => middle + spot);
				ends = PickFarEnds(inside, hub, middle);
				List<KeyValuePair<Vector3, ZDO>> villages = ((ends.Count > 0) ? TravelPlanner.VillageSpots() : new List<KeyValuePair<Vector3, ZDO>>());
				ends = ends.ConvertAll((FarEnd end) => new FarEnd { Entry = end.Entry, Exit = end.Exit, Meadows = villages.Exists((KeyValuePair<Vector3, ZDO> village) => TravelRoad.Flat(village.Key, end.Exit) <= VillageReach && VillageCooking.BiomeAt(village.Key) == ResourceBook.Meadows) });
			}
			farEnds[(from, unteleportable)] = new KeyValuePair<float, List<FarEnd>>(Time.time + FarEndsKeep, ends);
			return(ends);
		}

		/// <summary>
		/// Picks which of a city's portals its quests look for places from the far ends of - the hub's first, then those
		/// nearest the city's middle, up to MostFarEnds, leaving out those leading inside FarEndsApart of one picked already
		/// or of the city itself
		/// </summary>
		/// <param name="portals">The portals</param>
		/// <param name="hub">Where the hub's portals stand</param>
		/// <param name="middle">The city's middle</param>
		/// <returns>The far ends</returns>
		internal static List<FarEnd> PickFarEnds(List<TravelRoute.Portal> portals, List<Vector3> hub, Vector3 middle)
		{
			List<TravelRoute.Portal> sorted = new List<TravelRoute.Portal>(portals);
			sorted.Sort((TravelRoute.Portal a, TravelRoute.Portal b) =>
			{
				int byHub = InHub(b, hub).CompareTo(InHub(a, hub));
				return((byHub != 0) ? byHub : TravelRoad.Flat(a.Entry, middle).CompareTo(TravelRoad.Flat(b.Entry, middle)));
			});
			List<FarEnd> ends = new List<FarEnd>();
			foreach (TravelRoute.Portal portal in sorted)
			{
				if (ends.Count >= MostFarEnds)
				{
					break;
				}
				if (TravelRoad.Flat(portal.Exit, middle) >= FarEndsApart && !ends.Exists((FarEnd end) => TravelRoad.Flat(end.Exit, portal.Exit) < FarEndsApart))
				{
					ends.Add(new FarEnd { Entry = portal.Entry, Exit = portal.Exit });
				}
			}
			return(ends);
		}

		/// <summary>
		/// Checks whether a portal is one of a city's hub portals, by the spot in front of it
		/// </summary>
		/// <param name="portal">The portal</param>
		/// <param name="hub">Where the hub's portals stand</param>
		/// <returns>True when it is</returns>
		private static bool InHub(TravelRoute.Portal portal, List<Vector3> hub)
		{
			return(hub.Exists((Vector3 spot) => TravelRoad.Flat(spot, portal.Entry) <= FrontReach + PortalMatch));
		}

		/// <summary>
		/// Finds the ZDO of a prefab nearest a spot, from the server's ZDOs
		/// </summary>
		/// <param name="prefab">The prefab's name, one a village or city stands by (see TravelPlanner.AllWithPrefab)</param>
		/// <param name="spot">The spot</param>
		/// <param name="reach">How far from the spot it can stand, in meters</param>
		/// <returns>The ZDO, or null when none stands that near</returns>
		private static ZDO NearestZdo(string prefab, Vector3 spot, float reach)
		{
			ZDO nearest = null;
			float nearestDistance = reach;
			foreach (ZDO zdo in TravelPlanner.AllWithPrefab(prefab))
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
		/// How far in front of a portal a traveler comes out of it and walks into it, in meters - out past the portal's
		/// own exit, where a player comes out (see TeleportWorld.Teleport)
		/// </summary>
		internal const float FrontReach = 2f;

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
			front = FrontOf(portal);
			name = view.GetZDO().GetString(ZDOVars.s_tag);
			return(true);
		}

		/// <summary>
		/// Finds the spot in front of a portal a traveler comes out of it at and leaves through it from, on the navmesh
		/// </summary>
		/// <param name="portal">The portal</param>
		/// <returns>The spot</returns>
		internal static Vector3 FrontOf(TeleportWorld portal)
		{
			Vector3 front = portal.transform.position + portal.transform.forward * FrontReach;
			if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, front, 1.5f, Pathfinding.AgentType.Humanoid))
			{
				return(valid);
			}
			return(front);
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
		/// Picks one of the villages a city's hub portals lead to at random, for its vikings to talk about - by the
		/// portals' ZDOs, so none of them has to be loaded
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="name">Set to the village's name - the whole of it when it's noted on the portal (see Join), since a
		/// portal's own name is cut short</param>
		/// <param name="biome">Set to the village's biome</param>
		/// <returns>False when none of the hub's portals is joined</returns>
		internal static bool VillageThrough(Village city, out string name, out Heightmap.Biome biome)
		{
			name = "";
			biome = Heightmap.Biome.None;
			CityPlan plan = ((city != null && city.IsCity() && ZDOMan.instance != null) ? CityBuilder.PlanOf(city.Zdo) : null);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			List<Vector3> spots = PortalSpots(plan);
			List<ZDO> portals = ZDOMan.instance.GetPortalList();
			List<KeyValuePair<string, Heightmap.Biome>> villages = new List<KeyValuePair<string, Heightmap.Biome>>();
			for (int i = 0; i < spots.Count && i < Biomes.Length; i++)
			{
				Vector3 at = anchor + spots[i];
				ZDO portal = portals.Find((ZDO candidate) => Utils.DistanceXZ(candidate.GetPosition(), at) <= PortalMatch);
				if (portal == null || portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal).IsNone())
				{
					continue;
				}
				string village = portal.GetString(VillagePortals.SignTextKey, portal.GetString(ZDOVars.s_tag)).RemoveRichTextTags().Trim();
				if (village.Length > 0)
				{
					villages.Add(new KeyValuePair<string, Heightmap.Biome>(village, Biomes[i]));
				}
			}
			if (villages.Count == 0)
			{
				return(false);
			}
			KeyValuePair<string, Heightmap.Biome> picked = villages[Random.Range(0, villages.Count)];
			name = picked.Key;
			biome = picked.Value;
			return(true);
		}

		/// <summary>
		/// Checks whether a point is where one of a city's hub portals stands, by the city's plan
		/// </summary>
		/// <param name="point">The point, its height ignored</param>
		/// <returns>True when it is</returns>
		internal static bool IsHubPortal(Vector3 point)
		{
			Village city = Village.Find(point);
			if (city == null || city.Zdo == null || !city.IsCity() || !city.Contains(point))
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			return(PortalSpots(plan).Exists((Vector3 spot) => Utils.DistanceXZ(anchor + spot, point) <= PortalMatch));
		}

		/// <summary>
		/// Checks whether a portal is one of a city's hub portals by its ZDO, which has its waiting name noted from the
		/// moment it's built (see NameBuilt and KeepWaiting)
		/// </summary>
		/// <param name="zdo">The portal's ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool IsHubPortal(ZDO zdo)
		{
			return(zdo != null && zdo.GetString(WaitingNameKey).Length > 0);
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
		/// Takes a client's question about one of a city's portals, on the server, putting it in the queue (see
		/// PortalVillageQueue)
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
			PortalVillageQueue.Ask("city/" + Key(anchor, biome), new VillagePortals.Request { Sender = sender, Generator = anchor, Farm = spot, Name = name, Since = Time.time, Biome = Biomes[biome], City = true }, Send);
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
