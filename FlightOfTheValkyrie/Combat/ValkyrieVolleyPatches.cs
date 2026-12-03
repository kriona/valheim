using HarmonyLib;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Sets each feather of a valkyrie's volley flying her way as it's launched (see ValkyrieVolley)
	/// </summary>
	[HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
	internal static class ValkyrieVolleyPatch
	{
		/// <summary>
		/// Changes the velocity a feather of her volley is launched with, before the game sets it flying
		/// </summary>
		/// <param name="__instance">The projectile</param>
		/// <param name="owner">Who launched it</param>
		/// <param name="velocity">Its velocity</param>
		/// <param name="item">The attack's item</param>
		private static void Prefix(Projectile __instance, Character owner, ref Vector3 velocity, ItemDrop.ItemData item)
		{
			if (owner == null || item == null || item.m_shared == null || item.m_shared.m_name != ValkyrieCombat.VolleyName || owner.GetComponent<ValkyrieFlight>() == null)
			{
				return;
			}
			ValkyrieVolley.Launch(__instance, owner, ref velocity);
		}
	}

	/// <summary>
	/// Has a feather of a valkyrie's volley that hits a creature or anything else that moves go almost at once (see
	/// ValkyrieVolley.HitMoving) - the game keeps it where it hit, hanging in the air once the creature moves on
	/// </summary>
	[HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
	internal static class ValkyrieFeatherHitPatch
	{
		/// <summary>
		/// Shortens how long the feather stays when what it hit moves - something with a rigidbody, as the game tells
		/// moving things apart from what stands still
		/// </summary>
		/// <param name="__instance">The projectile</param>
		/// <param name="collider">What it hit, or null for water</param>
		private static void Postfix(Projectile __instance, Collider collider)
		{
			if (collider == null || collider.attachedRigidbody == null || !ValkyrieVolley.IsFeather(__instance))
			{
				return;
			}
			ValkyrieVolley.HitMoving(__instance);
		}
	}
}
