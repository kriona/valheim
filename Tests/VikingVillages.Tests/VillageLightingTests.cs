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
		/// Mistlands the wisp torch
		/// </summary>
		[Fact]
		public void EachBiomeGetsItsTorch()
		{
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Meadows));
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.BlackForest));
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Swamp));
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Mountain));
			Assert.Equal(VillageLighting.WoodTorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Plains));
			Assert.Equal(VillageWisps.TorchPrefab, VillageLighting.TorchPrefab(Heightmap.Biome.Mistlands));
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
		/// Checks that a door's torch stands outside the house, out from the wall and to either side of the doorway,
		/// whichever way the door faces
		/// </summary>
		[Fact]
		public void DoorTorchStandsBesideTheDoorway()
		{
			Vector3 house = new Vector3(0f, 0f, 0f);
			Vector3 door = new Vector3(5f, 0f, 0f);
			foreach (Vector3 facing in new[] { Vector3.right, Vector3.left })
			{
				Vector3[] sides = VillageLighting.DoorSides(door, facing, house);
				Assert.Equal(2, sides.Length);
				foreach (Vector3 side in sides)
				{
					Assert.True(side.x > door.x, "a torch at " + side + " stands inside the house");
					Assert.True(Mathf.Abs(side.z) > VikingDoors.DoorwayHalfWidth, "a torch at " + side + " stands in the doorway");
				}
				Assert.Equal(-sides[0].z, sides[1].z, 3);
			}
		}

		/// <summary>
		/// Checks that torches already going up, like those by the doors, light the paths near them
		/// </summary>
		[Fact]
		public void DoorTorchesLightThePathNearThem()
		{
			List<Vector3> leg = new List<Vector3> { new Vector3(15f, 1f, 20f), new Vector3(25f, 1f, 20f) };
			List<Vector3> torches = VillageLighting.Plan(new List<List<Vector3>> { leg }, new Vector3(-100f, 1f, -100f), new Vector3(20f, 0f, 20f), 50f, (Vector3 wanted) => wanted, new List<Vector3> { new Vector3(20f, 1f, 21f) });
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

		/// <summary>
		/// Checks that a point's distance from the paths is measured to the nearest line between their points, across the
		/// ground, and to a path's only point when it has one
		/// </summary>
		[Fact]
		public void PathDistanceMeasuresToTheNearestLine()
		{
			List<List<Vector3>> legs = new List<List<Vector3>>
			{
				new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 10f) },
				new List<Vector3> { new Vector3(30f, 0f, 30f) }
			};
			Assert.Equal(2f, VillageLighting.PathDistance(new Vector3(5f, 7f, 2f), legs), 3);
			Assert.Equal(3f, VillageLighting.PathDistance(new Vector3(13f, 0f, 5f), legs), 3);
			Assert.Equal(5f, VillageLighting.PathDistance(new Vector3(-3f, 0f, 4f), legs), 3);
			Assert.Equal(1f, VillageLighting.PathDistance(new Vector3(31f, 0f, 30f), legs), 3);
			Assert.Equal(float.MaxValue, VillageLighting.PathDistance(Vector3.zero, new List<List<Vector3>>()));
		}

		/// <summary>
		/// Checks that a torch beside a door leaving straight out stands clear of its path, and one with the path turning
		/// along the wall past it doesn't
		/// </summary>
		[Fact]
		public void DoorTorchStandsClearOfAStraightPath()
		{
			Vector3 door = new Vector3(5f, 0f, 0f);
			Vector3 house = Vector3.zero;
			Vector3[] sides = VillageLighting.DoorSides(door, Vector3.right, house);
			List<List<Vector3>> straight = new List<List<Vector3>> { new List<Vector3> { door, new Vector3(15f, 0f, 0f) } };
			List<List<Vector3>> along = new List<List<Vector3>> { new List<Vector3> { door, new Vector3(6f, 0f, 0f), new Vector3(6f, 0f, 10f) } };
			foreach (Vector3 side in sides)
			{
				Assert.True(VillageLighting.PathDistance(side, straight) >= 1.5f, "a torch at " + side + " stands on the path out");
			}
			Assert.Contains(sides, (Vector3 side) => VillageLighting.PathDistance(side, along) < 1.5f);
			Assert.Contains(sides, (Vector3 side) => VillageLighting.PathDistance(side, along) >= 1.5f);
		}

		/// <summary>
		/// Checks that a standing torch sunk into the ground is raised to it, whatever holds it up
		/// </summary>
		[Fact]
		public void SunkTorchIsRaisedToTheGround()
		{
			Assert.Equal(0.4f, VillageLighting.SettleChange(10f, 10.4f, false), 3);
			Assert.Equal(0.4f, VillageLighting.SettleChange(10f, 10.4f, true), 3);
		}

		/// <summary>
		/// Checks that a standing torch floating over the ground is lowered onto it, unless something holds it up there
		/// </summary>
		[Fact]
		public void FloatingTorchIsLoweredUnlessHeld()
		{
			Assert.Equal(-0.6f, VillageLighting.SettleChange(10.6f, 10f, false), 3);
			Assert.Equal(0f, VillageLighting.SettleChange(10.6f, 10f, true));
		}

		/// <summary>
		/// Checks that a standing torch within a few centimeters of the ground stays where it is
		/// </summary>
		[Fact]
		public void TorchAtTheGroundStays()
		{
			Assert.Equal(0f, VillageLighting.SettleChange(10f, 10f, false));
			Assert.Equal(0f, VillageLighting.SettleChange(10.04f, 10f, false));
			Assert.Equal(0f, VillageLighting.SettleChange(10f, 10.04f, false));
		}
	}
}
