using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Areas
{
	/// <summary>
	/// Circles on the ground, each a middle and a radius seen from above, and the zones around them - apart from the
	/// game, so they can be tested
	/// </summary>
	internal static class AreaCircles
	{
		/// <summary>
		/// Checks whether a point is within any of the circles, seen from above
		/// </summary>
		/// <param name="circles">Each circle's middle and radius</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InAny(List<KeyValuePair<Vector3, float>> circles, Vector3 point)
		{
			foreach (KeyValuePair<Vector3, float> circle in circles)
			{
				if (DistanceXZ(circle.Key, point) <= circle.Value)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is in one of an area's zones and out of the circles left out of it
		/// </summary>
		/// <param name="zones">The area's zones</param>
		/// <param name="excluded">The circles left out of the area, each by its middle and radius</param>
		/// <param name="zone">The point's zone</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InZones(HashSet<Vector2s> zones, List<KeyValuePair<Vector3, float>> excluded, Vector2s zone, Vector3 point)
		{
			return(zones.Contains(zone) && !InAny(excluded, point));
		}

		/// <summary>
		/// Checks whether a zone lies wholly within one of the circles - every corner of its square in the circle
		/// </summary>
		/// <param name="circles">Each circle's middle and radius</param>
		/// <param name="zoneCenter">The middle of the zone</param>
		/// <param name="zoneSize">How wide a zone is, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool ZoneWithin(List<KeyValuePair<Vector3, float>> circles, Vector3 zoneCenter, float zoneSize)
		{
			float half = zoneSize / 2f;
			foreach (KeyValuePair<Vector3, float> circle in circles)
			{
				bool inside = true;
				for (int corner = 0; corner < 4 && inside; corner++)
				{
					Vector3 point = new Vector3(zoneCenter.x + (((corner & 1) == 0) ? -half : half), 0f, zoneCenter.z + (((corner & 2) == 0) ? -half : half));
					inside = (DistanceXZ(circle.Key, point) <= circle.Value);
				}
				if (inside)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether two lists of circles are the same, in the same order
		/// </summary>
		/// <param name="a">One list</param>
		/// <param name="b">The other</param>
		/// <returns>True when they are</returns>
		internal static bool Same(List<KeyValuePair<Vector3, float>> a, List<KeyValuePair<Vector3, float>> b)
		{
			if (a.Count != b.Count)
			{
				return(false);
			}
			for (int i = 0; i < a.Count; i++)
			{
				if (a[i].Key != b[i].Key || a[i].Value != b[i].Value)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Lists the zones a circle touches, numbered the way ZoneSystem.GetZone numbers them - leaving out the corners of
		/// the square around it, which a circle wider than a zone or two misses
		/// </summary>
		/// <param name="middle">The circle's middle</param>
		/// <param name="radius">Its radius, in meters</param>
		/// <param name="zoneSize">How wide a zone is, in meters</param>
		/// <returns>The zones</returns>
		internal static List<Vector2s> ZonesTouching(Vector3 middle, float radius, float zoneSize)
		{
			List<Vector2s> zones = new List<Vector2s>();
			float half = zoneSize / 2f;
			int minX = Mathf.FloorToInt((middle.x - radius + half) / zoneSize);
			int maxX = Mathf.FloorToInt((middle.x + radius + half) / zoneSize);
			int minY = Mathf.FloorToInt((middle.z - radius + half) / zoneSize);
			int maxY = Mathf.FloorToInt((middle.z + radius + half) / zoneSize);
			for (int x = minX; x <= maxX; x++)
			{
				for (int y = minY; y <= maxY; y++)
				{
					float dx = Mathf.Max(0f, Mathf.Abs(middle.x - x * zoneSize) - half);
					float dz = Mathf.Max(0f, Mathf.Abs(middle.z - y * zoneSize) - half);
					if (dx * dx + dz * dz <= radius * radius)
					{
						zones.Add(new Vector2s(x, y));
					}
				}
			}
			return(zones);
		}

		/// <summary>
		/// Checks whether a zone is within a number of zones of another, either way along the ground
		/// </summary>
		/// <param name="center">The zone in the middle</param>
		/// <param name="zone">The zone</param>
		/// <param name="zones">How many zones away it can be</param>
		/// <returns>True when it is</returns>
		internal static bool ZonesWithin(Vector2s center, Vector2s zone, int zones)
		{
			return(Mathf.Abs(zone.x - center.x) <= zones && Mathf.Abs(zone.y - center.y) <= zones);
		}

		/// <summary>
		/// Measures the distance between two points seen from above
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		internal static float DistanceXZ(Vector3 a, Vector3 b)
		{
			float x = a.x - b.x;
			float z = a.z - b.z;
			return(Mathf.Sqrt(x * x + z * z));
		}
	}
}
