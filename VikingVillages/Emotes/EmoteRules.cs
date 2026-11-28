using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules for who answers a player's emote and how - which viking they're facing, what they point at, how often a
	/// viking answers the same emote, and how a dance spreads - kept apart from the game so they can be tested
	/// </summary>
	internal static class EmoteRules
	{
		/// <summary>
		/// How near a viking has to be for a player's emote to be aimed at it, in meters, and how far either side of
		/// where the player looks it can stand for them to be facing it, in degrees
		/// </summary>
		internal const float FaceRange = 8f;
		internal const float FaceCone = 30f;

		/// <summary>
		/// How far a player's point reaches, in meters, how far to the side of the line they point along something can
		/// be for them to point at it, and how much farther for each meter away it is
		/// </summary>
		internal const float PointRange = 40f;
		internal const float PointWidth = 0.6f;
		internal const float PointWidthGrowth = 0.03f;

		/// <summary>
		/// How likely a viking near a dance is to join in at each look, with no one dancing near it, how much more likely
		/// for each dancer near it, and the most likely it gets
		/// </summary>
		internal const float DanceChanceBase = 0.3f;
		internal const float DanceChancePerDancer = 0.2f;
		internal const float DanceChanceMax = 0.9f;

		/// <summary>
		/// Picks the viking a player's emote is aimed at - the one nearest where they look within FaceCone, or else the
		/// nearest - out of those within range of them, all on the ground's plane
		/// </summary>
		/// <param name="from">Where the player stands</param>
		/// <param name="look">Where they look</param>
		/// <param name="others">Where each viking stands</param>
		/// <param name="range">How near a viking has to be, in meters</param>
		/// <param name="cone">How far either side of where they look a viking can be to be faced, in degrees</param>
		/// <returns>The index of the viking, or -1 when none is in range</returns>
		internal static int Faced(Vector3 from, Vector3 look, IList<Vector3> others, float range, float cone)
		{
			Vector3 flat = new Vector3(look.x, 0f, look.z);
			int faced = -1;
			float facedAngle = cone;
			int nearest = -1;
			float nearestDistance = range;
			for (int i = 0; i < others.Count; i++)
			{
				Vector3 to = others[i] - from;
				to.y = 0f;
				float distance = to.magnitude;
				if (distance > range)
				{
					continue;
				}
				if (distance <= nearestDistance)
				{
					nearest = i;
					nearestDistance = distance;
				}
				float angle = ((distance < 0.01f || flat.sqrMagnitude < 0.0001f) ? 0f : Vector3.Angle(flat, to));
				if (angle <= facedAngle)
				{
					faced = i;
					facedAngle = angle;
				}
			}
			return(((faced >= 0) ? faced : nearest));
		}

		/// <summary>
		/// Picks what a player points at - whatever lies nearest the line they point along, ahead of them and within
		/// range, for how far to the side of it they'd allow at that distance
		/// </summary>
		/// <param name="eye">Where the line starts, at the player's eyes</param>
		/// <param name="direction">Where they point</param>
		/// <param name="centers">The middle of each thing they could point at</param>
		/// <param name="range">How far the point reaches, in meters</param>
		/// <param name="width">How far to the side of the line something can be, in meters</param>
		/// <param name="growth">How much farther to the side for each meter away it is</param>
		/// <returns>The index of what they point at, or -1 for nothing</returns>
		internal static int Pointed(Vector3 eye, Vector3 direction, IList<Vector3> centers, float range, float width, float growth)
		{
			if (direction.sqrMagnitude < 0.0001f)
			{
				return(-1);
			}
			Vector3 along = direction.normalized;
			int pointed = -1;
			float best = float.MaxValue;
			for (int i = 0; i < centers.Count; i++)
			{
				Vector3 to = centers[i] - eye;
				float ahead = Vector3.Dot(to, along);
				if (ahead <= 0f || ahead > range)
				{
					continue;
				}
				float aside = (to - along * ahead).magnitude;
				float allowed = width + growth * ahead;
				if (aside > allowed)
				{
					continue;
				}
				// Nearest the line for how far off it may be, with the nearer of two as close to it
				float score = aside / allowed + ahead * 0.0001f;
				if (score < best)
				{
					pointed = i;
					best = score;
				}
			}
			return(pointed);
		}

		/// <summary>
		/// Checks whether a viking answers an emote now - it hasn't answered the same one in the last gap seconds - and
		/// notes that it does
		/// </summary>
		/// <param name="answered">When it last answered each emote, by the emote</param>
		/// <param name="key">The emote</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="gap">The least time between two answers to it, in seconds</param>
		/// <returns>True when it answers</returns>
		internal static bool Ready(Dictionary<string, float> answered, string key, float now, float gap)
		{
			if (answered.TryGetValue(key, out float last) && now - last < gap)
			{
				return(false);
			}
			answered[key] = now;
			return(true);
		}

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
