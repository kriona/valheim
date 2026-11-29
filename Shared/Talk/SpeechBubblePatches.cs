using HarmonyLib;

namespace Kriona.Talk
{
	/// <summary>
	/// Places the mod's speech bubbles (see SpeechBubbles) once the game has placed its own
	/// </summary>
	[HarmonyPatch(typeof(Chat), nameof(Chat.UpdateNpcTexts))]
	internal static class SpeechBubbleChatPatch
	{
		/// <summary>
		/// Places the bubbles
		/// </summary>
		private static void Postfix()
		{
			SpeechBubbles.Place();
		}
	}

	/// <summary>
	/// Places the mod's speech bubbles (see SpeechBubbles) once the camera has moved, so they keep up with it
	/// </summary>
	/// <remarks>
	/// Unity runs different scripts' LateUpdates in no set order, so the game's own placing can go by the camera from
	/// the frame before
	/// </remarks>
	[HarmonyPatch(typeof(GameCamera), nameof(GameCamera.LateUpdate))]
	internal static class SpeechBubbleCameraPatch
	{
		/// <summary>
		/// Places the bubbles
		/// </summary>
		private static void Postfix()
		{
			SpeechBubbles.Place();
		}
	}
}
