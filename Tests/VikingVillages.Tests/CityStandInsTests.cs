using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who stands in for a city's dead Farmers, Chef and Baker until new ones come (see CityStandIns)
	/// </summary>
	public class CityStandInsTests
	{
		/// <summary>
		/// Makes a viking free to stand in from a group
		/// </summary>
		/// <param name="group">The group</param>
		/// <param name="gate">The gate it guards, or -1</param>
		/// <param name="day">The profession it took up for the day</param>
		/// <returns>The viking</returns>
		private static CityStandIns.Candidate Free(CityStandIns.Group group, int gate = -1, CityProfessions.Profession day = CityProfessions.Profession.None)
		{
			return(new CityStandIns.Candidate { Group = group, Day = day, Gate = gate, StandingIn = CityProfessions.Profession.None, Held = CityStandIns.Group.None, HeldGate = -1 });
		}

		/// <summary>
		/// Makes a viking already standing in
		/// </summary>
		/// <param name="profession">What it stands in for</param>
		/// <param name="held">The group it was picked from</param>
		/// <param name="keeps">Whether it may go on</param>
		/// <param name="gate">The gate it guarded, or -1</param>
		/// <returns>The viking</returns>
		private static CityStandIns.Candidate Standing(CityProfessions.Profession profession, CityStandIns.Group held, bool keeps = true, int gate = -1)
		{
			return(new CityStandIns.Candidate { Group = CityStandIns.Group.None, Day = CityProfessions.Profession.None, Gate = -1, StandingIn = profession, Held = held, HeldGate = gate, Keeps = keeps });
		}

		/// <summary>
		/// Makes how many of each profession a city is short of
		/// </summary>
		/// <param name="farmers">Farmers</param>
		/// <param name="chef">Chefs</param>
		/// <param name="baker">Bakers</param>
		/// <returns>How many, by profession</returns>
		private static Dictionary<CityProfessions.Profession, int> Short(int farmers, int chef, int baker)
		{
			return(new Dictionary<CityProfessions.Profession, int>
			{
				{ CityProfessions.Profession.Farmer, farmers },
				{ CityProfessions.Profession.Chef, chef },
				{ CityProfessions.Profession.Baker, baker }
			});
		}

		/// <summary>
		/// Finds the change the plan makes to a viking
		/// </summary>
		/// <param name="changes">The plan's changes</param>
		/// <param name="index">The viking</param>
		/// <returns>The change, or null when there's none</returns>
		private static CityStandIns.Change? ChangeOf(List<CityStandIns.Change> changes, int index)
		{
			foreach (CityStandIns.Change change in changes)
			{
				if (change.Index == index)
				{
					return(change);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks that the city is short of each profession by how many of its NPC vikings have it, never below none
		/// </summary>
		[Fact]
		public void CountsMissing()
		{
			List<CityProfessions.Profession> own = new List<CityProfessions.Profession>
			{
				CityProfessions.Profession.Farmer,
				CityProfessions.Profession.Farmer,
				CityProfessions.Profession.Baker,
				CityProfessions.Profession.Baker,
				CityProfessions.Profession.Brewer
			};
			Dictionary<CityProfessions.Profession, int> missing = CityStandIns.Missing(CityKind.Plains, own);
			Assert.Equal(2, missing[CityProfessions.Profession.Farmer]);
			Assert.Equal(1, missing[CityProfessions.Profession.Chef]);
			Assert.Equal(0, missing[CityProfessions.Profession.Baker]);
		}

		/// <summary>
		/// Checks that the most wanted group stands in, in the order of the list
		/// </summary>
		[Fact]
		public void PicksTheMostWantedGroup()
		{
			List<CityStandIns.Candidate> vikings = new List<CityStandIns.Candidate>
			{
				Free(CityStandIns.Group.Merchant),
				Free(CityStandIns.Group.GateGuard, 0),
				Free(CityStandIns.Group.Brewer),
				Free(CityStandIns.Group.Tavernkeeper),
				Free(CityStandIns.Group.None)
			};
			List<CityStandIns.Change> changes = CityStandIns.Plan(CityKind.Plains, vikings, Short(0, 1, 0));
			Assert.Single(changes);
			Assert.Equal(2, changes[0].Index);
			Assert.Equal(CityProfessions.Profession.Chef, changes[0].To);
			Assert.Equal(CityStandIns.Group.Brewer, changes[0].Group);
		}

		/// <summary>
		/// Checks that with too few to go round, the profession the city is shortest of by its share is covered first -
		/// its only Chef before one of its 4 Farmers
		/// </summary>
		[Fact]
		public void CoversTheShortestFirst()
		{
			List<CityStandIns.Candidate> vikings = new List<CityStandIns.Candidate> { Free(CityStandIns.Group.Smith) };
			List<CityStandIns.Change> changes = CityStandIns.Plan(CityKind.Plains, vikings, Short(1, 1, 0));
			Assert.Single(changes);
			Assert.Equal(CityProfessions.Profession.Chef, changes[0].To);
		}

		/// <summary>
		/// Checks that a PC viking helping out as a Farmer for the day stands in as one ahead of another helping out
		/// </summary>
		[Fact]
		public void PrefersOneAlreadyAtTheWork()
		{
			List<CityStandIns.Candidate> vikings = new List<CityStandIns.Candidate>
			{
				Free(CityStandIns.Group.HelpingOut, -1, CityProfessions.Profession.Hunter),
				Free(CityStandIns.Group.HelpingOut, -1, CityProfessions.Profession.Farmer)
			};
			List<CityStandIns.Change> changes = CityStandIns.Plan(CityKind.Plains, vikings, Short(1, 0, 0));
			Assert.Single(changes);
			Assert.Equal(1, changes[0].Index);
		}

		/// <summary>
		/// Checks that at most one gate guard from each gate stands in
		/// </summary>
		[Fact]
		public void TakesOneGuardFromEachGate()
		{
			List<CityStandIns.Candidate> vikings = new List<CityStandIns.Candidate>
			{
				Free(CityStandIns.Group.GateGuard, 0),
				Free(CityStandIns.Group.GateGuard, 0),
				Free(CityStandIns.Group.GateGuard, 1),
				Standing(CityProfessions.Profession.Farmer, CityStandIns.Group.GateGuard, true, 2),
				Free(CityStandIns.Group.GateGuard, 2)
			};
			List<CityStandIns.Change> changes = CityStandIns.Plan(CityKind.Plains, vikings, Short(4, 0, 0));
			Assert.Equal(2, changes.Count);
			Assert.NotNull(ChangeOf(changes, 0));
			Assert.Equal(0, ChangeOf(changes, 0).Value.Gate);
			Assert.Null(ChangeOf(changes, 1));
			Assert.Equal(1, ChangeOf(changes, 2).Value.Gate);
			Assert.Null(ChangeOf(changes, 4));
		}

		/// <summary>
		/// Checks that once the city has its own again, the least wanted stand-in stops and the rest go on
		/// </summary>
		[Fact]
		public void StopsWhenReplaced()
		{
			List<CityStandIns.Candidate> vikings = new List<CityStandIns.Candidate>
			{
				Standing(CityProfessions.Profession.Farmer, CityStandIns.Group.Merchant),
				Standing(CityProfessions.Profession.Farmer, CityStandIns.Group.Adventurer),
				Standing(CityProfessions.Profession.Chef, CityStandIns.Group.Brewer)
			};
			List<CityStandIns.Change> changes = CityStandIns.Plan(CityKind.Plains, vikings, Short(1, 0, 0));
			Assert.Equal(2, changes.Count);
			Assert.Equal(CityProfessions.Profession.None, ChangeOf(changes, 0).Value.To);
			Assert.Equal(CityStandIns.Reason.Replaced, ChangeOf(changes, 0).Value.Why);
			Assert.Null(ChangeOf(changes, 1));
			Assert.Equal(CityStandIns.Reason.Replaced, ChangeOf(changes, 2).Value.Why);
		}

		/// <summary>
		/// Checks that a stand-in that can't go on stops and the next most wanted takes its place
		/// </summary>
		[Fact]
		public void ReplacesOneThatCantGoOn()
		{
			List<CityStandIns.Candidate> vikings = new List<CityStandIns.Candidate>
			{
				Standing(CityProfessions.Profession.Baker, CityStandIns.Group.Jarl, false),
				Free(CityStandIns.Group.Smith)
			};
			List<CityStandIns.Change> changes = CityStandIns.Plan(CityKind.Plains, vikings, Short(0, 0, 1));
			Assert.Equal(2, changes.Count);
			Assert.Equal(CityStandIns.Reason.Unfit, ChangeOf(changes, 0).Value.Why);
			Assert.Equal(CityProfessions.Profession.Baker, ChangeOf(changes, 1).Value.To);
		}

		/// <summary>
		/// Checks that one free in a higher group takes over from a stand-in of a lower one, but never from one of its
		/// own group
		/// </summary>
		[Fact]
		public void HigherGroupTakesOver()
		{
			List<CityStandIns.Candidate> vikings = new List<CityStandIns.Candidate>
			{
				Standing(CityProfessions.Profession.Chef, CityStandIns.Group.Merchant),
				Standing(CityProfessions.Profession.Farmer, CityStandIns.Group.Tavernkeeper),
				Free(CityStandIns.Group.Tavernkeeper),
				Free(CityStandIns.Group.HelpingOut)
			};
			List<CityStandIns.Change> changes = CityStandIns.Plan(CityKind.Plains, vikings, Short(1, 1, 0));
			Assert.Equal(2, changes.Count);
			Assert.Equal(CityStandIns.Reason.TakenOver, ChangeOf(changes, 0).Value.Why);
			Assert.Equal(CityProfessions.Profession.Chef, ChangeOf(changes, 3).Value.To);
			Assert.Null(ChangeOf(changes, 1));
			Assert.Null(ChangeOf(changes, 2));
		}

		/// <summary>
		/// Checks that nothing changes while every place is covered by the most wanted free
		/// </summary>
		[Fact]
		public void KeepsAStablePlan()
		{
			List<CityStandIns.Candidate> vikings = new List<CityStandIns.Candidate>
			{
				Standing(CityProfessions.Profession.Chef, CityStandIns.Group.Adventurer),
				Free(CityStandIns.Group.Adventurer),
				Free(CityStandIns.Group.Merchant)
			};
			Assert.Empty(CityStandIns.Plan(CityKind.Plains, vikings, Short(0, 1, 0)));
		}
	}
}
