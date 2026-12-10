using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the game's talk from turning one of the Dvergr toward the nearest player while it shakes hands, or is
	/// taken over to on command (see HandshakePose and ForcedShake) - the game turns a Dvergr standing still toward the
	/// player it talks to every frame, which would pull it away from facing the one whose hand it shakes
	/// </summary>
	[HarmonyPatch(typeof(NpcTalk), nameof(NpcTalk.Update))]
	public static class HandshakeTalkPatch
	{
		/// <summary>
		/// Lets the Dvergr finish saying what it has queued, but skips the rest of its talk's update while it shakes hands
		/// </summary>
		/// <param name="__instance">The Dvergr's talk</param>
		/// <returns>False to skip the talk's update</returns>
		private static bool Prefix(NpcTalk __instance)
		{
			Character character = __instance.m_character;
			if (character == null || !(HandshakePose.Involves(character) || ForcedShake.Has(character)))
			{
				return(true);
			}
			__instance.UpdateSayQueue();
			return(false);
		}
	}
}
