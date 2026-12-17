using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts a creature the barrier over a city's moat keeps out back on top of the nearer bank once its own movement or
	/// a push takes it over the moat or onto the slope of its side, and out past the moat's far side once it ends up
	/// down at its floor anyway (see CityMoat)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.CustomFixedUpdate))]
	public static class CityMoatBarrierPatch
	{
		/// <summary>
		/// Moves the creature back on top of the bank, stopping it moving any farther toward the moat or falling, or out
		/// of the moat when it's down at its floor, on the client that owns it
		/// </summary>
		/// <param name="__instance">The creature</param>
		private static void Postfix(Character __instance)
		{
			if (CityMoat.Sites().Count == 0 || __instance.m_body == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
			{
				return;
			}
			Vector3 position = __instance.m_body.position;
			bool barred = CityMoat.Barred(position, out Vector3 bank);
			if ((!barred && !CityMoat.Fallen(position, out bank)) || !CityMoat.KeepsOut(__instance) || __instance.IsAttached())
			{
				return;
			}
			if (!barred)
			{
				__instance.m_body.position = bank;
				__instance.transform.position = bank;
				__instance.m_body.linearVelocity = Vector3.zero;
				Plugin.Log.LogInfo("City: lifted " + TestLog.Label(__instance) + " out of the moat at " + Coords.Of(position) + " onto its far side at " + Coords.Of(bank));
				TestLog.Count("City", "Lifted out of the moat");
				return;
			}
			__instance.m_body.position = bank;
			__instance.transform.position = bank;
			Vector3 back = bank - position;
			back.y = 0f;
			Vector3 velocity = __instance.m_body.linearVelocity;
			float toward = Vector3.Dot(velocity, back.normalized);
			if (toward < 0f)
			{
				velocity -= back.normalized * toward;
			}
			// One lifted back up onto the bank lands on it rather than keeping the speed it fell at
			if (bank.y > position.y && velocity.y < 0f)
			{
				velocity.y = 0f;
			}
			__instance.m_body.linearVelocity = velocity;
		}
	}

	/// <summary>
	/// Leaves an item lying down in a city's moat out of every player base, the village's own included, so it despawns
	/// on the game's hour as it would outside one - no Viking goes into the moat to fetch it (see CityMoat.DownInMoat)
	/// </summary>
	[HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.IsInsideBase))]
	public static class CityMoatDespawnPatch
	{
		/// <summary>
		/// Turns the item's answer to false when it lies down in a city's moat
		/// </summary>
		/// <param name="__instance">The item</param>
		/// <param name="__result">Whether it's inside a player base</param>
		private static void Postfix(ItemDrop __instance, ref bool __result)
		{
			if (__result && CityMoat.Sites().Count > 0 && CityMoat.DownInMoat(__instance.transform.position))
			{
				__result = false;
			}
		}
	}
}
