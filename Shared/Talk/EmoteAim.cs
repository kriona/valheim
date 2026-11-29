using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Talk
{
	/// <summary>
	/// Who a player's emote is aimed at - who they're facing and what they point at - and how often the same emote is
	/// answered, kept apart from the game so they can be tested
	/// </summary>
	internal static class EmoteAim
	{
		/// <summary>
		/// How near someone has to be for a player's emote to be aimed at them, in meters, and how far either side of
		/// where the player looks they can stand for the player to be facing them, in degrees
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
		/// Picks who a player's emote is aimed at - the one nearest where they look within FaceCone, or else the nearest -
		/// out of those within range of them, all on the ground's plane
		/// </summary>
		/// <param name="from">Where the player stands</param>
		/// <param name="look">Where they look</param>
		/// <param name="others">Where each of the others stands</param>
		/// <param name="range">How near one has to be, in meters</param>
		/// <param name="cone">How far either side of where they look one can be to be faced, in degrees</param>
		/// <returns>The index of the one faced, or -1 when none is in range</returns>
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
		/// Checks whether someone answers an emote now - they haven't answered the same one in the last gap seconds - and
		/// notes that they do
		/// </summary>
		/// <param name="answered">When they last answered each emote, by the emote</param>
		/// <param name="key">The emote</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="gap">The least time between two answers to it, in seconds</param>
		/// <returns>True when they answer</returns>
		internal static bool Ready(Dictionary<string, float> answered, string key, float now, float gap)
		{
			if (answered.TryGetValue(key, out float last) && now - last < gap)
			{
				return(false);
			}
			answered[key] = now;
			return(true);
		}
	}
}
