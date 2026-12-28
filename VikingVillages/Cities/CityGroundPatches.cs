using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Registers the cities' ground marker in each world's prefabs (see CityGround) - also while the mod is turned off,
	/// so the world keeps the cities' markers
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class CityGroundPrefabPatch
	{
		/// <summary>
		/// Registers the prefab once the game's own are in
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		private static void Postfix(ZNetScene __instance)
		{
			CityGround.Register(__instance);
		}
	}

	/// <summary>
	/// Shapes a heightmap to the ground of the cities whose markers stand on it as it's built, before the game's terrain
	/// modifiers and the ground players dig and raise go on top of it (see CityGround)
	/// </summary>
	[HarmonyPatch(typeof(Heightmap), nameof(Heightmap.ApplyModifiers))]
	public static class CityGroundHeightmapPatch
	{
		/// <summary>
		/// Shapes the heightmap while it still holds the world's own heights
		/// </summary>
		/// <param name="__instance">The heightmap being built</param>
		private static void Prefix(Heightmap __instance)
		{
			CityGround.Shape(__instance);
		}
	}

	/// <summary>
	/// Sizes the waves over a city's ground by its depth once its heightmap is built again (see CityGround.Rebuilt)
	/// </summary>
	[HarmonyPatch(typeof(Heightmap), nameof(Heightmap.Regenerate))]
	public static class CityGroundWavesPatch
	{
		/// <summary>
		/// Has the water take on the new ground's depth, which the game has just worked out for the zone's corners
		/// </summary>
		/// <param name="__instance">The heightmap built again</param>
		private static void Postfix(Heightmap __instance)
		{
			CityGround.Rebuilt(__instance);
		}
	}
}
