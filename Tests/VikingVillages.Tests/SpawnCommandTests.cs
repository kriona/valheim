using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the spawn command reads the biome it's given, and which kind it spawns
	/// </summary>
	public class SpawnCommandTests
	{
		[Fact]
		public void BiomesAreReadByTheirNamesHoweverWritten()
		{
			Assert.Equal(Heightmap.Biome.Plains, VikingSpawnCommand.ParseBiome("plains"));
			Assert.Equal(Heightmap.Biome.BlackForest, VikingSpawnCommand.ParseBiome("Black_Forest"));
			Assert.Equal(Heightmap.Biome.Mountain, VikingSpawnCommand.ParseBiome("mountains"));
			Assert.Equal(Heightmap.Biome.AshLands, VikingSpawnCommand.ParseBiome("AshLands"));
			Assert.Equal(Heightmap.Biome.DeepNorth, VikingSpawnCommand.ParseBiome("deep-north"));
			Assert.Equal(Heightmap.Biome.None, VikingSpawnCommand.ParseBiome("ocean"));
			Assert.Equal(Heightmap.Biome.None, VikingSpawnCommand.ParseBiome(null));
		}

		[Fact]
		public void EachKindHasItsPrefab()
		{
			Assert.Equal(VikingCore.PCPrefabHash, VikingSpawnCommand.PrefabFor(false, false));
			Assert.Equal(VikingCore.NPCPrefabHash, VikingSpawnCommand.PrefabFor(true, false));
			Assert.Equal(VikingCore.PCDvergrPrefabHash, VikingSpawnCommand.PrefabFor(false, true));
			Assert.Equal(VikingCore.NPCDvergrPrefabHash, VikingSpawnCommand.PrefabFor(true, true));
		}
	}
}
