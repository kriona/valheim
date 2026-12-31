using HarmonyLib;

namespace CreatureMarker
{
	/// <summary>
	/// Adds each Pickable, like a berry bush, flint or a mushroom, to the pickable list
	/// </summary>
	[HarmonyPatch(typeof(Pickable), nameof(Pickable.Awake))]
	public static class PickableAwakePatch
	{
		/// <summary>
		/// Adds the pickable to the pickable list
		/// </summary>
		/// <param name="__instance">The pickable that was just created</param>
		private static void Postfix(Pickable __instance)
		{
			PickableList.Add(__instance);
		}
	}

	/// <summary>
	/// Adds each PickableItem, like the random treasure in a Dvergr ruin, to the pickable list
	/// </summary>
	[HarmonyPatch(typeof(PickableItem), nameof(PickableItem.Awake))]
	public static class PickableItemAwakePatch
	{
		/// <summary>
		/// Adds the pickable item to the pickable list
		/// </summary>
		/// <param name="__instance">The pickable item that was just created</param>
		private static void Postfix(PickableItem __instance)
		{
			PickableList.Add(__instance);
		}
	}
}
