using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Gives every Dvergr of the game's the hiding of an ice staff's smoke as it's set up, so the staff doesn't fog a
	/// city's streets (see DvergrStaffSmoke)
	/// </summary>
	/// <remarks>
	/// Start rather than Awake, so its ZDO is there to tell a Dvergr Viking from the rest
	/// </remarks>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.Start))]
	public static class DvergrStaffSmokeStartPatch
	{
		/// <summary>
		/// Adds the hiding of the smoke to a Dvergr
		/// </summary>
		/// <param name="__instance">The creature set up</param>
		private static void Postfix(Humanoid __instance)
		{
			if (DvergrSheathe.IsFor(__instance) && __instance.GetComponent<DvergrStaffSmoke>() == null)
			{
				__instance.gameObject.AddComponent<DvergrStaffSmoke>();
			}
		}
	}
}
