using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which raids can always come to a village by its biome, and which raids suit it
	/// </summary>
	public class VillageRaidListTests
	{
		/// <summary>
		/// The biomes a village can have
		/// </summary>
		private static readonly Heightmap.Biome[] VillageBiomes = new[] { Heightmap.Biome.Meadows, Heightmap.Biome.BlackForest, Heightmap.Biome.Swamp, Heightmap.Biome.Mountain, Heightmap.Biome.Plains, Heightmap.Biome.Mistlands, Heightmap.Biome.AshLands, Heightmap.Biome.DeepNorth };

		/// <summary>
		/// The biomes the game lets each raid come to, read from its _GameMain and _LocationList prefabs
		/// </summary>
		private static readonly Dictionary<string, int> GameBiomes = new Dictionary<string, int>
		{
			{ "army_eikthyr", 9 },
			{ "army_theelder", 27 },
			{ "foresttrolls", 27 },
			{ "army_bonemass", 31 },
			{ "blobs", 27 },
			{ "ghosts", 31 },
			{ "skeletons", 543 },
			{ "surtlings", 27 },
			{ "bats", 895 },
			{ "wolves", 20 },
			{ "army_moder", 31 },
			{ "army_goblin", 25 },
			{ "army_gjall", 512 },
			{ "army_seekers", 632 },
			{ "army_charred", 632 },
			{ "army_charredspawners", 632 },
			{ "army_jotuns", 607 },
			{ "army_elakingar", 64 },
			{ "hildirboss1", 895 },
			{ "hildirboss2", 895 },
			{ "hildirboss3", 895 }
		};

		/// <summary>
		/// Checks that every village biome has raids, each once, by a name the game has, and each allowed by the game in
		/// that biome
		/// </summary>
		[Fact]
		public void EveryBiomesRaidsAreTheGamesAndSuitIt()
		{
			foreach (Heightmap.Biome biome in VillageBiomes)
			{
				string[] raids = VillageRaidList.For(biome);
				Assert.NotEmpty(raids);
				Assert.Equal(raids.Length, raids.Distinct().Count());
				foreach (string raid in raids)
				{
					Assert.True(GameBiomes.ContainsKey(raid), raid);
					Assert.True(VillageRaidList.Suits((Heightmap.Biome)GameBiomes[raid], biome), raid + " in " + biome);
				}
			}
		}

		/// <summary>
		/// Checks that a player in no village gets no raids added
		/// </summary>
		[Fact]
		public void NoVillageHasNoRaids()
		{
			Assert.Empty(VillageRaidList.For(Heightmap.Biome.None));
			Assert.Empty(VillageRaidList.For(Heightmap.Biome.Ocean));
		}

		/// <summary>
		/// Checks that a raid suits a village only when the game lets it come to the village's biome
		/// </summary>
		/// <param name="raid">The raid</param>
		/// <param name="village">The village's biome</param>
		/// <param name="expected">Whether it suits the village</param>
		[Theory]
		[InlineData("foresttrolls", Heightmap.Biome.Mountain, false)]
		[InlineData("foresttrolls", Heightmap.Biome.BlackForest, true)]
		[InlineData("army_eikthyr", Heightmap.Biome.Plains, false)]
		[InlineData("wolves", Heightmap.Biome.Swamp, false)]
		[InlineData("wolves", Heightmap.Biome.Mountain, true)]
		[InlineData("army_gjall", Heightmap.Biome.None, true)]
		public void RaidsSuitTheirBiomes(string raid, Heightmap.Biome village, bool expected)
		{
			Assert.Equal(expected, VillageRaidList.Suits((Heightmap.Biome)GameBiomes[raid], village));
		}

		/// <summary>
		/// Checks that a raid with no biomes of its own suits every village
		/// </summary>
		[Fact]
		public void RaidsWithNoBiomeSuitEveryVillage()
		{
			Assert.All(VillageBiomes, (Heightmap.Biome biome) => Assert.True(VillageRaidList.Suits(Heightmap.Biome.None, biome)));
		}
	}
}
