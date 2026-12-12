using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a city's standing stone from being mined - a hit on it shows the game's Immune text and does nothing to it
	/// (see CityStone)
	/// </summary>
	[HarmonyPatch(typeof(Destructible), nameof(Destructible.RPC_Damage))]
	public static class CityStoneDamagePatch
	{
		/// <summary>
		/// Turns away a hit on a city's standing stone, on the client that owns it, where the game applies the hit
		/// </summary>
		/// <param name="__instance">What was hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False for a city's standing stone, so the game doesn't damage it</returns>
		private static bool Prefix(Destructible __instance, HitData hit)
		{
			ZNetView view = __instance.m_nview;
			if (view == null || !view.IsValid() || !view.IsOwner() || !view.GetZDO().GetBool(CityStone.StoneKey))
			{
				return(true);
			}
			DamageText.instance.ShowText(HitData.DamageModifier.Immune, hit.m_point, 0f);
			return(false);
		}
	}
}
