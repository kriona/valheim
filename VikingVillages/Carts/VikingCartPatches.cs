using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a vikings' cart from dropping what it's built of when it breaks or is taken down, since they built it from
	/// nothing - what it holds still spills (see VillageCarts.IsVikingCart)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.DropResources))]
	public static class VikingCartDropPatch
	{
		/// <summary>
		/// Skips the drop for a vikings' cart
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <returns>False to skip it</returns>
		private static bool Prefix(Piece __instance)
		{
			return(!VillageCarts.IsVikingCart(__instance.GetComponent<Vagon>()));
		}
	}

	/// <summary>
	/// Keeps a player from hooking up a vikings' cart while a viking is near, and makes it theirs when they hook it up
	/// with none near (see VikingVehicles)
	/// </summary>
	[HarmonyPatch(typeof(Vagon), nameof(Vagon.Interact))]
	public static class VikingCartPullPatch
	{
		/// <summary>
		/// Turns the player away from a vikings' cart with a viking near, or gives it to them with none
		/// </summary>
		/// <param name="__instance">The cart</param>
		/// <param name="character">Who's using it</param>
		/// <param name="hold">Whether the use key is held down</param>
		/// <param name="__result">Whether it was used</param>
		/// <returns>False to skip the game's own while a viking is near</returns>
		private static bool Prefix(Vagon __instance, Humanoid character, bool hold, ref bool __result)
		{
			Player player = character as Player;
			if (hold || player == null || !VillageCarts.IsVikingCart(__instance))
			{
				return(true);
			}
			if (VikingVehicles.Guarded(__instance.m_nview))
			{
				player.Message(MessageHud.MessageType.Center, VikingVehicles.CartRefusal);
				__result = false;
				return(false);
			}
			VillageCarts.Claim(__instance, player);
			VikingVehicles.Forget(__instance.m_nview);
			return(true);
		}
	}

	/// <summary>
	/// Leaves the use prompt off a vikings' cart while a viking is near, showing only its name
	/// </summary>
	[HarmonyPatch(typeof(Vagon), nameof(Vagon.GetHoverText))]
	public static class VikingCartHoverPatch
	{
		/// <summary>
		/// Shows only the name of a vikings' cart with a viking near
		/// </summary>
		/// <param name="__instance">The cart</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Vagon __instance, ref string __result)
		{
			if (VillageCarts.IsVikingCart(__instance) && VikingVehicles.Guarded(__instance.m_nview))
			{
				__result = Localization.instance.Localize(__instance.m_name);
			}
		}
	}
}
