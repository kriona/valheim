using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the armor, hair, beard and other things a PC Dvergr's viking wears from showing over its Dvergr's model (see
	/// PCDvergrLook) - what it holds or has slung on its back still shows
	/// </summary>
	[HarmonyPatch]
	internal static class PCDvergrGearPatch
	{
		/// <summary>
		/// Lists the game's methods that show each piece worn, which all take the piece's hash first
		/// </summary>
		/// <returns>The methods</returns>
		private static IEnumerable<MethodBase> TargetMethods()
		{
			foreach (string name in new[] { nameof(VisEquipment.SetChestEquipped), nameof(VisEquipment.SetLegEquipped), nameof(VisEquipment.SetHelmetEquipped), nameof(VisEquipment.SetShoulderEquipped), nameof(VisEquipment.SetUtilityEquipped), nameof(VisEquipment.SetTrinketEquipped), nameof(VisEquipment.SetBeardEquipped), nameof(VisEquipment.SetHairEquipped) })
			{
				yield return AccessTools.Method(typeof(VisEquipment), name);
			}
		}

		/// <summary>
		/// Shows nothing worn on a PC Dvergr
		/// </summary>
		/// <param name="__instance">The body's equipment visuals</param>
		/// <param name="__0">The piece's hash, set to 0 for nothing</param>
		private static void Prefix(VisEquipment __instance, ref int __0)
		{
			if (PCDvergrLook.Wears(__instance))
			{
				__0 = 0;
			}
		}
	}

	/// <summary>
	/// Gives a PC Dvergr's corpse its look on the clients that didn't make it, which load it with its mark (see
	/// PCDvergr.DressCorpse)
	/// </summary>
	[HarmonyPatch(typeof(Ragdoll), nameof(Ragdoll.Start))]
	internal static class PCDvergrCorpsePatch
	{
		/// <summary>
		/// Dresses the corpse when it's marked
		/// </summary>
		/// <param name="__instance">The corpse</param>
		private static void Postfix(Ragdoll __instance)
		{
			PCDvergrLook.Attach(__instance.gameObject);
		}
	}
}
