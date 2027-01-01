using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps PC vikings on the road while no player is near them - the server's side of the vikings' travels once
	/// they've set out on a road planned for them (see TravelPlanner), and the calls each client makes to it
	/// </summary>
	/// <remarks>
	/// A group on the road is taken out of the world together once they've all reached the sea and set sail or stepped
	/// into a portal on their road, or as soon as any one of them is out of every player's reach, so a group is never
	/// split - or, stepping into a portal whose far end a player is near, brought out there at once (see Emerge). The
	/// server keeps them in a record of its own, a ZDO far past the edge of the world, with the rest of their trip (see
	/// TravelJourney), which tells where they are - on foot at TravelTime.Speed, by sea at their boat's speed and through
	/// portals in TravelTime.PortalSeconds - planning the road again from there when a portal on it is broken (see
	/// CheckRoads). Once they're due at their village, they're given what they picked along the way (see TripForage) and
	/// handed to the client that runs the village, which brings them in from the side they came from (see Arrive). A
	/// village that's never loaded keeps them waiting. A group of a disbanded village that finds its village gone goes on
	/// to one picked at random, and one whose village was started again at its bonfire meanwhile turns around for home
	/// once it gets where it was going (see TurnHome). Vikings out on a quest are kept the same way, their trip there,
	/// the work and the trip back planned as they leave (see PlanQuest), due back at their own village when that's done,
	/// or at the village its vikings went to when it was disbanded meanwhile (see QuestsDisbanded). The groups on their
	/// way to a village, kept or walking the road in the world, are listed for its debug summary (see ArrivalsAt)
	/// </remarks>
	internal static class VillageTravel
	{
		/// <summary>
		/// On a PC viking, that it was spawned out in the wild with a console command and is still lost
		/// </summary>
		public static readonly int ConfusedKey = "kriona.VikingVillages.vikingConfused".GetStableHashCode();

		/// <summary>
		/// On a PC viking on the road, where the village it's going to stands, its name and who gave it, its road (see
		/// TravelRoad.Encode), the index of the waypoint it's heading for, the group it set out with, or "", the easiest
		/// biome of its group, which the road keeps to, the one with the best boat, which picks the boat they cross the sea
		/// in, whether any of them carries something a portal won't take, whether they all have grappling hooks to use (see
		/// TravelParty.UsesHooks), and that it has reached the sea and is setting sail, or reached a portal on its road and
		/// is stepping into it, so the server takes it off the road at once
		/// </summary>
		public static readonly int DestinationKey = "kriona.VikingVillages.vikingDestination".GetStableHashCode();
		public static readonly int DestinationNameKey = "kriona.VikingVillages.vikingDestinationName".GetStableHashCode();
		public static readonly int DestinationAuthorKey = "kriona.VikingVillages.vikingDestinationAuthor".GetStableHashCode();
		public static readonly int RouteKey = "kriona.VikingVillages.vikingRoute".GetStableHashCode();
		public static readonly int LegKey = "kriona.VikingVillages.vikingRouteLeg".GetStableHashCode();
		public static readonly int GroupKey = "kriona.VikingVillages.vikingTravelGroup".GetStableHashCode();
		public static readonly int BiomeKey = "kriona.VikingVillages.vikingTravelBiome".GetStableHashCode();
		public static readonly int BoatBiomeKey = "kriona.VikingVillages.vikingTravelBoatBiome".GetStableHashCode();
		public static readonly int UnteleportableKey = "kriona.VikingVillages.vikingTravelUnteleportable".GetStableHashCode();
		public static readonly int HooksKey = "kriona.VikingVillages.vikingTravelHooks".GetStableHashCode();
		public static readonly int SailingKey = "kriona.VikingVillages.vikingSailing".GetStableHashCode();
		public static readonly int PortalKey = "kriona.VikingVillages.vikingPortal".GetStableHashCode();

		/// <summary>
		/// On a PC viking that left a village a player disbanded, the village's name, kept until it joins another (see
		/// VillageNewcomers)
		/// </summary>
		public static readonly int FromNameKey = "kriona.VikingVillages.vikingFromVillage".GetStableHashCode();

		/// <summary>
		/// The routed RPCs - the server handing a group that's due to the client that runs its village, and that client
		/// handing it back when it can't bring it in; a client handing the server a group to keep on the road; and a client
		/// asking the server to call back the vikings that left a bonfire, and the server's answer
		/// </summary>
		private const string DeliverRpc = Plugin.PluginGuid + ".TravelDeliver";
		private const string HandBackRpc = Plugin.PluginGuid + ".TravelHandBack";
		private const string QueueRpc = Plugin.PluginGuid + ".TravelQueue";
		private const string RecallRpc = Plugin.PluginGuid + ".TravelRecall";
		private const string RecalledRpc = Plugin.PluginGuid + ".TravelRecalled";

		/// <summary>
		/// The routed RPC that tells the server a village was disbanded, so the vikings out on its quests go on to the
		/// village its vikings went to
		/// </summary>
		private const string QuestsDisbandedRpc = Plugin.PluginGuid + ".TravelQuestsDisbanded";

		/// <summary>
		/// The routed RPCs that hand a group stepping out of a portal near a player to that player's client, and that tell
		/// every client when a village's quest is now due back, for the one running the village to note
		/// </summary>
		private const string EmergeRpc = Plugin.PluginGuid + ".TravelEmerge";
		private const string QuestDueRpc = Plugin.PluginGuid + ".TravelQuestDue";

		/// <summary>
		/// The routed RPCs that ask the server which of some vikings of a quest setting out are on its road, that answer,
		/// and that tell the server some of its vikings never go
		/// </summary>
		private const string QuestAskGoneRpc = Plugin.PluginGuid + ".TravelQuestAskGone";
		private const string QuestGoneRpc = Plugin.PluginGuid + ".TravelQuestGone";
		private const string QuestStayedRpc = Plugin.PluginGuid + ".TravelQuestStayed";

		/// <summary>
		/// How far around a village's farm the server looks for vikings of its quest that aren't on the road, in meters -
		/// past the edge of a city
		/// </summary>
		private const float QuestAskReach = 300f;

		/// <summary>
		/// Seconds between the server's looks at whether the portals on the roads of the groups it keeps still stand
		/// </summary>
		private const float RoadCheckInterval = 30f;

		/// <summary>
		/// A boat speed so fast that a road's time with it is only its time on land, in meters a second - for working out
		/// how much a cart slows a group, which it only does on land
		/// </summary>
		private const float LandOnlyBoat = 100000f;

		/// <summary>
		/// When the server next looks at the portals on its groups' roads, in Time.time seconds, and the groups whose road
		/// it's planning again
		/// </summary>
		private static float nextRoadCheck;
		private static readonly HashSet<TravelEntry> replanning = new HashSet<TravelEntry>();

		/// <summary>
		/// The prefab hash of the record the server keeps the vikings on the road in - one no prefab has - where it
		/// stands, and the key they're written to
		/// </summary>
		private const string RecordPrefab = "kriona.VikingVillages.travelRecord";
		private static readonly Vector3 RecordPosition = new Vector3(-15000f, -1000f, -15100f);
		private static readonly int QueueKey = "kriona.VikingVillages.travelQueue".GetStableHashCode();

		/// <summary>
		/// How near a farm's planned spot its generator, or the spot a village is noted at, has to be to be it, in meters
		/// </summary>
		private const float FarmMatch = TravelPlanner.FarmMatch;

		/// <summary>
		/// Seconds between the server's looks for vikings on the road out of every player's reach and for groups due at
		/// their villages, how many of the world's sector batches it looks through each update, and how long a viking has
		/// to be out of reach to be taken out of the world, so one at the edge of a player's reach isn't taken and put
		/// back
		/// </summary>
		private const float SweepInterval = 3f;
		private const int SweepCalls = 25;
		private const float OutOfReachTime = 4f;

		/// <summary>
		/// Seconds before a group that found no village to go to looks again
		/// </summary>
		private const float LostRetry = 600f;

		/// <summary>
		/// Seconds past when it's due a group out on a quest waits for the rest of its vikings to leave the village - long
		/// enough for one a fight kept from leaving with the others to catch up
		/// </summary>
		private const float QuestGrace = QuestRules.LeaveTimeout;

		/// <summary>
		/// Seconds after the first of a quest's vikings has left that its trip is planned without the rest, who leave
		/// together
		/// </summary>
		private const float PlanWait = 5f;

		/// <summary>
		/// Seconds a client holds a group handed to it for a village it no longer runs before handing it back
		/// </summary>
		private const float HoldTime = 30f;

		/// <summary>
		/// The prefabs of the vikings that take the road, looked for in turn
		/// </summary>
		private static readonly string[] SweptPrefabs = { VikingCore.PCPrefabName, VikingCore.NPCPrefabName, VikingCore.PCDvergrPrefabName, VikingCore.NPCDvergrPrefabName };

		/// <summary>
		/// On the server, the record and the groups on the road, the look for vikings out of reach going on - how far it
		/// has got, which of SweptPrefabs it's looking for and what it has found - when it next looks, and since when each
		/// viking on the road has been out of every player's reach, in Time.time seconds
		/// </summary>
		private static ZDO record;
		private static List<TravelEntry> queue = new List<TravelEntry>();
		private static int sweepIndex = -1;
		private static int sweepPrefab;
		private static readonly List<ZDO> sweepFound = new List<ZDO>();
		private static float nextSweep;
		private static readonly Dictionary<ZDOID, float> outSince = new Dictionary<ZDOID, float>();

		/// <summary>
		/// On the server, the vikings on the road its last full look through the world found, by ZDO, for the groups on
		/// their way to a village (see ArrivalsAt)
		/// </summary>
		private static readonly List<ZDOID> onRoad = new List<ZDOID>();

		/// <summary>
		/// On a client, the groups handed to it to bring into a village it runs, each with when it was handed over, in
		/// Time.time seconds
		/// </summary>
		private static readonly List<KeyValuePair<TravelEntry, float>> held = new List<KeyValuePair<TravelEntry, float>>();

		/// <summary>
		/// On a client, why each group handed to it is still waiting to come into its village, for the log and the
		/// village's snapshot (see NoteWait)
		/// </summary>
		private static readonly Dictionary<TravelEntry, string> heldWhy = new Dictionary<TravelEntry, string>();

		/// <summary>
		/// How many console commands are running right now, so a viking spawned by one is noted as lost (see NoteSpawned)
		/// </summary>
		public static int CommandsRunning;

		/// <summary>
		/// Registers the RPCs with a world's routed RPC, starting the world with nothing on the road
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<long, ZPackage>(DeliverRpc, OnDeliver);
			ZRoutedRpc.instance.Register<long, ZPackage>(HandBackRpc, OnHandBack);
			ZRoutedRpc.instance.Register<ZPackage>(QueueRpc, OnQueue);
			ZRoutedRpc.instance.Register<Vector3, Vector3>(RecallRpc, OnRecall);
			ZRoutedRpc.instance.Register<int, long>(RecalledRpc, OnRecalled);
			ZRoutedRpc.instance.Register<ZPackage>(QuestsDisbandedRpc, OnQuestsDisbanded);
			ZRoutedRpc.instance.Register<long, ZPackage>(EmergeRpc, OnEmerge);
			ZRoutedRpc.instance.Register<Vector3, string, long>(QuestDueRpc, OnQuestDue);
			ZRoutedRpc.instance.Register<Vector3, string, ZPackage>(QuestAskGoneRpc, OnQuestAskGone);
			ZRoutedRpc.instance.Register<Vector3, string, ZPackage>(QuestGoneRpc, OnQuestGone);
			ZRoutedRpc.instance.Register<string, ZPackage>(QuestStayedRpc, OnQuestStayed);
			// Each hands over the only copy of the vikings in it, so it's taken in while the mod is turned off too
			SwitchRpcs.Keep(DeliverRpc, HandBackRpc, QueueRpc, EmergeRpc);
			TravelHandOvers.Register();
			QuestVisits.Register();
			TravelPlanner.Register();
			VillageArrivals.Register();
			TravelMapPins.Register();
			nextRoadCheck = 0f;
			replanning.Clear();
			record = null;
			queue = new List<TravelEntry>();
			sweepIndex = -1;
			sweepFound.Clear();
			nextSweep = 0f;
			outSince.Clear();
			onRoad.Clear();
			held.Clear();
			heldWhy.Clear();
		}

		/// <summary>
		/// Notes a PC viking just made as lost when a console command made it, so it stands about confused before it
		/// sets out for a village (see VillageLife.UpdateRoad) - called from its Awake, which runs inside the command, as
		/// its Start, where its gear is first rolled, only runs once the command is done. One with data already isn't new
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		public static void NoteSpawned(ZDO viking)
		{
			if (CommandsRunning > 0 && viking != null && viking.GetByteArray(VikingCore.DataKey) == null)
			{
				viking.Set(ConfusedKey, true);
			}
		}

		/// <summary>
		/// Checks whether a viking is on the road to a village
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		public static bool OnRoad(ZDO viking)
		{
			return(viking != null && viking.GetVec3(DestinationKey, Vector3.zero) != Vector3.zero);
		}

		/// <summary>
		/// Takes a viking off the road and out of being lost, as it joins a village or turns back to one
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		public static void Clear(ZDO viking)
		{
			if (viking.GetBool(ConfusedKey))
			{
				viking.Set(ConfusedKey, false);
			}
			if (!OnRoad(viking))
			{
				return;
			}
			viking.Set(DestinationKey, Vector3.zero);
			viking.Set(DestinationNameKey, "");
			viking.Set(DestinationAuthorKey, "");
			viking.Set(RouteKey, new byte[0]);
			viking.Set(LegKey, 0);
			viking.Set(GroupKey, "");
			viking.Set(SailingKey, false);
			viking.Set(PortalKey, false);
		}

		/// <summary>
		/// Sets a viking out on the road to a village
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		/// <param name="answer">The server's answer, with a village found</param>
		/// <param name="group">The group it sets out with, or ""</param>
		/// <param name="party">What its group can do on the road, so they all keep to the same road and boat</param>
		public static void SetOut(ZDO viking, TravelPlanner.Answer answer, string group, TravelParty party)
		{
			viking.Set(ConfusedKey, false);
			viking.Set(DestinationKey, answer.Destination);
			viking.Set(DestinationNameKey, answer.Name);
			viking.Set(DestinationAuthorKey, answer.Author);
			viking.Set(RouteKey, answer.Road.Encode());
			viking.Set(LegKey, 1);
			viking.Set(GroupKey, group);
			viking.Set(BiomeKey, party.Easiest);
			viking.Set(BoatBiomeKey, party.Hardest);
			viking.Set(UnteleportableKey, party.Unteleportable);
			viking.Set(HooksKey, party.UsesHooks);
			viking.Set(SailingKey, false);
			viking.Set(PortalKey, false);
			TripStory.Begin(viking, answer.Spoken(), answer.Destination, viking.GetString(FromNameKey, ""));
		}

		/// <summary>
		/// Gets what a viking on the road's group can do on it, as it set out
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The party</returns>
		public static TravelParty PartyOf(ZDO viking)
		{
			TravelParty party = new TravelParty();
			party.Easiest = Biome(viking);
			party.Hardest = BoatBiome(viking);
			party.Unteleportable = viking.GetBool(UnteleportableKey);
			party.Hooks = viking.GetBool(HooksKey);
			return(party);
		}

		/// <summary>
		/// Notes a viking on the road as stepping into a portal, having reached one on its road, so the server takes it
		/// and its group off the road as soon as they all have (see TakeOffRoad) - the rest of the road taking as long as
		/// it takes from the portal's other end
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		public static void EnterPortal(ZDO viking)
		{
			if (!viking.GetBool(PortalKey))
			{
				viking.Set(PortalKey, true);
			}
		}

		/// <summary>
		/// Checks whether a viking on the road is leaving the world for the rest of it - setting sail or stepping into a
		/// portal
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		private static bool Leaving(ZDO viking)
		{
			return(viking.GetBool(SailingKey) || viking.GetBool(PortalKey));
		}

		/// <summary>
		/// Notes a viking on the road as setting sail, having reached the sea on its road, so the server takes it and its
		/// group off the road as soon as they all have (see TakeOffRoad) - the rest of the road taking as long as it
		/// takes by boat
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		public static void SetSail(ZDO viking)
		{
			if (!viking.GetBool(SailingKey))
			{
				viking.Set(SailingKey, true);
			}
		}

		/// <summary>
		/// Gets the biome a viking on the road keeps to - its group's easiest
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The biome, by VikingGear's order</returns>
		public static int Biome(ZDO viking)
		{
			return(viking.GetInt(BiomeKey, 0));
		}

		/// <summary>
		/// Gets the biome a viking on the road picks its boat by - the one in its group with the best boat, or the one it keeps to when it set
		/// out before the two were told apart
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The biome, by VikingGear's order</returns>
		public static int BoatBiome(ZDO viking)
		{
			return(viking.GetInt(BoatBiomeKey, Biome(viking)));
		}

		/// <summary>
		/// Gets the name of the village a viking on the road is going to, as it says it - filtered for its author's words
		/// and without rich text
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The name, or "" when the village has none</returns>
		public static string DestinationName(ZDO viking)
		{
			return(VikingNames.Filter(viking.GetString(DestinationNameKey, ""), viking.GetString(DestinationAuthorKey, "")).RemoveRichTextTags().Trim());
		}

		/// <summary>
		/// Checks whether a village takes in a viking arriving from outside it - once it has had every viking it starts
		/// with, so one that comes as it's set up doesn't take a new viking's place, or always for a village a player
		/// started
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it does</returns>
		public static bool Takes(Village village)
		{
			return(village != null && (village.IsFounded() || village.Zdo.GetBool(VillageRespawn.PopulatedKey)));
		}

		/// <summary>
		/// Checks whether a viking on the road is going to a village, so it joins that one and no other it passes through
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="village">The village</param>
		/// <returns>True when it isn't on the road, or is going there</returns>
		public static bool Bound(ZDO viking, Village village)
		{
			if (!OnRoad(viking))
			{
				return(true);
			}
			return(Utils.DistanceXZ(viking.GetVec3(DestinationKey, Vector3.zero), village.Farm) <= FarmMatch);
		}

		/// <summary>
		/// Hands the server a group to keep on the road - the vikings of a disbanded village that were out of every
		/// player's reach as it was disbanded
		/// </summary>
		/// <param name="entry">The group</param>
		public static void Queue(TravelEntry entry)
		{
			if (ZRoutedRpc.instance == null || entry.Vikings.Count == 0)
			{
				return;
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), QueueRpc, new ZPackage(entry.Encode()));
		}

		/// <summary>
		/// Asks the server to call back the vikings on the road that left the village disbanded at a bonfire, to the
		/// village just started there - the server says how many and when they're due, which this client shows its player
		/// </summary>
		/// <param name="fire">Where the bonfire stands</param>
		/// <param name="anchor">Where the new village's anchor stands</param>
		public static void Recall(Vector3 fire, Vector3 anchor)
		{
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), RecallRpc, fire, anchor);
			}
		}

		/// <summary>
		/// Brings in the groups handed to this client for a village it runs, as the village is looked after (see
		/// VillageRespawn.Update) - those coming back to a village started again at their bonfire to its beds (see
		/// VillageDeparted.AddReturning), and the rest walking in from the side they came from, each as it was, joining the
		/// village as a newcomer, or coming home from a quest of the village's all at once, which ends its quest (see
		/// ArriveTogether)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with every viking it starts with</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to as they come</param>
		public static void Arrive(Village village, List<ZDO> vikings)
		{
			for (int i = held.Count - 1; i >= 0; i--)
			{
				TravelEntry entry = held[i].Key;
				if (Utils.DistanceXZ(entry.Destination, village.Farm) > FarmMatch)
				{
					continue;
				}
				if (entry.Returning)
				{
					VillageDeparted.AddReturning(village, entry.Vikings);
					TravelHandOvers.NoteReturning(entry, village.Zdo);
					Plugin.Log.LogInfo(entry.Vikings.Count + " vikings that left came back to the village at " + Coords.Of(village.Farm) + "'s beds");
					held.RemoveAt(i);
					heldWhy.Remove(entry);
					continue;
				}
				string why = "";
				if (village.IsCity() && !TurnAway(village, vikings, entry))
				{
					NoteWait(village, entry, "the places of the city's dead aren't settled yet");
					continue;
				}
				List<byte[]> before = new List<byte[]>(entry.Vikings);
				int there = vikings.Count;
				if (entry.OnQuest && entry.Vikings.Count > 0)
				{
					ArriveTogether(village, vikings, entry, out why);
				}
				while (!entry.OnQuest && entry.Vikings.Count > 0)
				{
					ZDO zdo = VillageRespawn.SpawnArrival(village, vikings, entry.Vikings[0], entry.From, out why);
					if (zdo == null)
					{
						break;
					}
					entry.Vikings.RemoveAt(0);
				}
				TravelHandOvers.NoteArrived(entry, before, vikings.GetRange(there, vikings.Count - there));
				if (entry.Vikings.Count == 0)
				{
					held.RemoveAt(i);
					heldWhy.Remove(entry);
				}
				else
				{
					held[i] = new KeyValuePair<TravelEntry, float>(entry, Time.time);
					NoteWait(village, entry, why);
				}
			}
		}

		/// <summary>
		/// Takes the vikings a city has no place for (see CityJoining) out of a group handed to this client for it, handing
		/// them back to the server to go on to another village
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		/// <param name="entry">The group, left with those that have a place and the city's own</param>
		/// <returns>False while it isn't known which places are open</returns>
		private static bool TurnAway(Village village, List<ZDO> vikings, TravelEntry entry)
		{
			List<byte[]> newcomers = entry.Vikings.FindAll((byte[] snapshot) => !VillageQuests.DiedOnQuest(snapshot) && !VillageQuests.ComingHome(snapshot, village));
			if (newcomers.Count == 0)
			{
				return(true);
			}
			if (!CityJoining.FindOpen(village, vikings, out CityPlaces open))
			{
				return(false);
			}
			List<byte[]> turned = newcomers.FindAll((byte[] snapshot) => CityJoining.Refuses(village, VillageDeparted.PrefabOf(snapshot)));
			List<byte[]> others = newcomers.FindAll((byte[] snapshot) => !turned.Contains(snapshot));
			turned.AddRange(CityPlaces.TurnedAway(open, others.ConvertAll(IsNPC)).ConvertAll((int index) => others[index]));
			if (turned.Count == 0)
			{
				return(true);
			}
			TravelEntry onward = TravelEntry.Decode(entry.Encode());
			onward.Vikings = turned;
			// Its quest is over, and the server finds a group another village when the one it's at is left out
			onward.QuestId = "";
			onward.QuestMembers = 0;
			onward.Excluded.Add(entry.Destination);
			entry.Vikings.RemoveAll((byte[] snapshot) => turned.Contains(snapshot));
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), HandBackRpc, entry.HandOver, new ZPackage(onward.Encode()));
			Plugin.Log.LogInfo("Travel: the city at " + Coords.Of(village.Farm) + " has no place for " + turned.Count + " of " + newcomers.Count + " vikings from the road, who look for another village");
			TestLog.Count("Travel", "vikings turned away by a full city", turned.Count);
			return(true);
		}

		/// <summary>
		/// Notes why a group handed to this client is still waiting to come into its village, writing it to the log the
		/// first time and whenever the kind of wait changes (see WaitKind)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="entry">The group, still held</param>
		/// <param name="why">Why it waits</param>
		private static void NoteWait(Village village, TravelEntry entry, string why)
		{
			bool known = heldWhy.TryGetValue(entry, out string before);
			heldWhy[entry] = why;
			if (known && WaitKind(before) == WaitKind(why))
			{
				return;
			}
			if (!known)
			{
				TestLog.Count("Travel", (entry.OnQuest ? "quest groups held back from coming home" : "groups held back from coming into a village"));
			}
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Travel: " + entry.Vikings.Count + " vikings " + (entry.OnQuest ? "home from the quest " + (QuestKind)entry.QuestKind : "from the road") + " wait to come into the village at " + Coords.Of(village.Farm) + ((entry.Name.Length > 0) ? " (" + entry.Name + ")" : "") + " - " + ((why.Length > 0) ? why : "no reason given"));
			}
		}

		/// <summary>
		/// Gets the kind of wait a reason a group waits to come into its village gives - the reason up to where it says
		/// where a creature or spot is, so a hostile moving about doesn't count as a new reason
		/// </summary>
		/// <param name="why">The reason, like "a hostile Deathsquito at (3790, 67, 2795), within 20m of ..."</param>
		/// <returns>The kind, like "a hostile Deathsquito"</returns>
		internal static string WaitKind(string why)
		{
			if (why == null)
			{
				return("");
			}
			int at = why.IndexOf(" at (", System.StringComparison.Ordinal);
			return(((at < 0) ? why : why.Substring(0, at)).TrimEnd(','));
		}

		/// <summary>
		/// Brings a group out on a quest into its village all at once, at the one spot found for the first of them - or
		/// none of them yet, when there's no spot for them, so they come home together - ending the village's quest. Those
		/// who died on it never come, their deaths noted as the rest come home (see VillageQuests.FellOnQuest)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to</param>
		/// <param name="entry">The group, emptied as they come</param>
		/// <param name="why">Set to why they couldn't all come yet, for the log, or "" when they came</param>
		private static void ArriveTogether(Village village, List<ZDO> vikings, TravelEntry entry, out string why)
		{
			why = "";
			List<byte[]> fallen = entry.Vikings.FindAll((byte[] snapshot) => VillageQuests.DiedOnQuest(snapshot));
			List<byte[]> living = entry.Vikings.FindAll((byte[] snapshot) => !fallen.Contains(snapshot));
			// A quest that sailed from the village sails home where a player can see it, on board its boats
			bool sailed = VillageQuests.SailHome(village, vikings, entry, living);
			Vector3 spot = Vector3.zero;
			bool outside = false;
			if (!sailed && living.Count > 0 && !VillageRespawn.ArrivalSpotFor(village, living[0], entry.From, out spot, out outside, out why))
			{
				return;
			}
			if (!sailed)
			{
				VillageQuests.MoorQuestBoats(village, entry, living);
			}
			else
			{
				// Any of them not brought in on board come in the usual way, or at the village's middle
				List<byte[]> left = entry.Vikings.FindAll((byte[] snapshot) => !fallen.Contains(snapshot));
				if (left.Count > 0 && !VillageRespawn.ArrivalSpotFor(village, left[0], entry.From, out spot, out outside, out string _))
				{
					spot = village.RallyPoint();
					outside = false;
				}
			}
			entry.Vikings.RemoveAll((byte[] snapshot) => fallen.Contains(snapshot));
			while (entry.Vikings.Count > 0)
			{
				if (VillageRespawn.SpawnArrivalAt(village, vikings, entry.Vikings[0], spot, outside) == null)
				{
					why = "a viking's prefab wasn't found";
					break;
				}
				entry.Vikings.RemoveAt(0);
			}
			// Once the rest are home, since a city hands the places of its dead on to them too
			foreach (byte[] snapshot in fallen)
			{
				VillageQuests.FellOnQuest(village, snapshot);
			}
			VillageQuests.Returned(village, entry.QuestId);
		}

		/// <summary>
		/// Runs the server's side - its road searches (see TravelPlanner), its look for vikings out of reach and the groups
		/// due at their villages - and on a client hands back the groups it held too long - call it from the plugin's
		/// Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZDOMan.instance == null || ZRoutedRpc.instance == null || !ServerCheck.Active)
			{
				return;
			}
			UpdateHeld();
			TravelHandOvers.Update();
			// A world closing takes its players away first, which would take every group off the road and its boats
			// with it, so a player who logs out on a vikings' boat finds it there again
			if (!ZNet.instance.IsServer() || WorldGenerator.instance == null || (Game.instance != null && Game.instance.IsShuttingDown()))
			{
				return;
			}
			if (record == null)
			{
				if (!ZNet.instance.IsDedicated() && Player.m_localPlayer == null)
				{
					return;
				}
				Load();
			}
			TakeBackLeft();
			UpdatePlans();
			TravelPlanner.Update();
			UpdateSweep();
			QuestVisits.Update(queue);
		}

		/// <summary>
		/// Puts the vikings handed to a player who has left the server since, and who didn't bring them in, back on the
		/// road, due again at once (see TravelHandOvers)
		/// </summary>
		private static void TakeBackLeft()
		{
			if (!TravelHandOvers.AnyLeft())
			{
				return;
			}
			TravelHandOvers.Settle(Kept());
			foreach (TravelEntry entry in TravelHandOvers.TakeLeft())
			{
				Plugin.Log.LogInfo("Travel: " + entry.Vikings.Count + " vikings on their way to the village at " + Coords.Of(entry.Destination) + ((entry.Name.Length > 0) ? " (" + entry.Name + ")" : "") + " are back on the road, as the player whose game was bringing them in left");
				TestLog.Count("Travel", "groups taken back from a player who left");
				TakeIn(entry, false);
			}
		}

		/// <summary>
		/// Lists the groups this session keeps - those on the road and those handed to it to bring in
		/// </summary>
		/// <returns>The groups</returns>
		private static List<TravelEntry> Kept()
		{
			List<TravelEntry> kept = new List<TravelEntry>(queue);
			kept.AddRange(held.ConvertAll((KeyValuePair<TravelEntry, float> pair) => pair.Key));
			return(kept);
		}

		/// <summary>
		/// Hands back to the server the groups this client has held for HoldTime without its village loaded here
		/// </summary>
		private static void UpdateHeld()
		{
			for (int i = held.Count - 1; i >= 0; i--)
			{
				if (Time.time - held[i].Value < HoldTime)
				{
					continue;
				}
				if (RunsHere(held[i].Key.Destination))
				{
					held[i] = new KeyValuePair<TravelEntry, float>(held[i].Key, Time.time);
					continue;
				}
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), HandBackRpc, held[i].Key.HandOver, new ZPackage(held[i].Key.Encode()));
				heldWhy.Remove(held[i].Key);
				held.RemoveAt(i);
			}
		}

		/// <summary>
		/// Checks whether a village is loaded on this client, which runs it, so a group can come into it here
		/// </summary>
		/// <param name="farm">Where the village stands - its farm's planned spot or its anchor</param>
		/// <returns>True when it is</returns>
		private static bool RunsHere(Vector3 farm)
		{
			Village village = Village.ForFarm(farm);
			return(village != null && village.IsOwner());
		}

		/// <summary>
		/// Finds the record the vikings on the road are kept in, or makes it, and reads them
		/// </summary>
		private static void Load()
		{
			List<ZDO> found = new List<ZDO>();
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(RecordPrefab, found, ref index))
			{
			}
			foreach (ZDO zdo in found)
			{
				if (record == null || zdo.GetByteArray(QueueKey) != null)
				{
					record = zdo;
				}
			}
			if (record == null)
			{
				int prefab = RecordPrefab.GetStableHashCode();
				record = ZDOMan.instance.CreateNewZDO(RecordPosition, prefab);
				record.SetPrefab(prefab);
				record.Persistent = true;
			}
			record.SetOwner(ZDOMan.GetSessionID());
			queue = TravelEntry.DecodeAll(record.GetByteArray(QueueKey));
			// A group whose search for another village was cut short by the world closing looks again, and one out on a
			// quest whose trip wasn't planned by then has it planned now
			foreach (TravelEntry entry in queue)
			{
				if (entry.Due == long.MaxValue)
				{
					entry.Due = NetTime.Now();
				}
				if (entry.NeedsPlan(NetTime.Now()))
				{
					entry.PlanBy = Time.time + PlanWait;
				}
			}
			if (queue.Count > 0)
			{
				Plugin.Log.LogInfo("Loaded " + queue.Count + " groups of vikings on the road");
			}
		}

		/// <summary>
		/// Writes the groups on the road to the record
		/// </summary>
		private static void Save()
		{
			if (record == null)
			{
				Load();
			}
			record.Set(QueueKey, TravelEntry.EncodeAll(queue));
		}

		/// <summary>
		/// Writes the groups on the road to the record as the world saves, along with those handed to the server's own
		/// session or another player's game that haven't come into their village yet, so they're back on the road when the
		/// world loads. It runs on every save, so a group that has come in since the last one is out of the record in the
		/// same save its vikings are in the world
		/// </summary>
		internal static void SaveWithWorld()
		{
			if (record == null)
			{
				return;
			}
			TravelHandOvers.Settle(Kept());
			List<TravelEntry> waiting = held.ConvertAll((KeyValuePair<TravelEntry, float> pair) => pair.Key);
			waiting.AddRange(TravelHandOvers.Owed());
			record.Set(QueueKey, TravelEntry.EncodeAll(TravelEntry.ToSave(queue, waiting)));
		}

		/// <summary>
		/// Looks through the world for PC vikings a few batches of sectors at a time, then for NPC vikings the same way,
		/// and once it has looked through all of them, takes the groups out of every player's reach off the road and hands
		/// over the groups that are due
		/// </summary>
		private static void UpdateSweep()
		{
			if (sweepIndex < 0)
			{
				if (Time.time < nextSweep)
				{
					return;
				}
				sweepIndex = 0;
				sweepPrefab = 0;
				sweepFound.Clear();
			}
			for (int i = 0; i < SweepCalls; i++)
			{
				if (ZDOMan.instance.GetAllZDOsWithPrefabIterative(SweptPrefabs[sweepPrefab], sweepFound, ref sweepIndex))
				{
					// Each prefab's ZDOs are looked through in turn, the next starting from the first sector again
					if (sweepPrefab < SweptPrefabs.Length - 1)
					{
						sweepPrefab++;
						sweepIndex = 0;
						return;
					}
					sweepIndex = -1;
					nextSweep = Time.time + SweepInterval;
					List<ZDO> travelling = sweepFound.FindAll(OnRoad);
					onRoad.Clear();
					onRoad.AddRange(travelling.ConvertAll((ZDO zdo) => zdo.m_uid));
					TakeOffRoad(travelling);
					Deliver();
					CityJoining.TellOwners(Destinations());
					if (Time.time >= nextRoadCheck)
					{
						nextRoadCheck = Time.time + RoadCheckInterval;
						CheckRoads();
					}
					return;
				}
			}
		}

		/// <summary>
		/// Takes each group of vikings on the road off it once each of them has set sail or been out of every player's
		/// reach for OutOfReachTime, keeping it in the record until it's due at its village
		/// </summary>
		/// <param name="travelling">The vikings on the road</param>
		private static void TakeOffRoad(List<ZDO> travelling)
		{
			HashSet<ZDOID> seen = new HashSet<ZDOID>();
			Dictionary<string, List<ZDO>> groups = new Dictionary<string, List<ZDO>>();
			foreach (ZDO zdo in travelling)
			{
				seen.Add(zdo.m_uid);
				string group = zdo.GetString(GroupKey, "");
				if (group.Length == 0)
				{
					group = zdo.m_uid.ToString();
				}
				if (!groups.TryGetValue(group, out List<ZDO> members))
				{
					members = new List<ZDO>();
					groups[group] = members;
				}
				members.Add(zdo);
			}
			List<ZDOID> gone = new List<ZDOID>();
			foreach (ZDOID id in outSince.Keys)
			{
				if (!seen.Contains(id))
				{
					gone.Add(id);
				}
			}
			foreach (ZDOID id in gone)
			{
				outSince.Remove(id);
			}
			bool changed = false;
			foreach (List<ZDO> members in groups.Values)
			{
				if (!OutOfReach(members))
				{
					continue;
				}
				bool throughPortal = members.TrueForAll((ZDO zdo) => zdo.GetBool(PortalKey));
				TravelEntry entry = Pack(members);
				RemoveBoats(members);
				foreach (ZDO zdo in members)
				{
					outSince.Remove(zdo.m_uid);
					zdo.SetOwner(ZDOMan.GetSessionID());
					ZDOMan.instance.DestroyZDO(zdo);
				}
				changed = true;
				if (throughPortal && Emerge(entry))
				{
					continue;
				}
				queue.Add(entry);
			}
			if (changed)
			{
				Save();
			}
		}

		/// <summary>
		/// Takes the boats a group built to cross the sea out of the world with it (see VikingBoat), so no empty boat is
		/// left behind
		/// </summary>
		/// <param name="members">The group's vikings</param>
		private static void RemoveBoats(List<ZDO> members)
		{
			HashSet<string> groups = new HashSet<string>();
			List<Vector3> near = new List<Vector3>();
			foreach (ZDO zdo in members)
			{
				string boat = zdo.GetString(VikingBoat.BoatKey, "");
				int mark = boat.LastIndexOf('#');
				if (mark > 0)
				{
					groups.Add(boat.Substring(0, mark));
					near.Add(zdo.GetPosition());
				}
			}
			foreach (string group in groups)
			{
				int removed = VikingBoat.RemoveAll(group, near);
				if (removed > 0)
				{
					Plugin.Log.LogInfo("Travel: " + removed + " boats of " + group + " were taken out of the world with their crew");
				}
			}
		}

		/// <summary>
		/// Checks whether a group comes off the road together - once every one of them has set sail or stepped into a
		/// portal, or as soon as any one of them has been out of every player's reach for OutOfReachTime, so the group is
		/// never split between the world and the road
		/// </summary>
		/// <param name="members">The group's vikings</param>
		/// <returns>True when it does</returns>
		private static bool OutOfReach(List<ZDO> members)
		{
			bool allLeaving = true;
			bool anyGone = false;
			foreach (ZDO zdo in members)
			{
				if (Leaving(zdo))
				{
					continue;
				}
				allLeaving = false;
				if (InAnyReach(zdo.GetPosition()))
				{
					outSince.Remove(zdo.m_uid);
					continue;
				}
				if (!outSince.TryGetValue(zdo.m_uid, out float since))
				{
					outSince[zdo.m_uid] = Time.time;
				}
				else if (Time.time - since >= OutOfReachTime)
				{
					anyGone = true;
				}
			}
			return(allLeaving || anyGone);
		}

		/// <summary>
		/// Brings a group that stepped into a portal out of its far end at once when a player is near it - handing it to
		/// the client nearest there, which brings each of them out as they were, on the rest of their road (see OnEmerge)
		/// </summary>
		/// <param name="entry">The group, just taken off the road</param>
		/// <returns>True when a player is near the far end, false to keep the group on the road</returns>
		private static bool Emerge(TravelEntry entry)
		{
			TravelRoad road = ((entry.Journey != null && entry.Journey.Stages.Count > 0) ? entry.Journey.Stages[0].Road : null);
			if (road == null || road.Count < 2 || !road.PortalLeg(1))
			{
				return(false);
			}
			long peer = PeerNear(road.Points[1]);
			if (peer == 0L)
			{
				return(false);
			}
			Plugin.Log.LogInfo("Travel: " + entry.Vikings.Count + " vikings come out of the portal at " + Coords.Of(road.Points[1]) + ", a player being near it");
			TestLog.Count("Travel", "groups out of a portal near a player");
			TravelJourney.Stage through = new TravelJourney.Stage { Road = new TravelRoad() };
			through.Road.Add(road.Points[0], TravelLeg.Foot);
			through.Road.Add(road.Points[1], TravelLeg.Portal);
			TravelJourney stepped = entry.Journey;
			entry.Journey = new TravelJourney { BoatSpeed = stepped.BoatSpeed };
			entry.Journey.Stages.Add(through);
			NoteTrip(entry, null, 0L);
			entry.Journey = stepped;
			ZRoutedRpc.instance.InvokeRoutedRPC(peer, EmergeRpc, TravelHandOvers.Keep(entry, peer), new ZPackage(entry.Encode()));
			return(true);
		}

		/// <summary>
		/// Finds a client in whose reach a point is
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The client's peer ID - this one's when its own player is - or 0 when it's in no one's reach</returns>
		internal static long PeerNear(Vector3 point)
		{
			if (!ZNet.instance.IsDedicated() && ZNetScene.InActiveArea(point, ZNet.instance.GetReferencePosition()))
			{
				return(ZDOMan.GetSessionID());
			}
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (peer.IsReady() && ZNetScene.InActiveArea(point, peer.m_refPos))
				{
					return(peer.m_uid);
				}
			}
			return(0L);
		}

		/// <summary>
		/// Brings a group out of the far end of a portal on this client, each viking as it was, on the rest of its road
		/// together - or hands the group back to the server to keep on the road when they can't be brought out, as
		/// while the mod is turned off
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="number">The hand-over's number (see TravelHandOvers)</param>
		/// <param name="pkg">The group</param>
		private static void OnEmerge(long sender, long number, ZPackage pkg)
		{
			TravelEntry entry = TravelEntry.Decode(pkg.GetArray());
			GameObject prefab = ((ZNetScene.instance != null && ModSwitch.IsOn) ? ZNetScene.instance.GetPrefab(VikingCore.PCPrefabHash) : null);
			TravelRoad road = ((entry != null && entry.Journey != null && entry.Journey.Stages.Count > 0) ? entry.Journey.Stages[0].Road : null);
			if (entry == null || road == null || road.Count < 2)
			{
				return;
			}
			entry.HandOver = number;
			if (prefab == null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), HandBackRpc, entry.HandOver, new ZPackage(entry.Encode()));
				return;
			}
			TravelRoad rest = new TravelRoad { Hooks = road.Hooks };
			for (int i = 1; i < road.Count; i++)
			{
				rest.AddFrom(road, i);
			}
			TravelPlanner.Answer answer = new TravelPlanner.Answer { Found = true, Destination = entry.Destination, Name = entry.Name, Road = rest };
			TravelParty party = new TravelParty { Easiest = entry.Biome, Hardest = entry.BoatBiome, Unteleportable = entry.Unteleportable, Hooks = entry.Hooks };
			string group = ((entry.Vikings.Count > 1) ? "portal" + NetTime.Now() : "");
			List<ZDOID> through = new List<ZDOID>();
			List<ZDO> brought = new List<ZDO>();
			foreach (byte[] snapshot in entry.Vikings)
			{
				Vector3 spot = road.Points[1] + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(0.5f, 2f);
				if (ZoneSystem.instance != null)
				{
					spot.y = ZoneSystem.instance.GetGroundHeight(spot);
				}
				// Each comes out the kind of viking it went in as
				GameObject own = ZNetScene.instance.GetPrefab(VillageDeparted.PrefabOf(snapshot));
				GameObject instance = Object.Instantiate(own ?? prefab, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
				ZDO zdo = instance.GetComponent<ZNetView>().GetZDO();
				VillageDeparted.ApplySnapshot(snapshot, zdo);
				SetOut(zdo, answer, group, party);
				zdo.Set(FromNameKey, entry.FromName);
				VillageDeparted.NoteFirePosition(zdo, entry.OriginFire);
				through.Add(zdo.m_uid);
				brought.Add(zdo);
			}
			PortalArrivals.ExpectVikings(road.Points[1], through);
			Plugin.Log.LogInfo("Travel: " + entry.Vikings.Count + " vikings came out of the portal at " + Coords.Of(road.Points[1]) + " on their way to the village at " + Coords.Of(entry.Destination));
			List<byte[]> before = entry.Vikings;
			entry.Vikings = new List<byte[]>();
			TravelHandOvers.NoteArrived(entry, before, brought);
		}

		/// <summary>
		/// Checks whether a point is in the area the game runs around any player (see ZNetScene.InActiveArea)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool InAnyReach(Vector3 point)
		{
			if (!ZNet.instance.IsDedicated() && ZNetScene.InActiveArea(point, ZNet.instance.GetReferencePosition()))
			{
				return(true);
			}
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (peer.IsReady() && ZNetScene.InActiveArea(point, peer.m_refPos))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the biome whose best boat a kept group's time at sea goes by - the boats a quest sails in, or for a group
		/// on the road the ones it would build in the world, a karve for one crossing alone unless the sea boils (see
		/// TravelTime.CrossingBoatBiome)
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="road">The road it takes</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int SailBiome(TravelEntry entry, TravelRoad road)
		{
			if (entry.OnQuest || entry.Vikings.Count != 1)
			{
				return(entry.BoatBiome);
			}
			return(TravelTime.CrossingBoatBiome(entry.BoatBiome, 1, TravelPlanner.SeaBurns(road)));
		}

		/// <summary>
		/// Gets the biome whose best boat the time at sea of a group on the road in the world goes by, like a kept group's
		/// </summary>
		/// <param name="members">The group's vikings</param>
		/// <param name="best">The biome of the best boat among them, by VikingGear's order</param>
		/// <returns>The biome, by VikingGear's order</returns>
		private static int SailBiome(List<ZDO> members, int best)
		{
			if (members.Count != 1)
			{
				return(best);
			}
			ZDO alone = members[0];
			TravelRoad rest = Rest(TravelRoad.Decode(alone.GetByteArray(RouteKey)), alone.GetInt(LegKey, 1), alone.GetPosition());
			return(TravelTime.CrossingBoatBiome(best, 1, TravelPlanner.SeaBurns(rest)));
		}

		/// <summary>
		/// Packs a group taken off the road into an entry - due at its village once the farthest behind of them has
		/// covered the rest of its road, on foot, by sea in the boat it sails (see SailBiome) and through portals, faster
		/// under Moder's power (see UseModer), and arriving from the way the road comes in
		/// </summary>
		/// <param name="members">The group's vikings</param>
		/// <returns>The entry</returns>
		private static TravelEntry Pack(List<ZDO> members)
		{
			ZDO first = members[0];
			TravelEntry entry = new TravelEntry();
			entry.Destination = first.GetVec3(DestinationKey, Vector3.zero);
			entry.Name = first.GetString(DestinationNameKey, "");
			entry.OriginFire = VillageDeparted.FirePosition(first);
			entry.FromName = first.GetString(FromNameKey, "");
			entry.Unloaded = NetTime.Now();
			TravelParty party = new TravelParty();
			for (int i = 0; i < members.Count; i++)
			{
				TravelParty own = PartyOf(members[i]);
				party.Add(own.Easiest, own.Unteleportable, (i == 0));
				party.Hardest = TravelTime.BetterBoat(party.Hardest, own.Hardest);
				party.AddHook(own.Hooks, (i == 0));
			}
			entry.Biome = party.Easiest;
			entry.BoatBiome = party.Hardest;
			entry.Unteleportable = party.Unteleportable;
			entry.Hooks = party.Hooks;
			int sails = SailBiome(members, entry.BoatBiome);
			float boat = TravelTime.BoatSpeed(sails);
			float total = 0f;
			string how = "went out of every player's reach";
			string counted = "out of reach";
			TravelRoad behind = null;
			foreach (ZDO zdo in members)
			{
				TravelRoad road = TravelRoad.Decode(zdo.GetByteArray(RouteKey));
				int leg = zdo.GetInt(LegKey, 1);
				float left = road.Seconds(leg, zdo.GetPosition(), boat);
				if (left >= entry.Remaining)
				{
					entry.Remaining = left;
					total = road.TotalSeconds(boat);
					entry.From = ((road.Count > 0) ? road.Approach() : zdo.GetPosition());
					behind = Rest(road, leg, zdo.GetPosition());
				}
				if (zdo.GetBool(SailingKey))
				{
					how = "set sail in a " + TravelTime.BoatName(sails);
					counted = "set sail";
				}
				else if (zdo.GetBool(PortalKey))
				{
					how = "stepped through a portal";
					counted = "through a portal";
				}
				// A cart it takes along goes off the road with it, what it holds kept on the viking
				RoadCarts.Stow(zdo);
			}
			entry.Spent = Mathf.Max(0f, total - entry.Remaining);
			if (behind != null && behind.Count > 1)
			{
				entry.Journey = TravelJourney.Along(behind, boat, entry.Unteleportable);
				UseModer(entry, members, behind, boat);
				entry.Remaining = entry.Journey.TotalSeconds();
				// The group goes as fast as its heaviest cart lets it on land - by boat, the carts are taken down
				float load = 0f;
				foreach (ZDO zdo in members)
				{
					load = Mathf.Max(load, RoadCarts.KeptWeight(zdo));
				}
				float extra = ((load > 0f) ? behind.TotalSeconds(LandOnlyBoat) * (CartRules.Slowdown(load) - 1f) : 0f);
				if (extra > 0f)
				{
					entry.Journey.AddStay(extra);
					entry.Remaining += extra;
					Plugin.Log.LogInfo("Travel: a cart holding " + load.ToString("F0") + " weight slows the group by " + extra.ToString("F0") + "s");
				}
			}
			// Each is kept as it is once what its powers did on the road is noted on it
			foreach (ZDO zdo in members)
			{
				entry.Vikings.Add(VillageDeparted.SnapshotOf(zdo));
			}
			entry.Due = entry.Unloaded + NetTime.Ticks(entry.Remaining);
			Plugin.Log.LogInfo("Travel: " + members.Count + " vikings (" + party.Describe() + ") " + how + " on their way to the village at " + Coords.Of(entry.Destination) + ", " + entry.Spent.ToString("F0") + "s into the road, due there in " + entry.Remaining.ToString("F0") + "s");
			TestLog.Count("Travel", "groups taken off the road, " + counted);
			return(entry);
		}

		/// <summary>
		/// Has a group taken off the road use Moder's power along the rest of it, those who know it taking turns as soon
		/// as each is ready (see ModerTravel.Road), which speeds its trip up, and notes on each of them what that did -
		/// its cooldown, the power learned and any of it left as it comes back into the world (see VikingPowers.NoteUsed)
		/// </summary>
		/// <param name="entry">The group, its trip along the road made</param>
		/// <param name="members">Its vikings</param>
		/// <param name="road">The rest of its road</param>
		/// <param name="boat">How fast its boat goes, in meters a second</param>
		private static void UseModer(TravelEntry entry, List<ZDO> members, TravelRoad road, float boat)
		{
			List<PowerTimeline.User> users = members.ConvertAll((ZDO zdo) => VikingPowers.UserOf(zdo, entry.Unloaded));
			PowerTimeline timeline = new PowerTimeline(users);
			float plain = road.TotalSeconds(boat);
			float taken = ModerTravel.Road(timeline, 0f, road, boat);
			if (timeline.Uses.Count == 0 || plain <= 0f)
			{
				return;
			}
			entry.Journey.Stages[0].Pace = taken / plain;
			long moderUntil = entry.Unloaded + NetTime.Ticks(timeline.Until(VikingPowers.Moder));
			for (int i = 0; i < members.Count; i++)
			{
				int user = i;
				bool used = timeline.Uses.Exists((PowerTimeline.Use use) => use.User == user);
				VikingPowers.NoteUsed(members[i], (used ? entry.Unloaded + NetTime.Ticks(users[i].Ready) : 0L), timeline.Felt(), moderUntil);
			}
			Plugin.Log.LogInfo("Travel: " + members.Count + " vikings off the road use Moder's power " + timeline.Uses.Count + " times on the rest of it, " + taken.ToString("F0") + "s for " + plain.ToString("F0") + "s of road");
			TestLog.Count("Travel", "groups off the road using Moder's power");
		}

		/// <summary>
		/// Looks at the portals on the rest of each kept group's trip, and plans the road again from where the group is for
		/// the first stage with a portal that was broken, lost its other end, or no longer takes what they carry - the
		/// group due again once the new road is done
		/// </summary>
		private static void CheckRoads()
		{
			long now = NetTime.Now();
			double ticksPerSecond = NetTime.Ticks(1f);
			List<TravelRoute.Portal> any = null;
			List<TravelRoute.Portal> barred = null;
			foreach (TravelEntry entry in queue)
			{
				if (entry.Journey == null || entry.Due == long.MaxValue || replanning.Contains(entry))
				{
					continue;
				}
				TravelJourney rest = entry.Journey.From(entry.Elapsed(now, ticksPerSecond));
				any = (any ?? TravelPlanner.UsablePortals(new TravelParty()));
				barred = (barred ?? TravelPlanner.UsablePortals(new TravelParty { Unteleportable = true }));
				int broken = TravelPlanner.BrokenStage(rest, any, barred);
				if (broken >= 0)
				{
					Replan(entry, rest, broken);
				}
			}
		}

		/// <summary>
		/// Plans the road of a stage of a kept group's trip again, past a portal that's gone - from where the group is when
		/// it's the stage they're on, or from where the stage starts - starting the rest of the trip over from when the new
		/// road is found, or across open ground straight there when there's none
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="rest">The rest of its trip from now</param>
		/// <param name="stage">The index in the rest of the trip of the stage to plan again</param>
		private static void Replan(TravelEntry entry, TravelJourney rest, int stage)
		{
			TravelRoad road = rest.Stages[stage].Road;
			Vector3 from = road.Points[0];
			Vector3 to = road.Points[road.Count - 1];
			TravelParty party = PartyOf(entry);
			party.Unteleportable = rest.Stages[stage].Unteleportable;
			float before = entry.Remaining - entry.Elapsed(NetTime.Now(), NetTime.Ticks(1f));
			replanning.Add(entry);
			string label = entry.Vikings.Count + " vikings whose road has a broken portal";
			TravelPlanner.PlanTo(from, party, new List<Vector3> { to }, label, entry.OnQuestRoad, (TravelPlanner.Answer answer) =>
			{
				replanning.Remove(entry);
				if (!queue.Contains(entry) || entry.Journey == null)
				{
					return;
				}
				long now = NetTime.Now();
				double ticksPerSecond = NetTime.Ticks(1f);
				// The group has gone on a little while the road was planned, which the new road doesn't count
				TravelJourney current = entry.Journey.From(entry.Elapsed(now, ticksPerSecond));
				int at = stage - (rest.Stages.Count - current.Stages.Count);
				if (at < 0 || at >= current.Stages.Count || current.Stages[at].Road == null)
				{
					return;
				}
				TravelRoad replaced = TravelPlanner.RoadOf(answer, from, to, party.UsesHooks);
				current.Stages[at] = new TravelJourney.Stage { Road = replaced, Unteleportable = current.Stages[at].Unteleportable, Homeward = current.Stages[at].Homeward, Pace = current.Stages[at].Pace };
				current.BoatSpeed = TravelTime.BoatSpeed(SailBiome(entry, replaced));
				entry.Events |= TravelEntry.ReroutedEvent;
				StayOutAtNight(entry, label, current, now);
				entry.Restart(current, now, ticksPerSecond, entry.OnQuest);
				Plugin.Log.LogInfo("Travel: " + label + " at " + Coords.Of(from) + " take " + (answer.Found ? "another road, by " + TravelPlanner.DescribeRoad(replaced) : "the long way straight there, finding no road") + " to " + Coords.Of(to) + " - " + entry.Remaining.ToString("F0") + "s left, " + (entry.Remaining - before).ToString("+0;-0") + "s from before");
				TestLog.Count("Travel", "groups rerouted past a broken portal");
				NoteQuestDue(entry);
				Save();
			});
		}

		/// <summary>
		/// Makes the rest of a viking's road from where it is - there, then the waypoint it's heading for and every one
		/// after
		/// </summary>
		/// <param name="road">Its road</param>
		/// <param name="leg">The index of the waypoint it's heading for</param>
		/// <param name="position">Where it is</param>
		/// <returns>The rest of the road</returns>
		internal static TravelRoad Rest(TravelRoad road, int leg, Vector3 position)
		{
			TravelRoad rest = new TravelRoad { Hooks = road.Hooks };
			rest.Add(position, TravelLeg.Foot);
			for (int i = Mathf.Max(1, leg); i < road.Count; i++)
			{
				rest.AddFrom(road, i);
			}
			return(rest);
		}

		/// <summary>
		/// Hands each group that's due to the client running its village, once the village has had every viking it starts
		/// with - or finds it another village when it turned out to be a farm that stayed abandoned or a village since
		/// disbanded, one picked at random for the vikings of a disbanded village. The vikings of a disbanded village
		/// whose village was started again at its bonfire meanwhile turn around for home once they've got where they were
		/// going. One a city handed back with no place for it (see TurnAway) goes on to another village. A group due at a
		/// farm not generated or loaded yet waits for it, one due at a village the server's own session last ran waits
		/// until it's loaded there again, one due at a village last run by a player who left the server waits until someone
		/// connected runs it, and a group out on a quest waits for the rest of its vikings to leave the village and join
		/// it, so they all come home together (see TravelEntry.QuestWaiting). Each group is given what it picked along its
		/// road as it's due (see TripForage), and fed for the road (see TripFood)
		/// </summary>
		private static void Deliver()
		{
			long now = NetTime.Now();
			bool changed = false;
			for (int i = queue.Count - 1; i >= 0; i--)
			{
				TravelEntry entry = queue[i];
				if (entry.Due > now || TravelEntry.QuestWaiting(entry.Vikings.Count, entry.QuestMembers, now, entry.Due, NetTime.Ticks(QuestGrace)))
				{
					continue;
				}
				ZDO village = VillageRespawn.FindGenerator(entry.Destination);
				bool abandoned = (village != null && village.GetPrefab() == VillagePaths.GeneratorHash && village.GetBool(VillagePaths.AbandonedKey));
				if (abandoned || (village == null && !IsPlannedFarm(entry.Destination)))
				{
					Reroute(entry, false);
					continue;
				}
				if (!entry.Returning && TravelPlanner.HomeAnchor(entry.OriginFire, out ZDO home) && Utils.DistanceXZ(home.GetPosition(), entry.Destination) > FarmMatch)
				{
					TurnHome(entry, home.GetPosition());
					continue;
				}
				if (entry.Excluded.Contains(entry.Destination))
				{
					Reroute(entry, true);
					continue;
				}
				if (village == null)
				{
					continue;
				}
				bool ready = (VillageFounding.IsAnchor(village.GetPrefab()) || village.GetBool(VillageRespawn.PopulatedKey) || entry.Returning);
				if (!ready || !village.HasOwner())
				{
					continue;
				}
				// The game leaves a village's owner as it was once its player is far away or has left the server, so having one
				// doesn't mean it's loaded, and a group sent to a player who isn't connected is lost
				long owner = village.GetOwner();
				if ((owner == ZDOMan.GetSessionID()) ? !RunsHere(entry.Destination) : (ZNet.instance.GetPeer(owner) == null))
				{
					continue;
				}
				if (!entry.Foraged)
				{
					NoteTrip(entry, TripForage.Give(entry, out List<string>[] found), now);
					TripFood.Feed(entry, found, now);
					changed = true;
				}
				queue.RemoveAt(i);
				changed = true;
				if (CityAnchor.IsAnchor(village.GetPrefab()) && GoingToJoin(entry))
				{
					// Its places are kept until the city has brought it in
					CityJoining.Sent(village, PartyOf(entry));
				}
				Plugin.Log.LogInfo("Travel: " + entry.Vikings.Count + " vikings " + (entry.OnQuest ? "out on a quest " + (QuestKind)entry.QuestKind + " " : "") + "are due at the village at " + Coords.Of(entry.Destination) + ((entry.Name.Length > 0) ? " (" + entry.Name + ")" : "") + ", " + ((now - entry.Due) / (float)NetTime.Ticks(1f)).ToString("F0") + "s late, after " + (entry.Spent + entry.Remaining).ToString("F0") + "s on the road");
				TestLog.Count("Travel", (entry.OnQuest ? "quest groups due home" : (entry.Returning ? "groups due back at a village started again" : "groups due at a village")));
				ZRoutedRpc.instance.InvokeRoutedRPC(owner, DeliverRpc, TravelHandOvers.Keep(entry, owner), new ZPackage(entry.Encode()));
			}
			if (changed)
			{
				Save();
			}
		}

		/// <summary>
		/// Checks whether the world was planned with a farm at a spot
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it was</returns>
		private static bool IsPlannedFarm(Vector3 spot)
		{
			return(FarmSpawns.PlannedFarms().Exists((Vector3 farm) => Utils.DistanceXZ(farm, spot) <= FarmMatch));
		}

		/// <summary>
		/// Finds a group on the road another village, from the one it found no one in, or a city with no place for it - one
		/// picked at random for the vikings of a disbanded village, or else the one they get to soonest - due there once it
		/// has run the road from there, or trying again after LostRetry when there's none
		/// </summary>
		/// <param name="entry">The group, kept in the queue meanwhile</param>
		/// <param name="full">Whether it's at a city with no place for it</param>
		private static void Reroute(TravelEntry entry, bool full)
		{
			if (!entry.Excluded.Contains(entry.Destination))
			{
				entry.Excluded.Add(entry.Destination);
			}
			entry.Due = long.MaxValue;
			Vector3 from = entry.Destination;
			string found = (full ? "no place in the city" : "no one at the village");
			bool disbanded = (entry.OriginFire != Vector3.zero || entry.FromName.Length > 0);
			TravelPlanner.Goal goal = (disbanded ? TravelPlanner.Goal.Random : TravelPlanner.Goal.Soonest);
			TravelPlanner.PlanHere(from, PartyOf(entry), entry.Excluded, entry.Vikings.Count + " vikings on the road that found " + found, (TravelPlanner.Answer answer) =>
			{
				long now = NetTime.Now();
				if (!answer.Found)
				{
					entry.Due = now + NetTime.Ticks(LostRetry);
					entry.Excluded.Remove(from);
				}
				else
				{
					if (!full)
					{
						entry.Events |= TravelEntry.VillageGoneEvent;
					}
					NoteTrip(entry, null, 0L);
					entry.Destination = answer.Destination;
					entry.Name = answer.Name;
					entry.Restart(TravelJourney.Along(answer.Road, TravelTime.BoatSpeed(SailBiome(entry, answer.Road)), entry.Unteleportable), now, NetTime.Ticks(1f), false);
					Plugin.Log.LogInfo("Travel: " + entry.Vikings.Count + " vikings that found " + found + " at " + Coords.Of(from) + " go on to " + (disbanded ? "a village picked at random" : "the nearest village") + " at " + Coords.Of(answer.Destination) + ", " + answer.Seconds.ToString("F0") + "s away");
					TestLog.Count("Travel", "groups rerouted on the road");
				}
				Save();
			}, goal);
		}

		/// <summary>
		/// Turns a group of a disbanded village around for home, now that they've got where they were going and their
		/// village was started again at its bonfire - due there once they've run the road back, coming to its beds
		/// </summary>
		/// <param name="entry">The group, kept in the queue meanwhile</param>
		/// <param name="anchor">Where the village started again stands</param>
		private static void TurnHome(TravelEntry entry, Vector3 anchor)
		{
			entry.Due = long.MaxValue;
			Vector3 from = entry.Destination;
			TravelPlanner.PlanTo(from, PartyOf(entry), new List<Vector3> { anchor }, entry.Vikings.Count + " vikings turning home", false, (TravelPlanner.Answer answer) =>
			{
				long now = NetTime.Now();
				entry.Events |= TravelEntry.TurnedHomeEvent;
				NoteTrip(entry, null, 0L);
				entry.Returning = true;
				entry.Destination = anchor;
				entry.Excluded.Clear();
				TravelRoad road = TravelPlanner.RoadOf(answer, from, anchor, entry.Hooks);
				entry.Restart(TravelJourney.Along(road, TravelTime.BoatSpeed(SailBiome(entry, road)), entry.Unteleportable), now, NetTime.Ticks(1f), false);
				Plugin.Log.LogInfo("Travel: " + entry.Vikings.Count + " vikings got to the village at " + Coords.Of(from) + " and turn around for home at " + Coords.Of(anchor) + ", started again at their bonfire, " + entry.Remaining.ToString("F0") + "s away");
				TestLog.Count("Travel", "groups turned around for home");
				Save();
			});
		}

		/// <summary>
		/// Notes on each viking of a group what happened on the part of its trip off the road (see TripStory) - the portals
		/// it went through, the boat it sailed in, the biomes it walked through, what it picked and what happened to the
		/// group - and that it got where it was going, when it has
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="foraged">How many things each viking picked on the way, or null</param>
		/// <param name="arrivedAt">When the group got there, in ticks, or 0 when it's still on its way</param>
		private static void NoteTrip(TravelEntry entry, int[] foraged, long arrivedAt)
		{
			int portals = 0;
			string boat = "";
			List<int> biomes = new List<int>();
			if (entry.Journey != null)
			{
				foreach (TravelJourney.Stage stage in entry.Journey.Stages)
				{
					if (stage.Road != null)
					{
						portals += stage.Road.PortalCount();
						if (boat.Length == 0 && stage.Road.Legs.Contains(TravelLeg.Sea))
						{
							boat = TravelTime.BoatName(SailBiome(entry, stage.Road));
						}
					}
				}
				if (WorldGenerator.instance != null)
				{
					entry.Journey.FootLegs(0, (Vector3 middle, float seconds) =>
					{
						int biome = VikingGear.IndexOf(WorldGenerator.instance.GetBiome(middle));
						if (!biomes.Contains(biome))
						{
							biomes.Add(biome);
						}
					});
				}
			}
			for (int i = 0; i < entry.Vikings.Count; i++)
			{
				int picked = ((foraged != null && i < foraged.Length) ? foraged[i] : 0);
				entry.Vikings[i] = TripStory.Edit(entry.Vikings[i], (TripStory story) =>
				{
					story.Portals += portals;
					if (story.Boat.Length == 0)
					{
						story.Boat = boat;
					}
					biomes.ForEach((int biome) => story.AddBiome(biome));
					story.Foraged += picked;
					story.Rerouted |= ((entry.Events & TravelEntry.ReroutedEvent) != 0);
					story.TurnedHome |= ((entry.Events & TravelEntry.TurnedHomeEvent) != 0);
					story.VillageGone |= ((entry.Events & TravelEntry.VillageGoneEvent) != 0);
					if (story.To.Length == 0)
					{
						story.To = entry.Name;
					}
					if (arrivedAt > 0L)
					{
						story.Arrived = true;
					}
				}, arrivedAt);
			}
		}

		/// <summary>
		/// Gets what a group on the road can do on it
		/// </summary>
		/// <param name="entry">The group</param>
		/// <returns>The party</returns>
		private static TravelParty PartyOf(TravelEntry entry)
		{
			TravelParty party = new TravelParty { Easiest = entry.Biome, Hardest = entry.BoatBiome, Unteleportable = entry.Unteleportable, Hooks = entry.Hooks };
			entry.Vikings.ForEach((byte[] snapshot) => party.Count(IsNPC(snapshot)));
			return(party);
		}

		/// <summary>
		/// Checks whether a viking kept on the road is an NPC viking
		/// </summary>
		/// <param name="snapshot">Its values (see VillageDeparted.SnapshotOf)</param>
		/// <returns>True when it is</returns>
		private static bool IsNPC(byte[] snapshot)
		{
			return(VikingCore.IsNPCPrefab(VillageDeparted.PrefabOf(snapshot)));
		}

		/// <summary>
		/// Checks whether a group the server keeps is on its way to join the village it's going to, rather than coming home
		/// to it
		/// </summary>
		/// <param name="entry">The group</param>
		/// <returns>True when it is</returns>
		private static bool GoingToJoin(TravelEntry entry)
		{
			// A quest group sent on to another village as its own was disbanded notes the bonfire it left
			return(!entry.Returning && (!entry.OnQuest || entry.OriginFire != Vector3.zero));
		}

		/// <summary>
		/// Counts on the server the vikings on the road to a village, in the world and out of it, for a city to keep them
		/// places (see CityJoining)
		/// </summary>
		/// <param name="spot">Where the village stands</param>
		/// <returns>The places they take</returns>
		public static CityPlaces OnTheWay(Vector3 spot)
		{
			CityPlaces coming = new CityPlaces();
			foreach (ZDOID id in onRoad)
			{
				ZDO zdo = ZDOMan.instance.GetZDO(id);
				if (zdo != null && OnRoad(zdo) && Utils.DistanceXZ(zdo.GetVec3(DestinationKey, Vector3.zero), spot) <= FarmMatch)
				{
					coming = coming.Plus(CityPlaces.ForOne(VikingCore.IsNPCPrefab(zdo.GetPrefab())));
				}
			}
			foreach (TravelEntry entry in queue)
			{
				if (GoingToJoin(entry) && Utils.DistanceXZ(entry.Destination, spot) <= FarmMatch)
				{
					entry.Vikings.ForEach((byte[] snapshot) => coming = coming.Plus(CityPlaces.ForOne(IsNPC(snapshot))));
				}
			}
			return(coming);
		}

		/// <summary>
		/// Lists on the server where the villages stand that vikings on the road are on their way to join
		/// </summary>
		/// <returns>The spots</returns>
		private static List<Vector3> Destinations()
		{
			HashSet<Vector3> spots = new HashSet<Vector3>();
			foreach (ZDOID id in onRoad)
			{
				ZDO zdo = ZDOMan.instance.GetZDO(id);
				if (zdo != null && OnRoad(zdo))
				{
					spots.Add(zdo.GetVec3(DestinationKey, Vector3.zero));
				}
			}
			foreach (TravelEntry entry in queue)
			{
				if (GoingToJoin(entry))
				{
					spots.Add(entry.Destination);
				}
			}
			return(new List<Vector3>(spots));
		}

		/// <summary>
		/// Takes a group handed to this client to bring into the village it runs
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="number">The hand-over's number (see TravelHandOvers)</param>
		/// <param name="pkg">The group</param>
		private static void OnDeliver(long sender, long number, ZPackage pkg)
		{
			TravelEntry entry = TravelEntry.Decode(pkg.GetArray());
			if (entry != null)
			{
				entry.HandOver = number;
				held.Add(new KeyValuePair<TravelEntry, float>(entry, Time.time));
				VillageRespawn.CheckSoon();
			}
		}

		/// <summary>
		/// Takes back on the server a group a client couldn't bring in, due again at once - its trip is over, so none is
		/// planned for it. Any of its vikings already accounted for are left out (see TravelHandOvers)
		/// </summary>
		/// <param name="sender">The client</param>
		/// <param name="number">The hand-over's number, or 0 from the server's own session</param>
		/// <param name="pkg">The group</param>
		private static void OnHandBack(long sender, long number, ZPackage pkg)
		{
			TravelEntry entry = TravelEntry.Decode(pkg.GetArray());
			if (entry == null)
			{
				return;
			}
			TravelHandOvers.TakeBack(sender, number, entry);
			if (entry.Vikings.Count > 0)
			{
				TakeIn(entry, false);
			}
		}

		/// <summary>
		/// Takes a group setting out onto the road on the server, planning its trip when it's out on a quest
		/// </summary>
		/// <param name="sender">The client that handed it over</param>
		/// <param name="pkg">The group</param>
		private static void OnQueue(long sender, ZPackage pkg)
		{
			TravelEntry entry = TravelEntry.Decode(pkg.GetArray());
			if (entry != null)
			{
				TakeIn(entry, true);
			}
		}

		/// <summary>
		/// Adds a group to the ones the server keeps - a viking leaving on a quest joining the others of its quest that
		/// left before it, so they come back together
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="settingOut">Whether it's just setting out, so a quest's trip is planned (see UpdatePlans), rather
		/// than handed back once it was due</param>
		private static void TakeIn(TravelEntry entry, bool settingOut)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			TravelEntry group = (entry.OnQuest ? queue.Find((TravelEntry other) => other.QuestId == entry.QuestId) : null);
			if (group != null)
			{
				// One just leaving comes with how the quest goes as the village planned it, so it's changed for the trip the
				// group makes, as it was for the others
				group.Vikings.AddRange(settingOut ? entry.Vikings.ConvertAll((byte[] snapshot) => VillageQuests.WithTrip(snapshot, group.QuestShare, group.QuestStayed)) : entry.Vikings);
				group.QuestMembers = Mathf.Max(group.QuestMembers, entry.QuestMembers);
				// The party moves at the pace of its slowest, so its hooks count only when all of them have one
				group.Hooks &= entry.Hooks;
				// A group whose trip is planned is due when its trip is over, not when the village guessed
				if (group.Journey == null)
				{
					group.Due = System.Math.Max(group.Due, entry.Due);
				}
			}
			else
			{
				queue.Add(entry);
				if (settingOut && entry.OnQuestRoad && entry.Journey == null)
				{
					entry.PlanBy = Time.time + PlanWait;
				}
			}
			Save();
		}

		/// <summary>
		/// Plans the trips of the groups out on a quest waiting for it, on the server - once each, for the whole group as
		/// the last of its vikings joins it, or for those who left within PlanWait of the first
		/// </summary>
		private static void UpdatePlans()
		{
			long now = NetTime.Now();
			foreach (TravelEntry entry in queue.FindAll((TravelEntry other) => other.PlansNow(Time.time)))
			{
				entry.PlanBy = -1f;
				if (!entry.NeedsPlan(now))
				{
					continue;
				}
				if (!entry.Complete())
				{
					Plugin.Log.LogInfo("Travel: the quest " + (QuestKind)entry.QuestKind + " from the village at " + Coords.Of(entry.Destination) + " has its trip planned with " + entry.Vikings.Count + " of its " + entry.QuestMembers + " vikings on the road");
					TestLog.Count("Travel", "quest trips planned before all had left");
				}
				PlanQuest(entry);
			}
		}

		/// <summary>
		/// Plans the trip of a group out on a quest, on the server - the road from where they left (see
		/// TravelEntry.QuestRoadStart), the village's edge or the far shore of a sea they sailed across with a player
		/// riding along, so the sea they already crossed isn't counted again, to whichever place the quest could go they
		/// get to soonest (see QuestTargets), the work there, for a quest that goes on to a second place (see
		/// QuestTargets.SecondStops) the road on to whichever of those they get to soonest and the work split between the
		/// two, and the road home, without the portals that won't take what they bring back - due back once it's done,
		/// rather than when the village guessed as it sent them, which it's told (see OnQuestDue). A trip that can't be
		/// planned leaves the group due when the village guessed, and one that can't reach its second place stays at the
		/// first. A quest that only flies (see QuestFlight.OnlyFlies) has a flight there and back in place of the roads
		/// </summary>
		/// <param name="entry">The group, kept in the queue meanwhile</param>
		private static void PlanQuest(TravelEntry entry)
		{
			QuestKind kind = (QuestKind)entry.QuestKind;
			Vector3 home = entry.Destination;
			QuestPlaces places = QuestTargets.FindAll(kind, entry.QuestItem, home, entry.Biome);
			if (places.Spots.Count == 0)
			{
				return;
			}
			string label = "the quest " + kind + " from the village at " + Coords.Of(home) + ((entry.QuestStart != Vector3.zero) ? ", leaving from " + Coords.Of(entry.QuestStart) : "");
			TravelParty outward = PartyOf(entry);
			outward.Unteleportable = false;
			if (QuestFlight.OnlyFlies(kind))
			{
				Vector3 target = QuestFlight.Plan(entry.QuestRoadStart, places.Spots, null).Target;
				SetQuestTrip(entry, label, outward, PartyOf(entry), QuestFlight.Fly(entry.QuestRoadStart, target), null, QuestFlight.Fly(target, entry.From));
				return;
			}
			TravelPlanner.PlanTo(entry.QuestRoadStart, outward, places.Spots, label, true, (TravelPlanner.Answer there) =>
			{
				if (!there.Found)
				{
					return;
				}
				places.NoteFound(label + (string.IsNullOrEmpty(entry.QuestItem) ? "" : " for " + entry.QuestItem), there, true);
				List<Vector3> onward = QuestTargets.SecondStops(kind, entry.QuestItem, home, there.Destination);
				if (onward.Count == 0)
				{
					PlanQuestHome(entry, label, outward, there, null);
					return;
				}
				TravelPlanner.PlanTo(there.Destination, outward, onward, label + " going on", true, (TravelPlanner.Answer next) =>
				{
					PlanQuestHome(entry, label, outward, there, (next.Found ? next : null));
				});
			});
		}

		/// <summary>
		/// Plans the rest of a quest's trip on the server, once the road there is known (see PlanQuest) - the road home
		/// from the last place it goes to, and the trip itself (see SetQuestTrip)
		/// </summary>
		/// <param name="entry">The group, kept in the queue meanwhile</param>
		/// <param name="label">What the trip is, for the log</param>
		/// <param name="outward">What the group can do on the road there</param>
		/// <param name="there">The road to the first place</param>
		/// <param name="next">The road on to the second place, or null for a quest that goes to one</param>
		private static void PlanQuestHome(TravelEntry entry, string label, TravelParty outward, TravelPlanner.Answer there, TravelPlanner.Answer next)
		{
			Vector3 last = ((next != null) ? next.Destination : there.Destination);
			TravelParty homeward = PartyOf(entry);
			homeward.Unteleportable = !TravelPlanner.Teleportable(entry.QuestItem);
			TravelPlanner.PlanTo(last, homeward, new List<Vector3> { entry.From }, label + " coming home", true, (TravelPlanner.Answer back) =>
			{
				if (back.Found && entry.Journey == null && queue.Contains(entry))
				{
					SetQuestTrip(entry, label, outward, homeward, there, next, back);
				}
			});
		}

		/// <summary>
		/// Starts a group's trip on the server once its roads or flight are known, with the work at each place, split evenly
		/// between two, and tells the village when it's due. One that has to be home by night works less when it left too
		/// late for all of it (see FitWork), or stays out until morning (see StayOutAtNight)
		/// </summary>
		/// <param name="entry">The group, in the queue with no trip yet</param>
		/// <param name="label">What the trip is, for the log</param>
		/// <param name="outward">What the group can do on the road there</param>
		/// <param name="homeward">What the group can do on the road home</param>
		/// <param name="there">The road to the first place</param>
		/// <param name="next">The road on to the second place, or null for a quest that goes to one</param>
		/// <param name="back">The road home</param>
		private static void SetQuestTrip(TravelEntry entry, string label, TravelParty outward, TravelParty homeward, TravelPlanner.Answer there, TravelPlanner.Answer next, TravelPlanner.Answer back)
		{
			TravelJourney journey = QuestTrip(entry, outward, homeward, there, next, back);
			if (FitWork(entry, label, journey.TotalSeconds() - entry.QuestActive))
			{
				journey = QuestTrip(entry, outward, homeward, there, next, back);
			}
			StayOutAtNight(entry, label, journey, entry.Unloaded);
			long guessed = entry.Due;
			entry.Restart(journey, entry.Unloaded, NetTime.Ticks(1f), true);
			string onTo = ((next != null) ? " and on to " + Coords.Of(next.Destination) + ", " + next.Seconds.ToString("F0") + "s by " + TravelPlanner.DescribeRoad(next.Road) : "");
			Plugin.Log.LogInfo("Travel: " + label + " goes to " + Coords.Of(there.Destination) + ", " + there.Seconds.ToString("F0") + "s there by " + TravelPlanner.DescribeRoad(there.Road) + onTo + ", " + entry.QuestActive.ToString("F0") + "s of work and " + back.Seconds.ToString("F0") + "s back by " + TravelPlanner.DescribeRoad(back.Road) + " - due " + ((entry.Due - guessed) / (float)NetTime.Ticks(1f)).ToString("+0;-0") + "s from the village's guess");
			TestLog.Count("Travel", "quest trips planned");
			NoteQuestDue(entry);
			Save();
		}

		/// <summary>
		/// Makes the trip of a group out on a quest from its roads and its work (see PlanQuestHome)
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="outward">What the group can do on the road there</param>
		/// <param name="homeward">What the group can do on the road home</param>
		/// <param name="there">The road to the first place</param>
		/// <param name="next">The road on to the second place, or null for a quest that goes to one</param>
		/// <param name="back">The road home</param>
		/// <returns>The trip</returns>
		private static TravelJourney QuestTrip(TravelEntry entry, TravelParty outward, TravelParty homeward, TravelPlanner.Answer there, TravelPlanner.Answer next, TravelPlanner.Answer back)
		{
			TravelJourney journey = new TravelJourney { BoatSpeed = TravelTime.BoatSpeed(entry.BoatBiome) };
			// Moder's power gets them along the roads as much faster as the village worked out, and the cart slows them on
			// the way home
			journey.AddRoad(there.Road, outward.Unteleportable, false, entry.QuestPaceThere);
			if (next != null)
			{
				journey.AddStay(entry.QuestActive * 0.5f);
				journey.AddRoad(next.Road, outward.Unteleportable, false, entry.QuestPaceThere);
				journey.AddStay(entry.QuestActive * 0.5f);
			}
			else
			{
				journey.AddStay(entry.QuestActive);
			}
			journey.AddRoad(back.Road, homeward.Unteleportable, true, entry.QuestPaceBack);
			return(journey);
		}

		/// <summary>
		/// Has a group on a quest that has to be home by night work only as long as the daylight left as it set out allows
		/// once its road is taken off (see QuestRules.WorkOnRoad), and each of its vikings bring back only what it had time
		/// for (see VillageQuests.WithTrip) - or all its work when that would be too little, as it then stays out until
		/// morning (see StayOutAtNight)
		/// </summary>
		/// <param name="entry">The group, its trip not started yet</param>
		/// <param name="label">What the trip is, for the log</param>
		/// <param name="road">How long the road there and back takes, in seconds</param>
		/// <returns>True when it works for less time</returns>
		private static bool FitWork(TravelEntry entry, string label, float road)
		{
			if (!entry.QuestByNight || EnvMan.instance == null)
			{
				return(false);
			}
			QuestKind kind = (QuestKind)entry.QuestKind;
			float active = entry.QuestActive;
			float work = QuestRules.WorkOnRoad(kind, active, entry.Unloaded / (double)NetTime.Ticks(1f), road, EnvMan.instance.m_dayLengthSec);
			if (work <= 0f || work >= active)
			{
				return(false);
			}
			entry.QuestActive = work;
			entry.QuestShare = QuestRules.WorkShare(kind, active, work);
			entry.Vikings = entry.Vikings.ConvertAll((byte[] snapshot) => VillageQuests.WithTrip(snapshot, entry.QuestShare, 0f));
			Plugin.Log.LogInfo("Travel: " + label + " works " + work.ToString("F0") + "s rather than " + active.ToString("F0") + "s to be home before night, bringing back " + (entry.QuestShare * 100f).ToString("F0") + "% of what it would have");
			TestLog.Count("Travel", "quests working less to be home before night");
			return(true);
		}

		/// <summary>
		/// Has a group on a quest that has to be home by night stay out until morning when its trip would bring it home in
		/// the dark, where a city's gates are shut and enemies are about (see QuestRules.UntilMorning)
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="label">What the trip is, for the log</param>
		/// <param name="journey">Its trip, given the stay</param>
		/// <param name="from">When the trip starts, in ZNet time ticks</param>
		private static void StayOutAtNight(TravelEntry entry, string label, TravelJourney journey, long from)
		{
			if (!entry.QuestByNight || EnvMan.instance == null)
			{
				return;
			}
			float stay = QuestRules.UntilMorning(from / (double)NetTime.Ticks(1f) + journey.TotalSeconds(), EnvMan.instance.m_dayLengthSec);
			if (stay <= 0f)
			{
				return;
			}
			journey.StayOut(stay);
			entry.QuestStayed += stay;
			entry.Vikings = entry.Vikings.ConvertAll((byte[] snapshot) => VillageQuests.WithTrip(snapshot, 1f, stay));
			Plugin.Log.LogInfo("Travel: " + label + " stays out " + stay.ToString("F0") + "s longer, until morning, rather than come home at night");
			TestLog.Count("Travel", "quests staying out until morning");
		}

		/// <summary>
		/// Tells every client when a group out on a quest is now due back at its village, for the one running the village
		/// to note on its quest (see VillageQuests.DueChanged)
		/// </summary>
		/// <param name="entry">The group</param>
		private static void NoteQuestDue(TravelEntry entry)
		{
			if (entry.OnQuest && !entry.Returning)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, QuestDueRpc, entry.Destination, entry.QuestId, entry.Due);
			}
		}

		/// <summary>
		/// Notes on a village this client runs when its quest is now due back, as the server worked it out
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="farm">Where the village stands</param>
		/// <param name="questId">The quest's ID</param>
		/// <param name="due">When it's due back, in ZNet time ticks</param>
		private static void OnQuestDue(long sender, Vector3 farm, string questId, long due)
		{
			VillageQuests.DueChanged(farm, questId, due);
		}

		/// <summary>
		/// Asks the server which of a quest's vikings no longer in the village left on it, rather than died, for
		/// VillageQuests.NoteGone
		/// </summary>
		/// <param name="farm">Where the village stands</param>
		/// <param name="questId">The quest's ID</param>
		/// <param name="missing">The GUIDs of the vikings no longer in the village</param>
		public static void AskQuestGone(Vector3 farm, string questId, List<string> missing)
		{
			ZPackage pkg = new ZPackage();
			WriteStrings(pkg, missing);
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), QuestAskGoneRpc, farm, questId, pkg);
		}

		/// <summary>
		/// Answers on the server which of some of a quest's vikings are in the group it keeps or handed over, which are lost,
		/// being neither there nor anywhere in the world, and which are out on the quest's boats (see
		/// QuestRules.SortMissing) - not while it hasn't read the groups it keeps yet. It looks by the village first, where
		/// one can stand without being loaded for the client asking, and through the whole world only for one it doesn't
		/// find there, as a player riding along can take a boat any distance
		/// </summary>
		/// <param name="sender">The client asking</param>
		/// <param name="farm">Where the village stands</param>
		/// <param name="questId">The quest's ID</param>
		/// <param name="pkg">The vikings' GUIDs</param>
		private static void OnQuestAskGone(long sender, Vector3 farm, string questId, ZPackage pkg)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || record == null)
			{
				return;
			}
			TravelEntry group = queue.Find((TravelEntry entry) => entry.QuestId == questId);
			HashSet<string> left = ((group != null) ? new HashSet<string>(group.Vikings.ConvertAll(VikingIdentity.OfSnapshot)) : new HashSet<string>());
			left.UnionWith(TravelHandOvers.OwedOnQuest(questId));
			left.UnionWith(HeldOnQuest(questId));
			List<string> asked = ReadStrings(pkg);
			List<ZDO> near = new List<ZDO>();
			VillageRespawn.ZdosNear(farm, QuestAskReach, near);
			Dictionary<string, bool> alive = AliveOnQuest(near, asked, questId);
			if (asked.Exists((string member) => !left.Contains(member) && !alive.ContainsKey(member)))
			{
				alive = AliveOnQuest(ZDOMan.instance.m_objectsByID.Values, asked, questId);
			}
			QuestRules.Missing missing = QuestRules.SortMissing(asked, left, alive);
			ZPackage answer = new ZPackage();
			WriteStrings(answer, missing.Gone);
			WriteStrings(answer, missing.Lost);
			WriteStrings(answer, missing.Sailing);
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, QuestGoneRpc, farm, questId, answer);
		}

		/// <summary>
		/// Finds some of a quest's vikings among the world's ZDOs, and whether each is riding out on the quest - on its
		/// boats, or walking off past the sea
		/// </summary>
		/// <param name="zdos">The ZDOs to look through</param>
		/// <param name="asked">The vikings' GUIDs</param>
		/// <param name="questId">The quest's ID</param>
		/// <returns>Whether each one found is riding out, by its GUID</returns>
		private static Dictionary<string, bool> AliveOnQuest(IEnumerable<ZDO> zdos, List<string> asked, string questId)
		{
			Dictionary<string, bool> alive = new Dictionary<string, bool>();
			foreach (ZDO zdo in TravelHandOvers.VikingsAmong(zdos))
			{
				string member = VikingIdentity.Get(zdo);
				if (asked.Contains(member))
				{
					QuestRide ride = (VillageLife.RidingOutOnQuest(zdo) ? QuestRide.Decode(zdo.GetByteArray(VillageLife.QuestRideKey)) : null);
					alive[member] = (ride != null && ride.Record.Id == questId);
				}
			}
			return(alive);
		}

		/// <summary>
		/// Lists the GUIDs of a quest's vikings in the groups handed to this client to bring home
		/// </summary>
		/// <param name="questId">The quest's ID</param>
		/// <returns>The GUIDs</returns>
		private static List<string> HeldOnQuest(string questId)
		{
			List<string> here = new List<string>();
			foreach (KeyValuePair<TravelEntry, float> group in held)
			{
				if (group.Key.QuestId == questId)
				{
					here.AddRange(group.Key.Vikings.ConvertAll(VikingIdentity.OfSnapshot));
				}
			}
			return(here);
		}

		/// <summary>
		/// Passes on the server's answer to AskQuestGone, counting those in a group handed to this client to bring home
		/// as gone too
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="farm">Where the village stands</param>
		/// <param name="questId">The quest's ID</param>
		/// <param name="pkg">The GUIDs of the vikings on its road, of those nowhere in the world, and of those out on its
		/// boats</param>
		private static void OnQuestGone(long sender, Vector3 farm, string questId, ZPackage pkg)
		{
			List<string> gone = ReadStrings(pkg);
			List<string> lost = ReadStrings(pkg);
			List<string> sailing = ReadStrings(pkg);
			List<string> here = HeldOnQuest(questId);
			gone.AddRange(lost.FindAll(here.Contains));
			lost.RemoveAll(here.Contains);
			VillageQuests.NoteGone(farm, questId, gone, lost, sailing);
		}

		/// <summary>
		/// Tells the server some of a quest's vikings never go on it, so those who left don't wait for them or remember
		/// them as companions
		/// </summary>
		/// <param name="questId">The quest's ID</param>
		/// <param name="names">Their names, "" for one without</param>
		public static void QuestStayed(string questId, List<string> names)
		{
			ZPackage pkg = new ZPackage();
			WriteStrings(pkg, names);
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), QuestStayedRpc, questId, pkg);
		}

		/// <summary>
		/// Takes vikings that never go on a quest off the group the server keeps for it (see QuestStayed)
		/// </summary>
		/// <param name="sender">The client running their village</param>
		/// <param name="questId">The quest's ID</param>
		/// <param name="pkg">Their names</param>
		private static void OnQuestStayed(long sender, string questId, ZPackage pkg)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			TravelEntry group = queue.Find((TravelEntry entry) => entry.QuestId == questId);
			if (group == null)
			{
				return;
			}
			List<string> names = ReadStrings(pkg);
			group.QuestMembers = Mathf.Max(group.Vikings.Count, group.QuestMembers - names.Count);
			group.Vikings = group.Vikings.ConvertAll((byte[] snapshot) => VillageQuests.WithoutCompanions(snapshot, names));
			Save();
		}

		/// <summary>
		/// Writes a list of strings to a package
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <param name="strings">The strings</param>
		private static void WriteStrings(ZPackage pkg, List<string> strings)
		{
			pkg.Write(strings.Count);
			foreach (string text in strings)
			{
				pkg.Write(text);
			}
		}

		/// <summary>
		/// Reads a list of strings from a package
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <returns>The strings</returns>
		private static List<string> ReadStrings(ZPackage pkg)
		{
			List<string> strings = new List<string>();
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				strings.Add(pkg.ReadString());
			}
			return(strings);
		}

		/// <summary>
		/// Describes the groups the server keeps on the road and its road searches, a line each, for the test run's
		/// snapshot - nothing on a client, which keeps none
		/// </summary>
		/// <returns>The lines</returns>
		public static List<string> DescribeQueue()
		{
			List<string> lines = new List<string>();
			if (ZNet.instance == null || !ZNet.instance.IsServer() || record == null)
			{
				return(lines);
			}
			long now = NetTime.Now();
			float tick = NetTime.Ticks(1f);
			foreach (TravelEntry entry in queue)
			{
				string what = (entry.OnQuest ? "out on a quest " + (QuestKind)entry.QuestKind : (entry.Returning ? "coming back to a village started again" : "on the road"));
				string due = ((entry.Due == long.MaxValue) ? "looking for another village" : ((entry.Due > now) ? "due in " + ((entry.Due - now) / tick).ToString("F0") + "s" : "due " + ((now - entry.Due) / tick).ToString("F0") + "s ago"));
				string where = "";
				if (entry.Journey != null && entry.Due != long.MaxValue)
				{
					TravelJourney.Place place = entry.Journey.At(entry.Elapsed(now, tick), entry.From);
					where = ", at about " + Coords.Of(place.Position) + ((place.Stage < entry.Journey.Stages.Count) ? " on stage " + (place.Stage + 1) + " of " + entry.Journey.Stages.Count + " (" + ((entry.Journey.Stages[place.Stage].Road == null) ? VillageArrivals.Doing(entry, place) : place.Leg.ToString().ToLowerInvariant()) + ")" : "");
				}
				lines.Add(entry.Vikings.Count + " vikings " + what + " to " + Coords.Of(entry.Destination) + ((entry.Name.Length > 0) ? " (" + entry.Name + ")" : "") + ", " + due + where + ", " + PartyOf(entry).Describe() + ((entry.FromName.Length > 0) ? ", from " + entry.FromName : "") + ((entry.OriginFire != Vector3.zero) ? ", left the bonfire at " + Coords.Of(entry.OriginFire) : "") + ((entry.Excluded.Count > 0) ? ", " + entry.Excluded.Count + " villages found empty" : "") + (replanning.Contains(entry) ? ", planning its road again" : ""));
			}
			string searching = TravelPlanner.DescribeSearches();
			if (searching.Length > 0)
			{
				lines.Add(searching);
			}
			return(lines);
		}

		/// <summary>
		/// Lists the groups on their way to a village, on the server - those it keeps out of the world, and those walking
		/// the road in the world that its last full look through the world found - each with what brings it, where it is
		/// and when it's due
		/// </summary>
		/// <param name="farm">Where the village stands - its farm's planned spot or its anchor</param>
		/// <returns>The groups</returns>
		internal static List<VillageArrivals.Arrival> ArrivalsAt(Vector3 farm)
		{
			List<VillageArrivals.Arrival> arrivals = new List<VillageArrivals.Arrival>();
			long now = NetTime.Now();
			double tick = NetTime.Ticks(1f);
			foreach (TravelEntry entry in queue)
			{
				if (Utils.DistanceXZ(entry.Destination, farm) <= FarmMatch)
				{
					arrivals.Add(VillageArrivals.FromEntry(entry, VillageArrivals.Where(entry, now, tick)));
				}
			}
			foreach (List<ZDO> members in RoadGroups((ZDO zdo) => Utils.DistanceXZ(zdo.GetVec3(DestinationKey, Vector3.zero), farm) <= FarmMatch))
			{
				arrivals.Add(InWorld(members, now));
			}
			return(arrivals);
		}

		/// <summary>
		/// Groups the vikings walking the road in the world that the server's last full look through the world found, by
		/// the group each set out in
		/// </summary>
		/// <param name="keep">Which of them to take</param>
		/// <returns>The groups' vikings</returns>
		private static List<List<ZDO>> RoadGroups(System.Func<ZDO, bool> keep)
		{
			Dictionary<string, List<ZDO>> groups = new Dictionary<string, List<ZDO>>();
			foreach (ZDOID id in onRoad)
			{
				ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(id) : null);
				if (zdo == null || !OnRoad(zdo) || !keep(zdo))
				{
					continue;
				}
				string group = zdo.GetString(GroupKey, "");
				if (group.Length == 0)
				{
					group = id.ToString();
				}
				if (!groups.TryGetValue(group, out List<ZDO> members))
				{
					members = new List<ZDO>();
					groups[group] = members;
				}
				members.Add(zdo);
			}
			return(new List<List<ZDO>>(groups.Values));
		}

		/// <summary>
		/// Lists where every group on the road or out on a quest is now, on the server, each with who they are and what
		/// they're doing, for the debug pins on the map (see TravelMapPins) - those it keeps out of the world, where they
		/// are along their trip, and those walking the road in the world that its last full look through the world found,
		/// where the first of them stands. Nothing on a client, which keeps none
		/// </summary>
		/// <returns>The groups' spots</returns>
		internal static List<TravelMapPins.Spot> MapSpots()
		{
			List<TravelMapPins.Spot> spots = new List<TravelMapPins.Spot>();
			if (ZNet.instance == null || !ZNet.instance.IsServer() || record == null)
			{
				return(spots);
			}
			long now = NetTime.Now();
			double tick = NetTime.Ticks(1f);
			foreach (TravelEntry entry in queue)
			{
				Vector3 position = entry.From;
				string doing = ((entry.Due == long.MaxValue) ? "looking for a village to go to" : "out of the world");
				if (entry.Journey != null && entry.Journey.Stages.Count > 0 && entry.Due != long.MaxValue)
				{
					TravelJourney.Place place = entry.Journey.At(entry.Elapsed(now, tick), entry.From);
					position = place.Position;
					doing = VillageArrivals.Doing(entry, place);
				}
				spots.Add(new TravelMapPins.Spot { Position = position, Label = TravelMapPins.Label(VillageArrivals.FromEntry(entry, doing)) });
			}
			foreach (List<ZDO> members in RoadGroups((ZDO zdo) => true))
			{
				VillageArrivals.Arrival arrival = new VillageArrivals.Arrival { Count = members.Count, What = VillageArrivals.OnTheRoad(members[0].GetString(FromNameKey, "")), Where = "in the world" };
				foreach (ZDO zdo in members)
				{
					string name = VikingNames.Get(zdo);
					if (name.Length > 0)
					{
						arrival.Names.Add(name);
					}
				}
				spots.Add(new TravelMapPins.Spot { Position = members[0].GetPosition(), Label = TravelMapPins.Label(arrival) });
			}
			return(spots);
		}

		/// <summary>
		/// Describes a group walking the road to a village in the world - due once the farthest behind of them has covered
		/// the rest of its road, on foot, by sea in the boat it sails (see SailBiome) and through portals, the same as when
		/// the group is taken off the road (see Pack)
		/// </summary>
		/// <param name="members">The group's vikings</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <returns>The group</returns>
		private static VillageArrivals.Arrival InWorld(List<ZDO> members, long now)
		{
			int boatBiome = 0;
			foreach (ZDO zdo in members)
			{
				boatBiome = TravelTime.BetterBoat(boatBiome, BoatBiome(zdo));
			}
			float boat = TravelTime.BoatSpeed(SailBiome(members, boatBiome));
			VillageArrivals.Arrival arrival = new VillageArrivals.Arrival { Count = members.Count, What = VillageArrivals.OnTheRoad(members[0].GetString(FromNameKey, "")) };
			float left = -1f;
			foreach (ZDO zdo in members)
			{
				TravelRoad road = TravelRoad.Decode(zdo.GetByteArray(RouteKey));
				int leg = zdo.GetInt(LegKey, 1);
				Vector3 position = zdo.GetPosition();
				float seconds = road.Seconds(leg, position, boat);
				if (seconds > left)
				{
					left = seconds;
					string leaving = (zdo.GetBool(SailingKey) ? ", setting sail" : (zdo.GetBool(PortalKey) ? ", stepping into a portal" : ""));
					arrival.Where = "in the world at " + Coords.Of(position) + ", " + VillageArrivals.Leg(road.LegTo(leg)) + ", " + road.Meters(leg, position).ToString("F0") + "m to go" + leaving;
				}
				string name = VikingNames.Get(zdo);
				if (name.Length > 0)
				{
					arrival.Names.Add(name);
				}
			}
			arrival.Due = now + NetTime.Ticks(Mathf.Max(0f, left));
			return(arrival);
		}

		/// <summary>
		/// Lists the groups the server has handed to this client to bring into a village, which it hasn't brought in yet,
		/// each with why it still waits once it has been tried
		/// </summary>
		/// <param name="farm">Where the village stands - its farm's planned spot or its anchor</param>
		/// <returns>The groups</returns>
		internal static List<VillageArrivals.Arrival> HeldAt(Vector3 farm)
		{
			List<VillageArrivals.Arrival> arrivals = new List<VillageArrivals.Arrival>();
			foreach (KeyValuePair<TravelEntry, float> pair in held)
			{
				if (Utils.DistanceXZ(pair.Key.Destination, farm) <= FarmMatch)
				{
					string where = "handed to this client to bring in";
					if (heldWhy.TryGetValue(pair.Key, out string why) && why.Length > 0)
					{
						where += ", still waiting - " + why;
					}
					arrivals.Add(VillageArrivals.FromEntry(pair.Key, where));
				}
			}
			return(arrivals);
		}

		/// <summary>
		/// Makes the vikings out on a quest due back now, on the server, for the vv_quest command
		/// </summary>
		/// <param name="questId">The quest's ID</param>
		/// <returns>How many vikings are due back</returns>
		public static int DueNow(string questId)
		{
			if (record == null)
			{
				Load();
			}
			int count = 0;
			long now = NetTime.Now();
			foreach (TravelEntry entry in queue)
			{
				if (entry.QuestId == questId)
				{
					entry.Due = now;
					entry.QuestDue = now;
					count += entry.Vikings.Count;
				}
			}
			if (count > 0)
			{
				Save();
			}
			return(count);
		}

		/// <summary>
		/// Tells the server a village was disbanded, so the vikings out on its quest come back to the village its vikings
		/// went to instead, later by the road from it there (see OnQuestsDisbanded)
		/// </summary>
		/// <param name="farm">Where the village stood - its farm's spot or its anchor</param>
		/// <param name="fire">Where its bonfire stands, which a village started again there calls them back by</param>
		/// <param name="answer">The village its vikings went to, not found when there's none</param>
		public static void QuestsDisbanded(Vector3 farm, Vector3 fire, TravelPlanner.Answer answer)
		{
			if (ZRoutedRpc.instance == null)
			{
				return;
			}
			ZPackage pkg = new ZPackage();
			pkg.Write(farm);
			pkg.Write(fire);
			answer.Write(pkg);
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), QuestsDisbandedRpc, pkg);
		}

		/// <summary>
		/// Sends the vikings out on a disbanded village's quests on to the village its vikings went to - due there as much
		/// later as the road from the disbanded village takes - noting its bonfire on them, so a village started there
		/// again calls them back. With no village found, they come back to the one disbanded, and find another then
		/// (see Deliver)
		/// </summary>
		/// <param name="sender">The client that disbanded it</param>
		/// <param name="pkg">Where the village stood, where its bonfire stands, and the village its vikings went to</param>
		private static void OnQuestsDisbanded(long sender, ZPackage pkg)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			Vector3 farm = pkg.ReadVector3();
			Vector3 fire = pkg.ReadVector3();
			TravelPlanner.Answer answer = TravelPlanner.Answer.Read(pkg);
			long now = NetTime.Now();
			int count = 0;
			foreach (TravelEntry entry in queue)
			{
				if (!entry.OnQuest || entry.Returning || Utils.DistanceXZ(entry.Destination, farm) > FarmMatch)
				{
					continue;
				}
				entry.OriginFire = fire;
				if (answer.Found)
				{
					entry.Destination = answer.Destination;
					entry.Name = answer.Name;
					entry.From = ((answer.Road.Count > 0) ? answer.Road.Approach() : entry.From);
					if (entry.Journey != null && entry.Due != long.MaxValue)
					{
						// The road on from the disbanded village follows the road home to it
						entry.Journey.AddRoad(answer.Road, entry.Unteleportable, true);
						entry.Remaining = entry.Journey.TotalSeconds();
						entry.Due = entry.Unloaded + NetTime.Ticks(entry.Remaining);
					}
					else
					{
						entry.Due = System.Math.Max(entry.Due, now) + NetTime.Ticks(answer.Seconds);
					}
				}
				count += entry.Vikings.Count;
			}
			if (count > 0)
			{
				Save();
				Plugin.Log.LogInfo("Travel: " + count + " vikings out on a quest of the village disbanded at " + Coords.Of(fire) + (answer.Found ? " go on to the village at " + Coords.Of(answer.Destination) + " instead, " + answer.Seconds.ToString("F0") + "s later" : " have no village to go to yet"));
			}
		}

		/// <summary>
		/// Counts on the server the groups on the road that left the village disbanded at a bonfire, now that a village
		/// was started there - they go on to where they were going and turn around for home once they get there (see
		/// Deliver and TurnHome) - and tells the client that started it how many, and roughly when the last are due back,
		/// as though the road back takes as long as the road there
		/// </summary>
		/// <param name="sender">The client that started the village</param>
		/// <param name="fire">Where the bonfire stands</param>
		/// <param name="anchor">Where the new village's anchor stands</param>
		private static void OnRecall(long sender, Vector3 fire, Vector3 anchor)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			long now = NetTime.Now();
			int count = 0;
			long latest = 0L;
			foreach (TravelEntry entry in queue)
			{
				if (entry.Returning || entry.OriginFire == Vector3.zero || Utils.DistanceXZ(entry.OriginFire, fire) > 1f)
				{
					continue;
				}
				long there = ((entry.Due == long.MaxValue) ? now : System.Math.Max(now, entry.Due));
				count += entry.Vikings.Count;
				latest = System.Math.Max(latest, there + NetTime.Ticks(entry.Spent + entry.Remaining));
			}
			if (count > 0)
			{
				Plugin.Log.LogInfo("Travel: " + count + " vikings on the road that left the village started again at " + Coords.Of(fire) + " turn around for home once they get where they're going");
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, RecalledRpc, count, latest);
		}

		/// <summary>
		/// Tells the local player how many vikings on the road were called back to the village they started, and roughly
		/// when they're due back
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="count">How many</param>
		/// <param name="due">When the last are due, in ZNet time ticks</param>
		private static void OnRecalled(long sender, int count, long due)
		{
			if (count <= 0 || Player.m_localPlayer == null || EnvMan.instance == null)
			{
				return;
			}
			double now = ZNet.instance.GetTimeSeconds();
			double at = now + (due - NetTime.Now()) / (double)NetTime.Ticks(1f);
			Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, RecalledMessage(count, TravelTime.Phrase(now, at, EnvMan.instance.m_dayLengthSec)));
		}

		/// <summary>
		/// Says how many vikings on the road were called back and roughly when they're due
		/// </summary>
		/// <param name="count">How many</param>
		/// <param name="when">When, like "tomorrow" (see TravelTime.Phrase), or "now"</param>
		/// <returns>The message</returns>
		internal static string RecalledMessage(int count, string when)
		{
			string who = ((count == 1) ? "1 Viking is" : count + " Vikings are");
			if (when == "now")
			{
				return(who + " coming back now");
			}
			return(who + " on the way back - expect them " + when);
		}
	}
}
