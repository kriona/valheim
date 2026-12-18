using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking calls a piece of its gear worn out, giving it up for one it can keep repaired
	/// </summary>
	public class GearWornOutTests
	{
		/// <summary>
		/// Checks that a piece no station the vikings use repairs is worn out once it's below three quarters
		/// </summary>
		/// <param name="share">The share of its durability left</param>
		/// <param name="expected">Whether it's worn out</param>
		[Theory]
		[InlineData(1f, false)]
		[InlineData(0.75f, false)]
		[InlineData(0.74f, true)]
		[InlineData(0.06f, true)]
		[InlineData(0f, true)]
		public void APieceTheyCantRepairWearsOutBelowThreeQuarters(float share, bool expected)
		{
			Assert.Equal(expected, VillageLife.WornOut(share, false));
		}

		/// <summary>
		/// Checks that a piece a station the vikings repair at repairs is never worn out, however worn, since the vikings
		/// repair it
		/// </summary>
		/// <param name="share">The share of its durability left</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(0.5f)]
		[InlineData(0f)]
		public void APieceTheyRepairNeverWearsOut(float share)
		{
			Assert.False(VillageLife.WornOut(share, true));
		}

		/// <summary>
		/// Checks that the vikings repair their gear at the workbench, forge, black forge and galdr table, and at no other
		/// station
		/// </summary>
		/// <param name="prefab">The station's prefab name</param>
		/// <param name="expected">Whether they repair at it</param>
		[Theory]
		[InlineData("piece_workbench", true)]
		[InlineData("forge", true)]
		[InlineData("blackforge", true)]
		[InlineData("piece_magetable", true)]
		[InlineData("piece_cauldron", false)]
		[InlineData("piece_artisanstation", false)]
		[InlineData("piece_stonecutter", false)]
		public void TheyRepairAtTheFourMetalAndMagicStations(string prefab, bool expected)
		{
			Assert.Equal(expected, VillageLife.IsRepairStation(prefab));
		}

		/// <summary>
		/// Checks that a village counts on its black forge and galdr table only from the Ashlands on, where its biome's
		/// row of the Crafting Stations table gives it them, and on the workbench and forge everywhere
		/// </summary>
		/// <param name="prefab">The station's prefab name</param>
		/// <param name="biome">The village's biome</param>
		/// <param name="expected">Whether the village counts on it</param>
		[Theory]
		[InlineData("piece_workbench", Heightmap.Biome.Meadows, true)]
		[InlineData("forge", Heightmap.Biome.Plains, true)]
		[InlineData("blackforge", Heightmap.Biome.Plains, false)]
		[InlineData("blackforge", Heightmap.Biome.Mistlands, false)]
		[InlineData("blackforge", Heightmap.Biome.AshLands, true)]
		[InlineData("blackforge", Heightmap.Biome.DeepNorth, true)]
		[InlineData("piece_magetable", Heightmap.Biome.Mistlands, false)]
		[InlineData("piece_magetable", Heightmap.Biome.AshLands, true)]
		[InlineData("piece_magetable", Heightmap.Biome.DeepNorth, true)]
		[InlineData("piece_cauldron", Heightmap.Biome.DeepNorth, false)]
		public void AVillageCountsOnItsBiomesStations(string prefab, Heightmap.Biome biome, bool expected)
		{
			Assert.Equal(expected, VillageLife.IsStationTheyUse(prefab, VikingGear.IndexOf(biome)));
		}

		/// <summary>
		/// Checks that a viking with no village counts on the workbench and forge only
		/// </summary>
		/// <param name="prefab">The station's prefab name</param>
		/// <param name="expected">Whether it counts on it</param>
		[Theory]
		[InlineData("piece_workbench", true)]
		[InlineData("forge", true)]
		[InlineData("blackforge", false)]
		[InlineData("piece_magetable", false)]
		public void AVikingWithNoVillageCountsOnTheWorkbenchAndForge(string prefab, bool expected)
		{
			Assert.Equal(expected, VillageLife.IsStationTheyUse(prefab, -1));
		}
	}
}
