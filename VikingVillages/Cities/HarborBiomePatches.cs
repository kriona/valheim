using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Makes the biome of a point in a harbor the Mistlands (see HarborBiome). The ground's height comes from the lookup
	/// that takes x and z, which stays the game's
	/// </summary>
	[HarmonyPatch(typeof(WorldGenerator), nameof(WorldGenerator.GetBiome), typeof(Vector3))]
	public static class HarborBiomePatch
	{
		/// <summary>
		/// Changes the biome found
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="__result">Its biome</param>
		private static void Postfix(Vector3 point, ref Heightmap.Biome __result)
		{
			if (__result != Heightmap.Biome.Mistlands && HarborBiome.At(point, out BiomeSector _))
			{
				__result = Heightmap.Biome.Mistlands;
			}
		}
	}

	/// <summary>
	/// Makes a point in a harbor part of the Mistlands it stands by, for its weather, music and name (see HarborBiome)
	/// </summary>
	[HarmonyPatch(typeof(WorldGenerator), nameof(WorldGenerator.GetBiomeSector), typeof(Vector3), typeof(bool))]
	public static class HarborBiomeSectorPatch
	{
		/// <summary>
		/// Changes the part of the world found
		/// </summary>
		/// <param name="worldPos">The point</param>
		/// <param name="__result">The part of the world it's in</param>
		private static void Postfix(Vector3 worldPos, ref BiomeSector __result)
		{
			if (__result.Biome != Heightmap.Biome.Mistlands && HarborBiome.At(worldPos, out BiomeSector sector))
			{
				__result = sector;
			}
		}
	}

	/// <summary>
	/// Gives a zone's ground its biomes as it loads (see HarborBiome.Apply)
	/// </summary>
	[HarmonyPatch(typeof(Heightmap), nameof(Heightmap.Generate))]
	public static class HarborBiomeGroundPatch
	{
		/// <summary>
		/// Changes them once the game has set its own, before it colors the ground by them
		/// </summary>
		/// <param name="__instance">The ground</param>
		private static void Postfix(Heightmap __instance)
		{
			HarborBiome.Apply(__instance);
		}
	}

	/// <summary>
	/// Has the trees, rocks and plants a zone starts with placed by the game's own biomes (see HarborBiome.Place)
	/// </summary>
	[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.PlaceVegetation))]
	public static class HarborBiomeVegetationPatch
	{
		/// <summary>
		/// Gives the game's own biomes back
		/// </summary>
		/// <param name="hmap">The zone's ground</param>
		private static void Prefix(Heightmap hmap)
		{
			HarborBiome.Place(hmap, true);
		}

		/// <summary>
		/// Makes the harbor Mistlands again, even when placing them fails
		/// </summary>
		/// <param name="hmap">The zone's ground</param>
		private static void Finalizer(Heightmap hmap)
		{
			HarborBiome.Place(hmap, false);
		}
	}
}
