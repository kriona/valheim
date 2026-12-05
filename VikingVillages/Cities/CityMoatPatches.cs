using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts a creature the barrier over a city's moat keeps out back on the nearer bank once its own movement or a
	/// push takes it over the moat (see CityMoat)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.CustomFixedUpdate))]
	public static class CityMoatBarrierPatch
	{
		/// <summary>
		/// Moves the creature back on the bank, stopping it moving any farther toward the moat, on the client that owns
		/// it
		/// </summary>
		/// <param name="__instance">The creature</param>
		private static void Postfix(Character __instance)
		{
			if (CityMoat.Sites().Count == 0 || __instance.m_body == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
			{
				return;
			}
			Vector3 position = __instance.m_body.position;
			if (!CityMoat.Barred(position, out Vector3 bank) || !CityMoat.KeepsOut(__instance) || __instance.IsAttached())
			{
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
				__instance.m_body.linearVelocity = velocity - back.normalized * toward;
			}
		}
	}
}
