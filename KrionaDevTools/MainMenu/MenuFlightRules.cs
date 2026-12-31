using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// The math of flying the main menu's camera - which way it looks and how fast it goes
	/// </summary>
	internal static class MenuFlightRules
	{
		/// <summary>
		/// The speed a flight starts at, in meters a second
		/// </summary>
		public const float StartSpeed = 10f;

		/// <summary>
		/// How many times faster the camera flies while the sprint key is held
		/// </summary>
		public const float SprintFactor = 3f;

		private const float MinSpeed = 1f;
		private const float MaxSpeed = 100f;

		/// <summary>
		/// How much one notch of the mouse wheel changes the speed
		/// </summary>
		private const float SpeedStep = 1.25f;

		/// <summary>
		/// The furthest up or down the camera looks, in degrees, short of the poles where it would flip over
		/// </summary>
		private const float MaxPitch = 89f;

		/// <summary>
		/// Works out the angles the camera looks at from the way it faces
		/// </summary>
		/// <param name="forward">The way it faces</param>
		/// <returns>The turn to the right from north as x and the tilt down from level as y, in degrees</returns>
		public static Vector2 LookAngles(Vector3 forward)
		{
			float level = Mathf.Sqrt(forward.x * forward.x + forward.z * forward.z);
			return(new Vector2(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, Mathf.Atan2(-forward.y, level) * Mathf.Rad2Deg));
		}

		/// <summary>
		/// Turns the camera by a move of the mouse
		/// </summary>
		/// <param name="angles">The angles it looks at (see LookAngles)</param>
		/// <param name="mouse">How far the mouse moved, right and up</param>
		/// <returns>The new angles</returns>
		public static Vector2 Turn(Vector2 angles, Vector2 mouse)
		{
			return(new Vector2(Mathf.Repeat(angles.x + mouse.x, 360f), Mathf.Clamp(angles.y - mouse.y, -MaxPitch, MaxPitch)));
		}

		/// <summary>
		/// Changes the speed by a turn of the mouse wheel
		/// </summary>
		/// <param name="speed">The speed, in meters a second</param>
		/// <param name="scroll">The wheel's turn, above 0 for faster and below 0 for slower</param>
		/// <returns>The new speed</returns>
		public static float ChangeSpeed(float speed, float scroll)
		{
			if (scroll == 0f)
			{
				return(speed);
			}
			return(Mathf.Clamp(((scroll > 0f) ? (speed * SpeedStep) : (speed / SpeedStep)), MinSpeed, MaxSpeed));
		}
	}
}
