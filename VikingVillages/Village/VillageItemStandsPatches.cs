using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a player from taking an item off a Vikings' item stand (see VillageItemStands) - turning it still works
	/// </summary>
	[HarmonyPatch(typeof(ItemStand), nameof(ItemStand.Interact))]
	public static class VillageItemStandTakePatch
	{
		/// <summary>
		/// Says why instead of taking the item off
		/// </summary>
		/// <param name="__instance">The item stand</param>
		/// <param name="user">Who uses it</param>
		/// <param name="hold">Whether the use key is held, which takes the item off</param>
		/// <param name="alt">Whether it's the alternate use, which turns the item</param>
		/// <param name="__result">Whether it was used</param>
		/// <returns>False when the player can't take the item, so the game's use doesn't run</returns>
		private static bool Prefix(ItemStand __instance, Humanoid user, bool hold, bool alt, ref bool __result)
		{
			if (alt || !(user is Player player) || !__instance.m_canBeRemoved || !__instance.HaveAttachment() || !VillageItemStands.IsVikings(__instance))
			{
				return(true);
			}
			if (hold && player == Player.m_localPlayer)
			{
				player.Message(MessageHud.MessageType.Center, VillageItemStands.Refused);
			}
			__result = false;
			return(false);
		}
	}

	/// <summary>
	/// Keeps a player from hanging an item on a Vikings' empty item stand, which they couldn't take back off
	/// </summary>
	[HarmonyPatch(typeof(ItemStand), nameof(ItemStand.UseItem))]
	public static class VillageItemStandHangPatch
	{
		/// <summary>
		/// Says why instead of hanging the item
		/// </summary>
		/// <param name="__instance">The item stand</param>
		/// <param name="user">Who uses the item</param>
		/// <param name="__result">Whether the item was used</param>
		/// <returns>False when the player can't hang it, so the game's use doesn't run</returns>
		private static bool Prefix(ItemStand __instance, Humanoid user, ref bool __result)
		{
			if (!(user is Player player) || !__instance.m_canBeRemoved || !VillageItemStands.IsVikings(__instance))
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
	/// Leaves the line offering to take the item, or hang one, out of a Vikings' item stand's hover text - before any
	/// other mod adds to it
	/// </summary>
	[HarmonyPatch(typeof(ItemStand), nameof(ItemStand.GetHoverText))]
	public static class VillageItemStandHoverPatch
	{
		/// <summary>
		/// Takes the line out
		/// </summary>
		/// <param name="__instance">The item stand</param>
		/// <param name="__result">Its hover text</param>
		[HarmonyPriority(Priority.First)]
		private static void Postfix(ItemStand __instance, ref string __result)
		{
			if (__instance.m_canBeRemoved && PrivateArea.CheckAccess(__instance.transform.position, 0f, false) && VillageItemStands.IsVikings(__instance))
			{
				__result = VillageItemStands.WithoutOffer(__result);
			}
		}
	}
}
