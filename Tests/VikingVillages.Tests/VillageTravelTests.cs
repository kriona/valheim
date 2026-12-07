using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests telling apart the kinds of wait a group handed to a client gives for not coming into its village yet
	/// </summary>
	public class VillageTravelTests
	{
		/// <summary>
		/// A hostile near where they come in is the same wait wherever it has moved to
		/// </summary>
		[Fact]
		public void HostileMovingAboutIsTheSameWait()
		{
			string before = "a hostile Deathsquito at (3790, 67, 2795), within 20m of where they come in at (3700, 46, 2654)";
			string after = "a hostile Deathsquito at (3776, 69, 2787), within 20m of where they come in at (3700, 46, 2654)";
			Assert.Equal("a hostile Deathsquito", VillageTravel.WaitKind(before));
			Assert.Equal(VillageTravel.WaitKind(before), VillageTravel.WaitKind(after));
		}

		/// <summary>
		/// Another kind of hostile is a new wait
		/// </summary>
		[Fact]
		public void AnotherHostileIsANewWait()
		{
			string squito = "a hostile Deathsquito at (3790, 67, 2795), within 20m of where they come in at (3700, 46, 2654)";
			string goblin = "a hostile Goblin at (3710, 46, 2660), within 20m of where they come in at (3700, 46, 2654)";
			Assert.NotEqual(VillageTravel.WaitKind(squito), VillageTravel.WaitKind(goblin));
		}

		/// <summary>
		/// The village-wide wait for a hostile drops the comma before where it is
		/// </summary>
		[Fact]
		public void VillageWideHostileDropsTheComma()
		{
			Assert.Equal("a hostile Lox in the village or within 10m of it", VillageTravel.WaitKind("a hostile Lox in the village or within 10m of it, at (3736, 60, 2803)"));
		}

		/// <summary>
		/// A reason naming no place is its own kind, and no reason is an empty one
		/// </summary>
		[Fact]
		public void ReasonWithNoPlaceIsKeptWhole()
		{
			Assert.Equal("a raid on the village", VillageTravel.WaitKind("a raid on the village"));
			Assert.Equal("", VillageTravel.WaitKind(""));
			Assert.Equal("", VillageTravel.WaitKind(null));
		}
	}
}
