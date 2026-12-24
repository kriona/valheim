using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// The parts of a fast trip - flying off, the dark while she's moved and the world around where she's going loads, and
	/// flying in
	/// </summary>
	internal enum FastTravelStage
	{
		None,
		Depart,
		Dark,
		Arrive
	}

	/// <summary>
	/// The numbers behind a fast trip on a valkyrie - how long each part takes, how dark the screen is, how fast she flies
	/// and where she comes in (see FastTravel)
	/// </summary>
	internal static class FastTravelRules
	{
		/// <summary>
		/// How long she flies off, how long it's dark at least and how long she flies in, in seconds - together the 8
		/// seconds a portal takes at least (see Player.UpdateTeleport)
		/// </summary>
		public const float DepartTime = 4f;
		public const float DarkTime = 1f;
		public const float ArriveTime = 3f;

		/// <summary>
		/// How long the screen takes to go dark or clear, in seconds, as for a portal
		/// </summary>
		public const float FadeTime = 1f;

		/// <summary>
		/// How long it's been dark before the game's teleport animation shows, in seconds
		/// </summary>
		public const float SlowTime = 2f;

		/// <summary>
		/// How fast she climbs as she flies off, in meters a second
		/// </summary>
		public const float ClimbSpeed = 3f;

		/// <summary>
		/// How high above the ground or sea she arrives, how much higher she comes in from, and how far above what's under
		/// her way in she keeps, in meters
		/// </summary>
		public const float ArriveHeight = 30f;
		public const float GlideHeight = 8f;
		public const float Clearance = 15f;

		/// <summary>
		/// The farthest from the world's middle a trip goes, in meters, short of the edge that pulls players off it
		/// </summary>
		public const float WorldReach = 10300f;

		/// <summary>
		/// The least time she's taken to be short of where she arrives, in seconds, so she slows as she gets there
		/// </summary>
		private const float EaseTime = 0.75f;

		/// <summary>
		/// Works out how dark the screen is
		/// </summary>
		/// <param name="stage">The part of the trip</param>
		/// <param name="elapsed">How long that part has gone on, in seconds</param>
		/// <returns>From 0 for clear to 1 for black</returns>
		public static float Darkness(FastTravelStage stage, float elapsed)
		{
			switch (stage)
			{
				case FastTravelStage.Depart:
				{
					return(Mathf.Clamp01((elapsed - (DepartTime - FadeTime)) / FadeTime));
				}
				case FastTravelStage.Dark:
				{
					return(1f);
				}
				case FastTravelStage.Arrive:
				{
					return(Mathf.Clamp01(1f - elapsed / FadeTime));
				}
				default:
				{
					return(0f);
				}
			}
		}

		/// <summary>
		/// Works out how fast she flies across the ground as she flies off or in - as fast as she can, but never past half
		/// the way there
		/// </summary>
		/// <param name="distance">How far the trip goes, in meters</param>
		/// <param name="fastest">Her fast flying speed, in meters a second</param>
		/// <param name="time">How long she flies, in seconds</param>
		/// <returns>The speed, in meters a second</returns>
		public static float Speed(float distance, float fastest, float time)
		{
			return(Mathf.Min(fastest, distance / 2f / time));
		}

		/// <summary>
		/// Keeps a destination within the world
		/// </summary>
		/// <param name="spot">The destination</param>
		/// <returns>The destination, or the nearest spot to it within WorldReach of the world's middle</returns>
		public static Vector3 InWorld(Vector3 spot)
		{
			Vector2 across = new Vector2(spot.x, spot.z);
			if (across.magnitude <= WorldReach)
			{
				return(spot);
			}
			across = across.normalized * WorldReach;
			return(new Vector3(across.x, spot.y, across.y));
		}

		/// <summary>
		/// Works out the height she comes in from - GlideHeight above where she arrives, or higher when what's under her
		/// way in needs it
		/// </summary>
		/// <param name="arrive">The height she arrives at</param>
		/// <param name="highest">The height of the highest thing under her way in</param>
		/// <returns>The height</returns>
		public static float StartHeight(float arrive, float highest)
		{
			return(Mathf.Max(arrive + GlideHeight, highest + Clearance));
		}

		/// <summary>
		/// Works out how fast she flies in and which way, to be where she arrives as the trip ends
		/// </summary>
		/// <param name="offset">The way from her to where she arrives, in meters</param>
		/// <param name="left">How long is left, in seconds</param>
		/// <returns>The velocity, in meters a second</returns>
		public static Vector3 ArriveVelocity(Vector3 offset, float left)
		{
			return(offset / Mathf.Max(EaseTime, left));
		}
	}
}
