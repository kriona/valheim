using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Has a viking's tombstone go when the items it holds would have gone from the ground (see VikingGraves.TimedOut),
	/// where a player's tombstone stays until it's emptied
	/// </summary>
	[HarmonyPatch(typeof(TombStone), nameof(TombStone.UpdateDespawn))]
	public static class VikingGraveDespawnPatch
	{
		/// <summary>
		/// Destroys a viking's tombstone this client owns once it times out, in place of the game's check
		/// </summary>
		/// <param name="__instance">The tombstone</param>
		/// <returns>False when it was destroyed</returns>
		private static bool Prefix(TombStone __instance)
		{
			ZNetView view = __instance.m_nview;
			if (view == null || !view.IsValid() || !view.IsOwner() || !view.GetZDO().GetBool(VikingCore.GraveKey) || !VikingGraves.TimedOut(view))
			{
				return(true);
			}
			view.Destroy();
			return(false);
		}
	}
}
