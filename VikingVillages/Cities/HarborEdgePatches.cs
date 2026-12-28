using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the Vikings, the Dvergr and the traveler's animals on a harbor's decks once their own movement takes them
	/// over the edge, and lifts one in the water who can't get out onto the nearest deck (see HarborEdge)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.CustomFixedUpdate))]
	public static class HarborEdgeBarrierPatch
	{
		/// <summary>
		/// Moves the creature back onto the deck, stopping it moving any farther off it or falling, on the client that
		/// owns it
		/// </summary>
		/// <param name="__instance">The creature</param>
		private static void Postfix(Character __instance)
		{
			if (!CalmWater.Any || ZoneSystem.instance == null || __instance.m_body == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
			{
				return;
			}
			Vector3 position = __instance.m_body.position;
			if (!HarborEdge.OffDeck(__instance, position, out Vector3 spot, out bool lifted))
			{
				return;
			}
			Vector3 velocity = Vector3.zero;
			if (!lifted)
			{
				velocity = CityMoat.StopAway(__instance.m_body.linearVelocity, spot - position);
			}
			__instance.m_body.position = spot;
			__instance.transform.position = spot;
			__instance.m_body.linearVelocity = velocity;
			// What's left of a knockback would push it off again
			__instance.m_pushForce = Vector3.zero;
			if (lifted)
			{
				// It lands on the deck from there, not from where it fell into the water
				__instance.m_maxAirAltitude = spot.y;
				Plugin.Log.LogInfo("Harbor: lifted " + TestLog.Label(__instance) + " out of the water at " + Coords.Of(position) + " onto the deck at " + Coords.Of(spot) + CityMoatBarrierPatch.LiftNote(__instance));
				TestLog.Count("City", "Lifted out of a harbor's water");
			}
		}
	}

	/// <summary>
	/// Lets a hit knock a Viking off a harbor's decks (see HarborEdge.NoteHit)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.ApplyPushback), new[] { typeof(HitData) })]
	public static class HarborEdgeKnockPatch
	{
		/// <summary>
		/// Notes the hit, on the client that owns the creature
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		private static void Postfix(Character __instance, HitData hit)
		{
			if (CalmWater.Any && hit.m_pushForce > 0f && __instance.m_pushForce != Vector3.zero)
			{
				HarborEdge.NoteHit(__instance);
			}
		}
	}
}
