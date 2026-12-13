using HarmonyLib;
using Kriona.Shared;

namespace Loadstone.Wards
{
	/// <summary>
	/// Shows what a ward keeps loaded in its hover text, with the key that changes it for its builder and the players it
	/// lets in (see WardKey.HoverLine)
	/// </summary>
	[HarmonyPatch(typeof(PrivateArea), nameof(PrivateArea.GetHoverText))]
	public static class WardHoverTextPatch
	{
		/// <summary>
		/// Adds the line under the game's text
		/// </summary>
		/// <param name="__instance">The ward</param>
		/// <param name="__result">The hover text built by the game</param>
		private static void Postfix(PrivateArea __instance, ref string __result)
		{
			if (!string.IsNullOrEmpty(__result))
			{
				__result += WardKey.HoverLine(__instance);
			}
		}
	}

	/// <summary>
	/// Tells the server when a ward is turned on or off, as a ward that's off keeps nothing loaded (see
	/// WardKey.Switched)
	/// </summary>
	[HarmonyPatch(typeof(PrivateArea), nameof(PrivateArea.SetEnabled))]
	public static class WardSwitchPatch
	{
		/// <summary>
		/// Tells it once the game has turned the ward on or off
		/// </summary>
		/// <param name="__instance">The ward</param>
		private static void Postfix(PrivateArea __instance)
		{
			WardKey.Switched(__instance);
		}
	}

	/// <summary>
	/// Lets a ward the local player builds in the players of the wards around it (see WardAccess.Share) - the game sets
	/// a ward up only as the player who placed it builds it
	/// </summary>
	[HarmonyPatch(typeof(PrivateArea), nameof(PrivateArea.Setup))]
	public static class WardPlacedPatch
	{
		/// <summary>
		/// Lets them in once the game has named the ward's builder
		/// </summary>
		/// <param name="__instance">The ward</param>
		private static void Postfix(PrivateArea __instance)
		{
			WardAccess.Share(__instance);
		}
	}

	/// <summary>
	/// Registers the mod's RPCs in each world - also while the mod is turned off, since an RPC can't be registered
	/// again once it's back on. While it's off, a ward changed is ignored, and the area the server sends is only kept
	/// until it's back on
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class WardRpcPatch
	{
		/// <summary>
		/// Registers them once the world's routed RPC is up
		/// </summary>
		private static void Postfix()
		{
			LoadstoneWards.Register();
		}
	}
}
