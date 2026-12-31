using HarmonyLib;

namespace CreatureMarker
{
	/// <summary>
	/// Adds each treasure chest to the chest list
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.Awake))]
	public static class ContainerAwakePatch
	{
		/// <summary>
		/// Adds the container to the chest list when it's a treasure chest
		/// </summary>
		/// <param name="__instance">The container that was just created</param>
		private static void Postfix(Container __instance)
		{
			ChestList.Add(__instance);
		}
	}

	/// <summary>
	/// Saves on a treasure chest that the local player has opened it
	/// </summary>
	/// <remarks>
	/// The inventory screen calls this for the chest it shows once this game owns the chest, which can be a moment after
	/// the screen opens
	/// </remarks>
	[HarmonyPatch(typeof(Container), nameof(Container.SetInUse))]
	public static class ContainerSetInUsePatch
	{
		/// <summary>
		/// Notes the chest as opened when it's the one the local player has open
		/// </summary>
		/// <param name="__instance">The container</param>
		/// <param name="inUse">Whether it's being used</param>
		private static void Postfix(Container __instance, bool inUse)
		{
			if (inUse && InventoryGui.instance != null && InventoryGui.instance.m_currentContainer == __instance)
			{
				WorldChest.SetOpened(__instance);
			}
		}
	}
}
