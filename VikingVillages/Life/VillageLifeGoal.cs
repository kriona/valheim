using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The one thing a village is working toward at a time - what a missing piece takes to build back when it isn't at
	/// hand, a butcher knife when it's short of the one it keeps, a farm tool for a city's Farmhouses when it's short of
	/// one (see CityTools), or else the next step up for the PC viking with the
	/// weakest gear - and the next thing the village does toward it (see ResourcePlanner), which is what sends its
	/// vikings to smelt and on quests
	/// </summary>
	/// <remarks>
	/// The client that runs a village picks its goal every GoalInterval seconds and notes it on the village's ZDO, so it
	/// carries on from where it was when another client takes the village over. A goal is kept until no viking would
	/// take it up any more - one of them crafted or upgraded it - or it can't be got, or it's an upgrade or a lining with
	/// everything it takes at hand, which is left to its owner (see PlanGoal). Only the last link of the
	/// chain toward it is worked out, each time it's looked at again, so once that link is done, the next comes up
	/// </remarks>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a village's ZDO, the prefab name of the piece it's working toward, or "", the quality it's to be at - 1 for a
		/// new piece, more for an upgrade - and the next thing it does toward it, as said for the debug display
		/// </summary>
		public static readonly int GoalKey = "kriona.VikingVillages.villageGoal".GetStableHashCode();
		public static readonly int GoalQualityKey = "kriona.VikingVillages.villageGoalQuality".GetStableHashCode();
		public static readonly int GoalStepKey = "kriona.VikingVillages.villageGoalStep".GetStableHashCode();

		/// <summary>
		/// On a village's ZDO, the upgrades and linings it left to their owners when it picked its goal, everything they
		/// take being at hand (see PlanGoal), each named by GoalHoldKey with PassedSeparator between them
		/// </summary>
		public static readonly int GoalPassedKey = "kriona.VikingVillages.villageGoalPassed".GetStableHashCode();
		private const char PassedSeparator = ';';

		/// <summary>
		/// On a village's ZDO, what its missing pieces with everything they take at hand take besides their wood, set aside
		/// for them until they're built back (see PlanRebuild), as WriteAside writes it
		/// </summary>
		public static readonly int GoalAsideKey = "kriona.VikingVillages.villageGoalAside".GetStableHashCode();

		/// <summary>
		/// Put in front of a weapon's prefab name for the goal of lining it with silver, with Zombie Apocalypse
		/// </summary>
		internal const string LiningGoalPrefix = "line:";

		/// <summary>
		/// Put in front of a piece's prefab name for the goal of getting what it takes to build back besides its wood
		/// (see RebuildStep)
		/// </summary>
		internal const string BuildGoalPrefix = "build:";

		/// <summary>
		/// Put in front of a farm tool's prefab name for a city's goal of making one more for its Farmhouses (see
		/// CityToolStep)
		/// </summary>
		internal const string ToolGoalPrefix = "tool:";

		/// <summary>
		/// Seconds between the looks at each village's goal this client runs
		/// </summary>
		private const float GoalInterval = 60f;

		/// <summary>
		/// When this client next looks at the goal of each village it runs, by the village's ZDO, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextGoalLook = new Dictionary<ZDOID, float>();

		/// <summary>
		/// A piece a viking could work toward - the item, the quality it would be at, and what it takes, each item's
		/// prefab name and how many
		/// </summary>
		internal class GoalCandidate
		{
			public string Prefab;
			public int Quality;
			public List<KeyValuePair<string, int>> Needs = new List<KeyValuePair<string, int>>();
		}

		/// <summary>
		/// Looks at the goal of each village this client runs, every GoalInterval seconds, once the vikings are back after
		/// the mod is turned on (see VillageSwitch.Settling) - call it from the plugin's Update
		/// </summary>
		public static void UpdateGoals()
		{
			if (ZNet.instance == null || !ServerCheck.Active || VillageSwitch.Settling())
			{
				return;
			}
			ResourceBook book = ResourceBookGame.Get();
			if (book == null)
			{
				return;
			}
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || !village.IsOwner())
				{
					continue;
				}
				ZDOID id = village.Zdo.m_uid;
				if (nextGoalLook.TryGetValue(id, out float next) && Time.time < next)
				{
					continue;
				}
				nextGoalLook[id] = Time.time + GoalInterval;
				LookAtGoal(village, book);
			}
		}

		/// <summary>
		/// Forgets when each village's goal is next looked at, and the steps worked out toward each, as the world is left
		/// </summary>
		public static void ForgetGoals()
		{
			nextGoalLook.Clear();
			goalSteps.Clear();
			goalHolds.Clear();
			noneNear.Clear();
		}

		/// <summary>
		/// What each goal needs of each item, by the goal's prefab name and quality (see GoalHoldKey), worked out from the
		/// game's recipes as each is first asked for (see GoalHold)
		/// </summary>
		private static readonly Dictionary<string, Dictionary<string, int>> goalHolds = new Dictionary<string, Dictionary<string, int>>();

		/// <summary>
		/// Gets how much of an item the village's goal needs, which a viking's arrows and upgrades leave in the chests for
		/// it (see GoalHoldFor) - none for an upgrade left to its owner when the goal was picked, whose materials the goal
		/// is planned without (see PlanGoal) - and what's set aside for its missing pieces on top, whatever is crafted (see
		/// GoalAsideKey)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="crafting">The prefab name of what the viking would craft or upgrade with it</param>
		/// <param name="quality">The quality it would craft or upgrade it to - 1 for a new item</param>
		/// <returns>How many it leaves</returns>
		private int GoalHold(string item, string crafting, int quality)
		{
			if (village == null || village.Zdo == null)
			{
				return(0);
			}
			int aside = CountOf(AsideOf(village), item);
			string goal = village.Zdo.GetString(GoalKey, "");
			int goalQuality = village.Zdo.GetInt(GoalQualityKey, 1);
			Dictionary<string, int> needs = GoalNeedsByItem(goal, goalQuality);
			if (needs == null)
			{
				return(aside);
			}
			int held = GoalHoldFor(goal, goalQuality, needs, item, crafting, quality);
			return(aside + ((held > 0 && ReadPassed(village.Zdo.GetString(GoalPassedKey, "")).Contains(new KeyValuePair<string, int>(crafting, quality))) ? 0 : held));
		}

		/// <summary>
		/// Gets how much of an item the village's missing pieces keep in the chests - what's set aside for those with
		/// everything at hand (see GoalAsideKey), and all the one the village is working toward takes - which a viking's
		/// better gear leaves too (see LeavesRebuild)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		private int RebuildHold(string item)
		{
			if (village == null || village.Zdo == null)
			{
				return(0);
			}
			int aside = CountOf(AsideOf(village), item);
			string goal = village.Zdo.GetString(GoalKey, "");
			Dictionary<string, int> needs = (goal.StartsWith(BuildGoalPrefix) ? GoalNeedsByItem(goal, 1) : null);
			return(aside + ((needs != null) ? CountOf(needs, item) : 0));
		}

		/// <summary>
		/// Gets everything a village's goal keeps in its chests - what the goal takes, what's set aside for its missing
		/// pieces (see GoalAsideKey) and what the upgrades and linings left to their owners take (see GoalPassedKey)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many of each item, by its prefab name</returns>
		private static Dictionary<string, int> GoalSetAside(Village village)
		{
			Dictionary<string, int> aside = AsideOf(village);
			List<Dictionary<string, int>> taken = PassedOver(village).ConvertAll((GoalCandidate each) => NeedsByItem(each.Needs));
			Dictionary<string, int> goal = GoalNeedsByItem(village.Zdo.GetString(GoalKey, ""), village.Zdo.GetInt(GoalQualityKey, 1));
			if (goal != null)
			{
				taken.Add(goal);
			}
			foreach (Dictionary<string, int> needs in taken)
			{
				foreach (KeyValuePair<string, int> need in needs)
				{
					aside[need.Key] = CountOf(aside, need.Key) + need.Value;
				}
			}
			return(aside);
		}

		/// <summary>
		/// Gets what a goal needs of each item, worked out once for each goal and quality (see goalHolds)
		/// </summary>
		/// <param name="goal">The goal's prefab name, or "" for none</param>
		/// <param name="quality">Its quality</param>
		/// <returns>How many of each item, by its prefab name, or null for no goal or one the game has no recipe for</returns>
		private static Dictionary<string, int> GoalNeedsByItem(string goal, int quality)
		{
			if (goal.Length == 0)
			{
				return(null);
			}
			string key = GoalHoldKey(goal, quality);
			if (!goalHolds.TryGetValue(key, out Dictionary<string, int> needs))
			{
				GoalCandidate candidate = GoalNeeds(goal, quality);
				if (candidate == null)
				{
					return(null);
				}
				needs = NeedsByItem(candidate.Needs);
				goalHolds[key] = needs;
			}
			return(needs);
		}

		/// <summary>
		/// Gets what a village has set aside for its missing pieces (see GoalAsideKey)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many of each item, by its prefab name</returns>
		private static Dictionary<string, int> AsideOf(Village village)
		{
			return(ReadAside(village.Zdo.GetString(GoalAsideKey, "")));
		}

		/// <summary>
		/// Writes what a village has set aside for its missing pieces as text for its ZDO (see GoalAsideKey)
		/// </summary>
		/// <param name="aside">How many of each item, by its prefab name</param>
		/// <returns>The text, like "Flint:10;Stone:4", or "" for nothing</returns>
		internal static string WriteAside(Dictionary<string, int> aside)
		{
			List<string> entries = new List<string>();
			foreach (KeyValuePair<string, int> each in aside)
			{
				entries.Add(each.Key + ":" + each.Value);
			}
			return(string.Join(PassedSeparator.ToString(), entries));
		}

		/// <summary>
		/// Reads what a village has set aside for its missing pieces from the text on its ZDO (see WriteAside), leaving out
		/// what can't be read
		/// </summary>
		/// <param name="text">The text</param>
		/// <returns>How many of each item, by its prefab name</returns>
		internal static Dictionary<string, int> ReadAside(string text)
		{
			return(NeedsByItem(ReadPassed(text)));
		}

		/// <summary>
		/// Takes what's set aside for a village's missing pieces out of what it has, so its other goals are planned with
		/// what's left - no more of an item than it has, since the pieces may have been built since it was noted
		/// </summary>
		/// <param name="holdings">What the village has, taken from</param>
		/// <param name="aside">How many of each item, by its prefab name</param>
		internal static void TakeAside(VillageHoldings holdings, Dictionary<string, int> aside)
		{
			foreach (KeyValuePair<string, int> each in aside)
			{
				holdings.Put(each.Key, -Mathf.Min(each.Value, holdings.Count(each.Key)));
			}
		}

		/// <summary>
		/// Writes the upgrades and linings a village left to their owners as text for its ZDO (see GoalPassedKey)
		/// </summary>
		/// <param name="passed">The upgrades and linings</param>
		/// <returns>The text, like "ArmorLoxChest:2;line:SwordIron:1", or "" for none</returns>
		internal static string WritePassed(List<GoalCandidate> passed)
		{
			return(string.Join(PassedSeparator.ToString(), passed.ConvertAll((GoalCandidate each) => GoalHoldKey(each.Prefab, each.Quality))));
		}

		/// <summary>
		/// Reads the upgrades and linings a village left to their owners from the text on its ZDO (see WritePassed),
		/// leaving out what can't be read
		/// </summary>
		/// <param name="text">The text</param>
		/// <returns>Each one's name, the way a goal is named, and its quality</returns>
		internal static List<KeyValuePair<string, int>> ReadPassed(string text)
		{
			List<KeyValuePair<string, int>> passed = new List<KeyValuePair<string, int>>();
			foreach (string entry in text.Split(PassedSeparator))
			{
				// A lining's name has a colon in it too, so the quality is what follows the last one
				int colon = entry.LastIndexOf(':');
				if (colon > 0 && int.TryParse(entry.Substring(colon + 1), out int quality))
				{
					passed.Add(new KeyValuePair<string, int>(entry.Substring(0, colon), quality));
				}
			}
			return(passed);
		}

		/// <summary>
		/// Gets the upgrades and linings a village left to their owners when it picked its goal (see GoalPassedKey), with
		/// what each takes
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The upgrades and linings, in the order they were passed over</returns>
		private static List<GoalCandidate> PassedOver(Village village)
		{
			List<GoalCandidate> passed = new List<GoalCandidate>();
			foreach (KeyValuePair<string, int> each in ReadPassed(village.Zdo.GetString(GoalPassedKey, "")))
			{
				GoalCandidate candidate = GoalNeeds(each.Key, each.Value);
				if (candidate != null)
				{
					passed.Add(candidate);
				}
			}
			return(passed);
		}

		/// <summary>
		/// Names a goal at a quality, for the goals' needs worked out (see goalHolds)
		/// </summary>
		/// <param name="goal">The goal's prefab name</param>
		/// <param name="quality">Its quality</param>
		/// <returns>The key, like "AxeFlint:1"</returns>
		private static string GoalHoldKey(string goal, int quality)
		{
			return(goal + ":" + quality);
		}

		/// <summary>
		/// Adds up what a goal needs of each item, from its list of needs
		/// </summary>
		/// <param name="needs">Each item's prefab name and how many, an item perhaps more than once</param>
		/// <returns>How many of each item, by its prefab name</returns>
		internal static Dictionary<string, int> NeedsByItem(List<KeyValuePair<string, int>> needs)
		{
			Dictionary<string, int> byItem = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> need in needs)
			{
				byItem[need.Key] = (byItem.TryGetValue(need.Key, out int had) ? had : 0) + need.Value;
			}
			return(byItem);
		}

		/// <summary>
		/// Works out how much of an item a village's goal holds back from crafting or upgrading something - all the goal
		/// needs of it, unless what's crafted or upgraded is the goal itself, at the goal's quality
		/// </summary>
		/// <param name="goal">The goal's prefab name</param>
		/// <param name="goalQuality">The goal's quality</param>
		/// <param name="needs">What the goal needs of each item, by its prefab name (see NeedsByItem)</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="crafting">The prefab name of what's crafted or upgraded with it</param>
		/// <param name="quality">The quality it's crafted or upgraded to - 1 for a new item</param>
		/// <returns>How many it holds back</returns>
		internal static int GoalHoldFor(string goal, int goalQuality, Dictionary<string, int> needs, string item, string crafting, int quality)
		{
			if (crafting == goal && quality == goalQuality)
			{
				return(0);
			}
			return(needs.TryGetValue(item, out int need) ? need : 0);
		}

		/// <summary>
		/// Gets the next thing a village does toward its goal, worked out from what it has now - for building back its
		/// missing pieces, planned the way the goal was picked (see RebuildStep), so a second piece of the same kind is
		/// worked toward once the first's materials are at hand, and for any other goal, without what's set aside for the
		/// missing pieces (see TakeAside) and the upgrades and linings left to their owners (see SetAsidePassed)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The step, or null when it has no goal or the game hasn't loaded what's needed to plan it</returns>
		public static PlanStep GoalStep(Village village)
		{
			ResourceBook book = ResourceBookGame.Get();
			string prefab = village.Zdo.GetString(GoalKey, "");
			if (book == null || prefab.Length == 0)
			{
				return(null);
			}
			if (prefab.StartsWith(BuildGoalPrefix))
			{
				return(RebuildStep(village, book, RebuildHoldings(village), out string _));
			}
			GoalCandidate goal = GoalNeeds(prefab, village.Zdo.GetInt(GoalQualityKey, 1));
			if (goal == null)
			{
				return(null);
			}
			VillageHoldings holdings = HoldingsOf(village);
			TakeAside(holdings, AsideOf(village));
			SetAsidePassed(book, holdings, PassedOver(village), village.IsCity());
			if (prefab.StartsWith(ToolGoalPrefix))
			{
				return(ResourcePlanner.OneMore(book, holdings, prefab.Substring(ToolGoalPrefix.Length)));
			}
			return(ResourcePlanner.Next(book, holdings, goal.Needs));
		}

		/// <summary>
		/// Adds the boss drops in a village's hidden store to what it has, for building and crafting (see BossStore)
		/// </summary>
		/// <param name="holdings">What the village has, added to</param>
		/// <param name="village">The village</param>
		private static void AddBossStore(VillageHoldings holdings, Village village)
		{
			foreach (KeyValuePair<string, int> kept in BossStore.Read(village))
			{
				holdings.Put(kept.Key, kept.Value);
			}
		}

		/// <summary>
		/// Works out the next step toward building back a missing piece of the village whose materials aren't at hand -
		/// the fire and training dummy first, then the lowest pieces, those in ruins last. The vikings build pieces back in
		/// that order too, but for the dummy, which comes after all but those in ruins (see FindWoodWork). It passes over a
		/// piece whose materials are at hand, which the vikings build back as it is, and one the village can't get what it takes for, like a barrel's hoop it hasn't the coins for, which it goes
		/// for the coins for instead (see VillageQuests.HoopsChoice). A piece whose next step is a quest, like the
		/// training dummy's ectoplasm, waits while a later one has a step the village takes at home (see RebuildPick),
		/// so a windmill's iron nails are made rather than waiting on a quest that may be long in coming. What a piece
		/// whose materials are at hand takes is set aside for it, so a second lost windmill is planned with what's left
		/// (see PlanRebuild). A piece every viking has given up on (see NoteRebuildMissed) is left out while they leave it
		/// alone, with nothing got or set aside for it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has to build with (see RebuildHoldings), taken from as pieces are
		/// planned</param>
		/// <param name="piece">Set to the piece's prefab name, or null</param>
		/// <param name="aside">Given what's set aside for the pieces whose materials are at hand, or null</param>
		/// <returns>The step, or null when no missing piece needs anything the village can get</returns>
		private static PlanStep RebuildStep(Village village, ResourceBook book, VillageHoldings holdings, out string piece, Dictionary<string, int> aside = null)
		{
			piece = null;
			List<PieceRecord> missing = MissingSpecial(village);
			foreach (List<PieceRecord> more in new[] { VillageRecords.Missing(village), VillageRecords.MissingInRuins(village) })
			{
				more.Sort((PieceRecord a, PieceRecord b) => a.Position.y.CompareTo(b.Position.y));
				missing.AddRange(more);
			}
			missing.RemoveAll((PieceRecord record) => giveUps.GivenUp(RecordKey(record), Time.time));
			Dictionary<int, List<KeyValuePair<string, int>>> needsOf = new Dictionary<int, List<KeyValuePair<string, int>>>();
			List<KeyValuePair<int, List<KeyValuePair<string, int>>>> pieces = new List<KeyValuePair<int, List<KeyValuePair<string, int>>>>();
			foreach (PieceRecord record in missing)
			{
				if (!needsOf.TryGetValue(record.Kind, out List<KeyValuePair<string, int>> needs))
				{
					needs = BuildNeeds(PieceCosts.Of(record.Prefab, record.Skin));
					needsOf[record.Kind] = needs;
				}
				pieces.Add(new KeyValuePair<int, List<KeyValuePair<string, int>>>(record.Kind, needs));
			}
			int index = PlanRebuild(book, holdings, pieces, out PlanStep step, aside);
			if (index < 0)
			{
				return(null);
			}
			piece = RecordName(missing[index]);
			return(step);
		}

		/// <summary>
		/// Plans toward building back missing pieces, in the order they're built back - each piece whose materials are at
		/// hand has them set aside for it, taken out of what the village has, so the next piece of the same kind is
		/// planned with what's left, and the first that isn't is planned once for each kind - picking the piece the
		/// village works toward (see RebuildPick). Planning stops at the first step taken at home, which is the one taken
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has to build with, taken from</param>
		/// <param name="pieces">Each missing piece's kind (see PieceRecord.Kind) and what it takes besides its wood, in the
		/// order they're built back</param>
		/// <param name="step">Set to the next step toward the piece picked, or null</param>
		/// <param name="aside">Added to with how many of each item is set aside, by its prefab name, or null</param>
		/// <returns>The index of the piece picked, or -1 for none</returns>
		internal static int PlanRebuild(ResourceBook book, VillageHoldings holdings, List<KeyValuePair<int, List<KeyValuePair<string, int>>>> pieces, out PlanStep step, Dictionary<string, int> aside = null)
		{
			step = null;
			HashSet<int> planned = new HashSet<int>();
			List<PlanStep> steps = new List<PlanStep>();
			List<int> indices = new List<int>();
			for (int i = 0; i < pieces.Count; i++)
			{
				List<KeyValuePair<string, int>> needs = pieces[i].Value;
				if (needs.Count == 0 || planned.Contains(pieces[i].Key))
				{
					continue;
				}
				PlanStep next = ResourcePlanner.Next(book, holdings, needs);
				if (next.Kind == StepKind.Ready)
				{
					foreach (KeyValuePair<string, int> need in needs)
					{
						holdings.Put(need.Key, -need.Value);
						if (aside != null)
						{
							aside[need.Key] = CountOf(aside, need.Key) + need.Value;
						}
					}
					continue;
				}
				planned.Add(pieces[i].Key);
				steps.Add(next);
				indices.Add(i);
				if (next.Kind != StepKind.Impossible && next.Kind != StepKind.Quest)
				{
					break;
				}
			}
			int pick = RebuildPick(steps.ConvertAll((PlanStep each) => each.Kind));
			if (pick < 0)
			{
				return(-1);
			}
			step = steps[pick];
			return(indices[pick]);
		}

		/// <summary>
		/// Picks which missing piece the village works toward building back, from the next steps toward each in the order
		/// they're built back (see RebuildStep) - the first that's taken at home, gathering, crafting or smelting, and
		/// with none, the first that's a quest, passing over those whose materials are at hand and those it can't get
		/// </summary>
		/// <param name="kinds">The kind of each piece's next step, in the order they're built back</param>
		/// <returns>The index of the piece, or -1 for none</returns>
		internal static int RebuildPick(List<StepKind> kinds)
		{
			int quest = -1;
			for (int i = 0; i < kinds.Count; i++)
			{
				if (kinds[i] == StepKind.Ready || kinds[i] == StepKind.Impossible)
				{
					continue;
				}
				if (kinds[i] != StepKind.Quest)
				{
					return(i);
				}
				if (quest < 0)
				{
					quest = i;
				}
			}
			return(quest);
		}

		/// <summary>
		/// Gets what a piece takes to build besides its wood - the rest of what it's built from and its boss drops (see
		/// PieceCosts)
		/// </summary>
		/// <param name="cost">All the piece takes, each item's prefab name and how many</param>
		/// <returns>Each item's prefab name and how many, empty for none</returns>
		private static List<KeyValuePair<string, int>> BuildNeeds(List<KeyValuePair<string, int>> cost)
		{
			List<KeyValuePair<string, int>> needs = PieceCosts.Others(cost);
			needs.AddRange(PieceCosts.BossDrops(cost));
			return(needs);
		}

		/// <summary>
		/// Works toward what a missing piece takes to build back ahead of everything else, while it isn't at hand and the
		/// village can get it (see RebuildStep), then toward a butcher knife ahead of any gear while the village is short
		/// of the one it keeps and can get one (see ButcherKnifeStep), then for a city toward a farm tool its Farmhouses
		/// are short of (see CityToolStep), then for a harbor a grappling hook it can craft now, or once it has no other
		/// goal, one it has to go for (see HookStep), and otherwise keeps a village's goal while some
		/// viking would still take it up, it can still be got and it isn't left to its owner (see LeftToOwner), or else
		/// picks another, noting it, its next step and the upgrades and linings left to their owners on the village's ZDO.
		/// While a goal is kept, those left to their owners only ever become fewer, dropping out as they're done or their
		/// materials are used, so nothing new is set aside from what the goal is waiting on. What the missing pieces with
		/// everything at hand take is noted too (see GoalAsideKey), and every other goal is planned without it
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="book">Every way to get each item</param>
		private static void LookAtGoal(Village village, ResourceBook book)
		{
			VillageHoldings holdings = HoldingsOf(village);
			List<Character> vikings = village.Vikings();
			string prefab = village.Zdo.GetString(GoalKey, "");
			int quality = village.Zdo.GetInt(GoalQualityKey, 1);
			List<GoalCandidate> passed = new List<GoalCandidate>();
			Dictionary<string, int> aside = new Dictionary<string, int>();
			PlanStep step = RebuildStep(village, book, RebuildHoldings(village), out string piece, aside);
			TakeAside(holdings, aside);
			if (step != null)
			{
				prefab = BuildGoalPrefix + piece;
				quality = 1;
			}
			else if ((step = ButcherKnifeStep(book, holdings)) != null)
			{
				prefab = ButcherKnifePrefab;
				quality = 1;
			}
			else if ((step = CityToolStep(village, book, holdings, out string tool)) != null)
			{
				prefab = ToolGoalPrefix + tool;
				quality = 1;
			}
			else if ((step = HookStep(village, book, holdings, true)) != null)
			{
				prefab = ToolGoalPrefix + VikingGear.HookPrefab;
				quality = 1;
			}
			else
			{
				if (prefab.Length > 0 && prefab != ButcherKnifePrefab && !prefab.StartsWith(BuildGoalPrefix) && !prefab.StartsWith(ToolGoalPrefix) && StillWanted(village, vikings, prefab, quality))
				{
					GoalCandidate kept = GoalNeeds(prefab, quality);
					if (kept != null)
					{
						VillageHoldings left = holdings.Copy();
						passed = SetAsidePassed(book, left, PassedOver(village).FindAll((GoalCandidate each) => StillWanted(village, vikings, each.Prefab, each.Quality)), village.IsCity());
						step = ResourcePlanner.Next(book, left, kept.Needs);
						if (LeftToOwner(kept, step, left, village.IsCity()))
						{
							step = null;
						}
					}
				}
				if (step == null || step.Kind == StepKind.Impossible)
				{
					passed.Clear();
					GoalCandidate picked = PickGoal(village, vikings, book, holdings, GoalHoldKey(prefab, quality), passed, out step);
					prefab = ((picked != null) ? picked.Prefab : "");
					quality = ((picked != null) ? picked.Quality : 1);
					PlanStep hook = ((picked == null) ? HookStep(village, book, holdings, false) : null);
					if (hook != null)
					{
						step = hook;
						prefab = ToolGoalPrefix + VikingGear.HookPrefab;
					}
				}
			}
			NotePassed(village, passed);
			string said = ((step != null) ? step.Describe() : "");
			if (prefab != village.Zdo.GetString(GoalKey, "") || quality != village.Zdo.GetInt(GoalQualityKey, 1))
			{
				Plugin.Log.LogInfo("Goal: the village at " + Coords.Of(village.Farm) + ((prefab.Length > 0) ? " works toward " + prefab + " at quality " + quality + " - " + said : " has nothing to work toward"));
			}
			village.Zdo.Set(GoalKey, prefab);
			village.Zdo.Set(GoalQualityKey, quality);
			village.Zdo.Set(GoalStepKey, said);
			village.Zdo.Set(GoalPassedKey, WritePassed(passed));
			string setAside = WriteAside(aside);
			if ((TestLog.On || Player.m_debugMode) && setAside != village.Zdo.GetString(GoalAsideKey, ""))
			{
				Plugin.Log.LogInfo("Goal: the village at " + Coords.Of(village.Farm) + " sets aside " + ((setAside.Length > 0) ? setAside : "nothing") + " for its missing pieces");
			}
			village.Zdo.Set(GoalAsideKey, setAside);
		}

		/// <summary>
		/// Writes to the log each upgrade or lining a village newly leaves to its owner - call it before they're noted on
		/// the village's ZDO (see GoalPassedKey)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="passed">The upgrades and linings left to their owners now</param>
		private static void NotePassed(Village village, List<GoalCandidate> passed)
		{
			if (!(TestLog.On || Player.m_debugMode) || passed.Count == 0)
			{
				return;
			}
			List<KeyValuePair<string, int>> before = ReadPassed(village.Zdo.GetString(GoalPassedKey, ""));
			foreach (GoalCandidate each in passed)
			{
				if (!before.Contains(new KeyValuePair<string, int>(each.Prefab, each.Quality)))
				{
					TestLog.Count("Goals left to their owners with everything at hand", GoalHoldKey(each.Prefab, each.Quality));
					Plugin.Log.LogInfo("Goal: the village at " + Coords.Of(village.Farm) + " leaves " + each.Prefab + " at quality " + each.Quality + " to its owner, with everything it takes at hand");
				}
			}
		}

		/// <summary>
		/// Checks whether a goal is one a village leaves to the viking whose gear it is rather than works toward - an
		/// upgrade or a lining with everything it takes at hand, in a city past what it keeps for tools and arrows (see
		/// CityTools.Reserve), which only the goal itself may use. A new piece stays the goal until it's made, since a
		/// city's Smith crafts it from the goal (see FindSmithGoalGear)
		/// </summary>
		/// <param name="candidate">The goal</param>
		/// <param name="step">The next step toward it</param>
		/// <param name="holdings">What the village has that isn't set aside</param>
		/// <param name="city">Whether the village is a city</param>
		/// <returns>True when it is</returns>
		internal static bool LeftToOwner(GoalCandidate candidate, PlanStep step, VillageHoldings holdings, bool city)
		{
			if (step.Kind != StepKind.Ready || (candidate.Quality <= 1 && !candidate.Prefab.StartsWith(LiningGoalPrefix)))
			{
				return(false);
			}
			if (!city)
			{
				return(true);
			}
			foreach (KeyValuePair<string, int> need in NeedsByItem(candidate.Needs))
			{
				if (holdings.Count(need.Key) - CityTools.Reserve(need.Key) < need.Value)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Takes what a goal needs out of what a village has, leaving its stations, which more than one piece can be made at
		/// </summary>
		/// <param name="holdings">What the village has, taken from</param>
		/// <param name="candidate">The goal</param>
		private static void SetAside(VillageHoldings holdings, GoalCandidate candidate)
		{
			foreach (KeyValuePair<string, int> need in candidate.Needs)
			{
				if (!need.Key.StartsWith(StationNeedPrefix))
				{
					holdings.Put(need.Key, -need.Value);
				}
			}
		}

		/// <summary>
		/// Sets aside what each upgrade and lining left to its owner takes, out of what a village has, so its goal is
		/// planned the way it was picked (see PlanGoal). One whose materials aren't all at hand any more has nothing set
		/// aside
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, taken from</param>
		/// <param name="passed">The upgrades and linings left to their owners, in the order they were passed over</param>
		/// <param name="city">Whether the village is a city</param>
		/// <returns>Those with their materials set aside</returns>
		internal static List<GoalCandidate> SetAsidePassed(ResourceBook book, VillageHoldings holdings, List<GoalCandidate> passed, bool city)
		{
			List<GoalCandidate> still = new List<GoalCandidate>();
			foreach (GoalCandidate candidate in passed)
			{
				if (LeftToOwner(candidate, ResourcePlanner.Next(book, holdings, candidate.Needs), holdings, city))
				{
					SetAside(holdings, candidate);
					still.Add(candidate);
				}
			}
			return(still);
		}

		/// <summary>
		/// Picks a village's goal from what its vikings could work toward - the first it can get, passing over the upgrades
		/// and linings left to their owners (see LeftToOwner), whose materials are set aside so the goal is planned with
		/// what's left. Each piece at a quality is planned once, so materials are set aside for one viking's upgrade rather
		/// than for everyone's with the same piece. When all it can get is left to its owners, the goal is the current one
		/// if it's among them, or else the first, so it stays the same from one look to the next
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, taken from</param>
		/// <param name="candidates">What its vikings could work toward, in the order it's wanted</param>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="current">The current goal, named by GoalHoldKey</param>
		/// <param name="passed">Given the upgrades and linings left to their owners besides the goal</param>
		/// <param name="step">Set to the next step toward the goal picked, or null</param>
		/// <returns>The goal, or null when there's nothing the village can get</returns>
		internal static GoalCandidate PlanGoal(ResourceBook book, VillageHoldings holdings, IEnumerable<GoalCandidate> candidates, bool city, string current, List<GoalCandidate> passed, out PlanStep step)
		{
			HashSet<string> planned = new HashSet<string>();
			foreach (GoalCandidate candidate in candidates)
			{
				if (!planned.Add(GoalHoldKey(candidate.Prefab, candidate.Quality)))
				{
					continue;
				}
				PlanStep next = ResourcePlanner.Next(book, holdings, candidate.Needs);
				if (LeftToOwner(candidate, next, holdings, city))
				{
					SetAside(holdings, candidate);
					passed.Add(candidate);
				}
				else if (next.Kind != StepKind.Impossible)
				{
					step = next;
					return(candidate);
				}
			}
			if (passed.Count == 0)
			{
				step = null;
				return(null);
			}
			int kept = Mathf.Max(0, passed.FindIndex((GoalCandidate each) => GoalHoldKey(each.Prefab, each.Quality) == current));
			GoalCandidate goal = passed[kept];
			passed.RemoveAt(kept);
			step = PlanStep.Of(StepKind.Ready, null, 0, null);
			return(goal);
		}

		/// <summary>
		/// Works out the next step toward a butcher knife for a village short of the one it keeps (see
		/// WantsButcherKnife) - crafting it at the forge, or before that smelting or going on a quest for the tin it takes
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>The step, or null when the village has its knife or can't get one</returns>
		private static PlanStep ButcherKnifeStep(ResourceBook book, VillageHoldings holdings)
		{
			if (!WantsButcherKnife(holdings.Biome, holdings.Count(ButcherKnifePrefab)))
			{
				return(null);
			}
			GoalCandidate knife = GoalNeeds(ButcherKnifePrefab, 1);
			PlanStep step = ((knife != null) ? ResourcePlanner.Next(book, holdings, knife.Needs) : null);
			return((step != null && step.Kind != StepKind.Impossible) ? step : null);
		}

		/// <summary>
		/// Works out the next step toward one more farm tool for a city with fewer than it keeps (see CityTools.Wanted) -
		/// the first in CityTools' order it can get, crafting it at its station, or before that smelting, gathering or
		/// going on a quest for what it takes. The Smith puts it away in the chest short of it, the only one with room for
		/// it (see CityChests)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="tool">Set to the tool's prefab name, or null</param>
		/// <returns>The step, or null for a village that isn't a city, or a city that has its tools or can't get the ones
		/// it's short of</returns>
		private static PlanStep CityToolStep(Village village, ResourceBook book, VillageHoldings holdings, out string tool)
		{
			tool = null;
			CityPlan plan = (village.IsCity() ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null)
			{
				return(null);
			}
			Dictionary<string, int> held = new Dictionary<string, int>();
			foreach (string kept in CityTools.Tools)
			{
				held[kept] = holdings.Count(kept);
			}
			foreach (string shortOf in CityTools.Short(held, plan.Farms.Count, CityKind.BaseOf(village)))
			{
				PlanStep step = ResourcePlanner.OneMore(book, holdings, shortOf);
				if (step.Kind != StepKind.Impossible)
				{
					tool = shortOf;
					return(step);
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out the next step toward one more grappling hook for a harbor with fewer than it wants (see
		/// HookRules.Wanted), counting those out on quests
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has</param>
		/// <param name="now">Whether only one it can craft now counts, with everything it takes at hand</param>
		/// <returns>The step, or null when it wants none, or can't get one</returns>
		private static PlanStep HookStep(Village village, ResourceBook book, VillageHoldings holdings, bool now)
		{
			int wanted = (village.IsCity() ? HookRules.Wanted(CityKind.Of(village)) : 0);
			if (wanted == 0 || HooksHeld(village) >= wanted)
			{
				return(null);
			}
			PlanStep step = ResourcePlanner.OneMore(book, holdings, VikingGear.HookPrefab);
			bool ready = (step.Kind == StepKind.Craft && step.Item == VikingGear.HookPrefab);
			return((ready || (!now && step.Kind != StepKind.Impossible)) ? step : null);
		}

		/// <summary>
		/// Counts a city's grappling hooks - in its chests, with its own vikings and out on quests, leaving out a
		/// visitor's
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>How many</returns>
		private static int HooksHeld(Village village)
		{
			int held = 0;
			foreach (Container chest in VillageChests(village))
			{
				held += chest.GetInventory().GetAllItems().FindAll(VikingGear.IsHook).Count;
			}
			HashSet<string> here = new HashSet<string>();
			foreach (Character character in village.Vikings())
			{
				if (character is Humanoid viking && viking.m_nview != null && viking.m_nview.IsValid() && !Traveler.Is(viking.m_nview.GetZDO()))
				{
					here.Add(VikingIdentity.Get(viking.m_nview.GetZDO()));
					held += viking.GetInventory().GetAllItems().FindAll(VikingGear.IsHook).Count;
				}
			}
			return(held + HookRules.Away(VillageQuests.ReadAll(village), here));
		}

		/// <summary>
		/// Checks whether some PC viking of the village would still take up a goal - a new piece over its own, or for an
		/// upgrade, a piece it has at the quality just below, or for a lining, a weapon of its own it could line. NPC
		/// vikings never craft, upgrade or line gear for themselves, so a goal is never kept for one. In a city, whose
		/// Smith crafts the new pieces (see FindSmithGoalGear), a new piece is only wanted while one of its chests has room
		/// for it and nothing as good for the viking waits in one already (see WantsMade), and nothing is kept for a guest
		/// or for a piece a viking only carries for a chest, which no one would upgrade
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">The village's vikings</param>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="quality">The quality it's to be at</param>
		/// <returns>True when one would</returns>
		private static bool StillWanted(Village village, List<Character> vikings, string prefab, int quality)
		{
			bool lining = prefab.StartsWith(LiningGoalPrefix);
			string weapon = (lining ? prefab.Substring(LiningGoalPrefix.Length) : prefab);
			ItemDrop.ItemData item = ItemOf(weapon);
			if (item == null)
			{
				return(false);
			}
			bool made = (!lining && quality <= 1);
			if (made && village.IsCity() && !CityKeepsGear(village, item))
			{
				return(false);
			}
			List<ItemDrop.ItemData> waiting = (made ? WaitingGear(village) : null);
			foreach (Character character in vikings)
			{
				VikingCore core = ((character != null) ? character.GetComponent<VikingCore>() : null);
				Humanoid humanoid = character as Humanoid;
				if (core == null || humanoid == null || VikingCore.IsNPCViking(humanoid) || CityGuest(village, humanoid))
				{
					continue;
				}
				if (lining)
				{
					if (LineableWeapons(core, humanoid).Exists((ItemDrop.ItemData own) => PrefabNames.Of(own.m_dropPrefab) == weapon))
					{
						return(true);
					}
					continue;
				}
				if (made && WantsMade(village, humanoid, item, waiting))
				{
					return(true);
				}
				if (quality > 1 && humanoid.GetInventory().GetAllItems().Exists((ItemDrop.ItemData own) => own.m_dropPrefab != null && PrefabNames.Of(own.m_dropPrefab) == prefab && own.m_quality == quality - 1 && (!village.IsCity() || (!VikingItems.IsCarried(own) && !VikingItems.IsProp(own)))))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Picks a village's goal - for the PC viking with the weakest gear, the first it can get of an upgrade of a piece
		/// it wears, its lowest quality first, then the least of a step up of each kind of gear in the order of
		/// CraftedGearKinds, going on to the next weakest PC viking when the village can get none of them. Only once no PC
		/// viking has gear the village can get does it work toward a trinket, for the weakest PC viking without one first.
		/// NPC vikings are left out, since they never craft, upgrade or line gear for themselves (see StillWanted). An
		/// upgrade or a lining with everything it takes at hand is left to its owner, and the next is picked (see PlanGoal)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">The village's vikings</param>
		/// <param name="book">Every way to get each item</param>
		/// <param name="holdings">What the village has, taken from as materials are set aside</param>
		/// <param name="current">The current goal, named by GoalHoldKey</param>
		/// <param name="passed">Given the upgrades and linings left to their owners besides the goal</param>
		/// <param name="step">Set to the next thing the village does toward the goal picked, or null</param>
		/// <returns>The goal, or null when there's nothing the village can get</returns>
		private static GoalCandidate PickGoal(Village village, List<Character> vikings, ResourceBook book, VillageHoldings holdings, string current, List<GoalCandidate> passed, out PlanStep step)
		{
			return(PlanGoal(book, holdings, AllCandidates(village, vikings), village.IsCity(), current, passed, out step));
		}

		/// <summary>
		/// Goes through what a village's PC vikings could work toward, in the order it's wanted (see PickGoal), listing
		/// each viking's as it's reached
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">The village's vikings</param>
		/// <returns>The candidates</returns>
		private static IEnumerable<GoalCandidate> AllCandidates(Village village, List<Character> vikings)
		{
			List<Humanoid> ranked = WeakestFirst(village, vikings);
			List<ItemDrop.ItemData> waiting = WaitingGear(village);
			foreach (bool trinkets in new[] { false, true })
			{
				foreach (Humanoid wearer in ranked)
				{
					foreach (GoalCandidate candidate in Candidates(village, wearer, trinkets, waiting))
					{
						yield return(candidate);
					}
				}
			}
		}

		/// <summary>
		/// Checks whether a viking has an item on for its village's goal - marked as equipped, which its inventory keeps
		/// for a viking another client runs too, or sheathed on its back (see VikingInventory.IsWorn), where its weapon and
		/// shield are while there's no danger
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		private static bool HasOn(Humanoid humanoid, ItemDrop.ItemData item)
		{
			return(item.m_equipped || VikingInventory.IsWorn(humanoid, item));
		}

		/// <summary>
		/// Adds up what the gear a viking has on, its weapon and shield included while they're sheathed (see HasOn), is
		/// worth to it (see VikingCore.GearValue), which ranks whose gear is weakest
		/// </summary>
		/// <param name="core">The viking</param>
		/// <param name="humanoid">Its humanoid</param>
		/// <returns>The worth</returns>
		private static float WornValue(VikingCore core, Humanoid humanoid)
		{
			float value = 0f;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (HasOn(humanoid, item) && CraftedGearKind(item) != null)
				{
					value += core.GearValue(item);
				}
			}
			return(value);
		}

		/// <summary>
		/// Lists what a viking could work toward, in the order it's wanted - upgrades of the pieces it has on (see
		/// HasOn) and of a mage's knife, which it only draws up close, lowest quality first, then of each kind of gear in
		/// the order of CraftedGearKinds, the craftable pieces it would take up over its own, least worth first, and last,
		/// with Zombie Apocalypse, lining the weapons it keeps with silver - or in place of all of them, the trinket it prefers, while it wears none. A city viking's new cape is left to the
		/// Weaver (see CityGear.FromWeaver), and a city's new piece is left out while no chest has room for it or one holds
		/// gear of its kind the viking would take up (see WantsMade)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="humanoid">The viking</param>
		/// <param name="trinkets">True for only its trinket, false for everything but</param>
		/// <param name="waiting">The gear waiting in the city (see WaitingGear)</param>
		/// <returns>The candidates</returns>
		private static List<GoalCandidate> Candidates(Village village, Humanoid humanoid, bool trinkets, List<ItemDrop.ItemData> waiting)
		{
			List<GoalCandidate> candidates = new List<GoalCandidate>();
			VikingCore core = humanoid.GetComponent<VikingCore>();
			if (trinkets)
			{
				string preferred = ((humanoid.m_trinketItem == null && VikingCore.IsPCViking(humanoid)) ? core.PreferredTrinket() : null);
				ItemDrop.ItemData piece = ((preferred != null && village.IsCity()) ? ItemOf(preferred) : null);
				bool made = (!village.IsCity() || (piece != null && WantsMade(village, humanoid, piece, waiting) && CityKeepsGear(village, piece)));
				GoalCandidate trinket = ((preferred != null && made) ? GoalNeeds(preferred, 1) : null);
				if (trinket != null)
				{
					candidates.Add(trinket);
				}
				return(candidates);
			}
			List<ItemDrop.ItemData> worn = humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_quality < item.m_shared.m_maxQuality && CraftedGearKind(item) != null && (HasOn(humanoid, item) || core.IsMageKnife(item)));
			worn.Sort((ItemDrop.ItemData a, ItemDrop.ItemData b) => a.m_quality.CompareTo(b.m_quality));
			foreach (ItemDrop.ItemData item in worn)
			{
				GoalCandidate upgrade = GoalNeeds(item.m_dropPrefab.name, item.m_quality + 1);
				if (upgrade != null)
				{
					candidates.Add(upgrade);
				}
			}
			if (ObjectDB.instance == null)
			{
				return(candidates);
			}
			foreach (string kind in CraftedGearKinds)
			{
				if (kind == TrinketKind)
				{
					continue;
				}
				List<KeyValuePair<float, string>> pieces = new List<KeyValuePair<float, string>>();
				foreach (Recipe recipe in ObjectDB.instance.m_recipes)
				{
					if (!Crafts(recipe))
					{
						continue;
					}
					ItemDrop.ItemData item = ItemOf(recipe.m_item);
					if (item != null && CraftedGearKind(item) == kind && WantsMade(village, humanoid, item, waiting) && (!village.IsCity() || CityKeepsGear(village, item)))
					{
						pieces.Add(new KeyValuePair<float, string>(core.GearValue(item), item.m_dropPrefab.name));
					}
				}
				pieces.Sort((KeyValuePair<float, string> a, KeyValuePair<float, string> b) => a.Key.CompareTo(b.Key));
				foreach (KeyValuePair<float, string> piece in pieces)
				{
					GoalCandidate candidate = GoalNeeds(piece.Value, 1);
					if (candidate != null)
					{
						candidates.Add(candidate);
					}
				}
			}
			foreach (ItemDrop.ItemData weapon in LineableWeapons(core, humanoid))
			{
				GoalCandidate lining = GoalNeeds(LiningGoalPrefix + weapon.m_dropPrefab.name, 1);
				if (lining != null)
				{
					candidates.Add(lining);
				}
			}
			return(candidates);
		}

		/// <summary>
		/// Works out what a piece at a quality takes, from the game's recipe for it - what crafting it new or upgrading it
		/// to that quality takes (see CraftAmount), and its station, at the level that quality needs, which the planner
		/// counts as one more thing the village needs. The village's butcher knife, and a farm tool for a city's
		/// Farmhouses, needs only itself, so the planner works back through its recipe to a craft of it, which a viking
		/// puts away in a chest (see FindGoalWork)
		/// </summary>
		/// <param name="prefab">The piece's prefab name, LiningGoalPrefix and a weapon's for lining it with silver (see
		/// LiningNeeds), BuildGoalPrefix and a building piece's for what building it back takes besides its wood (see
		/// BuildNeeds), or ToolGoalPrefix and a farm tool's or the grappling hook's for one more of it (see CityToolStep
		/// and HookStep)</param>
		/// <param name="quality">The quality - 1 for a new piece</param>
		/// <returns>The candidate, or null when the game has no recipe for it</returns>
		private static GoalCandidate GoalNeeds(string prefab, int quality)
		{
			if (prefab.StartsWith(LiningGoalPrefix))
			{
				return(LiningNeeds(prefab));
			}
			if (prefab.StartsWith(BuildGoalPrefix))
			{
				GoalCandidate build = new GoalCandidate { Prefab = prefab, Quality = 1 };
				build.Needs.AddRange(BuildNeeds(PieceCosts.Of(prefab.Substring(BuildGoalPrefix.Length))));
				return((build.Needs.Count > 0) ? build : null);
			}
			if (prefab == ButcherKnifePrefab)
			{
				GoalCandidate knife = new GoalCandidate { Prefab = prefab, Quality = 1 };
				knife.Needs.Add(new KeyValuePair<string, int>(prefab, 1));
				return(knife);
			}
			if (prefab.StartsWith(ToolGoalPrefix))
			{
				GoalCandidate tool = new GoalCandidate { Prefab = prefab, Quality = 1 };
				tool.Needs.Add(new KeyValuePair<string, int>(prefab.Substring(ToolGoalPrefix.Length), 1));
				return(tool);
			}
			Recipe recipe = CraftRecipe(prefab);
			if (recipe == null)
			{
				return(null);
			}
			GoalCandidate goal = new GoalCandidate { Prefab = prefab, Quality = quality };
			if (recipe.m_craftingStation != null)
			{
				goal.Needs.Add(new KeyValuePair<string, int>(StationNeed(recipe.m_craftingStation.gameObject.name, recipe.GetRequiredStationLevel(quality)), 1));
			}
			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				int amount = CraftAmount(requirement, quality);
				if (amount > 0)
				{
					goal.Needs.Add(new KeyValuePair<string, int>(requirement.m_resItem.gameObject.name, amount));
				}
			}
			return(goal);
		}

		/// <summary>
		/// Works out what lining a weapon with silver takes, from Zombie Apocalypse's recipe for it - its silver and
		/// ectoplasm, and its forge at the recipe's level, which the planner counts as one more thing the village needs
		/// </summary>
		/// <param name="goal">LiningGoalPrefix and the weapon's prefab name</param>
		/// <returns>The candidate, or null when the weapon can't be lined, as without Zombie Apocalypse</returns>
		private static GoalCandidate LiningNeeds(string goal)
		{
			ItemDrop.ItemData item = ItemOf(goal.Substring(LiningGoalPrefix.Length));
			Recipe recipe = ((item != null) ? ZombieLink.LiningRecipe(item) : null);
			if (recipe == null)
			{
				return(null);
			}
			GoalCandidate candidate = new GoalCandidate { Prefab = goal, Quality = 1 };
			if (recipe.m_craftingStation != null)
			{
				candidate.Needs.Add(new KeyValuePair<string, int>(StationNeed(recipe.m_craftingStation.gameObject.name, recipe.m_minStationLevel), 1));
			}
			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				int amount = CraftAmount(requirement, 1);
				if (amount > 0)
				{
					candidate.Needs.Add(new KeyValuePair<string, int>(requirement.m_resItem.gameObject.name, amount));
				}
			}
			return(candidate);
		}

		/// <summary>
		/// Names a station at a level as an item the plan needs one of - one the village has when its station is
		/// upgraded far enough (see HoldingsOf), and can never get otherwise, since the vikings don't build stations
		/// </summary>
		/// <param name="prefab">The station's prefab name</param>
		/// <param name="level">The level it has to be at</param>
		/// <returns>The name, like "station:forge:2"</returns>
		internal static string StationNeed(string prefab, int level)
		{
			return(StationNeedPrefix + prefab + ":" + level);
		}

		/// <summary>
		/// What the name of a station the plan needs starts with (see StationNeed)
		/// </summary>
		private const string StationNeedPrefix = "station:";

		/// <summary>
		/// Works out what a village has to work with - the items in its chests, carried by its vikings and lying in the
		/// village, the boss drops in its hidden store (see BossStore), the ore in its smelters as the bars it will be, its
		/// stations at their levels, as stations and as one of each StationNeed they meet, with its Eternal Pyre or wisp
		/// fountain as a station of level 1, a harbor's sap extractors as one too, its biome, its beehives, its coins
		/// counting what its treasure sells for and,
		/// but for a city, the flint or stone there's none left of around it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What it has, a copy of its own to change</returns>
		public static VillageHoldings HoldingsOf(Village village)
		{
			if (Time.frameCount != frameHoldingsAt)
			{
				frameHoldings.Clear();
				frameHoldingsAt = Time.frameCount;
			}
			if (!frameHoldings.TryGetValue(village, out VillageHoldings holdings))
			{
				holdings = ListHoldings(village, true);
				frameHoldings[village] = holdings;
			}
			return(holdings.Copy());
		}

		/// <summary>
		/// Works out what a village has to build back its missing pieces with - what it has (see HoldingsOf) but for what
		/// lies on the ground, the way a viking building one back takes only what it carries and what's in the chests (see
		/// HasBuildNeeds), so something lying where no one can get to it is made again rather than waited on
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What it has, of its own to change</returns>
		private static VillageHoldings RebuildHoldings(Village village)
		{
			return(ListHoldings(village, false));
		}

		/// <summary>
		/// What each village had this frame (see HoldingsOf), kept so it's worked out once a frame however often it's
		/// asked for, and the frame it's for
		/// </summary>
		private static readonly Dictionary<Village, VillageHoldings> frameHoldings = new Dictionary<Village, VillageHoldings>();
		private static int frameHoldingsAt = -1;

		/// <summary>
		/// Works out what a village has to work with (see HoldingsOf)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="groundDrops">Whether the items lying in the village count</param>
		/// <returns>What it has</returns>
		private static VillageHoldings ListHoldings(Village village, bool groundDrops)
		{
			VillageHoldings holdings = new VillageHoldings();
			AddBossStore(holdings, village);
			foreach (Container chest in VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && !VikingItems.IsCarried(item))
					{
						holdings.Put(PrefabNames.Of(item.m_dropPrefab), item.m_stack);
					}
				}
			}
			// Worked out before what its vikings carry is added, since a trip for gear pays only from the chests
			holdings.GearBudget = GearTrips.BudgetOf(village.IsCity(), holdings);
			foreach (Character character in village.Vikings())
			{
				Humanoid humanoid = character as Humanoid;
				if (humanoid == null)
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && !VikingItems.IsProp(item))
					{
						holdings.Put(PrefabNames.Of(item.m_dropPrefab), item.m_stack);
					}
				}
			}
			// Each kind is looked for in what the game or the mod keeps of it rather than in everything loaded - a smelter
			// with a station on it counts as the station, and a wisp spawner with either as that
			foreach (CraftingStation station in CraftingStation.m_allStations)
			{
				if (station != null && station.m_nview != null && station.m_nview.IsValid() && village.OwnsPiece(station.transform.position))
				{
					holdings.AddStation(Utils.GetPrefabName(station.gameObject), station.GetLevel());
				}
			}
			foreach (Smelter smelter in SmeltersOf(village))
			{
				holdings.AddStation(Utils.GetPrefabName(smelter.gameObject), 1);
				AddSmelting(holdings, smelter, smelter.GetComponent<ZNetView>().GetZDO());
			}
			foreach (WispSpawner spawner in WispSpawner.s_spawners)
			{
				// What draws something in to be picked, like the Eternal Pyre's embers, counts as a station
				ZNetView view = ((spawner != null) ? spawner.GetComponent<ZNetView>() : null);
				if (view != null && view.IsValid() && village.OwnsPiece(spawner.transform.position) && spawner.GetComponent<CraftingStation>() == null && spawner.GetComponent<Smelter>() == null)
				{
					holdings.AddStation(Utils.GetPrefabName(spawner.gameObject), 1);
				}
			}
			if (village.IsCity() && CityKind.BaseOf(village.Zdo).Id == CityKind.Mistlands.Id)
			{
				holdings.AddStation(SapExtractors.Station, 1);
				if (HarborValkyries.Ready(village) > 0)
				{
					holdings.AddStation(HarborValkyries.Station, 1);
				}
			}
			if (groundDrops)
			{
				foreach (ItemDrop drop in ItemDrop.s_instances)
				{
					if (drop != null && drop.m_nview != null && drop.m_nview.IsValid() && drop.m_itemData.m_dropPrefab != null && !drop.IsPiece() && village.OwnsPiece(drop.transform.position) && village.Contains(drop.transform.position))
					{
						holdings.Put(PrefabNames.Of(drop.m_itemData.m_dropPrefab), drop.m_itemData.m_stack);
					}
				}
				foreach (Container grave in LoadedGraves())
				{
					if (grave != null && grave.m_nview != null && grave.m_nview.IsValid() && village.OwnsPiece(grave.transform.position) && village.Contains(grave.transform.position))
					{
						foreach (ItemDrop.ItemData item in GraveContents(grave))
						{
							holdings.Put(PrefabNames.Of(item.m_dropPrefab), item.m_stack);
						}
					}
				}
			}
			foreach (KeyValuePair<string, int> station in holdings.Stations)
			{
				for (int level = 1; level <= station.Value; level++)
				{
					holdings.Put(StationNeed(station.Key, level), 1);
				}
			}
			holdings.Biome = VillageCooking.VillageBiome(village);
			AddGearBiomes(holdings, village);
			holdings.Hives = VillageHives.Count(village);
			foreach (string treasure in ResourceBook.Treasure)
			{
				ItemDrop.ItemData item = ItemOf(treasure);
				if (item != null)
				{
					holdings.TreasureWorth += holdings.Count(treasure) * item.m_shared.m_value;
				}
			}
			holdings.Coins = holdings.Count(ResourceBook.Coins) + holdings.TreasureWorth;
			if (village.IsCity())
			{
				holdings.Coins = CitySpice.PastReserve(holdings.Coins);
			}
			else
			{
				holdings.NoneNear.UnionWith(NoneNear(village));
			}
			return(holdings);
		}

		/// <summary>
		/// The village's ZDO key for how many vikings it has and what its PC vikings are geared for, as they were before
		/// its quest set out (see VillageHoldings.WriteGear)
		/// </summary>
		public static readonly int GearBiomesKey = "kriona.VikingVillages.villageGearBiomes".GetStableHashCode();

		/// <summary>
		/// Adds how many vikings a village has and the biome each of its PC vikings is geared for to what it has - while
		/// a quest is out, as they were before it, so its goal doesn't change just because its best geared are away. A
		/// city's are left out, since its quests go by its own biome
		/// </summary>
		/// <param name="holdings">What the village has, added to</param>
		/// <param name="village">The village</param>
		private static void AddGearBiomes(VillageHoldings holdings, Village village)
		{
			if (village.IsCity())
			{
				return;
			}
			foreach (Character character in village.Vikings())
			{
				if (character == null || character.IsDead())
				{
					continue;
				}
				holdings.Vikings++;
				VikingCore core = (VikingCore.IsPCViking(character) ? character.GetComponent<VikingCore>() : null);
				if (core != null)
				{
					holdings.GearBiomes.Add(core.GearBiome());
				}
			}
			string kept = village.Zdo.GetString(GearBiomesKey, "");
			if (VillageQuests.AnyOut(village))
			{
				holdings.ReadGear(kept);
				return;
			}
			string now = holdings.WriteGear();
			if (now != kept && village.IsOwner())
			{
				village.Zdo.Set(GearBiomesKey, now);
			}
		}

		/// <summary>
		/// Seconds between the looks for flint and stone lying around each village (see NoneNear)
		/// </summary>
		private const float NoneNearInterval = 15f;

		/// <summary>
		/// The materials there was none of around each village when it was last looked (see NoneNear), by the village's
		/// ZDO, and when it's next looked, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, HashSet<string>>> noneNear = new Dictionary<ZDOID, KeyValuePair<float, HashSet<string>>>();

		/// <summary>
		/// Lists the materials its vikings forage for, flint and stone, that there's none left of around a village,
		/// looking again every NoneNearInterval seconds and noting in the log when one runs out or is back
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Their prefab names, not to be changed</returns>
		private static HashSet<string> NoneNear(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			bool looked = noneNear.TryGetValue(id, out KeyValuePair<float, HashSet<string>> last);
			if (looked && Time.time < last.Key)
			{
				return(last.Value);
			}
			HashSet<string> none = new HashSet<string>(ForageMaterials);
			none.ExceptWith(MaterialsNear(village));
			noneNear[id] = new KeyValuePair<float, HashSet<string>>(Time.time + NoneNearInterval, none);
			foreach (string material in ForageMaterials)
			{
				bool ranOut = none.Contains(material);
				if (ranOut == (looked && last.Value.Contains(material)))
				{
					continue;
				}
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Goal: the village at " + Coords.Of(village.Farm) + " has " + (ranOut ? "no " : "") + material + " left to gather around it" + (ranOut ? "" : " again"));
				}
				if (ranOut)
				{
					TestLog.Count("Ran out around a village", material);
				}
			}
			return(none);
		}

		/// <summary>
		/// Lists which of the materials its vikings forage for lie within ForageReach of a village, that are loaded on
		/// this client and not given up on by all of them (see VillageGiveUps)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Their prefab names</returns>
		private static HashSet<string> MaterialsNear(Village village)
		{
			HashSet<string> near = new HashSet<string>();
			foreach (string material in ForageMaterials)
			{
				if (LiesNear(village, material, (Pickable pickable) => !giveUps.GivenUp(pickable.m_nview.GetZDO().m_uid, Time.time)))
				{
					near.Add(material);
				}
			}
			return(near);
		}

		/// <summary>
		/// Finds a village's loaded smelters, windmills and other stations that turn one item into another, leaving out
		/// those that are crafting stations too
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The smelters</returns>
		private static IEnumerable<Smelter> SmeltersOf(Village village)
		{
			foreach (Smelter smelter in LoadedObjects.Smelters.Loaded())
			{
				if (village.OwnsPiece(smelter.transform.position) && smelter.GetComponent<CraftingStation>() == null)
				{
					yield return(smelter);
				}
			}
		}

		/// <summary>
		/// Works out for the log how much of what a village has (see HoldingsOf) is still in its smelters and windmills -
		/// what's queued in them, both as what it is and as what it will be, and what they've finished but not dropped yet
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="queued">Set to how much is queued, like barley, by prefab name</param>
		/// <param name="queuedAsMade">Set to the same as what it will be, like flour, the way HoldingsOf counts it</param>
		/// <param name="finished">Set to how much is finished, by prefab name</param>
		public static void InStations(Village village, out Dictionary<string, int> queued, out Dictionary<string, int> queuedAsMade, out Dictionary<string, int> finished)
		{
			VillageHoldings ores = new VillageHoldings();
			VillageHoldings oresAsMade = new VillageHoldings();
			VillageHoldings made = new VillageHoldings();
			foreach (Smelter smelter in SmeltersOf(village))
			{
				ZDO zdo = smelter.GetComponent<ZNetView>().GetZDO();
				int count = zdo.GetInt(ZDOVars.s_queued);
				for (int i = 0; i < count; i++)
				{
					string ore = zdo.GetString("item" + i);
					Smelter.ItemConversion conversion = (string.IsNullOrEmpty(ore) ? null : smelter.GetItemConversion(ore));
					if (conversion != null && conversion.m_to != null)
					{
						ores.Put(ore, 1);
						AddSmelted(oresAsMade, smelter, ore, 1);
					}
				}
				AddSmelted(made, smelter, zdo.GetString(ZDOVars.s_spawnOre), zdo.GetInt(ZDOVars.s_spawnAmount));
			}
			queued = ores.Stock;
			queuedAsMade = oresAsMade.Stock;
			finished = made.Stock;
		}

		/// <summary>
		/// Counts what a smelter is working on as the bars it will be - the ore it holds and the bars it has made but not
		/// dropped yet
		/// </summary>
		/// <param name="holdings">What the village has, added to</param>
		/// <param name="smelter">The smelter</param>
		/// <param name="zdo">Its ZDO</param>
		private static void AddSmelting(VillageHoldings holdings, Smelter smelter, ZDO zdo)
		{
			int queued = zdo.GetInt(ZDOVars.s_queued);
			for (int i = 0; i < queued; i++)
			{
				AddSmelted(holdings, smelter, zdo.GetString("item" + i), 1);
			}
			AddSmelted(holdings, smelter, zdo.GetString(ZDOVars.s_spawnOre), zdo.GetInt(ZDOVars.s_spawnAmount));
		}

		/// <summary>
		/// Counts ore in a smelter as what it's smelted into
		/// </summary>
		/// <param name="holdings">What the village has, added to</param>
		/// <param name="smelter">The smelter</param>
		/// <param name="ore">The ore's prefab name, or ""</param>
		/// <param name="count">How much of it</param>
		private static void AddSmelted(VillageHoldings holdings, Smelter smelter, string ore, int count)
		{
			if (string.IsNullOrEmpty(ore) || count <= 0)
			{
				return;
			}
			Smelter.ItemConversion conversion = smelter.GetItemConversion(ore);
			if (conversion != null && conversion.m_to != null)
			{
				holdings.Put(conversion.m_to.gameObject.name, count);
			}
		}
	}
}
