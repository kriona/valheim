using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Adds the Ashlands mage's suits and spells to ObjectDB as it wakes, when they're already built (see AshlandsMage) -
	/// also while the mod is turned off, so ObjectDB keeps every item the mod adds
	/// </summary>
	[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.Awake))]
	[KeepPatched]
	public static class AshlandsMageObjectDBPatch
	{
		/// <summary>
		/// Adds the suits and spells to the items
		/// </summary>
		/// <param name="__instance">The ObjectDB</param>
		private static void Postfix(ObjectDB __instance)
		{
			AshlandsMage.RegisterItems(__instance);
		}
	}

	/// <summary>
	/// Keeps an Ashlands mage from casting a spell its enemy shrugs off, like fire at the Charred (see
	/// AshlandsMage.Wasted), and a clusterbomb that would burn a village or city (see AshlandsMageBombs)
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.CanUseAttack))]
	public static class AshlandsMageSpellPatch
	{
		/// <summary>
		/// Refuses the spell when it's wasted on the mage's enemy or would harm a village's or city's pieces
		/// </summary>
		/// <param name="__instance">The mage's AI</param>
		/// <param name="item">The attack</param>
		/// <param name="__result">Whether it can use the attack, cleared here</param>
		private static void Postfix(BaseAI __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (__result && (AshlandsMage.Wasted(item, __instance.GetTargetCreature()) || AshlandsMageBombs.HarmsPieces(__instance, item)))
			{
				__result = false;
			}
		}
	}
}
