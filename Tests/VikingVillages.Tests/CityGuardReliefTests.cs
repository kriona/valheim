using System.Collections.Generic;
using Xunit;
using Post = VikingVillages.CityGuardRelief.Post;
using Profession = VikingVillages.CityProfessions.Profession;
using Reliever = VikingVillages.CityGuardRelief.Reliever;
using Shift = VikingVillages.CityProfessions.Shift;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a city's Watch and Farm Guards going for their own pockets, and of the Adventurers taking over
	/// their work (see CityGuardRelief)
	/// </summary>
	public class CityGuardReliefTests
	{
		/// <summary>
		/// A Viking in line for a trip for pockets
		/// </summary>
		private class Candidate
		{
			public string Name;
			public Profession Profession;
			public bool Lacks;
			public bool Free = true;
		}

		/// <summary>
		/// Makes a Viking in line
		/// </summary>
		/// <param name="name">Their name</param>
		/// <param name="profession">Their profession</param>
		/// <param name="lacks">Whether they lack the pockets</param>
		/// <returns>The Viking</returns>
		private static Candidate Waiting(string name, Profession profession, bool lacks)
		{
			return(new Candidate { Name = name, Profession = profession, Lacks = lacks });
		}

		/// <summary>
		/// Names those left in line for a trip for pockets, in order
		/// </summary>
		/// <param name="mayLeave">Whether a guard may leave</param>
		/// <param name="pays">How many pockets the coins pay for</param>
		/// <param name="line">The line</param>
		/// <returns>The names, with commas between them</returns>
		private static string Line(bool mayLeave, int pays, params Candidate[] line)
		{
			List<Candidate> left = CityGuardRelief.InLine(new List<Candidate>(line), (Candidate viking) => CityGuardRelief.IsGuard(viking.Profession), (Candidate viking) => viking.Lacks, (Candidate viking) => viking.Profession == Profession.Adventurer && viking.Free, mayLeave, pays);
			return(string.Join(",", left.ConvertAll((Candidate viking) => viking.Name)));
		}

		/// <summary>
		/// Makes the place of a Watch viking
		/// </summary>
		/// <param name="guard">The guard's GUID</param>
		/// <param name="shift">The guard's shift</param>
		/// <returns>The place</returns>
		private static Post Watch(string guard, Shift shift = Shift.Night)
		{
			return(new Post { Guard = guard, Profession = Profession.Watch, Shift = shift });
		}

		/// <summary>
		/// Makes the place of a Farm Guard
		/// </summary>
		/// <param name="guard">The guard's GUID</param>
		/// <returns>The place</returns>
		private static Post FarmGuard(string guard)
		{
			return(new Post { Guard = guard, Profession = Profession.FarmGuard });
		}

		/// <summary>
		/// Makes an Adventurer standing in for a guard
		/// </summary>
		/// <param name="post">The guard's place</param>
		/// <param name="keeps">Whether they may go on</param>
		/// <returns>The Adventurer</returns>
		private static Reliever Holding(Post post, bool keeps = true)
		{
			return(new Reliever { Holding = post, Keeps = keeps });
		}

		/// <summary>
		/// Makes the places of several of the Night shift
		/// </summary>
		/// <param name="count">How many</param>
		/// <returns>The places</returns>
		private static List<Post> NightShift(int count)
		{
			List<Post> posts = new List<Post>();
			for (int i = 0; i < count; i++)
			{
				posts.Add(Watch("night" + i));
			}
			return(posts);
		}

		/// <summary>
		/// Describes the plan's changes - each Viking's index with the guard they take over from, or why they stop
		/// </summary>
		/// <param name="vikings">The Vikings</param>
		/// <param name="away">The guards away</param>
		/// <param name="here">The guards at home</param>
		/// <returns>The changes, with commas between them</returns>
		private static string Plan(List<Reliever> vikings, List<Post> away, List<Post> here)
		{
			return(string.Join(",", CityGuardRelief.Plan(CityKind.Plains, vikings, away, here).ConvertAll((CityGuardRelief.Change change) => change.Index + ":" + (change.Starts ? change.To.Guard : change.Why.ToString()))));
		}

		/// <summary>
		/// Checks that a guard stays home through a raid, while food is very low and while another is away
		/// </summary>
		[Theory]
		[InlineData(false, false, false, true)]
		[InlineData(true, false, false, false)]
		[InlineData(false, true, false, false)]
		[InlineData(false, false, true, false)]
		public void GuardsLeaveOnlyWhenTheCityIsSafe(bool raid, bool veryLow, bool otherAway, bool leaves)
		{
			Assert.Equal(leaves, CityGuardRelief.MayLeave(raid, veryLow, otherAway));
		}

		/// <summary>
		/// Checks that only the first guard who lacks the pockets goes, with the last free Adventurer left home
		/// </summary>
		[Fact]
		public void OneGuardGoesAndAnAdventurerStaysHome()
		{
			Candidate[] line = { Waiting("Alice", Profession.Adventurer, false), Waiting("Jane", Profession.Adventurer, false), Waiting("hunter", Profession.Hunter, true), Waiting("done", Profession.Watch, false), Waiting("watch", Profession.Watch, true), Waiting("farm", Profession.FarmGuard, true) };
			Assert.Equal("Alice,hunter,watch", Line(true, 5, line));
			Assert.Equal("Alice,Jane,hunter", Line(false, 5, line));
			// The coins only reach the Hunter
			Assert.Equal("Alice,Jane,hunter", Line(true, 1, line));
		}

		/// <summary>
		/// Checks that a guard stays home when every Adventurer needs pockets too, or is busy
		/// </summary>
		[Fact]
		public void NoGuardGoesWithoutAnAdventurerToTakeOver()
		{
			Candidate busy = Waiting("Jane", Profession.Adventurer, false);
			busy.Free = false;
			Assert.Equal("Alice", Line(true, 5, Waiting("Alice", Profession.Adventurer, true), Waiting("watch", Profession.Watch, true)));
			Assert.Equal("Jane", Line(true, 5, busy, Waiting("watch", Profession.Watch, true)));
			Assert.Equal("", Line(true, 5, Waiting("watch", Profession.Watch, true)));
		}

		/// <summary>
		/// Checks that a free Adventurer takes over from a guard as they leave, and goes on while they're away
		/// </summary>
		[Fact]
		public void AnAdventurerTakesOverWhileAGuardIsAway()
		{
			List<Post> away = new List<Post> { Watch("night0") };
			Assert.Equal("1:night0", Plan(new List<Reliever> { new Reliever(), new Reliever { Free = true }, new Reliever { Free = true } }, away, NightShift(6)));
			Assert.Equal("", Plan(new List<Reliever> { Holding(Watch("night0")), new Reliever { Free = true } }, away, NightShift(6).GetRange(1, 5)));
			Assert.Equal("", Plan(new List<Reliever> { new Reliever() }, away, NightShift(6)));
		}

		/// <summary>
		/// Checks that the Adventurer goes back to their own work once the guard is home
		/// </summary>
		[Fact]
		public void TheAdventurerStopsOnceTheGuardIsHome()
		{
			Assert.Equal("0:Replaced", Plan(new List<Reliever> { Holding(Watch("night0")) }, new List<Post>(), NightShift(6)));
			// Home to a shift that's short of another
			Assert.Equal("0:Replaced", Plan(new List<Reliever> { Holding(Watch("night0")) }, new List<Post>(), NightShift(3)));
		}

		/// <summary>
		/// Checks that the Adventurer goes on for a guard who died until a new one of the same shift has come
		/// </summary>
		[Fact]
		public void TheAdventurerGoesOnForADeadGuardUntilANewOneComes()
		{
			List<Post> here = NightShift(5);
			here.Add(Watch("day", Shift.Day));
			Assert.Equal("", Plan(new List<Reliever> { Holding(Watch("dead")) }, new List<Post>(), here));
			here.Add(Watch("new"));
			Assert.Equal("0:Replaced", Plan(new List<Reliever> { Holding(Watch("dead")) }, new List<Post>(), here));
			Assert.Equal("", Plan(new List<Reliever> { Holding(FarmGuard("dead")) }, new List<Post>(), new List<Post> { FarmGuard("other") }));
			Assert.Equal("0:Replaced", Plan(new List<Reliever> { Holding(FarmGuard("dead")) }, new List<Post>(), new List<Post> { FarmGuard("other"), FarmGuard("new") }));
		}

		/// <summary>
		/// Checks that another Adventurer takes over from one who died or can't go on, whether the guard is away or died
		/// </summary>
		[Fact]
		public void AnotherAdventurerTakesOverFromOneWhoCantGoOn()
		{
			List<Post> away = new List<Post> { FarmGuard("guard") };
			List<Post> here = new List<Post> { FarmGuard("other") };
			Assert.Equal("0:guard", Plan(new List<Reliever> { new Reliever { Free = true } }, away, here));
			Assert.Equal("0:Unfit,1:guard", Plan(new List<Reliever> { Holding(FarmGuard("guard"), false), new Reliever { Free = true } }, away, here));
			Assert.Equal("0:Unfit,1:guard", Plan(new List<Reliever> { Holding(FarmGuard("guard"), false), new Reliever { Free = true } }, new List<Post>(), here));
		}

		/// <summary>
		/// Checks that a guard and the Adventurer standing in for them share a place, so the others keep theirs
		/// </summary>
		[Fact]
		public void AGuardAndTheirStandInShareAPlace()
		{
			List<string> all = CityGuardRelief.InOrder(new List<string> { "c", "a", "b" });
			Assert.Equal(new[] { "a", "b", "c" }, all);
			Assert.Equal(all, CityGuardRelief.InOrder(new List<string> { "b", "c", "b", "a" }));
		}

		/// <summary>
		/// Checks how many places of each kind of guard a city has
		/// </summary>
		[Fact]
		public void CountsTheGuardsPlaces()
		{
			Assert.Equal(6, CityGuardRelief.PlacesOf(CityKind.Plains, Profession.Watch));
			Assert.Equal(2, CityGuardRelief.PlacesOf(CityKind.Plains, Profession.FarmGuard));
		}
	}
}
