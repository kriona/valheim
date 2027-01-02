using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of the game's walls are reinforced grausten, and the grausten an Ashlands city keeps to build them back
	/// (see ReinforcedGrausten)
	/// </summary>
	public class ReinforcedGraustenTests
	{
		/// <summary>
		/// Checks that reinforced grausten is told from the game's other grausten, by name and by hash
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <param name="expected">Whether it's reinforced grausten</param>
		[Theory]
		[InlineData("Ashlands_Wall_2x2", true)]
		[InlineData("Ashlands_Wall_2x2_top", true)]
		[InlineData("Ashlands_Wall_2x2_cornerL", true)]
		[InlineData("Ashlands_Wall_2x2_cornerR_top", true)]
		[InlineData("Ashlands_Wall_2x2_edge", true)]
		[InlineData("Ashlands_Wall_2x2_edge2_top", true)]
		[InlineData("Piece_grausten_wall_2x2", false)]
		[InlineData("Ashlands_Fortress_Floor", false)]
		[InlineData("stone_wall_4x2", false)]
		public void KnowsReinforcedGrausten(string prefab, bool expected)
		{
			Assert.Equal(expected, ReinforcedGrausten.Is(prefab));
			Assert.Equal(expected, ReinforcedGrausten.Is(prefab.GetStableHashCode()));
		}

		/// <summary>
		/// Checks that no name isn't reinforced grausten
		/// </summary>
		[Fact]
		public void NoNameIsnt()
		{
			Assert.False(ReinforcedGrausten.Is(null));
		}

		/// <summary>
		/// Checks that an Ashlands city's chest of stone keeps the grausten for its walls, past the stone it sells none of
		/// </summary>
		[Fact]
		public void TheCityKeepsGrausten()
		{
			CityChests.Kept[] chest = CityChests.RoleFrom(CityChests.GraustenChest, CityKind.Ashlands);
			Assert.Contains(chest, (CityChests.Kept kept) => kept.Item == ReinforcedGrausten.Material && kept.Count == ReinforcedGrausten.MaterialKept);
			CityChests.Kept stone = Assert.Single(chest, (CityChests.Kept kept) => kept.Item == "Stone");
			Assert.True(CityChests.Limit(chest, stone, 24, 50) > CityExcess.HalfChestStacks * 50);
			Assert.DoesNotContain(CityChests.RoleFrom(CityChests.GraustenChest, CityKind.Plains), (CityChests.Kept kept) => kept.Item == ReinforcedGrausten.Material);
		}
	}
}
