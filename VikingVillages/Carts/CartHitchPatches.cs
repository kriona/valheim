using HarmonyLib;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Notes who a cart is being hooked up to while the game hooks it up, so only that puller's other carts come loose
	/// (see CartDetachAllPatch)
	/// </summary>
	[HarmonyPatch(typeof(Vagon), nameof(Vagon.AttachTo))]
	public static class CartAttachToPatch
	{
		/// <summary>
		/// Notes the puller
		/// </summary>
		/// <param name="go">Who the cart is hooked up to</param>
		private static void Prefix(GameObject go)
		{
			CartHitch.Attaching = go;
		}

		/// <summary>
		/// Lowers the cart's hitch to the puller's height, for a PC or NPC Dvergr (see CartHitch.DvergrHitchHeight)
		/// </summary>
		/// <param name="__instance">The cart</param>
		/// <param name="go">Who the cart is hooked up to</param>
		private static void Postfix(Vagon __instance, GameObject go)
		{
			Character puller = ((go != null) ? go.GetComponent<Character>() : null);
			if (__instance.m_attachJoin != null && VikingCore.IsVillageDvergr(puller))
			{
				__instance.m_attachJoin.connectedAnchor = new Vector3(0f, CartHitch.DvergrHitchHeight, 0f);
			}
		}

		/// <summary>
		/// Forgets the puller once the cart is hooked up, even when hooking it up failed
		/// </summary>
		private static void Finalizer()
		{
			CartHitch.Attaching = null;
		}
	}

	/// <summary>
	/// Unhooks only the carts hooked to the puller a cart is being hooked up to, rather than every cart on the client,
	/// so each viking - and the player - keeps pulling its own
	/// </summary>
	[HarmonyPatch(typeof(Vagon), nameof(Vagon.DetachAll))]
	public static class CartDetachAllPatch
	{
		/// <summary>
		/// Unhooks the puller's own carts in place of every cart
		/// </summary>
		/// <returns>False when a puller is known, so the game's own doesn't run</returns>
		private static bool Prefix()
		{
			GameObject puller = CartHitch.Attaching;
			if (puller == null)
			{
				return(true);
			}
			foreach (Vagon cart in Vagon.m_instances)
			{
				if (cart != null && cart.m_attachedObject == puller)
				{
					cart.Detach();
				}
			}
			return(false);
		}
	}
}
