using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has a village found as soon as what it's kept in loads - a farm's generator or a village's or city's anchor -
	/// rather than at the next look for the loaded villages, so its Vikings and the navmesh around it have it from the
	/// start
	/// </summary>
	[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.Awake))]
	public static class VillageAnchorLoadPatch
	{
		/// <summary>
		/// Has the villages looked for again when the object that woke is one's anchor, leaving out one only being saved
		/// as a ghost, which never counts as loaded
		/// </summary>
		/// <param name="__instance">The object's net view, with its ZDO set unless it was made without one</param>
		private static void Postfix(ZNetView __instance)
		{
			ZDO zdo = __instance.GetZDO();
			if (zdo != null && !__instance.m_ghost && Village.IsAnchorPrefab(zdo.GetPrefab()))
			{
				Village.RefreshSoon();
			}
		}
	}
}
