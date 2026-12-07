using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a player from taking gear off a Vikings' armor stand or putting their own on it (see VillageItemStands) -
	/// changing its pose still works
	/// </summary>
	[HarmonyPatch(typeof(ArmorStand), nameof(ArmorStand.UseItem))]
	public static class VillageArmorStandUsePatch
	{
		/// <summary>
		/// Says why instead of taking the gear off a slot or putting it on
		/// </summary>
		/// <param name="__instance">The armor stand</param>
		/// <param name="user">Who uses the slot</param>
		/// <param name="__result">Whether the slot was used</param>
		/// <returns>False when the player can't use the slot, so the game's use doesn't run</returns>
		private static bool Prefix(ArmorStand __instance, Humanoid user, ref bool __result)
		{
			if (!(user is Player player) || !VillageItemStands.IsVikings(__instance))
			{
				return(true);
			}
			if (player == Player.m_localPlayer)
			{
				player.Message(MessageHud.MessageType.Center, VillageItemStands.Refused);
			}
			__result = true;
			return(false);
		}
	}

	/// <summary>
	/// Leaves the lines offering to put gear on, or take it off, out of the hover text of a Vikings' armor stand's slots
	/// - before any other mod adds to it
	/// </summary>
	[HarmonyPatch(typeof(Switch), nameof(Switch.GetHoverText))]
	public static class VillageArmorStandHoverPatch
	{
		/// <summary>
		/// Shows only the slot's name
		/// </summary>
		/// <param name="__instance">The switch hovered over</param>
		/// <param name="__result">Its hover text</param>
		[HarmonyPriority(Priority.First)]
		private static void Postfix(Switch __instance, ref string __result)
		{
			ArmorStand stand = __instance.GetComponentInParent<ArmorStand>();
			if (stand == null || !stand.m_slots.Exists((ArmorStand.ArmorStandSlot slot) => slot.m_switch == __instance))
			{
				return;
			}
			if (PrivateArea.CheckAccess(stand.transform.position, 0f, false) && VillageItemStands.IsVikings(stand))
			{
				__result = Localization.instance.Localize(__instance.m_hoverText);
			}
		}
	}
}
