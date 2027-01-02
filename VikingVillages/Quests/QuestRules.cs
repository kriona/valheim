using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The rules of when a village sends vikings on a quest, how many go and how long they're gone - worked out apart
	/// from the game, so they can be tested
	/// </summary>
	internal static class QuestRules
	{
		/// <summary>
		/// The fewest vikings that stay home while a quest is out
		/// </summary>
		public const int MinHome = 2;

		/// <summary>
		/// The least share of its health a viking goes on a quest with, or takes over a guard's work with (see
		/// CityStandIns.FreeForGuard)
		/// </summary>
		public const float FitHealth = 0.75f;

		/// <summary>
		/// How late in the day a quest can still set out, as a share of the day - later than that, the vikings picked
		/// wait for the next morning - and how early in the day it can set out, as the vikings wake
		/// </summary>
		public const float StartCutoff = 0.6f;
		public const float StartEarliest = 0.24f;

		/// <summary>
		/// How early in the day a city's quest through a portal inside its walls can set out, 5:00, as a share of the day
		/// - before the gates open, once those going are up (see CityQuests.SetsOutByPortal)
		/// </summary>
		public const float PortalEarliest = 5f / 24f;

		/// <summary>
		/// How much a quest's time is randomized either way, as a share of it
		/// </summary>
		public const float Jitter = 0.02f;

		/// <summary>
		/// How long a quest's vikings have to pack and get to the spot they leave from, in seconds, before those ready go
		/// or the quest is called off (see QuestMuster) - with more for some quests (see PackTime)
		/// </summary>
		public const float LeaveTimeout = 180f;

		/// <summary>
		/// How much longer a quest that sails from its village takes to set out, in seconds - for its vikings to build
		/// any boats they need, get on board and sail out of sight - added to when it's due back and to how long its
		/// vikings have to leave
		/// </summary>
		public const float SailOffSeconds = 90f;

		/// <summary>
		/// How much longer a quest's vikings have to get out of the village when one of them pulls the village's cart
		/// along, and for each torch the one short of the most crafts first, in seconds, and the most torches that adds
		/// time for
		/// </summary>
		public const float CartLeaveExtra = 60f;
		public const float TorchLeaveExtra = 45f;
		public const int TorchLeaveMost = 3;

		/// <summary>
		/// How long after a quest's vikings are called the time they have to pack starts without those who haven't started
		/// packing, in seconds
		/// </summary>
		public const float StartWait = 180f;

		/// <summary>
		/// How long past the time a quest's vikings had to pack it can be before the village takes it that nobody was there
		/// to see to it, in seconds, so the time starts over (see QuestRecord.ClockStale)
		/// </summary>
		public const float ClockStale = 30f;

		/// <summary>
		/// The longest a viking spends putting away the loot it carries before it packs for a quest, in all, and the least
		/// time to pack it leaves itself once that time has started, in seconds
		/// </summary>
		public const float LootFirstMost = 60f;
		public const float LootPackLeast = 120f;

		/// <summary>
		/// Checks whether a viking has time to put away the loot it carries before it packs for a quest
		/// </summary>
		/// <param name="spent">How long it has spent putting loot away for the quest already, in seconds</param>
		/// <param name="packLeft">How long the quest's vikings have left to get ready, in seconds (see
		/// QuestRecord.PackLeft)</param>
		/// <returns>True when it has</returns>
		public static bool PutsLootAwayFirst(float spent, double packLeft)
		{
			return(spent < LootFirstMost && packLeft > LootPackLeast);
		}

		/// <summary>
		/// How long a village waits before it picks a quest again that was called off as its vikings weren't ready, as a
		/// share of a day
		/// </summary>
		public const float CalledOffRest = 0.25f;

		/// <summary>
		/// Works out how long a quest's vikings have to pack and get out of the village together - LeaveTimeout, and more
		/// for sailing, the village's cart and the torches they craft
		/// </summary>
		/// <param name="sails">Whether it sails from the village</param>
		/// <param name="cart">Whether one of them pulls the village's cart along</param>
		/// <param name="torches">The most torches any of them crafts first</param>
		/// <returns>How long, in seconds</returns>
		public static float PackTime(bool sails, bool cart, int torches)
		{
			return(LeaveTimeout + (sails ? SailOffSeconds : 0f) + (cart ? CartLeaveExtra : 0f) + System.Math.Max(0, System.Math.Min(TorchLeaveMost, torches)) * TorchLeaveExtra);
		}

		/// <summary>
		/// Works out how near the spot a quest's vikings leave from each has to get to wait there for the others, in
		/// meters - further for a bigger group, so they all fit around it
		/// </summary>
		/// <param name="count">How many are on the quest</param>
		/// <returns>How near</returns>
		public static float WaitReach(int count)
		{
			return(System.Math.Min(6f, 3f + 0.3f * System.Math.Max(0, count - 1)));
		}

		/// <summary>
		/// How long enemies can hold a quest that's setting out at home before it's called off, in seconds, when none of
		/// its vikings has left yet (see CalledOff)
		/// </summary>
		public const float HoldMost = 90f;

		/// <summary>
		/// Whether a quest enemies hold at home as it sets out is called off - only while none of its vikings has left, once
		/// it's held longer than HoldMost, or at once when one of a city's Watch or Farm Guards is on it, whose place is at
		/// home
		/// </summary>
		/// <param name="anyLeft">Whether any of its vikings has left</param>
		/// <param name="heldFor">How long it has been held, in seconds</param>
		/// <param name="withGuard">Whether one of the Watch or a Farm Guard is on it</param>
		/// <returns>True when it is</returns>
		public static bool CalledOff(bool anyLeft, double heldFor, bool withGuard)
		{
			return(!anyLeft && (withGuard || heldFor > HoldMost));
		}

		/// <summary>
		/// Whether those of a quest's vikings still held at home are too late to follow the others - once the trip is half
		/// over
		/// </summary>
		/// <param name="setOutAt">When the quest set out, in ticks</param>
		/// <param name="due">When it's due back, in ticks</param>
		/// <param name="now">The time now, in ticks</param>
		/// <returns>True when they are</returns>
		public static bool TooLateToFollow(long setOutAt, long due, long now)
		{
			return(now - setOutAt >= (due - setOutAt) / 2);
		}

		/// <summary>
		/// Checks whether a viking in the village was let off there by the boat of a quest it's on, to walk out on it, and
		/// hasn't left yet - not one still on the boat, or one that left on the quest or is just back from it. The note it
		/// goes by is taken off a viking as it leaves, and a new viking never has it
		/// </summary>
		/// <param name="questId">The quest's ID</param>
		/// <param name="walksOutOn">The ID of the quest noted on the viking to walk out on, or "" (see
		/// VillageLife.QuestWalkOutKey)</param>
		/// <param name="riding">Whether it's still riding out on a quest</param>
		/// <param name="gone">Whether it's noted as gone on a quest (see VillageQuests.QuestGoneKey)</param>
		/// <returns>True when it was</returns>
		internal static bool LetOffHome(string questId, string walksOutOn, bool riding, bool gone)
		{
			return(!riding && !gone && questId.Length > 0 && walksOutOn == questId);
		}

		/// <summary>
		/// What became of a quest's vikings no longer in the village as it sets out, by their GUIDs - those gone on its
		/// road, those alive on its boats, and those lost, as they died before they left (see SortMissing)
		/// </summary>
		internal class Missing
		{
			public List<string> Gone = new List<string>();
			public List<string> Sailing = new List<string>();
			public List<string> Lost = new List<string>();
		}

		/// <summary>
		/// Sorts a quest's vikings no longer in the village by what became of them. One alive in the world but not riding
		/// out on the quest is in none of the lists, since it can still leave
		/// </summary>
		/// <param name="asked">The vikings' GUIDs</param>
		/// <param name="left">The GUIDs of those gone on the quest's road</param>
		/// <param name="alive">Whether each of those alive in the world is riding out on the quest, by its GUID</param>
		/// <returns>The vikings, sorted</returns>
		internal static Missing SortMissing(List<string> asked, HashSet<string> left, Dictionary<string, bool> alive)
		{
			Missing missing = new Missing();
			foreach (string member in asked)
			{
				if (left.Contains(member))
				{
					missing.Gone.Add(member);
				}
				else if (!alive.TryGetValue(member, out bool sailing))
				{
					missing.Lost.Add(member);
				}
				else if (sailing)
				{
					missing.Sailing.Add(member);
				}
			}
			return(missing);
		}

		/// <summary>
		/// How long after a village's last quest came back it waits before it sends out another, as a share of a day
		/// </summary>
		public const float RestBetween = 0.25f;

		/// <summary>
		/// Gets how many quests a village can have out at once - one, two for a village that grows nothing, at least one of
		/// them for food (see HungryVillages), or for a city as many as it can spare the vikings for, each for something
		/// else, with no viking on two
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="growsNothing">Whether it grows nothing (see HungryVillages.GrowsNothing)</param>
		/// <returns>How many</returns>
		public static int MostAtOnce(bool city, bool growsNothing)
		{
			if (city)
			{
				return(int.MaxValue);
			}
			return(growsNothing ? 2 : 1);
		}

		/// <summary>
		/// How long after a city's last Sell excess quest came back it looks for excess again, as a share of a day
		/// </summary>
		public const float ExcessRest = 1f;

		/// <summary>
		/// How long after a city's last quest for wood came back its Woodcutters go again, as a share of a day - time to
		/// put the wood away and mend their axe, and short enough for two trips before StartCutoff
		/// </summary>
		public const float WoodRest = 0.1f;

		/// <summary>
		/// Gets how long a city's quest rests after the last of it came back, as a share of a day - a day for selling its
		/// excess, which goes once a day at most, WoodRest for chopping trees for wood, and RestBetween for any other
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" or null</param>
		/// <returns>The share of a day</returns>
		public static float RestOf(QuestKind kind, string item = "")
		{
			if (kind == QuestKind.ChopTrees && item == CityNeeds.Wood)
			{
				return(WoodRest);
			}
			return((kind == QuestKind.SellExcess) ? ExcessRest : RestBetween);
		}

		/// <summary>
		/// Checks whether a quest has rested long enough since the last came back to go again - for a village, its last
		/// quest of any kind, and for a city, its last of the same quest for the same thing
		/// </summary>
		/// <param name="last">When that last came back, in ZNet time ticks, or 0 when none has</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="dayTicks">A game day, in ZNet time ticks</param>
		/// <param name="rest">How long it rests, as a share of a day</param>
		/// <returns>True when it has</returns>
		public static bool Rested(long last, long now, long dayTicks, float rest = RestBetween)
		{
			return(last <= 0L || now >= last + (long)(dayTicks * (double)rest));
		}

		/// <summary>
		/// How long the trip to a quest takes each way when the server can't work it out, in seconds
		/// </summary>
		public const float DefaultTravel = 300f;

		/// <summary>
		/// How long a village waits for the server's answer about a quest's road before it asks again, in seconds - long
		/// enough for the server's searches waiting ahead of it to run
		/// </summary>
		public const float RouteAnswerWait = 300f;

		/// <summary>
		/// How a hunt goes - the fewest and most prey each hunter takes, how long each takes, in seconds, and how far
		/// through the day night falls, which the hunters are always home before (see EnvMan.CalculateNight)
		/// </summary>
		public const int HuntKillsLeast = 3;
		public const int HuntKillsMost = 10;
		public const float HuntKillSeconds = 90f;
		public const float NightFalls = 0.75f;

		/// <summary>
		/// The time of day a quest waiting for the morning has set out by, 6:30, as a share of the day - night ends and a
		/// city's gates open at 6:00, and the village sees to its quests within moments of it. Whether a quest can be home
		/// before night at all goes by the daylight from then on (see BoundByNight)
		/// </summary>
		public const float MorningStart = 6.5f / 24f;

		/// <summary>
		/// Works out how long it is until night falls. A time of day is on the game's clock, whose hours take longer by
		/// day than by night, so it's put back on the world's time first (see DayClock.Unscaled)
		/// </summary>
		/// <param name="dayFraction">How far through the day it is on the clock, from 0 at midnight</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>How long, in seconds, or 0 once it's night</returns>
		public static float SecondsToNight(float dayFraction, float dayLength)
		{
			return(System.Math.Max(0f, (DayClock.Unscaled(NightFalls) - DayClock.Unscaled(dayFraction)) * dayLength));
		}

		/// <summary>
		/// Works out how much daylight a quest setting out has for its road and its work - the time until night, less the
		/// LeaveTimeout its vikings can take to get out of the village, and SailOffSeconds more when it sails, as they're
		/// due back that much later (see VillageTravel.PlanQuest)
		/// </summary>
		/// <param name="dayFraction">How far through the day it is on the clock, from 0 at midnight</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="sails">Whether it sails from the village</param>
		/// <returns>How long, in seconds, or 0 when there's none</returns>
		public static float Daylight(float dayFraction, float dayLength, bool sails)
		{
			return(System.Math.Max(0f, SecondsToNight(dayFraction, dayLength) - LeaveTimeout - (sails ? SailOffSeconds : 0f)));
		}

		/// <summary>
		/// Whether a village asks the server about a quest's road - when what it said is missing or stale, and the
		/// village hasn't asked, or asked RouteAnswerWait ago or longer with no answer, as an answer can be lost
		/// </summary>
		/// <param name="fresh">Whether the village has the server's answer, and it's recent enough to go by</param>
		/// <param name="asked">Whether the village asked and hasn't heard back</param>
		/// <param name="askedAt">When it asked, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>Whether to ask</returns>
		public static bool AskForRoute(bool fresh, bool asked, float askedAt, float now)
		{
			return(!fresh && (!asked || now - askedAt >= RouteAnswerWait));
		}

		/// <summary>
		/// How many game days past when it was due a quest that hasn't come back is given up on, and how long its village
		/// has to have been run by the same client by then, in seconds - long enough for a group the server kept out of
		/// the world while no one was near the village to be handed over and walk in
		/// </summary>
		public const float LostDays = 2f;
		public const float LostGrace = 120f;

		/// <summary>
		/// Whether a village gives up on a quest that's away - once it's LostDays past when it was due, and the village has
		/// been run by this client for LostGrace or longer
		/// </summary>
		/// <param name="pastDue">How long past when it was due the quest is, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="runFor">How long this client has run the village without a break, in seconds</param>
		/// <returns>Whether to give up on it</returns>
		public static bool GiveUpOnQuest(double pastDue, float dayLength, float runFor)
		{
			return(pastDue > dayLength * LostDays && runFor >= LostGrace);
		}

		/// <summary>
		/// How long a village waits for the ground around it to load and its navmesh to be built before taking finding no
		/// spot outside it as being trapped, in seconds - longer than a zone takes to settle and the navmesh to catch up
		/// </summary>
		public const float ExitWait = 60f;

		/// <summary>
		/// How long since a village last looked for its way out a wait for it is kept, in seconds - a wait broken off
		/// longer, by the village unloading, starts over
		/// </summary>
		public const float ExitWaitGap = 30f;

		/// <summary>
		/// Works out since when a village has waited to know its way out - since the wait already noted, when it last
		/// looked no more than ExitWaitGap ago, or else from now
		/// </summary>
		/// <param name="noted">Whether a wait is noted for the village</param>
		/// <param name="since">When the noted wait started, in seconds</param>
		/// <param name="lastLook">When it last looked, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>When the wait started, in seconds</returns>
		public static float ExitWaitStart(bool noted, float since, float lastLook, float now)
		{
			return((noted && now - lastLook <= ExitWaitGap) ? since : now);
		}

		/// <summary>
		/// Whether a village whose way out isn't known yet, as the spots tried outside it couldn't be judged, waits to
		/// look again rather than taking itself as trapped - until it has waited ExitWait
		/// </summary>
		/// <param name="since">When it started waiting, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>Whether to wait</returns>
		public static bool WaitForExit(float since, float now)
		{
			return(now - since < ExitWait);
		}

		/// <summary>
		/// How long a city waits by day for its gates to open, and for the navmesh through them to catch up, before its way
		/// out is worked out with them as they are, in seconds - longer than the guard on the wall takes to come down and
		/// work them when the one on the ground doesn't (see CityGates.BackupAfter)
		/// </summary>
		public const float GateWait = 180f;

		/// <summary>
		/// Whether a city whose gates aren't open yet by day waits to look again rather than working out its way out with
		/// them shut - until it has waited GateWait
		/// </summary>
		/// <param name="since">When it started waiting, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>Whether to wait</returns>
		public static bool WaitForGates(float since, float now)
		{
			return(now - since < GateWait);
		}

		/// <summary>
		/// How foraging goes - the fewest and most plants each forager picks and how long each takes, in seconds - and the
		/// least time chopping trees is worth going for, past finding them, in seconds
		/// </summary>
		public const int ForagePicksLeast = 4;
		public const int ForagePicksMost = 12;
		public const float ForagePickSeconds = 75f;
		public const float TreesLeastSeconds = 60f;

		/// <summary>
		/// Works out how many plants each forager picked on a foraging quest from how long they were at it
		/// </summary>
		/// <param name="activeSeconds">How long they foraged, in seconds</param>
		/// <returns>How many plants</returns>
		public static int ForagePicks(float activeSeconds)
		{
			return(System.Math.Max(0, (int)System.Math.Round(activeSeconds / ForagePickSeconds)));
		}

		/// <summary>
		/// Checks whether a quest is always home before night - hunting, foraging and chopping trees, the everyday quests
		/// near home, which do as much as the daylight left allows
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it is</returns>
		public static bool HomeByNight(QuestKind kind)
		{
			return(kind == QuestKind.Hunt || kind == QuestKind.Forage || kind == QuestKind.ChopTrees);
		}

		/// <summary>
		/// Works out how long a quest can work and still be home before night - the time until night with the trip there
		/// and back taken off
		/// </summary>
		/// <param name="daylight">How much daylight it has, in seconds (see Daylight)</param>
		/// <param name="there">How long the trip there takes, in seconds</param>
		/// <param name="back">How long the trip back takes, in seconds</param>
		/// <returns>How long, in seconds, or 0 when there's no time at all</returns>
		public static float WorkBeforeNight(float daylight, float there, float back)
		{
			return(System.Math.Max(0f, daylight - System.Math.Max(0f, there) - System.Math.Max(0f, back)));
		}

		/// <summary>
		/// Works out the least work a quest that's home by night is worth setting out for - HuntKillsLeast prey each,
		/// ForagePicksLeast plants each, or finding the trees and TreesLeastSeconds of cutting
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>How long, in seconds, or 0 for a quest that isn't home by night</returns>
		public static float LeastWork(QuestKind kind)
		{
			switch (kind)
			{
				case QuestKind.Hunt:
					return(HuntKillsLeast * HuntKillSeconds);
				case QuestKind.Forage:
					return(ForagePicksLeast * ForagePickSeconds);
				case QuestKind.ChopTrees:
					return(ActiveSeconds(kind) + TreesLeastSeconds);
				default:
					return(0f);
			}
		}

		/// <summary>
		/// Checks whether a quest has to be home before night falls - one of the everyday quests (see HomeByNight) whose
		/// road there and back leaves daylight enough for the least it's worth (see LeastWork) when it sets out by
		/// MorningStart. One whose road is longer than that is gone overnight instead, working as long as a quest with no
		/// night to be home for
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="there">How long the trip there takes, in seconds</param>
		/// <param name="back">How long the trip back takes, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="sails">Whether it sails from the village</param>
		/// <returns>True when it has to be home before night</returns>
		public static bool BoundByNight(QuestKind kind, float there, float back, float dayLength, bool sails)
		{
			if (!HomeByNight(kind))
			{
				return(false);
			}
			return(WorkBeforeNight(Daylight(MorningStart, dayLength, sails), there, back) >= LeastWork(kind));
		}

		/// <summary>
		/// How long before night falls a quest that's home by night is due back where it left the village, in seconds, so
		/// its vikings walk in while it's still light
		/// </summary>
		public const float HomeMargin = 60f;

		/// <summary>
		/// Works out how much of its work a quest that has to be home by night gets done once its vikings have left and
		/// their road is known - all of it when there's daylight for it, or else as much as there's daylight for, in
		/// whole prey or plants
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="active">How long all its work takes, in seconds</param>
		/// <param name="left">When its vikings left, in the world's seconds</param>
		/// <param name="road">How long the road there and back takes, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>How long it works, in seconds, or 0 when that's less than the least it's worth (see LeastWork)</returns>
		public static float WorkOnRoad(QuestKind kind, float active, double left, float road, long dayLength)
		{
			float room = SecondsToNight(DayClock.Scaled(DayClock.Fraction(left, dayLength)), dayLength) - HomeMargin - System.Math.Max(0f, road);
			if (room >= active)
			{
				return(active);
			}
			float each = ((kind == QuestKind.Hunt) ? HuntKillSeconds : ((kind == QuestKind.Forage) ? ForagePickSeconds : 0f));
			float work = ((each > 0f) ? (float)System.Math.Floor(room / each) * each : room);
			return((work > 0f && work >= System.Math.Min(active, LeastWork(kind))) ? work : 0f);
		}

		/// <summary>
		/// Works out the share of what a quest was to bring home that it brings when it works for less time - leaving out
		/// the time chopping trees takes to find them, which brings nothing
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="active">How long all its work takes, in seconds</param>
		/// <param name="work">How long it works, in seconds</param>
		/// <returns>The share, from 0 to 1</returns>
		public static float WorkShare(QuestKind kind, float active, float work)
		{
			float finding = ((kind == QuestKind.ChopTrees) ? ActiveSeconds(kind) : 0f);
			if (work >= active || active <= finding)
			{
				return(1f);
			}
			return(System.Math.Max(0f, (work - finding) / (active - finding)));
		}

		/// <summary>
		/// Works out how much longer a quest's vikings stay out so they aren't back at night - until MorningStart, once a
		/// city's gates are open
		/// </summary>
		/// <param name="due">When they'd be back, in the world's seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>How long, in seconds, or 0 when they'd be back by day, at least HomeMargin before night falls</returns>
		public static float UntilMorning(double due, long dayLength)
		{
			if (dayLength <= 0L)
			{
				return(0f);
			}
			float at = DayClock.Fraction(due, dayLength);
			float morning = DayClock.Unscaled(MorningStart);
			if (at < morning)
			{
				return((morning - at) * dayLength);
			}
			// A second's slack keeps one that works right up to HomeMargin before night (see WorkOnRoad) from counting as late
			return((at > DayClock.Unscaled(NightFalls) - (HomeMargin - 1f) / dayLength) ? (1f + morning - at) * dayLength : 0f);
		}

		/// <summary>
		/// Works out how many of something each viking can do in the time it has, at so long each, no more than a most
		/// </summary>
		/// <param name="work">How long it has, in seconds</param>
		/// <param name="each">How long each takes, in seconds</param>
		/// <param name="most">The most it does</param>
		/// <returns>How many</returns>
		private static int CountIn(float work, float each, int most)
		{
			double count = System.Math.Floor(work / each);
			return((int)System.Math.Max(0.0, System.Math.Min(most, count)));
		}

		/// <summary>
		/// Works out how many prey each hunter can take and still be home before night, at HuntKillSeconds a prey, no
		/// more than HuntKillsMost
		/// </summary>
		/// <param name="daylight">How much daylight it has, in seconds (see Daylight)</param>
		/// <param name="there">How long the trip there takes, in seconds</param>
		/// <param name="back">How long the trip back takes, in seconds</param>
		/// <returns>How many, fewer than HuntKillsLeast when there isn't time for a hunt today</returns>
		public static int HuntKillsBeforeNight(float daylight, float there, float back)
		{
			return(CountIn(WorkBeforeNight(daylight, there, back), HuntKillSeconds, HuntKillsMost));
		}

		/// <summary>
		/// Works out how many plants each forager can pick and still be home before night, at ForagePickSeconds a plant,
		/// no more than ForagePicksMost
		/// </summary>
		/// <param name="daylight">How much daylight it has, in seconds (see Daylight)</param>
		/// <param name="there">How long the trip there takes, in seconds</param>
		/// <param name="back">How long the trip back takes, in seconds</param>
		/// <returns>How many, fewer than ForagePicksLeast when there isn't time to forage today</returns>
		public static int ForagePicksBeforeNight(float daylight, float there, float back)
		{
			return(CountIn(WorkBeforeNight(daylight, there, back), ForagePickSeconds, ForagePicksMost));
		}

		/// <summary>
		/// Works out how many plants each forager picks to bring home as many of what they're after as the village wants -
		/// enough for all of it between them at the least each plant gives, but never fewer than ForagePicksLeast nor more
		/// than they have time for
		/// </summary>
		/// <param name="amount">How many the village wants</param>
		/// <param name="foragers">How many forage</param>
		/// <param name="perPick">The least each plant picked gives</param>
		/// <param name="most">The most each has time to pick</param>
		/// <returns>How many plants each picks</returns>
		public static int ForagePicksFor(int amount, int foragers, int perPick, int most)
		{
			int each = System.Math.Max(1, foragers) * System.Math.Max(1, perPick);
			int needed = (System.Math.Max(0, amount) + each - 1) / each;
			return(System.Math.Min(most, System.Math.Max(ForagePicksLeast, needed)));
		}

		/// <summary>
		/// How long the work of each quest takes once the vikings are there, the way a player would take, in seconds -
		/// mining and chopping trees are worked out from what the vikings can carry and their tools instead (see
		/// QuestSim.Gather), this being what's left for finding the ore or trees
		/// </summary>
		private static readonly Dictionary<QuestKind, float> ActiveTimes = new Dictionary<QuestKind, float>
		{
			{ QuestKind.Hunt, 900f },
			{ QuestKind.Forage, ForagePicksMost * ForagePickSeconds },
			{ QuestKind.ChopTrees, 120f },
			{ QuestKind.MineStone, 120f },
			{ QuestKind.MineCopper, 180f },
			{ QuestKind.MineTin, 180f },
			{ QuestKind.MineSilver, 600f },
			{ QuestKind.RaidCrypts, 1800f },
			{ QuestKind.RaidBurialChambers, 900f },
			{ QuestKind.HuntTrolls, 900f },
			{ QuestKind.HuntGoblins, 1200f },
			{ QuestKind.SellTreasure, 120f },
			{ QuestKind.TradeFood, 120f },
			{ QuestKind.BuyBarley, 120f },
			{ QuestKind.BuySpice, 120f },
			{ QuestKind.BuyMistlandsSpice, 120f },
			{ QuestKind.BuyAshlandsSpice, 120f },
			{ QuestKind.BuyDeepNorthSpice, 120f },
			{ QuestKind.BuyBait, 120f },
			{ QuestKind.BuySupplies, 120f },
			{ QuestKind.SellExcess, 60f },
			{ QuestKind.BuyCirclet, 120f },
			{ QuestKind.BuyBelt, 120f },
			{ QuestKind.BuyWiderPockets, 120f },
			{ QuestKind.BuyDeeperPockets, 120f },
			{ QuestKind.KillEikthyr, 300f },
			{ QuestKind.FindBees, 600f },
			{ QuestKind.HuntGhosts, 900f },
			{ QuestKind.RaidFrostCaves, 900f },
			{ QuestKind.HuntGreylings, 600f },
			{ QuestKind.HuntGreydwarfs, 600f },
			{ QuestKind.RaidGreydwarfNests, 600f },
			{ QuestKind.HuntFenrings, 900f },
			{ QuestKind.HuntGolems, 900f },
			{ QuestKind.HuntSeekers, 900f },
			{ QuestKind.RaidPutridHoles, 1200f },
			{ QuestKind.HuntLavaBlobs, 600f },
			{ QuestKind.HuntJotnar, 1200f },
			{ QuestKind.HuntMoles, 900f },
			{ QuestKind.RaidInfestedMines, 1200f },
			{ QuestKind.RaidCharredFortresses, 1200f },
			{ QuestKind.RaidMorkhalla, 1200f },
			{ QuestKind.BuyBarrelHoops, 120f },
			{ QuestKind.BuyFireworks, 120f },
			{ QuestKind.HuntBears, 900f },
			{ QuestKind.HuntViles, 900f },
			{ QuestKind.HuntAbominations, 900f },
			{ QuestKind.HuntWrithans, 600f },
			{ QuestKind.HuntGjall, 900f },
			{ QuestKind.HuntElaking, 900f },
			{ QuestKind.HuntBarka, 900f },
			{ QuestKind.MineSoftTissue, 600f },
			{ QuestKind.BuyYmirFlesh, 120f },
			{ QuestKind.HuntSerpents, 1200f },
			{ QuestKind.RaidDeepNorthRuins, 1200f },
			{ QuestKind.BlastGold, 600f },
			{ QuestKind.KillElder, 300f },
			{ QuestKind.KillBonemass, 600f },
			{ QuestKind.KillModer, 900f },
			{ QuestKind.KillYagluth, 600f },
			{ QuestKind.KillQueen, 1200f },
			{ QuestKind.KillFader, 900f },
			{ QuestKind.GatherTar, 600f },
			{ QuestKind.CollectSap, 400f },
			{ QuestKind.FetchHook, 120f }
		};

		/// <summary>
		/// Gets how long the work of a quest takes once the vikings are there (see ActiveTimes)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The time, in seconds</returns>
		public static float ActiveSeconds(QuestKind kind)
		{
			return(ActiveTimes.TryGetValue(kind, out float seconds) ? seconds : 600f);
		}

		/// <summary>
		/// Checks whether a quest is worth the village talking about - any but hunting, foraging, chopping trees, mining
		/// stone or selling a city's excess, which are too ordinary
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it's worth talking about</returns>
		public static bool WorthTalkingAbout(QuestKind kind)
		{
			return(kind != QuestKind.None && kind != QuestKind.Hunt && kind != QuestKind.Forage && kind != QuestKind.ChopTrees && kind != QuestKind.MineStone && kind != QuestKind.SellExcess);
		}

		/// <summary>
		/// Checks whether a quest can set out at a time of day - after the vikings wake, and no later than StartCutoff
		/// </summary>
		/// <param name="dayFraction">How far through the day it is, from 0 at midnight</param>
		/// <returns>True when it can</returns>
		public static bool CanSetOut(float dayFraction)
		{
			return(dayFraction >= StartEarliest && dayFraction < StartCutoff);
		}

		/// <summary>
		/// Works out how long a quest is gone - there and back, and the work there - randomized by up to Jitter either way
		/// </summary>
		/// <param name="there">How long the trip there takes, in seconds</param>
		/// <param name="back">How long the trip back takes, in seconds</param>
		/// <param name="active">How long the work takes, in seconds</param>
		/// <param name="roll">A random roll from -1 to 1</param>
		/// <returns>The time, in seconds</returns>
		public static float Duration(float there, float back, float active, float roll)
		{
			float total = System.Math.Max(0f, there) + System.Math.Max(0f, back) + System.Math.Max(0f, active);
			float clamped = System.Math.Max(-1f, System.Math.Min(1f, roll));
			return(total * (1f + Jitter * clamped));
		}

		/// <summary>
		/// Works out how many vikings go on a quest - the quest's own number for the village's biome, or in a city no more
		/// than it has of the professions that go on it, more for one that takes a tool while the village has more of them,
		/// or for one whose extras join whenever they can be spared, up to the quest's most, or with no most at all for a
		/// city's quest that takes extra vikings, since only those of the professions it goes with are fit to go (see
		/// CityQuests.Goes) - as long as MinHome stay home. The extras of a quest with HalfStayHome set go while at least
		/// half the village stays home, up to the quest's most in a city too
		/// </summary>
		/// <param name="rule">The quest's rule</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="tools">How many good enough tools the village has for a quest that takes one, or 0</param>
		/// <param name="available">How many of the village's vikings are fit to go</param>
		/// <param name="village">How many vikings the village has, but for those out on other quests</param>
		/// <param name="everyExtra">Whether every viking fit to go can go along on a quest that takes extra vikings</param>
		/// <param name="staffed">The most it needs, for a city with fewer of the professions that go on it than the
		/// quest's own number (see CityQuests.Staffed), or for its forages (see CityQuests.ForageParty)</param>
		/// <param name="away">How many of the village's vikings are out on other quests</param>
		/// <returns>How many go, or 0 when the village can't spare enough</returns>
		public static int GroupSize(QuestRule rule, int biome, int tools, int available, int village, bool everyExtra = false, int staffed = int.MaxValue, int away = 0)
		{
			int wanted = System.Math.Max(1, System.Math.Min(rule.VikingsFor(biome), staffed));
			int most = rule.MostFor(biome);
			if (everyExtra && most > wanted && !rule.HalfStayHome)
			{
				most = System.Math.Max(most, available);
			}
			// Half of an odd number of vikings is rounded up, so never fewer than half stay home
			int spared = (rule.HalfStayHome ? village - (village + away + 1) / 2 : tools);
			int size = (rule.ExtrasJoin ? most : System.Math.Min(most, System.Math.Max(wanted, spared)));
			size = System.Math.Min(size, System.Math.Min(available, village - MinHome));
			return((size >= wanted) ? size : 0);
		}

		/// <summary>
		/// Works out how many vikings go on a trip to Haldor for pockets - every viking it buys them for, and a PC viking
		/// beside them when none of them is one (see NPCQuests.Pick), or the quest's own number when that's more, as long
		/// as MinHome stay home
		/// </summary>
		/// <param name="ruleSize">How many go by the quest's own rule (see GroupSize), or 0 when the village can't spare
		/// them</param>
		/// <param name="buyers">How many vikings it buys pockets for</param>
		/// <param name="pcBuys">Whether a PC viking is among those it could buy them for</param>
		/// <param name="available">How many of the village's vikings are fit to go</param>
		/// <param name="village">How many vikings the village has, all told</param>
		/// <returns>How many go, or 0 when the village can't spare enough</returns>
		public static int PocketsGroup(int ruleSize, int buyers, bool pcBuys, int available, int village)
		{
			if (ruleSize <= 0)
			{
				return(0);
			}
			int wanted = System.Math.Max(ruleSize, buyers + (pcBuys ? 0 : 1));
			return(System.Math.Max(ruleSize, System.Math.Min(wanted, System.Math.Min(available, village - MinHome))));
		}
	}
}
