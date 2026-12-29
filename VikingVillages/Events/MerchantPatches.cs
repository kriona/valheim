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

	/// <summary>
	/// Keeps players from opening a merchant's cart, which holds nothing since the merchant keeps its wares apart (see
	/// Merchant)
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.Interact))]
	public static class MerchantCartOpenPatch
	{
		/// <summary>
		/// Skips the game's use of a merchant cart's container, telling the player the merchant won't share it
		/// </summary>
		/// <param name="__instance">The container</param>
		/// <param name="character">Who's using it</param>
		/// <param name="hold">Whether the use key is held down</param>
		/// <param name="__result">Whether the use was handled</param>
		/// <returns>False to skip the game's use</returns>
		private static bool Prefix(Container __instance, Humanoid character, bool hold, ref bool __result)
		{
			Vagon cart = __instance.GetComponentInParent<Vagon>();
			if (!Merchant.IsMerchantCart(cart))
			{
				return(true);
			}
			if (!hold)
			{
				character.Message(MessageHud.MessageType.Center, VikingVehicles.ShutRefusal(cart));
			}
			__result = true;
			return(false);
		}
	}

	/// <summary>
	/// Leaves the open prompt off a merchant cart's container, showing only its name
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.GetHoverText))]
	public static class MerchantCartHoverPatch
	{
		/// <summary>
		/// Shows only the name of a merchant cart's container
		/// </summary>
		/// <param name="__instance">The container</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Container __instance, ref string __result)
		{
			if (Merchant.IsMerchantCart(__instance.GetComponentInParent<Vagon>()))
			{
				__result = Localization.instance.Localize(__instance.m_name);
			}
		}
	}
}
