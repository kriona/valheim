using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Gives every Dvergr of the game's its sheathing as it's set up, so it slings its weapon on its back inside a
	/// village or city (see DvergrSheathe)
	/// </summary>
	/// <remarks>
	/// Start rather than Awake, so its ZDO is there to tell a Dvergr Viking, which keeps its own gear, from the rest
	/// </remarks>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.Start))]
	public static class DvergrSheatheStartPatch
	{
		/// <summary>
		/// Adds the sheathing to a Dvergr
		/// </summary>
		/// <param name="__instance">The creature set up</param>
		private static void Postfix(Humanoid __instance)
		{
			if (DvergrSheathe.IsFor(__instance) && __instance.GetComponent<DvergrSheathe>() == null)
			{
				__instance.gameObject.AddComponent<DvergrSheathe>();
			}
		}
	}
}
