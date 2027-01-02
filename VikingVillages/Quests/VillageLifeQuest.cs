using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking's part in its village's quests (see VillageQuests) - getting ready and leaving the village when one sets
	/// out, and on coming back, putting away what it brought home before anything else
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What a viking carries an item for on a quest - the tool it took from a chest - which goes back in a chest once
		/// it's home
		/// </summary>
		internal const string CarryQuest = "quest";

		/// <summary>
		/// On a PC viking, that it carries loot home from a quest, which it puts away before anything else, even at
		/// night
		/// </summary>
		public static readonly int QuestLootKey = "kriona.VikingVillages.vikingQuestLoot".GetStableHashCode();

		/// <summary>
		/// On a viking, how far it has got with getting ready for a quest of its village, for the client that runs the
		/// village (see QuestMuster.Encode), or ""
		/// </summary>
		public static readonly int QuestPackKey = "kriona.VikingVillages.vikingQuestPack".GetStableHashCode();

		/// <summary>
		/// How near the spot a quest's vikings leave from one on a quest that sails has to get before it goes when it
		/// walks out instead, and the one pulling the village's cart before it waits there, in meters
		/// </summary>
		private const float ExitReach = 3f;

		/// <summary>
		/// Whether the viking has looked at whether it just came back from a quest, as it first runs
		/// </summary>
		private bool questChecked;

		/// <summary>
		/// The wood a village wants in its chests - a full stack, as it starts with - which it goes on a quest chopping
		/// trees for whenever it has less, the stone in them it counts as running out at, and how long it goes without
		/// finding food to forage or prey to hunt before the food around it counts as gone, as a share of a day
		/// </summary>
		internal const int WoodGoal = 50;
		internal const int StoneLow = 10;
		private const float FoodGoneDays = 0.5f;

		/// <summary>
		/// When each village's vikings on this client last found food around it - picked food or honey, or went for prey
		/// that drops some - or when that was first looked at, by its ZDO, in ZNet time ticks
		/// </summary>
		private static readonly Dictionary<ZDOID, long> foodFoundAt = new Dictionary<ZDOID, long>();

		/// <summary>
		/// Notes that the viking found food around its village - picked food or honey, or went for prey that drops some
		/// </summary>
		private void NoteFoodFound()
		{
			if (village != null && village.Zdo != null)
			{
				foodFoundAt[village.Zdo.m_uid] = NetTime.Now();
			}
		}

		/// <summary>
		/// Checks whether a village's vikings have found nothing to forage or hunt around it for FoodGoneDays
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they haven't</returns>
		internal static bool FoodGone(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			long now = NetTime.Now();
			if (!foodFoundAt.TryGetValue(id, out long at))
			{
				foodFoundAt[id] = now;
				return(false);
			}
			return(EnvMan.instance != null && now - at > NetTime.Ticks(EnvMan.instance.m_dayLengthSec * FoodGoneDays));
		}

		/// <summary>
		/// On a village's ZDO, how long its chests have been short of food in all since its last quest for food (see
		/// FoodLow), in seconds, and since when they've held enough, in ZNet time ticks, or 0 while they're short
		/// </summary>
		public static readonly int FoodShortTimeKey = "kriona.VikingVillages.villageFoodShortTime".GetStableHashCode();
		public static readonly int FoodStockedSinceKey = "kriona.VikingVillages.villageFoodStockedSince".GetStableHashCode();

		/// <summary>
		/// How long a village's chests are short of food in all before it goes on a quest for food even while food is
		/// found around it (see FoodShortLong), and how long they stay stocked without a break before that's forgotten,
		/// each as a share of a day
		/// </summary>
		private const float FoodShortDays = 0.5f;
		private const float FoodStockedDays = 1f;

		/// <summary>
		/// The longest time between two counts of a village's food that's counted toward its chests being short, in
		/// seconds - a longer one means the village wasn't run here in between, or the night was slept through
		/// </summary>
		private const float FoodShortGapMost = 30f;

		/// <summary>
		/// When this client last counted each village's food toward its chests being short (see CountFoodShort), by its
		/// ZDO, in ZNet time ticks
		/// </summary>
		private static readonly Dictionary<ZDOID, long> foodShortCountedAt = new Dictionary<ZDOID, long>();

		/// <summary>
		/// Counts the time since this client last looked toward how long a village's chests have been short of food (see
		/// FoodShortTimeAfter), noting it on the village's ZDO so it carries on wherever the village is run from - call it
		/// every few seconds for each village this client runs
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		internal static void CountFoodShort(Village village)
		{
			if (EnvMan.instance == null)
			{
				return;
			}
			ZDO zdo = village.Zdo;
			long now = NetTime.Now();
			float elapsed = CountedSeconds((foodShortCountedAt.TryGetValue(zdo.m_uid, out long at) ? at : 0L), now, FoodShortGapMost);
			foodShortCountedAt[zdo.m_uid] = now;
			bool low = FoodLow(village);
			long stockedSince = zdo.GetLong(FoodStockedSinceKey, 0L);
			if (low)
			{
				stockedSince = 0L;
			}
			else if (stockedSince == 0L)
			{
				stockedSince = now;
			}
			zdo.Set(FoodStockedSinceKey, stockedSince);
			float stockedFor = ((stockedSince > 0L) ? (float)((now - stockedSince) / (double)System.TimeSpan.TicksPerSecond) : 0f);
			zdo.Set(FoodShortTimeKey, FoodShortTimeAfter(FoodShortTime(village), elapsed, low, stockedFor, EnvMan.instance.m_dayLengthSec));
		}

		/// <summary>
		/// Works out how many seconds passed between two counts of a village's food that count toward its chests being
		/// short - none when there was no count before, or the time between is longer than a count is ever apart
		/// </summary>
		/// <param name="from">When it was last counted, in ZNet time ticks, or 0 when it never was</param>
		/// <param name="to">The time now, in ZNet time ticks</param>
		/// <param name="most">The longest time between counts that's counted, in seconds</param>
		/// <returns>The seconds</returns>
		internal static float CountedSeconds(long from, long to, float most)
		{
			if (from <= 0L || to <= from)
			{
				return(0f);
			}
			float seconds = (float)((to - from) / (double)System.TimeSpan.TicksPerSecond);
			return((seconds <= most) ? seconds : 0f);
		}

		/// <summary>
		/// Works out how long a village's chests have been short of food in all since its last quest for food - adding
		/// the time since the last count while they're short, and forgetting it once they've stayed stocked for
		/// FoodStockedDays
		/// </summary>
		/// <param name="had">How long they'd been short, in seconds</param>
		/// <param name="elapsed">The seconds since the last count</param>
		/// <param name="low">Whether the chests are short now (see FoodLow)</param>
		/// <param name="stockedFor">How long the chests have held enough without a break, in seconds</param>
		/// <param name="dayLength">How long a day is, in seconds</param>
		/// <returns>How long they've been short, in seconds</returns>
		internal static float FoodShortTimeAfter(float had, float elapsed, bool low, float stockedFor, float dayLength)
		{
			if (low)
			{
				return(had + elapsed);
			}
			return((stockedFor >= dayLength * FoodStockedDays) ? 0f : had);
		}

		/// <summary>
		/// Gets how long a village's chests have been short of food in all since its last quest for food (see
		/// CountFoodShort)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The time, in seconds</returns>
		internal static float FoodShortTime(Village village)
		{
			return(village.Zdo.GetFloat(FoodShortTimeKey, 0f));
		}

		/// <summary>
		/// Checks whether a village's chests have been short of food for FoodShortDays in all since its last quest for
		/// food, so it goes on one even while food is found around it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they have</returns>
		internal static bool FoodShortLong(Village village)
		{
			return(EnvMan.instance != null && FoodShortLongFor(FoodShortTime(village), EnvMan.instance.m_dayLengthSec));
		}

		/// <summary>
		/// Checks whether chests short of food for a time are short long enough to go on a quest for food - FoodShortDays
		/// </summary>
		/// <param name="shortSeconds">How long they've been short in all, in seconds</param>
		/// <param name="dayLength">How long a day is, in seconds</param>
		/// <returns>True when they are</returns>
		internal static bool FoodShortLongFor(float shortSeconds, float dayLength)
		{
			return(shortSeconds >= dayLength * FoodShortDays);
		}

		/// <summary>
		/// Forgets how long a village's chests have been short of food, as it picks a quest for food
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		internal static void ForgetFoodShort(Village village)
		{
			village.Zdo.Set(FoodShortTimeKey, 0f);
		}

		/// <summary>
		/// How long a chest a viking couldn't get to has its food left out of its village's food (see FoodLow), in
		/// seconds, unless a viking opens it sooner
		/// </summary>
		private const float ChestMissMemory = 600f;

		/// <summary>
		/// When a viking on this client last couldn't get to each chest, by its ZDO, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, float> chestMissedAt = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Checks whether a village's chests hold too little food for its vikings to keep their foods up (see
		/// FoodShort), counting only the food in chests within reach (see ChestFoodWithinReach) - or for a city, whether
		/// it's low or very low on its meals (see CityFood)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they do</returns>
		internal static bool FoodLow(Village village)
		{
			// A city counts its food in days of its own meals (see CityFood)
			if (village.IsCity())
			{
				return(VillageRespawn.Settled(village) && CityFood.Of(village) != CityFood.Level.Enough);
			}
			return(FoodShort(ChestFoodWithinReach(village, out int _), village.Eaters(), VillageRespawn.Settled(village)));
		}

		/// <summary>
		/// Checks whether a village is short of food - its chests holding too little for its vikings to keep their foods
		/// up (see FoodEnough), once it has settled. While it's still loading its chests may not all be there yet, so
		/// its food counts as enough
		/// </summary>
		/// <param name="food">How much food the chests within reach hold</param>
		/// <param name="vikings">How many vikings the village has loaded</param>
		/// <param name="settled">Whether every zone the village reaches across has settled (see
		/// VillageRespawn.Settled)</param>
		/// <returns>True when it's short</returns>
		internal static bool FoodShort(int food, int vikings, bool settled)
		{
			return(settled && !FoodEnough(food, vikings));
		}

		/// <summary>
		/// How many foods for each of a village's vikings its chests hold once it's well stocked, when its Providers go
		/// on to the rest of their work (see FindProviderWork) - twice what keeps it from being short
		/// </summary>
		internal const int PlentyMeals = SpareMeals * 2;

		/// <summary>
		/// Checks whether a village's chests are well stocked with food (see WellStocked), counting only the food in
		/// chests within reach (see ChestFoodWithinReach)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they are</returns>
		internal static bool FoodPlenty(Village village)
		{
			return(WellStocked(ChestFoodWithinReach(village, out int _), village.Eaters(), VillageRespawn.Settled(village)));
		}

		/// <summary>
		/// Checks whether a village's chests are well stocked with food - PlentyMeals of it for each of its vikings. While
		/// it's still loading its chests may not all be there yet, so its food counts as well stocked
		/// </summary>
		/// <param name="food">How much food the chests within reach hold</param>
		/// <param name="vikings">How many vikings the village has loaded</param>
		/// <param name="settled">Whether every zone the village reaches across has settled (see
		/// VillageRespawn.Settled)</param>
		/// <returns>True when they are</returns>
		internal static bool WellStocked(int food, int vikings, bool settled)
		{
			return(!settled || food >= Mathf.Max(1, vikings) * PlentyMeals);
		}

		/// <summary>
		/// How long a village has no wild prey that drops food near before it goes on a quest for food while its food
		/// runs down (see PreyGone), as a share of a day - a game hour, so prey just killed or passing by doesn't count
		/// as gone
		/// </summary>
		private const float PreyGoneDays = 1f / 24f;

		/// <summary>
		/// When each village whose food runs down last had wild prey that drops food near on this client, or was first
		/// looked at, by its ZDO, in ZNet time ticks (see NotePreyAbout)
		/// </summary>
		private static readonly Dictionary<ZDOID, long> preySeenAt = new Dictionary<ZDOID, long>();

		/// <summary>
		/// Notes whether a village whose food runs down has wild prey that drops food near, for PreyGone - call it every
		/// few seconds for each village this client runs. Never for a city, whose Hunters go by its need for meat. With no
		/// PC viking loaded to look, prey counts as near
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		internal static void NotePreyAbout(Village village)
		{
			if (village.IsCity())
			{
				return;
			}
			ZDOID id = village.Zdo.m_uid;
			if (!FoodRunsDown(village, out int _))
			{
				preySeenAt.Remove(id);
				return;
			}
			long start = PerfLog.Start();
			bool near = (WildFoodNear(village) ?? true);
			PerfLog.End(PerfLog.FindGroup, "quest: wild prey near the village", start);
			if (near || !preySeenAt.ContainsKey(id))
			{
				preySeenAt[id] = NetTime.Now();
			}
		}

		/// <summary>
		/// Checks whether a village's food runs down and no wild prey that drops food has been near it for PreyGoneDays,
		/// so it goes on a quest for food rather than wait for some to hunt
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when both are so, never for a city</returns>
		internal static bool PreyGone(Village village)
		{
			return(EnvMan.instance != null && preySeenAt.TryGetValue(village.Zdo.m_uid, out long at) && PreyGoneFor(at, NetTime.Now(), NetTime.Ticks(EnvMan.instance.m_dayLengthSec)));
		}

		/// <summary>
		/// Checks whether wild prey last seen at a time has been gone for PreyGoneDays
		/// </summary>
		/// <param name="seenAt">When it was last seen, in ZNet time ticks</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="dayTicks">A game day, in ZNet time ticks</param>
		/// <returns>True when it has</returns>
		internal static bool PreyGoneFor(long seenAt, long now, long dayTicks)
		{
			return(now - seenAt >= (long)(dayTicks * (double)PreyGoneDays));
		}

		/// <summary>
		/// Checks whether a village's food runs down (see RunsDownFor), counting the food and raw food in chests within
		/// reach (see ChestFoodWithinReach)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="held">Set to the food and raw food they hold</param>
		/// <returns>True when it does</returns>
		internal static bool FoodRunsDown(Village village, out int held)
		{
			int food = ChestFoodWithinReach(village, out int _);
			int raw = RawFoodWithinReach(village);
			held = food + raw;
			return(RunsDownFor(food, raw, village.Eaters(), VillageRespawn.Settled(village)));
		}

		/// <summary>
		/// Checks whether a village's food runs down - its chests holding less than keeps them well stocked (see
		/// WellStocked), with the raw food waiting to be cooked counted too, so what a hunt just brought home counts
		/// </summary>
		/// <param name="food">How much food the chests within reach hold</param>
		/// <param name="raw">How much raw food they hold</param>
		/// <param name="vikings">How many vikings the village has loaded</param>
		/// <param name="settled">Whether every zone the village reaches across has settled (see
		/// VillageRespawn.Settled)</param>
		/// <returns>True when it does</returns>
		internal static bool RunsDownFor(int food, int raw, int vikings, bool settled)
		{
			return(!WellStocked(food + raw, vikings, settled));
		}

		/// <summary>
		/// Counts the raw food in a village's chests the vikings can get to (see VillageCooking.IsRaw)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The raw food</returns>
		private static int RawFoodWithinReach(Village village)
		{
			int raw = 0;
			foreach (Container chest in VillageChests(village))
			{
				if (ChestOutOfReach(chest))
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					raw += ((!VikingFood.IsFood(item) && VillageCooking.IsRaw(item)) ? item.m_stack : 0);
				}
			}
			return(raw);
		}

		/// <summary>
		/// Counts the food in a village's chests the vikings can get to, leaving out the chests a viking couldn't get to
		/// lately (see OutOfReach)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="outOfReach">Given the food in the chests left out</param>
		/// <returns>The food in the rest</returns>
		internal static int ChestFoodWithinReach(Village village, out int outOfReach)
		{
			int food = 0;
			outOfReach = 0;
			foreach (Container chest in VillageChests(village))
			{
				int held = 0;
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					held += (VikingFood.IsFood(item) ? item.m_stack : 0);
				}
				if (ChestOutOfReach(chest))
				{
					outOfReach += held;
				}
				else
				{
					food += held;
				}
			}
			return(food);
		}

		/// <summary>
		/// Notes that a viking couldn't get to a chest, so its food is left out of its village's food for a while (see
		/// ChestFoodWithinReach)
		/// </summary>
		/// <param name="chest">The chest</param>
		private static void NoteChestMissed(Container chest)
		{
			if (chest != null && chest.m_nview != null && chest.m_nview.IsValid())
			{
				chestMissedAt[chest.m_nview.GetZDO().m_uid] = Time.time;
			}
		}

		/// <summary>
		/// Notes that a viking opened a chest, so its food counts toward its village's food again and its hover no
		/// longer says it's out of reach (see ChestMisses)
		/// </summary>
		/// <param name="chest">The chest</param>
		private static void NoteChestReached(Container chest)
		{
			ChestMisses.Reached(chest);
			if (chestMissedAt.Count > 0 && chest != null && chest.m_nview != null && chest.m_nview.IsValid())
			{
				chestMissedAt.Remove(chest.m_nview.GetZDO().m_uid);
			}
		}

		/// <summary>
		/// Checks whether a chest is out of reach for its village's food - a viking couldn't get to it lately (see
		/// OutOfReach), forgetting the miss once that's run out
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		private static bool ChestOutOfReach(Container chest)
		{
			if (chestMissedAt.Count == 0 || chest.m_nview == null || !chest.m_nview.IsValid())
			{
				return(false);
			}
			if (!chestMissedAt.TryGetValue(chest.m_nview.GetZDO().m_uid, out float missedAt))
			{
				return(false);
			}
			if (OutOfReach(missedAt, Time.time))
			{
				return(true);
			}
			chestMissedAt.Remove(chest.m_nview.GetZDO().m_uid);
			return(false);
		}

		/// <summary>
		/// Checks whether a chest a viking last couldn't get to at a time is still out of reach for its village's food -
		/// for ChestMissMemory seconds after
		/// </summary>
		/// <param name="missedAt">When a viking last couldn't get to it, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it is</returns>
		internal static bool OutOfReach(float missedAt, float now)
		{
			return(now - missedAt < ChestMissMemory);
		}

		/// <summary>
		/// Checks whether a village's chests hold so little food that it sends vikings out on a quest for more, rather
		/// than only foraging and hunting around it (see FoodScarceFor)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they do</returns>
		internal static bool FoodScarce(Village village)
		{
			return(FoodScarceFor(ChestFoodOf(village), village.Eaters(), VillageRespawn.Settled(village)));
		}

		/// <summary>
		/// Checks whether there's so little food that a village sends vikings out for more - less than a food for each of
		/// its vikings, once it has settled. While it's still loading its chests may not all be there yet, so its food
		/// doesn't count as scarce
		/// </summary>
		/// <param name="food">How much food the chests hold</param>
		/// <param name="vikings">How many vikings the village has loaded</param>
		/// <param name="settled">Whether every zone the village reaches across has settled (see
		/// VillageRespawn.Settled)</param>
		/// <returns>True when there is</returns>
		internal static bool FoodScarceFor(int food, int vikings, bool settled)
		{
			return(settled && food < Mathf.Max(1, vikings));
		}

		/// <summary>
		/// Counts the food in a village's chests
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many foods</returns>
		private static int ChestFoodOf(Village village)
		{
			int food = 0;
			foreach (Container chest in VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					food += (VikingFood.IsFood(item) ? item.m_stack : 0);
				}
			}
			return(food);
		}

		/// <summary>
		/// Counts the wood in a village's chests
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The wood, of every kind</returns>
		internal static int ChestWoodOf(Village village)
		{
			int wood = 0;
			foreach (Container chest in VillageChests(village))
			{
				wood += ChestWood(chest);
			}
			return(wood);
		}

		/// <summary>
		/// Works out how much wood a village is short of its goal (see WoodGoal) - a city goes for wood by its ledger
		/// instead (see CityNeeds.WantsWood)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How much, 0 when its chests hold the goal or more, or it's a city</returns>
		internal static int WoodShortOf(Village village)
		{
			return(village.IsCity() ? 0 : Mathf.Max(0, WoodGoal - ChestWoodOf(village)));
		}

		/// <summary>
		/// Gets the wood a village wants in its chests - WoodGoal, or for a city as much as the chests keeping it keep
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How much</returns>
		internal static int WoodGoalOf(Village village)
		{
			return(village.IsCity() ? CityNeeds.KeptLimit(VillageChests(village), CityNeeds.Wood) : WoodGoal);
		}

		/// <summary>
		/// Checks whether a village is stranded without the means to chop trees - no axe in its chests or carried by its
		/// vikings, and less wood in its chests than a stone axe takes to make one. It stocks its chests with the wood
		/// lying about the Meadows, and anywhere else goes foraging for wood, in its own biome when branches lie there and
		/// otherwise in an easier one's, which brings home at least what a stone axe takes (see VillageQuests.Choose,
		/// QuestLoot.BranchWood and QuestLoot.PickedUpBy)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it is</returns>
		internal static bool Stranded(Village village)
		{
			return(ChestWoodOf(village) < StoneAxeWood() && !HasAxe(village));
		}

		/// <summary>
		/// Gets the wood a stone axe takes to make, by the game's recipe
		/// </summary>
		/// <returns>The wood, at least 1</returns>
		internal static int StoneAxeWood()
		{
			return(Mathf.Max(1, WoodToCraft(StoneAxePrefab)));
		}

		/// <summary>
		/// Checks whether a village has an axe, in its chests or carried by one of its vikings
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it has one</returns>
		private static bool HasAxe(Village village)
		{
			foreach (Container chest in VillageChests(village))
			{
				if (chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => !VikingItems.IsCarried(item) && IsAxe(item)))
				{
					return(true);
				}
			}
			foreach (Character character in village.Vikings())
			{
				Humanoid other = character as Humanoid;
				if (other != null && other.GetInventory().GetAllItems().Exists(IsAxe))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether there's wood to gather near a village - a branch or wood lying on the ground within WoodReach of
		/// it, loaded on this client (see FindWood)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when there is</returns>
		internal static bool WoodNear(Village village)
		{
			foreach (ZNetView view in LoadedWood())
			{
				if (IsWood(view) && village.DistanceOutside(view.transform.position) <= WoodReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts the stone in a village's chests
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The stone</returns>
		internal static int ChestStoneOf(Village village)
		{
			int stone = 0;
			foreach (Container chest in VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == StonePrefab)
					{
						stone += item.m_stack;
					}
				}
			}
			return(stone);
		}

		/// <summary>
		/// Checks whether a village is out of stone - fewer than StoneLow in its chests, and none lying loose within
		/// ForageReach of it to pick up, the way its vikings gather stone, that's loaded on this client
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it is</returns>
		internal static bool OutOfStone(Village village)
		{
			if (ChestStoneOf(village) >= StoneLow)
			{
				return(false);
			}
			return(!LiesNear(village, StonePrefab, null));
		}

		/// <summary>
		/// Forgets when each village last found food and last had wild prey near, when its food was last counted toward
		/// its chests being short and when its vikings home from a quest last found it empty, as the world is left
		/// </summary>
		internal static void ForgetFood()
		{
			foodFoundAt.Clear();
			preySeenAt.Clear();
			foodShortCountedAt.Clear();
			foundEmptyAt.Clear();
			mournedCompanionsAt.Clear();
		}

		/// <summary>
		/// How long after coming home from a quest a viking looks around for the rest of its village, how long apart it
		/// says each line on finding them all dead, and the most of the dead it mourns by name, in seconds
		/// </summary>
		private const float HomecomingDelay = 6f;
		private const float HomecomingLineGap = 6f;
		private const int MournedMax = 4;

		/// <summary>
		/// How long the vikings of a quest count as coming home together, so one doesn't take another just back for the
		/// rest of the village, in seconds
		/// </summary>
		private const float CameHomeTogether = 300f;

		/// <summary>
		/// When the viking looks around for the rest of its village on coming home from a quest, in Time.time seconds, or
		/// less than 0 when it doesn't, when the quest set out, in ZNet time ticks, and the names of the others who went
		/// with it
		/// </summary>
		private float homecomingAt = -1f;
		private long questSetOutAt;
		private List<string> questCompanions = new List<string>();

		/// <summary>
		/// What the viking still has to say on coming home to a village whose vikings all died, and when it says the next
		/// line, in Time.time seconds
		/// </summary>
		private readonly Queue<string> homecomingLines = new Queue<string>();
		private float nextHomecomingLine;

		/// <summary>
		/// When a viking of each village on this client last came home from a quest to find it empty, and last mourned
		/// one of those it went with who died on it, by its ZDO, in Time.time seconds - so only the first of them speaks
		/// </summary>
		private static readonly Dictionary<ZDOID, float> foundEmptyAt = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> mournedCompanionsAt = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Gets how the viking's last quest went, while it's still talking about it - for BackDays after it came home,
		/// and only a quest worth talking about
		/// </summary>
		/// <returns>The quest's outcome, or null</returns>
		private QuestOutcome RecentStory()
		{
			ZDO zdo = nview.GetZDO();
			long back = zdo.GetLong(VillageQuests.BackAtKey, 0L);
			if (back == 0L || EnvMan.instance == null || NetTime.Now() - back > NetTime.Ticks(EnvMan.instance.m_dayLengthSec * QuestSpeech.BackDays))
			{
				return(null);
			}
			QuestOutcome story = QuestOutcome.Decode(zdo.GetByteArray(VillageQuests.StoryKey));
			return((story != null && QuestRules.WorthTalkingAbout(story.Kind)) ? story : null);
		}

		/// <summary>
		/// Gets the viking's last trip, while it's still talking about it - for TripStory.TalkHours game hours after it got
		/// there (see TripSpeech)
		/// </summary>
		/// <returns>The trip, or null</returns>
		private TripStory RecentTrip()
		{
			ZDO zdo = nview.GetZDO();
			if (EnvMan.instance == null || !TripStory.StillTalked(zdo.GetLong(TripStory.TripAtKey, 0L), NetTime.Now(), EnvMan.instance.m_dayLengthSec, NetTime.Ticks(1f)))
			{
				return(null);
			}
			return(TripStory.Of(zdo));
		}

		/// <summary>
		/// Gets the name of the village the viking came from, when it came from one lately - news from there it brought
		/// itself (see NeighborNews.Heard)
		/// </summary>
		/// <returns>The name, or ""</returns>
		private string CameFrom()
		{
			ZDO zdo = nview.GetZDO();
			TripStory trip = TripStory.Of(zdo);
			if (trip != null && trip.From.Length > 0 && !trip.TurnedHome)
			{
				return(trip.From);
			}
			return(VillageNewcomers.From(zdo));
		}

		/// <summary>
		/// Gets a biome's name as a viking says it
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The name</returns>
		private static string BiomeName(int biome)
		{
			return(VillagePortalSpeech.BiomeName(VikingGear.Get(biome).Biome));
		}

		/// <summary>
		/// Gets an item's name as a viking says it - the game's name for it, in the player's language
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>The name, or the prefab name when the item can't be found</returns>
		private static string ItemName(string prefab)
		{
			GameObject item = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			if (drop == null || Localization.instance == null)
			{
				return(prefab);
			}
			return(Localization.instance.Localize(drop.m_itemData.m_shared.m_name).ToLowerInvariant());
		}

		/// <summary>
		/// Gets the first of the village's quests that's out now, worth talking about and not one the viking is on
		/// </summary>
		/// <returns>The quest, or null</returns>
		private QuestRecord QuestOut()
		{
			string me = VikingIdentity.Get(nview.GetZDO());
			return(VillageQuests.ReadAll(village).Find((QuestRecord record) => record.Phase == QuestPhase.Away && QuestRules.WorthTalkingAbout(record.Kind) && !record.Members.Contains(me)));
		}

		/// <summary>
		/// Gets the first of the village's quests waiting to set out in the morning that's worth talking about
		/// </summary>
		/// <returns>The quest, or null</returns>
		private QuestRecord QuestSoon()
		{
			return(VillageQuests.ReadAll(village).Find((QuestRecord record) => record.Phase == QuestPhase.Waiting && QuestRules.WorthTalkingAbout(record.Kind)));
		}

		/// <summary>
		/// Picks a talk about a quest, now and then - the one the viking who started it just came back from, naming the
		/// others who went, the one out now, naming those on it, or the one waiting for the morning, which the vikings
		/// going on it talk about as well as those staying
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] QuestTalk(VillageLife leader, VillageLife partner)
		{
			if (leader.village == null)
			{
				return(null);
			}
			TripStory trip = leader.RecentTrip();
			if (trip != null && Random.value < TripSpeech.TalkChance)
			{
				string[] tripTalk = TripSpeech.Talk(trip, leader.OwnBiome(), BiomeName);
				if (tripTalk != null)
				{
					return(tripTalk);
				}
			}
			NeighborEvent heard = NeighborNews.Heard(leader.village.Farm, leader.CameFrom(), out bool brought);
			if (heard != null && Random.value < NeighborSpeech.TalkChance)
			{
				return(NeighborSpeech.Talk(heard, brought, ItemName));
			}
			QuestOutcome story = leader.RecentStory();
			if (story != null && Random.value < QuestSpeech.BackTalkChance)
			{
				return(QuestSpeech.NameTrader(QuestSpeech.BackTalk(story.Kind, story.Companions), VillageQuests.TraderOf(leader.village, story.Kind)));
			}
			QuestRecord record = leader.QuestOut();
			if (record != null && Random.value < QuestSpeech.AwayTalkChance)
			{
				return(QuestSpeech.NameTrader(QuestSpeech.AwayTalk(record.Kind, record.Names, VillageQuests.DuePhrase(record)), VillageQuests.TraderOf(leader.village, record.Kind)));
			}
			QuestRecord soon = leader.QuestSoon();
			if (soon != null && Random.value < QuestSpeech.SoonTalkChance)
			{
				string leaderId = VikingIdentity.Get(leader.nview.GetZDO());
				string partnerId = VikingIdentity.Get(partner.nview.GetZDO());
				string[] talk = QuestSpeech.SoonTalk(soon.Kind, soon.NamesBut(leaderId, partnerId), soon.Members.Contains(leaderId), soon.Members.Contains(partnerId));
				return(QuestSpeech.NameTrader(talk, VillageQuests.TraderOf(leader.village, soon.Kind)));
			}
			return(null);
		}

		/// <summary>
		/// Picks what the viking says to a player about a quest, now and then - the one it just came back from, the one out
		/// now, or the one waiting for the morning, whether it's going on it or staying
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null for an answer about anything else</returns>
		private string QuestAnswer(Player player)
		{
			TripStory trip = RecentTrip();
			if (trip != null && Random.value < TripSpeech.AnswerChance)
			{
				string tripLine = TripSpeech.Answer(trip, OwnBiome(), player.GetPlayerName(), BiomeName);
				if (tripLine != null)
				{
					return(tripLine);
				}
			}
			bool brought = false;
			NeighborEvent heard = null;
			if (village != null)
			{
				heard = NeighborNews.Heard(village.Farm, CameFrom(), out brought);
			}
			if (heard != null && Random.value < NeighborSpeech.AnswerChance)
			{
				return(NeighborSpeech.Answer(heard, brought, ItemName));
			}
			QuestOutcome story = RecentStory();
			if (story != null && Random.value < QuestSpeech.BackAnswerChance)
			{
				return(QuestSpeech.NameTrader(QuestSpeech.BackAnswer(story.Kind, story.Companions, player.GetPlayerName()), VillageQuests.TraderOf(village, story.Kind)));
			}
			QuestRecord record = QuestOut();
			if (record != null && Random.value < QuestSpeech.AwayAnswerChance)
			{
				return(QuestSpeech.NameTrader(QuestSpeech.AwayAnswer(record.Kind, record.Names, VillageQuests.DuePhrase(record), player.GetPlayerName()), VillageQuests.TraderOf(village, record.Kind)));
			}
			QuestRecord soon = QuestSoon();
			if (soon != null && Random.value < QuestSpeech.SoonAnswerChance)
			{
				string ownId = VikingIdentity.Get(nview.GetZDO());
				string line = QuestSpeech.SoonAnswer(soon.Kind, soon.NamesBut(ownId), soon.Members.Contains(ownId), player.GetPlayerName());
				return(QuestSpeech.NameTrader(line, VillageQuests.TraderOf(village, soon.Kind)));
			}
			return(null);
		}

		/// <summary>
		/// Looks around a viking just home from a quest for the rest of its village, a few seconds after it comes in -
		/// and finding every other viking of it dead, the first of those home on this client cries out and mourns by name
		/// those who died while it was gone, a line at a time, or else mourns by name those who went with it and died on
		/// the quest - call it from the viking's Idle
		/// </summary>
		private void UpdateHomecoming()
		{
			if (homecomingLines.Count > 0 && Time.time >= nextHomecomingLine)
			{
				nextHomecomingLine = Time.time + HomecomingLineGap;
				VikingSpeech.Say(humanoid, homecomingLines.Dequeue(), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
			if (homecomingAt < 0f || Time.time < homecomingAt)
			{
				return;
			}
			homecomingAt = -1f;
			long together = NetTime.Now() - NetTime.Ticks(CameHomeTogether);
			bool others = village.Vikings().Exists((Character other) => other != null && other != humanoid && !other.IsDead() && other.m_nview != null && other.m_nview.IsValid() && other.m_nview.GetZDO().GetLong(VillageQuests.BackAtKey, 0L) < together);
			ZDOID id = village.Zdo.m_uid;
			if (others)
			{
				MournCompanions(id);
				return;
			}
			if (foundEmptyAt.TryGetValue(id, out float found) && Time.time - found < CameHomeTogether)
			{
				return;
			}
			foundEmptyAt[id] = Time.time;
			homecomingLines.Enqueue(QuestSpeech.Alone());
			List<string> fallen = FallenMemory.Known(humanoid, village, VillageFallen.DiedSince(village, questSetOutAt));
			for (int i = 0; i < fallen.Count && i < MournedMax; i++)
			{
				homecomingLines.Enqueue(QuestSpeech.Mourn(fallen[i]));
			}
			nextHomecomingLine = Time.time;
			TestLog.Count("Quests", "came home to an empty village");
		}

		/// <summary>
		/// Has the viking, just home from a quest, mourn by name those who went with it and died on it - the first of
		/// those home on this client, a line at a time
		/// </summary>
		/// <param name="id">The village's ZDO</param>
		private void MournCompanions(ZDOID id)
		{
			if (mournedCompanionsAt.TryGetValue(id, out float mourned) && Time.time - mourned < CameHomeTogether)
			{
				return;
			}
			HashSet<string> went = new HashSet<string>(questCompanions, System.StringComparer.OrdinalIgnoreCase);
			List<string> fell = FallenMemory.Known(humanoid, village, VillageFallen.DiedSince(village, questSetOutAt)).FindAll((string name) => went.Contains(name));
			if (fell.Count == 0)
			{
				return;
			}
			mournedCompanionsAt[id] = Time.time;
			for (int i = 0; i < fell.Count && i < MournedMax; i++)
			{
				homecomingLines.Enqueue(QuestSpeech.MournCompanion(fell[i]));
			}
			nextHomecomingLine = Time.time;
		}

		/// <summary>
		/// Stops what the vikings of a quest on this client are doing, so they get ready to go - but for those on board its
		/// boats, or getting on
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest</param>
		internal static void CallToQuest(Village village, QuestRecord record)
		{
			foreach (VillageLife life in All)
			{
				if (life != null && life.active && life.village == village && life.nview != null && life.nview.IsValid() && life.nview.IsOwner() && life.crossing == Crossing.None && record.Members.Contains(VikingIdentity.Get(life.nview.GetZDO())))
				{
					life.Interrupt("called to a quest");
				}
			}
		}

		/// <summary>
		/// Finds the viking's part in a quest setting out from its village that it's on - putting away the loot it carries
		/// first (see FindLootBeforeQuest), unless the quest's vikings are leaving now
		/// </summary>
		/// <returns>The job, or null when it isn't on one setting out, or enemies hold it at home (see
		/// QuestRecord.Leaves)</returns>
		private Job FindQuestWork()
		{
			string me = VikingIdentity.Get(nview.GetZDO());
			QuestRecord record = VillageQuests.ReadFor(village, me);
			if (record == null || !record.Leaves)
			{
				return(null);
			}
			Job loot = (record.Going ? null : FindLootBeforeQuest(record));
			return(loot ?? FindCapeForQuest(record) ?? new QuestLeaveJob(this, record, me));
		}

		/// <summary>
		/// Finds the viking's part in a quest whose vikings are leaving the village together now, for one that wasn't at
		/// the spot they leave from - and clears what it noted while getting ready (see QuestPackKey) once it's on no quest
		/// </summary>
		/// <returns>The job, or null when it isn't on one leaving now</returns>
		private Job FindQuestGoing()
		{
			ZDO zdo = nview.GetZDO();
			if (village == null || zdo.GetString(QuestPackKey, "").Length == 0)
			{
				return(null);
			}
			string me = VikingIdentity.Get(zdo);
			QuestRecord record = VillageQuests.ReadFor(village, me);
			if (record == null)
			{
				zdo.Set(QuestPackKey, "");
				zdo.Set(QuestWalkOutKey, "");
				return(null);
			}
			return(record.Going ? new QuestLeaveJob(this, record, me) : null);
		}

		/// <summary>
		/// Has the vikings of a quest on this client leave on it now, wherever they are, stopping whatever else they're
		/// doing (see FindQuestGoing) - those run on another client leave as they next read the quest, and those on board
		/// its boats, or getting on, sail with them (see VikingBoat.UpdateQuestLaunch)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest</param>
		internal static void HeadOut(Village village, QuestRecord record)
		{
			foreach (VillageLife life in All)
			{
				if (life == null || !life.active || life.village != village || life.nview == null || !life.nview.IsValid() || !life.nview.IsOwner() || life.crossing != Crossing.None || !record.Members.Contains(VikingIdentity.Get(life.nview.GetZDO())))
				{
					continue;
				}
				if (life.job is QuestLeaveJob leaving)
				{
					leaving.ReadAgain();
				}
				else
				{
					life.Interrupt("its quest leaving");
				}
			}
		}

		/// <summary>
		/// Finds the nearest of the village's chests holding a tool
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>The chest, or null when none holds one</returns>
		private Container ChestWithTool(string prefab)
		{
			return(Nearest(UsableChests().FindAll((Container chest) => !Avoided(chest.m_nview.GetZDO().m_uid) && chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == prefab && !VikingItems.IsCarried(item)))));
		}

		/// <summary>
		/// Gets what the viking needs to leave on a quest of its village, which it's in (see QuestRide)
		/// </summary>
		/// <param name="record">The quest</param>
		/// <returns>The ride</returns>
		private QuestRide QuestRideOf(QuestRecord record)
		{
			return(new QuestRide { Record = record, Village = VillageNames.Get(village), Farm = village.Farm, Biome = VillageCooking.VillageBiome(village) });
		}

		/// <summary>
		/// Takes the viking out of the world as it leaves its village on a quest, from the spot its road sets out from
		/// (see LeaveOnQuest)
		/// </summary>
		/// <param name="record">The quest</param>
		private void LeaveOnQuest(QuestRecord record)
		{
			LeaveOnQuest(QuestRideOf(record), Vector3.zero);
		}

		/// <summary>
		/// Takes the viking out of the world as it leaves on a quest - noting the quest, how it goes for the viking (see
		/// QuestGame.OutcomeFor), the foods it comes home having eaten, the village it left and the house it calls home on it, writing its inventory to its ZDO
		/// and handing it to the server to keep until the quest is due back (see VillageTravel). It needs nothing of its
		/// village but what the ride holds, so one that sailed to the far shore with a player riding along leaves from
		/// there, its village no longer loaded
		/// </summary>
		/// <param name="ride">The quest, and the village it left</param>
		/// <param name="start">Where its road there starts, ashore past the sea it sailed across, or zero for the spot the
		/// quest sets out from (see TravelEntry.QuestStart)</param>
		private void LeaveOnQuest(QuestRide ride, Vector3 start)
		{
			QuestRecord record = ride.Record;
			ZDO zdo = nview.GetZDO();
			string me = VikingIdentity.Get(zdo);
			List<ItemDrop.ItemData> carried = humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryQuest) && item.m_dropPrefab != null);
			QuestOutcome outcome = QuestGame.OutcomeFor(humanoid, viking, record, me, carried, ride.Village, StrongestFirst(), out List<QuestMeal> lasting);
			// The village's cart goes along with the one pulling it, bringing home what it holds - and when it didn't come
			// along, what it would have held is left behind
			List<KeyValuePair<string, int>> cartLoot = record.PlanOf(me).CartLoot;
			// The road home is slowed by what the cart is to hold. The others can leave before the one pulling it, so they
			// count on it coming along
			float cartLoad = 0f;
			foreach (MemberPlan plan in record.Plans)
			{
				cartLoad += CartRules.WeightOf(plan.CartLoot, QuestGame.WeightOf);
			}
			if (questCart != null && village != null && CartHitch.IsHitched(questCart, humanoid))
			{
				outcome.CartLoot = cartLoot;
				VillageCarts.LeaveWithQuest(village, questCart, record.Due);
			}
			else if (cartLoot.Count > 0)
			{
				cartLoad = 0f;
				foreach (KeyValuePair<string, int> left in cartLoot)
				{
					TestLog.Count("Left behind on quests", left.Key, left.Value);
				}
			}
			questCart = null;
			VikingFood.Note(zdo, lasting, record.Due);
			zdo.Set(QuestWalkOutKey, "");
			zdo.Set(QuestPackKey, "");
			zdo.Set(VillageQuests.QuestOutcomeKey, outcome.Encode());
			zdo.Set(VillageQuests.QuestIdKey, record.Id);
			zdo.Set(VillageQuests.QuestGoneKey, true);
			zdo.Set(VillageQuests.QuestPortalKey, record.ByPortal);
			zdo.Set(VillageQuests.QuestVillageKey, ride.Farm);
			zdo.Set(VillageQuests.QuestHomeKey, zdo.GetVec3(Village.HomeKey, Vector3.zero));
			TripStory.Begin(zdo, ride.Village, ride.Farm, "");
			VikingItems.RemoveProps(humanoid.GetInventory());
			LogLootLeaving(record);
			bool hooks = VikingGear.HasHook(humanoid.GetInventory());
			WearHook(record);
			ZPackage inventory = new ZPackage();
			humanoid.GetInventory().Save(inventory);
			zdo.Set(VikingCore.InventoryKey, inventory.GetArray());
			long now = NetTime.Now();
			TravelEntry entry = new TravelEntry();
			entry.Destination = ride.Farm;
			entry.Name = ride.Village;
			entry.Due = record.Due;
			entry.From = record.Exit;
			entry.QuestStart = start;
			entry.Unloaded = now;
			entry.Remaining = Mathf.Max(0f, (record.Due - now) / (float)NetTime.Ticks(1f));
			entry.Biome = ride.Biome;
			entry.BoatBiome = record.BoatBiome(entry.Biome);
			entry.Unteleportable = !TravelPlanner.Teleportable(record.Item);
			entry.QuestId = record.Id;
			entry.QuestItem = record.Item;
			entry.QuestActive = record.ActiveSeconds;
			entry.QuestByNight = record.ByNight;
			entry.QuestPaceThere = record.PaceThere;
			entry.QuestPaceBack = CartRules.PaceHome(record.PaceBack, cartLoad);
			entry.QuestKind = (int)record.Kind;
			entry.QuestDue = record.Due;
			entry.QuestMembers = record.Members.Count;
			entry.Hooks = hooks;
			entry.Vikings.Add(VillageDeparted.SnapshotOf(zdo));
			VillageTravel.Queue(entry);
			TestLog.Count("Vikings", "left on a quest");
			Plugin.Log.LogInfo(TestLog.Name(zdo) + " left the village at " + Coords.Of(ride.Farm) + " on a quest, " + record.Kind + ((start != Vector3.zero) ? ", from " + Coords.Of(start) + " past the sea" : ""));
			nview.Destroy();
		}

		/// <summary>
		/// Wears the grappling hook the viking takes on a quest for the trip there and back (see HookRules.Wear), as each
		/// throw wears a player's
		/// </summary>
		/// <param name="record">The quest</param>
		private void WearHook(QuestRecord record)
		{
			ItemDrop.ItemData hook = humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => VikingGear.IsHook(item) && item.m_durability > 0f);
			if (hook != null)
			{
				hook.m_durability = Mathf.Max(0f, hook.m_durability - HookWear(hook, record));
			}
		}

		/// <summary>
		/// Works out how much a quest wears a grappling hook down in this world
		/// </summary>
		/// <param name="hook">The hook</param>
		/// <param name="record">The quest</param>
		/// <returns>The durability it loses</returns>
		private static float HookWear(ItemDrop.ItemData hook, QuestRecord record)
		{
			return(HookRules.Wear(record.HookMeters, hook.m_shared.m_useDurabilityDrain * Game.m_durabilityRate));
		}

		/// <summary>
		/// Plays out how a quest went for a viking that just came back from it (see QuestOutcome) - using up the food,
		/// potions and whatever it spent of what it carried, wearing its tool, burning its torches down, giving it what it found, its health as it
		/// comes home, the skills it raised and the forsaken powers it used and was under (see VikingPowers.NoteUsed) - and has it put away what it brought home, the tools it took too, before
		/// anything else, even at night. What happened is kept on it to talk about (see VillageQuests.StoryKey). One that
		/// died on the quest is noted as fallen and taken out of the world instead
		/// </summary>
		private void ReturnFromQuest()
		{
			ZDO zdo = nview.GetZDO();
			if (!zdo.GetBool(VillageQuests.QuestGoneKey))
			{
				return;
			}
			zdo.Set(VillageQuests.QuestGoneKey, false);
			zdo.Set(VillageQuests.QuestPortalKey, false);
			zdo.Set(VillageQuests.QuestIdKey, "");
			Inventory inventory = humanoid.GetInventory();
			QuestOutcome outcome = QuestOutcome.Decode(zdo.GetByteArray(VillageQuests.QuestOutcomeKey));
			if (outcome != null && outcome.Died && village != null)
			{
				// One that died out there never comes home, wherever it came back into the world
				VillageQuests.FellOnQuest(village, VillageDeparted.SnapshotOf(zdo), zdo);
				nview.Destroy();
				return;
			}
			if (outcome != null && outcome.CartLoot.Count > 0 && village != null)
			{
				// It comes home pulling the cart, which it brings into the village before anything else
				Vagon cart = VillageCarts.Return(village, humanoid, outcome.CartLoot);
				if (cart != null)
				{
					QuestCartLink.Set(zdo, cart.m_nview.GetZDO());
				}
			}
			if (outcome != null)
			{
				// Its cooldown runs from the power it used out there, it learns the powers it was under, and one still on
				// it as it's back stays on it for the time it has left
				long now = NetTime.Now();
				long ready = (outcome.UsedPower ? now + NetTime.Ticks(outcome.PowerReady) : 0L);
				long moderUntil = ((outcome.ModerLeft > 0f) ? now + NetTime.Ticks(outcome.ModerLeft) : 0L);
				VikingPowers.NoteUsed(zdo, ready, outcome.PowersFelt, moderUntil);
				PlayOut(outcome);
				HandOutBought();
				zdo.Set(VillageQuests.StoryKey, outcome.Encode());
				zdo.Set(VillageQuests.BackAtKey, NetTime.Now());
				zdo.Set(VillageQuests.QuestOutcomeKey, new byte[0]);
				homecomingAt = Time.time + HomecomingDelay;
				questSetOutAt = outcome.SetOutAt;
				questCompanions = new List<string>(outcome.Companions);
			}
			bool loot = false;
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				if (IsCarriedFor(item, CarryQuest))
				{
					item.m_customData[VikingItems.CarryKey] = CarryLoot;
					loot = true;
				}
			}
			if (loot)
			{
				inventory.Changed();
				zdo.Set(QuestLootKey, true);
				NoteChestCheck(village);
			}
			// Saved at once, so another game picking the village's next quest learns that it's back and what it has to put
			// away together (see VillageQuests.Plan)
			viking.SaveInventory();
			if (outcome != null)
			{
				VikingApi.OnReturnedFromQuest(humanoid, village);
			}
		}

		/// <summary>
		/// Plays out how a quest went for the viking - what it ate, drank and spent goes from what it carried for the
		/// quest, its tool is worn to what it has left, its torches burn down for as long as it held one out (see
		/// BurnQuestTorches), what it found is carried to put away but for a boss's drop, which goes into the village's
		/// hidden store (see BossStore), the pockets it bought from Haldor are sewn in, its health is set and its skills
		/// rise - noting the coins it earned or spent out there for the test log's gold ledger (see GoldLedger.Quest).
		/// Coins a city's quest earned that its coin chests have no room for are gone (see CityTreasury.LostOfQuest)
		/// </summary>
		/// <param name="outcome">How it went</param>
		private void PlayOut(QuestOutcome outcome)
		{
			Inventory inventory = humanoid.GetInventory();
			int coinsSpent = 0;
			int coinsBrought = 0;
			int coinsLost = 0;
			foreach (KeyValuePair<string, int> used in outcome.Used)
			{
				if (GoldLedger.IsCoins(used.Key))
				{
					coinsSpent += used.Value;
				}
				int left = used.Value;
				// It may have drunk a poison resistance mead of its own rather than one it packed
				foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => (IsCarriedFor(carried, CarryQuest) || (!VikingItems.IsCarried(carried) && VikingMeads.GuardsPoison(carried))) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == used.Key))
				{
					if (left <= 0)
					{
						break;
					}
					int take = Mathf.Min(left, item.m_stack);
					inventory.RemoveItem(item, take);
					left -= take;
				}
			}
			if (outcome.Tool.Length > 0 && outcome.ToolLeft >= 0f)
			{
				List<ItemDrop.ItemData> tools = inventory.GetAllItems().FindAll((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == outcome.Tool);
				tools.Sort((ItemDrop.ItemData a, ItemDrop.ItemData b) => IsCarriedFor(b, CarryQuest).CompareTo(IsCarriedFor(a, CarryQuest)));
				if (tools.Count > 0)
				{
					tools[0].m_durability = outcome.WornTo(tools[0].m_durability);
				}
			}
			BurnQuestTorches(outcome.TorchSeconds);
			foreach (KeyValuePair<string, int> found in outcome.Loot)
			{
				// A boss's drop goes into the village's hidden store, never into a viking's hands (see BossStore)
				if (BossStore.IsBossDrop(found.Key))
				{
					BossStore.Add(village, found.Key, found.Value, "brought home from " + outcome.Kind + " by " + TestLog.Name(nview.GetZDO()));
					TestLog.Count("Brought home from quests", found.Key + ", into the village's store", found.Value);
					continue;
				}
				// Pockets bought from Haldor were sewn into its own clothes there, a row more in its inventory
				if (found.Key == ResourceBook.WiderPockets || found.Key == ResourceBook.DeeperPockets)
				{
					bool sewn = (viking != null && viking.TakePockets(outcome.Kind));
					TestLog.Count("Brought home from quests", found.Key + (sewn ? "" : ", but it already had them"));
					continue;
				}
				// A circlet bought for one still using torches is theirs to wear, in place of a torch, and a strength belt
				// bought for one without is theirs to put on (see VillageLife.UpdatePutOn), or to carry in the Mistlands,
				// where its wisp light takes the belt's slot
				// An NPC viking who carried the purse hands what it bought out - circlets to the PC vikings and a city's
				// Jarl, belts to the PC vikings first (see HandOutBought) - and whoever carried it hands a city's belts out
				// in the city's order (see CityGearOrder)
				int count = found.Value;
				bool cityBelt = (found.Key == ResourceBook.Belt && village != null && village.IsCity());
				bool own = ((found.Key == ResourceBook.Circlet || found.Key == ResourceBook.Belt) && !cityBelt && !Peaceful());
				if (own && OwnTool(found.Key) == null && inventory.AddItem(found.Key, 1, 1, 0, 0L, "", false) != null)
				{
					count--;
					TestLog.Count("Brought home from quests", found.Key);
				}
				int lost = (GoldLedger.IsCoins(found.Key) ? CityTreasury.LostOfQuest(count, StoresCoins(village, count), coinsSpent) : 0);
				count -= lost;
				coinsLost += lost;
				ItemDrop.ItemData template = ItemOf(found.Key);
				int carried = ((template != null && count > 0) ? Carry(template, count, CarryLoot) : 0);
				TestLog.Count("Brought home from quests", found.Key, carried);
				if (outcome.Kind == QuestKind.BuyBarley && found.Key == FoodTrade.Barley)
				{
					TestLog.Count("Quests", "barley bought on BuyBarley", carried);
				}
				FoodLedger.In(village, "brought home from quests", found.Key, carried);
				if (GoldLedger.IsCoins(found.Key))
				{
					coinsBrought += carried;
				}
			}
			GoldLedger.Quest(village, outcome.Kind.ToString(), coinsSpent, coinsBrought + coinsLost);
			LoseCoins(village, coinsLost, "earned on " + outcome.Kind);
			inventory.Changed();
			// Its max health follows the foods it came home with before its health is set as a share of it
			body.Food.UpdateMaxHealth();
			humanoid.SetHealth(humanoid.GetMaxHealth() * Mathf.Clamp01(outcome.HealthShare));
			foreach (KeyValuePair<int, float> skill in outcome.Skills)
			{
				RaiseSkill((Skills.SkillType)skill.Key, skill.Value);
			}
			Plugin.Log.LogInfo(TestLog.Name(nview.GetZDO()) + " came home from " + outcome.Kind + " at " + (outcome.HealthShare * 100f).ToString("F0") + "% health with " + outcome.Loot.Count + " kinds of loot, having used " + outcome.Used.Count + " kinds of supplies");
		}

		/// <summary>
		/// Lists the village's vikings this client runs who lack something bought from Haldor (see VillageQuests.Lacks),
		/// the viking itself among them when it lacks it too - PC vikings first, and for a city's strength belts in the
		/// city's order (see CityGearOrder)
		/// </summary>
		/// <param name="kind">The quest that buys it</param>
		/// <returns>The vikings, the first to get one first</returns>
		private List<Character> NeedingBought(QuestKind kind)
		{
			List<Character> needing = village.Vikings().FindAll((Character other) => other is Humanoid fellow && other.m_nview != null && other.m_nview.IsOwner() && VillageQuests.Lacks(kind, fellow));
			if (!needing.Contains(humanoid) && VillageQuests.Lacks(kind, humanoid))
			{
				needing.Add(humanoid);
			}
			return(CityGearOrder.Sorted(needing, (Character other) => VillageQuests.PlaceFor(kind, other)));
		}

		/// <summary>
		/// Counts how many Dverger circlets or strength belts a village has to buy for its vikings who lack one (see
		/// VillageQuests.Lacks), less the spares they'd take up (see GearTrips.Missing). Only vikings a new one would get
		/// to count - those with an empty slot who would take up a spare, or who this client runs, so they're handed one
		/// (see HandOutBought). One wearing another utility item, like a wisp light, takes up no spare belt. The spares are
		/// those the vikings carry for the chests and those in the chests any who'd take one up can get to, not those on
		/// the ground, which may lie where no one can
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="kind">The quest that buys it</param>
		/// <returns>How many</returns>
		internal static int GearToBuy(Village village, QuestKind kind)
		{
			string prefab = ResourceBook.Bought(kind);
			ItemDrop.ItemData template = ItemOf(prefab);
			int lacking = 0;
			int spares = 0;
			List<VillageLife> takers = new List<VillageLife>();
			foreach (Character viking in village.Vikings())
			{
				if (!(viking is Humanoid fellow))
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in fellow.GetInventory().GetAllItems())
				{
					spares += ((IsCarriedFor(item, CarryLoot) && PrefabNames.Of(item) == prefab) ? item.m_stack : 0);
				}
				if (!VillageQuests.Lacks(kind, fellow) || !fellow.GetInventory().HaveEmptySlot())
				{
					continue;
				}
				bool takes = (fellow.TryGetComponent(out VillageLife life) && life.viking != null && life.viking.WouldTakeUp(template));
				if (takes)
				{
					takers.Add(life);
				}
				lacking += ((takes || fellow.m_nview.IsOwner()) ? 1 : 0);
			}
			if (takers.Count == 0)
			{
				return(lacking);
			}
			foreach (Container chest in VillageChests(village))
			{
				ZDOID id = chest.m_nview.GetZDO().m_uid;
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (PrefabNames.Of(item) == prefab && !VikingItems.IsCarried(item) && takers.Exists((VillageLife taker) => !taker.Avoided(id)))
					{
						spares += item.m_stack;
					}
				}
			}
			return(GearTrips.Missing(lacking, takers.Count, spares));
		}

		/// <summary>
		/// Hands a strength belt the viking found or took from a chest to the first of its city's vikings at home who
		/// lacks one and comes ahead of it in the city's order (see CityGearOrder.Ahead), passing over one with no room
		/// </summary>
		/// <param name="item">What it carries, still in its inventory</param>
		/// <returns>True when it handed it over, and false when it isn't a belt, it's not in a city, or no one is ahead
		/// of it</returns>
		private bool HandBeltOn(ItemDrop.ItemData item)
		{
			if (village == null || !village.IsCity() || !IsBelt(item))
			{
				return(false);
			}
			foreach (Character taker in CityGearOrder.Ahead(NeedingBought(QuestKind.BuyBelt), humanoid, (Character other) => VillageQuests.PlaceFor(QuestKind.BuyBelt, other)))
			{
				if (taker.TryGetComponent(out VikingCore core) && core.Receive(VikingUpgrades.BeltPrefab))
				{
					humanoid.GetInventory().RemoveItem(item);
					TestLog.Count("Vikings", "belt handed on in the city's order");
					Plugin.Log.LogInfo("City: " + LogName() + " handed a strength belt to " + TestLog.Name(taker) + ", first in line for one");
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether an item is a strength belt
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsBelt(ItemDrop.ItemData item)
		{
			return(item.m_dropPrefab != null && item.m_dropPrefab.name == VikingUpgrades.BeltPrefab);
		}

		/// <summary>
		/// Hands out the Dverger circlets and strength belts the viking bought from Haldor and brought home - one each to
		/// the village's vikings this client runs who lack them, in order (see NeedingBought), the viking itself among
		/// them when it lacks one too. A circlet goes only to a PC viking or a city's Jarl. What's left over it puts away
		/// in a chest, where a viking who lacks it takes it up
		/// </summary>
		private void HandOutBought()
		{
			if (village == null)
			{
				return;
			}
			Inventory inventory = humanoid.GetInventory();
			foreach (QuestKind kind in new[] { QuestKind.BuyCirclet, QuestKind.BuyBelt })
			{
				string prefab = ResourceBook.Bought(kind);
				List<Character> needing = NeedingBought(kind);
				foreach (ItemDrop.ItemData item in inventory.GetAllItems().FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryLoot) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == prefab))
				{
					while (item.m_stack > 0 && needing.Count > 0)
					{
						Character taker = needing[0];
						needing.RemoveAt(0);
						// What it keeps for itself stops being loot to put away, and is its own
						if (taker == humanoid)
						{
							item.m_customData.Remove(VikingItems.CarryKey);
							if (prefab == VikingUpgrades.BeltPrefab && humanoid.m_utilityItem == null)
							{
								humanoid.EquipItem(item, false);
							}
							break;
						}
						if (!taker.TryGetComponent(out VikingCore core) || !core.Receive(prefab))
						{
							continue;
						}
						TestLog.Count("Quests", "bought item handed out");
						Plugin.Log.LogInfo("Quest: " + TestLog.Name(humanoid) + " handed " + prefab + " from Haldor to " + TestLog.Name(taker));
						if (item.m_stack > 1)
						{
							item.m_stack--;
						}
						else
						{
							inventory.RemoveItem(item);
							break;
						}
					}
				}
			}
			inventory.Changed();
		}

		/// <summary>
		/// Has a viking that packed for a quest it isn't going on - called off, or gone without it - put what it packed
		/// away in the chests, the way it does what it brings home (see FindQuestLootWork)
		/// </summary>
		private void UnpackQuest()
		{
			ZDO zdo = nview.GetZDO();
			List<ItemDrop.ItemData> packed = humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryQuest));
			if (packed.Count == 0 || zdo.GetBool(VillageQuests.QuestGoneKey) || VillageQuests.ReadFor(village, VikingIdentity.Get(zdo)) != null)
			{
				return;
			}
			foreach (ItemDrop.ItemData item in packed)
			{
				item.m_customData[VikingItems.CarryKey] = CarryLoot;
			}
			humanoid.GetInventory().Changed();
			zdo.Set(QuestLootKey, true);
			NoteChestCheck(village);
			TestLog.Count("Quests", "vikings unpacking for one they didn't go on");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Quest: " + LogName() + " puts away what it packed for a quest it isn't going on - " + string.Join(", ", packed.ConvertAll((ItemDrop.ItemData item) => item.m_stack + " " + PrefabNames.Of(item.m_dropPrefab))));
			}
		}

		/// <summary>
		/// Finds the job putting away what the viking brought home from a quest, which goes on through dusk and night -
		/// cooking the raw food it brought first by day, when a cooking station has room for it, since this is picked
		/// ahead of the cooking work it would otherwise leave the raw food for. One that came home pulling the village's
		/// cart pulls it into the village first (see FindQuestCartWork), and one whose next quest is setting out has only as
		/// long as it gets before packing (see FindLootBeforeQuest)
		/// </summary>
		/// <returns>The job, or null when it carries none home, or its next quest is setting out</returns>
		private Job FindQuestLootWork()
		{
			Job cart = FindQuestCartWork();
			if (cart != null)
			{
				return(cart);
			}
			UnpackQuest();
			ZDO zdo = nview.GetZDO();
			if (!zdo.GetBool(QuestLootKey))
			{
				return(null);
			}
			if (CarriedLoot() == null)
			{
				zdo.Set(QuestLootKey, false);
				return(null);
			}
			QuestRecord next = VillageQuests.ReadFor(village, VikingIdentity.Get(zdo));
			if (next != null && next.Leaves)
			{
				return(null);
			}
			if (!IsNight() && !IsDusk() && TendsStations() && FindCookStation(true) != null)
			{
				Job cook = FindCookWork();
				if (cook != null)
				{
					return(cook);
				}
			}
			return(MayPutLootAway() ? new LootJob(this, null, true, false, false) : null);
		}

		/// <summary>
		/// Getting ready for a quest and leaving the village - packing what it spends there, like coins or treasure, then
		/// the tool it takes from a chest, then food and meads, crafting another torch when its own won't last the quest,
		/// and looking again for what it can't leave without while it lacks any (see LookAgain). The first of the quest's
		/// vikings says roughly when they'll be back, and it jogs to the spot they leave from and waits there for the
		/// others, noting how far it has got for the client that runs the village (see NoteProgress). Once the village has
		/// them go (see VillageQuests.LookAtMuster), it's taken out of the world from wherever it is, so one that's stuck
		/// goes too. On a quest that sails from the village, each viking gets on board its boat as soon as it's ready and
		/// waits for the others there (see SailOff), and one with no boat to take it waits at the spot those on foot leave
		/// from
		/// </summary>
		private class QuestLeaveJob : Job
		{
			private readonly string questId;

			/// <summary>
			/// The quest the viking is leaving on, for the debug hover text - its kind, like "RaidCrypts", and what it's for
			/// when it's for something
			/// </summary>
			private readonly string questName;

			private readonly string tool;
			private readonly Vector3 exit;

			/// <summary>
			/// Whether the viking is the first of the quest's vikings, who says when they'll be back and builds the new
			/// boats of a quest that sails - another once the first is taken off the quest
			/// </summary>
			private bool leader;

			/// <summary>
			/// Since when the quest's vikings are leaving, in Time.time seconds, or -1 before they are, and the longest one
			/// walking out on a quest that sails still walks to the spot it leaves from after that, in seconds (see WalkOut)
			/// </summary>
			private float goingSince = -1f;
			private const float WalkOutMost = 60f;

			/// <summary>
			/// Whether the viking waits at the spot they leave from, when it tries a walk there that gave up again, in
			/// Time.time seconds, how long it waits before it does, in seconds, and how much further from the spot it can
			/// drift and still be there, in meters
			/// </summary>
			private bool there;
			private float walkAgainAt = -1f;
			private const float WalkRetry = 5f;
			private const float ThereSlack = 2f;

			/// <summary>
			/// How far the viking has got as it was last noted on it, whether it has enough of what it spends and any food
			/// for the quest, packed or eaten, or needs none, as of when that was last looked at, in Time.time seconds (see
			/// NoteProgress)
			/// </summary>
			private QuestMuster.PackState noted = QuestMuster.PackState.None;
			private bool hasSpend;
			private bool hasFood;
			private float progressAt = -1f;

			private Container chest;
			private bool suppliesDone;
			private int potionsWanted;
			private bool poisonMeadWanted;
			private bool staminaMeadWanted;
			private readonly HashSet<Container> searched = new HashSet<Container>();

			/// <summary>
			/// How many more of each thing it spends on the quest the viking wants, by prefab name, the chests it has
			/// searched for them, and whether it needs no more of them
			/// </summary>
			private readonly Dictionary<string, int> spendWanted = new Dictionary<string, int>();
			private readonly HashSet<Container> searchedForSpend = new HashSet<Container>();
			private bool spendDone;

			/// <summary>
			/// Whether the viking has the tool, needs none or goes without it
			/// </summary>
			private bool toolDone;

			/// <summary>
			/// Whether the viking has looked through the chests for what it spends and for the tool since it last started
			/// looking, and when it looks again for what it lacks, in Time.time seconds, or -1 before it's waiting to (see
			/// LookAgain)
			/// </summary>
			private bool spendLooked;
			private bool toolLooked;
			private float lookAgainAt = -1f;

			/// <summary>
			/// Whether the viking has its grappling hook ready, needs none or goes without it, and the repair of a worn one
			/// </summary>
			private bool hookDone;
			private readonly ToolRepair hookRepair;

			/// <summary>
			/// How long the viking waits before it looks through the chests again for what it lacks, in seconds
			/// </summary>
			private const float RetryPack = 10f;

			private bool announced;
			private float actAt = -1f;

			/// <summary>
			/// How long the viking holds a torch out on the quest, in seconds (see QuestGame.TorchSeconds), whether it has
			/// all the torches it takes, the torch it's crafting, and how long its torches burnt between them before it
			/// started on that one, so it stops when one it crafted didn't add to them
			/// </summary>
			private readonly float torchBurn;
			private bool torchDone;
			private TorchJob torchJob;
			private float torchLasted = -1f;

			/// <summary>
			/// For the viking who pulls the village's cart along (see MemberPlan.CartLoot), whether it still means to, and
			/// the cart as it pulls it
			/// </summary>
			private bool wantsCart;
			private CartPull cartPull;
			private ZDOID cartId;

			/// <summary>
			/// For a quest that sails from the village (see SailOff), the viking's GUID, the water's edge it goes down to,
			/// how many times its walk there gave up, the nearer launch it goes to instead once it has given up on that edge
			/// (see FindNearerLaunch), and for its first viking, whether it has swung its hammer to build the quest's new
			/// boats, when the swing lands, and whether they're built
			/// </summary>
			private readonly string self;
			private Vector3 seaEdge;
			private bool hasSeaEdge;
			private int seaEdgeFails;
			private NearerLaunch nearerLaunch;
			private bool swung;
			private float swingLands;
			private bool boatsBuilt;

			/// <summary>
			/// Whether the quest fights (see QuestLoot.Fights), so the viking packs its strongest food, how long it's gone,
			/// in seconds, and how many of each food it carries for the quest
			/// </summary>
			private readonly bool fights;
			private readonly float seconds;
			private readonly Dictionary<string, int> foodCarried = new Dictionary<string, int>();

			/// <summary>
			/// How many of each food the viking has taken from the chests for the quest, by prefab name, for the test log
			/// (see LogQuestPacked)
			/// </summary>
			private readonly Dictionary<string, int> foodPacked = new Dictionary<string, int>();

			/// <summary>
			/// How many more of each food the viking takes from the chests it hasn't searched yet (see PlanFood)
			/// </summary>
			private Dictionary<string, int> foodPicks = new Dictionary<string, int>();

			/// <summary>
			/// The quest as it was last read from the village, and when, in Time.time seconds, or -1 before it has been -
			/// reading it decodes every quest of the village (see Quest)
			/// </summary>
			private QuestRecord quest;
			private float questReadAt = -1f;

			/// <summary>
			/// How often the quest is read again from the village while the viking gets ready and heads out, in seconds
			/// </summary>
			private const float QuestReadInterval = 1f;

			/// <summary>
			/// Makes the job, working out what the viking takes along - the foods it would eat for as long as the quest is
			/// gone, up to QuestGame.FoodMax, or a PC or NPC Dvergr's three that heal most (see PlanFood), up to
			/// QuestGame.PotionMax potions, a poison resistance mead when it wants one and has none (see
			/// QuestFightGame.WantsPoisonMead), a stamina mead when it has none, what it spends there, like treasure to
			/// sell (see MemberPlan.Spend), less what it already carries for the quest, the tool unless it carries that
			/// already (see CarriesTool), and the torches it crafts when its own won't last the quest (see GetTorch) - and
			/// notes that it has started packing (see NoteProgress)
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="record">The quest</param>
			/// <param name="member">The viking's GUID</param>
			public QuestLeaveJob(VillageLife owner, QuestRecord record, string member) : base(owner)
			{
				questId = record.Id;
				questName = record.Kind + ((record.Item.Length > 0) ? " for " + record.Item : "");
				self = member;
				tool = record.ToolOf(member);
				leader = Leads(record);
				exit = record.Exit;
				wantsCart = (record.PlanOf(member).CartLoot.Count > 0);
				torchBurn = QuestGame.TorchSeconds(record);
				torchDone = (owner.QuestTorchesWanted(torchBurn) == 0);
				quest = record;
				questReadAt = Time.time;
				toolDone = (tool.Length == 0 || CarriesTool());
				hookDone = !record.HookOf(member);
				hookRepair = new ToolRepair(owner);
				seconds = Mathf.Max(0f, (record.Due - record.SetOutAt) / (float)NetTime.Ticks(1f));
				fights = QuestLoot.Fights(record.Kind);
				int potions = 0;
				foreach (ItemDrop.ItemData item in owner.humanoid.GetInventory().GetAllItems())
				{
					if (!IsCarriedFor(item, CarryQuest))
					{
						continue;
					}
					if (VikingFood.IsFood(item))
					{
						QuestSim.Add(foodCarried, item.m_dropPrefab.name, item.m_stack);
					}
					potions += (VikingMeads.IsMead(item) ? item.m_stack : 0);
				}
				potionsWanted = Mathf.Max(0, QuestGame.PotionMax - potions);
				poisonMeadWanted = (VikingMeads.PoisonMeadOf(owner.humanoid) == null && QuestFightGame.WantsPoisonMead(record.Kind, record.Members.Count, owner.humanoid));
				staminaMeadWanted = (VikingMeads.StaminaMeadOf(owner.humanoid) == null);
				PlanFood(owner.UsableChests().FindAll((Container candidate) => !owner.Avoided(candidate.m_nview.GetZDO().m_uid)));
				foreach (KeyValuePair<string, int> spend in record.PlanOf(member).Spend)
				{
					int carried = 0;
					foreach (ItemDrop.ItemData item in owner.humanoid.GetInventory().GetAllItems())
					{
						if (IsCarriedFor(item, CarryQuest) && item.m_dropPrefab != null && item.m_dropPrefab.name == spend.Key)
						{
							carried += item.m_stack;
						}
					}
					if (spend.Value > carried)
					{
						spendWanted[spend.Key] = spend.Value - carried;
					}
				}
				spendDone = HasAllSpend();
				suppliesDone = HasSupplies();
				NoteProgress();
			}

			/// <summary>
			/// Checks whether the viking is the first of the quest's vikings
			/// </summary>
			/// <param name="record">The quest</param>
			/// <returns>True when it is</returns>
			private bool Leads(QuestRecord record)
			{
				return(record.Members.Count > 0 && record.Members[0] == self);
			}

			/// <summary>
			/// Notes on the viking how far it has got with getting ready, when that has changed (see QuestMuster.PackState) -
			/// looking at what it carries every QuestReadInterval seconds
			/// </summary>
			private void NoteProgress()
			{
				if (progressAt < 0f || Time.time - progressAt >= QuestReadInterval)
				{
					progressAt = Time.time;
					hasSpend = !LacksSpend();
					// A PC or NPC Dvergr has the same health fed or not, and eats only to heal
					hasFood = (VikingCore.IsVillageDvergr(life.humanoid) || foodCarried.Count > 0 || life.body.Food.Eating().Count > 0);
				}
				QuestMuster.PackState state = QuestMuster.PackState.Started;
				state |= ((spendDone || hasSpend) ? QuestMuster.PackState.HasSpend : QuestMuster.PackState.None);
				state |= (toolDone ? QuestMuster.PackState.HasTool : QuestMuster.PackState.None);
				state |= (hasFood ? QuestMuster.PackState.HasFood : QuestMuster.PackState.None);
				state |= ((spendDone && toolDone && hookDone && suppliesDone && torchDone) ? QuestMuster.PackState.Packed : QuestMuster.PackState.None);
				state |= (there ? QuestMuster.PackState.There : QuestMuster.PackState.None);
				if (state != noted)
				{
					noted = state;
					life.nview.GetZDO().Set(QuestPackKey, QuestMuster.Encode(questId, state));
				}
			}

			/// <summary>
			/// Checks whether the viking has no food at all, packed or eaten, for a quest it can't go on without any - never
			/// for a PC or NPC Dvergr (see NoteProgress)
			/// </summary>
			/// <returns>True when it has none</returns>
			private bool LacksFood()
			{
				return(fights && !hasFood);
			}

			/// <summary>
			/// Has the job read the quest from the village again on its next tick
			/// </summary>
			public void ReadAgain()
			{
				questReadAt = -1f;
			}

			/// <summary>
			/// Checks whether the viking already carries the tool the quest has it take, as one that was interrupted after
			/// taking it does - carried for the quest, or an axe a Woodcutter keeps (see CityGear.KeepsAxe)
			/// </summary>
			/// <returns>True when it does</returns>
			private bool CarriesTool()
			{
				bool keepsAxe = CityGear.KeepsAxe(CityProfessions.OwnOf(life.nview.GetZDO()));
				return(life.humanoid.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => IsTool(item) && (IsCarriedFor(item, CarryQuest) || (keepsAxe && CityGear.Chops(item) && !VikingItems.IsCarried(item) && item.m_durability > 0f))));
			}

			/// <summary>
			/// Checks whether an item is the tool the quest has the viking take
			/// </summary>
			/// <param name="item">The item</param>
			/// <returns>True when it is</returns>
			private bool IsTool(ItemDrop.ItemData item)
			{
				return(item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == tool);
			}

			/// <summary>
			/// Checks whether the viking still wants more of something it spends on the quest
			/// </summary>
			/// <param name="name">The item's prefab name</param>
			/// <returns>How many more, or 0</returns>
			private int SpendLeft(string name)
			{
				return(spendWanted.TryGetValue(name, out int left) ? left : 0);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				string doing = "";
				if (!spendDone && !spendLooked)
				{
					doing = ", packing coins or treasure";
				}
				else if (!toolDone && !toolLooked)
				{
					doing = ", getting a " + tool;
				}
				else if (!hookDone)
				{
					doing = ", getting a grappling hook";
				}
				else if (!suppliesDone)
				{
					doing = ", packing food";
				}
				else if (!torchDone)
				{
					doing = ", crafting a torch";
				}
				else if (!spendDone || !toolDone || LacksFood())
				{
					doing = ", waiting for " + Lacks();
				}
				else if (there)
				{
					doing = ", waiting for the others";
				}
				return("Leaving on a quest (" + questName + ")" + doing);
			}

			/// <summary>
			/// Names what the viking still looks for in the chests, for the debug hover text and the log
			/// </summary>
			/// <returns>Its name, like "coins or treasure and a PickaxeIron"</returns>
			private string Lacks()
			{
				List<string> lacks = new List<string>();
				if (!spendDone)
				{
					lacks.Add("coins or treasure");
				}
				if (!toolDone)
				{
					lacks.Add("a " + tool);
				}
				if (LacksFood())
				{
					lacks.Add("food");
				}
				return(string.Join(" and ", lacks));
			}

			/// <summary>
			/// Checks whether the job has the viking heading out of the village
			/// </summary>
			/// <returns>True, as it's leaving</returns>
			public override bool Outing()
			{
				return(true);
			}

			/// <summary>
			/// Checks whether loot the viking carries goes somewhere other than the village's chests
			/// </summary>
			/// <param name="item">The loot</param>
			/// <returns>True, as it goes along on the quest</returns>
			public override bool TakesElsewhere(ItemDrop.ItemData item)
			{
				return(true);
			}

			/// <summary>
			/// Jogs around the village getting what it spends, the tool, food and a torch, in that order, has the first of the
			/// vikings say when they'll be back, then gets on board its boat (see SailOff), or jogs to the spot it leaves
			/// from, running once it's out of the village, waits there for the others (see WaitForOthers) and leaves with them
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has left, or it's not to leave on the quest now (see MayLeave)</returns>
			public override bool Tick(float dt)
			{
				QuestRecord record = Quest(false);
				if (!MayLeave(record))
				{
					return(true);
				}
				leader = Leads(record);
				if (record.Going)
				{
					StopTorch();
					if (WalkOut(dt, record))
					{
						return(false);
					}
					GoWithout();
					LeaveNow();
					return(true);
				}
				NoteProgress();
				if (!spendDone || !toolDone || !hookDone || !suppliesDone || !torchDone)
				{
					life.Hurry();
				}
				if (!spendDone && !spendLooked && !FetchSpend(dt))
				{
					return(false);
				}
				if (!toolDone && !toolLooked && !FetchTool(dt))
				{
					return(false);
				}
				if (!hookDone && !FetchHook(dt, record))
				{
					return(false);
				}
				if (!suppliesDone && !FetchSupplies(dt))
				{
					return(false);
				}
				if (!torchDone && !GetTorch(dt))
				{
					return(false);
				}
				if (!spendDone || !toolDone || LacksFood())
				{
					LookAgain();
					return(false);
				}
				if (leader && !announced)
				{
					announced = true;
					string line = QuestSpeech.NameTrader(QuestSpeech.Departure(record.Kind, VillageQuests.DuePhrase(record)), VillageQuests.TraderOf(life.village, record.Kind));
					VikingSpeech.Say(life.humanoid, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				if (!SailOff(dt, record))
				{
					WaitForOthers(dt, record);
				}
				return(false);
			}

			/// <summary>
			/// Checks whether the viking goes on foot though its quest sails from the village (see
			/// VillageLife.QuestWalkOutKey)
			/// </summary>
			/// <param name="record">The quest</param>
			/// <returns>True when it does</returns>
			private bool WalksOut(QuestRecord record)
			{
				return(record.BySea && life.nview.GetZDO().GetString(QuestWalkOutKey, "") == record.Id);
			}

			/// <summary>
			/// Walks a viking who goes on foot though its quest sails (see WalksOut) the rest of the way out of the village as
			/// the others leave, so one its boat let off after they left walks out like any other
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="record">The quest, its vikings leaving</param>
			/// <returns>True while it walks, and false once it's there, its walk gave up or it has walked for WalkOutMost
			/// seconds, or for any other viking</returns>
			private bool WalkOut(float dt, QuestRecord record)
			{
				goingSince = ((goingSince < 0f) ? Time.time : goingSince);
				float reach = QuestRules.WaitReach(record.Members.Count) + ThereSlack;
				if (!WalksOut(record) || Time.time - goingSince > WalkOutMost || Utils.DistanceXZ(exit, life.transform.position) <= reach)
				{
					return(false);
				}
				life.Hurry();
				bool done = life.Go(dt, exit, reach, false);
				life.moveFailed = false;
				return(!done);
			}

			/// <summary>
			/// Gets the quest - as it was last read, unless that was QuestReadInterval seconds ago or more, or it's wanted
			/// as it is now
			/// </summary>
			/// <param name="fresh">True to read it from the village now</param>
			/// <returns>The quest, or null when the village no longer has it</returns>
			private QuestRecord Quest(bool fresh)
			{
				if (fresh || questReadAt < 0f || Time.time - questReadAt >= QuestReadInterval)
				{
					quest = VillageQuests.Read(life.village, questId);
					questReadAt = Time.time;
				}
				return(quest);
			}

			/// <summary>
			/// Checks whether the viking is to leave on the quest now - the village still has it setting out with the viking
			/// on it, and no enemy holds them at home (see QuestRecord.Leaves)
			/// </summary>
			/// <param name="record">The quest, or null when the village no longer has it</param>
			/// <returns>True when it is</returns>
			private bool MayLeave(QuestRecord record)
			{
				return(record != null && record.Leaves && record.Members.Contains(self));
			}

			/// <summary>
			/// Takes the viking out of the world on the quest as it is now, unless it's not to leave on it now (see
			/// MayLeave)
			/// </summary>
			private void LeaveNow()
			{
				QuestRecord record = Quest(true);
				if (MayLeave(record))
				{
					life.LeaveOnQuest(record);
				}
			}

			/// <summary>
			/// Jogs to the spot the quest's vikings leave from, pulling the village's cart when it means to, and stands there
			/// for the others - trying again WalkRetry seconds after a walk there gave up
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="record">The quest</param>
			private void WaitForOthers(float dt, QuestRecord record)
			{
				if (wantsCart && PullCartOut(dt))
				{
					return;
				}
				float reach = QuestRules.WaitReach(record.Members.Count);
				there = (Utils.DistanceXZ(exit, life.transform.position) <= (there ? reach + ThereSlack : reach));
				if (there)
				{
					StandBy();
					return;
				}
				if (Time.time < walkAgainAt)
				{
					life.ai.StopMoving();
					life.mover = "stuck on its way to leave on a quest";
					return;
				}
				life.Hurry();
				life.Go(dt, exit, reach, false);
				if (life.moveFailed)
				{
					life.moveFailed = false;
					walkAgainAt = Time.time + WalkRetry;
				}
			}

			/// <summary>
			/// Has the viking stand where it is while it waits for the others
			/// </summary>
			private void StandBy()
			{
				life.ai.StopMoving();
				life.mover = "waiting for the others to leave on a quest";
			}

			/// <summary>
			/// Pulls the village's cart out to the spot the quest's vikings leave from, and stands there with it hooked up
			/// for the others - or, when the cart isn't in the village or the viking can't get it there, goes without it. One
			/// it let go of in a city's gateway on the way out, as for a fight, is hooked up again there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True while it pulls the cart out or waits there with it, and false once it goes without it</returns>
			private bool PullCartOut(float dt)
			{
				if (cartPull == null)
				{
					VillageCarts.Status status = VillageCarts.Of(life.village);
					if (status.Cart == null || !VillageCarts.Inside(life.village, status.Cart.transform.position) || !Claim(status.Id))
					{
						wantsCart = false;
						return(false);
					}
					cartId = status.Id;
					cartPull = new CartPull(life, status.Cart);
					life.questCart = status.Cart;
				}
				there = (there && cartPull.Hitched() && Utils.DistanceXZ(exit, life.transform.position) <= ExitReach + ThereSlack);
				if (there)
				{
					StandBy();
					return(true);
				}
				if (!cartPull.Tick(dt, exit, ExitReach))
				{
					return(true);
				}
				if (cartPull.Failed)
				{
					DropCart();
					life.moveFailed = false;
					wantsCart = false;
					return(false);
				}
				there = true;
				return(true);
			}

			/// <summary>
			/// Lets go of the village's cart, unhooking it where it stands
			/// </summary>
			private void DropCart()
			{
				if (cartPull != null)
				{
					cartPull.Release();
					cartPull = null;
				}
				life.questCart = null;
				if (!cartId.IsNone())
				{
					Release(cartId);
				}
			}

			/// <summary>
			/// Crafts torches one at a time until the viking's own will burn as long as it holds one out on the quest (see
			/// QuestTorchShort) - only from wood it carries or the chests hold, like one crafted at night, and going with
			/// what it has once it can't craft another, or one it crafted didn't make them last longer
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has the torches or goes without them</returns>
			private bool GetTorch(float dt)
			{
				if (torchJob == null)
				{
					float lasts = QuestGame.TorchesLast(life.humanoid);
					if (!life.QuestTorchShort(torchBurn) || (torchLasted >= 0f && lasts <= torchLasted))
					{
						torchDone = true;
						return(true);
					}
					ArrowPlan plan = life.PlanCraft(TorchPrefab, out string _);
					if (plan == null || life.VillageWood() < plan.Wood)
					{
						torchDone = true;
						return(true);
					}
					torchLasted = lasts;
					torchJob = new TorchJob(life, plan, false, torchBurn);
				}
				if (!torchJob.Tick(dt))
				{
					return(false);
				}
				StopTorch();
				return(false);
			}

			/// <summary>
			/// Stops crafting a torch, letting go of what the viking carried for it, and clearing a walk to the station
			/// given up, as ending a job does (see StopJob), so its walk out of the village isn't taken for failed
			/// </summary>
			private void StopTorch()
			{
				if (torchJob != null)
				{
					torchJob.End();
					torchJob = null;
					life.moveFailed = false;
				}
			}

			/// <summary>
			/// Lets go of the village's cart, stops crafting a torch or repairing its hook and notes that the viking isn't
			/// waiting at the spot they leave from, when it stops before leaving
			/// </summary>
			public override void End()
			{
				if (there && life.nview != null && life.nview.IsValid() && life.nview.IsOwner())
				{
					// What it carries isn't looked at again, as the village may no longer have the quest
					there = false;
					progressAt = Time.time;
					NoteProgress();
				}
				DropCart();
				StopTorch();
				hookRepair.Release();
			}

			/// <summary>
			/// Sets off on a quest that sails from the village - walking down to the water's edge where the quest sets sail,
			/// the quest's first viking swinging its hammer there once to build the new boats it needs (see
			/// VillageQuests.PlanBoats), and once its own boat is there, getting on board (see StartQuestBoarding), from
			/// which its crossing takes over, waiting there for the others (see VikingBoat.UpdateQuestLaunch) until it sails
			/// off on the quest (see SailOffOnQuest)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="record">The quest</param>
			/// <returns>True while it's setting off by sea, and false when it sails in no boat and walks out instead, as it
			/// does once its boat let it off by the village (see WalksOut) or it can't get down to the water (see
			/// WalkOutWithoutWater)</returns>
			private bool SailOff(float dt, QuestRecord record)
			{
				if (record.BoatOf(self) < 0 || WalksOut(record))
				{
					return(false);
				}
				there = false;
				string group = record.BoatGroup;
				bool unbuilt = record.Boats.Exists((QuestBoat boat) => !boat.Owned && boat.Crew.Count > 0 && VikingBoat.FindFor(group, boat.Crew[0], out int _) == null);
				VikingBoat mine = VikingBoat.FindFor(group, self, out int seat);
				if (mine != null && !(leader && unbuilt && !boatsBuilt))
				{
					// What it has packed isn't noted again once its crossing takes over
					NoteProgress();
					life.StartQuestBoarding(mine, seat, record);
					return(true);
				}
				if (!hasSeaEdge)
				{
					seaEdge = WaterEdge(record.Sea.Points[0], record.Sea.Points[1]);
					hasSeaEdge = true;
				}
				if (Utils.DistanceXZ(seaEdge, life.transform.position) > BuildReach)
				{
					life.mover = "walking down to the water to sail on a quest";
					life.Hurry();
					if (!life.Go(dt, seaEdge, BuildReach / 2f, false))
					{
						return(true);
					}
					// A walk that gave up left it short of the water, so it tries again, then a nearer launch, and then walks
					// out instead
					if (life.moveFailed)
					{
						life.moveFailed = false;
						seaEdgeFails++;
						if (seaEdgeFails < SeaEdgeTries || LaunchNearer(record))
						{
							return(true);
						}
						WalkOutWithoutWater(record, unbuilt);
						return(false);
					}
					seaEdge = life.transform.position;
				}
				life.Face(record.Sea.Points[1]);
				if (!leader || !unbuilt || boatsBuilt)
				{
					life.mover = "waiting at the water for its boat";
					return(true);
				}
				life.mover = "building the quest's boats";
				life.HoldHammer(true);
				if (!swung)
				{
					swung = true;
					VikingPoses.Swing(life.humanoid);
					swingLands = Time.time + BuildSwingGap;
					return(true);
				}
				if (Time.time < swingLands)
				{
					return(true);
				}
				life.HoldHammer(false);
				boatsBuilt = true;
				BuildQuestBoats(record);
				return(true);
			}

			/// <summary>
			/// How many times a viking's walk down to the water where its quest sets sail can give up before it looks for a
			/// nearer launch (see LaunchNearer), and its walk to that one before it walks out on the quest instead (see
			/// WalkOutWithoutWater)
			/// </summary>
			private const int SeaEdgeTries = 3;

			/// <summary>
			/// Has the viking make for a nearer launch once it has given up on getting to the water's edge where its quest
			/// sets sail (see FindNearerLaunch) - once a quest, so a launch it can't get to either isn't looked for again
			/// </summary>
			/// <param name="record">The quest</param>
			/// <returns>False when there's none, or it was on its way to one already</returns>
			private bool LaunchNearer(QuestRecord record)
			{
				if (nearerLaunch != null)
				{
					return(false);
				}
				string group = record.BoatGroup;
				List<string> prefabs = new List<string>();
				foreach (QuestBoat plan in record.Boats)
				{
					if (!plan.Owned && plan.Crew.Count > 0 && VikingBoat.FindFor(group, plan.Crew[0], out int _) == null)
					{
						prefabs.Add(plan.Prefab);
					}
				}
				nearerLaunch = life.FindNearerLaunch(seaEdge, record.Sea, prefabs);
				if (nearerLaunch == null)
				{
					return(false);
				}
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Quest: " + TestLog.Name(life.humanoid) + " can't get to the water at " + Coords.Of(seaEdge) + " to sail on " + record.Kind + ", so it sets sail from " + Coords.Of(nearerLaunch.Stand) + " instead, with the first boat at " + Coords.Of(nearerLaunch.Spots[0]) + " making for " + Coords.Of(record.Sea.Points[nearerLaunch.Joins[0]]));
				}
				TestLog.Count("Quests", record.Kind + " set sail from a nearer launch");
				seaEdge = nearerLaunch.Stand;
				seaEdgeFails = 0;
				return(true);
			}

			/// <summary>
			/// Sends the viking out on its quest on foot when it can't get down to the water where the quest sets sail, the
			/// way a crew whose boat got stuck by the village walks out (see VillageLife.QuestWalkOutKey) - and when it's the
			/// one who builds the quest's new boats and they aren't built yet, their crews too, since they never will be
			/// (see WalkOutWithoutBoats)
			/// </summary>
			/// <param name="record">The quest</param>
			/// <param name="unbuilt">Whether any of the quest's new boats isn't built yet</param>
			private void WalkOutWithoutWater(QuestRecord record, bool unbuilt)
			{
				life.nview.GetZDO().Set(QuestWalkOutKey, record.Id);
				List<string> crews = ((leader && unbuilt && !boatsBuilt) ? WalkOutWithoutBoats(record) : new List<string>());
				Plugin.Log.LogInfo("Quest: " + life.LogName() + " found no way down to the water at " + Coords.Of(seaEdge) + " to sail on " + record.Kind + " after " + SeaEdgeTries + " tries, so it walks out instead" + ((crews.Count > 0) ? ", with the crews of the new boats it never built - " + string.Join(", ", crews) : ""));
				TestLog.Count("Quests", record.Kind + " walked out with no way down to the water");
			}

			/// <summary>
			/// Builds the new boats a quest sails in from the village, side by side out from the water's edge the viking
			/// stands at, or where its nearer launch has them (see LaunchNearer) - each with its crew and the quest's road
			/// across the sea
			/// </summary>
			/// <param name="record">The quest</param>
			private void BuildQuestBoats(QuestRecord record)
			{
				Vector3 launch = ((nearerLaunch != null) ? nearerLaunch.Spots[0] : Vector3.zero);
				if (nearerLaunch == null && !FindLaunchToward(life.transform.position, record.Sea.Points[1], out launch))
				{
					List<string> walking = WalkOutWithoutBoats(record);
					Plugin.Log.LogInfo("Quest: " + record.Kind + " found no water deep enough for a boat by " + Coords.Of(life.transform.position) + ", so its vikings walk out instead - " + ((walking.Count > 0) ? string.Join(", ", walking) : "none of them run here"));
					TestLog.Count("Quests", record.Kind + " walked out with no water for its boats");
					return;
				}
				Vector3 facing = record.Sea.Points[1] - launch;
				facing.y = 0f;
				Vector3 side = Vector3.Cross(Vector3.up, (facing.sqrMagnitude > 0.01f) ? facing.normalized : life.transform.forward);
				Vector3 land = record.Sea.Points[record.Sea.Count - 1];
				string group = record.BoatGroup;
				int placed = 0;
				for (int i = 0; i < record.Boats.Count; i++)
				{
					QuestBoat plan = record.Boats[i];
					if (plan.Owned || plan.Crew.Count == 0 || VikingBoat.FindFor(group, plan.Crew[0], out int _) != null)
					{
						continue;
					}
					GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(plan.Prefab) : null);
					if (prefab == null)
					{
						continue;
					}
					Vector3 spot = launch + side * BoatRules.BesideLaunch(placed, BoatSpacing);
					int join = 1;
					if (nearerLaunch != null && placed < nearerLaunch.Spots.Count)
					{
						spot = nearerLaunch.Spots[placed];
						join = nearerLaunch.Joins[placed];
						facing = record.Sea.Points[join] - spot;
					}
					TravelRoad route = BoatRules.QuestRoute(spot, record.Sea, join);
					VikingBoat boat = VikingBoat.Build(prefab, spot, facing, group, i, plan.Crew, route, land, 0, 0);
					if (boat != null)
					{
						boat.MarkQuest(record.Id, false, false, life.village.Farm);
						boat.SetHome(plan.Home, plan.HomeFacing);
						placed++;
					}
				}
				Plugin.Log.LogInfo(life.LogName() + " built " + placed + " boats for the quest " + record.Kind + " at " + Coords.Of(launch));
				TestLog.Count("Boats", "built for a quest", placed);
			}

			/// <summary>
			/// Sends the crews of a quest's new boats out on foot, the way a crew whose boat got stuck by the village walks
			/// out (see VillageLife.QuestWalkOutKey), when there's no water deep enough by the village to build the boats in
			/// - those of them run on this client, while the crews of the village's own boats still sail
			/// </summary>
			/// <param name="record">The quest</param>
			/// <returns>The names of those sent, for the log</returns>
			private List<string> WalkOutWithoutBoats(QuestRecord record)
			{
				string group = record.BoatGroup;
				HashSet<string> crews = new HashSet<string>();
				foreach (QuestBoat plan in record.Boats)
				{
					if (!plan.Owned && plan.Crew.Count > 0 && VikingBoat.FindFor(group, plan.Crew[0], out int _) == null)
					{
						crews.UnionWith(plan.Crew);
					}
				}
				List<string> walking = new List<string>();
				foreach (VillageLife other in All)
				{
					if (other == null || !other.active || other.village != life.village || other.nview == null || !other.nview.IsValid() || !other.nview.IsOwner())
					{
						continue;
					}
					ZDO zdo = other.nview.GetZDO();
					if (crews.Contains(VikingIdentity.Get(zdo)))
					{
						zdo.Set(QuestWalkOutKey, record.Id);
						walking.Add(TestLog.Name(other.humanoid));
					}
				}
				return(walking);
			}

			/// <summary>
			/// Waits to look through the chests again for what the viking can't leave without while it lacks any, RetryPack
			/// seconds at a time, as others may bring them home - until the village has them go or calls the quest off
			/// </summary>
			private void LookAgain()
			{
				there = false;
				life.ai.StopMoving();
				life.mover = "waiting to look through the chests again for a quest";
				if (lookAgainAt < 0f)
				{
					lookAgainAt = Time.time + RetryPack;
				}
				else if (Time.time >= lookAgainAt)
				{
					lookAgainAt = -1f;
					spendLooked = false;
					toolLooked = false;
					searchedForSpend.Clear();
					if (LacksFood())
					{
						suppliesDone = false;
						searched.Clear();
					}
				}
			}

			/// <summary>
			/// Has the viking stop looking for what it spends and the tool, writing what it goes without to the log during a
			/// test run
			/// </summary>
			private void GoWithout()
			{
				// One with enough to trade isn't short, though it hasn't all it was to take
				spendDone = (spendDone || !LacksSpend());
				if (!spendDone || !toolDone)
				{
					if (TestLog.On)
					{
						Plugin.Log.LogInfo("Quest: " + life.LogName() + " goes without " + Lacks() + " on quest " + questId + " (" + questName + ")");
					}
					TestLog.Count("Quests", "vikings going without coins or treasure to spend", (!spendDone ? 1 : 0));
					TestLog.Count("Quests", "vikings going without their tool", (!toolDone ? 1 : 0));
				}
				spendDone = true;
				toolDone = true;
			}

			/// <summary>
			/// Checks whether the viking carries too little of what it spends on the quest (see QuestGame.LacksSpend)
			/// </summary>
			/// <returns>True when it does</returns>
			private bool LacksSpend()
			{
				QuestRecord record = Quest(false);
				return(QuestGame.LacksSpend(record, record.PlanOf(self), life.humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryQuest) && item.m_dropPrefab != null)));
			}

			/// <summary>
			/// Walks to the nearest chest it hasn't looked in yet holding something it spends on the quest, and takes all it
			/// wants of it - done once it has it all, or no chest holds any more and it has enough (see LacksSpend)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done, or has looked through the chests</returns>
			private bool FetchSpend(float dt)
			{
				long start;
				if (chest == null || !life.Usable(chest))
				{
					start = PerfLog.Start();
					chest = NearestHolding(Unsearched(searchedForSpend), Spends);
					PerfLog.End(PerfLog.LifeGroup, "leaving on a quest: picking a chest", start);
					actAt = -1f;
					if (chest == null)
					{
						spendLooked = true;
						spendDone = !LacksSpend();
						return(true);
					}
				}
				if (!ReachChest(dt))
				{
					return(false);
				}
				start = PerfLog.Start();
				searchedForSpend.Add(chest);
				if (life.OpenChest(chest))
				{
					Inventory store = chest.GetInventory();
					foreach (ItemDrop.ItemData item in store.m_inventory.FindAll(Spends))
					{
						string name = PrefabNames.Of(item.m_dropPrefab);
						int took = life.Carry(item, Mathf.Min(SpendLeft(name), item.m_stack), CarryQuest);
						if (took > 0)
						{
							store.RemoveItem(item, took);
							spendWanted[name] = SpendLeft(name) - took;
						}
					}
				}
				chest = null;
				spendDone = HasAllSpend();
				PerfLog.End(PerfLog.LifeGroup, "leaving on a quest: taking from a chest", start);
				return(spendDone);
			}

			/// <summary>
			/// Checks whether the viking has all it was to take to spend on the quest
			/// </summary>
			/// <returns>True when it has</returns>
			private bool HasAllSpend()
			{
				foreach (int left in spendWanted.Values)
				{
					if (left > 0)
					{
						return(false);
					}
				}
				return(true);
			}

			/// <summary>
			/// Checks whether an item in a chest is something the viking still wants to take to spend on the quest
			/// </summary>
			/// <param name="item">The item</param>
			/// <returns>True when it is</returns>
			private bool Spends(ItemDrop.ItemData item)
			{
				return(item != null && item.m_dropPrefab != null && !VikingItems.IsCarried(item) && SpendLeft(PrefabNames.Of(item.m_dropPrefab)) > 0);
			}

			/// <summary>
			/// Lists the village's chests the viking can use and get to that it hasn't searched yet
			/// </summary>
			/// <param name="done">The chests it has searched</param>
			/// <returns>The chests</returns>
			private List<Container> Unsearched(HashSet<Container> done)
			{
				return(life.UsableChests().FindAll((Container candidate) => !done.Contains(candidate) && !life.Avoided(candidate.m_nview.GetZDO().m_uid)));
			}

			/// <summary>
			/// Finds the nearest of some chests holding something the viking wants
			/// </summary>
			/// <param name="chests">The chests</param>
			/// <param name="wanted">Which items it wants</param>
			/// <returns>The chest, or null when none holds any</returns>
			private Container NearestHolding(List<Container> chests, System.Predicate<ItemDrop.ItemData> wanted)
			{
				return(life.Nearest(chests.FindAll((Container candidate) => candidate.GetInventory().GetAllItems().Exists(wanted))));
			}

			/// <summary>
			/// Walks to the nearest chest holding the tool and takes it, to carry on the quest, or for a Woodcutter's axe to
			/// keep. One with no room for it tries again (see LookAgain)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has the tool or has to try again</returns>
			private bool FetchTool(float dt)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithTool(tool);
					actAt = -1f;
					if (chest == null)
					{
						toolLooked = true;
						return(true);
					}
				}
				if (!ReachChest(dt))
				{
					return(false);
				}
				ItemDrop.ItemData got = life.TakeTool(chest, IsTool);
				if (got == null && ToolsIn(chest, IsTool, out int _) == 0)
				{
					// Someone else took it first, so another chest is tried
					chest = null;
					return(false);
				}
				// A Woodcutter keeps the axe as their own from then on (see CityGear.KeepsAxe)
				if (got != null && !(CityGear.Chops(got) && CityGear.KeepsAxe(CityProfessions.OwnOf(life.nview.GetZDO()))))
				{
					got.m_customData[VikingItems.CarryKey] = CarryQuest;
					life.humanoid.GetInventory().Changed();
				}
				chest = null;
				toolLooked = true;
				toolDone = (got != null);
				return(true);
			}

			/// <summary>
			/// Walks to the nearest chest holding a grappling hook and takes it to carry on the quest, then repairs it when
			/// the trip would wear it out - going without one when no chest has any left, or it has no room for it, so it
			/// never holds the others up
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="record">The quest</param>
			/// <returns>True once it's done with the hook</returns>
			private bool FetchHook(float dt, QuestRecord record)
			{
				System.Predicate<ItemDrop.ItemData> wanted = (ItemDrop.ItemData item) => VikingGear.IsHook(item) && !VikingItems.IsCarried(item);
				ItemDrop.ItemData hook = life.humanoid.GetInventory().GetAllItems().Find(VikingGear.IsHook);
				if (hook != null)
				{
					// Taken for the quest, or still carried from the last one
					if (VikingItems.IsCarried(hook) && !IsCarriedFor(hook, CarryQuest))
					{
						hook.m_customData[VikingItems.CarryKey] = CarryQuest;
						life.humanoid.GetInventory().Changed();
					}
					bool gaveUp = false;
					hookDone = (!RepairsBeforeSwing(hook.m_shared.m_useDurability, hook.m_durability, hook.GetMaxDurability(), HookWear(hook, record)) || hook.m_durability >= hook.GetMaxDurability() || hookRepair.Tick(dt, hook, out gaveUp) || gaveUp);
					return(hookDone);
				}
				if (chest == null || !life.Usable(chest))
				{
					chest = NearestHolding(life.UsableChests().FindAll((Container candidate) => !life.Avoided(candidate.m_nview.GetZDO().m_uid)), wanted);
					actAt = -1f;
					if (chest == null)
					{
						TestLog.Count("Quests", "vikings going without their grappling hook");
						hookDone = true;
						return(true);
					}
				}
				if (!ReachChest(dt))
				{
					return(false);
				}
				ItemDrop.ItemData got = life.TakeTool(chest, wanted);
				// Someone else took the last of them first, so another chest is tried
				bool taken = (got == null && ToolsIn(chest, wanted, out int _) == 0);
				chest = null;
				if (got != null)
				{
					got.m_customData[VikingItems.CarryKey] = CarryQuest;
					life.humanoid.GetInventory().Changed();
				}
				else if (!taken)
				{
					TestLog.Count("Quests", "vikings going without their grappling hook");
					hookDone = true;
				}
				return(hookDone);
			}

			/// <summary>
			/// Walks to the nearest chest it hasn't looked in yet holding food or a mead it still wants, and takes what it
			/// wants of them - of food the foods it picked (see PlanFood), and no more than half of each stack, so the
			/// village keeps some - going with what it has once no chest holds any more
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has packed</returns>
			private bool FetchSupplies(float dt)
			{
				long start;
				if (chest == null || !life.Usable(chest))
				{
					start = PerfLog.Start();
					List<Container> left = Unsearched(searched);
					PlanFood(left);
					start = PerfLog.Next(PerfLog.LifeGroup, "leaving on a quest: planning the food", start);
					chest = life.Nearest(left.FindAll((Container candidate) => candidate.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => WantedFrom(candidate, item))));
					start = PerfLog.Next(PerfLog.LifeGroup, "leaving on a quest: picking a chest", start);
					actAt = -1f;
					if (chest == null)
					{
						suppliesDone = true;
						life.LogQuestPacked(questId, foodPacked);
						PerfLog.End(PerfLog.LifeGroup, "leaving on a quest: logging what it packed", start);
						return(true);
					}
				}
				if (!ReachChest(dt))
				{
					return(false);
				}
				start = PerfLog.Start();
				searched.Add(chest);
				if (life.OpenChest(chest))
				{
					Inventory store = chest.GetInventory();
					foreach (ItemDrop.ItemData item in store.m_inventory.FindAll((ItemDrop.ItemData item) => WantedFrom(chest, item)))
					{
						string name = item.m_dropPrefab.name;
						bool food = VikingFood.IsFood(item);
						bool poisonMead = (!food && VikingMeads.GuardsPoison(item));
						bool staminaMead = (!food && !poisonMead && VikingMeads.IsStaminaMead(item));
						int potionsLeft = (poisonMead ? (poisonMeadWanted ? 1 : 0) : (staminaMead ? (staminaMeadWanted ? 1 : 0) : potionsWanted));
						int wanted = Mathf.Min((food ? FoodPicked(name) : potionsLeft), Mathf.Max(1, item.m_stack / 2));
						int took = life.Carry(item, wanted, CarryQuest);
						if (took <= 0)
						{
							continue;
						}
						store.RemoveItem(item, took);
						if (food)
						{
							foodPicks[name] = FoodPicked(name) - took;
							QuestSim.Add(foodCarried, name, took);
							QuestSim.Add(foodPacked, name, took);
							FoodLedger.Out(life.village, "packed for quests", item, took);
							if (life.IsDvergr())
							{
								TestLog.Count("Dvergr foods", "packed for quests", took);
							}
						}
						else if (poisonMead)
						{
							poisonMeadWanted = false;
						}
						else if (staminaMead)
						{
							staminaMeadWanted = false;
						}
						else
						{
							potionsWanted -= took;
						}
					}
				}
				chest = null;
				suppliesDone = HasSupplies();
				start = PerfLog.Next(PerfLog.LifeGroup, "leaving on a quest: taking from a chest", start);
				if (suppliesDone)
				{
					life.LogQuestPacked(questId, foodPacked);
					PerfLog.End(PerfLog.LifeGroup, "leaving on a quest: logging what it packed", start);
				}
				return(suppliesDone);
			}

			/// <summary>
			/// Checks whether the viking has all the food and meads it wants to take along
			/// </summary>
			/// <returns>True when it has</returns>
			private bool HasSupplies()
			{
				return(FoodLeft() == 0 && potionsWanted <= 0 && !poisonMeadWanted && !staminaMeadWanted);
			}

			/// <summary>
			/// Checks whether an item in a chest is food or a mead the viking still wants to take along (see Wanted), and not
			/// food it leaves there (see LeavesInChest and LeavesStockpile)
			/// </summary>
			/// <param name="from">The chest</param>
			/// <param name="item">The item</param>
			/// <returns>True when it is</returns>
			private bool WantedFrom(Container from, ItemDrop.ItemData item)
			{
				return(Wanted(item) && !(VikingFood.IsFood(item) && (life.LeavesInChest(from, item) || life.LeavesStockpile(from, item))));
			}

			/// <summary>
			/// Checks whether an item in a chest is food or a mead the viking still wants to take along
			/// </summary>
			/// <param name="item">The item</param>
			/// <returns>True when it is</returns>
			private bool Wanted(ItemDrop.ItemData item)
			{
				if (item == null || item.m_dropPrefab == null || VikingItems.IsCarried(item))
				{
					return(false);
				}
				string name = PrefabNames.Of(item.m_dropPrefab);
				return((VikingFood.IsFood(item) && FoodPicked(name) > 0) || (potionsWanted > 0 && VikingMeads.IsMead(item)) || (poisonMeadWanted && VikingMeads.GuardsPoison(item)) || (staminaMeadWanted && VikingMeads.IsStaminaMead(item)));
			}

			/// <summary>
			/// Picks the foods the viking takes from chests it hasn't searched yet - what it would eat for as long as the
			/// quest is gone of those and what it already carries for it, half of each stack in the chests at most, in the
			/// order it wants them for the quest (see QuestSim.Rank), the strongest for a fight or in a city low on food (see
			/// StrongestFirst), and otherwise the weakest that still does it good, going on with what it has eaten already,
			/// up to QuestGame.FoodMax (see QuestSim.Pack). A city viking takes only the foods of its diet (see
			/// CityFood.InDiet), and out of a fight, one on the PC vikings' diet the Dvergr foods first (see
			/// DvergrFoodsFirst), leaving the honey, berries and mushrooms its chests keep for the Brewery and the Bakery, and
			/// what the feasts are made from (see LeavesInChest). A PC or NPC Dvergr, who eats only to heal, takes one each of
			/// the three foods that heal most (see QuestSim.PackHealing), a harbor's only the food kept for its wounds (see
			/// CityFood.HealsDvergr) past what the harbor stockpiles (see LeavesStockpile). A mage takes what its diet is short
			/// of first (see MageDiet), and the others leave the eitr food to the village's mages (see LeavesForMages)
			/// </summary>
			/// <param name="chests">The chests it hasn't searched yet</param>
			private void PlanFood(List<Container> chests)
			{
				List<ItemDrop.ItemData> stacks = life.humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryQuest));
				bool city = (life.village != null && life.village.IsCity());
				bool npc = life.NPCDiet();
				bool mage = life.EatsAsMage();
				bool healsOnly = (life.IsDvergr() && CityKind.BaseOf(life.village).HasDvergr);
				CityFood.Diet diet = CityFood.DietOf(life.village);
				foreach (Container candidate in chests)
				{
					stacks.AddRange(candidate.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => item.m_dropPrefab != null && !VikingItems.IsCarried(item) && !life.LeavesForMages(item) && !life.LeavesInChest(candidate, item) && !life.LeavesStockpile(candidate, item) && (!city || healsOnly || !VikingFood.IsFood(item) || CityFood.InDiet(PrefabNames.Of(item.m_dropPrefab), npc, diet) || (mage && VikingFood.IsEitrFood(item)))));
				}
				List<QuestFood> foods = QuestGame.FoodsOf(stacks, (ItemDrop.ItemData item) => (IsCarriedFor(item, CarryQuest) ? item.m_stack : Mathf.Max(1, item.m_stack / 2)));
				if (life.IsDvergr())
				{
					QuestSim.RankHealing(foods);
					foodPicks = QuestSim.PackHealing(foods, foodCarried);
					return;
				}
				QuestSim.Rank(foods, fights, life.DvergrFoodsFirst(), mage, life.StrongestFirst());
				foodPicks = QuestSim.Pack(life.body.Food.Eating(), foods, seconds, QuestGame.FoodMax, foodCarried, mage);
			}

			/// <summary>
			/// Counts how many more foods the viking takes (see PlanFood)
			/// </summary>
			/// <returns>How many</returns>
			private int FoodLeft()
			{
				int left = 0;
				foreach (int picked in foodPicks.Values)
				{
					left += Mathf.Max(0, picked);
				}
				return(left);
			}

			/// <summary>
			/// Gets how many more of a food the viking takes (see PlanFood)
			/// </summary>
			/// <param name="name">The food's prefab name</param>
			/// <returns>How many, or 0</returns>
			private int FoodPicked(string name)
			{
				return(foodPicks.TryGetValue(name, out int picked) ? Mathf.Max(0, picked) : 0);
			}

			/// <summary>
			/// Walks to the chest and reaches into it, the way a player opens one - leaving a chest it can't get to alone
			/// for a while
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has reached into it</returns>
			private bool ReachChest(float dt)
			{
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						chest = null;
					}
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				return(true);
			}
		}
	}
}
