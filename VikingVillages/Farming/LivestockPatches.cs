using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a village's calm livestock - its deer, hares and seals - from running from anyone, the way its tamed
	/// livestock stands its ground, so it stays in its pen
	/// </summary>
	[HarmonyPatch(typeof(AnimalAI), nameof(AnimalAI.UpdateAI))]
	public static class VikingCalmLivestockPatch
	{
		/// <summary>
		/// How long before the animal's AI looks again for something to run from, once it's let go of what it would run
		/// from, in seconds
		/// </summary>
		private const float LookAgain = 5f;

		/// <summary>
		/// Lets go of whatever the animal would run from, and puts off looking for something new - checking whether it's
		/// livestock only as it's about to look, or has found something
		/// </summary>
		/// <param name="__instance">The animal's AI</param>
		private static void Prefix(AnimalAI __instance)
		{
			if (__instance.m_target == null && __instance.m_updateTargetTimer > 0.5f)
			{
				return;
			}
			if (FarmSpawns.IsLivestock(__instance))
			{
				__instance.m_target = null;
				__instance.m_updateTargetTimer = LookAgain;
			}
		}
	}

	/// <summary>
	/// Keeps a village's hungry livestock from walking out of its pen's open gate to food on the ground outside (see
	/// VillageLivestock.KeepInPens)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.FindClosestConsumableItem))]
	public static class VikingLivestockFoodPatch
	{
		/// <summary>
		/// How far past its pen's fence an animal still goes for food, in meters, as it can reach that from inside
		/// </summary>
		private const float FoodSlack = 0.5f;

		/// <summary>
		/// Trades food found outside the animal's pen for the nearest inside it, leaving alone livestock with no pen of
		/// its village's and every other creature
		/// </summary>
		/// <param name="__instance">The animal's AI</param>
		/// <param name="maxRange">How far it looks for food, in meters</param>
		/// <param name="__result">The food found, or null</param>
		private static void Postfix(MonsterAI __instance, float maxRange, ref ItemDrop __result)
		{
			if (__result == null || !FarmSpawns.IsLivestock(__instance))
			{
				return;
			}
			FarmPens.Pen pen = VillageLivestock.PenOf(__instance.m_character);
			if (pen != null && !FarmPens.Contains(pen, __result.transform.position, FoodSlack))
			{
				__result = NearestInside(__instance, pen, maxRange);
			}
		}

		/// <summary>
		/// Finds the nearest food in an animal's pen that it eats and can get to
		/// </summary>
		/// <param name="ai">The animal's AI</param>
		/// <param name="pen">Its pen</param>
		/// <param name="range">How far it looks, in meters</param>
		/// <returns>The food, or null when there's none</returns>
		private static ItemDrop NearestInside(MonsterAI ai, FarmPens.Pen pen, float range)
		{
			ItemDrop nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Collider collider in Physics.OverlapSphere(ai.transform.position, range, MonsterAI.m_itemMask))
			{
				ItemDrop item = ((collider.attachedRigidbody != null) ? collider.attachedRigidbody.GetComponent<ItemDrop>() : null);
				if (item == null || item.m_nview == null || !item.m_nview.IsValid() || !ai.CanConsume(item.m_itemData) || !FarmPens.Contains(pen, item.transform.position, FoodSlack))
				{
					continue;
				}
				float distance = Vector3.Distance(item.transform.position, ai.transform.position);
				if (distance < nearestDistance)
				{
					nearest = item;
					nearestDistance = distance;
				}
			}
			return((nearest != null && ai.HavePath(nearest.transform.position)) ? nearest : null);
		}
	}
}
