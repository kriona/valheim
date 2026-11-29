using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules for how the vikings answer a player's emote - when something happened lately enough to count, who's
	/// stronger, how a dance and a yawn spread and where they sit at a fire - kept apart from the game so they can be tested. Who
	/// an emote is aimed at, and how often the same one is answered, is in EmoteAim
	/// </summary>
	internal static class EmoteRules
	{
		/// <summary>
		/// How likely a viking near a dance is to join in at each look, with no one dancing near it, how much more likely
		/// for each dancer near it, and the most likely it gets
		/// </summary>
		internal const float DanceChanceBase = 0.3f;
		internal const float DanceChancePerDancer = 0.2f;
		internal const float DanceChanceMax = 0.9f;

		/// <summary>
		/// How likely a viking that sees a player yawn yawns too - the one they face, and one among those around at the
		/// nearest and the farthest it can catch it from, in meters, fading in between
		/// </summary>
		internal const float YawnFacedChance = 0.6f;
		internal const float YawnNearChance = 0.35f;
		internal const float YawnFarChance = 0.1f;
		internal const float YawnNear = 4f;
		internal const float YawnFar = 20f;

		/// <summary>
		/// Checks whether something happened in the last few seconds
		/// </summary>
		/// <param name="at">When it happened, in seconds, or float.MinValue for never</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="window">How many seconds back counts</param>
		/// <returns>True when it did</returns>
		internal static bool Within(float at, float now, float window)
		{
			return(at > float.MinValue && now >= at && now - at <= window);
		}

		/// <summary>
		/// Checks whether something happened lately, by the ZNet time ticks it was noted at
		/// </summary>
		/// <param name="at">When it happened, or 0 for never</param>
		/// <param name="now">The time</param>
		/// <param name="window">How long back counts, in ticks</param>
		/// <returns>True when it did</returns>
		internal static bool Lately(long at, long now, long window)
		{
			return(at > 0L && now >= at && now - at <= window);
		}

		/// <summary>
		/// Checks whether a viking is at least as good at fighting as a player flexing at it, by the best of their fighting
		/// skills
		/// </summary>
		/// <param name="viking">The viking's best fighting skill</param>
		/// <param name="player">The player's</param>
		/// <returns>True when it is</returns>
		internal static bool Stronger(float viking, float player)
		{
			return(viking >= player);
		}

		/// <summary>
		/// Works out how likely a viking near a dance is to join in, at each look, by how many are dancing near it
		/// </summary>
		/// <param name="dancers">How many are dancing near it, players and vikings</param>
		/// <returns>The chance, 0 to 1</returns>
		internal static float DanceChance(int dancers)
		{
			return(Mathf.Min(DanceChanceMax, DanceChanceBase + DanceChancePerDancer * Mathf.Max(0, dancers)));
		}

		/// <summary>
		/// Works out how likely a viking that sees a player yawn is to catch it
		/// </summary>
		/// <param name="faced">Whether the player faces it</param>
		/// <param name="distance">How far it is from the player, in meters</param>
		/// <returns>The chance, 0 to 1</returns>
		internal static float YawnChance(bool faced, float distance)
		{
			if (faced)
			{
				return(YawnFacedChance);
			}
			return(Mathf.Lerp(YawnNearChance, YawnFarChance, Mathf.InverseLerp(YawnNear, YawnFar, distance)));
		}

		/// <summary>
		/// Works out where by a fire a viking sits down to join a player resting at it - on the ring the player is on,
		/// a step around it for each who joins, one side then the other (see VillageLife.Fan)
		/// </summary>
		/// <param name="fire">Where the fire is</param>
		/// <param name="player">Where the player is</param>
		/// <param name="index">Which of those joining it is, from 0</param>
		/// <param name="spacing">How far apart they sit, in meters</param>
		/// <returns>The spot, at the player's height</returns>
		internal static Vector3 FireSpot(Vector3 fire, Vector3 player, int index, float spacing)
		{
			Vector3 outward = player - fire;
			outward.y = 0f;
			float radius = Mathf.Max(1.5f, outward.magnitude);
			float angle = ((outward.sqrMagnitude < 0.01f) ? 0f : Mathf.Atan2(outward.x, outward.z));
			int step = index + 1;
			float turn = ((step + 1) / 2) * (spacing / radius) * (((step % 2) == 1) ? 1f : -1f);
			angle += turn;
			return(new Vector3(fire.x + Mathf.Sin(angle) * radius, player.y, fire.z + Mathf.Cos(angle) * radius));
		}
	}
}
