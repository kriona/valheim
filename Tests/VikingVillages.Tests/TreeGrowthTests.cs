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
	}
}
