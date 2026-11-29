using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Gives every portal its part for the vikings walking past to talk about it as it loads (see PortalRemarks)
	/// </summary>
	[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Awake))]
	public static class PortalRemarksLoadPatch
	{
		/// <summary>
		/// Adds the portal's part
		/// </summary>
		/// <param name="__instance">The portal</param>
		private static void Postfix(TeleportWorld __instance)
		{
			ZNetView view = __instance.GetComponent<ZNetView>();
			if (view != null && view.IsValid() && __instance.GetComponent<PortalRemarks>() == null)
			{
				__instance.gameObject.AddComponent<PortalRemarks>();
			}
		}
	}

	/// <summary>
	/// Notes a player of this client stepping through a portal, for a viking at its far end to say something once
	/// they're out (see PortalArrivals)
	/// </summary>
	[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Teleport))]
	public static class PortalArrivalPatch
	{
		/// <summary>
		/// Notes whether the player was already on their way through a portal
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="__state">Whether they were</param>
		private static void Prefix(Player player, out bool __state)
		{
			__state = (player != null && player.IsTeleporting());
		}

		/// <summary>
		/// Notes the player as coming out of the portal this one is joined to, once the game has sent them through it
		/// </summary>
		/// <param name="__instance">The portal they stepped into</param>
		/// <param name="player">The player</param>
		/// <param name="__state">Whether they were already on their way through one</param>
		private static void Postfix(TeleportWorld __instance, Player player, bool __state)
		{
			if (__state || player == null || player != Player.m_localPlayer || !player.IsTeleporting() || __instance.m_nview == null || !__instance.m_nview.IsValid())
			{
				return;
			}
			ZDO far = ZDOMan.instance.GetZDO(__instance.m_nview.GetZDO().GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal));
			if (far != null)
			{
				PortalArrivals.ExpectPlayer(player, far.GetPosition());
			}
		}
	}
}
