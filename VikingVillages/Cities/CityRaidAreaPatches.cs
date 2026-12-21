using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Grows the world's raid over the cities it reaches before the game judges who's in it (see CityRaidArea)
	/// </summary>
	[HarmonyPatch(typeof(RandEventSystem), nameof(RandEventSystem.FixedUpdate))]
	public static class CityRaidAreaPatch
	{
		/// <summary>
		/// Grows the raid to cover the cities whose ground it reaches
		/// </summary>
		/// <param name="__instance">The world's event system</param>
		private static void Prefix(RandEventSystem __instance)
		{
			CityRaidArea.Update(__instance.m_randomEvent);
		}
	}
}
