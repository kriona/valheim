using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Works out which way a subtitle's arrow points and how big it is
	/// </summary>
	internal static class Bearing
	{
		/// <summary>
		/// How far away a sound can be with its arrow still full size, in meters
		/// </summary>
		private const float FullSizeDistance = 5f;

		/// <summary>
		/// How far away a sound's arrow is smallest from, in meters
		/// </summary>
		private const float SmallestDistance = 50f;

		/// <summary>
		/// The size of the smallest arrow, as a part of the full size - any smaller and its direction is hard to read
		/// </summary>
		private const float SmallestSize = 0.6f;

		/// <summary>
		/// Works out how big the arrow to a sound is
		/// </summary>
		/// <param name="listener">Where the player is</param>
		/// <param name="sound">Where the sound is</param>
		/// <returns>Its size, 1 for full size</returns>
		public static float Size(Vector3 listener, Vector3 sound)
		{
			float far = Mathf.InverseLerp(FullSizeDistance, SmallestDistance, Vector3.Distance(listener, sound));
			return(Mathf.Lerp(1f, SmallestSize, far));
		}

		/// <summary>
		/// Works out the direction from the player to a sound as seen from above with the camera facing up - up for one
		/// ahead, right for one to the right, down for one behind
		/// </summary>
		/// <param name="listener">Where the player is</param>
		/// <param name="sound">Where the sound is</param>
		/// <param name="cameraRight">The way the camera's right side points, which is level however far up or down it
		/// looks</param>
		/// <returns>The direction on screen, as a unit vector</returns>
		public static Vector2 OnScreen(Vector3 listener, Vector3 sound, Vector3 cameraRight)
		{
			Vector2 right = new Vector2(cameraRight.x, cameraRight.z).normalized;
			// A quarter turn left of the right side is ahead
			Vector2 ahead = new Vector2(-right.y, right.x);
			Vector2 toSound = new Vector2(sound.x - listener.x, sound.z - listener.z);
			Vector2 direction = new Vector2(Vector2.Dot(toSound, right), Vector2.Dot(toSound, ahead));
			return((direction.sqrMagnitude < 0.0001f) ? Vector2.up : direction.normalized);
		}
	}
}
