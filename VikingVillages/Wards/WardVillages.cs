using System;
using System.Collections.Generic;
using Kriona.Areas;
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
		/// How far inside a zone's edge the point checked in it is (see NearCities), so it isn't taken for the next zone's,
		/// in meters
		/// </summary>
		private const float ZoneInset = 0.5f;

		/// <summary>
		/// How far past a village it takes in the circle of a city run whole reaches (see WholeCities), in meters - the two
		/// circles would only touch at the village's farthest point otherwise, and rounding can put a point checked there
		/// just past the city's, which would leave the whole city out as partly run (see PartlyRun)
		/// </summary>
		internal const float WholeSlack = 1f;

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
		/// Picks the city a ward stands in, so it's reached together with the city's other wards and the points its
		/// ground loads around (see AreaChain.Reached) - of the cities whose circles hold it, the one whose middle is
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
		/// Finds the cities an area comes near - those with a point of their circle, widened by a margin, in it - checking
		/// in each zone the widened circle touches the point of the zone nearest the city's middle, since the game's area
		/// around a player or a ward is made of whole zones. A city whose widened circle is farther from the player than
		/// the area reaches is passed over
		/// </summary>
		/// <param name="cities">Each city's middle and radius, in the order of their groups</param>
		/// <param name="margin">How far past a city's circle the area can be and still come near it, in meters</param>
		/// <param name="zoneSize">How wide a zone is, in meters</param>
		/// <param name="reference">Where the player is</param>
		/// <param name="reach">The farthest from the player the area reaches, in meters</param>
		/// <param name="inArea">Checks whether a point is in the area</param>
		/// <returns>The cities' indexes, which are their groups</returns>
		internal static List<int> NearCities(List<KeyValuePair<Vector3, float>> cities, float margin, float zoneSize, Vector3 reference, float reach, Func<Vector3, bool> inArea)
		{
			List<int> near = new List<int>();
			float half = zoneSize / 2f;
			float inset = Mathf.Min(ZoneInset, half);
			for (int i = 0; i < cities.Count; i++)
			{
				Vector3 middle = cities[i].Key;
				if (DistanceXZ(reference, middle) > reach + cities[i].Value + margin)
				{
					continue;
				}
				foreach (Vector2s zone in AreaCircles.ZonesTouching(middle, cities[i].Value + margin, zoneSize))
				{
					float x = zone.x * zoneSize;
					float z = zone.y * zoneSize;
					Vector3 point = new Vector3(Mathf.Clamp(middle.x, x - half + inset, x + half - inset), middle.y, Mathf.Clamp(middle.z, z - half + inset, z + half - inset));
					if (inArea(point))
					{
						near.Add(i);
						break;
					}
				}
			}
			return(near);
		}

		/// <summary>
		/// Lists the circles of the cities whose wards a player reaches, which the wards run whole, since a city reaches
		/// past the areas around its wards - each widened to WholeSlack past a village whose middle stands in it, so the
		/// village a city is set up as is run whole with it
		/// </summary>
		/// <param name="groupsReached">The groups of the wards reached (see AreaChain.Reached)</param>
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
						radius = Mathf.Max(radius, distance + village.Value + WholeSlack);
					}
				}
				whole.Add(new KeyValuePair<Vector3, float>(cities[i].Key, radius));
			}
			return(whole);
		}

		/// <summary>
		/// Measures the distance between two points seen from above
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float DistanceXZ(Vector3 a, Vector3 b)
		{
			return(AreaCircles.DistanceXZ(a, b));
		}
	}
}
