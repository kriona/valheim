using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which piece of gear a village works toward - an upgrade or a lining with everything it takes at hand is left
	/// to its owner with its materials set aside, and the goal stays the same from one look to the next
	/// </summary>
	public class GoalPickTests
	{
		/// <summary>
		/// Makes a book where every material the tests use is gathered
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook MakeBook()
		{
			ResourceBook book = new ResourceBook();
			foreach (string item in new[] { "Root", "LoxPelt", "Silver", "Iron" })
			{
				book.Add(item, new ResourceSource { Kind = SourceKind.Gather });
			}
			return(book);
		}

		/// <summary>
		/// Makes what a village with a forge has
		/// </summary>
		/// <param name="stock">Each item and how many</param>
		/// <returns>What it has</returns>
		private static VillageHoldings Holdings(params (string, int)[] stock)
		{
			VillageHoldings holdings = new VillageHoldings();
			holdings.Put(VillageLife.StationNeed("forge", 1), 1);
			foreach ((string item, int count) in stock)
			{
				holdings.Put(item, count);
			}
			return(holdings);
		}

		/// <summary>
		/// Makes a piece a viking could work toward, made at the forge
		/// </summary>
		/// <param name="prefab">The piece, named the way a goal is</param>
		/// <param name="quality">The quality</param>
		/// <param name="needs">Each item it takes and how many</param>
		/// <returns>The candidate</returns>
		private static VillageLife.GoalCandidate Candidate(string prefab, int quality, params (string, int)[] needs)
		{
			VillageLife.GoalCandidate candidate = new VillageLife.GoalCandidate { Prefab = prefab, Quality = quality };
			candidate.Needs.Add(new KeyValuePair<string, int>(VillageLife.StationNeed("forge", 1), 1));
			foreach ((string item, int count) in needs)
			{
				candidate.Needs.Add(new KeyValuePair<string, int>(item, count));
			}
			return(candidate);
		}

		/// <summary>
		/// Checks that an upgrade at hand is passed over, and the next one sharing a material is short of only what isn't
		/// set aside, with the station both use still counted
		/// </summary>
		[Fact]
		public void UpgradeAtHandIsLeftToItsOwner()
		{
			List<VillageLife.GoalCandidate> passed = new List<VillageLife.GoalCandidate>();
			VillageLife.GoalCandidate[] candidates = { Candidate("ArmorLoxChest", 2, ("Root", 5)), Candidate("ArmorLoxLegs", 2, ("Root", 5)) };
			VillageLife.GoalCandidate goal = VillageLife.PlanGoal(MakeBook(), Holdings(("Root", 8)), candidates, false, "", passed, out PlanStep step);
			Assert.Equal("ArmorLoxLegs", goal.Prefab);
			Assert.Equal(StepKind.Gather, step.Kind);
			Assert.Equal(2, step.Amount);
			Assert.Equal("ArmorLoxChest:2", VillageLife.WritePassed(passed));
		}

		/// <summary>
		/// Checks that a lining at hand is passed over too
		/// </summary>
		[Fact]
		public void LiningAtHandIsLeftToItsOwner()
		{
			List<VillageLife.GoalCandidate> passed = new List<VillageLife.GoalCandidate>();
			VillageLife.GoalCandidate[] candidates = { Candidate("line:SwordIron", 1, ("Silver", 2)), Candidate("ArmorLoxLegs", 2, ("Root", 5)) };
			Assert.Equal("ArmorLoxLegs", VillageLife.PlanGoal(MakeBook(), Holdings(("Silver", 2)), candidates, false, "", passed, out PlanStep _).Prefab);
			Assert.Equal("line:SwordIron:1", VillageLife.WritePassed(passed));
		}

		/// <summary>
		/// Checks that the same upgrade for a second viking isn't gathered for while the first's is at hand
		/// </summary>
		[Fact]
		public void SamePieceOnAnotherVikingIsSkipped()
		{
			List<VillageLife.GoalCandidate> passed = new List<VillageLife.GoalCandidate>();
			VillageLife.GoalCandidate[] candidates = { Candidate("ArmorLoxChest", 2, ("Root", 5)), Candidate("ArmorLoxChest", 2, ("Root", 5)), Candidate("CapeLox", 2, ("LoxPelt", 3)) };
			Assert.Equal("CapeLox", VillageLife.PlanGoal(MakeBook(), Holdings(("Root", 5)), candidates, false, "", passed, out PlanStep _).Prefab);
			Assert.Single(passed);
		}

		/// <summary>
		/// Checks that a new piece at hand is the goal, which a city's Smith crafts it from
		/// </summary>
		[Fact]
		public void NewPieceAtHandStaysTheGoal()
		{
			List<VillageLife.GoalCandidate> passed = new List<VillageLife.GoalCandidate>();
			VillageLife.GoalCandidate[] candidates = { Candidate("SwordIron", 1, ("Iron", 20)), Candidate("ArmorLoxLegs", 2, ("Root", 5)) };
			Assert.Equal("SwordIron", VillageLife.PlanGoal(MakeBook(), Holdings(("Iron", 60)), candidates, true, "", passed, out PlanStep step).Prefab);
			Assert.Equal(StepKind.Ready, step.Kind);
			Assert.Empty(passed);
		}

		/// <summary>
		/// Checks that a city's upgrade at hand only by using the iron kept for tools stays the goal, while one past it,
		/// or any in a village that isn't a city, is left to its owner
		/// </summary>
		/// <param name="iron">The iron at hand</param>
		/// <param name="city">Whether it's a city</param>
		/// <param name="expected">The goal</param>
		[Theory]
		[InlineData(29, true, "SwordIron")]
		[InlineData(30, true, "ArmorLoxLegs")]
		[InlineData(10, false, "ArmorLoxLegs")]
		public void UpgradeUsingTheReserveStaysTheGoal(int iron, bool city, string expected)
		{
			VillageLife.GoalCandidate[] candidates = { Candidate("SwordIron", 2, ("Iron", 10)), Candidate("ArmorLoxLegs", 2, ("Root", 5)) };
			Assert.Equal(expected, VillageLife.PlanGoal(MakeBook(), Holdings(("Iron", iron)), candidates, city, "", new List<VillageLife.GoalCandidate>(), out PlanStep _).Prefab);
		}

		/// <summary>
		/// Checks that with everything at hand, the current goal is kept, and the first is picked when it isn't among them
		/// </summary>
		/// <param name="current">The current goal</param>
		/// <param name="expected">The goal picked</param>
		/// <param name="left">What's left to its owner</param>
		[Theory]
		[InlineData("CapeLox:2", "CapeLox", "ArmorLoxChest:2")]
		[InlineData("", "ArmorLoxChest", "CapeLox:2")]
		public void EverythingAtHandKeepsTheGoal(string current, string expected, string left)
		{
			List<VillageLife.GoalCandidate> passed = new List<VillageLife.GoalCandidate>();
			VillageLife.GoalCandidate[] candidates = { Candidate("ArmorLoxChest", 2, ("Root", 5)), Candidate("CapeLox", 2, ("LoxPelt", 3)) };
			VillageLife.GoalCandidate goal = VillageLife.PlanGoal(MakeBook(), Holdings(("Root", 5), ("LoxPelt", 3)), candidates, false, current, passed, out PlanStep step);
			Assert.Equal(expected, goal.Prefab);
			Assert.Equal(StepKind.Ready, step.Kind);
			Assert.Equal(left, VillageLife.WritePassed(passed));
		}

		/// <summary>
		/// Checks that planning a goal again with the same materials gives the step it was picked with, rather than
		/// finding it at hand in what's set aside for the upgrade passed over
		/// </summary>
		[Fact]
		public void LookingAgainFindsTheSameStep()
		{
			ResourceBook book = MakeBook();
			List<VillageLife.GoalCandidate> passed = new List<VillageLife.GoalCandidate>();
			VillageLife.GoalCandidate[] candidates = { Candidate("ArmorLoxChest", 2, ("Root", 5)), Candidate("ArmorLoxLegs", 2, ("Root", 5)) };
			VillageLife.GoalCandidate goal = VillageLife.PlanGoal(book, Holdings(("Root", 5)), candidates, false, "", passed, out PlanStep step);
			for (int look = 0; look < 3; look++)
			{
				VillageHoldings holdings = Holdings(("Root", 5));
				passed = VillageLife.SetAsidePassed(book, holdings, passed, false);
				PlanStep again = ResourcePlanner.Next(book, holdings, goal.Needs);
				Assert.Single(passed);
				Assert.Equal(step.Describe(), again.Describe());
				Assert.False(VillageLife.LeftToOwner(goal, again, holdings, false));
			}
		}

		/// <summary>
		/// Checks that once an owner upgrades, nothing more is set aside for that upgrade, so the goal needs only what the
		/// materials left are short of
		/// </summary>
		[Fact]
		public void UpgradeNoLongerAtHandSetsNothingAside()
		{
			ResourceBook book = MakeBook();
			VillageHoldings holdings = Holdings(("Root", 3));
			Assert.Empty(VillageLife.SetAsidePassed(book, holdings, new List<VillageLife.GoalCandidate> { Candidate("ArmorLoxChest", 2, ("Root", 5)) }, false));
			Assert.Equal(3, holdings.Count("Root"));
		}

		/// <summary>
		/// Checks that the names written to a village's ZDO are read back, a lining's own colon included, and that text
		/// that can't be read gives nothing
		/// </summary>
		[Fact]
		public void PassedOverReadsBack()
		{
			List<VillageLife.GoalCandidate> passed = new List<VillageLife.GoalCandidate> { Candidate("ArmorLoxChest", 3), Candidate("line:SwordIron", 1) };
			List<KeyValuePair<string, int>> read = VillageLife.ReadPassed(VillageLife.WritePassed(passed));
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("ArmorLoxChest", 3), new KeyValuePair<string, int>("line:SwordIron", 1) }, read);
			Assert.Empty(VillageLife.ReadPassed(""));
			Assert.Empty(VillageLife.ReadPassed("ArmorLoxChest"));
		}
	}
}
