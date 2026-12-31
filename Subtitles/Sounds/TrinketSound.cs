using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Has the sound of another player's trinket going off fade with distance
	/// </summary>
	/// <remarks>
	/// The game's sound turns 2D with distance, fully by 45 m, and Unity plays a 2D sound at full volume however far
	/// away it is
	/// </remarks>
	internal static class TrinketSound
	{
		/// <summary>
		/// The effect of a trinket going off
		/// </summary>
		private const string Effect = "fx_Adrenaline1";

		/// <summary>
		/// Has a sound come from its place in the world at any distance, when it's another player's trinket going off
		/// </summary>
		/// <param name="sfx">The sound, about to play</param>
		public static void Fade(ZSFX sfx)
		{
			Transform parent = sfx.transform.parent;
			if (parent == null || Utils.GetPrefabName(parent.gameObject) != Effect)
			{
				return;
			}
			ZNetView view = parent.GetComponent<ZNetView>();
			if (view != null && view.IsValid() && !view.IsOwner())
			{
				sfx.m_audioSource.spatialBlend = 1f;
			}
		}
	}
}
