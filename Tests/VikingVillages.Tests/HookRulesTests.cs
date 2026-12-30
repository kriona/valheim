using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a harbor's quests take its grappling hooks, how many it wants and how they wear (see HookRules)
	/// </summary>
	public class HookRulesTests
	{
		/// <summary>
		/// Describes a quest that could take hooks
		/// </summary>
		/// <param name="raid">Whether it raids infested mines</param>
		/// <param name="saved">How much time hooks save it, in seconds</param>
		/// <param name="lacking">How many of its vikings have none</param>
		/// <returns>The quest</returns>
		private static HookRules.Candidate Quest(bool raid, float saved, int lacking)
		{
			return(new HookRules.Candidate { Raid = raid, Saved = saved, Lacking = lacking });
		}

		/// <summary>
		/// Checks that a harbor wants a hook for each of its 6 Hunters, 6 Adventurers, Woodcutter and 3 Foragers, that its
		/// chests have a place for each, and that a walled town wants none
		/// </summary>
		[Fact]
		public void AHarborWantsOneForEachWhoGoesOnFoot()
		{
			Assert.Equal(16, HookRules.Wanted(CityKind.Harbor));
			Assert.Equal(0, HookRules.Wanted(CityKind.Plains));
			Assert.Equal(2 * CityChests.HooksPerChest, HookRules.Wanted(CityKind.Harbor));
			Assert.True(HookRules.Starting <= CityChests.HooksPerChest);
		}

		/// <summary>
		/// Checks that a raid on an infested mine takes the hooks ahead of a quest they save more time
		/// </summary>
		[Fact]
		public void ARaidComesFirst()
		{
			HookRules.Candidate raid = Quest(true, 100f, 4);
			HookRules.Candidate hunt = Quest(false, 400f, 3);
			Assert.True(HookRules.Takes(raid, new List<HookRules.Candidate> { hunt }, 4));
			Assert.False(HookRules.Takes(hunt, new List<HookRules.Candidate> { raid }, 4));
			Assert.True(HookRules.Takes(hunt, new List<HookRules.Candidate> { raid }, 7));
		}

		/// <summary>
		/// Checks that with no raid that day, the quest saving the most time takes the hooks
		/// </summary>
		[Fact]
		public void OtherwiseTheMostTimeSavedComesFirst()
		{
			HookRules.Candidate far = Quest(false, 300f, 3);
			HookRules.Candidate near = Quest(false, 120f, 3);
			Assert.True(HookRules.Takes(far, new List<HookRules.Candidate> { near }, 4));
			Assert.False(HookRules.Takes(near, new List<HookRules.Candidate> { far }, 4));
			Assert.True(HookRules.Takes(near, new List<HookRules.Candidate>(), 4));
		}

		/// <summary>
		/// Checks that a quest takes a hook for each of its vikings or none, that none are kept for one that couldn't have
		/// enough, and that a short way through the Mistlands isn't worth fetching them for
		/// </summary>
		[Fact]
		public void HooksGoToAWholePartyOrNone()
		{
			Assert.False(HookRules.Takes(Quest(true, 200f, 5), new List<HookRules.Candidate>(), 4));
			Assert.True(HookRules.Takes(Quest(false, 200f, 3), new List<HookRules.Candidate> { Quest(true, 200f, 5) }, 4));
			Assert.False(HookRules.Takes(Quest(true, HookRules.LeastSaved - 1f, 4), new List<HookRules.Candidate>(), 16));
			Assert.True(HookRules.Takes(Quest(false, 200f, 0), new List<HookRules.Candidate>(), 0));
		}

		/// <summary>
		/// Checks that a raid leaves its extras at home only while the hooks cover its own number but not them
		/// </summary>
		/// <param name="size">How many could go</param>
		/// <param name="free">How many hooks there are</param>
		/// <param name="expected">How many go</param>
		[Theory]
		[InlineData(5, 4, 4)]
		[InlineData(5, 3, 5)]
		[InlineData(5, 0, 5)]
		[InlineData(5, 16, 5)]
		[InlineData(4, 4, 4)]
		public void ARaidLeavesExtrasHomeToGoWithHooks(int size, int free, int expected)
		{
			Assert.Equal(expected, HookRules.Party(size, 4, free));
		}

		/// <summary>
		/// Checks that a hook wears by the throw, a part of one counting as a whole
		/// </summary>
		[Fact]
		public void WearsByTheThrow()
		{
			Assert.Equal(0f, HookRules.Wear(0f, 1f));
			Assert.Equal(1f, HookRules.Wear(5f, 1f));
			Assert.Equal(100f, HookRules.Wear(100f * HookRules.MetersPerThrow, 1f));
			Assert.Equal(50f, HookRules.Wear(100f * HookRules.MetersPerThrow, 0.5f));
		}

		/// <summary>
		/// Checks that the hooks out on a quest are those of its vikings who have left home, none while it waits
		/// </summary>
		[Fact]
		public void CountsTheHooksAway()
		{
			QuestRecord record = new QuestRecord { Phase = QuestPhase.Leaving };
			record.Members.AddRange(new[] { "a", "b", "c" });
			record.Hooks.AddRange(new[] { true, true, false });
			List<QuestRecord> records = new List<QuestRecord> { record };
			Assert.Equal(1, HookRules.Away(records, new HashSet<string> { "a" }));
			record.Phase = QuestPhase.Away;
			Assert.Equal(2, HookRules.Away(records, new HashSet<string>()));
			record.Phase = QuestPhase.Waiting;
			Assert.Equal(0, HookRules.Away(records, new HashSet<string>()));
		}
	}
}
