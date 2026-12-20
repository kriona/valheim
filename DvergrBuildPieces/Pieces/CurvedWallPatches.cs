using System;
using HarmonyLib;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Takes a curved wall's other half down with it when one half is taken down or broken (see CurvedWall)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Destroy), new Type[] { typeof(HitData), typeof(bool) })]
	public static class CurvedWallDestroyPatch
	{
		/// <summary>
		/// Finds the other half while this one's ZDO is still there
		/// </summary>
		/// <param name="__instance">The half being destroyed</param>
		/// <param name="__state">Set to the other half, or null when it's not a half or the other isn't loaded</param>
		private static void Prefix(WearNTear __instance, out WearNTear __state)
		{
			__state = CurvedWall.Partner(__instance);
		}

		/// <summary>
		/// Takes the other half down too, dropping what it cost unless this half's drop was blocked
		/// </summary>
		/// <param name="__instance">The half being destroyed</param>
		/// <param name="blockDrop">Whether this half dropped nothing</param>
		/// <param name="__state">The other half, or null</param>
		private static void Postfix(WearNTear __instance, bool blockDrop, WearNTear __state)
		{
			CurvedWall.Forget(__instance);
			if (__state != null)
			{
				__state.Remove(blockDrop);
			}
		}
	}

	/// <summary>
	/// Highlights a curved wall's other half with the one under the hammer, so the curve shows as one piece
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Highlight))]
	public static class CurvedWallHighlightPatch
	{
		/// <summary>
		/// Whether the other half is being highlighted, so it doesn't highlight this one back
		/// </summary>
		private static bool busy;

		/// <summary>
		/// Highlights the other half
		/// </summary>
		/// <param name="__instance">The half under the hammer</param>
		private static void Postfix(WearNTear __instance)
		{
			if (busy)
			{
				return;
			}
			WearNTear partner = CurvedWall.Partner(__instance);
			if (partner == null)
			{
				return;
			}
			busy = true;
			try
			{
				partner.Highlight();
			}
			finally
			{
				busy = false;
			}
		}
	}

	/// <summary>
	/// Repairs a curved wall's other half with the one under the hammer, and counts the curve as repaired when either half
	/// needed it
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Repair))]
	public static class CurvedWallRepairPatch
	{
		/// <summary>
		/// Whether the other half is being repaired, so it doesn't repair this one back
		/// </summary>
		private static bool busy;

		/// <summary>
		/// Repairs the other half
		/// </summary>
		/// <param name="__instance">The half under the hammer</param>
		/// <param name="__result">Whether this half was repaired, set to true when the other was</param>
		private static void Postfix(WearNTear __instance, ref bool __result)
		{
			if (busy)
			{
				return;
			}
			WearNTear partner = CurvedWall.Partner(__instance);
			if (partner == null)
			{
				return;
			}
			busy = true;
			try
			{
				if (partner.Repair())
				{
					__result = true;
				}
			}
			finally
			{
				busy = false;
			}
		}
	}
}
