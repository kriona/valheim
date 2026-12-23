namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of the things the game breaks as a Destructible count as the trees and bushes the Vikings leave
	/// standing inside a city's walls
	/// </summary>
	public class CityTreesTests
	{
		/// <summary>
		/// Checks that small trees, stumps and bushes count, and that rocks, nests and the city's standing stone don't
		/// </summary>
		/// <param name="type">What the game takes it for</param>
		/// <param name="name">Its prefab name</param>
		/// <param name="expected">Whether it counts</param>
		[Theory]
		[InlineData(DestructibleType.Tree, "Beech_small1", true)]
		[InlineData(DestructibleType.Tree, "OakStub", true)]
		[InlineData(DestructibleType.Default, "Bush01_heath", true)]
		[InlineData(DestructibleType.Default, "RaspberryBush", true)]
		[InlineData(DestructibleType.Default, "shrub_2_heath", true)]
		[InlineData(DestructibleType.Default, "Spawner_GreydwarfNest", false)]
		[InlineData(DestructibleType.Default, "Rock_3", false)]
		public void TellsTreesAndBushes(DestructibleType type, string name, bool expected)
		{
			Assert.Equal(expected, CityTrees.IsTreeOrBush(type, name));
		}

		/// <summary>
		/// Checks that every bush a city scatters across its open spaces counts
		/// </summary>
		[Fact]
		public void CountsTheCitysOwnBushes()
		{
			foreach (string prefab in CityBushes.Prefabs)
			{
				Assert.True(CityTrees.IsTreeOrBush(DestructibleType.Default, prefab), prefab);
			}
		}
	}
}
