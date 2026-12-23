using System.Collections.Generic;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the order a city's Vikings get strength belts and pockets in (see CityGearOrder)
	/// </summary>
	public class CityGearOrderTests
	{
		/// <summary>
		/// A Viking in line for a belt or pockets
		/// </summary>
		private class Candidate
		{
			public string Name;
			public bool NPC;
			public Profession Profession;
		}

		/// <summary>
		/// Makes a Viking in line
		/// </summary>
		/// <param name="name">Their name</param>
		/// <param name="npc">Whether they're an NPC Viking</param>
		/// <param name="profession">Their profession</param>
		/// <returns>The Viking</returns>
		private static Candidate Lacking(string name, bool npc, Profession profession)
		{
			return(new Candidate { Name = name, NPC = npc, Profession = profession });
		}

		/// <summary>
		/// Gets a Viking's place in the order for a belt
		/// </summary>
		/// <param name="viking">The Viking</param>
		/// <returns>The place</returns>
		private static int BeltPlace(Candidate viking)
		{
			return(CityGearOrder.For(QuestKind.BuyBelt, viking.NPC, viking.Profession));
		}

		/// <summary>
		/// Lists Vikings' names
		/// </summary>
		/// <param name="vikings">The Vikings</param>
		/// <returns>The names, in order</returns>
		private static List<string> Names(List<Candidate> vikings)
		{
			return(vikings.ConvertAll((Candidate viking) => viking.Name));
		}

		/// <summary>
		/// Checks that belts go to the Merchant and the Smith, then the Adventurers, then the other PC Vikings, then the
		/// other NPC Vikings, keeping the order they came in between Vikings with the same place
		/// </summary>
		[Fact]
		public void BeltsFollowTheOrder()
		{
			List<Candidate> lacking = new List<Candidate>
			{
				Lacking("Baker", true, Profession.Baker),
				Lacking("Watch", false, Profession.Watch),
				Lacking("NPC Forager", true, Profession.Forager),
				Lacking("Alice", false, Profession.Adventurer),
				Lacking("Smith", true, Profession.Smith),
				Lacking("Hunter", false, Profession.Hunter),
				Lacking("Jane", false, Profession.Adventurer),
				Lacking("Merchant", true, Profession.Merchant)
			};
			Assert.Equal(new List<string> { "Smith", "Merchant", "Alice", "Jane", "Watch", "Hunter", "Baker", "NPC Forager" }, Names(CityGearOrder.Sorted(lacking, BeltPlace)));
		}

		/// <summary>
		/// Checks that wider and deeper pockets go to the Adventurers, then the other PC Vikings, then the NPC Vikings
		/// </summary>
		[Fact]
		public void PocketsFollowTheOrder()
		{
			List<Candidate> lacking = new List<Candidate>
			{
				Lacking("NPC Forager", true, Profession.Forager),
				Lacking("PC Jarl", false, Profession.Jarl),
				Lacking("Hunter", false, Profession.Hunter),
				Lacking("NPC Jarl", true, Profession.Jarl),
				Lacking("Alice", false, Profession.Adventurer)
			};
			foreach (QuestKind kind in new[] { QuestKind.BuyWiderPockets, QuestKind.BuyDeeperPockets })
			{
				Assert.Equal(new List<string> { "Alice", "PC Jarl", "Hunter", "NPC Forager", "NPC Jarl" }, Names(CityGearOrder.Sorted(lacking, (Candidate viking) => CityGearOrder.For(kind, viking.NPC, viking.Profession))));
			}
		}

		/// <summary>
		/// Checks that a village's PC Vikings all come before its NPC Vikings, whatever is bought
		/// </summary>
		[Fact]
		public void VillagesPutPCVikingsFirst()
		{
			foreach (QuestKind kind in new[] { QuestKind.BuyCirclet, QuestKind.BuyBelt, QuestKind.BuyWiderPockets })
			{
				Assert.True(CityGearOrder.For(kind, false, Profession.None) < CityGearOrder.For(kind, true, Profession.None));
			}
		}

		/// <summary>
		/// Checks that a Viking who finds a belt hands it to those before them in the order, and keeps it between Vikings
		/// with the same place
		/// </summary>
		[Fact]
		public void FinderHandsABeltToThoseAhead()
		{
			Candidate smith = Lacking("Smith", true, Profession.Smith);
			Candidate alice = Lacking("Alice", false, Profession.Adventurer);
			Candidate jane = Lacking("Jane", false, Profession.Adventurer);
			Candidate baker = Lacking("Baker", true, Profession.Baker);
			List<Candidate> lacking = new List<Candidate> { smith, alice, jane, baker };
			Assert.Equal(new List<string> { "Smith" }, Names(CityGearOrder.Ahead(lacking, jane, BeltPlace)));
			Assert.Equal(new List<string> { "Smith", "Alice", "Jane" }, Names(CityGearOrder.Ahead(lacking, baker, BeltPlace)));
			Assert.Empty(CityGearOrder.Ahead(lacking, smith, BeltPlace));
		}

		/// <summary>
		/// Checks that a Viking who has a belt already hands one they find to anyone who lacks one
		/// </summary>
		[Fact]
		public void FinderWithABeltHandsItToAnyone()
		{
			Candidate finder = Lacking("Hunter", false, Profession.Hunter);
			List<Candidate> lacking = new List<Candidate> { Lacking("Alice", false, Profession.Adventurer), Lacking("Baker", true, Profession.Baker) };
			Assert.Equal(new List<string> { "Alice", "Baker" }, Names(CityGearOrder.Ahead(lacking, finder, BeltPlace)));
		}
	}
}
