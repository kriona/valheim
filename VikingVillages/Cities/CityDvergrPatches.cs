using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a Dvergr mage from casting a clusterbomb at an enemy by a city's farms (see CityDvergr)
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.CanUseAttack))]
	public static class CityDvergrClusterbombPatch
	{
		/// <summary>
		/// Refuses the clusterbomb when the mage's enemy is by the farms
		/// </summary>
		/// <param name="__instance">The mage's AI</param>
		/// <param name="item">The attack</param>
		/// <param name="__result">Whether it can use the attack, cleared here</param>
		private static void Postfix(BaseAI __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (!__result || !(CityDvergr.IsAttack(item, CityDvergr.ClusterbombItem) || CityDvergr.IsAttack(item, AshlandsMage.ClusterbombSpell)) || __instance.m_character == null || __instance.m_character.GetFaction() != Character.Faction.Dverger)
			{
				return;
			}
			Character target = __instance.GetTargetCreature();
			if (target != null && CityDvergr.NearFarms(target.transform.position))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Gives a Dvergr mage at a city its Mistile as it picks its attack (see CityDvergr.GiveMistile)
	/// </summary>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipBestWeapon))]
	public static class CityDvergrMistilePatch
	{
		/// <summary>
		/// Gives the mage its Mistile before it picks, when it's at a city
		/// </summary>
		/// <param name="__instance">The creature picking its attack</param>
		private static void Prefix(Humanoid __instance)
		{
			if (CityMoat.Sites().Count > 0 && CityDvergr.IsMage(__instance) && CityDvergr.AtCity(__instance.transform.position))
			{
				CityDvergr.GiveMistile(__instance);
			}
		}
	}

	/// <summary>
	/// Lets a Dvergr mage at a city with its Mistile ready cast it at its enemy within reach unseen, over the gate and
	/// walls, since the Mistile chases it
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.CanSeeTarget), new[] { typeof(Character) })]
	public static class CityDvergrMistileSightPatch
	{
		/// <summary>
		/// Counts the mage's enemy as seen when its Mistile can reach it
		/// </summary>
		/// <param name="__instance">The mage's AI</param>
		/// <param name="target">The creature looked for</param>
		/// <param name="__result">Whether it's seen, set here</param>
		private static void Postfix(BaseAI __instance, Character target, ref bool __result)
		{
			if (__result || target == null || target != __instance.GetTargetCreature() || !(__instance.m_character is Humanoid mage) || !CityDvergr.IsMage(mage))
			{
				return;
			}
			if (!CityDvergr.IsAttack(mage.GetCurrentWeapon(), CityDvergr.MistileItem) || Vector3.Distance(target.transform.position, mage.transform.position) > CityDvergr.MistileMax || !CityDvergr.AtCity(mage.transform.position))
			{
				return;
			}
			__result = true;
		}
	}

	/// <summary>
	/// Defuses a Dvergr fireball landing by a city's farms (see CityDvergr.Defuse)
	/// </summary>
	[HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
	public static class CityDvergrFireballPatch
	{
		/// <summary>
		/// Strips the fireball's blast before it lands, when it lands by the farms
		/// </summary>
		/// <param name="__instance">The projectile</param>
		/// <param name="hitPoint">Where it hit</param>
		private static void Prefix(Projectile __instance, Vector3 hitPoint)
		{
			if (CityMoat.Sites().Count == 0 || Utils.GetPrefabName(__instance.gameObject) != CityDvergr.FireballProjectile || !CityDvergr.NearFarms(hitPoint))
			{
				return;
			}
			CityDvergr.Defuse(__instance);
		}
	}
}
