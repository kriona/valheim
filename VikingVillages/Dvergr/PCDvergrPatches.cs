using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a PC Dvergr's quiver full, since it never uses up its arrows or bolts
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.UseAmmo))]
	internal static class PCDvergrAmmoPatch
	{
		/// <summary>
		/// Puts back the arrow or bolt a PC Dvergr's shot took from its stack, or the stack itself when it was the last
		/// </summary>
		/// <param name="__instance">The attack</param>
		/// <param name="ammoItem">What it shot, or null for nothing</param>
		private static void Postfix(Attack __instance, ItemDrop.ItemData ammoItem)
		{
			if (ammoItem == null || ammoItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable || !VikingCore.IsVillageDvergr(__instance.m_character))
			{
				return;
			}
			Inventory inventory = __instance.m_character.GetInventory();
			if (inventory.ContainsItem(ammoItem))
			{
				ammoItem.m_stack++;
				inventory.Changed();
				return;
			}
			ammoItem.m_stack = 1;
			inventory.AddItem(ammoItem);
		}
	}
}
