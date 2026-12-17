using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The forage patch of a village whose biome has wild food that grows back - raspberry bushes in the Meadows,
	/// blueberry bushes in the Black Forest, cloudberry bushes in the Plains and fiddleheads in the Ashlands - planted
	/// with its paths on open ground near its fire, off the paths, for its vikings to forage (see
	/// VillageLife.FindForage)
	/// </summary>
	/// <remarks>
	/// Where it goes is worked out before the ground is reshaped, on the village's ground with its paths marked, and it's
	/// planted once it has been, on the ground as it ends up. Its plants are the game's own wild ones, which are never
	/// cleared from a village's ground (see VillagePaths.ClearWilds), so they're left out of the village's pieces
	/// </remarks>
	internal static class VillageForagePatch
	{
		/// <summary>
		/// How much room the patch needs around its middle, no more than VillagePaths.FlattenReach, how far from the fire
		/// its middle stands at the least, and how far it's looked for, in meters
		/// </summary>
		private const float PatchRoom = 3.5f;
		private const float PatchLeast = 10f;
		private const float PatchSearch = 30f;

		/// <summary>
		/// How many plants stand around the patch's middle, one more standing in it, and how far out they stand, in
		/// meters - about 2 meters apart
		/// </summary>
		internal const int RingPlants = 7;
		internal const float RingRadius = 2.2f;

		/// <summary>
		/// Where a village's patch goes, whether the ground under it is flattened for it, and what's planted in it
		/// </summary>
		internal class Plan
		{
			public Vector3 Spot;
			public bool Flatten;
			public string Prefab;
		}

		/// <summary>
		/// Gets what a village of a biome plants in its forage patch - the wild food of its biome that grows back once
		/// picked, which the Swamp, the Mountains, the Mistlands and the Deep North have none of
		/// </summary>
		/// <param name="biome">The village's biome (see VillageCooking.GameBiomeAt)</param>
		/// <returns>The plant's prefab, or null when the village gets no patch</returns>
		internal static string PrefabFor(Heightmap.Biome biome)
		{
			switch (biome)
			{
				case Heightmap.Biome.Meadows:
					return("RaspberryBush");
				case Heightmap.Biome.BlackForest:
					return("BlueberryBush");
				case Heightmap.Biome.Plains:
					return("CloudberryBush");
				case Heightmap.Biome.AshLands:
					return("Pickable_Fiddlehead");
			}
			return(null);
		}

		/// <summary>
		/// Works out where a village's patch goes - on the open ground nearest the fire, at least PatchLeast from it -
		/// keeping the ground around it clear of what's found after
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="fire">Where the village's fire stands or goes</param>
		/// <param name="biome">The village's biome (see VillageCooking.GameBiomeAt)</param>
		/// <returns>Where it goes, or null when the village gets none or there's no ground for it</returns>
		public static Plan Find(VillagePaths.Grid grid, Vector3 fire, Heightmap.Biome biome)
		{
			string prefab = PrefabFor(biome);
			if (prefab == null || !VillagePaths.FindLevelSpot(grid, fire, PatchRoom, PatchLeast, PatchSearch, out Vector3 spot, out bool flatten))
			{
				return(null);
			}
			grid.Mark(new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = spot, Radius = PatchRoom, Kind = VillagePaths.Kind.Avoid } });
			return(new Plan { Spot = spot, Flatten = flatten, Prefab = prefab });
		}

		/// <summary>
		/// Lists where a patch's plants stand - one in its middle and RingPlants evenly around it, RingRadius out
		/// </summary>
		/// <param name="middle">The patch's middle</param>
		/// <param name="startDegrees">Where around the ring the first plant stands, in degrees</param>
		/// <returns>The spots, at the middle's height</returns>
		internal static List<Vector3> PlantSpots(Vector3 middle, float startDegrees)
		{
			List<Vector3> spots = new List<Vector3> { middle };
			spots.AddRange(VillageWisps.RingPoints(middle, RingRadius, RingPlants, startDegrees));
			return(spots);
		}

		/// <summary>
		/// Plants a village's patch where it goes, on the ground as it ends up - flattening it first when it needs it
		/// </summary>
		/// <param name="plan">Where it goes</param>
		/// <param name="farm">Where the farm's generator stands</param>
		public static void Build(Plan plan, Vector3 farm)
		{
			if (plan.Flatten)
			{
				VillagePaths.Flatten(plan.Spot);
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(plan.Prefab);
			if (prefab == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + plan.Prefab + " prefab for the forage patch of the village at " + Coords.Of(farm));
				return;
			}
			List<Vector3> spots = PlantSpots(plan.Spot, Random.Range(0f, 360f));
			foreach (Vector3 spot in spots)
			{
				// Flattened ground is level out past the ring, at the spot's height
				Vector3 at = spot;
				if (!plan.Flatten)
				{
					at.y = ZoneSystem.instance.GetGroundHeight(spot);
				}
				Object.Instantiate(prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			}
			Plugin.Log.LogInfo("Planted " + spots.Count + " " + plan.Prefab + " in the forage patch of the village at " + Coords.Of(farm));
		}
	}
}
