using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which tree a quest cuts in a biome - the commonest there that its axes cut
	/// </summary>
	public class TreeGrowthTests
	{
		/// <summary>
		/// The trees giving wood in a biome, for the tests - a common fir and a commoner pine that takes a better axe
		/// </summary>
		private static List<TreeGrowth.Tree> Trees()
		{
			return(new List<TreeGrowth.Tree>
			{
				new TreeGrowth.Tree { Prefab = "FirTree", Abundance = 20f, Tier = 0 },
				new TreeGrowth.Tree { Prefab = "Pinetree_01", Abundance = 30f, Tier = 2 },
				new TreeGrowth.Tree { Prefab = "FirTree_small", Abundance = 5f, Tier = 0 }
			});
		}

		/// <summary>
		/// Checks that the commonest tree the axe cuts is picked
		/// </summary>
		[Fact]
		public void PicksTheCommonestItCuts()
		{
			Assert.Equal("Pinetree_01", TreeGrowth.Pick(Trees(), 2).Prefab);
			Assert.Equal("FirTree", TreeGrowth.Pick(Trees(), 0).Prefab);
		}

		/// <summary>
		/// Checks that no tree is picked when the axe cuts none of them
		/// </summary>
		[Fact]
		public void NoneWhenTheAxeCutsNone()
		{
			List<TreeGrowth.Tree> hard = new List<TreeGrowth.Tree> { new TreeGrowth.Tree { Prefab = "YggaShoot1", Abundance = 10f, Tier = 3 } };
			Assert.Null(TreeGrowth.Pick(hard, 2));
			Assert.Null(TreeGrowth.Pick(new List<TreeGrowth.Tree>(), 5));
		}

		/// <summary>
		/// Checks that resin is cut where the trees the axe cuts give the most for the chopping - the Black Forest's pines
		/// for a Plains village, whose birches take a better axe, and a Meadows village's own beeches - the hardest biome
		/// when 2 give as much, and nowhere when the axe cuts none
		/// </summary>
		[Fact]
		public void FindsTheBiomeWithTheRichestTrees()
		{
			Dictionary<int, List<TreeGrowth.Tree>> resin = new Dictionary<int, List<TreeGrowth.Tree>>
			{
				{ ResourceBook.Meadows, new List<TreeGrowth.Tree> { new TreeGrowth.Tree { Prefab = "Beech1", Abundance = 40f, Tier = 0, Yield = 0.25f / 260f } } },
				{ ResourceBook.BlackForest, new List<TreeGrowth.Tree> { new TreeGrowth.Tree { Prefab = "FirTree", Abundance = 45f, Tier = 0, Yield = 0.125f / 220f }, new TreeGrowth.Tree { Prefab = "Pinetree_01", Abundance = 60f, Tier = 0, Yield = 0.33f / 260f } } },
				{ ResourceBook.Mountain, new List<TreeGrowth.Tree> { new TreeGrowth.Tree { Prefab = "FirTree", Abundance = 12f, Tier = 0, Yield = 0.125f / 220f } } },
				{ ResourceBook.Plains, new List<TreeGrowth.Tree> { new TreeGrowth.Tree { Prefab = "Birch1_aut", Abundance = 30f, Tier = 2, Yield = 0.28f / 260f } } }
			};
			Assert.Equal(ResourceBook.BlackForest, TreeGrowth.Richest(resin, ResourceBook.Plains, 0));
			Assert.Equal(ResourceBook.Meadows, TreeGrowth.Richest(resin, ResourceBook.Meadows, 0));
			Assert.Equal(-1, TreeGrowth.Richest(new Dictionary<int, List<TreeGrowth.Tree>> { { ResourceBook.Plains, resin[ResourceBook.Plains] } }, ResourceBook.Plains, 0));
			resin[ResourceBook.Mountain][0].Yield = 0.33f / 260f;
			Assert.Equal(ResourceBook.Mountain, TreeGrowth.Richest(resin, ResourceBook.Plains, 0));
		}
	}
}
