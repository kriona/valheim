using System.Collections.Generic;
using System.Text;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The quests a village sends its vikings on, out of every player's sight, for what it can't get at home - picked
	/// by the client that runs the village and noted on its ZDO (see QuestRecord), so it carries on wherever the village
	/// is run from
	/// </summary>
	/// <remarks>
	/// A quest is picked from the village's goal (see VillageLife.CurrentGoalStep) when its next step is a quest the
	/// village can go on, with the vikings it can spare. Picked too late in the day, it waits for the morning. As it
	/// sets out, its vikings get what they take and leave the village (see VillageLife.QuestLeaveJob), each taken out of
	/// the world as it goes and handed to the server, which keeps them on the road (see VillageTravel) until they're due
	/// back, when they come in from where they left, carrying what they found. While they're gone, the village counts
	/// them as its own, so none come in their place (see AwayCount). A village that can't get out - walled in, or ringed
	/// by water - sends them from the spot nearest its edge they can reach, and they come back there (see Trapped)
	/// </remarks>
	internal static class VillageQuests
	{
		/// <summary>
		/// On a village's ZDO, its quest (see QuestRecord), and when its last quest came back, in ZNet time ticks
		/// </summary>
		public static readonly int QuestKey = "kriona.VikingVillages.villageQuest".GetStableHashCode();
		public static readonly int LastQuestKey = "kriona.VikingVillages.villageLastQuest".GetStableHashCode();

		/// <summary>
		/// On a PC viking, the quest it set out on, that it was taken out of the world for it - so one that comes
		/// back knows it's back - the village it set out from and the house there it calls home, which it's brought back
		/// to, and whether it comes home out of the portal there it left through (see QuestRecord.ByPortal)
		/// </summary>
		public static readonly int QuestIdKey = "kriona.VikingVillages.vikingQuest".GetStableHashCode();
		public static readonly int QuestGoneKey = "kriona.VikingVillages.vikingQuestGone".GetStableHashCode();
		public static readonly int QuestVillageKey = "kriona.VikingVillages.vikingQuestVillage".GetStableHashCode();
		public static readonly int QuestHomeKey = "kriona.VikingVillages.vikingQuestHome".GetStableHashCode();
		public static readonly int QuestPortalKey = "kriona.VikingVillages.vikingQuestPortal".GetStableHashCode();

		/// <summary>
		/// On a PC viking, how its quest goes for it (see QuestOutcome), noted as it leaves and played out as it comes
		/// back; then how its last quest went, to talk about, and when it came back from it, in ZNet time ticks
		/// </summary>
		public static readonly int QuestOutcomeKey = "kriona.VikingVillages.vikingQuestOutcome".GetStableHashCode();
		public static readonly int StoryKey = "kriona.VikingVillages.vikingQuestStory".GetStableHashCode();
		public static readonly int BackAtKey = "kriona.VikingVillages.vikingQuestBackAt".GetStableHashCode();

		/// <summary>
		/// Seconds between looks at each village's quest this client runs
		/// </summary>
		private const float LookInterval = 10f;

		/// <summary>
		/// Seconds between looks at a village's quests while they set out, so an enemy that comes holds their vikings at
		/// home before they've left (see LookAtLeaving)
		/// </summary>
		private const float LeavingInterval = 2f;

		/// <summary>
		/// How long this client has to have run a village before it takes a viking on a quest setting out that isn't there
		/// for gone, or no enemy near for none, in seconds - time for the vikings and creatures around it to load
		/// </summary>
		private const float SettleTime = 30f;

		/// <summary>
		/// How long whether a village is trapped is kept before it's looked at again, in seconds, and how many spots
		/// outside it are tried
		/// </summary>
		private const float TrappedKeep = 600f;
		private const int TrappedTries = 4;

		/// <summary>
		/// How far from where it stood a village's farm can be noted on a viking and still be it, in meters
		/// </summary>
		private const float FarmMatch = 16f;

		/// <summary>
		/// When this client next looks at each village's quest, by its ZDO, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextLook = new Dictionary<ZDOID, float>();

		/// <summary>
		/// When this client next looks at each village's quests setting out, by its ZDO, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextLeavingLook = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Since when this client has run each village without a break, by its ZDO, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, float> runSince = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Who the vikings of each quest getting ready last waited for, by its ID, for the log (see LookAtMuster)
		/// </summary>
		private static readonly Dictionary<string, string> waitedFor = new Dictionary<string, string>();

		/// <summary>
		/// When each village last wrote to the log that it passed over a quest, by its ZDO and the quest with what it's
		/// for, in ZNet time ticks (see NotePassedOver)
		/// </summary>
		private static readonly Dictionary<(ZDOID, string), long> passedOver = new Dictionary<(ZDOID, string), long>();

		/// <summary>
		/// The quests the village now looking for one wants but couldn't go on yet, but for those already out (see Spared,
		/// LeavesOthers and SecondCoinChoice)
		/// </summary>
		private static readonly List<Choice> passedNow = new List<Choice>();

		/// <summary>
		/// The quests the village now looking for one wants that are out already, in its order (see Spared and
		/// SecondPartyChoice)
		/// </summary>
		private static readonly List<Choice> outNow = new List<Choice>();

		/// <summary>
		/// When each village last wrote to the log why it didn't pick a quest, by its ZDO and the reason, in ZNet time
		/// ticks (see NoteNoPick)
		/// </summary>
		private static readonly Dictionary<(ZDOID, string), long> notPicked = new Dictionary<(ZDOID, string), long>();

		/// <summary>
		/// A question this client asked the server about a quest's road - its ID (see TravelPlanner.AskQuestRoute) and when
		/// it was asked, in Time.time seconds
		/// </summary>
		private struct RouteAsk
		{
			public long Id;
			public float At;
		}

		/// <summary>
		/// The roads to quests this client has asked the server for and not heard back about, by the key they're noted at
		/// on their village (see RouteKeys) mixed with the village's ZDO
		/// </summary>
		private static readonly Dictionary<int, RouteAsk> routesAsked = new Dictionary<int, RouteAsk>();

		/// <summary>
		/// How long a road to a quest is kept on its village before the server is asked for it again, in game days - so
		/// portals built or broken since are taken into account
		/// </summary>
		private const double RouteKeepDays = 1.0;

		/// <summary>
		/// Gets the keys how long the road to a quest takes from a village is noted at on the village's ZDO, once the
		/// server has worked it out - there and back, in seconds, when it was worked out, in ZNet time ticks, and the biome
		/// it goes to, by VikingGear's order
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="there">The key of the time there</param>
		/// <param name="back">The key of the time back</param>
		/// <param name="at">The key of when it was worked out</param>
		/// <param name="biome">The key of the biome it goes to</param>
		private static void RouteKeys(QuestKind kind, string item, out int there, out int back, out int at, out int biome)
		{
			string name = RouteName(kind, item);
			there = (name + ".there").GetStableHashCode();
			back = (name + ".back").GetStableHashCode();
			at = (name + ".at").GetStableHashCode();
			biome = (name + ".biome").GetStableHashCode();
		}

		/// <summary>
		/// Gets the name a quest's road is noted under on its village's generator
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The name</returns>
		private static string RouteName(QuestKind kind, string item)
		{
			return("kriona.VikingVillages.villageQuestRoad." + kind + "." + item);
		}

		/// <summary>
		/// Gets the key of the sea a quest's road sets out across from its village (see BoatRules.QuestSea)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The key</returns>
		private static int SeaKey(QuestKind kind, string item)
		{
			return((RouteName(kind, item) + ".sea").GetStableHashCode());
		}

		/// <summary>
		/// Gets the keys of how far a quest's road there and its road back go on foot in the Mistlands, in meters (see
		/// TravelPlanner.WayMeters) - past the portal inside its village it starts through, when it does
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="there">Set to the key of the road there</param>
		/// <param name="back">Set to the key of the road back</param>
		private static void MistMetersKeys(QuestKind kind, string item, out int there, out int back)
		{
			there = (RouteName(kind, item) + ".mistThere").GetStableHashCode();
			back = (RouteName(kind, item) + ".mistBack").GetStableHashCode();
		}

		/// <summary>
		/// Gets how far a quest's road there and back goes on foot in the Mistlands, as the server last worked it out
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="back">Set to how far on the way back, in meters</param>
		/// <returns>How far on the way there, in meters</returns>
		private static float MistMeters(Village village, QuestKind kind, string item, out float back)
		{
			MistMetersKeys(kind, item, out int thereKey, out int backKey);
			back = village.Zdo.GetFloat(backKey, 0f);
			return(village.Zdo.GetFloat(thereKey, 0f));
		}

		/// <summary>
		/// Gets the keys of how far a quest's road there and its road back go by sea, in meters (see
		/// TravelPlanner.WayMeters)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="there">Set to the key of the road there</param>
		/// <param name="back">Set to the key of the road back</param>
		private static void SeaMetersKeys(QuestKind kind, string item, out int there, out int back)
		{
			there = (RouteName(kind, item) + ".seaThere").GetStableHashCode();
			back = (RouteName(kind, item) + ".seaBack").GetStableHashCode();
		}

		/// <summary>
		/// Gets the key of the portal inside its village a quest's road starts through - the spot in front of it, or zero
		/// when it starts through none
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The key</returns>
		private static int PortalKey(QuestKind kind, string item)
		{
			return((RouteName(kind, item) + ".portal").GetStableHashCode());
		}

		/// <summary>
		/// Gets the key of whether a quest's road comes home through the portal inside its village it starts through (see
		/// PortalKey)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The key</returns>
		private static int PortalHomeKey(QuestKind kind, string item)
		{
			return((RouteName(kind, item) + ".portalHome").GetStableHashCode());
		}

		/// <summary>
		/// Gets the key on a village's ZDO of when its last quest of a kind, for a thing, came back, in ZNet time ticks -
		/// which a city rests each quest by (see QuestRules.Rested)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The key</returns>
		private static int LastOfKey(QuestKind kind, string item)
		{
			return((RouteName(kind, item) + ".last").GetStableHashCode());
		}

		/// <summary>
		/// Gets the key on a village's ZDO of when a quest of a kind, for a thing, was last called off as its vikings
		/// weren't ready, in ZNet time ticks (see CallOff)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The key</returns>
		private static int CalledOffKey(QuestKind kind, string item)
		{
			return((RouteName(kind, item) + ".off").GetStableHashCode());
		}

		/// <summary>
		/// Checks whether a village's quest was called off too lately to pick it again (see QuestRules.CalledOffRest)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" or null</param>
		/// <returns>True when it was, and false when the time of day isn't known</returns>
		private static bool CalledOffLately(Village village, QuestKind kind, string item)
		{
			if (EnvMan.instance == null)
			{
				return(false);
			}
			return(!QuestRules.Rested(village.Zdo.GetLong(CalledOffKey(kind, (item ?? "")), 0L), NetTime.Now(), NetTime.Ticks(EnvMan.instance.m_dayLengthSec), QuestRules.CalledOffRest));
		}

		/// <summary>
		/// Checks whether a city's quest has rested long enough since the last of it came back (see QuestRules.RestOf)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" or null</param>
		/// <returns>True when it has, or the time of day isn't known</returns>
		private static bool Rested(Village village, QuestKind kind, string item = "")
		{
			return(Rested(village, kind, item, QuestRules.RestOf(kind, item)));
		}

		/// <summary>
		/// Checks whether a village's quest has rested for a time since the last of it came back (see QuestRules.Rested)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" or null</param>
		/// <param name="rest">How long it rests, as a share of a day</param>
		/// <returns>True when it has, or the time of day isn't known</returns>
		private static bool Rested(Village village, QuestKind kind, string item, float rest)
		{
			if (EnvMan.instance == null)
			{
				return(true);
			}
			return(QuestRules.Rested(village.Zdo.GetLong(LastOfKey(kind, (item ?? "")), 0L), NetTime.Now(), NetTime.Ticks(EnvMan.instance.m_dayLengthSec), rest));
		}

		/// <summary>
		/// Notes that one of a village's quests came back, or was given up on, so the village rests before it goes again
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		private static void NoteBack(Village village, QuestRecord record)
		{
			long now = NetTime.Now();
			village.Zdo.Set(LastQuestKey, now);
			village.Zdo.Set(LastOfKey(record.Kind, record.Item), now);
		}

		/// <summary>
		/// Gets the sea a quest's road sets out across from a village, as the server last worked it out
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The sea, with no waypoints when the road goes on foot from the village</returns>
		private static TravelRoad SeaOf(Village village, QuestKind kind, string item)
		{
			return(TravelRoad.Decode(village.Zdo.GetByteArray(SeaKey(kind, item))));
		}

		/// <summary>
		/// Checks whether a quest's road sets out across the sea from a village, so its vikings sail (see SeaOf)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>True when it does</returns>
		private static bool Sails(Village village, QuestKind kind, string item)
		{
			return(SeaOf(village, kind, item).Count >= 2);
		}

		/// <summary>
		/// Gets what the vikings call the place a quest of a village's trades at - the village it trades for food with or
		/// buys barley from (see FoodTrade.PartnerName), or for any other the trader it sells its treasure to
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <param name="kind">The quest</param>
		/// <returns>The name, like "Hildir" or "Eikvik"</returns>
		internal static string TraderOf(Village village, QuestKind kind)
		{
			if (ResourceBook.BuysAtVillage(kind) && village != null)
			{
				return(FoodTrade.PartnerName(village, kind, RouteBiome(village, kind, "")));
			}
			return(TraderOf(village));
		}

		/// <summary>
		/// Gets what the vikings call the trader a village sells its treasure to - the one whose camp its road goes to
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <returns>The trader's name, like "Hildir"</returns>
		internal static string TraderOf(Village village)
		{
			if (village == null)
			{
				return(QuestTargets.TraderName(-1, ResourceBook.Meadows));
			}
			return(QuestTargets.TraderName(RouteBiome(village, QuestKind.SellTreasure, ""), VillageCooking.VillageBiome(village)));
		}

		/// <summary>
		/// Gets the biome the road to a quest goes to from a village, as the server last worked it out
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The biome, by VikingGear's order, or -1 when it isn't known</returns>
		private static int RouteBiome(Village village, QuestKind kind, string item)
		{
			RouteKeys(kind, item, out int _, out int _, out int _, out int biomeKey);
			return(village.Zdo.GetInt(biomeKey, -1));
		}

		/// <summary>
		/// Gets how long the road to a quest takes from a village, there and back - asking the server the first time, and
		/// again once what it said is RouteKeepDays old, going by what it said before until it answers, or once it's heard
		/// nothing back for QuestRules.RouteAnswerWait
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="back">Set to the time back, in seconds, or less than 0 while the server hasn't answered</param>
		/// <returns>The time there, in seconds, or less than 0 while the server hasn't answered</returns>
		private static float RouteSeconds(Village village, QuestKind kind, string item, out float back)
		{
			RouteKeys(kind, item, out int thereKey, out int backKey, out int atKey, out int biomeKey);
			float there = village.Zdo.GetFloat(thereKey, -1f);
			back = village.Zdo.GetFloat(backKey, -1f);
			long at = village.Zdo.GetLong(atKey, 0L);
			bool fresh = (there >= 0f && EnvMan.instance != null && NetTime.Now() - at < NetTime.Ticks((float)(EnvMan.instance.m_dayLengthSec * RouteKeepDays)));
			// Asked once per village and road until the server answers, or until the answer looks lost
			int asked = thereKey ^ village.Zdo.m_uid.GetHashCode();
			bool waiting = routesAsked.TryGetValue(asked, out RouteAsk ask);
			if (!QuestRules.AskForRoute(fresh, waiting, ask.At, Time.time))
			{
				return(there);
			}
			if (waiting)
			{
				TravelPlanner.ForgetQuestRoute(ask.Id);
				Plugin.Log.LogInfo("Quest: the village at " + Coords.Of(village.Farm) + " heard nothing back about the road to " + kind + (!string.IsNullOrEmpty(item) ? " for " + item : "") + " in " + (Time.time - ask.At).ToString("F0") + "s, so it asks the server again");
				TestLog.Count("Quests", "roads asked again");
			}
			// Noted before asking, since a host with nowhere for the quest to go answers before AskQuestRoute returns
			routesAsked[asked] = new RouteAsk { At = Time.time };
			ZDOID id = village.Zdo.m_uid;
			int seaKey = SeaKey(kind, item);
			int portalKey = PortalKey(kind, item);
			int homeKey = PortalHomeKey(kind, item);
			SeaMetersKeys(kind, item, out int seaThereKey, out int seaBackKey);
			MistMetersKeys(kind, item, out int mistThereKey, out int mistBackKey);
			long askId = TravelPlanner.AskQuestRoute(village.Farm, CityDock.SeaReach(village), VillageCooking.VillageBiome(village), kind, item, (float answerThere, float answerBack, int answerBiome, TravelRoad answerSea, TravelPlanner.WayMeters answerMeters,TravelPlanner.QuestPortal answerPortal) =>
			{
				routesAsked.Remove(asked);
				ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(id) : null);
				if (zdo != null && zdo.IsOwner())
				{
					// A road starting through a portal inside the village is walked to it in person, and gone on from there
					bool inside = (answerPortal.Found && village.Contains(answerPortal.Entry));
					zdo.Set(thereKey, (inside ? answerPortal.There : answerThere));
					zdo.Set(backKey, (inside ? answerPortal.Back : answerBack));
					zdo.Set(atKey, NetTime.Now());
					zdo.Set(biomeKey, answerBiome);
					zdo.Set(seaKey, (inside ? new byte[0] : answerSea.Encode()));
					zdo.Set(seaThereKey, answerMeters.SeaThere);
					zdo.Set(seaBackKey, answerMeters.SeaBack);
					zdo.Set(mistThereKey, (inside ? answerPortal.MistThere : answerMeters.MistThere));
					zdo.Set(mistBackKey, (inside ? answerPortal.MistBack : answerMeters.MistBack));
					zdo.Set(portalKey, (inside ? answerPortal.Entry : Vector3.zero));
					zdo.Set(homeKey, (inside && answerPortal.HomeThrough));
				}
			});
			if (routesAsked.ContainsKey(asked))
			{
				routesAsked[asked] = new RouteAsk { Id = askId, At = Time.time };
			}
			return(there);
		}

		/// <summary>
		/// Gets how long the road to a quest takes from a village, there - asking the server the first time
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The time, in seconds, or less than 0 while the server hasn't answered</returns>
		private static float RouteSeconds(Village village, QuestKind kind, string item)
		{
			return(RouteSeconds(village, kind, item, out float _));
		}

		/// <summary>
		/// Gets how long the road to a quest takes its vikings, there and back - the road's time in the best boat of the
		/// village's biome (see RouteSeconds), and for one that sails from the village, the more or less time its sea takes
		/// in the slowest of the boats they'd sail in now (see PickBoats)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, its vikings picked</param>
		/// <param name="back">Set to the time back, in seconds, or less than 0 while the server hasn't answered</param>
		/// <returns>The time there, in seconds, or less than 0 while the server hasn't answered</returns>
		private static float SailedSeconds(Village village, QuestRecord record, out float back)
		{
			float there = RouteSeconds(village, record.Kind, record.Item, out back);
			BoatPick pick = ((there >= 0f && back >= 0f) ? PickBoats(village, record, SeaOf(village, record.Kind, record.Item)) : null);
			if (pick == null)
			{
				return(there);
			}
			int planned = VillageCooking.VillageBiome(village);
			int sailed = TravelTime.SlowestBoat(pick.Prefabs(), planned);
			SeaMetersKeys(record.Kind, record.Item, out int thereKey, out int backKey);
			back = Mathf.Max(0f, back + TravelTime.ExtraSeaSeconds(village.Zdo.GetFloat(backKey, 0f), planned, sailed));
			return(Mathf.Max(0f, there + TravelTime.ExtraSeaSeconds(village.Zdo.GetFloat(thereKey, 0f), planned, sailed)));
		}

		/// <summary>
		/// Whether each village is trapped, the spot its vikings leave from, and when that was worked out, by its ZDO -
		/// with whether it's known yet, for a village whose spots outside couldn't all be judged (see ExitOf)
		/// </summary>
		private struct Exit
		{
			public bool Trapped;
			public Vector3 Spot;
			public float At;
			public bool Known;
		}
		private static readonly Dictionary<ZDOID, Exit> exits = new Dictionary<ZDOID, Exit>();

		/// <summary>
		/// Since when each village whose way out isn't known yet has waited to know it, and when it last looked, by
		/// Time.time, by its ZDO (see QuestRules.ExitWaitStart)
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, float>> exitUnknown = new Dictionary<ZDOID, KeyValuePair<float, float>>();

		/// <summary>
		/// Since when each city waiting for its gates before working out its way out has waited, and when it last looked,
		/// by Time.time, by its ZDO (see WaitsForGates)
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, float>> gateUnknown = new Dictionary<ZDOID, KeyValuePair<float, float>>();

		/// <summary>
		/// When each city whose spots outside tried all had their way out through a gate held by an enemy last looked, by
		/// Time.time, by its ZDO (see ExitOf)
		/// </summary>
		private static readonly Dictionary<ZDOID, float> exitHeld = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Reads a village's quests, in the order they were picked - a city can have several out at once (see
		/// QuestRules.MostAtOnce)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The quests, empty when it has none</returns>
		public static List<QuestRecord> ReadAll(Village village)
		{
			return((village != null && village.Zdo != null) ? QuestRecord.DecodeAll(village.Zdo.GetByteArray(QuestKey)) : new List<QuestRecord>());
		}

		/// <summary>
		/// Reads one of a village's quests
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="id">The quest's ID</param>
		/// <returns>The quest, or null when it has none by that ID</returns>
		public static QuestRecord Read(Village village, string id)
		{
			return(ReadAll(village).Find((QuestRecord record) => record.Id == id));
		}

		/// <summary>
		/// Reads the quest of a village a viking is on, or picked for
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="member">The viking's GUID (see VikingIdentity)</param>
		/// <returns>The quest, or null when it's on none</returns>
		public static QuestRecord ReadFor(Village village, string member)
		{
			return((member.Length > 0) ? ReadAll(village).Find((QuestRecord record) => record.Members.Contains(member)) : null);
		}

		/// <summary>
		/// Notes one of a village's quests, in place of the one with its ID, or after the rest when it's new
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		private static void Write(Village village, QuestRecord record)
		{
			List<QuestRecord> records = ReadAll(village);
			int index = records.FindIndex((QuestRecord other) => other.Id == record.Id);
			if (index >= 0)
			{
				records[index] = record;
			}
			else
			{
				records.Add(record);
			}
			village.Zdo.Set(QuestKey, QuestRecord.EncodeAll(records));
		}

		/// <summary>
		/// Drops one of a village's quests
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="id">The quest's ID</param>
		private static void Remove(Village village, string id)
		{
			List<QuestRecord> records = ReadAll(village);
			records.RemoveAll((QuestRecord record) => record.Id == id);
			village.Zdo.Set(QuestKey, QuestRecord.EncodeAll(records));
			waitedFor.Remove(id);
		}

		/// <summary>
		/// Looks at the quest of each village this client runs, every LookInterval seconds, once the vikings are back
		/// after the mod is turned on (see VillageSwitch.Settling) - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZNetScene.instance == null || EnvMan.instance == null || !ServerCheck.Active || VillageSwitch.Settling())
			{
				return;
			}
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || !village.IsOwner() || (!village.Zdo.GetBool(VillageRespawn.PopulatedKey) && !village.IsFounded()))
				{
					continue;
				}
				ZDOID id = village.Zdo.m_uid;
				bool looked = nextLook.TryGetValue(id, out float next);
				if (looked && Time.time < next)
				{
					LookLeaving(village);
					continue;
				}
				// A look missed by a whole interval means the village wasn't loaded or run here in between
				if (!looked || Time.time - next > LookInterval || !runSince.ContainsKey(id))
				{
					runSince[id] = Time.time;
				}
				nextLook[id] = Time.time + LookInterval;
				nextLeavingLook[id] = Time.time + LeavingInterval;
				Look(village, Time.time - runSince[id]);
			}
		}

		/// <summary>
		/// Looks at a village's quests setting out between its looks at them all, every LeavingInterval seconds (see
		/// LookAtLeaving)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		private static void LookLeaving(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if ((nextLeavingLook.TryGetValue(id, out float next) && Time.time < next) || !runSince.TryGetValue(id, out float since))
			{
				return;
			}
			nextLeavingLook[id] = Time.time + LeavingInterval;
			List<QuestRecord> leaving = ReadAll(village).FindAll((QuestRecord record) => record.Phase == QuestPhase.Leaving);
			if (leaving.Count == 0)
			{
				return;
			}
			List<Character> enemies = QuestHold.Look(village);
			foreach (QuestRecord record in leaving)
			{
				LookAtLeaving(village, record, Time.time - since, enemies);
			}
		}

		/// <summary>
		/// Forgets what was worked out for the world being left
		/// </summary>
		public static void Forget()
		{
			nextLook.Clear();
			nextLeavingLook.Clear();
			runSince.Clear();
			waitedFor.Clear();
			exits.Clear();
			exitUnknown.Clear();
			gateUnknown.Clear();
			exitHeld.Clear();
			routesAsked.Clear();
			passedOver.Clear();
			notPicked.Clear();
			QuestHold.Forget();
			VillageLife.ForgetFood();
		}

		/// <summary>
		/// Counts how long the village's chests have been short of food (see VillageLife.CountFoodShort), looks for wild
		/// prey near it while its food runs down (see VillageLife.NotePreyAbout) and moves each of its quests along (see
		/// LookAt) - then picks another while it has fewer out than it can (see QuestRules.MostAtOnce) - with the enemies
		/// near it that hold its quests back looked for first (see QuestHold.Look), and those going on one in the
		/// morning noted to get up for it after (see NoteEarlyRise)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="runFor">How long this client has run the village without a break, in seconds</param>
		private static void Look(Village village, float runFor)
		{
			VillageLife.CountFoodShort(village);
			VillageLife.NotePreyAbout(village);
			List<Character> enemies = QuestHold.Look(village);
			foreach (QuestRecord record in ReadAll(village))
			{
				LookAt(village, record, runFor, enemies);
			}
			if (ReadAll(village).Count < QuestRules.MostAtOnce(village.IsCity(), HungryVillages.GrowsNothing(village)))
			{
				Pick(village, enemies);
			}
			NoteEarlyRise(village);
		}

		/// <summary>
		/// Notes which of a city's vikings get up at 5:00 in the coming morning (see CityEarlyRise) - everyone going on a
		/// quest waiting to leave then through a portal inside the walls, when all of them can be up by then, so none
		/// gets up only to wait for another (see CitySchedule.CanRiseEarly). One of the Watch or a Farm Guard goes from
		/// 6:00, as the Adventurer taking over from them is only found as they set out, so nobody gets up early for
		/// theirs. A viking whose quest is given up on or finds another way before 5:00 sleeps on
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		private static void NoteEarlyRise(Village village)
		{
			int morning = (village.IsCity() ? CityEarlyRise.Morning(EnvMan.instance.GetDay(), DayClock.Now()) : -1);
			if (morning < 0)
			{
				return;
			}
			HashSet<string> early = new HashSet<string>();
			foreach (QuestRecord record in ReadAll(village))
			{
				if (record.Phase == QuestPhase.Waiting && record.Guard.Length == 0 && LeavesCityByPortal(village, record.Kind, record.Item) && !HeldForCelebration(village, record.Kind, record.Item) && MembersOf(village, record).TrueForAll((ZDO zdo) => CitySchedule.CanRiseEarly(CityProfessions.Of(zdo))))
				{
					early.UnionWith(record.Members);
				}
			}
			int up = 0;
			int asleep = 0;
			foreach (Character viking in village.Vikings())
			{
				if (viking == null || viking.m_nview == null || !viking.m_nview.IsValid())
				{
					continue;
				}
				ZDO zdo = viking.m_nview.GetZDO();
				bool rises = early.Contains(VikingIdentity.Get(zdo));
				if (CityEarlyRise.Set(zdo, morning, rises))
				{
					up += (rises ? 1 : 0);
					asleep += (rises ? 0 : 1);
				}
			}
			if (up > 0 || asleep > 0)
			{
				Plugin.Log.LogInfo("Quest: in the city at " + Coords.Of(village.Farm) + ", " + up + " more get up at 5:00 on day " + morning + " for a quest through a portal, and " + asleep + " no longer do");
			}
		}

		/// <summary>
		/// Moves one of a village's quests along - setting it out when it's waiting for the morning and no enemy holds it
		/// back by the way it leaves (see QuestHold.HoldingBack), looking after it while it sets out (see LookAtLeaving), having
		/// it set out again when a boat lets its vikings off by the village after all (see LookForLetOff), or giving up on it
		/// when it's long overdue (see QuestRules.GiveUpOnQuest), one of the Watch or a Farm Guard waiting to
		/// leave on it has to stay home (see GuardMayGo), or the city can't buy the gear it's for now (see GearWaits)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <param name="runFor">How long this client has run the village without a break, in seconds</param>
		/// <param name="enemies">The enemies near the village that hold its quests back (see QuestHold.Look)</param>
		private static void LookAt(Village village, QuestRecord record, float runFor, List<Character> enemies)
		{
			long now = NetTime.Now();
			switch (record.Phase)
			{
				case QuestPhase.Waiting:
					if (CanSetOutNow(village, record) && !GearWaits(village, record))
					{
						if (record.Guard.Length > 0 && !GuardMayGo(village, record.Id))
						{
							GiveUpForGuard(village, record);
						}
						else
						{
							List<Character> holding = QuestHold.HoldingBack(village, enemies, LeavesCityByPortal(village, record.Kind, record.Item));
							if (holding.Count == 0)
							{
								SetOut(village, record);
							}
							else
							{
								QuestHold.Held(village);
								NoteHeldWaiting(village, record, holding);
							}
						}
					}
					break;
				case QuestPhase.Leaving:
					LookAtLeaving(village, record, runFor, enemies);
					break;
				case QuestPhase.Away:
					if (EnvMan.instance != null && QuestRules.GiveUpOnQuest((now - record.Due) / (double)NetTime.Ticks(1f), EnvMan.instance.m_dayLengthSec, runFor))
					{
						Plugin.Log.LogWarning("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " never came back, so the village no longer waits for it");
						TestLog.Count("Quests", record.Kind + " never came back");
						Remove(village, record.Id);
						NoteBack(village, record);
					}
					else
					{
						LookForLetOff(village, record);
					}
					break;
				default:
					Remove(village, record.Id);
					break;
			}
		}

		/// <summary>
		/// Looks for vikings of a quest that's away whose boat, out of sight when they were noted as gone, got stuck and let
		/// them off by the village (see QuestRules.LetOffHome), and has the quest set out again for them to walk out on it -
		/// or with the trip half over, takes them off it for good, giving up on it when none of its vikings is left. Either
		/// way the server is asked again what became of the others (see LookAtLeaving), so those on the road stay gone and
		/// those who died are taken off it
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, away</param>
		private static void LookForLetOff(Village village, QuestRecord record)
		{
			List<Character> home = record.Members.ConvertAll((string member) => FindMember(village, member)).FindAll((Character viking) =>
			{
				ZDO zdo = ((viking != null && !viking.IsDead()) ? viking.m_nview.GetZDO() : null);
				return(zdo != null && QuestRules.LetOffHome(record.Id, zdo.GetString(VillageLife.QuestWalkOutKey, ""), VillageLife.RidingOutOnQuest(zdo), zdo.GetBool(QuestGoneKey)));
			});
			if (home.Count == 0)
			{
				return;
			}
			bool late = QuestRules.TooLateToFollow(record.SetOutAt, record.Due, NetTime.Now());
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + (late ? " goes on without " : " sets out again with ") + string.Join(", ", home.ConvertAll((Character viking) => TestLog.Name(viking))) + " - let off by the village after it was noted as away" + (late ? ", with the trip half over" : ""));
			TestLog.Count("Quests", (late ? "vikings left behind, let off by the village with the trip half over" : "vikings let off by the village after their quest was away"), home.Count);
			if (late)
			{
				TakeOff(record, home.ConvertAll((Character viking) => VikingIdentity.Get(viking.m_nview.GetZDO())));
				if (record.Members.Count == 0)
				{
					GiveUpWaiting(village, record, "its vikings were let off by the village with the trip half over", "its vikings let off with the trip half over");
					return;
				}
			}
			record.SetOutAgain();
			Write(village, record);
			if (!late)
			{
				VillageLife.HeadOut(village, record);
			}
		}

		/// <summary>
		/// Checks whether one of a city's Watch or Farm Guards may leave for their own pockets now, an Adventurer taking
		/// over aside (see CityGuardRelief.MayLeave)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="id">The ID of the trip it would go on, or "" for one not noted yet</param>
		/// <returns>True when one may</returns>
		private static bool GuardMayLeave(Village village, string id)
		{
			bool otherAway = ReadAll(village).Exists((QuestRecord other) => other.Id != id && other.Guard.Length > 0);
			return(CityGuardRelief.MayLeave(VillageRaids.On(village), CityFood.Of(village) == CityFood.Level.VeryLow, otherAway));
		}

		/// <summary>
		/// Checks whether the Watch viking or Farm Guard picked for a waiting trip for pockets may still go - when one may
		/// leave, and an Adventurer is free to take over (see CityStandIns.FreeForGuard)
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="id">The trip's ID</param>
		/// <returns>True when it may</returns>
		private static bool GuardMayGo(Village village, string id)
		{
			if (!GuardMayLeave(village, id))
			{
				return(false);
			}
			HashSet<string> questing = CityStandIns.Questing(ReadAll(village));
			return(village.Vikings().Exists((Character viking) => viking != null && !viking.IsDead() && viking.m_nview != null && viking.m_nview.IsValid() && CityStandIns.FreeForGuard(village, viking.m_nview.GetZDO(), questing)));
		}

		/// <summary>
		/// Gives up on a waiting trip for pockets whose Watch viking or Farm Guard has to stay home, letting the city pick
		/// it again at once with those who can go
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="record">The trip</param>
		private static void GiveUpForGuard(Village village, QuestRecord record)
		{
			GiveUpWaiting(village, record, "the guard picked for it has to stay home - a raid is on, food is very low or no Adventurer is free to take over", "its guard needed at home");
		}

		/// <summary>
		/// Gives up on a quest none of whose vikings has left - a trip to Haldor still waiting to set out, or any quest
		/// enemies hold at home (see LookAtLeaving) or whose vikings aren't ready (see CallOff) - leaving what a trip was
		/// to buy as never bought so it's next in turn (see GearTrips.PocketsNext), and writes why to the log
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <param name="why">Why, for the log</param>
		/// <param name="count">Why, as it's counted under "Quests" in the test log</param>
		private static void GiveUpWaiting(Village village, QuestRecord record, string why, string count)
		{
			Remove(village, record.Id);
			foreach (KeyValuePair<string, int> bought in record.Buys)
			{
				village.Zdo.Set(LastBoughtKey(ResourceBook.PurchaseOf(bought.Key)), 0L);
			}
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " was given up on, as " + why);
			TestLog.Count("Quests", record.Kind + " given up on, " + count);
		}

		/// <summary>
		/// Checks whether a waiting trip for circlets, belts or pockets doesn't set out now - giving up on it when the
		/// village is low on food, a quest a city puts first waits for its Adventurers or the coins and spare treasure in
		/// the chests don't pay for it, and leaving it waiting while another trip that takes coins or treasure along hasn't
		/// left with them yet
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, waiting</param>
		/// <returns>True when it doesn't, false for any other quest</returns>
		private static bool GearWaits(Village village, QuestRecord record)
		{
			if (!GearTrips.BuysGear(record.Kind))
			{
				return(false);
			}
			string why = GearTrips.WhyWait(VillageLife.FoodLow(village), CityStandIns.AdventurersNeeded(village), false);
			if (why.Length == 0 && GearTrips.Cost(record.Buys, QuestGame.PriceOfItem) > VillageLife.HoldingsOf(village).GearBudget)
			{
				why = "the coins and spare treasure in its chests past what a city keeps back don't pay for it now";
			}
			if (why.Length > 0)
			{
				GiveUpWaiting(village, record, why, "its coins or vikings needed for something else");
				return(true);
			}
			return(ReadAll(village).Exists((QuestRecord other) => other.Id != record.Id && !GearTrips.BuysGear(other.Kind) && TakesPurse(other)));
		}

		/// <summary>
		/// Checks whether a quest is about to take coins or treasure from the village's chests - a trade other than selling
		/// a city's excess that's picked and hasn't left yet
		/// </summary>
		/// <param name="record">The quest</param>
		/// <returns>True when it is</returns>
		private static bool TakesPurse(QuestRecord record)
		{
			return((record.Phase == QuestPhase.Waiting || record.Phase == QuestPhase.Leaving) && ResourceBook.IsTrade(record.Kind) && record.Kind != QuestKind.SellExcess);
		}

		/// <summary>
		/// Looks after a quest that's setting out - holding those of its vikings still at home there while enemies hold the
		/// village's quests back (see QuestHold.HoldingBack), having them leave together (see LookAtMuster), and noting it
		/// gone once none of them is still there to leave. Held too long with none gone, it's called off (see
		/// QuestRules.CalledOff), and with the others too far along, those still at home are left behind (see
		/// QuestRules.TooLateToFollow). Those on board its boats count as at home until they're let go to leave, and sail
		/// on whatever enemy is near after that. One standing frozen out of every player's simulated area can't walk out,
		/// so it's left behind (see VillageLife.RunByNobody), and a quest none of whose vikings left, all of them frozen
		/// like that, is given up on
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, leaving</param>
		/// <param name="runFor">How long this client has run the village without a break, in seconds</param>
		/// <param name="enemies">The enemies near the village that hold its quests back (see QuestHold.Look)</param>
		private static void LookAtLeaving(Village village, QuestRecord record, float runFor, List<Character> enemies)
		{
			List<Character> found = new List<Character>();
			List<string> missing = new List<string>();
			bool aboard = false;
			foreach (string member in record.Members)
			{
				Character viking = FindMember(village, member);
				if (viking == null)
				{
					if (!record.Gone.Contains(member))
					{
						missing.Add(member);
					}
				}
				else if (record.GoAt != 0L && !VillageLife.RunByNobody(viking) && VillageLife.RidingOutOnQuest(viking.m_nview.GetZDO()))
				{
					aboard = true;
				}
				else
				{
					found.Add(viking);
				}
			}
			NoteHome(village, record, found);
			List<Character> holding = QuestHold.HoldingBack(village, enemies, LeavesCityByPortal(village, record.Kind, record.Item));
			if (holding.Count > 0 && found.Count > 0)
			{
				QuestHold.Held(village);
				if (record.HeldSince == 0L)
				{
					record.HeldSince = NetTime.Now();
					Write(village, record);
					Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " is held at home as it sets out - " + EnemiesPhrase(village, holding) + " - with " + string.Join(", ", found.ConvertAll((Character viking) => TestLog.Name(viking))) + " still there");
					TestLog.Count("Quests", "held at home by an enemy near while setting out");
				}
			}
			if (record.GoAt == 0L)
			{
				LookAtMuster(village, record, found, missing, runFor, holding.Count > 0);
				return;
			}
			if (runFor < SettleTime && (record.HeldSince != 0L || missing.Count > 0))
			{
				return;
			}
			// One out on a boat can be too far off to be loaded here, so the server tells those gone from those who died (see
			// NoteGone)
			if (missing.Count > 0)
			{
				VillageTravel.AskQuestGone(village.Farm, record.Id, missing);
				return;
			}
			if (record.HeldSince != 0L && !LookAtHeld(village, record, found, aboard || record.Gone.Count > 0, holding.Count > 0))
			{
				return;
			}
			// One a fight or its bed kept home when the others left follows them until the trip is half over
			bool free = found.Exists((Character viking) => !VillageLife.RunByNobody(viking));
			if (aboard || (free && !QuestRules.TooLateToFollow(record.SetOutAt, record.Due, NetTime.Now())))
			{
				return;
			}
			if (found.Count > 0 && found.Count == record.Members.Count)
			{
				if (free)
				{
					GiveUpWaiting(village, record, "none of its vikings had left by the time the trip was half over", "none of its vikings leaving in time");
				}
				else
				{
					GiveUpFrozen(village, record, found);
				}
				return;
			}
			record.Phase = QuestPhase.Away;
			TakeOff(record, found.ConvertAll((Character viking) => VikingIdentity.Get(viking.m_nview.GetZDO())));
			Write(village, record);
			string behind = ((found.Count > 0) ? ", leaving behind " + string.Join(", ", found.ConvertAll((Character viking) => TestLog.Name(viking))) + ", " + (free ? "still home with the trip half over" : "standing frozen out of every player's simulated area") : "");
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " has set out, due back " + DuePhrase(record) + behind);
			if (found.Count > 0)
			{
				TestLog.Count("Quests", (free ? "vikings left behind, still home with the trip half over" : "vikings left behind frozen"), found.Count);
			}
		}

		/// <summary>
		/// Counts a quest's vikings noted as gone that are in the village after all as still at home, as when the boat they
		/// were out on, too far off to be loaded, let them off by the village (see NoteGone). One still riding out on the
		/// quest or being taken out of the world for it stays noted as gone, though the village can see it for a moment
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, leaving</param>
		/// <param name="found">Those of its vikings found in the village</param>
		private static void NoteHome(Village village, QuestRecord record, List<Character> found)
		{
			List<ZDO> home = found.ConvertAll((Character viking) => viking.m_nview.GetZDO()).FindAll((ZDO zdo) => !VillageLife.RidingOutOnQuest(zdo) && !zdo.GetBool(QuestGoneKey));
			List<string> names = record.NoteHome(home.ConvertAll(VikingIdentity.Get));
			if (names.Count == 0)
			{
				return;
			}
			Write(village, record);
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " counts " + string.Join(", ", names) + " as still at home - noted as gone on it, but in the village again");
			TestLog.Count("Quests", "vikings noted as gone back in the village", names.Count);
		}

		/// <summary>
		/// Gives up on a quest that's setting out, as all its vikings stand frozen out of every player's simulated area
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <param name="vikings">Its vikings</param>
		private static void GiveUpFrozen(Village village, QuestRecord record, List<Character> vikings)
		{
			Plugin.Log.LogWarning("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " was given up on, as none of its vikings can leave - " + string.Join(", ", vikings.ConvertAll((Character viking) => TestLog.Name(viking))) + " standing frozen out of every player's simulated area");
			TestLog.Count("Quests", record.Kind + " given up on, its vikings frozen");
			Remove(village, record.Id);
		}

		/// <summary>
		/// Looks after a quest whose vikings get ready to leave together - having them go once all of them are packed and at
		/// the spot they leave from, or once the time they have is up with those ready, or calling the quest off when one of
		/// them lacks what it can't go without (see QuestMuster.Decide). The time runs from when all of them have started
		/// packing (see QuestRecord.StartClock), stands still while enemies hold them at home (see QuestRecord.LetGo), and
		/// starts over when it ran out with nobody there to see to it (see QuestRecord.ClockStale). When a boat set off
		/// without the village loaded to see to it (see BoatRules.QuestLaunch), the rest who are packed follow at once
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, its vikings not let go to leave yet</param>
		/// <param name="found">Those of its vikings loaded in the village</param>
		/// <param name="missing">The GUIDs of the others</param>
		/// <param name="runFor">How long this client has run the village without a break, in seconds</param>
		/// <param name="holds">Whether an enemy holds them at home</param>
		private static void LookAtMuster(Village village, QuestRecord record, List<Character> found, List<string> missing, float runFor, bool holds)
		{
			if (runFor < SettleTime)
			{
				return;
			}
			if (missing.Count > 0)
			{
				// Those that died are taken off it once the server answers (see NoteGone)
				VillageTravel.AskQuestGone(village.Farm, record.Id, missing);
			}
			if (record.HeldSince != 0L && (!LookAtHeld(village, record, found, record.Gone.Count > 0, holds) || record.HeldSince != 0L))
			{
				return;
			}
			if (found.Count > 0 && found.Count == record.Members.Count && found.TrueForAll(VillageLife.RunByNobody))
			{
				GiveUpFrozen(village, record, found);
				return;
			}
			long now = NetTime.Now();
			long second = NetTime.Ticks(1f);
			bool fights = QuestLoot.Fights(record.Kind);
			List<QuestMuster.Member> members = MusterOf(village, record);
			if (record.Gone.Count > 0 || (record.BySea && record.Members.Exists((string member) => VikingBoat.FindFor(record.BoatGroup, member, out int _)?.CurrentPhase == VikingBoat.Phase.Sailing)))
			{
				LeaveTogether(village, record, members.FindAll((QuestMuster.Member member) => member.Here && (!member.CanGo() || member.Lacks(fights) != QuestMuster.Lack.None)).ConvertAll((QuestMuster.Member member) => member.Id), now);
				return;
			}
			bool allStarted = members.Exists((QuestMuster.Member member) => member.CanGo()) && members.TrueForAll((QuestMuster.Member member) => !member.Here || member.Frozen || member.Has(QuestMuster.PackState.Started));
			if (record.ClockStale(now, second))
			{
				record.RestartClock(now);
				Write(village, record);
				return;
			}
			if (record.StartClock(allStarted, now, second))
			{
				Write(village, record);
			}
			QuestMuster.Verdict verdict = QuestMuster.Decide(members, fights, now >= record.PackedBy(second), record.NeedsSpend, record.NeedsTool);
			if (verdict.Call == QuestMuster.Call.Go)
			{
				LeaveTogether(village, record, verdict.LeftBehind, now);
			}
			else if (verdict.Call == QuestMuster.Call.CallOff)
			{
				CallOff(village, record, verdict, now);
			}
			else
			{
				waitedFor[record.Id] = string.Join(", ", members.FindAll((QuestMuster.Member member) => !member.Ready(fights)).ConvertAll((QuestMuster.Member member) => NameOf(record, member.Id)));
			}
		}

		/// <summary>
		/// Lists how far each of a quest's vikings has got with getting ready (see QuestMuster.Decide) - one on board its
		/// quest's boat being where it leaves from
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest, leaving</param>
		/// <returns>The vikings, by the same index as the quest's Members</returns>
		private static List<QuestMuster.Member> MusterOf(Village village, QuestRecord record)
		{
			return(record.Members.ConvertAll((string id) =>
			{
				Character viking = FindMember(village, id);
				MemberPlan plan = record.PlanOf(id);
				bool brings = (record.ToolOf(id).Length > 0);
				ZDO zdo = ((viking != null) ? viking.m_nview.GetZDO() : null);
				QuestMuster.PackState state = ((zdo != null) ? QuestMuster.Decode(zdo.GetString(VillageLife.QuestPackKey, ""), record.Id) : QuestMuster.PackState.None);
				if (zdo != null && VillageLife.RidingOutOnQuest(zdo) && VikingBoat.BoardOf(zdo) == Crossing.Aboard)
				{
					state |= QuestMuster.PackState.There;
				}
				return(new QuestMuster.Member
				{
					Id = id,
					Here = (viking != null && !viking.IsDead()),
					Frozen = VillageLife.RunByNobody(viking),
					State = state,
					BringsSpend = (plan.Spend.Count > 0),
					BringsTool = brings,
					OwnsTool = (!brings && plan.Tool.Length > 0)
				});
			}));
		}

		/// <summary>
		/// Gets the name of a viking on a quest by its GUID (see MemberName)
		/// </summary>
		/// <param name="record">The quest</param>
		/// <param name="member">The viking's GUID</param>
		/// <returns>The name, or the GUID when it isn't on the quest</returns>
		private static string NameOf(QuestRecord record, string member)
		{
			int index = record.Members.IndexOf(member);
			return((index >= 0) ? MemberName(record, index) : member);
		}

		/// <summary>
		/// Has a quest's vikings leave together now, without those left behind, and due back that much later than was worked
		/// out as they were called (see QuestRecord.Go)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <param name="leftBehind">The GUIDs of those left behind</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		private static void LeaveTogether(Village village, QuestRecord record, List<string> leftBehind, long now)
		{
			double took = (now - record.SetOutAt) / (double)NetTime.Ticks(1f);
			bool waited = waitedFor.TryGetValue(record.Id, out string last);
			waitedFor.Remove(record.Id);
			string without = string.Join(", ", leftBehind.ConvertAll((string member) => NameOf(record, member)));
			TakeOff(record, leftBehind);
			record.Go(now);
			if (record.Kind == QuestKind.CollectSap)
			{
				SapExtractors.Empty(village, record, now);
			}
			Write(village, record);
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " leaves together after " + took.ToString("F0") + "s" + ((waited && last.Length > 0) ? ", waiting last for " + last : "") + ((leftBehind.Count > 0) ? " - without " + without + ", not packing by the time they had to go" : ""));
			TestLog.Count("Quests", "groups leaving together");
			if (leftBehind.Count > 0)
			{
				TestLog.Count("Quests", "vikings left behind, not packing by the time they had to go", leftBehind.Count);
			}
			VillageLife.HeadOut(village, record);
		}

		/// <summary>
		/// Calls off a quest as its vikings aren't ready in the time they have, so those who packed put it all back (see
		/// VillageLife.UnpackQuest) and it isn't picked again for a while (see QuestRules.CalledOffRest)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <param name="verdict">What it's called off for</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		private static void CallOff(Village village, QuestRecord record, QuestMuster.Verdict verdict, long now)
		{
			string who = ((verdict.Who.Length > 0) ? NameOf(record, verdict.Who) : "nobody who can go");
			string has = ((verdict.Who.Length > 0) ? " lacks " : " brings ");
			string why = "";
			string count = "";
			switch (verdict.Lack)
			{
				case QuestMuster.Lack.Spend:
					string spend = string.Join(", ", record.PlanOf(verdict.Who).Spend.ConvertAll((KeyValuePair<string, int> entry) => entry.Value + " " + entry.Key));
					why = who + has + ((spend.Length > 0) ? spend : "what it spends");
					count = "its coins or treasure not packed in time";
					break;
				case QuestMuster.Lack.Tool:
					string tool = record.ToolOf(verdict.Who);
					why = who + has + ((tool.Length > 0) ? tool : "a tool for it");
					count = "a tool not packed in time";
					break;
				case QuestMuster.Lack.Food:
					why = who + has + "any food for the fight";
					count = "no food for the fight";
					break;
				default:
					why = "none of its vikings had started packing by the time they had to go";
					count = "none of its vikings packing in time";
					break;
			}
			village.Zdo.Set(CalledOffKey(record.Kind, record.Item), now);
			GiveUpWaiting(village, record, why, count);
		}

		/// <summary>
		/// Looks after those of a quest's vikings enemies held at home as it set out - calling the quest off when none left
		/// and they're held too long, leaving them behind when it's too late to follow the others, and letting them go once
		/// no enemy holds them back
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, held</param>
		/// <param name="home">Those of its vikings still at home, emptied when they're left behind</param>
		/// <param name="anyLeft">Whether any of the others has left</param>
		/// <param name="holds">Whether an enemy still holds them back</param>
		/// <returns>False when the quest was called off</returns>
		private static bool LookAtHeld(Village village, QuestRecord record, List<Character> home, bool anyLeft, bool holds)
		{
			long now = NetTime.Now();
			double heldFor = (now - record.HeldSince) / (double)NetTime.Ticks(1f);
			if (holds && QuestRules.CalledOff(anyLeft, heldFor, record.Guard.Length > 0))
			{
				GiveUpWaiting(village, record, "enemies held all its vikings at home for " + heldFor.ToString("F0") + "s as it set out", "held at home by enemies");
				return(false);
			}
			// Those on a quest that has to be home by night don't follow it out into the dark, even when it stays out until
			// morning
			bool dark = (record.ByNight && DayClock.Now() >= QuestRules.NightFalls);
			bool late = (anyLeft && home.Count > 0 && (dark || QuestRules.TooLateToFollow(record.SetOutAt, record.Due, now)));
			if (holds && home.Count > 0 && !late)
			{
				return(true);
			}
			record.LetGo(now);
			if (late)
			{
				string names = string.Join(", ", home.ConvertAll((Character viking) => TestLog.Name(viking)));
				TakeOff(record, home.ConvertAll((Character viking) => VikingIdentity.Get(viking.m_nview.GetZDO())));
				Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " goes on without " + names + " - held at home by enemies for " + heldFor.ToString("F0") + "s, until " + (dark ? "night fell" : "the trip was half over"));
				TestLog.Count("Quests", "vikings left behind, held at home by enemies", home.Count);
				home.Clear();
			}
			Write(village, record);
			if (home.Count > 0)
			{
				Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " sets out again after " + heldFor.ToString("F0") + "s held at home by enemies, with " + string.Join(", ", home.ConvertAll((Character viking) => TestLog.Name(viking))));
				VillageLife.CallToQuest(village, record);
			}
			return(true);
		}

		/// <summary>
		/// Takes vikings that never left off a quest for good, telling the server, so those who did come home without
		/// waiting for them
		/// </summary>
		/// <param name="record">The quest, for the caller to write</param>
		/// <param name="members">Their GUIDs</param>
		/// <returns>Their names, "" for one without</returns>
		private static List<string> TakeOff(QuestRecord record, List<string> members)
		{
			List<string> names = members.ConvertAll(record.TakeOff);
			if (names.Count > 0)
			{
				VillageTravel.QuestStayed(record.Id, names);
			}
			return(names);
		}

		/// <summary>
		/// Notes which of a quest's vikings no longer in the village left on it, as the server answers LookAtLeaving, and
		/// takes those that died before they left off it - giving up on it when none of its vikings is left. Those out on its
		/// boats, too far off to be loaded here, count as gone once its vikings were let go to leave - before that, a boat
		/// still waits at the shore for the others
		/// </summary>
		/// <param name="farm">Where the village stands</param>
		/// <param name="questId">The quest's ID</param>
		/// <param name="gone">The GUIDs of those that left</param>
		/// <param name="lost">The GUIDs of those that died</param>
		/// <param name="sailing">The GUIDs of those alive on its boats</param>
		public static void NoteGone(Vector3 farm, string questId, List<string> gone, List<string> lost, List<string> sailing)
		{
			Village village = Village.ForFarm(farm);
			QuestRecord record = ((village != null && village.IsOwner()) ? Read(village, questId) : null);
			if (record == null || record.Phase != QuestPhase.Leaving)
			{
				return;
			}
			List<string> left = gone.FindAll((string member) => record.Members.Contains(member) && !record.Gone.Contains(member));
			if (record.GoAt != 0L)
			{
				left.AddRange(sailing.FindAll((string member) => record.Members.Contains(member) && !record.Gone.Contains(member) && FindMember(village, member) == null));
			}
			List<string> died = lost.FindAll((string member) => record.Members.Contains(member) && !record.Gone.Contains(member) && FindMember(village, member) == null);
			if (left.Count == 0 && died.Count == 0)
			{
				return;
			}
			record.Gone.AddRange(left);
			List<string> names = TakeOff(record, died);
			if (died.Count > 0)
			{
				Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " goes on without " + string.Join(", ", names) + " - gone from the village without leaving on it");
				TestLog.Count("Quests", "vikings lost before they left", died.Count);
			}
			if (record.Members.Count == 0)
			{
				GiveUpWaiting(village, record, "none of its vikings lived to leave on it", "its vikings dead before they left");
				return;
			}
			Write(village, record);
		}

		/// <summary>
		/// Takes vikings who never came along out of what one out on a quest remembers of it (see QuestOutcome.Companions)
		/// </summary>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <param name="names">The names of those who never came along</param>
		/// <returns>The values without them</returns>
		internal static byte[] WithoutCompanions(byte[] snapshot, List<string> names)
		{
			return(WithOutcome(snapshot, (QuestOutcome outcome) => outcome.ForgetCompanions(names)));
		}

		/// <summary>
		/// Changes how a quest goes for a viking out on it once the server knows its trip - bringing home only what the
		/// quest had time for (see QuestOutcome.Cut), and having stayed out for the morning (see QuestOutcome.StayOut)
		/// </summary>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <param name="share">The share of its work the quest gets done, from 0 to 1</param>
		/// <param name="stayed">How long its vikings stay out for the morning, in seconds</param>
		/// <returns>The values with the outcome changed</returns>
		internal static byte[] WithTrip(byte[] snapshot, float share, float stayed)
		{
			if (share >= 1f && stayed <= 0f)
			{
				return(snapshot);
			}
			return(WithOutcome(snapshot, (QuestOutcome outcome) =>
			{
				outcome.Cut(share);
				outcome.StayOut(stayed);
			}));
		}

		/// <summary>
		/// Changes the outcome noted on a viking out on a quest (see QuestOutcome)
		/// </summary>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <param name="change">Changes the outcome</param>
		/// <returns>The values with the outcome changed, or as they were when it has none</returns>
		private static byte[] WithOutcome(byte[] snapshot, System.Action<QuestOutcome> change)
		{
			VillageDeparted.VikingValues values = VillageDeparted.Decode(snapshot);
			int at = ((values != null) ? values.Bytes.FindIndex((KeyValuePair<int, byte[]> entry) => entry.Key == QuestOutcomeKey) : -1);
			QuestOutcome outcome = ((at >= 0) ? QuestOutcome.Decode(values.Bytes[at].Value) : null);
			if (outcome == null)
			{
				return(snapshot);
			}
			change(outcome);
			values.Bytes[at] = new KeyValuePair<int, byte[]>(QuestOutcomeKey, outcome.Encode());
			return(VillageDeparted.Encode(values, new HashSet<int>()));
		}

		/// <summary>
		/// Checks whether a quest can set out now - by day, after the vikings wake and before StartCutoff, or for a city's
		/// through a portal, from 5:00 once those going are up (see CityQuests.SetsOutByPortal) - and for one that's home
		/// by night, like a hunt, with daylight enough for the least work it's worth going for (see QuestRules.LeastWork),
		/// unless its road is too long for that on any day, when it's gone overnight (see QuestRules.BoundByNight). One of
		/// the Watch or a Farm Guard goes by day even through a portal, as the Adventurer taking over from them sleeps
		/// until then. One through a portal waits for a raid to be over (see WaitsForRaid)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <returns>True when it can</returns>
		private static bool CanSetOutNow(Village village, QuestRecord record)
		{
			float dayFraction = EnvMan.instance.GetDayFraction();
			bool byPortal = (record.Guard.Length == 0 && LeavesCityByPortal(village, record.Kind, record.Item));
			if (byPortal ? !CityQuests.SetsOutByPortal(dayFraction, ActivitiesOf(village, record)) : (EnvMan.IsNight() || !QuestRules.CanSetOut(dayFraction)))
			{
				return(false);
			}
			if (WaitsForRaid(village, record))
			{
				return(false);
			}
			// A quest planned before a city began to celebrate waits until it's over, unless it's home before night
			if (HeldForCelebration(village, record.Kind, record.Item))
			{
				return(false);
			}
			if (!QuestRules.HomeByNight(record.Kind))
			{
				return(true);
			}
			float there = SailedSeconds(village, record, out float back);
			there = ((there >= 0f) ? there : QuestRules.DefaultTravel);
			back = ((back >= 0f) ? back : there);
			float dayLength = EnvMan.instance.m_dayLengthSec;
			bool sails = Sails(village, record.Kind, record.Item);
			if (!QuestRules.BoundByNight(record.Kind, there, back, dayLength, sails))
			{
				// In the boats it would sail in, it can be too slow to be home before night in a city that needs it to be
				return(!village.IsCity() || !CityCelebration.HomeByNightOnly(village));
			}
			return(QuestRules.WorkBeforeNight(QuestRules.Daylight(dayFraction, dayLength, sails), there, back) >= QuestRules.LeastWork(record.Kind));
		}

		/// <summary>
		/// Checks whether a city's quest through a portal inside its walls waits for a raid on the city to be over. One
		/// going by the road waits for the gates, shut for the raid (see WaitsForGates), and one with one of the Watch or
		/// a Farm Guard is given up on instead (see GuardMayGo)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <returns>True when it waits</returns>
		private static bool WaitsForRaid(Village village, QuestRecord record)
		{
			return(record.Guard.Length == 0 && VillageRaids.On(village) && LeavesCityByPortal(village, record.Kind, record.Item));
		}

		/// <summary>
		/// Checks whether a city's quest leaves through a portal inside its walls, so it needs no open gates - by the road
		/// the server last worked out for it (see PortalKey)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>True when it does, false for a village that isn't a city</returns>
		internal static bool LeavesCityByPortal(Village village, QuestKind kind, string item)
		{
			if (village == null || village.Zdo == null || !village.IsCity())
			{
				return(false);
			}
			Vector3 portal = village.Zdo.GetVec3(PortalKey(kind, item), Vector3.zero);
			return(portal != Vector3.zero && CityBounds.Inside(village, portal));
		}

		/// <summary>
		/// Lists what the schedules of a city's vikings on a quest have them doing now, leaving out any that aren't loaded
		/// here
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="record">The quest</param>
		/// <returns>What each does</returns>
		private static List<CitySchedule.Activity> ActivitiesOf(Village village, QuestRecord record)
		{
			List<CitySchedule.Activity> activities = new List<CitySchedule.Activity>();
			foreach (ZDO zdo in MembersOf(village, record))
			{
				if (CitySchedule.Now(zdo, out CitySchedule.Activity activity))
				{
					activities.Add(activity);
				}
			}
			return(activities);
		}

		/// <summary>
		/// Lists a village's vikings on a quest, leaving out any that aren't loaded here
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest</param>
		/// <returns>Their ZDOs</returns>
		private static List<ZDO> MembersOf(Village village, QuestRecord record)
		{
			List<ZDO> members = new List<ZDO>();
			foreach (Character viking in village.Vikings())
			{
				if (viking != null && viking.m_nview != null && viking.m_nview.IsValid() && record.Members.Contains(VikingIdentity.Get(viking.m_nview.GetZDO())))
				{
					members.Add(viking.m_nview.GetZDO());
				}
			}
			return(members);
		}

		/// <summary>
		/// Checks whether a quest is home before night on any day it sets out in the morning - one of the everyday
		/// quests (see QuestRules.HomeByNight) whose road leaves daylight enough for it (see QuestRules.BoundByNight)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for</param>
		/// <returns>True when it is</returns>
		private static bool BackBeforeNight(Village village, QuestKind kind, string item)
		{
			if (!QuestRules.HomeByNight(kind))
			{
				return(false);
			}
			float there = RouteSeconds(village, kind, item, out float back);
			there = ((there >= 0f) ? there : QuestRules.DefaultTravel);
			back = ((back >= 0f) ? back : there);
			return(QuestRules.BoundByNight(kind, there, back, EnvMan.instance.m_dayLengthSec, Sails(village, kind, item)));
		}

		/// <summary>
		/// Checks whether a city keeps a quest home while it prepares for or holds a celebration (see
		/// CityCelebration.HomeByNightOnly) - any but one home before night (see BackBeforeNight) and the trip to Hildir
		/// for its fireworks
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for</param>
		/// <returns>True when it does</returns>
		private static bool HeldForCelebration(Village village, QuestKind kind, string item)
		{
			return(village.IsCity() && kind != QuestKind.BuyFireworks && CityCelebration.HomeByNightOnly(village) && !BackBeforeNight(village, kind, item));
		}

		/// <summary>
		/// Finds the trip to Hildir for the fireworks a city preparing to celebrate still has to buy (see
		/// CityFireworks.BasketFor), half of them in its color besides its finale's - going on to Haldor's for the
		/// thunderstone of its finale when it has to buy one, which is what the trip is for then, so its road is worked out
		/// apart - unless one is already out for them
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the city has</param>
		/// <returns>The quest, or null when it buys none</returns>
		private static Choice FireworksChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			if (ReadAll(village).Exists((QuestRecord record) => record.Kind == QuestKind.BuyFireworks))
			{
				return(null);
			}
			List<KeyValuePair<string, int>> basket = CityFireworks.BasketFor(village);
			if (basket.Count == 0)
			{
				return(null);
			}
			int count = 0;
			foreach (KeyValuePair<string, int> entry in basket)
			{
				count += entry.Value;
			}
			string item = (basket.Exists((KeyValuePair<string, int> entry) => entry.Key == CityFireworks.Thunderstone) ? CityFireworks.Thunderstone : ResourceBook.Fireworks);
			Choice choice = Possible(book, holdings, QuestKind.BuyFireworks, item, count);
			if (choice != null)
			{
				choice.Buys = basket;
			}
			return(choice);
		}

		/// <summary>
		/// On a village's ZDO, whether its last hunt or forage for food was a hunt, so they take turns
		/// </summary>
		public static readonly int LastHuntKey = "kriona.VikingVillages.villageLastHunt".GetStableHashCode();

		/// <summary>
		/// On a village's ZDO, whether its last quest for food was a hunt or forage, so trading for food takes its turn
		/// next while its food is still short
		/// </summary>
		public static readonly int TradeTurnKey = "kriona.VikingVillages.villageTradeTurn".GetStableHashCode();

		/// <summary>
		/// Gets the key on a village's ZDO of when it last sent vikings to buy something from Haldor, in ZNet time ticks
		/// </summary>
		/// <param name="kind">The quest that buys it</param>
		/// <returns>The key</returns>
		private static int LastBoughtKey(QuestKind kind)
		{
			return(("kriona.VikingVillages.villageLastBought." + kind).GetStableHashCode());
		}

		/// <summary>
		/// What the treasure in a village's chests has to be worth before it's taken to Haldor to sell, in coins, how much
		/// stone a quest mining it is after, and how much resin a quest for the village's torches is after (see
		/// ResinChoice)
		/// </summary>
		public const int SellAt = 100;
		private const string StoneItem = "Stone";
		private const int StoneWanted = 50;
		private const string ResinItem = "Resin";
		private const int ResinWanted = 20;

		/// <summary>
		/// How many of its item a quest started with the vv_quest command is after
		/// </summary>
		private const int ForcedAmount = 20;

		/// <summary>
		/// What a quest for food picked with no wild prey near is counted as (see Choice.CountedAs)
		/// </summary>
		private const string PreyGoneCount = "food running down and no wild prey near";

		/// <summary>
		/// A quest a village could go on - which, what for and how many, and the way it gets that
		/// </summary>
		private class Choice
		{
			public QuestKind Kind;
			public string Item = "";
			public int Amount;
			public ResourceSource Source;

			/// <summary>
			/// For a trip to Haldor, what it buys, the first first (see QuestRecord.Buys)
			/// </summary>
			public List<KeyValuePair<string, int>> Buys = new List<KeyValuePair<string, int>>();

			/// <summary>
			/// Why it was picked, for the log, when that isn't plain from the quest - or ""
			/// </summary>
			public string Why = "";

			/// <summary>
			/// For a quest for food or a second party, what it's counted as picked with under "Quests" in the test log, or ""
			/// to leave it out
			/// </summary>
			public string CountedAs = "";

			/// <summary>
			/// Whether Amount leaves out what the city's quests are bringing home, as its ledger counts it
			/// </summary>
			public bool PastComing;

			/// <summary>
			/// Whether it's a second party for something the city already has a quest out for (see SecondPartyChoice)
			/// </summary>
			public bool Second;
		}

		/// <summary>
		/// Picks a quest for a village once it has rested long enough since its last and no enemy is near - the first it
		/// can go on and spare the vikings for, of hunting or foraging when its chests hold less than a food for each of
		/// its vikings, a quest for food when its chests are low on it or its food runs down with no wild prey near (see
		/// VillageFoodChoice) - a city going on its Hunters' and Foragers' quests in place of both (see
		/// CityGatherChoice), as its low food is its meals, and buying barley or trading for its meals (see FoodTrips) -
		/// the next step of its goal, chopping trees when it's short of the wood it wants, foraging for wood when it's
		/// stranded without a stone axe (see VillageLife.Stranded), mining stone when it's out of it, going for resin when
		/// its torches need it (see ResinChoice), buying barrel hoops for its destroyed barrels or going for the coins to
		/// pay for them (see HoopsChoice), selling its treasure to Haldor,
		/// buying from him, while it has food enough, a Dverger circlet for a viking still using torches, a strength belt
		/// for one without, or wider or deeper pockets for one without (see HaldorChoice), and going for coins when it
		/// can't pay for one of those (see ShortOfCoins) - a city buying the spice it's short of ahead of all of these,
		/// then going for the coins it keeps for spice (see SpiceCoinsChoice), buying more spice to stockpile near the
		/// last (see SpiceChoice), then sending a second party for what one party won't bring enough of (see
		/// SecondPartyChoice), and going on a second quest for coins for its vikings' pockets last of all (see
		/// SecondCoinChoice) - setting out at once by day, or waiting for the morning or for the village's way out to be
		/// known, like a city's gates to open (see SetOut), and writing to the log why it picks none when an enemy holds it
		/// back (see QuestHold) or it finds none it can go on (see NoteNoPick). While enemies hold every gate of a city, but
		/// none is inside its walls, it picks only a quest leaving through a portal inside them (see WaitsForGate)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="enemies">The enemies near the village that hold its quests back (see QuestHold.Look)</param>
		private static void Pick(Village village, List<Character> enemies)
		{
			long now = NetTime.Now();
			// A city rests each of its quests on its own instead (see Plan)
			if (!village.IsCity() && !QuestRules.Rested(village.Zdo.GetLong(LastQuestKey, 0L), now, NetTime.Ticks(EnvMan.instance.m_dayLengthSec)))
			{
				return;
			}
			if (enemies.Count > 0)
			{
				// The city's PC vikings go after those at its gates whatever it picks, so its quests by the road can go again
				QuestHold.Held(village);
				List<Character> holding = QuestHold.HoldingBack(village, enemies, village.IsCity());
				if (holding.Count > 0)
				{
					NoteNoPick(village, "enemy", 1f / 24f, EnemiesPhrase(village, holding), "held back by an enemy near");
					return;
				}
			}
			if (ResourceBookGame.Get() == null)
			{
				NoteNoPick(village, "book", 1f, "the game's recipes and drops aren't loaded yet", "held back with no resource book");
				return;
			}
			Choice choice = Choose(village);
			if (choice == null && enemies.Count > 0)
			{
				NoteNoPick(village, "enemy", 1f / 24f, EnemiesPhrase(village, enemies) + " - with every gate held and no quest through a portal it could go on", "held back by an enemy near");
				return;
			}
			if (choice == null && !village.IsCity() && ReadAll(village).Count > 0)
			{
				// With one quest out, a village that grows nothing often has no second to go on
				return;
			}
			if (choice == null)
			{
				NoteNoPick(village, "none", 1f, "it found none it could go on", "none it could go on");
				return;
			}
			// The road is known before the quest is picked, so it never waits on the server once it's setting out
			if (RouteSeconds(village, choice.Kind, choice.Item) < 0f)
			{
				return;
			}
			QuestRecord record = Plan(village, choice.Kind, choice.Item, choice.Amount, choice.Source, choice.Buys, out string why, choice.Second);
			if (record == null)
			{
				NotePassedOver(village, choice, why);
				return;
			}
			// Only quests for food take turns, so one for an item, like flint for the goal, leaves them as they are
			if (IsFoodQuest(choice.Kind, choice.Item))
			{
				bool trade = (choice.Kind == QuestKind.TradeFood);
				if (!trade)
				{
					village.Zdo.Set(LastHuntKey, choice.Kind == QuestKind.Hunt);
				}
				// Trading for food takes its turn after a hunt or forage, while the food stays short
				village.Zdo.Set(TradeTurnKey, !trade);
				// How long the chests have been short of food counts again from a quest for food
				VillageLife.ForgetFoodShort(village);
			}
			if (choice.CountedAs.Length > 0)
			{
				TestLog.Count("Quests", record.Kind + " picked with " + choice.CountedAs);
			}
			// What the trip buys gives the others their turn (see PocketsTurn)
			foreach (KeyValuePair<string, int> bought in record.Buys)
			{
				QuestKind purchase = ResourceBook.PurchaseOf(bought.Key);
				if (purchase != QuestKind.None)
				{
					village.Zdo.Set(LastBoughtKey(purchase), now);
				}
			}
			bool ready = CanSetOutNow(village, record);
			Plugin.Log.LogInfo("Quest: the village at " + Coords.Of(village.Farm) + " picked " + record.Kind + (!string.IsNullOrEmpty(record.Item) ? " for " + record.Item : "") + (ResourceBook.BuysAtVillage(record.Kind) ? " for " + string.Join(", ", record.Buys.ConvertAll((KeyValuePair<string, int> buy) => buy.Value + " " + buy.Key)) : "") + " with " + string.Join(", ", record.Names) + (ready ? "" : (WaitsForRaid(village, record) ? ", waiting for the raid to be over" : ", waiting for the morning")) + ((choice.Why.Length > 0) ? " - " + choice.Why : ""));
			// One that can't set out yet, by night or while the village's way out isn't known, is noted to set out on a
			// later look (see LookAt), so it's picked only once
			if (!ready || !SetOut(village, record))
			{
				record.Phase = QuestPhase.Waiting;
				Write(village, record);
			}
		}

		/// <summary>
		/// Checks whether a quest is one for food - hunting or foraging for nothing in particular, or trading for food -
		/// rather than for an item, like a hunt for leather scraps
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" for nothing in particular</param>
		/// <returns>True when it is</returns>
		internal static bool IsFoodQuest(QuestKind kind, string item)
		{
			return(kind == QuestKind.TradeFood || ((kind == QuestKind.Hunt || kind == QuestKind.Forage) && string.IsNullOrEmpty(item)));
		}

		/// <summary>
		/// Finds a quest for food a village could go on now - hunting and foraging taking turns, the other when the one
		/// whose turn it is can't go or the village can't spare the vikings for it (see Spared). A city goes on its
		/// Hunters' and Foragers' quests instead (see CityGatherChoice), so it brings home only what its chests have room
		/// for
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="huntFirst">Whether a village tries hunting first, whichever's turn it is</param>
		/// <returns>The quest, or null when neither can go</returns>
		private static Choice FoodChoice(Village village, ResourceBook book, VillageHoldings holdings, bool huntFirst = false)
		{
			if (village.IsCity())
			{
				return(CityGatherChoice(village, book, holdings));
			}
			QuestKind kind = ((!huntFirst && village.Zdo.GetBool(LastHuntKey)) ? QuestKind.Forage : QuestKind.Hunt);
			return(Spared(village, Possible(book, holdings, kind, "", 0)) ?? Spared(village, Possible(book, holdings, ((kind == QuestKind.Hunt) ? QuestKind.Forage : QuestKind.Hunt), "", 0)));
		}

		/// <summary>
		/// Finds a quest for food for a village whose chests are low on it or whose food runs down with no wild prey near
		/// (see GoesForFood) - trading for food when it's low and trading's turn, and otherwise hunting or foraging (see
		/// FoodChoice), hunting first with no prey near. Never for a city, whose low food is its meals (see
		/// CityGatherChoice and FoodTrips)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it needs none or can go on none</returns>
		private static Choice VillageFoodChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			if (village.IsCity())
			{
				return(null);
			}
			bool foodLow = VillageLife.FoodLow(village);
			bool trapped = (foodLow && IsTrapped(village));
			// Food that keeps running short goes for more, even while its vikings find some around it to keep up with
			bool gone = (foodLow && !trapped && VillageLife.FoodGone(village));
			bool shortLong = (foodLow && !trapped && !gone && VillageLife.FoodShortLong(village));
			bool preyGone = VillageLife.PreyGone(village);
			if (!GoesForFood(foodLow, trapped, gone, shortLong, preyGone))
			{
				return(null);
			}
			string why = "";
			string countedAs = "";
			if (shortLong)
			{
				why = "its chests short of food for " + VillageArrivals.Span(VillageLife.FoodShortTime(village)) + " in all since its last quest for food";
				countedAs = "food short a long time";
			}
			else if (preyGone)
			{
				VillageLife.FoodRunsDown(village, out int held);
				why = "no wild prey that drops food near and " + held + " food, raw food included, for " + village.Eaters() + " vikings";
				countedAs = PreyGoneCount;
			}
			// Once a hunt or forage has come home and the food is still short, it takes its turn trading for food
			Choice food = ((foodLow && !trapped && village.Zdo.GetBool(TradeTurnKey)) ? Spared(village, TradeChoice(village, book, holdings)) : null);
			food = (food ?? FoodChoice(village, book, holdings, preyGone));
			if (food != null)
			{
				food.Why = why;
				food.CountedAs = countedAs;
			}
			return(food);
		}

		/// <summary>
		/// Finds a quest for food for a village that grows nothing, until it has as many out as it wants (see
		/// HungryVillages.FoodQuestsWanted) - trading for food and hunting or foraging taking turns, the other when the one
		/// whose turn it is can't go, and never two of either at once. It never trades while it can't be left
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it needs none or can go on none</returns>
		private static Choice HungryFoodChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			List<QuestRecord> foodQuests = ReadAll(village).FindAll((QuestRecord record) => IsFoodQuest(record.Kind, record.Item));
			bool runsDown = VillageLife.FoodRunsDown(village, out int held);
			if (foodQuests.Count >= HungryVillages.FoodQuestsWanted(VillageLife.FoodLow(village), runsDown))
			{
				return(null);
			}
			bool trades = (!foodQuests.Exists((QuestRecord record) => record.Kind == QuestKind.TradeFood) && !IsTrapped(village));
			bool hunts = !foodQuests.Exists((QuestRecord record) => record.Kind != QuestKind.TradeFood);
			bool tradeFirst = village.Zdo.GetBool(TradeTurnKey);
			Choice food = ((trades && tradeFirst) ? Spared(village, TradeChoice(village, book, holdings)) : null);
			food = (food ?? (hunts ? FoodChoice(village, book, holdings, VillageLife.PreyGone(village)) : null));
			food = (food ?? ((trades && !tradeFirst) ? Spared(village, TradeChoice(village, book, holdings)) : null));
			if (food != null)
			{
				food.Why = "growing nothing, with " + held + " food, raw food included, for " + village.Eaters() + " vikings";
				food.CountedAs = "nothing growing" + ((foodQuests.Count > 0) ? " and another quest for food out" : "");
			}
			return(food);
		}

		/// <summary>
		/// Checks whether a village goes on a quest for food - when its food runs down with no wild prey near, or it's low
		/// on food and can't be left, has found none around it for a while or has been short for a while in all
		/// </summary>
		/// <param name="foodLow">Whether its chests are low on food (see VillageLife.FoodLow)</param>
		/// <param name="trapped">Whether it can't be left (see IsTrapped)</param>
		/// <param name="gone">Whether it has found no food around it for a while (see VillageLife.FoodGone)</param>
		/// <param name="shortLong">Whether its chests have been short for a while in all (see
		/// VillageLife.FoodShortLong)</param>
		/// <param name="preyGone">Whether its food runs down with no wild prey near (see VillageLife.PreyGone)</param>
		/// <returns>True when it does</returns>
		internal static bool GoesForFood(bool foodLow, bool trapped, bool gone, bool shortLong, bool preyGone)
		{
			return(preyGone || (foodLow && (trapped || gone || shortLong)));
		}

		/// <summary>
		/// Finds a quest for resin for a village whose torches need it (see VillageLighting.WantsResin) - chopping trees
		/// when it's short of its wood goal too, as the trees it cuts bring resin home with the wood, and otherwise
		/// whichever quest for resin brings home the most (see MostResinChoice)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="woodShort">How much wood the village is short of its goal (see VillageLife.WoodShortOf)</param>
		/// <returns>The quest, or null when it can go on none</returns>
		private static Choice ResinChoice(Village village, ResourceBook book, VillageHoldings holdings, int woodShort)
		{
			if (!village.IsCity() && woodShort > 0)
			{
				Choice trees = Spared(village, Possible(book, holdings, QuestKind.ChopTrees, "Wood", woodShort));
				if (trees != null)
				{
					return(trees);
				}
			}
			return(MostResinChoice(village, book, holdings));
		}

		/// <summary>
		/// Finds a village's quest for resin - of hunting greylings, hunting greydwarfs from the Black Forest on, and for a
		/// city chopping trees (see GoesForResin), the one the vikings it can spare for it now can be expected to bring the
		/// most home from (see QuestGame.Expected). One it can't spare them for, or whose biome is nowhere near, is left
		/// out, so the next best goes in its place
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it can go on none</returns>
		private static Choice MostResinChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			List<KeyValuePair<Choice, float>> yields = new List<KeyValuePair<Choice, float>>();
			foreach (ResourceSource source in book.SourcesOf(ResinItem))
			{
				Choice choice = ((source.Kind == SourceKind.Quest && GoesForResin(source.Quest, village.IsCity())) ? Possible(book, holdings, source.Quest, ResinItem, ResinWanted) : null);
				if (choice == null || GoesNowhere(village, choice.Kind, choice.Item) || WaitsForGate(village, choice))
				{
					continue;
				}
				QuestRecord planned = Plan(village, choice.Kind, choice.Item, choice.Amount, choice.Source, choice.Buys, out string why);
				if (planned == null)
				{
					NotePassedOver(village, choice, why);
					continue;
				}
				RoadNoted(village, choice.Kind, choice.Item, out float there, out float back);
				yields.Add(new KeyValuePair<Choice, float>(choice, QuestGame.Expected(village, planned, choice.Source, there, back, Sails(village, choice.Kind, choice.Item))));
			}
			Choice best = QuestYield.Most(yields);
			if (best != null)
			{
				best.Why = "resin expected: " + string.Join(", ", yields.ConvertAll((KeyValuePair<Choice, float> entry) => entry.Key.Kind + " " + entry.Value.ToString("F1")));
			}
			return(best);
		}

		/// <summary>
		/// Checks whether the server has answered that a quest has nowhere to go from a village, with no ground of its
		/// biome in reach (see TravelPlanner.AskQuestRoute)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>True when it has, and false while the road hasn't been asked for</returns>
		private static bool GoesNowhere(Village village, QuestKind kind, string item)
		{
			RouteKeys(kind, item, out int there, out int _, out int _, out int _);
			return(village.Zdo.GetFloat(there, -1f) >= 0f && RouteBiome(village, kind, item) < 0);
		}

		/// <summary>
		/// Gets how long the road to a quest takes from a village as the server last answered, without asking it - or
		/// QuestRules.DefaultTravel each way when it hasn't
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="there">Set to the time there, in seconds</param>
		/// <param name="back">Set to the time back, in seconds</param>
		private static void RoadNoted(Village village, QuestKind kind, string item, out float there, out float back)
		{
			RouteKeys(kind, item, out int thereKey, out int backKey, out int _, out int _);
			there = village.Zdo.GetFloat(thereKey, QuestRules.DefaultTravel);
			back = village.Zdo.GetFloat(backKey, there);
		}

		/// <summary>
		/// Keeps a quest a village could go on when it can spare the vikings for it now (see Plan), so one it can't - like
		/// chopping trees with no axe among its vikings or in its chests - is passed over for the next rather than holding
		/// up the rest, writing why to the log (see NotePassedOver) and noting that it waits, or that it's out already
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="choice">The quest, or null</param>
		/// <returns>The quest, or null when it was null or the village can't go on it now</returns>
		private static Choice Spared(Village village, Choice choice)
		{
			Choice spared = SparedNow(village, choice);
			if (choice != null && spared == null)
			{
				(SameQuests(ReadAll(village), choice.Kind, choice.Item).Count > 0 ? outNow : passedNow).Add(choice);
			}
			return(spared);
		}

		/// <summary>
		/// Checks whether a village can go on a quest now and spare the vikings for it, writing to the log why when it
		/// can't (see Spared)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="choice">The quest, or null</param>
		/// <returns>The quest, or null when it was null or the village can't go on it now</returns>
		private static Choice SparedNow(Village village, Choice choice)
		{
			if (choice == null || WaitsForFood(village, choice) || GearHeld(village, choice))
			{
				return(null);
			}
			if (Plan(village, choice.Kind, choice.Item, choice.Amount, choice.Source, choice.Buys, out string why, choice.Second) != null)
			{
				return(WaitsForGate(village, choice) ? null : choice);
			}
			NotePassedOver(village, choice, why);
			return(null);
		}

		/// <summary>
		/// Checks whether a city's quest that spends its coins waits while it's low on food (see CityQuests.WaitsForFood
		/// and VillageLife.FoodLow), writing to the log that it's passed over (see NotePassedOver)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="choice">The quest</param>
		/// <returns>True when it waits</returns>
		private static bool WaitsForFood(Village village, Choice choice)
		{
			if (!village.IsCity() || !CityQuests.WaitsForFood(choice.Kind) || !VillageLife.FoodLow(village))
			{
				return(false);
			}
			NotePassedOver(village, choice, "the city is low on food, so it keeps its coins for food");
			return(true);
		}

		/// <summary>
		/// Checks whether a city passes over a quest going by the road, while enemies hold every one of its gates (see
		/// QuestHold.GatesHeld), for one leaving through a portal inside its walls, writing to the log that it does (see
		/// NotePassedOver). One whose road isn't known yet isn't passed over, so the server is asked for it (see Pick)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="choice">The quest</param>
		/// <returns>True when it does</returns>
		private static bool WaitsForGate(Village village, Choice choice)
		{
			if (!QuestHold.GatesHeld(village) || LeavesCityByPortal(village, choice.Kind, choice.Item) || RouteSeconds(village, choice.Kind, choice.Item) < 0f)
			{
				return(false);
			}
			NotePassedOver(village, choice, "every gate has an enemy near it");
			return(true);
		}

		/// <summary>
		/// Checks whether a village passes over a trip for circlets, belts or pockets it has the coins for, for its low
		/// food, what a city puts first or another trip taking coins along (see GearTrips.WhyWait), writing why to the log
		/// (see NotePassedOver)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="choice">The quest</param>
		/// <returns>True when it does, false for any other quest</returns>
		private static bool GearHeld(Village village, Choice choice)
		{
			if (!GearTrips.BuysGear(choice.Kind))
			{
				return(false);
			}
			string why = GearTrips.WhyWait(VillageLife.FoodLow(village), CityStandIns.AdventurersNeeded(village), ReadAll(village).Exists(TakesPurse));
			if (why.Length == 0)
			{
				return(false);
			}
			NotePassedOver(village, choice, why);
			return(true);
		}

		/// <summary>
		/// Writes to the log that a village passed over a quest it can't go on now, and why - once a game day for each
		/// quest and what it's for, since the village looks at its quest every LookInterval seconds - counting it
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="choice">The quest</param>
		/// <param name="why">Why the village can't go on it, like the vikings it can't spare (see Plan)</param>
		private static void NotePassedOver(Village village, Choice choice, string why)
		{
			GoalLedger.PassedOver(village, choice.Kind, why);
			(ZDOID, string) key = (village.Zdo.m_uid, choice.Kind + " " + choice.Item + (choice.Second ? " again" : ""));
			long now = NetTime.Now();
			if (passedOver.TryGetValue(key, out long last) && now - last < NetTime.Ticks((float)EnvMan.instance.m_dayLengthSec))
			{
				return;
			}
			passedOver[key] = now;
			TestLog.Count("Quests", choice.Kind + " passed over");
			Plugin.Log.LogInfo("Quest: the village at " + Coords.Of(village.Farm) + " passes over " + (choice.Second ? "a second " : "") + choice.Kind + (!string.IsNullOrEmpty(choice.Item) ? " for " + choice.Item : "") + " for now, as " + why);
		}

		/// <summary>
		/// Writes to the log why a village looking for a quest didn't pick one - at most once in a share of a game day for
		/// each reason, since the village looks every LookInterval seconds - counting it each time it's written, so the
		/// count reads as how many of those spans it was held back for
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="reason">The reason's key, like "enemy"</param>
		/// <param name="days">How long, in game days, before the same reason is written again</param>
		/// <param name="why">Why, for the log</param>
		/// <param name="count">What it's counted as under "Quests" in the test log</param>
		private static void NoteNoPick(Village village, string reason, float days, string why, string count)
		{
			(ZDOID, string) key = (village.Zdo.m_uid, reason);
			long now = NetTime.Now();
			if (notPicked.TryGetValue(key, out long last) && now - last < NetTime.Ticks(EnvMan.instance.m_dayLengthSec * days))
			{
				return;
			}
			notPicked[key] = now;
			TestLog.Count("Quests", count);
			Plugin.Log.LogInfo("Quest: the village at " + Coords.Of(village.Farm) + " doesn't pick a quest - " + why);
		}

		/// <summary>
		/// Writes to the log that a quest waiting to set out is held back by enemies near its village - at most once a
		/// game hour for each quest, since the village looks every LookInterval seconds - counting it each time it's
		/// written
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <param name="enemies">The enemies holding it back</param>
		private static void NoteHeldWaiting(Village village, QuestRecord record, List<Character> enemies)
		{
			(ZDOID, string) key = (village.Zdo.m_uid, "waiting " + record.Id);
			long now = NetTime.Now();
			if (notPicked.TryGetValue(key, out long last) && now - last < NetTime.Ticks(EnvMan.instance.m_dayLengthSec / 24f))
			{
				return;
			}
			notPicked[key] = now;
			TestLog.Count("Quests", "waiting quest held back by an enemy near");
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " doesn't set out yet - " + EnemiesPhrase(village, enemies));
		}

		/// <summary>
		/// How many of the enemies holding back a quest a log line describes, counting the rest (see EnemiesPhrase)
		/// </summary>
		private const int EnemiesDescribed = 3;

		/// <summary>
		/// Describes the enemies holding back a village's quests for the log - the first EnemiesDescribed of them, each
		/// with whether it's after someone (see VillageLife.AfterSomeone), and how many more there are, like "Goblin at
		/// (2155 4438 40), inside it, after someone; Deathsquito at (2301 3671 60), 23m past its edge, after no one"
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="enemies">The enemies</param>
		/// <returns>The description</returns>
		private static string EnemiesPhrase(Village village, List<Character> enemies)
		{
			return(FirstFew(enemies, (Character enemy) => EnemyPhrase(village, enemy) + ", after " + (VillageLife.AfterSomeone(enemy) ? "someone" : "no one"), EnemiesDescribed));
		}

		/// <summary>
		/// Lists the first few of a list for the log, with how many more there are, like "a; b; and 4 more"
		/// </summary>
		/// <typeparam name="T">What's listed</typeparam>
		/// <param name="all">The list</param>
		/// <param name="describe">Describes one of them</param>
		/// <param name="most">How many are described at most</param>
		/// <returns>The list, "" for an empty one</returns>
		internal static string FirstFew<T>(List<T> all, System.Converter<T, string> describe, int most)
		{
			List<string> lines = all.GetRange(0, Mathf.Min(most, all.Count)).ConvertAll(describe);
			if (all.Count > most)
			{
				lines.Add("and " + (all.Count - most) + " more");
			}
			return(string.Join("; ", lines));
		}

		/// <summary>
		/// Describes an enemy near a village for the log, with how far past the village's edge it stands, like
		/// "Goblin at (2155, 40, 4438), 30m past its edge"
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="enemy">The enemy</param>
		/// <returns>The description</returns>
		internal static string EnemyPhrase(Village village, Character enemy)
		{
			float past = village.DistanceOutside(enemy.transform.position);
			return(TestLog.Name(enemy) + ", " + ((past > 0f) ? past.ToString("F0") + "m past its edge" : "inside it"));
		}

		/// <summary>
		/// Finds a quest trading for food at another village (see FoodTrade.Villages) - for as much food as it takes to leave
		/// the chests well stocked, that its coins and treasure, or its goods to spare, pay for (see
		/// FoodTrade.BasketFor), when that's enough to be worth the trip (see FoodTrade.WorthTrip). A city
		/// trades for its own meals instead (see MealsChoice)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it can't pay for food enough or go on it</returns>
		private static Choice TradeChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			List<KeyValuePair<string, int>> basket = FoodTrade.BasketFor(village);
			if (basket.Count == 0)
			{
				return(null);
			}
			Choice trade = Possible(book, holdings, QuestKind.TradeFood, "", 0);
			if (trade == null)
			{
				return(null);
			}
			if (!FoodTrade.WorthTrip(basket))
			{
				NotePassedOver(village, trade, "it would bring home only " + FoodTrade.Count(basket) + " foods of the " + FoodTrade.TripLeast + " a trip is worth");
				return(null);
			}
			trade.Buys = basket;
			trade.Amount = FoodTrade.Count(basket);
			return(trade);
		}

		/// <summary>
		/// Finds a quest for the barrel hoops a village's destroyed barrels are built back with (see
		/// VillageBarrels.HoopsWanted) - a trip to Haldor for as many as it wants that its coins and treasure pay for, when
		/// they pay for one purchase, or else a quest for coins (see CoinChoice)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it wants no hoops or can go on neither</returns>
		private static Choice HoopsChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			int wanted = VillageBarrels.HoopsWanted(village, holdings);
			QuestRule rule = book.RuleOf(QuestKind.BuyBarrelHoops);
			int price = PriceOf(book, QuestKind.BuyBarrelHoops);
			if (wanted <= 0 || rule == null || price <= 0 || holdings.Biome < rule.MinBiome)
			{
				return(null);
			}
			int paid = Mathf.Min(VillageBarrels.PurchasesFor(wanted, rule.Stack), holdings.Coins / price);
			if (paid <= 0)
			{
				return(CoinChoice(village, book, holdings));
			}
			Choice choice = Possible(book, holdings, QuestKind.BuyBarrelHoops, ResourceBook.BarrelHoops, paid * Mathf.Max(1, rule.Stack));
			if (choice != null)
			{
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.BarrelHoops, paid) };
			}
			return(choice);
		}

		/// <summary>
		/// Finds the quest for coins a village goes on when it's short of them for what it has to buy - barrel hoops (see
		/// HoopsChoice), a circlet, strength belt or pockets (see ShortOfCoins), or a city's spice (see SpiceCoinsChoice) -
		/// the one of ResourceBook.CoinQuests worth the most to it (see ResourceBookGame.CoinQuestsFor) that it can go on
		/// and has the vikings for, with a torch or circlet when the quest goes underground
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="spared">Whether it has to spare the vikings for the quest now</param>
		/// <returns>The quest, or null when it can go on none</returns>
		private static Choice CoinChoice(Village village, ResourceBook book, VillageHoldings holdings, bool spared = true)
		{
			if (village.IsCity() && !CityTreasury.GoesForCoins(holdings.Count(ResourceBook.Coins)))
			{
				return(null);
			}
			// Until a city can keep warm, it raids anywhere but the frost caves
			bool cold = (village.IsCity() && !CityNeeds.RaidsFrostCaves(CityKind.Of(village), VillageLife.CityKeepsWarm(VillageLife.VillageChests(village))));
			foreach (QuestKind kind in ResourceBookGame.CoinQuestsFor(book, holdings.Biome))
			{
				if (cold && kind == QuestKind.RaidFrostCaves)
				{
					continue;
				}
				Choice choice = Possible(book, holdings, kind, ResourceBook.Coins, 0);
				QuestRule rule = book.RuleOf(kind);
				if (choice == null || LacksLight(rule, holdings))
				{
					continue;
				}
				// The quest the village can't spare the vikings for, whose vikings would all be expected to die, or that
				// waits for a gate, is passed over for the next
				if (!spared || (Plan(village, kind, ResourceBook.Coins, 0, choice.Source) != null && !WaitsForGate(village, choice)))
				{
					return(choice);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds a city's quest for the coins it keeps for spice, while its coins and spare treasure are worth less than
		/// those (see CitySpice.NeedsCoins) and no quest for coins is out - none until a coin chest has loaded, since a city
		/// still loading looks to have no coins
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What it has</param>
		/// <param name="spared">Whether it has to spare the vikings for the quest now</param>
		/// <returns>The quest, or null when it needs none, can go on none or isn't a city</returns>
		private static Choice SpiceCoinsChoice(Village village, ResourceBook book, VillageHoldings holdings, bool spared)
		{
			if (!village.IsCity() || CoinsOut(village))
			{
				return(null);
			}
			int purse = CityFoodTrips.PurseOf(holdings);
			Choice choice = ((CitySpice.NeedsCoins(purse) && CoinChestLoaded(village)) ? CoinChoice(village, book, holdings, spared) : null);
			if (choice != null)
			{
				choice.Why = "for spice, its coins and treasure worth " + purse + " of the " + CitySpice.CoinReserve + " it keeps for it";
			}
			return(choice);
		}

		/// <summary>
		/// Checks whether any of a city's coin chests is loaded (see CityTreasury)
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>True when one is</returns>
		private static bool CoinChestLoaded(Village city)
		{
			return(VillageLife.VillageChests(city).Exists((Container chest) =>
			{
				string role = CityChests.RoleNameOf(chest);
				return(System.Array.Exists(CityTreasury.CoinChests, (int index) => role == CityChests.RoleName(CityTreasury.Building, index)));
			}));
		}

		/// <summary>
		/// Checks whether one of a village's quests for coins is out or waiting to set out
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when one is</returns>
		private static bool CoinsOut(Village village)
		{
			return(ReadAll(village).Exists((QuestRecord record) => record.Item == ResourceBook.Coins));
		}

		/// <summary>
		/// Checks whether a village has rested since its last quest for coins came back (see GearTrips.CoinRest)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it has</returns>
		private static bool CoinsRested(Village village)
		{
			return(System.Array.TrueForAll(ResourceBook.CoinQuests, (QuestKind kind) => Rested(village, kind, ResourceBook.Coins, GearTrips.CoinRest(village.IsCity()))));
		}

		/// <summary>
		/// Checks whether a village weighs a quest among those for resin by how much it brings home - any of them for a
		/// city, whose Woodcutters chop trees for it, and all but chopping trees for the rest, who cut them for resin only
		/// when they're short of wood too (see ResinChoice)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="city">Whether the village is a city</param>
		/// <returns>True when it does</returns>
		internal static bool GoesForResin(QuestKind kind, bool city)
		{
			return(city || kind != QuestKind.ChopTrees);
		}

		/// <summary>
		/// Makes the quest a plan step goes on, when the step is a quest - a trip to Haldor buying as much of what it's
		/// for, like Ymir flesh, as is wanted that the village's coins and treasure pay for
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="step">The step, or null</param>
		/// <returns>The quest, or null when the step isn't one</returns>
		private static Choice StepChoice(ResourceBook book, VillageHoldings holdings, PlanStep step)
		{
			if (step == null || step.Kind != StepKind.Quest || step.Source == null)
			{
				return(null);
			}
			Choice choice = new Choice { Kind = step.Quest, Item = (step.Item ?? ""), Amount = step.Amount, Source = step.Source };
			QuestRule bought = book.RuleOf(step.Quest);
			if (ResourceBook.IsPurchase(step.Quest) && !ResourceBook.BuysPockets(step.Quest) && bought != null)
			{
				int paid = GoalPurchases(step.Amount, bought.Stack, holdings.Coins, bought.Coins);
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.Bought(step.Quest), paid) };
			}
			return(choice);
		}

		/// <summary>
		/// Finds the first quest for what a city's crafters keep that it's short of (see CityNeeds.Crafts), each worked
		/// back to the first thing it lacks
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What it has</param>
		/// <returns>The quest, or null when it wants nothing a quest goes for, or can spare no vikings for one</returns>
		private static Choice CraftsChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			foreach (KeyValuePair<string, int> wanted in CityNeeds.Crafts(CityKind.Of(village), holdings))
			{
				PlanStep step = ResourcePlanner.Next(book, holdings, wanted.Key, wanted.Value);
				if (step.Kind == StepKind.Impossible)
				{
					NoteCantGet(village, wanted.Key, step);
					continue;
				}
				Choice craft = Spared(village, StepChoice(book, holdings, step));
				if (craft != null)
				{
					return(craft);
				}
			}
			return(null);
		}

		/// <summary>
		/// Writes to the log that a city passed over what its crafters keep because something it takes can't be got, like
		/// the bloodbags of a medium healing mead base with no quest that brings them - once a game day for each item, since
		/// the city looks at its quest every LookInterval seconds - counting it
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="item">What its crafters keep, by prefab name</param>
		/// <param name="step">The plan's step, Impossible</param>
		private static void NoteCantGet(Village village, string item, PlanStep step)
		{
			(ZDOID, string) key = (village.Zdo.m_uid, "Craft " + item);
			long now = NetTime.Now();
			if (passedOver.TryGetValue(key, out long last) && now - last < NetTime.Ticks((float)EnvMan.instance.m_dayLengthSec))
			{
				return;
			}
			passedOver[key] = now;
			TestLog.Count("City crafts not gone for, by what they lacked", item + " (no " + step.Item + ")");
			Plugin.Log.LogInfo("Quest: the village at " + Coords.Of(village.Farm) + " passes over " + item + " for now, as it can't get " + step.Item + " - " + step.Reason);
		}

		/// <summary>
		/// Finds a quest for a city's Hunters or Foragers - a hunt while it needs lox or deer meat past what its quests
		/// are bringing home (see CityNeeds.Hunt and CityNeeds.HuntDeer), for the one it has the smaller share of first
		/// and leaving Hunters for the other (see CityQuests.HuntParty), then a harbor's sap while it's low on it or its
		/// goal takes more (see CityNeeds.SapLow), then a forage for the first plant its chests have room for (see
		/// CityNeeds.Forage). These quests are the only way they get any of them, since a city's Hunters hunt nothing past
		/// its ground and its Foragers pick nothing wild at home. A hunt or forage goes only with its profession (see
		/// CityQuests), so neither takes anyone from the city's other quests
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the city has</param>
		/// <returns>The quest, or null when it needs neither or can't spare the vikings for it</returns>
		private static Choice CityGatherChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			CityLedger ledger = CityLedger.Of(village);
			int deerMeat = CityNeeds.HuntDeer(ledger);
			List<Choice> hunts = new List<Choice>();
			if (CityNeeds.Hunt(ledger) > 0)
			{
				hunts.Add(Possible(book, holdings, QuestKind.Hunt, "", 0));
			}
			if (deerMeat > 0)
			{
				bool first = (CityNeeds.DeerMeatShare(ledger) <= CityNeeds.LoxMeatShare(ledger));
				hunts.Insert((first ? 0 : hunts.Count), PastComing(Possible(book, holdings, QuestKind.Hunt, CityFood.DeerMeat, deerMeat)));
			}
			foreach (Choice possible in hunts)
			{
				Choice hunt = Spared(village, possible);
				if (hunt != null)
				{
					return(hunt);
				}
			}
			PlanStep goal = VillageLife.CurrentGoalStep(village);
			if (CityNeeds.SapLow(ledger) || (goal != null && goal.Kind == StepKind.Quest && goal.Quest == QuestKind.CollectSap))
			{
				Choice sap = Spared(village, SapChoice(book, holdings));
				if (sap != null)
				{
					return(sap);
				}
			}
			foreach (KeyValuePair<string, int> plant in CityNeeds.Forage(ledger))
			{
				Choice forage = Spared(village, PastComing(Possible(book, holdings, QuestKind.Forage, plant.Key, plant.Value)));
				if (forage != null)
				{
					return(forage);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds a city's trip to a Plains village to buy barley, when its barley is short of what its fields hold back to
		/// replant every barley spot with, so its windmills grind none - as much as it's short of, less what its quests are
		/// bringing home, that its coins past those kept for spice pay for (see FoodTrade.BarleyToBuy) - unless a trip for
		/// it is already out
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What it has</param>
		/// <returns>The quest, or null when it buys none</returns>
		private static Choice BarleyChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			CityLedger ledger = CityLedger.Of(village);
			if (ledger == null || ReadAll(village).Exists((QuestRecord record) => record.Kind == QuestKind.BuyBarley))
			{
				return(null);
			}
			int count = FoodTrade.BarleyToBuy(ledger.Usable(FoodTrade.Barley), CityLedger.Get(ledger.HeldBack, FoodTrade.Barley), CityLedger.Get(ledger.OnTheWay, FoodTrade.Barley), CitySpice.PastReserve(holdings.Count(ResourceBook.Coins)));
			if (count <= 0)
			{
				return(null);
			}
			Choice choice = Possible(book, holdings, QuestKind.BuyBarley, "", count);
			if (choice != null)
			{
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(FoodTrade.Barley, count) };
			}
			return(choice);
		}

		/// <summary>
		/// Finds a city's trip to the Bog Witch for the spice its feasts take - while it's short of it, for as much as
		/// brings it up to a week's (see CitySpice.SetsNeeded), or with plenty of coins, for its stockpile (see
		/// CitySpice.SetsToStockpile) - unless one is already out
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What it has</param>
		/// <param name="stockpile">Whether it's for the stockpile rather than for want of spice</param>
		/// <returns>The quest, or null when it buys none or isn't a city</returns>
		private static Choice SpiceChoice(Village village, ResourceBook book, VillageHoldings holdings, bool stockpile)
		{
			if (!village.IsCity())
			{
				return(null);
			}
			CitySpice.Feasts spice = CitySpice.For(CityKind.BaseOf(village.Zdo));
			QuestRule rule = book.RuleOf(spice.Trip);
			if (rule == null || ReadAll(village).Exists((QuestRecord record) => record.Kind == spice.Trip))
			{
				return(null);
			}
			int held = holdings.Count(spice.Item);
			int purse = CityFoodTrips.PurseOf(holdings);
			int sets = (stockpile ? CitySpice.SetsToStockpile(spice, held, rule.Stack, rule.Coins, holdings.Count(ResourceBook.Coins), purse) : CitySpice.SetsNeeded(spice, held, rule.Stack, rule.Coins, purse));
			// What it costs is checked here, since the coins the rest of the quests go by leave out those kept for spice
			Choice choice = ((sets > 0) ? Possible(book, holdings, spice.Trip, spice.Item, sets * rule.Stack, false) : null);
			if (choice != null)
			{
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(spice.Item, sets) };
				choice.Why = "for " + sets + " sets of " + rule.Stack + " at " + rule.Coins + " coins, with " + held + " held" + (stockpile ? ", to stockpile" : "");
			}
			return(choice);
		}

		/// <summary>
		/// Finds a harbor's trip to a Plains village for the barley, carrots and honey it's low on (see
		/// MistlandsSupplies.Basket), paid for with its coins and spare treasure past those kept for spice - unless one is
		/// already out
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What it has</param>
		/// <returns>The quest, or null when it buys none or isn't a harbor</returns>
		private static Choice SuppliesChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			CityLedger ledger = (CityKind.IsHarbor(village) ? CityLedger.Of(village) : null);
			if (ledger == null || ReadAll(village).Exists((QuestRecord record) => record.Kind == QuestKind.BuySupplies))
			{
				return(null);
			}
			List<KeyValuePair<string, int>> basket = MistlandsSupplies.Basket((string item) => MistlandsSupplies.Held(ledger, item), CitySpice.PastReserve(CityFoodTrips.PurseOf(holdings)), FoodTrade.PriceOf);
			Choice choice = ((basket.Count > 0) ? Possible(book, holdings, QuestKind.BuySupplies, "", FoodTrade.Count(basket)) : null);
			if (choice != null)
			{
				choice.Buys = basket;
				choice.Why = "for " + string.Join(", ", basket.ConvertAll((KeyValuePair<string, int> supply) => supply.Value + " " + supply.Key + " with " + MistlandsSupplies.Held(ledger, supply.Key) + " held"));
			}
			return(choice);
		}

		/// <summary>
		/// Finds a harbor's trip to Haldor for its Fishers' bait while it's low on it (see MistlandsSupplies.BaitSets), paid
		/// for with its coins and spare treasure past those kept for spice - unless one is already out
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What it has</param>
		/// <returns>The quest, or null when it buys none or isn't a harbor</returns>
		private static Choice BaitChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			CityLedger ledger = (CityKind.IsHarbor(village) ? CityLedger.Of(village) : null);
			QuestRule rule = book.RuleOf(QuestKind.BuyBait);
			if (ledger == null || rule == null || ReadAll(village).Exists((QuestRecord record) => record.Kind == QuestKind.BuyBait))
			{
				return(null);
			}
			int held = MistlandsSupplies.Held(ledger, MistlandsSupplies.Bait);
			int sets = MistlandsSupplies.BaitSets(held, rule.Stack, rule.Coins, CitySpice.PastReserve(CityFoodTrips.PurseOf(holdings)));
			// What it costs is checked here, with the treasure it sells as well as its coins
			Choice choice = ((sets > 0) ? Possible(book, holdings, QuestKind.BuyBait, MistlandsSupplies.Bait, sets * rule.Stack, false) : null);
			if (choice != null)
			{
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(MistlandsSupplies.Bait, sets) };
				choice.Why = "for " + sets + " sets of " + rule.Stack + " at " + rule.Coins + " coins, with " + held + " held";
			}
			return(choice);
		}

		/// <summary>
		/// Finds a harbor's raid on an infested mine for the royal jelly or blood clots it wants (see HarborMines.Wanted),
		/// with a torch or circlet for the dark - unless a raid on one is already out, whatever it's for, since each brings
		/// home both
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What it has</param>
		/// <param name="onlyLow">Whether it goes only while it's low on one of them</param>
		/// <returns>The quest, or null when it wants neither or isn't a harbor</returns>
		private static Choice MineChoice(Village village, ResourceBook book, VillageHoldings holdings, bool onlyLow)
		{
			CityLedger ledger = (CityKind.IsHarbor(village) ? CityLedger.Of(village) : null);
			if (ledger == null || LacksLight(book.RuleOf(QuestKind.RaidInfestedMines), holdings) || ReadAll(village).Exists((QuestRecord record) => record.Kind == QuestKind.RaidInfestedMines))
			{
				return(null);
			}
			HarborMines.Find? wanted = HarborMines.Wanted((string item) => MistlandsSupplies.Held(ledger, item), out bool low);
			if (wanted == null || (onlyLow && !low))
			{
				return(null);
			}
			int held = MistlandsSupplies.Held(ledger, wanted.Value.Item);
			Choice choice = Possible(book, holdings, QuestKind.RaidInfestedMines, wanted.Value.Item, wanted.Value.Kept - held);
			if (choice != null)
			{
				choice.PastComing = true;
				choice.Why = "with " + held + " held of the " + wanted.Value.Kept + " it keeps" + (low ? ", and low on it" : "");
			}
			return(choice);
		}

		/// <summary>
		/// Finds an Ashlands city's raid on a charred fortress for the charred bones its shield generators burn (see
		/// CityShields.ToRaidFor) - unless a raid on one is already out, whatever it's for, since each brings bones home
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What it has</param>
		/// <param name="onlyLow">Whether it goes only while it's low on them</param>
		/// <returns>The quest, or null when it wants none or isn't an Ashlands city</returns>
		private static Choice ShieldFuelChoice(Village village, ResourceBook book, VillageHoldings holdings, bool onlyLow)
		{
			CityLedger ledger = ((village.IsCity() && CityKind.BaseOf(village.Zdo) == CityKind.Ashlands) ? CityLedger.Of(village) : null);
			if (ledger == null || ReadAll(village).Exists((QuestRecord record) => record.Kind == QuestKind.RaidCharredFortresses))
			{
				return(null);
			}
			int held = MistlandsSupplies.Held(ledger, CityShields.Fuel);
			int wanted = CityShields.ToRaidFor(held, out bool low);
			Choice choice = ((wanted > 0 && (low || !onlyLow)) ? Possible(book, holdings, QuestKind.RaidCharredFortresses, CityShields.Fuel, wanted) : null);
			if (choice != null)
			{
				choice.PastComing = true;
				choice.Why = "with " + held + " held of the " + CityShields.Kept + " it keeps" + (low ? ", and low on them" : "");
			}
			return(choice);
		}

		/// <summary>
		/// Checks whether a village has neither a torch nor a circlet for a quest that goes underground
		/// </summary>
		/// <param name="rule">The quest's rule</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>True when the quest takes a light and it has none</returns>
		private static bool LacksLight(QuestRule rule, VillageHoldings holdings)
		{
			return(rule.NeedsLight && holdings.Count(ResourceBook.Torch) <= 0 && holdings.Count(ResourceBook.Circlet) <= 0);
		}

		/// <summary>
		/// Finds a city's trip to a Plains village to trade for food while it's low on food - for as many of its own meals
		/// as bring it back to 3 days of them, less those on their way home, that its coins and spare treasure past those
		/// kept for spice pay for (see CityFoodTrips) - when that's enough to be worth the trip
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the city has</param>
		/// <param name="ledger">The city's ledger</param>
		/// <returns>The quest, or null when it trades for none</returns>
		private static Choice MealsChoice(ResourceBook book, VillageHoldings holdings, CityLedger ledger)
		{
			List<KeyValuePair<string, int>> basket = CityFoodTrips.BasketFor(ledger, CityWorkOrders.MealsToBuy(ledger), CitySpice.PastReserve(CityFoodTrips.PurseOf(holdings)));
			int count = FoodTrade.Count(basket);
			Choice choice = ((count >= CityFoodTrips.MealsLeast) ? Possible(book, holdings, QuestKind.TradeFood, "", count) : null);
			if (choice != null)
			{
				choice.Buys = basket;
			}
			return(choice);
		}

		/// <summary>
		/// Finds a city's trips for food that go with its Merchant, for barley (see BarleyChoice) and for meals (see
		/// MealsChoice) - whichever brings home more food for the time it takes first (see CityFoodTrips.BarleyFirst), and
		/// neither while one of them is out, since they share the Merchant
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the city has</param>
		/// <returns>The quests, first first, none when it wants neither</returns>
		private static List<Choice> FoodTrips(Village village, ResourceBook book, VillageHoldings holdings)
		{
			List<Choice> trips = new List<Choice>();
			CityLedger ledger = CityLedger.Of(village);
			if (ledger == null || ReadAll(village).Exists((QuestRecord record) => ResourceBook.BuysAtVillage(record.Kind)))
			{
				return(trips);
			}
			Choice barley = BarleyChoice(village, book, holdings);
			Choice meals = MealsChoice(book, holdings, ledger);
			if (barley != null)
			{
				trips.Add(barley);
			}
			if (meals != null)
			{
				bool first = (barley != null && !CityFoodTrips.BarleyFirst(barley.Amount, TripSeconds(village, barley.Kind), meals.Amount, TripSeconds(village, meals.Kind)));
				trips.Insert((first ? 0 : trips.Count), meals);
			}
			return(trips);
		}

		/// <summary>
		/// Works out how long a trip to buy at another village takes, there and back with its work there - going by
		/// QuestRules.DefaultTravel each way while the server hasn't answered about its road
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="kind">The quest</param>
		/// <returns>The time, in seconds</returns>
		private static float TripSeconds(Village village, QuestKind kind)
		{
			float there = RouteSeconds(village, kind, "", out float back);
			float road = ((there >= 0f && back >= 0f) ? there + back : 2f * QuestRules.DefaultTravel);
			return(road + QuestRules.ActiveSeconds(kind));
		}

		/// <summary>
		/// Checks whether a city has a quest for its Adventurers that it puts ahead of its goal (see Choose) - buying the
		/// spice, barley or harbor's supplies it's short of, going for the coins it keeps for spice, a celebration's
		/// fireworks, what keeping warm takes, the royal jelly or blood clots a harbor is low on, or the charred bones an
		/// Ashlands city is - whether or not it can spare the vikings for it now
		/// </summary>
		/// <param name="village">The city, run by this client</param>
		/// <returns>True when it has</returns>
		internal static bool AdventurersNeeded(Village village)
		{
			ResourceBook book = ResourceBookGame.Get();
			if (book == null || !village.IsCity())
			{
				return(false);
			}
			VillageHoldings holdings = VillageLife.HoldingsOf(village);
			if (TakesAdventurers(SpiceChoice(village, book, holdings, false)) || (CoinsRested(village) && TakesAdventurers(SpiceCoinsChoice(village, book, holdings, false))) || TakesAdventurers(BarleyChoice(village, book, holdings)) || TakesAdventurers(SuppliesChoice(village, book, holdings)) || TakesAdventurers(BaitChoice(village, book, holdings)) || TakesAdventurers(FireworksChoice(village, book, holdings)) || TakesAdventurers(MineChoice(village, book, holdings, true)) || TakesAdventurers(ShieldFuelChoice(village, book, holdings, true)))
			{
				return(true);
			}
			KeyValuePair<string, int>? warmth = CityNeeds.Warmth(village, holdings);
			return(warmth != null && TakesAdventurers(StepChoice(book, holdings, ResourcePlanner.Next(book, holdings, warmth.Value.Key, warmth.Value.Value))));
		}

		/// <summary>
		/// Checks whether a city's quest goes with its Adventurers
		/// </summary>
		/// <param name="choice">The quest, or null</param>
		/// <returns>True when it does</returns>
		private static bool TakesAdventurers(Choice choice)
		{
			return(choice != null && CityQuests.Goes(choice.Kind, CityProfessions.Profession.Adventurer));
		}

		/// <summary>
		/// Finds the first quest a village could go on now and spare the vikings for, passing over the rest (see Pick and
		/// Spared)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <returns>The quest, or null when there's none</returns>
		private static Choice Choose(Village village)
		{
			ResourceBook book = ResourceBookGame.Get();
			if (book == null)
			{
				return(null);
			}
			passedNow.Clear();
			outNow.Clear();
			VillageHoldings holdings = VillageLife.HoldingsOf(village);
			// A city short of the spice its feasts take goes for it ahead of everything, however low its food is
			Choice spice = Spared(village, SpiceChoice(village, book, holdings, false));
			if (spice != null)
			{
				return(spice);
			}
			// Then for the coins its next spice costs, once it has rested since its last quest for coins
			Choice spiceCoins = (CoinsRested(village) ? SpiceCoinsChoice(village, book, holdings, true) : null);
			if (spiceCoins != null)
			{
				return(spiceCoins);
			}
			bool growsNothing = HungryVillages.GrowsNothing(village);
			// Nearly out of food, it goes for more even with prey or food around it, so its wounded have something to heal on
			if (!growsNothing && VillageLife.FoodScarce(village))
			{
				Choice scarce = FoodChoice(village, book, holdings);
				if (scarce != null)
				{
					return(scarce);
				}
			}
			// A village goes for food ahead of its goal, as its vikings have little health without it
			Choice food = (growsNothing ? HungryFoodChoice(village, book, holdings) : VillageFoodChoice(village, book, holdings));
			if (food != null)
			{
				return(food);
			}
			// Of a village's two quests, at least one is for food
			if (!village.IsCity() && ReadAll(village).Exists((QuestRecord record) => !IsFoodQuest(record.Kind, record.Item)))
			{
				return(null);
			}
			// A city keeps warm ahead of its goal - the lox capes the Weaver makes (see CityNeeds) - and
			// buys the fireworks for a celebration ahead of both, but while its food is low its hunts and forages come
			// first (see CityNeeds.FoodFirst), and its Merchant's trips for the barley it's short of to replant its fields
			// with and for meals while its food is low come ahead of both (see FoodTrips)
			if (village.IsCity())
			{
				if (CityNeeds.FoodFirst(CityLedger.Of(village)))
				{
					Choice hungry = CityGatherChoice(village, book, holdings);
					if (hungry != null)
					{
						return(hungry);
					}
				}
				foreach (Choice trip in FoodTrips(village, book, holdings))
				{
					if (Spared(village, trip) != null)
					{
						return(trip);
					}
				}
				// A harbor's trips for what the Mistlands have none of (see MistlandsSupplies)
				Choice supplies = Spared(village, SuppliesChoice(village, book, holdings)) ?? Spared(village, BaitChoice(village, book, holdings));
				if (supplies != null)
				{
					return(supplies);
				}
				Choice fireworks = Spared(village, FireworksChoice(village, book, holdings));
				if (fireworks != null)
				{
					return(fireworks);
				}
				KeyValuePair<string, int>? warmth = CityNeeds.Warmth(village, holdings);
				Choice warm = ((warmth != null) ? Spared(village, StepChoice(book, holdings, ResourcePlanner.Next(book, holdings, warmth.Value.Key, warmth.Value.Value))) : null);
				if (warm != null)
				{
					return(warm);
				}
				Choice gather = CityGatherChoice(village, book, holdings);
				if (gather != null)
				{
					return(gather);
				}
				Choice lowWood = (CityNeeds.WoodLow(CityLedger.Of(village)) ? CityWoodChoice(village, book, holdings) : null);
				if (lowWood != null)
				{
					return(lowWood);
				}
				// A harbor nearly out of royal jelly or blood clots raids a mine for them (see HarborMines), and an Ashlands
				// city nearly out of charred bones a fortress (see CityShields)
				Choice lowRaid = Spared(village, MineChoice(village, book, holdings, true)) ?? Spared(village, ShieldFuelChoice(village, book, holdings, true));
				if (lowRaid != null)
				{
					return(lowRaid);
				}
			}
			// Low on wood, a village goes chopping trees ahead of its goal - a city goes by its ledger above
			int woodShort = VillageLife.WoodShortOf(village);
			bool woodLow = (woodShort > 0 && WoodRules.Low(VillageLife.WoodGoal - woodShort, VillageLife.WoodGoal));
			if (woodLow)
			{
				Choice wood = Spared(village, Possible(book, holdings, QuestKind.ChopTrees, "Wood", woodShort));
				if (wood != null)
				{
					return(wood);
				}
			}
			Choice goal = Spared(village, StepChoice(book, holdings, VillageLife.CurrentGoalStep(village)));
			if (goal != null)
			{
				return(goal);
			}
			// Short of the wood it wants in its chests, it goes chopping trees for the rest, unless it couldn't just now
			if (woodShort > 0 && !woodLow)
			{
				Choice wood = Spared(village, Possible(book, holdings, QuestKind.ChopTrees, "Wood", woodShort));
				if (wood != null)
				{
					return(wood);
				}
			}
			// Stranded with no axe and too little wood to make one, it forages for wood, in its own biome when branches lie
			// there and otherwise in an easier one's (see QuestLoot.BranchWood) - unless it's in the Meadows with wood lying
			// about, which its vikings stock the chests with instead (see VillageLife.Stranded)
			if (VillageLife.Stranded(village) && (holdings.Biome != ResourceBook.Meadows || !VillageLife.WoodNear(village)))
			{
				Choice forage = Spared(village, Possible(book, holdings, QuestKind.Forage, QuestLoot.BranchWood, VillageLife.StoneAxeWood()));
				if (forage != null)
				{
					return(forage);
				}
			}
			// Stone is gathered loose around the village, so it's mined once there's none left to pick up
			if ((VillageLife.ChestStoneOf(village) < VillageLife.StoneLow && IsTrapped(village)) || VillageLife.OutOfStone(village))
			{
				Choice stone = Spared(village, Possible(book, holdings, QuestKind.MineStone, StoneItem, StoneWanted));
				if (stone != null)
				{
					return(stone);
				}
			}
			if (VillageLighting.WantsResin(village))
			{
				Choice resin = ResinChoice(village, book, holdings, woodShort);
				if (resin != null)
				{
					return(resin);
				}
			}
			// A Mistlands village with a wisp for its next torch but no Yggdrasil wood goes chopping for the wood
			int torchWood = VillageLighting.WispTorchWoodShort(village, holdings);
			if (torchWood > 0)
			{
				Choice yggdrasil = Spared(village, Possible(book, holdings, QuestKind.ChopTrees, VillageWisps.WoodItem, torchWood));
				if (yggdrasil != null)
				{
					return(yggdrasil);
				}
			}
			if (village.IsCity())
			{
				Choice crafts = CraftsChoice(village, book, holdings);
				if (crafts != null)
				{
					return(crafts);
				}
				Choice raid = Spared(village, MineChoice(village, book, holdings, false)) ?? Spared(village, ShieldFuelChoice(village, book, holdings, false));
				if (raid != null)
				{
					return(raid);
				}
			}
			Choice hoops = Spared(village, HoopsChoice(village, book, holdings));
			if (hoops != null)
			{
				return(hoops);
			}
			if (village.IsCity() ? CityTreasury.Sells(TreasureFull(village), holdings.Count(ResourceBook.Coins)) : TreasureValue(holdings) >= SellAt)
			{
				Choice sell = Spared(village, Possible(book, holdings, QuestKind.SellTreasure, "", 0));
				if (sell != null)
				{
					return(sell);
				}
			}
			// A city sells its excess (see CityExcess.Kept), to a wandering merchant when one is in town and on a quest
			// through the hub otherwise, one at a time and a day apart at most (see QuestRules.ExcessRest), until all its
			// coin chests are full (see CityTreasury.GoesToSell)
			bool excessOut = ReadAll(village).Exists((QuestRecord record) => record.Kind == QuestKind.SellExcess);
			if (village.IsCity() && CityTreasury.GoesToSell(holdings.Count(ResourceBook.Coins)) && !excessOut && !VillageLife.MerchantIn(village) && Rested(village, QuestKind.SellExcess) && CityExcess.Of(village).Count > 0)
			{
				Choice excess = Spared(village, Possible(book, holdings, QuestKind.SellExcess, "", 0));
				if (excess != null)
				{
					return(excess);
				}
			}
			// The vikings' gear is paid for only with what the chests hold, less what a city keeps back (see
			// GearTrips.Budget)
			VillageHoldings purse = holdings.Copy();
			purse.Coins = holdings.GearBudget;
			Choice gear = HaldorChoice(village, book, purse);
			if (gear != null)
			{
				return(gear);
			}
			if (ShortOfCoins(village, book, purse))
			{
				Choice coins = CoinChoice(village, book, holdings);
				if (coins != null)
				{
					return(coins);
				}
			}
			return(Spared(village, SpiceChoice(village, book, holdings, true)) ?? Spared(village, TarChoice(village, book, holdings)) ?? Spared(village, SpareSapChoice(village, book, holdings)) ?? CityWoodChoice(village, book, holdings) ?? SecondPartyChoice(village, book, holdings) ?? SecondCoinChoice(village, book, holdings, purse));
		}

		/// <summary>
		/// Counts the PC vikings on a village's quests, those still home to set out included - one it can't tell counts as
		/// one
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="records">Its quests</param>
		/// <returns>How many</returns>
		private static int PCsOnQuests(Village village, List<QuestRecord> records)
		{
			Dictionary<string, bool> homeNPCs = new Dictionary<string, bool>();
			foreach (Character viking in village.Vikings())
			{
				if (viking != null && viking.m_nview != null && viking.m_nview.IsValid())
				{
					homeNPCs[VikingIdentity.Get(viking.m_nview.GetZDO())] = VikingCore.IsNPCViking(viking);
				}
			}
			int pcs = 0;
			foreach (QuestRecord record in records)
			{
				for (int i = 0; i < record.Members.Count; i++)
				{
					if (!homeNPCs.TryGetValue(record.Members[i], out bool npc))
					{
						npc = (i < record.Professions.Count && record.Professions[i].NPC);
					}
					pcs += (npc ? 0 : 1);
				}
			}
			return(pcs);
		}

		/// <summary>
		/// Lists a village's quests of a kind for the same thing
		/// </summary>
		/// <param name="records">The village's quests</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" or null</param>
		/// <returns>Those of them that are</returns>
		private static List<QuestRecord> SameQuests(List<QuestRecord> records, QuestKind kind, string item)
		{
			return(records.FindAll((QuestRecord record) => record.Kind == kind && record.Item == (item ?? "")));
		}

		/// <summary>
		/// Marks a quest as one whose amount leaves out what the city's quests are bringing home (see Choice.PastComing)
		/// </summary>
		/// <param name="choice">The quest, or null</param>
		/// <returns>The same quest</returns>
		private static Choice PastComing(Choice choice)
		{
			if (choice != null)
			{
				choice.PastComing = true;
			}
			return(choice);
		}

		/// <summary>
		/// Finds a second party for the first quest a city wants that's out already, when what its quests are bringing home
		/// leaves it short (see SecondParties) and it can spare a whole party. It's picked after every other quest, and
		/// only when it leaves enough vikings for those still waiting (see LeavesOthers)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it isn't a city or sends no second party now</returns>
		private static Choice SecondPartyChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			CityLedger ledger = CityLedger.Of(village);
			if (ledger == null)
			{
				return(null);
			}
			List<QuestRecord> records = ReadAll(village);
			foreach (Choice choice in outNow)
			{
				if (!SecondParties.Allows(choice.Kind, choice.Item) || !SecondParties.CanJoin(SameQuests(records, choice.Kind, choice.Item)))
				{
					continue;
				}
				// A city's hunt for nothing in particular is for lox meat, or a harbor's seeker and hare meat (see
				// CityNeeds.Hunt)
				bool unnamed = (choice.Kind == QuestKind.Hunt && string.IsNullOrEmpty(choice.Item));
				string[] items = (unnamed ? System.Array.ConvertAll(CityFood.Hunted(CityFood.CityOf(ledger.Diet)), (KeyValuePair<string, string> meat) => meat.Key) : new[] { choice.Item });
				int lacking = (unnamed ? ledger.LoxMeatShort : choice.Amount + (choice.PastComing ? CityLedger.Get(ledger.OnTheWay, choice.Item) : 0));
				foreach (string wanted in items)
				{
					lacking = SecondParties.StillShort(records, wanted, lacking);
				}
				if (lacking <= 0)
				{
					continue;
				}
				string item = string.Join(" and ", items);
				choice.Second = true;
				choice.Amount = (unnamed ? choice.Amount : lacking);
				if (SparedNow(village, choice) != null && LeavesOthers(village, book, holdings, records, choice))
				{
					choice.Why = "a second party, with " + lacking + " " + item + " still wanted past what's on its way home";
					choice.CountedAs = "a party already out";
					return(choice);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a second party leaves enough vikings free for the city's other quests - for each that waits and
		/// that any of the party goes on, as many as it takes, and with an Adventurer in the party, one more for the
		/// Merchant's next trip and no quest the city puts ahead of its goal waiting for them - writing to the log when it
		/// doesn't
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the city has</param>
		/// <param name="records">The city's quests</param>
		/// <param name="choice">The second party's quest</param>
		/// <returns>True when it does</returns>
		private static bool LeavesOthers(Village village, ResourceBook book, VillageHoldings holdings, List<QuestRecord> records, Choice choice)
		{
			QuestRecord planned = Plan(village, choice.Kind, choice.Item, choice.Amount, choice.Source, choice.Buys, out string _, true);
			if (planned == null)
			{
				return(false);
			}
			HashSet<string> questing = CityStandIns.Questing(records);
			questing.UnionWith(planned.Members);
			List<ZDO> vikings = village.Vikings().FindAll((Character viking) => viking != null && !viking.IsDead() && viking.m_nview != null && viking.m_nview.IsValid()).ConvertAll((Character viking) => viking.m_nview.GetZDO());
			List<ZDO> going = vikings.FindAll((ZDO zdo) => planned.Members.Contains(VikingIdentity.Get(zdo)));
			if (going.Exists((ZDO zdo) => CityProfessions.OwnOf(zdo) == CityProfessions.Profession.Adventurer) && (CityStandIns.AdventurersNeeded(village) || !village.Vikings().Exists((Character viking) => FreeAdventurer(village, viking, questing))))
			{
				NotePassedOver(village, choice, "it would leave no Adventurer free for the Merchant's next trip, or another quest waits for them");
				return(false);
			}
			foreach (Choice waiting in passedNow)
			{
				if (!going.Exists((ZDO zdo) => GoesOn(waiting.Kind, zdo)))
				{
					continue;
				}
				// The Merchant's trips take one Adventurer along
				bool trip = CityQuests.Goes(waiting.Kind, CityProfessions.Profession.Merchant);
				int party = (trip ? 1 : Mathf.Min(book.RuleOf(waiting.Kind).VikingsFor(holdings.Biome), CityQuests.Staffed(CityKind.Of(village), waiting.Kind)));
				int staying = vikings.FindAll((ZDO zdo) => GoesOn(waiting.Kind, zdo) && StaysFree(village, zdo, questing) && !(trip && CityProfessions.Of(zdo) == CityProfessions.Profession.Merchant)).Count;
				if (staying < party)
				{
					NotePassedOver(village, choice, "it would leave only " + staying + " vikings free for " + waiting.Kind + ", which waits for " + party);
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a viking goes on a city's quest, by their profession or the one they took up for the day
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when they do</returns>
		private static bool GoesOn(QuestKind kind, ZDO zdo)
		{
			return(CityQuests.Goes(kind, CityProfessions.Of(zdo), DayWorkOf(zdo)));
		}

		/// <summary>
		/// Gets the profession a viking took up for the day
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The profession, or None</returns>
		private static CityProfessions.Profession DayWorkOf(ZDO zdo)
		{
			return((EnvMan.instance != null) ? CityDayWork.Of(zdo, EnvMan.instance.GetDay()) : CityProfessions.Profession.None);
		}

		/// <summary>
		/// Checks whether a viking is free to go on the city's next quest - fit, on or picked for none, and not kept home
		/// by the city's work orders
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="questing">The GUIDs of the vikings on the city's quests or picked for one</param>
		/// <returns>True when they are</returns>
		private static bool StaysFree(Village village, ZDO zdo, HashSet<string> questing)
		{
			float most = zdo.GetFloat(ZDOVars.s_maxHealth, 0f);
			if (questing.Contains(VikingIdentity.Get(zdo)) || (most > 0f && zdo.GetFloat(ZDOVars.s_health, most) < most * QuestRules.FitHealth))
			{
				return(false);
			}
			return(!CityWorkOrders.KeepsHome(CityWorkOrders.Of(village), CityOrderClaims.Of(village.Zdo), zdo.m_uid, DayWorkOf(zdo), NetTime.Now()));
		}

		/// <summary>
		/// Finds a second quest for coins for a city whose vikings lack pockets it can't pay for yet, beside the one
		/// that's out (see GearTrips.GoesForMoreCoins) - the one worth the next most (see CoinChoice) it can go on.
		/// It's picked after every other quest, and only when it leaves Adventurers enough for those still waiting for them (see
		/// GearTrips.LeavesEnough)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="purse">What it has, its coins those it can spend on gear</param>
		/// <returns>The quest, or null when it isn't a city or doesn't go on one now</returns>
		private static Choice SecondCoinChoice(Village village, ResourceBook book, VillageHoldings holdings, VillageHoldings purse)
		{
			if (!village.IsCity() || !System.Array.Exists(PocketQuests, (QuestKind kind) => ShortOfCoinsFor(village, book, purse, kind)))
			{
				return(null);
			}
			List<QuestRecord> records = ReadAll(village);
			int coinsOut = records.FindAll((QuestRecord record) => record.Item == ResourceBook.Coins).Count;
			if (!GearTrips.GoesForMoreCoins(VillageLife.FoodLow(village), CityStandIns.AdventurersNeeded(village), coinsOut, CoinsRested(village)))
			{
				return(null);
			}
			Choice second = CoinChoice(village, book, holdings);
			QuestRecord planned = ((second != null) ? Plan(village, second.Kind, second.Item, second.Amount, second.Source) : null);
			if (planned == null)
			{
				return(null);
			}
			HashSet<string> questing = CityStandIns.Questing(records);
			questing.UnionWith(planned.Members);
			int staying = village.Vikings().FindAll((Character viking) => FreeAdventurer(village, viking, questing)).Count;
			// The Merchant's trips take one Adventurer along
			List<Choice> theirs = passedNow.FindAll(TakesAdventurers);
			List<int> parties = theirs.ConvertAll((Choice choice) => (CityQuests.Goes(choice.Kind, CityProfessions.Profession.Merchant) ? 1 : book.RuleOf(choice.Kind).VikingsFor(holdings.Biome)));
			if (!GearTrips.LeavesEnough(staying, parties))
			{
				NotePassedOver(village, second, "a second quest for coins would leave only " + staying + " Adventurers free, with " + theirs.Count + " other quests waiting for them");
				return(null);
			}
			second.Why = "for pockets, beside another quest for coins, leaving " + staying + " Adventurers free";
			return(second);
		}

		/// <summary>
		/// Checks whether a viking is an Adventurer free to go on the city's next quest - one who could take over from a
		/// guard (see CityStandIns.FreeForGuard) and isn't kept home by the city's work orders
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="viking">The viking</param>
		/// <param name="questing">The GUIDs of the vikings on the city's quests or picked for one</param>
		/// <returns>True when it is</returns>
		private static bool FreeAdventurer(Village village, Character viking, HashSet<string> questing)
		{
			ZDO zdo = ((viking != null && viking.m_nview != null && viking.m_nview.IsValid()) ? viking.m_nview.GetZDO() : null);
			if (zdo == null || viking.IsDead() || !CityStandIns.FreeForGuard(village, zdo, questing))
			{
				return(false);
			}
			return(!CityWorkOrders.KeepsHome(CityWorkOrders.Of(village), CityOrderClaims.Of(village.Zdo), zdo.m_uid, DayWorkOf(zdo), NetTime.Now()));
		}

		/// <summary>
		/// Finds a city's quest chopping trees to fill its wood chests (see CityNeeds.WantsWood). It's picked behind the
		/// Adventurers' own quests, so one who took up Woodcutter for the day goes on those first, but ahead of the city's
		/// goal while wood is low (see CityNeeds.WoodLow)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it isn't a city, wants no wood or can't spare the vikings for it</returns>
		private static Choice CityWoodChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			bool wants = (village.IsCity() && CityNeeds.WantsWood(CityLedger.Of(village)));
			return(wants ? Spared(village, PastComing(Possible(book, holdings, QuestKind.ChopTrees, CityNeeds.Wood, CityNeeds.WoodTrip))) : null);
		}

		/// <summary>
		/// The quests that buy pockets, wider ones first
		/// </summary>
		private static readonly QuestKind[] PocketQuests = { QuestKind.BuyWiderPockets, QuestKind.BuyDeeperPockets };

		/// <summary>
		/// Finds a trip to Haldor for the circlets, strength belts or pockets a village's vikings lack - circlets and
		/// belts first (see GearChoice), then pockets (see PocketsChoice). The two take turns, and while it's pockets' turn
		/// and the coins don't pay for them, the village saves up rather than buying the cheaper belts
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, its coins those it can spend on them</param>
		/// <returns>The quest, or null when it buys none now</returns>
		private static Choice HaldorChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			bool pocketsFirst = PocketsTurn(village, book, holdings, out bool paid);
			if (!pocketsFirst)
			{
				return(Spared(village, GearChoice(village, book, holdings)) ?? AnyPockets(village, book, holdings));
			}
			return(AnyPockets(village, book, holdings) ?? (paid ? Spared(village, GearChoice(village, book, holdings)) : null));
		}

		/// <summary>
		/// Finds a trip to Haldor for wider or deeper pockets the village can go on now (see PocketsChoice)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, its coins those it can spend on them</param>
		/// <returns>The quest, or null when it can go for neither</returns>
		private static Choice AnyPockets(Village village, ResourceBook book, VillageHoldings holdings)
		{
			foreach (QuestKind kind in PocketQuests)
			{
				Choice pockets = Spared(village, PocketsChoice(village, book, holdings, kind));
				if (pockets != null)
				{
					return(pockets);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether it's pockets' turn to be bought (see GearTrips.PocketsNext)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, its coins those it can spend on them</param>
		/// <param name="paid">Set to whether its coins pay for any of the pockets it wants</param>
		/// <returns>True when it is</returns>
		private static bool PocketsTurn(Village village, ResourceBook book, VillageHoldings holdings, out bool paid)
		{
			paid = false;
			bool wanted = false;
			long pocketsAt = 0L;
			foreach (QuestKind kind in PocketQuests)
			{
				pocketsAt = System.Math.Max(pocketsAt, village.Zdo.GetLong(LastBoughtKey(kind), 0L));
				if (Wanting(village, book, holdings, kind, false) > 0)
				{
					wanted = true;
					paid |= (holdings.Coins >= PriceOf(book, kind));
				}
			}
			long gearAt = System.Math.Max(village.Zdo.GetLong(LastBoughtKey(QuestKind.BuyCirclet), 0L), village.Zdo.GetLong(LastBoughtKey(QuestKind.BuyBelt), 0L));
			return(GearTrips.PocketsNext(gearAt, pocketsAt, wanted));
		}

		/// <summary>
		/// Finds a quest for the tar a Plains city gathers when there's nothing else to go on - as much as it's short of
		/// CityExcess.TarWanted, which it sells to players and wandering merchants past CityExcess.TarKept
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it isn't a Plains city, holds all the tar it wants or can't go</returns>
		private static Choice TarChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			int missing = TarShort(village.IsCity(), holdings.Biome, holdings.Count(CityExcess.TarPrefab));
			return((missing > 0) ? Possible(book, holdings, QuestKind.GatherTar, CityExcess.TarPrefab, missing) : null);
		}

		/// <summary>
		/// Finds a quest to collect sap from a harbor's extractors, for as much as they hold (see SapExtractors)
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it isn't a harbor</returns>
		private static Choice SapChoice(ResourceBook book, VillageHoldings holdings)
		{
			return(Possible(book, holdings, QuestKind.CollectSap, SapExtractors.Sap, SapExtractors.TripHaul));
		}

		/// <summary>
		/// Finds a quest for the sap a harbor collects past what it keeps, when there's nothing else to go on (see
		/// CityNeeds.SapSpare)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest, or null when it isn't a harbor, has other plants to forage or has no room for the sap</returns>
		private static Choice SpareSapChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			return((village.IsCity() && CityNeeds.SapSpare(CityLedger.Of(village))) ? SapChoice(book, holdings) : null);
		}

		/// <summary>
		/// Works out how much tar a village is short of what it gathers - a Plains city, short of CityExcess.TarWanted,
		/// and any other village none
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <param name="biome">Its biome, as ResourceBook numbers them</param>
		/// <param name="held">The tar it holds</param>
		/// <returns>How much</returns>
		internal static int TarShort(bool city, int biome, int held)
		{
			return((city && biome == ResourceBook.Plains) ? Mathf.Max(0, CityExcess.TarWanted - held) : 0);
		}

		/// <summary>
		/// Works out how many times a trip to Haldor for what a village's goal takes buys it - enough stacks for what the
		/// goal wants, as many as the coins and treasure pay for, and at least one, which the goal's step only comes to
		/// when they pay for (see ResourcePlanner.TryQuest)
		/// </summary>
		/// <param name="wanted">How many of it the goal wants</param>
		/// <param name="stack">How many each purchase brings</param>
		/// <param name="coins">The coins the village's coins and treasure come to</param>
		/// <param name="price">What each purchase costs, in coins</param>
		/// <returns>How many purchases</returns>
		internal static int GoalPurchases(int wanted, int stack, int coins, int price)
		{
			int each = Mathf.Max(1, stack);
			int needed = Mathf.Max(1, (wanted + each - 1) / each);
			int affordable = ((price > 0) ? coins / price : needed);
			return(Mathf.Max(1, Mathf.Min(needed, affordable)));
		}

		/// <summary>
		/// Checks whether a village wants something from Haldor its coins and treasure don't pay for (see
		/// GearTrips.ShortOfCoins) - a Dverger circlet, strength belt, or wider or deeper pockets for a viking that lacks
		/// them, when no wandering merchant in the village has it - so it goes for coins (see CoinChoice), one such quest
		/// at a time, resting after each, and only with food enough and nothing a city puts first needing its Adventurers
		/// (see GearTrips.GoesForCoins). A city goes on with it while a trip for pockets is out, since one trip rarely
		/// buys them all
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, its coins those it can spend on them</param>
		/// <returns>True when it's short of coins for any of them</returns>
		private static bool ShortOfCoins(Village village, ResourceBook book, VillageHoldings holdings)
		{
			bool city = village.IsCity();
			if (!GearTrips.GoesForCoins(city, VillageLife.FoodLow(village), CityStandIns.AdventurersNeeded(village), holdings.Count(ResourceBook.Coins), CoinsOut(village), CoinsRested(village)))
			{
				return(false);
			}
			return(System.Array.Exists(new[] { QuestKind.BuyCirclet, QuestKind.BuyBelt, QuestKind.BuyWiderPockets, QuestKind.BuyDeeperPockets }, (QuestKind kind) => ShortOfCoinsFor(village, book, holdings, kind)));
		}

		/// <summary>
		/// Checks whether a village's coins and treasure don't pay for what its vikings lack of one thing from Haldor (see
		/// GearTrips.ShortOfCoins), when no wandering merchant in the village has it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, its coins those it can spend on it</param>
		/// <param name="kind">The quest that buys it</param>
		/// <returns>True when they don't</returns>
		private static bool ShortOfCoinsFor(Village village, ResourceBook book, VillageHoldings holdings, QuestKind kind)
		{
			if (VillageLife.MerchantStocks(village, ResourceBook.Bought(kind)))
			{
				return(false);
			}
			bool city = village.IsCity();
			bool pockets = ResourceBook.BuysPockets(kind);
			int lacking = ((city && pockets) ? LackingPockets(village, book, holdings, kind) : Wanting(village, book, holdings, kind, false));
			return(GearTrips.ShortOfCoins(city, pockets, holdings.Coins, PriceOf(book, kind), lacking));
		}

		/// <summary>
		/// Checks whether a city's treasure chests are full - loaded, with no empty slot (see CityTreasury)
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>True when they are</returns>
		private static bool TreasureFull(Village city)
		{
			int found = 0;
			foreach (Container chest in VillageLife.VillageChests(city))
			{
				string role = CityChests.RoleNameOf(chest);
				if (System.Array.Exists(CityTreasury.TreasureChests, (int index) => role == CityChests.RoleName(CityTreasury.Building, index)))
				{
					if (chest.GetInventory().GetEmptySlots() > 0)
					{
						return(false);
					}
					found++;
				}
			}
			return(found == CityTreasury.TreasureChests.Length);
		}

		/// <summary>
		/// Works out what the treasure a village has sells for (see ResourceBook.Treasure)
		/// </summary>
		/// <param name="holdings">What the village has</param>
		/// <returns>The coins</returns>
		private static int TreasureValue(VillageHoldings holdings)
		{
			return(holdings.TreasureWorth);
		}

		/// <summary>
		/// Counts how many of something from Haldor a village wants (see ResourceBook.Bought) - one for each of its vikings
		/// still to get it (see StillToBuy), when the village's biome is the quest's or harder and it has the coins and
		/// treasure to pay for one, unless that's left out
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, its coins those it can spend on it</param>
		/// <param name="kind">The quest that buys it</param>
		/// <param name="paying">Whether the coins and treasure have to pay for one</param>
		/// <returns>How many it wants, or 0 when it shouldn't buy any</returns>
		private static int Wanting(Village village, ResourceBook book, VillageHoldings holdings, QuestKind kind, bool paying = true)
		{
			return((Possible(book, holdings, kind, (ResourceBook.BoughtItem(kind) ?? ""), 1, paying) != null) ? StillToBuy(village, kind) : 0);
		}

		/// <summary>
		/// Counts how many of something from Haldor a village still has to buy, there or from a wandering merchant - none
		/// while a trip for it is out, or else one for each of its vikings that lacks it (see Lacks), but for a circlet or
		/// belt only those one can get to, less the spare ones they'd take up (see VillageLife.GearToBuy)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest that buys it</param>
		/// <returns>How many</returns>
		internal static int StillToBuy(Village village, QuestKind kind)
		{
			string bought = ResourceBook.Bought(kind);
			if (ReadAll(village).Exists((QuestRecord record) => record.Buys.Exists((KeyValuePair<string, int> buy) => buy.Key == bought)))
			{
				return(0);
			}
			return((ResourceBook.BoughtItem(kind) == null) ? CountLacking(village, kind) : VillageLife.GearToBuy(village, kind));
		}

		/// <summary>
		/// Counts the vikings at home who lack wider or deeper pockets the village could buy, whether or not a trip for
		/// them is out or its coins pay for any. A trip still packing hasn't taken its coins yet, so its vikings count too
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="kind">The quest - wider or deeper pockets</param>
		/// <returns>How many, or 0 when the village's biome is easier than the quest's</returns>
		private static int LackingPockets(Village village, ResourceBook book, VillageHoldings holdings, QuestKind kind)
		{
			return((Possible(book, holdings, kind, "", 1, false) != null) ? CountLacking(village, kind) : 0);
		}

		/// <summary>
		/// Counts a village's vikings at home who lack what a quest to Haldor buys and are meant to have it (see Lacks)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <returns>How many</returns>
		private static int CountLacking(Village village, QuestKind kind)
		{
			return(village.Vikings().FindAll((Character viking) => viking is Humanoid humanoid && Lacks(kind, humanoid)).Count);
		}

		/// <summary>
		/// Gets what something a quest buys costs at Haldor's (see QuestRule.Coins)
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="kind">The quest that buys it</param>
		/// <returns>The price in coins, or 0 when it isn't known</returns>
		private static int PriceOf(ResourceBook book, QuestKind kind)
		{
			QuestRule rule = book.RuleOf(kind);
			return((rule != null) ? rule.Coins : 0);
		}

		/// <summary>
		/// Finds a trip to Haldor to buy the Dverger circlets and strength belts a village wants (see Wanting), all at
		/// once - as many as its coins and treasure pay for, circlets first (see HaldorTrade.Shopping) - which the one
		/// carrying the purse hands out to the vikings who lack them once it's home (see VillageLife.HandOutBought) - a
		/// circlet only for a PC viking or a city's Jarl (see Lacks)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The quest - buying a circlet when it buys any, else a strength belt - or null when it buys neither</returns>
		private static Choice GearChoice(Village village, ResourceBook book, VillageHoldings holdings)
		{
			List<Purchase> wanted = new List<Purchase>();
			foreach (QuestKind kind in new[] { QuestKind.BuyCirclet, QuestKind.BuyBelt })
			{
				// A wandering merchant in the village who has it is bought from instead (see VillageLife.MerchantStocks)
				if (VillageLife.MerchantStocks(village, ResourceBook.Bought(kind)))
				{
					continue;
				}
				int count = Wanting(village, book, holdings, kind);
				if (count > 0)
				{
					wanted.Add(new Purchase { Item = ResourceBook.Bought(kind), Count = count, Price = PriceOf(book, kind) });
				}
			}
			List<Purchase> bought = HaldorTrade.Shopping(wanted, holdings.Coins);
			if (bought.Count == 0)
			{
				return(null);
			}
			QuestKind trip = ResourceBook.PurchaseOf(bought[0].Item);
			int total = 0;
			foreach (Purchase purchase in bought)
			{
				total += purchase.Count;
			}
			Choice choice = Possible(book, holdings, trip, bought[0].Item, total);
			if (choice != null)
			{
				choice.Buys = bought.ConvertAll((Purchase purchase) => new KeyValuePair<string, int>(purchase.Item, purchase.Count));
			}
			return(choice);
		}

		/// <summary>
		/// Finds a trip to Haldor for the wider or deeper pockets a village's vikings lack (see Wanting), as many as its
		/// coins and treasure pay for - each viking who's to have them goes along, since they're sewn into its own clothes
		/// there (see Plan)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="kind">The quest - wider or deeper pockets</param>
		/// <returns>The quest, or null when it buys none</returns>
		private static Choice PocketsChoice(Village village, ResourceBook book, VillageHoldings holdings, QuestKind kind)
		{
			int count = Wanting(village, book, holdings, kind);
			int price = PriceOf(book, kind);
			int paid = ((price > 0) ? Mathf.Min(count, holdings.Coins / price) : 0);
			if (paid <= 0)
			{
				return(null);
			}
			Choice choice = Possible(book, holdings, kind, "", paid);
			if (choice != null)
			{
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.Bought(kind), paid) };
			}
			return(choice);
		}

		/// <summary>
		/// Checks whether a viking lacks what a quest to Haldor buys and is meant to have it (see MeantFor) - a Dverger
		/// circlet or a strength belt of its own, or the wider or deeper pockets it could be sewn (see
		/// VikingUpgrades.CanTakePockets)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="humanoid">The viking</param>
		/// <returns>True when it lacks it, false for a quest that buys nothing</returns>
		internal static bool Lacks(QuestKind kind, Humanoid humanoid)
		{
			if (!MeantFor(kind, humanoid))
			{
				return(false);
			}
			return(ResourceBook.BuysPockets(kind) ? VikingUpgrades.CanTakePockets(kind, humanoid.GetComponent<VikingCore>().InventoryRows()) : !HasBought(kind, humanoid));
		}

		/// <summary>
		/// Checks whether a viking is meant to have what a quest to Haldor buys, whether or not it has it - a Dverger
		/// circlet only for PC vikings and a city's Jarl (see CityGear.WantsCirclet), a strength belt for every viking, and
		/// wider or deeper pockets in a city only for those of the professions that go to Haldor for their own (see
		/// CityQuests.Goes)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="humanoid">The viking</param>
		/// <returns>True when it is, false for a quest that buys nothing for a viking</returns>
		internal static bool MeantFor(QuestKind kind, Humanoid humanoid)
		{
			switch (kind)
			{
				case QuestKind.BuyCirclet:
					return(CityGear.WantsCirclet(VikingCore.IsNPCViking(humanoid), OwnProfession(humanoid)));
				case QuestKind.BuyBelt:
					return(true);
				case QuestKind.BuyWiderPockets:
				case QuestKind.BuyDeeperPockets:
					CityProfessions.Profession profession = OwnProfession(humanoid);
					return((profession == CityProfessions.Profession.None || CityQuests.Goes(kind, profession)) && humanoid.GetComponent<VikingCore>() != null);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Checks whether a viking has what a quest to Haldor buys - a circlet or belt of its own, or pockets at least as
		/// big as those it buys (see VikingUpgrades.HasPockets)
		/// </summary>
		/// <param name="kind">The quest, one MeantFor finds the viking meant for</param>
		/// <param name="humanoid">The viking</param>
		/// <returns>True when it has</returns>
		internal static bool HasBought(QuestKind kind, Humanoid humanoid)
		{
			return(ResourceBook.BuysPockets(kind) ? VikingUpgrades.HasPockets(kind, humanoid.GetComponent<VikingCore>().InventoryRows()) : HasOwn(humanoid, ResourceBook.Bought(kind)));
		}

		/// <summary>
		/// Reads a viking's own city profession, which its gear goes by (see CityProfessions.OwnOf)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The profession, or None for a viking that isn't a city's</returns>
		private static CityProfessions.Profession OwnProfession(Character viking)
		{
			return(CityProfessions.OwnOf((viking.m_nview != null) ? viking.m_nview.GetZDO() : null));
		}

		/// <summary>
		/// Works out a viking's place in the order its village's vikings get what a quest to Haldor buys (see
		/// CityGearOrder.For)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="viking">The viking</param>
		/// <returns>Its place, lowest first</returns>
		internal static int PlaceFor(QuestKind kind, Character viking)
		{
			return(CityGearOrder.For(kind, VikingCore.IsNPCViking(viking), OwnProfession(viking)));
		}

		/// <summary>
		/// Checks whether a viking has an item of its own, worn or not, rather than carrying it for its village
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it has</returns>
		private static bool HasOwn(Humanoid humanoid, string prefab)
		{
			return(humanoid.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == prefab && !VikingItems.IsCarried(item)));
		}

		/// <summary>
		/// Checks whether a village can go on a quest - its biome isn't easier than the quest's or the item's, or enough of
		/// its vikings are geared for it (see VillageHoldings.Reaches), it has the stations the quest takes,
		/// and the coins it costs, unless that's left out (see ResourceBook.AddQuests)
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="amount">How many</param>
		/// <param name="paying">Whether the village has to have the coins it costs</param>
		/// <returns>The quest, or null when the village can't go on it</returns>
		private static Choice Possible(ResourceBook book, VillageHoldings holdings, QuestKind kind, string item, int amount, bool paying = true)
		{
			QuestRule rule = book.RuleOf(kind);
			ResourceSource source = QuestGame.SourceFor(book, kind, item);
			if (rule == null || !holdings.Reaches(rule, source) || (paying && holdings.Coins < rule.Coins) || holdings.LacksStation(rule, source, item) != null)
			{
				return(null);
			}
			return(new Choice { Kind = kind, Item = item, Amount = amount, Source = source });
		}

		/// <summary>
		/// Starts the count of why a village's vikings can't go on a quest, for the log (see QuestTally), with those out on
		/// its other quests or picked for one - by the professions that go on it in a city
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="taken">The GUIDs of the vikings on its other quests</param>
		/// <param name="others">Its other quests</param>
		/// <param name="foodHunt">Whether it's a hunt its Adventurers may join (see CityQuests.JoinsFoodHunt)</param>
		/// <param name="veryLow">Whether the city's food is very low</param>
		/// <param name="farmFirst">Whether the city is shorter of what its fields grow than of meat (see
		/// CityNeeds.FarmFirst)</param>
		/// <returns>The count</returns>
		private static QuestTally TallyFor(Village village, QuestKind kind, HashSet<string> taken, List<QuestRecord> others, bool foodHunt, bool veryLow, bool farmFirst)
		{
			bool city = village.IsCity();
			QuestTally tally = new QuestTally((ZDO zdo) =>
			{
				if (!city)
				{
					return(true);
				}
				CityProfessions.Profession works = CityProfessions.Of(zdo);
				CityProfessions.Profession day = ((EnvMan.instance != null) ? CityDayWork.Of(zdo, EnvMan.instance.GetDay()) : CityProfessions.Profession.None);
				return(CityQuests.MeantFor(kind, CityProfessions.OwnOf(zdo), works, day) || (foodHunt && CityQuests.JoinsFoodHunt(works, day, veryLow, farmFirst)));
			});
			HashSet<string> here = new HashSet<string>();
			foreach (Character viking in village.Vikings())
			{
				if (viking == null || viking.m_nview == null || !viking.m_nview.IsValid())
				{
					continue;
				}
				string id = VikingIdentity.Get(viking.m_nview.GetZDO());
				here.Add(id);
				if (taken.Contains(id))
				{
					tally.Out(viking.m_nview.GetZDO(), "on quests");
				}
			}
			// Those already gone are known only by the profession noted as they set out
			tally.Out("on quests", QuestRecord.ProfessionsAway(others, here).FindAll((CityProfessions.Role away) => !city || CityQuests.Goes(kind, away.Profession)).Count);
			return(tally);
		}

		/// <summary>
		/// Picks the vikings for a quest - those fit to go, leaving home any with no ranged attack on a hunt for what flies
		/// out of reach (see ResourceBook.RangedQuests), and any whose gear is so far behind the quest's biome that it
		/// would be expected to lose all its health there (see QuestSim.ExpectedToDie), or on a quest that kills
		/// creatures, in the fight, after the healing meads it would take along (see QuestFightGame.ExpectedToDie), for
		/// something bought from Haldor the ones that lack it first (see Lacks), then the ones with a tool good enough for
		/// it, then the toughest by their health, armor and weapon (see QuestToughness), or on a foraging or trading trip
		/// the healthiest - and the tool each takes, as many as the village can spare (see QuestRules.GroupSize), as few as
		/// one on a city's forage to the Meadows (see CityQuests.ForageParty), on a city's hunt leaving Hunters for its other
		/// hunt (see CityQuests.HuntParty), and on a trip for pockets, every viking it buys them for (see
		/// QuestRules.PocketsGroup), in a city by its order (see CityGearOrder), with one of the Watch or Farm Guards at
		/// most (see CityGuardRelief.InLine). A city's Merchant takes their spouse
		/// along ahead of the other Adventurers (see CityQuests.SpouseFirst). Who goes of NPC and PC vikings is picked by
		/// NPCQuests.Pick. A viking with loot to put away first isn't fit to go (see VillageLife.CarriedLootHasChest), nor
		/// is one only just back from a quest (see QuestGoneKey) or still on board the boat of one called off. A quest
		/// that takes a tool needs at least one
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for</param>
		/// <param name="amount">How many of it the village wants</param>
		/// <param name="source">The way the quest gets it, with the tool it takes</param>
		/// <param name="buys">For a trip to Haldor for circlets and belts, what it buys (see GearChoice), or null for one
		/// of what the quest buys</param>
		/// <returns>The quest, not noted yet, or null when the village can't spare the vikings</returns>
		internal static QuestRecord Plan(Village village, QuestKind kind, string item, int amount, ResourceSource source, List<KeyValuePair<string, int>> buys = null)
		{
			return(Plan(village, kind, item, amount, source, buys, out string _));
		}

		/// <summary>
		/// Picks the vikings for a quest and the tool each takes (see the other Plan), saying why when the village can't
		/// spare them
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for</param>
		/// <param name="amount">How many of it the village wants</param>
		/// <param name="source">The way the quest gets it, with the tool it takes</param>
		/// <param name="buys">For a trip to Haldor for circlets and belts, what it buys (see GearChoice), or null for one
		/// of what the quest buys</param>
		/// <param name="why">Set to why the village can't spare the vikings, for the log, or "" when it can</param>
		/// <param name="second">Whether it's a second party for something a city has a quest out for (see
		/// SecondPartyChoice)</param>
		/// <returns>The quest, not noted yet, or null when the village can't spare the vikings</returns>
		private static QuestRecord Plan(Village village, QuestKind kind, string item, int amount, ResourceSource source, List<KeyValuePair<string, int>> buys, out string why, bool second = false)
		{
			why = "";
			ResourceBook book = ResourceBookGame.Get();
			QuestRule rule = ((book != null) ? book.RuleOf(kind) : null);
			if (rule == null)
			{
				why = "the quest has no rule";
				return(null);
			}
			if (HeldForCelebration(village, kind, (item ?? "")))
			{
				why = "the city only sends out quests home before night while it celebrates";
				return(null);
			}
			// A city with several quests out has each out for something else, but for a second party, and no viking on two
			List<QuestRecord> others = ReadAll(village);
			if (!second && SameQuests(others, kind, item).Count > 0)
			{
				why = "it's already out on that quest";
				return(null);
			}
			if (village.IsCity() && !Rested(village, kind, item))
			{
				why = "the last of that quest came back too lately";
				return(null);
			}
			if (CalledOffLately(village, kind, item))
			{
				why = "that quest was called off too lately, as its vikings weren't ready";
				return(null);
			}
			if (!village.IsCity() && ResourceBook.IsTrade(kind) && others.Exists(TakesPurse))
			{
				why = "another trip hasn't left with its coins yet";
				return(null);
			}
			HashSet<string> taken = new HashSet<string>();
			foreach (QuestRecord other in others)
			{
				taken.UnionWith(other.Members);
			}
			List<Character> vikings = village.Vikings().FindAll((Character viking) => viking != null && !viking.IsDead() && viking.m_nview != null && viking.m_nview.IsValid() && !taken.Contains(VikingIdentity.Get(viking.m_nview.GetZDO())));
			// A quest harder than the village's biome takes as many as from a village of the quest's own, all geared for it
			int ruleBiome = rule.BiomeFor(source);
			bool beyond = (VillageCooking.VillageBiome(village) < ruleBiome);
			int biome = Mathf.Max(VillageCooking.VillageBiome(village), ruleBiome);
			int questBiome = QuestGame.QuestBiomeOf(kind, (item ?? ""), biome, RouteBiome(village, kind, (item ?? "")), ruleBiome);
			List<Humanoid> fit = new List<Humanoid>();
			bool cityVeryLow = (village.IsCity() && CityFood.Of(village) == CityFood.Level.VeryLow);
			// While its food is very low, a city's Adventurers join its hunts for lox and deer meat (see
			// CityQuests.JoinsFoodHunt)
			bool foodHunt = (cityVeryLow && kind == QuestKind.Hunt && (string.IsNullOrEmpty(item) || item == CityFood.DeerMeat));
			bool farmFirst = (foodHunt && CityNeeds.FarmFirst(CityLedger.Of(village)));
			// A quest for the coins a city keeps for spice takes its Adventurers off the food work they took up
			bool spiceCoins = (village.IsCity() && item == ResourceBook.Coins && System.Array.IndexOf(ResourceBook.CoinQuests, kind) >= 0 && CitySpice.NeedsCoins(CityFoodTrips.PurseOf(VillageLife.HoldingsOf(village))));
			int laden = 0;
			// Why those who go on it can't now, for the log
			QuestTally tally = ((TestLog.On || Player.m_debugMode) ? TallyFor(village, kind, taken, others, foodHunt, cityVeryLow, farmFirst) : null);
			foreach (Character character in vikings)
			{
				Humanoid humanoid = character as Humanoid;
				if (humanoid == null || humanoid.GetHealthPercentage() < QuestRules.FitHealth || VikingIdentity.Get(humanoid.m_nview.GetZDO()).Length == 0)
				{
					if (tally != null && humanoid != null)
					{
						tally.Out(humanoid.m_nview.GetZDO(), ((humanoid.GetHealthPercentage() < QuestRules.FitHealth) ? "too hurt" : "without an ID yet"));
					}
					continue;
				}
				// One standing frozen out of every player's simulated area can't walk out on it (see VillageLife.RunByNobody)
				if (VillageLife.RunByNobody(humanoid))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "standing frozen out of every player's simulated area");
					continue;
				}
				// An NPC viking only goes on the quests that don't fight or take a weapon to the work (see NPCQuests.Allows)
				if (VikingCore.IsNPCViking(humanoid) && !NPCQuests.Allows(kind))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "NPC vikings, who stay home from it");
					continue;
				}
				// An Adventurer doing the work of one of the Watch or a Farm Guard stays home until that one is back
				if (CityStandIns.GuardOf(humanoid.m_nview.GetZDO()).Length > 0)
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "standing in for a guard");
					continue;
				}
				// A city's quests go with its professions - a Viking's own, or the one they took up for the day, which alone
				// keeps one doing food work while the city's food is very low, but from a quest for the spice's coins
				CityProfessions.Profession dayWork = ((village.IsCity() && EnvMan.instance != null) ? CityDayWork.Of(humanoid.m_nview.GetZDO(), EnvMan.instance.GetDay()) : CityProfessions.Profession.None);
				CityProfessions.Profession own = (village.IsCity() ? CityProfessions.Of(humanoid.m_nview.GetZDO()) : CityProfessions.Profession.None);
				if (village.IsCity() && !CityQuests.Goes(kind, own, dayWork, cityVeryLow, spiceCoins) && !(foodHunt && CityQuests.JoinsFoodHunt(own, dayWork, cityVeryLow, farmFirst)))
				{
					if (tally != null)
					{
						tally.Out(humanoid.m_nview.GetZDO(), CityQuests.WhyNot(kind, own, dayWork));
					}
					continue;
				}
				// A city's Dvergr leave the Meadows to its Viking Forager (see CityQuests.GoesTo)
				if (village.IsCity() && !CityQuests.GoesTo(CityKind.BaseOf(village.Zdo), kind, questBiome, own, VikingCore.IsVillageDvergr(humanoid)))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "leaving the Meadows to the city's Viking Forager");
					continue;
				}
				// One the city's work orders need stays home for them (see CityWorkOrders.KeepsHome) - for a quest for the
				// spice's coins, only one holding a claim on an order
				if (village.IsCity() && CityWorkOrders.KeepsHome(CityWorkOrders.Of(village), CityOrderClaims.Of(village.Zdo), humanoid.m_nview.GetZDO().m_uid, (spiceCoins ? CityProfessions.Profession.None : dayWork), NetTime.Now()))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "needed for the city's work orders");
					continue;
				}
				// A city's Merchant stays home while a Dvergr envoy's mages keep with them, and the Jarl and their spouse
				// all through its visit
				if (village.IsCity() && EnvoyLife.KeepsHome(village, humanoid.m_nview.GetZDO()))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "home for the Dvergr envoy");
					continue;
				}
				VikingCore core = humanoid.GetComponent<VikingCore>();
				int gearBiome = ((core != null) ? core.GearBiome() : biome);
				// NPC vikings, who never wear armor, go along to a trader with a PC viking who is geared for it
				if (beyond && gearBiome < ruleBiome && !(VikingCore.IsNPCViking(humanoid) && NPCQuests.TradesWith(kind)))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "not geared for a quest harder than the village's biome");
					continue;
				}
				// A creature that flies out of reach takes a ranged attack (see ResourceBook.RangedQuests)
				if (ResourceBook.TakesRanged(kind) && !QuestFightGame.FightsFromAfar(humanoid))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "without a ranged attack to reach what it hunts");
					continue;
				}
				// One whose gear is so far behind the quest that it would be expected to lose all its health stays home
				if (QuestFightGame.ExpectedToDie(kind, questBiome, humanoid, rule.VikingsFor(biome), village) ?? QuestSim.ExpectedToDie(kind, questBiome - gearBiome))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "expected to die on it");
					continue;
				}
				// One carrying loot a chest would take puts it away first, so what the last quest brought home isn't carried
				// off on the next - loot no chest has room for doesn't keep it home. What one only just back brought isn't
				// marked as loot until its quest is played out (see VillageLife.ReturnFromQuest)
				if (humanoid.m_nview.GetZDO().GetBool(QuestGoneKey))
				{
					laden++;
					tally?.Out(humanoid.m_nview.GetZDO(), "only just back from a quest");
					continue;
				}
				// One still on board the boat of a quest called off gets ashore first
				if (VillageLife.RidingOutOnQuest(humanoid.m_nview.GetZDO()))
				{
					tally?.Out(humanoid.m_nview.GetZDO(), "getting off a quest's boat");
					continue;
				}
				VillageLife life = humanoid.GetComponent<VillageLife>();
				if (life != null && life.CarriedLootHasChest())
				{
					laden++;
					tally?.Out(humanoid.m_nview.GetZDO(), "with loot to put away first");
					continue;
				}
				fit.Add(humanoid);
			}
			string lootWaits = ((laden > 0) ? ", and " + laden + " more with loot to put away first" : "");
			List<string> chestTools = new List<string>();
			if (source.Tool != ToolKind.None)
			{
				foreach (Container chest in VillageLife.VillageChests(village))
				{
					foreach (ItemDrop.ItemData stored in chest.GetInventory().GetAllItems())
					{
						if (!VikingItems.IsCarried(stored) && GoodTool(stored, source))
						{
							chestTools.Add(stored.m_dropPrefab.name);
						}
					}
				}
				chestTools.Sort((string a, string b) => ToolTier(b).CompareTo(ToolTier(a)));
			}
			// The toughest go first, so the weaker stay home, but on foraging and trading trips (see QuestToughness)
			Dictionary<Humanoid, Toughness> toughness = new Dictionary<Humanoid, Toughness>();
			foreach (Humanoid viking in fit)
			{
				toughness[viking] = (QuestToughness.TakesToughest(kind) ? QuestFightGame.ToughnessOf(kind, questBiome, viking, rule.VikingsFor(biome)) : new Toughness());
			}
			fit.Sort((Humanoid a, Humanoid b) =>
			{
				int lacking = Lacks(kind, b).CompareTo(Lacks(kind, a));
				if (lacking != 0)
				{
					return(lacking);
				}
				int tools = CarriesTool(b, source).CompareTo(CarriesTool(a, source));
				if (tools != 0)
				{
					return(tools);
				}
				int tougher = QuestToughness.Compare(toughness[a], toughness[b]);
				return((tougher != 0) ? tougher : b.GetHealthPercentage().CompareTo(a.GetHealthPercentage()));
			});
			if (village.IsCity())
			{
				System.Func<Humanoid, CityProfessions.Profession> professionOf = (Humanoid viking) => CityProfessions.Of(viking.m_nview.GetZDO());
				System.Func<Humanoid, Humanoid, bool> married = (Humanoid one, Humanoid other) => CityMarriage.IsSpouse(one.m_nview.GetZDO(), other.m_nview.GetZDO());
				// A hunt leaves an Adventurer home for the trip for barley, meals, spice or a harbor's supplies the city is about
				// to go on, which takes one along with the Merchant, who never hunts and so is looked for among all the city's
				// vikings
				if (foodHunt && (FoodTrips(village, book, VillageLife.HoldingsOf(village)).Count > 0 || SpiceChoice(village, book, VillageLife.HoldingsOf(village), false) != null || SuppliesChoice(village, book, VillageLife.HoldingsOf(village)) != null))
				{
					Humanoid merchant = vikings.Find((Character viking) => viking is Humanoid humanoid && professionOf(humanoid) == CityProfessions.Profession.Merchant) as Humanoid;
					if (fit.Remove(CityQuests.KeptForMerchant(merchant, fit, professionOf, married)))
					{
						tally?.Out("kept for the Merchant's trip", 1);
					}
				}
				// It leaves a party of them home for the city's next quest for the spice's coins too, even while the last has
				// only just come back
				Choice coins = (foodHunt ? SpiceCoinsChoice(village, book, VillageLife.HoldingsOf(village), false) : null);
				if (coins != null)
				{
					List<Humanoid> kept = CityQuests.KeptForCoins(fit, book.RuleOf(coins.Kind).VikingsFor(biome), professionOf);
					int stay = fit.RemoveAll((Humanoid viking) => kept.Contains(viking));
					tally?.Out("kept for a quest for the spice's coins", stay);
				}
				CityQuests.SpouseFirst(fit, professionOf, married);
				// Pockets go by the city's order, those with the same place in it staying in the order above
				if (ResourceBook.BuysPockets(kind))
				{
					fit = CityGearOrder.Sorted(fit, (Humanoid viking) => PlaceFor(kind, viking));
					// The Watch and the Farm Guards go one at a time, leaving an Adventurer home to take over
					int inLine = fit.Count;
					fit = CityGuardRelief.InLine(fit, (Humanoid viking) => CityGuardRelief.IsGuard(OwnProfession(viking)), (Humanoid viking) => Lacks(kind, viking), (Humanoid viking) => CityStandIns.FreeForGuard(village, viking.m_nview.GetZDO(), taken), GuardMayLeave(village, ""), amount);
					tally?.Out("home as guards or to take over from one", inLine - fit.Count);
					if (!fit.Exists((Humanoid viking) => Lacks(kind, viking)))
					{
						why = "none of those fit to go lack them, but for the Watch and Farm Guards who can't leave now";
						return(null);
					}
				}
			}
			if (!village.IsCity() && others.Count > 0)
			{
				// A village's second quest leaves at least half its PC vikings home
				int homePCs = vikings.FindAll((Character viking) => !VikingCore.IsNPCViking(viking)).Count;
				int awayPCs = PCsOnQuests(village, others);
				int spare = HungryVillages.PCsToSpare(homePCs + awayPCs, awayPCs);
				int kept = fit.RemoveAll((Humanoid viking) => !VikingCore.IsNPCViking(viking) && spare-- <= 0);
				tally?.Out("home as half the village's PC vikings", kept);
			}
			int carried = fit.FindAll((Humanoid humanoid) => CarriesTool(humanoid, source)).Count;
			if (source.Tool != ToolKind.None && carried + chestTools.Count == 0)
			{
				why = "none of the " + fit.Count + " vikings fit to go carries " + ((source.Tool == ToolKind.Axe) ? "an axe" : "a pickaxe") + " good enough for it, and no chest holds one";
				return(null);
			}
			bool cityForage = (village.IsCity() && kind == QuestKind.Forage);
			int needed = (village.IsCity() ? CityQuests.Staffed(CityKind.Of(village), kind) : int.MaxValue);
			if (cityForage)
			{
				// One Forager can go to the Meadows, the Mistlands or the Ashlands alone, so two trips can be out together
				List<string> wanted = CityNeeds.Forage(CityLedger.Of(village)).ConvertAll((KeyValuePair<string, int> plant) => plant.Key);
				List<string> gone = others.FindAll((QuestRecord other) => other.Kind == QuestKind.Forage).ConvertAll((QuestRecord other) => other.Item);
				int spare = Mathf.Min(fit.Count, vikings.Count - QuestRules.MinHome);
				needed = Mathf.Min(needed, CityQuests.ForageParty(questBiome, rule.VikingsFor(biome), spare, CityQuests.CloudberriesWait((item ?? ""), wanted, gone)));
			}
			int available = fit.Count;
			if (village.IsCity() && kind == QuestKind.Hunt)
			{
				// A hunt leaves Hunters for the city's other hunt, so its hunts for lox and for deer can be out together
				List<string> gone = others.FindAll((QuestRecord other) => other.Kind == QuestKind.Hunt).ConvertAll((QuestRecord other) => other.Item);
				available = CityQuests.HuntParty((item ?? ""), CityLedger.Of(village), rule.VikingsFor(biome), Mathf.Min(fit.Count, vikings.Count - QuestRules.MinHome), gone);
			}
			int size = QuestRules.GroupSize(rule, biome, ((source.Tool != ToolKind.None) ? carried + chestTools.Count : 0), available, vikings.Count, village.IsCity(), needed, taken.Count);
			if (size <= 0)
			{
				why = "it can't spare the vikings for it, with " + ((tally != null) ? tally.Describe(fit.Count, village.IsCity()) : fit.Count + " fit to go" + lootWaits);
				return(null);
			}
			// Pockets are sewn into the buyer's own clothes, so every viking the trip buys them for goes along, as many as
			// the village can spare
			bool pockets = ResourceBook.BuysPockets(kind);
			if (pockets)
			{
				List<Humanoid> lacking = fit.FindAll((Humanoid viking) => Lacks(kind, viking));
				int buyers = Mathf.Min(Mathf.Max(1, amount), lacking.Count);
				bool pcBuys = lacking.Exists((Humanoid viking) => !VikingCore.IsNPCViking(viking));
				size = QuestRules.PocketsGroup(size, buyers, pcBuys, fit.Count, vikings.Count);
			}
			if (kind == QuestKind.RaidInfestedMines && HookSaving(village, kind, item ?? "") >= HookRules.LeastSaved)
			{
				size = HookRules.Party(size, rule.VikingsFor(biome), FreeHooks(village, others));
			}
			QuestRecord record = new QuestRecord();
			record.Id = System.Guid.NewGuid().ToString("N");
			record.Kind = kind;
			record.Item = (item ?? "");
			record.Amount = amount;
			// A city's PC Foragers go for cloudberries and the Mistlands' mushrooms first and its NPC Foragers for the rest
			if (cityForage)
			{
				fit = CityQuests.ForageOrder(fit, record.Item, (Humanoid viking) => CityProfessions.Of(viking.m_nview.GetZDO()), (Humanoid viking) => VikingCore.IsNPCViking(viking));
			}
			if (kind == QuestKind.CollectSap)
			{
				int today = ((EnvMan.instance != null) ? EnvMan.instance.GetDay() : 0);
				fit = CityQuests.SapOrder(fit, (Humanoid viking) => CityProfessions.Of(viking.m_nview.GetZDO()), (Humanoid viking) => CityDayWork.Of(viking.m_nview.GetZDO(), today));
			}
			// NPC vikings forage and find bees first, and a trip to a trader takes one PC viking with NPC vikings - waiting
			// for a PC viking fit to go
			List<Humanoid> going = NPCQuests.Pick(kind, fit, (Humanoid viking) => VikingCore.IsNPCViking(viking), (Humanoid viking) => Lacks(kind, viking), size, cityForage);
			if (going.Count == 0)
			{
				why = "none of the " + fit.Count + " vikings fit to go can go on it - a trip to a trader waits for a PC viking";
				return(null);
			}
			// A city's trip for meals goes with its Merchant, who pays for them and carries them home (see
			// CityFoodTrips.PlanPayment)
			if (village.IsCity() && kind == QuestKind.TradeFood && !going.Exists((Humanoid viking) => CityProfessions.Of(viking.m_nview.GetZDO()) == CityProfessions.Profession.Merchant))
			{
				why = "its Merchant can't go on it now" + lootWaits;
				return(null);
			}
			if (pockets)
			{
				// It buys pockets for each of those going who lacks them, as many as the coins pay for
				int buying = Mathf.Min(Mathf.Max(1, amount), going.FindAll((Humanoid viking) => Lacks(kind, viking)).Count);
				record.Amount = buying;
				record.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.Bought(kind), buying) };
			}
			else if (ResourceBook.IsPurchase(kind))
			{
				record.Buys = (((buys != null) && (buys.Count > 0)) ? new List<KeyValuePair<string, int>>(buys) : new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.Bought(kind), 1) });
			}
			else if (ResourceBook.BuysAtVillage(kind))
			{
				record.Buys = ((buys != null) ? new List<KeyValuePair<string, int>>(buys) : new List<KeyValuePair<string, int>>());
			}
			foreach (Humanoid member in going)
			{
				record.Members.Add(VikingIdentity.Get(member.m_nview.GetZDO()));
				record.Names.Add(VikingNames.Get(member));
				string tool = "";
				if (source.Tool != ToolKind.None && !CarriesTool(member, source) && chestTools.Count > 0)
				{
					tool = chestTools[0];
					chestTools.RemoveAt(0);
				}
				record.Tools.Add(tool);
				record.Mages.Add(VikingCore.IsMage(member.m_nview.GetZDO()));
				if (pockets && CityGuardRelief.IsGuard(OwnProfession(member)))
				{
					record.Guard = VikingIdentity.Get(member.m_nview.GetZDO());
					record.GuardShift = CityProfessions.ShiftOf(member.m_nview.GetZDO());
				}
			}
			return(record);
		}

		/// <summary>
		/// Checks whether an item is a tool good enough for a quest's way to get its item
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="source">The way, with the tool it takes</param>
		/// <returns>True when it is</returns>
		internal static bool GoodTool(ItemDrop.ItemData item, ResourceSource source)
		{
			if (item == null || item.m_dropPrefab == null || VikingItems.IsProp(item) || item.m_shared.m_toolTier < source.ToolTier || item.m_durability <= 0f)
			{
				return(false);
			}
			if (source.Tool == ToolKind.Pickaxe)
			{
				return(item.m_shared.m_skillType == Skills.SkillType.Pickaxes && item.m_shared.m_damages.m_pickaxe > 0f);
			}
			return(source.Tool == ToolKind.Axe && item.IsWeapon() && item.m_shared.m_damages.m_chop > 0f);
		}

		/// <summary>
		/// Checks whether a viking carries a tool good enough for a quest's way to get its item
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="source">The way</param>
		/// <returns>True when it does</returns>
		private static bool CarriesTool(Humanoid humanoid, ResourceSource source)
		{
			return(source.Tool != ToolKind.None && humanoid.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => GoodTool(item, source)));
		}

		/// <summary>
		/// Gets the tier of a tool by its prefab name
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>The tier, or 0 when it isn't known</returns>
		private static int ToolTier(string prefab)
		{
			GameObject found = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((found != null) ? found.GetComponent<ItemDrop>() : null);
			return((drop != null) ? drop.m_itemData.m_shared.m_toolTier : 0);
		}

		/// <summary>
		/// Sets out a quest - working out the spot its vikings leave from (in front of the portal inside the village its
		/// road starts through, when it does, which takes no cart or boat), what each does and when they're due back (see
		/// QuestGame.Prepare), and for one whose road takes to the sea by the village, the boats it sails in and
		/// QuestRules.SailOffSeconds more to set out (see PlanBoats) - noting it, and stopping what its vikings on this
		/// client are doing, so they get ready to go. A quest one of whose vikings isn't here any more is given up on, for
		/// another to be picked, and one leaving by the road waits for a later look while the village doesn't know yet
		/// whether it can be left (see ExitOf)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest</param>
		/// <returns>False when it waits for a later look, with the quest left as it was, and true when it set out or was
		/// given up on</returns>
		private static bool SetOut(Village village, QuestRecord record)
		{
			Exit exit = ExitOf(village);
			// A quest whose road starts through a portal inside the village leaves in front of it, and comes home out of
			// it unless it brings home what the portal won't take (see TravelPlanner.QuestPortal)
			Vector3 portal = village.Zdo.GetVec3(PortalKey(record.Kind, record.Item), Vector3.zero);
			bool byPortal = (portal != Vector3.zero);
			if (byPortal)
			{
				exit = new Exit { At = Time.time, Spot = portal, Trapped = false, Known = true };
			}
			// It sets out on a later look, once the village knows whether it can be left
			if (!exit.Known)
			{
				return(false);
			}
			record.Exit = exit.Spot;
			record.Trapped = exit.Trapped;
			record.ByPortal = (byPortal && village.Zdo.GetBool(PortalHomeKey(record.Kind, record.Item)));
			record.Phase = QuestPhase.Leaving;
			record.SetOutAt = NetTime.Now();
			// The boats it's timed in here are the ones PlanBoats takes below
			float back;
			float travel = ((!record.Trapped && !byPortal) ? SailedSeconds(village, record, out back) : RouteSeconds(village, record.Kind, record.Item, out back));
			travel = ((travel >= 0f) ? travel : QuestRules.DefaultTravel);
			back = ((back >= 0f) ? back : travel);
			ResourceSource source = QuestGame.SourceFor(ResourceBookGame.Get(), record.Kind, record.Item);
			// A quest that sails from the village leaves the cart at home, as does one setting out while another has it
			bool cartTaken = ReadAll(village).Exists((QuestRecord other) => other.Id != record.Id && other.Members.Exists((string member) => other.PlanOf(member).CartLoot.Count > 0));
			bool sails = Sails(village, record.Kind, record.Item);
			// No one swings a hook while pulling a cart, so a quest going with them leaves the cart at home too
			bool hooked = TakesHooks(village, record);
			record.Hooks = (hooked ? record.Members.ConvertAll((string member) => true) : new List<bool>());
			record.HookMeters = 0f;
			if (hooked)
			{
				float mistThere = MistMeters(village, record.Kind, record.Item, out float mistBack);
				record.HookMeters = mistThere + mistBack;
				travel = Mathf.Max(0f, travel - TravelTime.HookSeconds(mistThere));
				back = Mathf.Max(0f, back - TravelTime.HookSeconds(mistBack));
			}
			bool flies = QuestFlight.OnlyFlies(record.Kind);
			bool cart = (!byPortal && !hooked && !flies && !cartTaken && VillageCarts.AtHome(village) && (exit.Trapped || !sails));
			if (!QuestGame.Prepare(village, record, source, travel, back, RouteBiome(village, record.Kind, record.Item), sails, cart, out string why))
			{
				Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " was given up on, as " + why);
				TestLog.Count("Quests", record.Kind + " given up on");
				Remove(village, record.Id);
				// A quest that isn't needed counts as the last, so the village rests before picking one again rather than
				// picking it again at once
				if (why == QuestGame.NothingWanted)
				{
					NoteBack(village, record);
				}
				return(true);
			}
			if (!record.Trapped && !byPortal && PlanBoats(village, record, SeaOf(village, record.Kind, record.Item)))
			{
				record.Due += NetTime.Ticks(QuestRules.SailOffSeconds);
			}
			if (flies)
			{
				record.Due += NetTime.Ticks(QuestFlight.FlyOffSeconds);
			}
			int torches = 0;
			foreach (string member in record.Members)
			{
				torches = Mathf.Max(torches, VillageLife.QuestTorchesFor(FindMember(village, member), record));
			}
			record.PackSeconds = QuestRules.PackTime(record.BySea, record.Plans.Exists((MemberPlan plan) => plan.CartLoot.Count > 0), torches);
			record.CalledAt = record.SetOutAt;
			record.StartedAt = 0L;
			record.GoAt = 0L;
			record.NeedsSpend = record.Plans.Exists((MemberPlan plan) => plan.Spend.Count > 0);
			record.NeedsTool = record.Plans.Exists((MemberPlan plan) => plan.Tool.Length > 0);
			// The Jarl is out of the world while away, so the city knows from the quest who's gone (see QuestRecord.JarlName)
			record.Jarl = record.Members.Find((string member) => IsJarl(FindMember(village, member))) ?? "";
			Write(village, record);
			// An Adventurer takes over at once from one of the Watch or a Farm Guard, before another quest takes them
			if (record.Guard.Length > 0)
			{
				CityStandIns.Update(village, VillageRespawn.Census(village));
			}
			VillageLife.CallToQuest(village, record);
			TestLog.Count("Quests", record.Kind + " set out");
			float seconds = (record.Due - record.SetOutAt) / (float)NetTime.Ticks(1f);
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " sets out from " + Coords.Of(record.Exit) + (record.Trapped ? ", inside the village, as it's trapped" : "") + ", " + travel.ToString("F0") + "s there, " + back.ToString("F0") + "s back and " + record.ActiveSeconds.ToString("F0") + "s there, due back in " + seconds.ToString("F0") + "s" + (hooked ? ", with grappling hooks for " + record.HookMeters.ToString("F0") + " m of Mistlands" : ""));
			return(true);
		}

		/// <summary>
		/// Works out how much time grappling hooks save a quest's vikings there and back
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The time, in seconds</returns>
		private static float HookSaving(Village village, QuestKind kind, string item)
		{
			float there = MistMeters(village, kind, item, out float back);
			return(TravelTime.HookSeconds(there + back));
		}

		/// <summary>
		/// Weighs a quest against the others for the village's grappling hooks
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest</param>
		/// <returns>What it's weighed by</returns>
		private static HookRules.Candidate HookCandidate(Village village, QuestRecord record)
		{
			return(new HookRules.Candidate { Raid = (record.Kind == QuestKind.RaidInfestedMines), Saved = HookSaving(village, record.Kind, record.Item), Lacking = record.Members.FindAll((string member) => !HasHook(village, member)).Count });
		}

		/// <summary>
		/// Checks whether a viking of a village carries a grappling hook that works
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="member">The viking's GUID</param>
		/// <returns>True when it does</returns>
		private static bool HasHook(Village village, string member)
		{
			return(FindMember(village, member) is Humanoid viking && VikingGear.HasHook(viking.GetInventory()));
		}

		/// <summary>
		/// Counts the grappling hooks in a village's chests that no viking setting out on a quest is still to fetch - worn
		/// ones too, which the vikings repair as they take them (see QuestLeaveJob.FetchHook)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="records">The village's quests</param>
		/// <returns>How many</returns>
		private static int FreeHooks(Village village, List<QuestRecord> records)
		{
			int free = 0;
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				free += chest.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => VikingGear.IsHook(item) && !VikingItems.IsCarried(item)).Count;
			}
			foreach (QuestRecord record in records)
			{
				if (record.Phase == QuestPhase.Leaving)
				{
					free -= record.Members.FindAll((string member) => record.HookOf(member) && FindMember(village, member) != null && !HasHook(village, member)).Count;
				}
			}
			return(Mathf.Max(0, free));
		}

		/// <summary>
		/// Checks whether a quest setting out takes a grappling hook for each of its vikings (see HookRules.Takes)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest</param>
		/// <returns>True when it does</returns>
		private static bool TakesHooks(Village village, QuestRecord record)
		{
			List<QuestRecord> others = ReadAll(village).FindAll((QuestRecord other) => other.Id != record.Id);
			List<HookRules.Candidate> waiting = others.FindAll((QuestRecord other) => other.Phase == QuestPhase.Waiting).ConvertAll((QuestRecord other) => HookCandidate(village, other));
			return(HookRules.Takes(HookCandidate(village, record), waiting, FreeHooks(village, others)));
		}

		/// <summary>
		/// How far past a village's edge its own boats can be moored to sail a quest from it, in meters - as far out as a
		/// village's boat is moored (see VillageBoatSite)
		/// </summary>
		private const float OwnBoatReach = 80f;

		/// <summary>
		/// The boats picked for a quest to sail in (see PickBoats) - the village's own with the crew of each, the crews of
		/// the new ones, and the biome whose best boat the new ones are, by VikingGear's order
		/// </summary>
		private class BoatPick
		{
			public List<Ship> Own;
			public List<List<string>> OwnCrews;
			public List<List<string>> BuiltCrews;
			public int BuiltBiome;

			/// <summary>
			/// How each of the village's own boats that can sail sets off, and those left where they lie as they have no way
			/// to the quest's sea
			/// </summary>
			public Dictionary<Ship, BoatStart> Starts;
			public List<Ship> Left;

			/// <summary>
			/// Lists the prefabs of the boats that sail
			/// </summary>
			/// <returns>The prefabs' names, like "Karve"</returns>
			public List<string> Prefabs()
			{
				List<string> prefabs = Own.GetRange(0, OwnCrews.Count).ConvertAll((Ship ship) => Utils.GetPrefabName(ship.gameObject));
				if (BuiltCrews.Count > 0)
				{
					prefabs.Add(TravelTime.BoatPrefab(BuiltBiome));
				}
				return(prefabs);
			}
		}

		/// <summary>
		/// How one of a village's own boats sets off on a quest - its road from where it lies, and where its crew pushes it
		/// off to first, or zero when it sails from there (see VikingBoat.PushOffKey)
		/// </summary>
		private class BoatStart
		{
			public TravelRoad Route;
			public Vector3 PushOff;
		}

		/// <summary>
		/// Works out how one of a village's own boats sets off on a quest, over water deep enough for it and clear of the
		/// village's dock. One in its berth in a harbor sails out by its own way, one at the dock facing out sails from
		/// there, and any other is pushed off to where it has room to turn first (see BoatRules.PushOffSpot)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="ship">The boat</param>
		/// <param name="sea">The sea the quest's road sets out across</param>
		/// <returns>How it does, or null when it has no way to the sea from where it lies</returns>
		private static BoatStart StartOf(Village village, Ship ship, TravelRoad sea)
		{
			Vector3 at = ship.transform.position;
			if (VikingBoat.InHarborBerth(ship))
			{
				return(new BoatStart { Route = BoatRules.QuestRoute(at, sea, 1) });
			}
			string prefab = Utils.GetPrefabName(ship.gameObject);
			VillageDocks.HalfSize(prefab, out float halfBeam, out float halfLength);
			float floor = ZoneSystem.instance.m_waterLevel - VillageShoreBoat.Draft(prefab);
			float room = VillageShoreBoat.Room(prefab);
			System.Func<float, float, float> height = VillageDocks.GroundAndDock(village);
			System.Func<Vector3, Vector3, bool> clear = (Vector3 from, Vector3 to) => VillageDocks.ClearWater(from, to, halfBeam, floor, height);
			if (VillageDocks.LiesOut(village, at, ship.transform.forward))
			{
				// The check is stricter than the boat needs, so one that fails it still sails for the sea's first point
				return(new BoatStart { Route = BoatRules.QuestRoute(at, sea, Mathf.Max(1, BoatRules.JoinSea(at, sea, clear))) });
			}
			if (!BoatRules.PushOffSpot(at, ship.transform.forward, halfLength, (Vector3 spot) => VillageDocks.HasRoom(spot, room, floor, height), clear, out Vector3 pushOff))
			{
				return(null);
			}
			int join = BoatRules.JoinSea(pushOff, sea, clear);
			return((join > 0) ? new BoatStart { Route = BoatRules.QuestRoute(at, sea, join), PushOff = pushOff } : null);
		}

		/// <summary>
		/// Picks the boats a quest sails in from its village, when its road sets out across the sea there (see
		/// BoatRules.QuestSea) - the village's own boats, no player's, that are loaded with nobody on board, the smallest
		/// that holds its vikings (see BoatRules.QuestBoats) and only those that hold up in the sea it crosses and have a
		/// way to it from where they lie (see StartOf), and new boats of the best kind the village's biome has, or a drakkar
		/// on a sea that boils, for the rest (see BoatRules.QuestCrews)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, its vikings picked</param>
		/// <param name="sea">The sea its road sets out across, with no waypoints when it goes on foot</param>
		/// <returns>The boats, or null when it doesn't sail</returns>
		private static BoatPick PickBoats(Village village, QuestRecord record, TravelRoad sea)
		{
			if (sea.Count < 2 || ZNetScene.instance == null || ZoneSystem.instance == null)
			{
				return(null);
			}
			bool burning = TravelPlanner.SeaBurns(sea);
			int biome = VillageCooking.VillageBiome(village);
			if (burning && !TravelTime.BoatSurvivesAshlands(biome))
			{
				biome = TravelTime.BiomeOfBoat("drakkar");
			}
			if (ZNetScene.instance.GetPrefab(TravelTime.BoatPrefab(biome)) == null)
			{
				return(null);
			}
			System.Converter<Ship, int> seats = (Ship ship) => TravelTime.BoatCrew(TravelTime.BiomeOfBoat(Utils.GetPrefabName(ship.gameObject)));
			Dictionary<Ship, BoatStart> starts = new Dictionary<Ship, BoatStart>();
			List<Ship> moored = new List<Ship>();
			List<Ship> left = new List<Ship>();
			foreach (Ship ship in OwnBoats(village, burning))
			{
				BoatStart start = StartOf(village, ship, sea);
				if (start == null)
				{
					left.Add(ship);
					continue;
				}
				moored.Add(ship);
				starts[ship] = start;
			}
			List<Ship> own = BoatRules.QuestBoats(moored.ConvertAll(seats), record.Members.Count).ConvertAll((int boat) => moored[boat]);
			List<List<string>> builtCrews = BoatRules.QuestCrews(record.Members, own.ConvertAll(seats), TravelTime.BoatCrew(biome), out List<List<string>> ownCrews);
			return(new BoatPick { Own = own, OwnCrews = ownCrews, BuiltCrews = builtCrews, BuiltBiome = biome, Starts = starts, Left = left });
		}

		/// <summary>
		/// Plans the boats a quest sails in from its village (see PickBoats) - each of the village's own taken over for the
		/// quest (see VikingBoat.Enlist), where it goes back to noted (see BoatHomes), and the new ones built by its first
		/// viking at the shore
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="record">The quest, its vikings picked, given its sea and boats</param>
		/// <param name="sea">The sea its road sets out across, with no waypoints when it goes on foot</param>
		/// <returns>True when it sails</returns>
		private static bool PlanBoats(Village village, QuestRecord record, TravelRoad sea)
		{
			BoatPick pick = PickBoats(village, record, sea);
			if (pick == null)
			{
				return(false);
			}
			List<Ship> own = pick.Own;
			List<List<string>> ownCrews = pick.OwnCrews;
			List<List<string>> builtCrews = pick.BuiltCrews;
			string built = TravelTime.BoatPrefab(pick.BuiltBiome);
			record.Sea = sea;
			record.Boats.Clear();
			Vector3 land = sea.Points[sea.Count - 1];
			for (int i = 0; i < ownCrews.Count; i++)
			{
				own[i].m_nview.ClaimOwnership();
				BoatHome home = BoatHomes.Leave(village, own[i], record.Id);
				record.Boats.Add(new QuestBoat { Prefab = home.Prefab, Owned = true, Home = home.Spot, HomeFacing = home.Facing, Crew = ownCrews[i] });
				BoatStart start = pick.Starts[own[i]];
				VikingBoat.Enlist(own[i], record.BoatGroup, i, ownCrews[i], start.Route, land, record.Id, village.Farm, start.PushOff);
			}
			foreach (Ship ship in pick.Left)
			{
				TestLog.Count("Boats", "left by a quest, no way to its sea");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Boat: the " + Utils.GetPrefabName(ship.gameObject) + " at " + Coords.Of(ship.transform.position) + ", facing " + ship.transform.eulerAngles.y.ToString("F0") + " degrees, is left by the quest " + record.Kind + " from the village at " + Coords.Of(village.Farm) + ", with no room to push off or no clear way to the sea from " + Coords.Of(sea.Points[0]));
				}
			}
			foreach (List<string> crew in builtCrews)
			{
				// It takes the place of one lost on an earlier quest, when there is one
				BoatHome lost = BoatHomes.Replace(village, built, record.Id);
				record.Boats.Add(new QuestBoat { Prefab = built, Owned = false, Home = ((lost != null) ? lost.Spot : Vector3.zero), HomeFacing = ((lost != null) ? lost.Facing : Vector3.zero), Crew = crew });
			}
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " sails from " + Coords.Of(sea.Points[0]) + " in " + ownCrews.Count + " of the village's boats and " + builtCrews.Count + " new " + TravelTime.BoatName(pick.BuiltBiome) + ((builtCrews.Count == 1) ? "" : "s"));
			return(true);
		}

		/// <summary>
		/// Finds a village's own boats a quest can sail in - ships of the vikings' kinds no player built, within
		/// OwnBoatReach of its edge, loaded with nobody on board and not out with other vikings or fetching someone out of
		/// the water, and on a sea that boils only those that hold up in it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="burning">Whether the sea the quest crosses boils</param>
		/// <returns>The boats</returns>
		private static List<Ship> OwnBoats(Village village, bool burning)
		{
			List<ZDO> near = new List<ZDO>();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + OwnBoatReach, near);
			List<Ship> found = new List<Ship>();
			foreach (ZDO zdo in near)
			{
				if (BoatLog.IsKind(zdo.GetPrefab()) && WhyPassedOver(village, zdo, burning, out Ship ship) == null)
				{
					found.Add(ship);
				}
			}
			if (TestLog.On || Player.m_debugMode)
			{
				LogPassedOver(village, burning);
			}
			return(found);
		}

		/// <summary>
		/// Finds why a quest can't sail in a boat by its village (see OwnBoats)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="zdo">The boat's ZDO, of one of the vikings' kinds</param>
		/// <param name="burning">Whether the sea the quest crosses boils</param>
		/// <param name="ship">Set to the boat, or null when it isn't loaded or wasn't looked up</param>
		/// <returns>Why, for the log, or null when it can</returns>
		private static string WhyPassedOver(Village village, ZDO zdo, bool burning, out Ship ship)
		{
			ship = null;
			if (zdo.GetLong(ZDOVars.s_creator, 0L) != 0L)
			{
				return("it's a player's");
			}
			if (zdo.GetString(VikingBoat.GroupKey, "").Length > 0)
			{
				return("other vikings sail it");
			}
			if (village.DistanceOutside(zdo.GetPosition()) > OwnBoatReach)
			{
				return("it lies more than " + OwnBoatReach.ToString("F0") + "m outside the village");
			}
			ZNetView instance = ZNetScene.instance.FindInstance(zdo);
			ship = ((instance != null) ? instance.GetComponent<Ship>() : null);
			if (ship == null)
			{
				return("it isn't loaded");
			}
			if (ship.m_players.Count > 0)
			{
				return("a player is on board");
			}
			if (VikingBoat.Of(ship) != null)
			{
				return("its last crew is only just done with it");
			}
			if (HarborBoat.Working(ship))
			{
				return("it's out fetching someone from the water");
			}
			if (burning && !TravelTime.BoatSurvivesAshlands(TravelTime.BiomeOfBoat(Utils.GetPrefabName(ship.gameObject))))
			{
				return("it would burn on the sea the quest crosses");
			}
			return(null);
		}

		/// <summary>
		/// How far past a village's edge the boats its quests pass over are looked for, in meters, so one that drifted off
		/// is found
		/// </summary>
		private const float PassedOverReach = 300f;

		/// <summary>
		/// Writes why a quest passes over each boat around its village (see BoatLog.PassedOver), or that there's none
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="burning">Whether the sea the quest crosses boils</param>
		private static void LogPassedOver(Village village, bool burning)
		{
			List<ZDO> near = new List<ZDO>();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + PassedOverReach, near);
			List<ZDO> boats = near.FindAll((ZDO zdo) => BoatLog.IsKind(zdo.GetPrefab()));
			foreach (ZDO zdo in boats)
			{
				string why = WhyPassedOver(village, zdo, burning, out Ship _);
				if (why != null)
				{
					BoatLog.PassedOver(zdo, why);
				}
			}
			if (boats.Count == 0)
			{
				BoatLog.NoBoat(village, PassedOverReach);
			}
		}

		/// <summary>
		/// How near the shore a quest set sail from a player has to be for its vikings to sail home where they can be
		/// seen, in meters, rather than come home with their boats moored
		/// </summary>
		private const float SailHomeWatch = BoatRules.QuestSailIn + 60f;

		/// <summary>
		/// Where a quest's boats sailing home come back from (see SailInStart) - the least distance out along the sea they
		/// come back from, in meters, how much nearer the shore each try after the first is, how much deeper than a boat
		/// needs the water there has to be, and how far around each boat's spot a game has to run, as far as its seats and
		/// a little drift reach, so no one on board stands frozen past the edge of where any game runs
		/// </summary>
		private const float SailInLeast = 40f;
		private const float SailInStep = 10f;
		private const float SailInDepth = 2f;
		private const float SailInClear = 15f;

		/// <summary>
		/// Brings a quest that sailed from its village home by boat while a player is near enough to see - each of its
		/// boats with any of its crew still living back out at sea (see SailInStart), with them on board. One left for the
		/// village (see KeepsBoat) sails in to its home or an empty berth at its dock (see DockWay), and any other to the
		/// shore it set sail from, where it's left, to be put back at its home later (see BoatHomes.Update), or broken up. A
		/// boat whose crew all died is lost with them
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to</param>
		/// <param name="entry">The quest's vikings coming home, those brought in on board taken out of it</param>
		/// <param name="living">The snapshots of those of them still living</param>
		/// <returns>True when they sail home, and false when they come home the usual way</returns>
		internal static bool SailHome(Village village, List<ZDO> vikings, TravelEntry entry, List<byte[]> living)
		{
			QuestRecord record = Read(village, entry.QuestId);
			if (record == null || !record.BySea || living.Count == 0 || ZNetScene.instance == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			// The sea's points are the middles of the squares its road was planned on, at height 0
			Vector3 shore = record.Sea.Points[0];
			shore.y = ZoneSystem.instance.m_waterLevel;
			if (!Player.IsPlayerInRange(shore, SailHomeWatch))
			{
				return(false);
			}
			Dictionary<string, byte[]> alive = LivingById(living);
			int boats = record.Boats.FindAll((QuestBoat plan) => plan.Crew.Exists((string member) => alive.ContainsKey(member))).Count;
			if (!SailInStart(record.Sea, (boats / 2) * VikingBoat.SailInSpacing, out TravelRoad home, out Vector3 start, out float reach))
			{
				Plugin.Log.LogInfo("Quest: " + record.Kind + " has nowhere out at sea to sail home to the village at " + Coords.Of(village.Farm) + " from - no spot " + SailInLeast.ToString("F0") + "m to " + BoatRules.QuestSailIn.ToString("F0") + "m out from " + Coords.Of(shore) + " with water deep enough that a game runs - so its boats are moored and its vikings come home the usual way");
				TestLog.Count("Quests", record.Kind + " moored with nowhere to sail home from");
				return(false);
			}
			Vector3 facing = ((home.Count > 1) ? home.Points[1] : shore) - start;
			facing.y = 0f;
			Vector3 side = Vector3.Cross(Vector3.up, (facing.sqrMagnitude > 0.01f) ? facing.normalized : Vector3.forward);
			HashSet<string> keptKinds = new HashSet<string>();
			string group = "home" + record.BoatGroup;
			int placed = 0;
			for (int i = 0; i < record.Boats.Count; i++)
			{
				QuestBoat plan = record.Boats[i];
				List<string> crew = plan.Crew.FindAll((string member) => alive.ContainsKey(member));
				GameObject prefab = ZNetScene.instance.GetPrefab(plan.Prefab);
				// One that got stuck by the village never left, so its crew comes home the way they went, on foot
				if (crew.Count == 0 || prefab == null || (plan.Home != Vector3.zero && BoatHomes.Standing(village, plan.Home)))
				{
					continue;
				}
				float offset = ((placed + 1) / 2) * ((placed % 2 == 1) ? 1f : -1f) * VikingBoat.SailInSpacing;
				Vector3 spot = start + side * offset;
				TravelRoad route = new TravelRoad();
				route.Add(spot, TravelLeg.Foot);
				for (int p = 1; p < home.Count; p++)
				{
					route.Add(home.Points[p], TravelLeg.Sea);
				}
				bool kept = KeepsBoat(village, plan, keptKinds);
				Vector3 land = shore;
				Vector3 berth = Vector3.zero;
				bool docks = (kept && DockWay(village, plan, ref route, ref land, out berth));
				VikingBoat boat = VikingBoat.Build(prefab, spot, facing, group, i, crew, route, land, 0, 0);
				if (boat == null)
				{
					continue;
				}
				placed++;
				boat.MarkQuest(record.Id, true, plan.Owned, village.Farm);
				boat.SetKept(kept);
				boat.SetHome(plan.Home, plan.HomeFacing);
				if (docks)
				{
					boat.SetBerth(berth);
				}
				for (int seat = 0; seat < crew.Count; seat++)
				{
					byte[] snapshot = alive[crew[seat]];
					ZDO zdo = VillageRespawn.SpawnArrivalAt(village, vikings, snapshot, boat.Seat(seat).position, false);
					if (zdo != null)
					{
						zdo.Set(VikingBoat.BoatKey, boat.Key);
						zdo.Set(VikingBoat.BoardKey, (int)Crossing.Aboard);
						entry.Vikings.Remove(snapshot);
					}
				}
				boat.StartHomeward();
			}
			if (placed == 0)
			{
				return(false);
			}
			BoatHomes.SailIn(village, record.Id);
			Plugin.Log.LogInfo("Quest: " + record.Kind + " sails home to the village at " + Coords.Of(village.Farm) + " in " + placed + " boats, from " + Coords.Of(start) + ", " + reach.ToString("F0") + "m out along its sea");
			TestLog.Count("Quests", record.Kind + " sailed home");
			return(true);
		}

		/// <summary>
		/// Finds the way for a boat sailing home to its village's dock - to its home when that's an empty berth there, or
		/// else any empty berth (see VillageDocks.FreeBerth and VillageDocks.WayIn) - when a game runs both the berth and
		/// where it turns to back in to it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="plan">The boat</param>
		/// <param name="route">Its road home to the shore, changed to end where it turns when it has a berth</param>
		/// <param name="land">Where it lands, changed to the spot ashore beside the dock when it has a berth</param>
		/// <param name="berth">Set to where its middle goes in the berth</param>
		/// <returns>False when it has no berth it can get to</returns>
		private static bool DockWay(Village village, QuestBoat plan, ref TravelRoad route, ref Vector3 land, out Vector3 berth)
		{
			berth = plan.Home;
			bool home = (berth != Vector3.zero && VillageDocks.AtDock(village, berth) && !VillageDocks.Taken(berth));
			if (!home && !VillageDocks.FreeBerth(village, plan.Prefab, out berth, out Vector3 _))
			{
				LogNoDockWay(village, plan, "the village has no dock with an empty berth");
				return(false);
			}
			if (!VillageDocks.WayIn(village, plan.Prefab, route, berth, out TravelRoad road, out Vector3 ashore))
			{
				LogNoDockWay(village, plan, "it has no clear water from its road home to its berth at " + Coords.Of(berth));
				return(false);
			}
			if (!RunByAnyone(berth) || !RunByAnyone(road.Points[road.Count - 1]))
			{
				LogNoDockWay(village, plan, "no game runs its berth at " + Coords.Of(berth) + " and where it turns at " + Coords.Of(road.Points[road.Count - 1]));
				return(false);
			}
			route = road;
			land = ashore;
			return(true);
		}

		/// <summary>
		/// Logs, in debug mode or a test run, why a boat sailing home lands at the shore rather than at the dock
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="plan">The boat</param>
		/// <param name="why">Why</param>
		private static void LogNoDockWay(Village village, QuestBoat plan, string why)
		{
			TestLog.Count("Boats", "sailed home to the shore, not the dock");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Boat: a " + plan.Prefab + " sailing home to the village at " + Coords.Of(village.Farm) + " makes for the shore rather than the dock, as " + why);
			}
		}

		/// <summary>
		/// Finds where a quest's boats sailing home come back from - as far out along its sea as BoatRules.QuestSailIn, or
		/// nearer the shore a SailInStep at a time down to SailInLeast, until the spot is on water deeper than SailInDepth
		/// and a game runs everything within SailInClear of each boat's spot (see RunAround)
		/// </summary>
		/// <param name="sea">The quest's sea (see BoatRules.QuestSea)</param>
		/// <param name="spread">How far to either side of the spot the boats go, in meters</param>
		/// <param name="home">Set to the road home from the spot</param>
		/// <param name="start">Set to the spot, on the water</param>
		/// <param name="reach">Set to how far out along the sea the spot is, in meters</param>
		/// <returns>False when no spot is</returns>
		private static bool SailInStart(TravelRoad sea, float spread, out TravelRoad home, out Vector3 start, out float reach)
		{
			float water = ZoneSystem.instance.m_waterLevel;
			for (reach = BoatRules.QuestSailIn; reach >= SailInLeast; reach -= SailInStep)
			{
				start = BoatRules.SailInFrom(sea, reach, out home);
				start.y = water;
				if (ZoneSystem.instance.GetGroundHeight(start) < water - SailInDepth && RunAround(start, SailInClear + spread))
				{
					return(true);
				}
			}
			home = null;
			start = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// How many points, evenly spaced around a spot, RunAround looks at
		/// </summary>
		private const int RunAroundPoints = 8;

		/// <summary>
		/// Checks whether a game runs a spot and RunAroundPoints points evenly spaced around it at a distance (see
		/// RunByAnyone)
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="radius">How far around it, in meters</param>
		/// <returns>True when one runs them all</returns>
		private static bool RunAround(Vector3 spot, float radius)
		{
			if (!RunByAnyone(spot))
			{
				return(false);
			}
			for (int i = 0; i < RunAroundPoints; i++)
			{
				float angle = i * Mathf.PI * 2f / RunAroundPoints;
				if (!RunByAnyone(spot + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether any player's game runs a point - this one's own, or a peer's - by the area the game hands it,
		/// which takes in the wards they reach and the village they're in (see AreaRunner and VillageSimulation.CoversRun)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when one does</returns>
		private static bool RunByAnyone(Vector3 point)
		{
			if (ZNet.instance == null || ZDOMan.instance == null)
			{
				return(false);
			}
			if (!ZNet.instance.IsDedicated() && ZDOMan.instance.IsInPeerActiveArea(point, ZDOMan.GetSessionID()))
			{
				return(true);
			}
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (peer.IsReady() && ZDOMan.instance.IsInPeerActiveArea(point, peer.m_uid))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Moors the boats a quest that sailed from its village comes home in while no player is near to see them sail in
		/// - each with any of its crew still living that's left for the village (see KeepsBoat). A boat whose crew all died
		/// is lost with them
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="entry">The quest's vikings coming home</param>
		/// <param name="living">The snapshots of those of them still living</param>
		internal static void MoorQuestBoats(Village village, TravelEntry entry, List<byte[]> living)
		{
			QuestRecord record = Read(village, entry.QuestId);
			if (record == null || !record.BySea)
			{
				return;
			}
			Dictionary<string, byte[]> alive = LivingById(living);
			HashSet<string> keptKinds = new HashSet<string>();
			foreach (QuestBoat plan in record.Boats)
			{
				// One that got stuck by the village never left
				bool stayed = (plan.Home != Vector3.zero && BoatHomes.Standing(village, plan.Home));
				if (!stayed && plan.Crew.Exists((string member) => alive.ContainsKey(member)) && KeepsBoat(village, plan, keptKinds))
				{
					VillageShoreBoat.MoorAnother(village, plan.Prefab, plan.Home, plan.HomeFacing);
				}
			}
		}

		/// <summary>
		/// Checks whether a quest's boat is left for its village once its vikings are home - the village's own always, and
		/// a new one when it takes a lost one's place, or the village has no boat of its kind yet, out on another quest or
		/// lost ones included, nor another of the quest's boats of that kind kept
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="plan">The boat</param>
		/// <param name="keptKinds">The kinds of the quest's boats kept so far, added to</param>
		/// <returns>True when it's left</returns>
		private static bool KeepsBoat(Village village, QuestBoat plan, HashSet<string> keptKinds)
		{
			bool kept = (plan.Owned || plan.Home != Vector3.zero || (!keptKinds.Contains(plan.Prefab) && !BoatHomes.Has(village, plan.Prefab) && !VikingBoat.HasSuchBoat(village, plan.Prefab.GetStableHashCode(), null)));
			if (kept)
			{
				keptKinds.Add(plan.Prefab);
			}
			return(kept);
		}

		/// <summary>
		/// Finds the PC vikings of a quest coming home by their GUIDs
		/// </summary>
		/// <param name="living">Their snapshots</param>
		/// <returns>Each snapshot, by the viking's GUID</returns>
		private static Dictionary<string, byte[]> LivingById(List<byte[]> living)
		{
			Dictionary<string, byte[]> alive = new Dictionary<string, byte[]>();
			foreach (byte[] snapshot in living)
			{
				string id = VikingIdentity.OfSnapshot(snapshot);
				if (id.Length > 0)
				{
					alive[id] = snapshot;
				}
			}
			return(alive);
		}

		/// <summary>
		/// Says roughly when a quest is due back
		/// </summary>
		/// <param name="record">The quest</param>
		/// <returns>The phrase, like "tomorrow" (see TravelTime.Phrase)</returns>
		public static string DuePhrase(QuestRecord record)
		{
			if (ZNet.instance == null || EnvMan.instance == null)
			{
				return("");
			}
			double now = ZNet.instance.GetTimeSeconds();
			double due = now + (record.Due - NetTime.Now()) / (double)NetTime.Ticks(1f);
			return(TravelTime.Phrase(now, due, EnvMan.instance.m_dayLengthSec));
		}

		/// <summary>
		/// Works out whether a village is trapped and the spot its vikings leave from - a spot outside it they can walk to
		/// from its middle, or when there's none, the spot nearest its edge they can reach - kept for TrappedKeep
		/// seconds. When no spot outside was found while some of those tried couldn't be judged yet, as their zones
		/// hadn't settled or their navmesh wasn't built, the way out isn't known yet, and nothing is kept, so it's looked
		/// at again - for up to QuestRules.ExitWait, after which the village counts as trapped. A city's way out isn't
		/// known yet either while it waits for its gates (see WaitsForGates), or while every spot tried has its way through
		/// the gate nearest it held by an enemy (see ExitHeldBy), and one kept is worked out again once its gate is held
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The spot, whether the village is trapped, and whether that's known yet</returns>
		private static Exit ExitOf(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			// Shut gates wall a city in on the navmesh, so its way out is only worked out through open ones
			if (village.IsCity() && WaitsForGates(village))
			{
				return(new Exit { At = Time.time, Spot = village.RallyPoint(), Trapped = true, Known = false });
			}
			// A city's way out kept is worked out again once an enemy holds the gate it goes through
			if (exits.TryGetValue(id, out Exit known) && Time.time - known.At < TrappedKeep && (known.Trapped || ExitHeldBy(village, known.Spot, out Vector3 _) == null))
			{
				return(known);
			}
			Exit exit = new Exit { At = Time.time, Spot = village.RallyPoint(), Trapped = true, Known = true };
			Vector3 from = village.RallyPoint();
			Vector3 lastTried = Vector3.zero;
			List<Vector3> path = new List<Vector3>();
			List<string> failed = new List<string>();
			bool noSpot = false;
			Village.OpenMisses misses = null;
			int held = 0;
			string heldBy = "";
			for (int i = 0; i < TrappedTries && Pathfinding.instance != null; i++)
			{
				misses = new Village.OpenMisses();
				if (!village.ArrivalSpot(out Vector3 spot, misses))
				{
					noSpot = true;
					break;
				}
				// A city's quests leave by a gate no enemy holds
				Character enemy = ExitHeldBy(village, spot, out Vector3 gate);
				if (enemy != null)
				{
					held++;
					heldBy = "the last by a hostile " + Utils.GetPrefabName(enemy.gameObject) + " at " + Coords.Of(enemy.transform.position) + " on the way from " + Coords.Of(spot) + " through the gate at " + Coords.Of(gate);
					continue;
				}
				lastTried = spot;
				if (Pathfinding.instance.GetPath(from, spot, path, Pathfinding.AgentType.Humanoid, true))
				{
					exit.Trapped = false;
					exit.Spot = spot;
					break;
				}
				failed.Add(Coords.Of(spot) + ", " + PathFailure(from, spot, path));
			}
			// With every spot tried by a held gate, the city waits for a later look rather than taking itself as trapped
			if (exit.Trapped && held > 0)
			{
				bool fresh = (!exitHeld.TryGetValue(id, out float lastLook) || Time.time - lastLook > QuestRules.ExitWaitGap);
				exitHeld[id] = Time.time;
				if (fresh)
				{
					TestLog.Count("Quests", "way out held by an enemy at every gate tried, looked at again");
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Quest: the city at " + Coords.Of(village.Farm) + " waits for a way out by a gate no enemy holds - " + held + " of the spots outside it tried had theirs held, " + heldBy);
					}
				}
				exit.Known = false;
				return(exit);
			}
			exitHeld.Remove(id);
			if (exit.Trapped && noSpot && misses.NotKnownYet())
			{
				bool noted = exitUnknown.TryGetValue(id, out KeyValuePair<float, float> wait);
				float since = QuestRules.ExitWaitStart(noted, wait.Key, wait.Value, Time.time);
				exitUnknown[id] = new KeyValuePair<float, float>(since, Time.time);
				if (QuestRules.WaitForExit(since, Time.time))
				{
					if (since == Time.time)
					{
						TestLog.Count("Trapped villages, by why a way out failed", "not known yet, looked at again");
						if (TestLog.On || Player.m_debugMode)
						{
							Plugin.Log.LogInfo("Quest: whether the village at " + Coords.Of(village.Farm) + " is trapped isn't known yet, so it's looked at again for up to " + QuestRules.ExitWait.ToString("F0") + "s - no open spot outside it was found, " + misses.Describe());
						}
					}
					exit.Known = false;
					return(exit);
				}
			}
			exitUnknown.Remove(id);
			if (noSpot)
			{
				TestLog.Count("Trapped villages, by why a way out failed", "no spot outside found");
			}
			if (exit.Trapped)
			{
				// The farthest it can get toward a spot outside is as near the edge as it gets
				Vector3 toward = ((lastTried != Vector3.zero) ? lastTried : village.Farm + Vector3.forward * (village.Radius + 10f));
				string fallback = "no navmesh";
				if (Pathfinding.instance != null)
				{
					fallback = "no path at all toward " + Coords.Of(toward);
					if (Pathfinding.instance.GetPath(from, toward, path, Pathfinding.AgentType.Humanoid, false) && path.Count > 0)
					{
						exit.Spot = path[path.Count - 1];
						fallback = "the farthest it gets toward " + Coords.Of(toward) + " is " + Utils.DistanceXZ(exit.Spot, toward).ToString("F1") + "m short of it";
					}
				}
				string why = ((failed.Count > 0) ? failed.Count + " of " + TrappedTries + " spots outside it tried from " + Coords.Of(from) + " had no whole path there - " + string.Join("; ", failed) : "no spot outside it tried from " + Coords.Of(from)) + (noSpot ? ", then no open spot outside it was found, " + misses.Describe() : "");
				Plugin.Log.LogInfo("Quest: the village at " + Coords.Of(village.Farm) + " is trapped, so its vikings leave from " + Coords.Of(exit.Spot) + " - " + why + ", and " + fallback);
			}
			exits[id] = exit;
			return(exit);
		}

		/// <summary>
		/// Finds an enemy holding a city's way out to a spot outside it, near the gate nearest the spot or the way there
		/// (see CityGates.WayInHeldBy) - none for any other village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">The spot outside</param>
		/// <param name="gate">Set to the gate nearest the spot, or zero for a village that isn't a city</param>
		/// <returns>The enemy, or null when none holds the way</returns>
		private static Character ExitHeldBy(Village village, Vector3 spot, out Vector3 gate)
		{
			gate = Vector3.zero;
			return(village.IsCity() ? CityGates.WayInHeldBy(village, spot, out gate) : null);
		}

		/// <summary>
		/// Checks whether a city waits for its gates before working out its way out - while they're shut, or open with the
		/// navmesh through them not caught up yet (see CityGates.ReadyForQuests) - all night, and by day for up to
		/// QuestRules.GateWait, after which its way out is worked out with them as they are. Writes to the log as a wait
		/// starts and as one by day runs out
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>True when it waits</returns>
		private static bool WaitsForGates(Village city)
		{
			ZDOID id = city.Zdo.m_uid;
			if (CityGates.ReadyForQuests(city, out string why))
			{
				gateUnknown.Remove(id);
				return(false);
			}
			bool noted = gateUnknown.TryGetValue(id, out KeyValuePair<float, float> wait);
			bool fresh = (!noted || Time.time - wait.Value > QuestRules.ExitWaitGap);
			bool night = EnvMan.IsNight();
			if (fresh)
			{
				TestLog.Count("Trapped villages, by why a way out failed", "city gates not open yet, waited");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Quest: whether the city at " + Coords.Of(city.Farm) + " is trapped waits for its gates, " + why + ", " + (night ? "until the morning" : "for up to " + QuestRules.GateWait.ToString("F0") + "s"));
				}
			}
			// The wait by day counts from the first look in daylight, however long the gates were shut overnight
			if (night)
			{
				gateUnknown[id] = new KeyValuePair<float, float>(Time.time, Time.time);
				return(true);
			}
			float since = QuestRules.ExitWaitStart(noted, wait.Key, wait.Value, Time.time);
			gateUnknown[id] = new KeyValuePair<float, float>(since, Time.time);
			if (QuestRules.WaitForGates(since, Time.time))
			{
				return(true);
			}
			if (noted && QuestRules.WaitForGates(wait.Key, wait.Value))
			{
				TestLog.Count("Trapped villages, by why a way out failed", "city gates not open after the wait");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Quest: the city at " + Coords.Of(city.Farm) + " waited " + QuestRules.GateWait.ToString("F0") + "s for its gates, so its way out is worked out with them as they are - " + why);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out why there's no whole path between two spots, for the log and counted - one of them not snapping to
		/// the navmesh the way the game's path finding snaps them, only a partial path, ending how far short, or no path
		/// at all
		/// </summary>
		/// <param name="from">Where the path starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="path">A list for the path's corners, cleared</param>
		/// <returns>Why, like "only a partial path, ending 12.0m short of it"</returns>
		private static string PathFailure(Vector3 from, Vector3 to, List<Vector3> path)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			Pathfinding.AgentSettings settings = pathfinding.GetSettings(Pathfinding.AgentType.Humanoid);
			string why;
			string kind;
			Vector3 start = from;
			Vector3 end = to;
			if (!pathfinding.SnapToNavMesh(ref start, true, settings))
			{
				why = "the start off the navmesh";
				kind = why;
			}
			else if (!pathfinding.SnapToNavMesh(ref end, true, settings))
			{
				why = "the spot off the navmesh";
				kind = why;
			}
			else if (pathfinding.GetPath(from, to, path, Pathfinding.AgentType.Humanoid, false) && path.Count > 0)
			{
				why = "only a partial path, ending " + Utils.DistanceXZ(path[path.Count - 1], to).ToString("F1") + "m short of it";
				kind = "only a partial path";
			}
			else
			{
				why = "no path at all";
				kind = why;
			}
			path.Clear();
			TestLog.Count("Trapped villages, by why a way out failed", kind);
			return(why);
		}

		/// <summary>
		/// Checks whether a village was found trapped when its last quest set out, so its vikings come back inside it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Set to the spot they come back to</param>
		/// <returns>True when it was</returns>
		public static bool TrappedSpot(Village village, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (village == null || village.Zdo == null || !exits.TryGetValue(village.Zdo.m_uid, out Exit exit) || !exit.Trapped)
			{
				return(false);
			}
			spot = exit.Spot;
			return(true);
		}

		/// <summary>
		/// Checks whether a village is trapped - walled in or ringed by water, with no way out its vikings can walk - which
		/// it isn't taken to be while that isn't known yet (see ExitOf)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it is</returns>
		public static bool IsTrapped(Village village)
		{
			Exit exit = ExitOf(village);
			return(exit.Known && exit.Trapped);
		}

		/// <summary>
		/// Finds a loaded viking of a village by its GUID
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="member">The viking's GUID</param>
		/// <returns>The viking, or null when it isn't loaded here</returns>
		private static Character FindMember(Village village, string member)
		{
			return(village.Vikings().Find((Character viking) => viking != null && viking.m_nview != null && viking.m_nview.IsValid() && VikingIdentity.Get(viking.m_nview.GetZDO()) == member));
		}

		/// <summary>
		/// Checks whether a viking is a city's Jarl
		/// </summary>
		/// <param name="viking">The viking, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsJarl(Character viking)
		{
			return(viking != null && CityFolk.IsJarl(viking.m_nview.GetZDO()));
		}

		/// <summary>
		/// Counts a village's vikings out on its quests - those on them that aren't among the vikings it has - so it
		/// doesn't bring in others in their place
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">Its PC vikings' ZDOs</param>
		/// <returns>How many are away</returns>
		public static int AwayCount(Village village, List<ZDO> vikings)
		{
			return(AwayProfessions(village, vikings).Count);
		}

		/// <summary>
		/// Lists the professions of a village's vikings out on its quests (see AwayCount), so a city's new viking doesn't
		/// take the place of one of them
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">Its PC and NPC vikings' ZDOs</param>
		/// <returns>What each one is, its profession None in a village</returns>
		public static List<CityProfessions.Role> AwayProfessions(Village village, List<ZDO> vikings)
		{
			HashSet<string> here = new HashSet<string>();
			foreach (ZDO zdo in vikings)
			{
				here.Add(VikingIdentity.Get(zdo));
			}
			return(QuestRecord.ProfessionsAway(ReadAll(village), here));
		}

		/// <summary>
		/// Lists what each of a city's mages out on its quests is, so no new mage comes for one who is coming back
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its PC and NPC vikings' ZDOs</param>
		/// <returns>What each one is</returns>
		public static List<CityProfessions.Role> MagesAway(Village village, List<ZDO> vikings)
		{
			return(QuestRecord.ProfessionsAway(ReadAll(village), new HashSet<string>(vikings.ConvertAll((ZDO zdo) => VikingIdentity.Get(zdo))), true));
		}

		/// <summary>
		/// Lists a city's Watch vikings out on its quests, so a new one isn't given the shift of one who is coming back
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its PC and NPC vikings' ZDOs</param>
		/// <returns>Each one's shift, and whether it's a Dvergr and a mage</returns>
		public static List<CityProfessions.Watcher> WatchAway(Village village, List<ZDO> vikings)
		{
			HashSet<string> here = new HashSet<string>(vikings.ConvertAll((ZDO zdo) => VikingIdentity.Get(zdo)));
			return(QuestRecord.GuardsAway(ReadAll(village), here).FindAll((CityGuardRelief.Post post) => post.Profession == CityProfessions.Profession.Watch && !here.Contains(post.Guard)).ConvertAll((CityGuardRelief.Post post) => new CityProfessions.Watcher { Shift = post.Shift, Dvergr = post.Dvergr, Mage = post.Mage }));
		}

		/// <summary>
		/// Checks whether any of a village's quests is out - setting out, or away and not yet home
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when one is</returns>
		public static bool AnyOut(Village village)
		{
			return(ReadAll(village).Exists((QuestRecord record) => record.Phase == QuestPhase.Leaving || record.Phase == QuestPhase.Away));
		}

		/// <summary>
		/// Checks whether a viking coming in from the road is coming home from a quest of a village - it set out from
		/// there - from the values it was kept as
		/// </summary>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <param name="village">The village</param>
		/// <returns>True when it is</returns>
		public static bool ComingHome(byte[] snapshot, Village village)
		{
			VillageDeparted.VikingValues values = VillageDeparted.Decode(snapshot);
			if (values == null)
			{
				return(false);
			}
			// A bool is kept as an int
			bool gone = values.Ints.Exists((KeyValuePair<int, int> entry) => entry.Key == QuestGoneKey && entry.Value != 0);
			KeyValuePair<int, Vector3> from = values.Vec3s.Find((KeyValuePair<int, Vector3> entry) => entry.Key == QuestVillageKey);
			return(gone && from.Key == QuestVillageKey && Utils.DistanceXZ(from.Value, village.Farm) <= FarmMatch);
		}

		/// <summary>
		/// Checks whether a viking coming in from the road comes home out of the portal of its village it left through
		/// (see QuestRecord.ByPortal), from the values it was kept as
		/// </summary>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <returns>True when it does</returns>
		public static bool ComingHomeByPortal(byte[] snapshot)
		{
			VillageDeparted.VikingValues values = VillageDeparted.Decode(snapshot);
			// A bool is kept as an int
			return(values != null && values.Ints.Exists((KeyValuePair<int, int> entry) => entry.Key == QuestPortalKey && entry.Value != 0));
		}

		/// <summary>
		/// Checks whether a viking coming in from the road died on the quest it was out on (see QuestOutcome.Died), from
		/// the values it was kept as
		/// </summary>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <returns>True when it did</returns>
		public static bool DiedOnQuest(byte[] snapshot)
		{
			VillageDeparted.VikingValues values = VillageDeparted.Decode(snapshot);
			int at = ((values != null) ? values.Bytes.FindIndex((KeyValuePair<int, byte[]> entry) => entry.Key == QuestOutcomeKey) : -1);
			QuestOutcome outcome = ((at >= 0) ? QuestOutcome.Decode(values.Bytes[at].Value) : null);
			return(outcome != null && outcome.Died);
		}

		/// <summary>
		/// Notes the death of a viking that died on a quest of a village, as the others come home without it - the way a
		/// viking dying at home is noted, so a city hands on its place (see CityDeaths), another comes in its place in
		/// time, the village remembers it by name and picks another joker when it was theirs, and the neighbors hear of it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <param name="body">Its ZDO when it came back into the world, about to be taken out of it, or null</param>
		public static void FellOnQuest(Village village, byte[] snapshot, ZDO body = null)
		{
			if (ZRoutedRpc.instance == null)
			{
				return;
			}
			VillageDeparted.VikingValues values = VillageDeparted.Decode(snapshot);
			string name = "";
			string author = "";
			if (values != null)
			{
				VikingNames.ReadRaw(values, out name, out author);
			}
			string shown = VikingNames.Filter(name, author).RemoveRichTextTags().Trim();
			if (values != null)
			{
				// A city's dead viking's place is taken up, and its widow or widower remarried, before the new viking comes
				CityDeaths.OnDeath(village.Farm, village, CityDeaths.Of(values, shown), body);
				VillageJoker.OnDeathAway(village.Farm, values);
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, VillageRespawn.DeathRpc, village.Farm, NetTime.Now(), false);
			if (name.Length > 0)
			{
				VillageFallen.Report(village.Farm, name, author, values.Bytes.Find((KeyValuePair<int, byte[]> entry) => entry.Key == VikingCore.DataKey).Value);
			}
			NeighborNews.Report(NeighborEvent.Death, village.Farm, VillageNames.Get(village), shown);
			TestLog.Count("Quests", "vikings who died on one");
			Plugin.Log.LogInfo("Quest: " + ((shown.Length > 0) ? shown : "a viking") + " of the village at " + Coords.Of(village.Farm) + " died on it and didn't come home");
		}

		/// <summary>
		/// Notes that a village's quest has come back, as the first of its vikings come in, so it can pick another once
		/// it has rested
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="questId">The quest's ID</param>
		public static void Returned(Village village, string questId)
		{
			QuestRecord record = Read(village, questId);
			if (record == null)
			{
				return;
			}
			Remove(village, questId);
			NoteBack(village, record);
			if (QuestRules.WorthTalkingAbout(record.Kind))
			{
				NeighborNews.Report(NeighborEvent.QuestBack, village.Farm, VillageNames.Get(village), record.Kind + "|" + record.Item);
			}
			TestLog.Count("Quests", record.Kind + " came back");
			Plugin.Log.LogInfo("Quest: " + record.Kind + " came back to the village at " + Coords.Of(village.Farm));
		}

		/// <summary>
		/// Notes when a village's quest is now due back, as the server worked it out from the trip its vikings make (see
		/// VillageTravel.PlanQuest) - so what the village says of when they're back follows the trip, not its guess as it
		/// sent them - on the client that runs the village
		/// </summary>
		/// <param name="farm">Where the village stands</param>
		/// <param name="questId">The quest's ID</param>
		/// <param name="due">When it's due back, in ZNet time ticks</param>
		public static void DueChanged(Vector3 farm, string questId, long due)
		{
			Village village = Village.ForFarm(farm);
			if (village == null || !village.IsOwner())
			{
				return;
			}
			QuestRecord record = Read(village, questId);
			if (record == null || record.Due == due)
			{
				return;
			}
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " is now due back in " + ((due - NetTime.Now()) / (float)NetTime.Ticks(1f)).ToString("F0") + "s, " + ((due - record.Due) / (float)NetTime.Ticks(1f)).ToString("+0;-0") + "s from before");
			record.Due = due;
			Write(village, record);
		}

		/// <summary>
		/// Describes everything behind a village's quests, for the vv_quest command - its goal and the next step
		/// toward it, the quest it's on and what each viking does on it, what would set off its other quests, and the
		/// roads to quests it knows
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The lines</returns>
		public static List<string> Report(Village village)
		{
			List<string> lines = new List<string>();
			ResourceBook book = ResourceBookGame.Get();
			string goal = village.Zdo.GetString(VillageLife.GoalKey, "");
			PlanStep step = VillageLife.CurrentGoalStep(village);
			lines.Add("Village at " + Coords.Of(village.Farm) + (village.IsOwner() ? ", run by this client" : ", run by another client"));
			lines.Add("Goal: " + ((goal.Length > 0) ? goal + " at quality " + village.Zdo.GetInt(VillageLife.GoalQualityKey, 1) : "none") + " - next step: " + ((step != null) ? step.Describe() : "none"));
			List<QuestRecord> records = ReadAll(village);
			if (records.Count == 0)
			{
				lines.Add("Quest: none");
			}
			foreach (QuestRecord record in records)
			{
				lines.Add(Headline(record, NetTime.Now(), DuePhrase(record)) + " - " + string.Join(", ", record.Names) + ", " + record.Amount + " wanted, " + record.ActiveSeconds.ToString("F0") + "s of work, quest biome " + record.QuestBiome + ", " + record.Wanted + " vikings wanted, leaving from " + Coords.Of(record.Exit) + (record.ByPortal ? " through a portal" : ""));
				for (int i = 0; i < record.Members.Count; i++)
				{
					lines.Add("  " + MemberLine(record, i));
				}
			}
			if (book != null)
			{
				VillageHoldings holdings = VillageLife.HoldingsOf(village);
				lines.Add("Food: " + (VillageLife.FoodLow(village) ? "low" : "enough") + (VillageLife.FoodGone(village) ? ", none found around it lately" : ", found around it lately") + ", short for " + VillageArrivals.Span(VillageLife.FoodShortTime(village)) + " in all since its last quest for food" + (VillageLife.FoodShortLong(village) ? ", long enough to go for more" : "") + (VillageLife.PreyGone(village) ? ", running down with no wild prey near, so it goes for more" : "") + " - wood in the chests: " + VillageLife.ChestWoodOf(village) + " of " + VillageLife.WoodGoalOf(village) + (village.IsCity() && CityNeeds.WantsWood(CityLedger.Of(village)) ? ", going for more" : "") + " - stone in the chests: " + VillageLife.ChestStoneOf(village) + (VillageLife.OutOfStone(village) ? ", out of stone" : ""));
				lines.Add("Treasure worth " + TreasureValue(holdings) + " coins, " + holdings.Count(ResourceBook.Coins) + " coins - sells at " + SellAt + " - biome " + holdings.Biome + ", stations: " + string.Join(", ", new List<string>(holdings.Stations.Keys)));
				lines.Add("Trapped: " + (IsTrapped(village) ? "yes, leaving from " + Coords.Of(ExitOf(village).Spot) : "no"));
				List<string> roads = new List<string>();
				foreach (QuestKind kind in System.Enum.GetValues(typeof(QuestKind)))
				{
					foreach (string item in RouteItems(book, kind))
					{
						RouteKeys(kind, item, out int thereKey, out int backKey, out int atKey, out int biomeKey);
						float there = village.Zdo.GetFloat(thereKey, -1f);
						if (there >= 0f)
						{
							float back = village.Zdo.GetFloat(backKey, there);
							float age = (NetTime.Now() - village.Zdo.GetLong(atKey, 0L)) / (float)NetTime.Ticks(1f);
							int biome = village.Zdo.GetInt(biomeKey, -1);
							roads.Add(kind + ((item.Length > 0) ? " " + item : "") + " " + there.ToString("F0") + "s" + ((Mathf.Abs(back - there) >= 1f) ? "/" + back.ToString("F0") + "s back" : "") + ((biome >= 0) ? ", to biome " + biome : "") + " (" + age.ToString("F0") + "s old)");
						}
					}
				}
				lines.Add("Roads known: " + ((roads.Count > 0) ? string.Join(", ", roads) : "none"));
			}
			long last = village.Zdo.GetLong(LastQuestKey, 0L);
			lines.Add("Last quest back " + ((last > 0L) ? ((NetTime.Now() - last) / (double)NetTime.Ticks(1f)).ToString("F0") + "s ago" : "never"));
			return(lines);
		}

		/// <summary>
		/// Lists what a quest can be for - each item a quest of its kind brings back, or "" for a quest for nothing in
		/// particular
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="kind">The quest</param>
		/// <returns>The items</returns>
		private static List<string> RouteItems(ResourceBook book, QuestKind kind)
		{
			List<string> items = new List<string> { "" };
			foreach (KeyValuePair<string, List<ResourceSource>> entry in book.Sources)
			{
				if (entry.Value.Exists((ResourceSource source) => source.Kind == SourceKind.Quest && source.Quest == kind))
				{
					items.Add(entry.Key);
				}
			}
			return(items);
		}

		/// <summary>
		/// Starts a quest of a kind for a village at once, for the vv_quest command - whatever the village wants,
		/// however long since its last and whatever the time of day - for the item given, by its prefab name in any case,
		/// or else the first a quest of that kind brings back that it's allowed to go for
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" for the first it can go for</param>
		/// <param name="roadAsked">Set to true when it waits for the server to plan the road, to be tried again</param>
		/// <returns>What happened</returns>
		public static string Force(Village village, QuestKind kind, string item, out bool roadAsked)
		{
			roadAsked = false;
			ResourceBook book = ResourceBookGame.Get();
			if (book == null || !village.IsOwner())
			{
				return("Only the client running the village can start its quests, once the game has loaded");
			}
			if (ReadAll(village).Count >= QuestRules.MostAtOnce(village.IsCity(), HungryVillages.GrowsNothing(village)))
			{
				return("The village is already on as many quests as it can be - vv_quest due brings them home");
			}
			List<string> routeItems = RouteItems(book, kind);
			if (item.Length > 0)
			{
				string named = routeItems.Find((string candidate) => candidate.Length > 0 && string.Equals(candidate, item, System.StringComparison.OrdinalIgnoreCase));
				if (named == null)
				{
					List<string> brought = routeItems.FindAll((string candidate) => candidate.Length > 0);
					return(kind + " doesn't bring back " + item + ((brought.Count > 0) ? " - it can go for " + string.Join(", ", brought) : " - it isn't for any item in particular"));
				}
				item = named;
			}
			VillageHoldings holdings = VillageLife.HoldingsOf(village);
			List<string> items = ((item.Length > 0) ? new List<string> { item } : routeItems);
			// An item the quest brings back is tried before going for nothing in particular
			items.Sort((string a, string b) => (a.Length == 0).CompareTo(b.Length == 0));
			Choice choice = null;
			foreach (string candidate in items)
			{
				choice = Possible(book, holdings, kind, candidate, ((candidate.Length > 0) ? ForcedAmount : 0));
				if (choice != null)
				{
					break;
				}
			}
			if (choice == null)
			{
				return("The village can't go on " + kind + " - its biome is too easy and too few of its vikings are geared for it, or it's missing a station or the coins");
			}
			if (RouteSeconds(village, choice.Kind, choice.Item) < 0f)
			{
				roadAsked = true;
				return("Asked the server for the road to " + kind);
			}
			if (choice.Kind == QuestKind.BuyBarley)
			{
				choice.Amount = ForcedAmount;
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(FoodTrade.Barley, ForcedAmount) };
			}
			else if (choice.Kind == QuestKind.TradeFood && village.IsCity())
			{
				choice.Buys = CityFoodTrips.BasketFor(CityLedger.Of(village), ForcedAmount, CitySpice.PastReserve(CityFoodTrips.PurseOf(holdings)));
				choice.Amount = FoodTrade.Count(choice.Buys);
			}
			else if (choice.Kind == QuestKind.TradeFood)
			{
				choice.Buys = FoodTrade.BasketFor(village);
				choice.Amount = FoodTrade.Count(choice.Buys);
			}
			else if (CitySpice.IsTrip(choice.Kind))
			{
				// A week of it as if the city had none, or as much as it can pay for
				CitySpice.Feasts spice = CitySpice.BoughtBy(choice.Kind);
				QuestRule rule = book.RuleOf(spice.Trip);
				int sets = Mathf.Max(1, CitySpice.SetsNeeded(spice, 0, rule.Stack, rule.Coins, CityFoodTrips.PurseOf(holdings)));
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(spice.Item, sets) };
				choice.Amount = sets * rule.Stack;
			}
			else if (choice.Kind == QuestKind.BuySupplies)
			{
				// All of each as if the village had none, or as much as it can pay for
				choice.Buys = MistlandsSupplies.Basket((string supply) => 0, CitySpice.PastReserve(CityFoodTrips.PurseOf(holdings)), FoodTrade.PriceOf);
				choice.Amount = FoodTrade.Count(choice.Buys);
			}
			else if (choice.Kind == QuestKind.BuyBait)
			{
				QuestRule rule = book.RuleOf(QuestKind.BuyBait);
				int sets = Mathf.Max(1, MistlandsSupplies.BaitSets(0, rule.Stack, rule.Coins, CitySpice.PastReserve(CityFoodTrips.PurseOf(holdings))));
				choice.Buys = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(MistlandsSupplies.Bait, sets) };
				choice.Amount = sets * rule.Stack;
			}
			village.Zdo.Set(CalledOffKey(choice.Kind, (choice.Item ?? "")), 0L);
			QuestRecord record = Plan(village, choice.Kind, choice.Item, choice.Amount, choice.Source, choice.Buys);
			if (record == null)
			{
				return("The village can't spare the vikings for " + kind + ", or has no tool for it");
			}
			SetOut(village, record);
			record = Read(village, record.Id);
			return((record != null) ? "Started " + kind + ((choice.Item.Length > 0) ? " for " + choice.Item : "") + " with " + string.Join(", ", record.Names) + ", due back " + DuePhrase(record) : "The quest's vikings aren't all loaded, so it was given up on");
		}

		/// <summary>
		/// Brings a village's quests home now, for the vv_quest command - on the server, which keeps its vikings, or
		/// for an admin of a server, by asking it to (see QuestCommand.AskDue)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What happened</returns>
		public static string DueNow(Village village)
		{
			List<QuestRecord> records = ReadAll(village);
			if (records.Count == 0)
			{
				return("The village isn't on a quest");
			}
			if (ZNet.instance == null)
			{
				return("Load a world first");
			}
			// Whether a client may is left to the server (see QuestCommand.OnDueAsked), which matches its admin list the way
			// the game does, taking a Steam ID with or without "Steam_" in front - the game's check on the client, against
			// the list it's sent, only takes one with it
			List<string> done = new List<string>();
			foreach (QuestRecord record in records)
			{
				if (!ZNet.instance.IsServer())
				{
					QuestCommand.AskDue(village.Farm, record.Id);
					done.Add("Asked the server to bring the vikings on " + record.Kind + " home now");
				}
				else
				{
					done.Add(MarkDue(village, record.Id, VillageTravel.DueNow(record.Id)));
				}
			}
			return(string.Join("\n", done));
		}

		/// <summary>
		/// Notes a village's quest due back now once the server has made its vikings due, when this client runs the
		/// village and it's still on that quest, and says how many are coming
		/// </summary>
		/// <param name="village">The village, or null when it isn't loaded here</param>
		/// <param name="questId">The quest's ID</param>
		/// <param name="count">How many of its vikings the server made due back</param>
		/// <returns>What happened</returns>
		internal static string MarkDue(Village village, string questId, int count)
		{
			QuestRecord record = ((village != null) ? Read(village, questId) : null);
			bool same = (record != null);
			if (same && village.IsOwner())
			{
				record.Due = NetTime.Now();
				Write(village, record);
			}
			string kind = (same ? record.Kind.ToString() : "the quest");
			return((count > 0) ? count + " vikings on " + kind + " are due back now" : "None of the quest's vikings have left the village yet");
		}

		/// <summary>
		/// Describes a village's quest for its debug summary (see VillageDebug) - the quest it's on and when it's due back,
		/// counting down, where its vikings are, and a line of them all (see MembersLine) - or with none, how long it
		/// rests before it looks for one
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="arrivals">The groups on their way to it (see VillageArrivals.Of), or null while the server hasn't
		/// answered</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <returns>The lines, ending in a line break</returns>
		public static string Describe(Village village, List<VillageArrivals.Arrival> arrivals, long now)
		{
			List<QuestRecord> records = ReadAll(village);
			if (records.Count == 0)
			{
				return("Quest: none - " + Resting(village, now) + "\n");
			}
			StringBuilder text = new StringBuilder();
			foreach (QuestRecord record in records)
			{
				text.Append(Headline(record, now, DuePhrase(record)) + "\n");
				if (record.Phase != QuestPhase.Waiting)
				{
					VillageArrivals.Arrival group = ((arrivals != null) ? arrivals.Find((VillageArrivals.Arrival arrival) => arrival.QuestId == record.Id) : null);
					if (arrivals == null)
					{
						text.Append("  Where they are: asking the server\n");
					}
					else if (group != null)
					{
						text.Append("  " + group.Count + " of " + record.Members.Count + " left the village, " + group.Where + "\n");
					}
					else
					{
						text.Append("  " + ((record.Phase == QuestPhase.Leaving) ? "None of them has left the village yet" : "None of them is on the road") + "\n");
					}
				}
				if (record.Leaves && !record.Going)
				{
					text.Append("  " + ReadyLine(village, record) + "\n");
				}
				if (record.Members.Count > 0)
				{
					text.Append("  " + MembersLine(record) + "\n");
				}
			}
			return(text.ToString());
		}

		/// <summary>
		/// Lists how far each of a quest's vikings has got with getting ready on one line
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest, its vikings getting ready to leave together</param>
		/// <returns>The line, like "Getting ready: Arne (Started, HasSpend), Erna (not packing yet)"</returns>
		private static string ReadyLine(Village village, QuestRecord record)
		{
			return("Getting ready: " + string.Join(", ", MusterOf(village, record).ConvertAll((QuestMuster.Member member) => NameOf(record, member.Id) + " (" + (!member.Here ? "not here" : (member.Frozen ? "standing frozen" : ((member.State != QuestMuster.PackState.None) ? member.State.ToString() : "not packing yet"))) + ")")));
		}

		/// <summary>
		/// Lists a quest's vikings on one line, separated by commas, each with what it does there in parentheses (see
		/// MemberDetails)
		/// </summary>
		/// <param name="record">The quest</param>
		/// <returns>The line, like "Arne (5 kills, bringing home 10 LoxPelt), Erna (bringing home nothing)"</returns>
		internal static string MembersLine(QuestRecord record)
		{
			List<string> members = new List<string>();
			for (int i = 0; i < record.Members.Count; i++)
			{
				string details = MemberDetails(record, i);
				members.Add(MemberName(record, i) + ((details.Length > 0) ? " (" + details + ")" : ""));
			}
			return(string.Join(", ", members));
		}

		/// <summary>
		/// Describes a quest on a line of its own - what it's for, where it's at and when it's due back, counting down,
		/// with the game's time it's due back by, and whether the village is trapped
		/// </summary>
		/// <param name="record">The quest</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="gameTime">When it's due back in the game's time (see DuePhrase), or ""</param>
		/// <returns>The line</returns>
		internal static string Headline(QuestRecord record, long now, string gameTime)
		{
			string due = "waiting for the morning";
			if (record.Phase != QuestPhase.Waiting)
			{
				due = "due back " + VillageArrivals.Countdown(record.Due, now) + ((gameTime.Length > 0 && gameTime != "now") ? " (game time: " + gameTime + ")" : "");
			}
			string ready = "";
			if (record.Phase == QuestPhase.Leaving && record.HeldSince == 0L && record.GoAt == 0L)
			{
				ready = " (" + ((record.StartedAt != 0L) ? "leaving together within " + System.Math.Max(0.0, (record.PackedBy(NetTime.Ticks(1f)) - now) / (double)NetTime.Ticks(1f)).ToString("F0") + "s" : "called to pack") + ")";
			}
			return("Quest: " + record.Kind + ((record.Item.Length > 0) ? " for " + record.Item : "") + ", " + record.Phase.ToString().ToLowerInvariant() + ((record.HeldSince != 0L) ? " (held at home by enemies)" : "") + ready + ", " + due + (record.Trapped ? ", trapped" : ""));
		}

		/// <summary>
		/// Describes what a viking does on a quest - the tool it takes from a chest, and once the quest has set out and its
		/// share is worked out, the tool it works with, the enemies it kills, the health the quest's fight harms it by,
		/// what it brings home, what the village's cart it pulls brings home, and what it spends
		/// </summary>
		/// <param name="record">The quest</param>
		/// <param name="index">The viking's index among its members</param>
		/// <returns>The line</returns>
		internal static string MemberLine(QuestRecord record, int index)
		{
			string details = MemberDetails(record, index);
			return(MemberName(record, index) + ((details.Length > 0) ? ", " + details : ""));
		}

		/// <summary>
		/// Gets the name of a viking on a quest, or its id when the quest has no name for it
		/// </summary>
		/// <param name="record">The quest</param>
		/// <param name="index">The viking's index among its members</param>
		/// <returns>The name</returns>
		internal static string MemberName(QuestRecord record, int index)
		{
			return((index < record.Names.Count && record.Names[index].Length > 0) ? record.Names[index] : record.Members[index]);
		}

		/// <summary>
		/// Describes what a viking does on a quest, without its name (see MemberLine)
		/// </summary>
		/// <param name="record">The quest</param>
		/// <param name="index">The viking's index among its members</param>
		/// <returns>The details, or "" when there are none yet</returns>
		internal static string MemberDetails(QuestRecord record, int index)
		{
			string tool = ((index < record.Tools.Count) ? record.Tools[index] : "");
			List<string> parts = new List<string>();
			if (tool.Length > 0)
			{
				parts.Add("taking " + tool + " from a chest");
			}
			if (record.HookOf(record.Members[index]))
			{
				parts.Add("going with a grappling hook");
			}
			// Before the quest sets out, nothing it does there is worked out yet
			if (index >= record.Plans.Count)
			{
				return(string.Join(", ", parts));
			}
			MemberPlan plan = record.Plans[index];
			string loot = string.Join(", ", plan.Loot.ConvertAll((KeyValuePair<string, int> entry) => entry.Value + " " + entry.Key));
			string spend = string.Join(", ", plan.Spend.ConvertAll((KeyValuePair<string, int> entry) => entry.Value + " " + entry.Key));
			string cart = string.Join(", ", plan.CartLoot.ConvertAll((KeyValuePair<string, int> entry) => entry.Value + " " + entry.Key));
			if (plan.Tool.Length > 0)
			{
				parts.Add("working with " + plan.Tool + " (" + plan.Hits + " hits, " + plan.ToolLeft.ToString("F0") + " durability left)");
			}
			if (plan.Kills > 0)
			{
				parts.Add(plan.Kills + " kills");
			}
			if (plan.FightHarm >= 0f)
			{
				parts.Add("harmed by " + plan.FightHarm.ToString("F0") + " health in the fight");
			}
			parts.Add("bringing home " + ((loot.Length > 0) ? loot : "nothing"));
			if (cart.Length > 0)
			{
				parts.Add("and pulling the village's cart home with " + cart);
			}
			if (spend.Length > 0)
			{
				parts.Add("spending " + spend);
			}
			return(string.Join(", ", parts));
		}

		/// <summary>
		/// Says when a village with no quest looks for one - not until its vikings move in, once it has rested a while
		/// since its last came back (see QuestRules.RestBetween), counting down, or every LookInterval once it has
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <returns>The phrase</returns>
		private static string Resting(Village village, long now)
		{
			if (!village.Zdo.GetBool(VillageRespawn.PopulatedKey) && !village.IsFounded())
			{
				return("not looking for one until its vikings move in");
			}
			long last = village.Zdo.GetLong(LastQuestKey, 0L);
			string back = ((last > 0L) ? "the last came back " + VillageArrivals.Countdown(last, now) + ", " : "");
			// A city rests each of its quests on its own, so it never waits to look
			long ready = ((last > 0L && EnvMan.instance != null && !village.IsCity()) ? last + NetTime.Ticks(EnvMan.instance.m_dayLengthSec * QuestRules.RestBetween) : 0L);
			if (now < ready)
			{
				return(back + "resting, looking for one " + VillageArrivals.Countdown(ready, now));
			}
			return(back + "looking for one every " + LookInterval.ToString("F0") + "s");
		}
	}
}
