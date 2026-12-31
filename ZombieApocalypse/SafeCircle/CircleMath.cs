using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// The plain math of the safe circle - what's inside it, the points around its edge and the glow's pulse - kept
	/// apart from the engine so it can be tested
	/// </summary>
	internal static class CircleMath
	{
		/// <summary>
		/// The height above which a point is inside a dungeon, as Character.InInterior has it
		/// </summary>
		public const float InteriorHeight = 3000f;

		/// <summary>
		/// The most degrees around the circle WayAround goes at once, so walking there directly doesn't cut through a
		/// small circle
		/// </summary>
		private const float MaxTurn = 20f;

		/// <summary>
		/// Checks whether a point on the surface is within a distance of the circle's center, measured flat - a point in a
		/// dungeon never is
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">How far from the center counts</param>
		/// <param name="point">The point</param>
		/// <returns>True when it's within the distance</returns>
		public static bool Within(Vector3 center, float radius, Vector3 point)
		{
			if (radius <= 0f || point.y > InteriorHeight)
			{
				return(false);
			}
			float dx = point.x - center.x;
			float dz = point.z - center.z;
			return(dx * dx + dz * dz < radius * radius);
		}

		/// <summary>
		/// How many pieces the circle's edge is split into so each is about a length long, between a least and a most
		/// </summary>
		/// <param name="radius">The circle's radius</param>
		/// <param name="length">How long each piece should be</param>
		/// <param name="min">The fewest pieces</param>
		/// <param name="max">The most pieces</param>
		/// <returns>The number of pieces</returns>
		public static int Segments(float radius, float length, int min, int max)
		{
			int count = Mathf.CeilToInt(2f * Mathf.PI * radius / length);
			return(Mathf.Clamp(count, min, max));
		}

		/// <summary>
		/// The flat point on the circle's edge at one of a number of evenly spaced places around it, starting due north
		/// and going clockwise seen from above
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		/// <param name="index">Which place</param>
		/// <param name="count">How many places there are</param>
		/// <returns>The point, at the center's height</returns>
		public static Vector3 EdgePoint(Vector3 center, float radius, int index, int count)
		{
			return(EdgePointAt(center, radius, 2f * Mathf.PI * index / count));
		}

		/// <summary>
		/// The flat point on the circle's edge at an angle, measured clockwise from due north seen from above
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		/// <param name="angle">The angle in radians</param>
		/// <returns>The point, at the center's height</returns>
		public static Vector3 EdgePointAt(Vector3 center, float radius, float angle)
		{
			return(new Vector3(center.x + Mathf.Sin(angle) * radius, center.y, center.z + Mathf.Cos(angle) * radius));
		}

		/// <summary>
		/// The angle of a point seen from the circle's center, measured clockwise from due north seen from above, as
		/// EdgePointAt takes it
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="point">The point</param>
		/// <returns>The angle in radians, from -pi to pi</returns>
		public static float AngleOf(Vector3 center, Vector3 point)
		{
			return(Mathf.Atan2(point.x - center.x, point.z - center.z));
		}

		/// <summary>
		/// Which of a number of evenly spaced places around the circle, as EdgePoint numbers them, is nearest an angle
		/// </summary>
		/// <param name="angle">The angle in radians, clockwise from due north seen from above, any number of turns</param>
		/// <param name="count">How many places there are</param>
		/// <returns>The place, from 0 to count - 1</returns>
		public static int PlaceAt(float angle, int count)
		{
			int place = Mathf.RoundToInt(angle / (2f * Mathf.PI) * count);
			return(Wrap(place, count));
		}

		/// <summary>
		/// Wraps a place's number around the circle, so one past the last is the first
		/// </summary>
		/// <param name="place">The place's number, which may be below 0 or past the last</param>
		/// <param name="count">How many places there are</param>
		/// <returns>The place, from 0 to count - 1</returns>
		public static int Wrap(int place, int count)
		{
			return(((place % count) + count) % count);
		}

		/// <summary>
		/// How far a point is from the circle's edge, measured flat, whether it's inside or outside
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		/// <param name="point">The point</param>
		/// <returns>The distance in meters</returns>
		public static float DistanceToEdge(Vector3 center, float radius, Vector3 point)
		{
			float dx = point.x - center.x;
			float dz = point.z - center.z;
			return(Mathf.Abs(Mathf.Sqrt(dx * dx + dz * dz) - radius));
		}

		/// <summary>
		/// Checks whether the flat line between two points passes through the circle
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		/// <param name="from">Where the line starts</param>
		/// <param name="to">Where the line ends</param>
		/// <returns>True when any of the line is inside</returns>
		public static bool Crosses(Vector3 center, float radius, Vector3 from, Vector3 to)
		{
			Vector2 start = new Vector2(from.x - center.x, from.z - center.z);
			Vector2 line = new Vector2(to.x - from.x, to.z - from.z);
			float along = ((line.sqrMagnitude > 0f) ? Mathf.Clamp01(-Vector2.Dot(start, line) / line.sqrMagnitude) : 0f);
			return((start + line * along).sqrMagnitude < radius * radius);
		}

		/// <summary>
		/// The next point to walk to on the way around the circle to the spot outside it nearest a point, the shorter way
		/// around
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="distance">How far from the center to walk, which is past the circle's edge</param>
		/// <param name="step">How far around to go at most, in meters</param>
		/// <param name="from">Where the walk is now</param>
		/// <param name="to">The point to get near</param>
		/// <returns>The next point, at the center's height</returns>
		public static Vector3 WayAround(Vector3 center, float distance, float step, Vector3 from, Vector3 to)
		{
			float start = AngleOf(center, from);
			float turn = Mathf.DeltaAngle(start * Mathf.Rad2Deg, AngleOf(center, to) * Mathf.Rad2Deg);
			float most = Mathf.Min(step / distance * Mathf.Rad2Deg, MaxTurn);
			return(EdgePointAt(center, distance, start + Mathf.Clamp(turn, -most, most) * Mathf.Deg2Rad));
		}

		/// <summary>
		/// A value that swings smoothly from a least to a most and back over a period
		/// </summary>
		/// <param name="time">Seconds, from any start</param>
		/// <param name="period">Seconds from the least to the most and back</param>
		/// <param name="min">The least</param>
		/// <param name="max">The most</param>
		/// <returns>The value at that time</returns>
		public static float Pulse(float time, float period, float min, float max)
		{
			float wave = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * time / period);
			return(min + (max - min) * wave);
		}
	}
}
