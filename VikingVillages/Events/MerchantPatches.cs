using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Shows a merchant's cart full of crates - every load the game shows on a cart as it fills - though nothing is in it,
	/// since the merchant keeps its wares apart (see Merchant)
	/// </summary>
	[HarmonyPatch(typeof(Vagon), nameof(Vagon.UpdateLoadVisualization))]
	public static class MerchantCartLoadPatch
	{
		/// <summary>
		/// Shows every load on a merchant's cart once the game has shown what its own contents fill
		/// </summary>
		/// <param name="__instance">The cart</param>
		private static void Postfix(Vagon __instance)
		{
			if (!Merchant.IsMerchantCart(__instance))
			{
				return;
			}
			foreach (Vagon.LoadData load in __instance.m_loadVis)
			{
				if (load.m_gameobject != null)
				{
					load.m_gameobject.SetActive(true);
				}
			}
		}
	}
}
