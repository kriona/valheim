using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out which villages the Viking wards a player reaches would run only part of, so they're left out of the
	/// wards' areas whole (see WardSimulation), which city each ward stands in and the cities the wards run whole -
	/// apart from the game, so it can be tested. A village is its circle, its middle and the radius around all of it
	/// </summary>
	internal static class WardVillages
	{
		/// <summary>
		/// How far apart the points checked around a village's edge are, and those checked across it, in meters
		/// </summary>
		internal const float EdgeStep = 2f;
		internal const float FillStep = 8f;

		/// <summary>
		/// Lists the points a village's circle is checked at - its middle, points FillStep apart across it, and points
		/// EdgeStep apart around its edge
		/// </summary>
		/// <param name="middle">The village's middle</param>
		/// <param name="radius">Its radius, in meters</param>
		/// <returns>The points, at the middle's height</returns>
		internal static List<Vector3> Points(Vector3 middle, float radius)
		{
			List<Vector3> points = new List<Vector3> { middle };
			if (radius <= 0f)
			{
				return(points);
			}
			int steps = Mathf.FloorToInt(radius / FillStep);
			for (int x = -steps; x <= steps; x++)
			{
				for (int z = -steps; z <= steps; z++)
				{
					Vector2 offset = new Vector2(x * FillStep, z * FillStep);
					if ((x != 0 || z != 0) && offset.magnitude <= radius)
					{
						points.Add(new Vector3(middle.x + offset.x, middle.y, middle.z + offset.y));
					}
				}
			}
			int around = Mathf.Max(8, Mathf.CeilToInt(2f * Mathf.PI * radius / EdgeStep));
			for (int i = 0; i < around; i++)
			{
				float angle = 2f * Mathf.PI * i / around;
				points.Add(new Vector3(middle.x + Mathf.Cos(angle) * radius, middle.y, middle.z + Mathf.Sin(angle) * radius));
			}
			return(points);
		}

		/// <summary>
		/// Picks the villages the wards would run only part of - those with a point the wards run, and a point neither
		/// the wards nor the game's own area around the player runs. A village wholly run, by the wards alone or with
		/// the player's area, and one the wards don't reach at all, are left be
		/// </summary>
		/// <param name="circles">Each village's middle and radius</param>
		/// <param name="byWards">Checks whether a point is in the area around any of the wards</param>
		/// <param name="byPlayer">Checks whether a point is in the game's own area around the player</param>
		/// <returns>The villages picked, in the order given</returns>
		internal static List<KeyValuePair<Vector3, float>> PartlyRun(List<KeyValuePair<Vector3, float>> circles, Func<Vector3, bool> byWards, Func<Vector3, bool> byPlayer)
		{
			List<KeyValuePair<Vector3, float>> partly = new List<KeyValuePair<Vector3, float>>();
			foreach (KeyValuePair<Vector3, float> circle in circles)
			{
				bool reached = false;
				bool whole = true;
				foreach (Vector3 point in Points(circle.Key, circle.Value))
				{
					if (byWards(point))
					{
						reached = true;
					}
					else if (!byPlayer(point))
					{
						whole = false;
					}
					if (reached && !whole)
					{
						partly.Add(circle);
						break;
					}
				}
			}
			return(partly);
		}

		/// <summary>
		/// Checks whether a point is within any of the villages, seen from above
		/// </summary>
		/// <param name="circles">Each village's middle and radius</param>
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
		/// Picks the city a ward stands in, so it's reached together with the city's other wards and the points its
		/// ground loads around (see WardChain.Reached) - of the cities whose circles hold it, the one whose middle is
		/// nearest
		/// </summary>
		/// <param name="ward">Where the ward is</param>
		/// <param name="cities">Each city's middle and the radius around all of its ground, in the order of their groups</param>
		/// <returns>The city's index, or -1 when the ward stands in none</returns>
		internal static int GroupOf(Vector3 ward, List<KeyValuePair<Vector3, float>> cities)
		{
			int picked = -1;
			float nearest = float.MaxValue;
			for (int i = 0; i < cities.Count; i++)
			{
				float distance = DistanceXZ(cities[i].Key, ward);
				if (distance <= cities[i].Value && distance < nearest)
				{
					picked = i;
					nearest = distance;
				}
			}
			return(picked);
		}

		/// <summary>
		/// Lists the circles of the cities whose wards a player reaches, which the wards run whole, since a city reaches
		/// past the areas around its wards - each widened to take in a village whose middle stands in it, so the
		/// village a city is set up as is run whole with it
		/// </summary>
		/// <param name="groupsReached">The groups of the wards reached (see WardChain.Reached)</param>
		/// <param name="cities">Each city's middle and the radius around all of its ground, in the order of their groups</param>
		/// <param name="villages">Each village's middle and radius</param>
		/// <returns>The cities' middles and radii, in the order of their groups</returns>
		internal static List<KeyValuePair<Vector3, float>> WholeCities(HashSet<int> groupsReached, List<KeyValuePair<Vector3, float>> cities, List<KeyValuePair<Vector3, float>> villages)
		{
			List<KeyValuePair<Vector3, float>> whole = new List<KeyValuePair<Vector3, float>>();
			for (int i = 0; i < cities.Count; i++)
			{
				if (!groupsReached.Contains(i))
				{
					continue;
				}
				float radius = cities[i].Value;
				foreach (KeyValuePair<Vector3, float> village in villages)
				{
					float distance = DistanceXZ(cities[i].Key, village.Key);
					if (distance <= cities[i].Value)
					{
						radius = Mathf.Max(radius, distance + village.Value);
					}
				}
				whole.Add(new KeyValuePair<Vector3, float>(cities[i].Key, radius));
			}
			return(whole);
		}

		/// <summary>
		/// Checks whether a zone lies wholly within one of the villages, so nothing in it is run through the wards when
		/// they leave that village out - every corner of its square in the village's circle
		/// </summary>
		/// <param name="circles">Each village's middle and radius</param>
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
		/// Checks whether two lists of villages are the same, in the same order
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
		/// Measures the distance between two points seen from above
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float DistanceXZ(Vector3 a, Vector3 b)
		{
			float x = a.x - b.x;
			float z = a.z - b.z;
			return(Mathf.Sqrt(x * x + z * z));
		}
	}
}
