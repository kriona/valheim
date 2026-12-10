using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a village's forage patch - what each biome plants in it and where its plants stand
	/// </summary>
	public class VillageForagePatchTests
	{
		/// <summary>
		/// Checks that each biome with wild food that grows back plants it, and the rest get no patch
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="prefab">What it plants, or null for none</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, "RaspberryBush")]
		[InlineData(Heightmap.Biome.BlackForest, "BlueberryBush")]
		[InlineData(Heightmap.Biome.Swamp, null)]
		[InlineData(Heightmap.Biome.Mountain, null)]
		[InlineData(Heightmap.Biome.Plains, "CloudberryBush")]
		[InlineData(Heightmap.Biome.Mistlands, null)]
		[InlineData(Heightmap.Biome.AshLands, "Pickable_Fiddlehead")]
		[InlineData(Heightmap.Biome.DeepNorth, null)]
		public void PlantsTheBiomesWildFood(Heightmap.Biome biome, string prefab)
		{
			Assert.Equal(prefab, VillageForagePatch.PrefabFor(biome));
		}

		/// <summary>
		/// Checks that a patch has a plant in its middle and the rest around it, about 2 meters apart and none farther
		/// out than the ring
		/// </summary>
		[Fact]
		public void SpreadsThePlantsAroundItsMiddle()
		{
			Vector3 middle = new Vector3(100f, 30f, -50f);
			List<Vector3> spots = VillageForagePatch.PlantSpots(middle, 45f);
			Assert.Equal(VillageForagePatch.RingPlants + 1, spots.Count);
			Assert.Equal(middle, spots[0]);
			for (int i = 0; i < spots.Count; i++)
			{
				Assert.Equal(middle.y, spots[i].y);
				Assert.True(Vector3.Distance(spots[i], middle) <= VillageForagePatch.RingRadius + 0.001f);
				for (int j = i + 1; j < spots.Count; j++)
				{
					Assert.True(Vector3.Distance(spots[i], spots[j]) >= 1.8f, "plants " + i + " and " + j + " stand too close");
				}
			}
		}
	}
}
