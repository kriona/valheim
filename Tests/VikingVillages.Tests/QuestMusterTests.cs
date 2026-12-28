using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a quest's vikings leave together, wait for each other or call the quest off
	/// </summary>
	public class QuestMusterTests
	{
		/// <summary>
		/// Everything a viking that's ready to leave has done
		/// </summary>
		private const QuestMuster.PackState AllDone = QuestMuster.PackState.Started | QuestMuster.PackState.HasSpend | QuestMuster.PackState.HasTool | QuestMuster.PackState.HasFood | QuestMuster.PackState.Packed | QuestMuster.PackState.There;

		/// <summary>
		/// Makes a viking on a quest
		/// </summary>
		/// <param name="id">Its GUID</param>
		/// <param name="without">What it hasn't done of all a viking that's ready has</param>
		/// <returns>The viking</returns>
		private static QuestMuster.Member Viking(string id, QuestMuster.PackState without = QuestMuster.PackState.None)
		{
			return(new QuestMuster.Member { Id = id, State = AllDone & ~without });
		}

		/// <summary>
		/// Works out what vikings on a quest that spends nothing and takes no tool do
		/// </summary>
		/// <param name="fights">Whether the quest fights</param>
		/// <param name="timeUp">Whether their time is up</param>
		/// <param name="members">The vikings</param>
		/// <returns>What they do</returns>
		private static QuestMuster.Verdict Decide(bool fights, bool timeUp, params QuestMuster.Member[] members)
		{
			return(QuestMuster.Decide(new List<QuestMuster.Member>(members), fights, timeUp, false, false));
		}

		/// <summary>
		/// Checks that how far a viking has got is read back from its note, and that a note for another quest, or none,
		/// says it hasn't started
		/// </summary>
		[Fact]
		public void NotesAreReadBackForTheirOwnQuest()
		{
			string note = QuestMuster.Encode("quest|1", QuestMuster.PackState.Started | QuestMuster.PackState.There);
			Assert.Equal(QuestMuster.PackState.Started | QuestMuster.PackState.There, QuestMuster.Decode(note, "quest|1"));
			Assert.Equal(QuestMuster.PackState.None, QuestMuster.Decode(note, "quest|2"));
			Assert.Equal(QuestMuster.PackState.None, QuestMuster.Decode("", "quest|1"));
			Assert.Equal(QuestMuster.PackState.None, QuestMuster.Decode(null, "quest|1"));
			Assert.Equal(QuestMuster.PackState.None, QuestMuster.Decode("quest|1|x", "quest|1"));
		}

		/// <summary>
		/// Checks that they all go as soon as the last of them is ready, and one alone as soon as it is
		/// </summary>
		[Fact]
		public void TheyGoOnceAllAreReady()
		{
			QuestMuster.Verdict verdict = Decide(true, false, Viking("Alice"), Viking("Jane"));
			Assert.Equal(QuestMuster.Call.Go, verdict.Call);
			Assert.Empty(verdict.LeftBehind);
			Assert.Equal(QuestMuster.Call.Go, Decide(true, false, Viking("Alice")).Call);
		}

		/// <summary>
		/// Checks that those who are ready wait while another isn't, until their time is up
		/// </summary>
		/// <param name="without">What the other hasn't done, as its PackState's number</param>
		[Theory]
		[InlineData((int)QuestMuster.PackState.There)]
		[InlineData((int)QuestMuster.PackState.Packed)]
		[InlineData((int)QuestMuster.PackState.HasFood)]
		[InlineData((int)AllDone)]
		public void TheyWaitForTheLastOne(int without)
		{
			Assert.Equal(QuestMuster.Call.Wait, Decide(true, false, Viking("Alice"), Viking("Jane", (QuestMuster.PackState)without)).Call);
		}

		/// <summary>
		/// Checks that one that's missing or frozen is waited for too, as it may come back
		/// </summary>
		[Fact]
		public void TheyWaitForOneThatsAway()
		{
			QuestMuster.Member missing = Viking("Jane");
			missing.Here = false;
			Assert.Equal(QuestMuster.Call.Wait, Decide(false, false, Viking("Alice"), missing).Call);
			QuestMuster.Member frozen = Viking("Jane");
			frozen.Frozen = true;
			Assert.Equal(QuestMuster.Call.Wait, Decide(false, false, Viking("Alice"), frozen).Call);
		}

		/// <summary>
		/// Checks that with their time up, one that's stuck on its way or still short of a mead or second food goes along
		/// </summary>
		[Fact]
		public void OneThatsStuckGoesWhenTimeIsUp()
		{
			QuestMuster.Verdict verdict = Decide(true, true, Viking("Alice"), Viking("Jane", QuestMuster.PackState.There | QuestMuster.PackState.Packed));
			Assert.Equal(QuestMuster.Call.Go, verdict.Call);
			Assert.Empty(verdict.LeftBehind);
		}

		/// <summary>
		/// Checks that with their time up, those missing, frozen or not packing yet are left behind
		/// </summary>
		[Fact]
		public void ThoseWhoCantGoAreLeftBehind()
		{
			QuestMuster.Member missing = Viking("missing");
			missing.Here = false;
			QuestMuster.Member frozen = Viking("frozen");
			frozen.Frozen = true;
			QuestMuster.Verdict verdict = Decide(false, true, missing, Viking("Alice"), frozen, Viking("asleep", AllDone));
			Assert.Equal(QuestMuster.Call.Go, verdict.Call);
			Assert.Equal(new[] { "missing", "frozen", "asleep" }, verdict.LeftBehind);
		}

		/// <summary>
		/// Checks that the quest is called off when one of two buyers hasn't its coins, naming who
		/// </summary>
		[Fact]
		public void CalledOffWithoutTheCoins()
		{
			QuestMuster.Member alice = Viking("Alice");
			alice.BringsSpend = true;
			QuestMuster.Member jane = Viking("Jane", QuestMuster.PackState.HasSpend | QuestMuster.PackState.Packed);
			jane.BringsSpend = true;
			List<QuestMuster.Member> members = new List<QuestMuster.Member> { alice, jane };
			Assert.Equal(QuestMuster.Call.Wait, QuestMuster.Decide(members, false, false, true, false).Call);
			QuestMuster.Verdict verdict = QuestMuster.Decide(members, false, true, true, false);
			Assert.Equal(QuestMuster.Call.CallOff, verdict.Call);
			Assert.Equal(QuestMuster.Lack.Spend, verdict.Lack);
			Assert.Equal("Jane", verdict.Who);
		}

		/// <summary>
		/// Checks that the quest is called off when one lacks the tool it's to bring
		/// </summary>
		[Fact]
		public void CalledOffWithoutATool()
		{
			QuestMuster.Member jane = Viking("Jane", QuestMuster.PackState.HasTool | QuestMuster.PackState.Packed);
			jane.BringsTool = true;
			QuestMuster.Verdict verdict = QuestMuster.Decide(new List<QuestMuster.Member> { Viking("Alice"), jane }, false, true, false, true);
			Assert.Equal(QuestMuster.Call.CallOff, verdict.Call);
			Assert.Equal(QuestMuster.Lack.Tool, verdict.Lack);
			Assert.Equal("Jane", verdict.Who);
		}

		/// <summary>
		/// Checks that having no food at all calls off a quest that fights, and no other
		/// </summary>
		[Fact]
		public void OnlyAFightNeedsFood()
		{
			QuestMuster.Member hungry = Viking("Jane", QuestMuster.PackState.HasFood);
			QuestMuster.Verdict verdict = Decide(true, true, Viking("Alice"), hungry);
			Assert.Equal(QuestMuster.Call.CallOff, verdict.Call);
			Assert.Equal(QuestMuster.Lack.Food, verdict.Lack);
			Assert.Equal("Jane", verdict.Who);
			Assert.Equal(QuestMuster.Call.Go, Decide(false, true, Viking("Alice"), hungry).Call);
		}

		/// <summary>
		/// Checks that the quest is called off when the one carrying what it spends can't go, as the others would have
		/// nothing to spend
		/// </summary>
		[Fact]
		public void CalledOffWhenThePurseStaysHome()
		{
			QuestMuster.Member purse = Viking("Jane");
			purse.BringsSpend = true;
			purse.Frozen = true;
			QuestMuster.Verdict verdict = QuestMuster.Decide(new List<QuestMuster.Member> { Viking("Alice"), purse }, false, true, true, false);
			Assert.Equal(QuestMuster.Call.CallOff, verdict.Call);
			Assert.Equal(QuestMuster.Lack.Spend, verdict.Lack);
			Assert.Equal("", verdict.Who);
		}

		/// <summary>
		/// Checks that a quest whose work takes a tool goes while anyone going has one, from a chest or their own, and is
		/// called off when nobody has
		/// </summary>
		[Fact]
		public void OneToolIsEnoughForTheWork()
		{
			QuestMuster.Member digger = Viking("Jane");
			digger.BringsTool = true;
			digger.Here = false;
			QuestMuster.Member alice = Viking("Alice");
			List<QuestMuster.Member> members = new List<QuestMuster.Member> { alice, digger };
			QuestMuster.Verdict verdict = QuestMuster.Decide(members, false, true, false, true);
			Assert.Equal(QuestMuster.Call.CallOff, verdict.Call);
			Assert.Equal(QuestMuster.Lack.Tool, verdict.Lack);
			alice.OwnsTool = true;
			Assert.Equal(QuestMuster.Call.Go, QuestMuster.Decide(members, false, true, false, true).Call);
		}

		/// <summary>
		/// Checks that the quest is called off when nobody can go
		/// </summary>
		[Fact]
		public void CalledOffWhenNobodyCanGo()
		{
			QuestMuster.Verdict verdict = Decide(false, true, Viking("Alice", AllDone), Viking("Jane", AllDone));
			Assert.Equal(QuestMuster.Call.CallOff, verdict.Call);
			Assert.Equal(QuestMuster.Lack.Nobody, verdict.Lack);
		}
	}
}
