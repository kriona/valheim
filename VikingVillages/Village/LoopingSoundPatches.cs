using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps each looping sound in the game's list of them once, however often it's turned off and on, like a fire going
	/// out and being lit again. The game adds a sound each time it starts and takes it out only once it's destroyed, and
	/// it sorts the list every 16 frames to quiet all but the nearest of a kind. Sounds listed again and again would
	/// make that slower the longer a village stays loaded, and count against their own limit until even the nearest went
	/// quiet
	/// </summary>
	[HarmonyPatch(typeof(AudioMan), nameof(AudioMan.RegisterLoopingSound))]
	public static class LoopingSoundPatch
	{
		/// <summary>
		/// Skips listing a sound that's already listed - it keeps its place, and whether it's quieted, from when it was
		/// first listed
		/// </summary>
		/// <param name="__instance">The game's audio manager</param>
		/// <param name="sfx">The sound starting</param>
		/// <returns>False when the sound is already listed, to skip it</returns>
		private static bool Prefix(AudioMan __instance, ZSFX sfx)
		{
			if (!__instance.m_loopingSfx.Contains(sfx))
			{
				return(true);
			}
			if (TestLog.On)
			{
				ZNetView view = sfx.GetComponentInParent<ZNetView>();
				TestLog.Count("Looping sounds started again", Utils.GetPrefabName((view != null) ? view.gameObject : sfx.gameObject));
			}
			return(false);
		}
	}
}
