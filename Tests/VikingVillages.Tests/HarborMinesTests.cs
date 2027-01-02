using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a harbor raids infested mines for royal jelly and blood clots (see HarborMines)
	/// </summary>
	public class HarborMinesTests
	{
		/// <summary>
		/// Works out what a harbor raids a mine for
		/// </summary>
		/// <param name="jelly">The royal jelly it has</param>
		/// <param name="clots">The blood clots it has</param>
		/// <param name="low">Set to whether it's low on it</param>
		/// <returns>The find's prefab name, or null when it has enough of both</returns>
		private static string Wanted(int jelly, int clots, out bool low)
		{
			Dictionary<string, int> held = new Dictionary<string, int> { { HarborMines.RoyalJelly, jelly }, { HarborMines.BloodClot, clots } };
			return(HarborMines.Wanted((string item) => held[item], out low)?.Item);
		}

		/// <summary>
		/// Checks that a harbor raids for the first find it's low on, then for the first with room for a raid's worth, and
		/// for neither once it has enough of both
		/// </summary>
		/// <param name="jelly">The royal jelly it has</param>
		/// <param name="clots">The blood clots it has</param>
		/// <param name="wanted">What it raids for, or null</param>
		/// <param name="isLow">Whether it's low on it</param>
		[Theory]
		[InlineData(0, 0, HarborMines.RoyalJelly, true)]
		[InlineData(77, 50, HarborMines.RoyalJelly, true)]
		[InlineData(78, 50, HarborMines.RoyalJelly, false)]
		[InlineData(78, 11, HarborMines.BloodClot, true)]
		[InlineData(148, 12, HarborMines.RoyalJelly, false)]
		[InlineData(149, 28, HarborMines.BloodClot, false)]
		[InlineData(149, 29, null, false)]
		[InlineData(500, 500, null, false)]
		public void RaidsForWhatItIsShortOf(int jelly, int clots, string wanted, bool isLow)
		{
			Assert.Equal(wanted, Wanted(jelly, clots, out bool low));
			Assert.Equal(isLow, low);
		}

		/// <summary>
		/// Checks that a raid's haul never takes a harbor past what it keeps, so the Merchants don't sell what was just
		/// raided for
		/// </summary>
		[Fact]
		public void ARaidNeverBringsMoreThanItKeeps()
		{
			foreach (HarborMines.Find find in HarborMines.Finds)
			{
				Assert.True(find.LowAt + find.Haul <= find.Kept);
				Assert.Equal(find.Kept, HarborMines.KeptOf(find.Item));
				Assert.Equal(0, HarborSales.Sale(find.Item, find.Kept, 0, 50, false));
			}
			Assert.Equal(0, HarborMines.KeptOf("Carapace"));
		}

		/// <summary>
		/// Checks that raiding an infested mine is the only quest for either, and goes with the Adventurers
		/// </summary>
		[Fact]
		public void TheAdventurersRaidAMineForBoth()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			foreach (HarborMines.Find find in HarborMines.Finds)
			{
				ResourceSource source = Assert.Single(book.SourcesOf(find.Item), (ResourceSource found) => found.Kind == SourceKind.Quest);
				Assert.Equal(QuestKind.RaidInfestedMines, source.Quest);
				Assert.Equal(ResourceBook.Mistlands, source.MinBiome);
			}
			Assert.True(CityQuests.Goes(QuestKind.RaidInfestedMines, CityProfessions.Profession.Adventurer));
			Assert.False(CityQuests.Goes(QuestKind.RaidInfestedMines, CityProfessions.Profession.Hunter));
		}

		/// <summary>
		/// Checks that a harbor low on food leaves its royal jelly for its Chef, while other cities eat theirs
		/// </summary>
		[Fact]
		public void AHarborKeepsItsRoyalJellyForItsChef()
		{
			Assert.False(CityFood.Eats(HarborMines.RoyalJelly, false, false, CityFood.Level.VeryLow, CityFood.StartingDiet, CityKind.Mistlands));
			Assert.True(CityFood.Eats(HarborMines.RoyalJelly, false, false, CityFood.Level.VeryLow, CityFood.StartingDiet));
		}
	}
}
