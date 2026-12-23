using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Leaves a grown tree inside a city's walls whole when a living Viking or a valkyrie hits it (see CityTrees.Spares) -
	/// stopped where the hit is sent, on the client the swing, arrow or spell comes from
	/// </summary>
	[HarmonyPatch(typeof(TreeBase), nameof(TreeBase.Damage))]
	public static class CityTreePatch
	{
		/// <summary>
		/// Drops the hit when it's a living Viking's or a valkyrie's on a tree inside a city's walls
		/// </summary>
		/// <param name="__instance">The tree hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False to drop the hit, true to let the game send it</returns>
		private static bool Prefix(TreeBase __instance, HitData hit)
		{
			return(!CityTrees.Spares(__instance, hit));
		}
	}

	/// <summary>
	/// Leaves a felled tree's log inside a city's walls whole when a living Viking or a valkyrie hits it (see
	/// CityTrees.Spares), so it isn't sent rolling into the trees around it either
	/// </summary>
	[HarmonyPatch(typeof(TreeLog), nameof(TreeLog.Damage))]
	public static class CityLogPatch
	{
		/// <summary>
		/// Drops the hit when it's a living Viking's or a valkyrie's on a log inside a city's walls
		/// </summary>
		/// <param name="__instance">The log hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False to drop the hit, true to let the game send it</returns>
		private static bool Prefix(TreeLog __instance, HitData hit)
		{
			return(!CityTrees.Spares(__instance, hit));
		}
	}

	/// <summary>
	/// Leaves a small tree, stump or bush inside a city's walls whole when a living Viking or a valkyrie hits it
	/// (see CityTrees.Spares)
	/// </summary>
	[HarmonyPatch(typeof(Destructible), nameof(Destructible.Damage))]
	public static class CitySmallTreePatch
	{
		/// <summary>
		/// Drops the hit when it's a living Viking's or a valkyrie's on a small tree, stump or bush inside a city's walls
		/// </summary>
		/// <param name="__instance">What was hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False to drop the hit, true to let the game send it</returns>
		private static bool Prefix(Destructible __instance, HitData hit)
		{
			return(!CityTrees.IsTreeOrBush(__instance.m_destructibleType, Utils.GetPrefabName(__instance.gameObject)) || !CityTrees.Spares(__instance, hit));
		}
	}
}
