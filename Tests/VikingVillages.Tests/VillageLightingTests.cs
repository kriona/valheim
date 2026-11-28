using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which torch a village lights its paths with, and where its torches go - along its paths within its core,
	/// wherever a path runs on with no light
	/// </summary>
	public class VillageLightingTests
	{
		/// <summary>
		/// Works out where torches go along some paths, each standing right where it's wanted
		/// </summary>
		/// <param name="legs">The paths</param>
		/// <param name="fire">Where the fire stands</param>
		/// <param name="coreMiddle">The middle of the village's core</param>
		/// <param name="coreRadius">How far the core reaches</param>
		/// <returns>Where they go</returns>
		private static List<Vector3> Plan(List<List<Vector3>> legs, Vector3 fire, Vector3 coreMiddle, float coreRadius)
		{
			return(VillageLighting.Plan(legs, fire, coreMiddle, coreRadius, (Vector3 wanted) => wanted));
		}

		/// <summary>
		/// Checks that the Meadows to the Plains get the wood torch, the Ashlands and the Deep North the iron torch, and the
		/// Mistlands none, having its wisp torches
		/// </summary>
		[Fact]
		public void EachBiomeGetsItsTorch()
		{
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Meadows));
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.BlackForest));
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Swamp));
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Mountain));
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Plains));
			Assert.Null(VillageLighting.TorchPrefab(Heightmap.Biome.Mistlands));
			Assert.Equal(VillageLighting.IronTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.AshLands));
			Assert.Equal(VillageLighting.IronTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.DeepNorth));
		}

		/// <summary>
		/// Checks that a straight path far from the fire gets torches no more than the gap apart along it, off the path
		/// </summary>
		[Fact]
		public void PathGetsTorchesAlongIt()
		{
			List<Vector3> leg = new List<Vector3> { new Vector3(5f, 1f, 30f), new Vector3(55f, 1f, 30f) };
			List<Vector3> torches = Plan(new List<List<Vector3>> { leg }, new Vector3(-100f, 1f, -100f), new Vector3(30f, 0f, 30f), 100f);
			Assert.InRange(torches.Count, 4, 7);
			for (int i = 1; i < torches.Count; i++)
			{
				Assert.InRange(Utils.DistanceXZ(torches[i - 1], torches[i]), 10f, 12.01f);
			}
		}

		/// <summary>
		/// Checks that a path running out of the village's core gets no torches past its edge
		/// </summary>
		[Fact]
		public void NoTorchesPastTheCore()
		{
			List<Vector3> leg = new List<Vector3> { new Vector3(10f, 1f, 50f), new Vector3(95f, 1f, 50f) };
			List<Vector3> torches = Plan(new List<List<Vector3>> { leg }, new Vector3(-100f, 1f, -100f), new Vector3(10f, 0f, 50f), 30f);
			Assert.NotEmpty(torches);
			foreach (Vector3 torch in torches)
			{
				Assert.True(torch.x <= 10f + 30f, "a torch at " + torch + " stands past the core");
			}
		}

		/// <summary>
		/// Checks that a path within reach of the fire is already lit
		/// </summary>
		[Fact]
		public void FireLightsThePathNearIt()
		{
			List<Vector3> leg = new List<Vector3> { new Vector3(15f, 1f, 20f), new Vector3(25f, 1f, 20f) };
			List<Vector3> torches = Plan(new List<List<Vector3>> { leg }, new Vector3(20f, 1f, 20f), new Vector3(20f, 0f, 20f), 50f);
			Assert.Empty(torches);
		}

		/// <summary>
		/// Checks that spots in the same 4 meter square share a key, and spots in others don't
		/// </summary>
		[Fact]
		public void SpotsShareTheirSquaresKey()
		{
			Assert.Equal(VillageLighting.SpotKey(new Vector3(1f, 0f, 1f)), VillageLighting.SpotKey(new Vector3(3.9f, 5f, 3.9f)));
			Assert.NotEqual(VillageLighting.SpotKey(new Vector3(1f, 0f, 1f)), VillageLighting.SpotKey(new Vector3(4.1f, 0f, 1f)));
			Assert.NotEqual(VillageLighting.SpotKey(new Vector3(-1f, 0f, 1f)), VillageLighting.SpotKey(new Vector3(1f, 0f, 1f)));
		}
	}
}
