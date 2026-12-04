using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shows a village's calm livestock - its deer, hares and seals, which have no Tameable to show them - as its
	/// village's, with the prompt to pet it, the way VikingLivestockHoverPatch shows its tamed livestock
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.GetHoverText))]
	public static class VikingCalmLivestockHoverPatch
	{
		/// <summary>
		/// Gives the vikings' calm livestock its name, its village's and the prompt to pet it, in place of no hover text
		/// </summary>
		/// <param name="__instance">The animal</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Character __instance, ref string __result)
		{
			if (string.IsNullOrEmpty(__result) && __instance.GetComponent<Tameable>() == null && FarmSpawns.IsLivestock(__instance))
			{
				__result = FarmSpawns.LivestockHover(__instance.GetHoverName(), VillageNames.Get(Village.Find(__instance.transform.position))) + LivestockPetting.Prompt();
			}
		}
	}

	/// <summary>
	/// Lets a player pet a village's calm livestock, which has nothing of its own to interact with (see
	/// LivestockPetting)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.Interact))]
	public static class VikingCalmLivestockPetPatch
	{
		/// <summary>
		/// Pets the vikings' calm livestock the player uses, the way the game's own interaction goes - not while
		/// attacking or dodging, with the interact animation when it's petted
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="go">What they're using</param>
		/// <param name="hold">Whether the use key is held down</param>
		/// <param name="alt">Whether the alternate key is held with it</param>
		/// <returns>False for calm livestock, to skip the game's interaction, which finds nothing there</returns>
		private static bool Prefix(Player __instance, GameObject go, bool hold, bool alt)
		{
			if (go == null || go.GetComponentInParent<Interactable>() != null)
			{
				return(true);
			}
			Character animal = go.GetComponentInParent<Character>();
			if (animal == null || animal.GetComponent<Tameable>() != null || !FarmSpawns.IsLivestock(animal))
			{
				return(true);
			}
			if (__instance.InAttack() || __instance.InDodge() || LivestockPetting.UseOf(hold, alt) != LivestockPetting.Use.Pet)
			{
				return(false);
			}
			__instance.m_lastHoverInteractTime = Time.time;
			if (LivestockPetting.Pet(animal, __instance))
			{
				__instance.DoInteractAnimation(animal.gameObject);
			}
			return(false);
		}
	}
}
