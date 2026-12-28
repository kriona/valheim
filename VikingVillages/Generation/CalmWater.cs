using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a storm's waves down around what stands low over the water, like a harbor's decks, both the waves seen and
	/// those boats ride on
	/// </summary>
	/// <remarks>
	/// The game sizes its waves by the depth of the sea at the 4 corners of each zone, up to 10 meters deep, and blends
	/// between them (see WaterVolume.Depth and its shader's _depth). The corners around an area are given the depths of
	/// shallower water, only as much as keeps the waves small all over the area, so they grow back as near to it as they
	/// can (see Limits). Zones share their corners, so there's no edge between them. The areas are kept in the world's
	/// global keys, which the server saves and sends to every client, and each client calms its own water
	/// </remarks>
	internal static class CalmWater
	{
		/// <summary>
		/// The most the waves in calm water can be, as a share of those out on the deep sea
		/// </summary>
		internal const float WaveShare = 0.1f;

		/// <summary>
		/// How deep the sea is where its waves are as big as they get, in meters (see WaterVolume.DetectWaterDepth)
		/// </summary>
		private const float FullDepth = 10f;

		/// <summary>
		/// How much of their full size the waves gain or lose a second as an area is added or taken away while its water
		/// is loaded, and how often the areas are read again, in seconds
		/// </summary>
		private const float ChangeSpeed = 0.3f;
		private const float ReadInterval = 1f;

		/// <summary>
		/// The start of the global keys the areas are kept in, in lower case as the game keeps its keys, and what comes
		/// between the numbers after it
		/// </summary>
		private const string KeyStart = "kriona.vikingvillages.calmwater";
		private const char Separator = ':';

		/// <summary>
		/// How far apart the points of an area are that Limits keeps calm, in meters, how far over WaveShare the waves at
		/// one may be left, and the most times it goes over them
		/// </summary>
		private const float PointStep = 3f;
		private const float Slack = 0.002f;
		private const int MostRounds = 100;

		/// <summary>
		/// Which way each corner of a zone lies from its southwest one, in the order the game keeps their depths (see
		/// Heightmap.UpdateCornerDepths)
		/// </summary>
		private static readonly Vector2Int[] Corners = { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(0, 0) };

		/// <summary>
		/// A rectangle of calm water - its middle on the ground, x east and y north, half its size along its own x and
		/// y, and how far its x is turned from east toward north, in degrees
		/// </summary>
		internal struct Area
		{
			public Vector2 Middle;
			public Vector2 Half;
			public float Turn;
		}

		/// <summary>
		/// The areas as last read, how deep the corners around them can count as (see Limits), when they're read next, by
		/// Time.time, and whether some water is still changing
		/// </summary>
		private static List<Area> areas = new List<Area>();
		private static Dictionary<Vector2Int, float> limits = new Dictionary<Vector2Int, float>();
		private static float nextRead;
		private static bool changing;

		/// <summary>
		/// Calms the water in a rectangle, for every player and until it's taken away
		/// </summary>
		/// <param name="middle">The rectangle's middle</param>
		/// <param name="along">The way its x runs</param>
		/// <param name="half">Half its size along its x and its y, in meters</param>
		internal static void Add(Vector3 middle, Vector3 along, Vector2 half)
		{
			ZoneSystem.instance.SetGlobalKey(Key(new Area { Middle = new Vector2(middle.x, middle.z), Half = half, Turn = Mathf.Atan2(along.z, along.x) * Mathf.Rad2Deg }));
			nextRead = 0f;
		}

		/// <summary>
		/// Takes away the calm water whose middle is near a point
		/// </summary>
		/// <param name="center">The point</param>
		/// <param name="reach">How far from it to look, in meters</param>
		internal static void Clear(Vector3 center, float reach)
		{
			foreach (string key in ZoneSystem.instance.GetGlobalKeys())
			{
				if (TryRead(key, out Area area) && Vector2.Distance(area.Middle, new Vector2(center.x, center.z)) <= reach)
				{
					ZoneSystem.instance.RemoveGlobalKey(key);
				}
			}
			nextRead = 0f;
		}

		/// <summary>
		/// The areas as last read, a new list each time they change
		/// </summary>
		internal static List<Area> Areas
		{
			get
			{
				return(areas);
			}
		}

		/// <summary>
		/// Whether there's any calm water in the world
		/// </summary>
		internal static bool Any
		{
			get
			{
				return(areas.Count > 0);
			}
		}

		/// <summary>
		/// Checks whether a point is in calm water or near it
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="within">How near counts, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool Near(Vector3 point, float within)
		{
			return(areas.Exists((Area area) => Distance(area, new Vector2(point.x, point.z)) <= within));
		}

		/// <summary>
		/// Measures how far a point is from an area's edge
		/// </summary>
		/// <param name="area">The area</param>
		/// <param name="point">The point, x east and y north</param>
		/// <returns>The distance, in meters, 0 inside the area</returns>
		internal static float Distance(Area area, Vector2 point)
		{
			float turn = area.Turn * Mathf.Deg2Rad;
			Vector2 along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
			Vector2 across = new Vector2(-along.y, along.x);
			Vector2 from = point - area.Middle;
			float x = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(from, along)) - area.Half.x);
			float y = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(from, across)) - area.Half.y);
			return(Mathf.Sqrt(x * x + y * y));
		}

		/// <summary>
		/// Reads the areas again when it's time to, and moves the loaded water toward the waves it should have - call it
		/// from the plugin's Update
		/// </summary>
		internal static void Update()
		{
			if (Time.time >= nextRead)
			{
				nextRead = Time.time + ReadInterval;
				changing |= ReadAreas();
			}
			if (!changing)
			{
				return;
			}
			changing = false;
			foreach (WaterVolume water in WaterVolume.Instances)
			{
				changing |= Apply(water, ChangeSpeed * Time.deltaTime);
			}
		}

		/// <summary>
		/// Gives water that has just loaded the waves it should have
		/// </summary>
		/// <param name="water">The zone's water</param>
		internal static void Loaded(WaterVolume water)
		{
			if (limits.Count > 0)
			{
				Apply(water, 1f);
			}
		}

		/// <summary>
		/// Gives a zone's water the waves it should have over ground that has just changed height, since the game sizes
		/// them only as the water loads
		/// </summary>
		/// <param name="ground">The zone's heightmap, built again</param>
		internal static void MatchGround(Heightmap ground)
		{
			foreach (WaterVolume water in WaterVolume.Instances)
			{
				if (water != null && water.m_heightmap == ground)
				{
					Apply(water, 1f);
				}
			}
		}

		/// <summary>
		/// Forgets the areas read, as the world is left
		/// </summary>
		internal static void Forget()
		{
			areas = new List<Area>();
			limits.Clear();
			nextRead = 0f;
			changing = false;
		}

		/// <summary>
		/// Gives all the loaded water the game's own waves back, as the mod is turned off
		/// </summary>
		internal static void Restore()
		{
			Forget();
			foreach (WaterVolume water in WaterVolume.Instances)
			{
				Apply(water, 1f);
			}
		}

		/// <summary>
		/// Reads the areas from the world's global keys
		/// </summary>
		/// <returns>True when they aren't those read last</returns>
		private static bool ReadAreas()
		{
			List<Area> read = new List<Area>();
			if (ZoneSystem.instance != null)
			{
				foreach (string key in ZoneSystem.instance.m_globalKeys)
				{
					if (TryRead(key, out Area area))
					{
						read.Add(area);
					}
				}
			}
			bool same = (read.Count == areas.Count && read.TrueForAll((Area area) => areas.Contains(area)));
			if (same)
			{
				return(false);
			}
			areas = read;
			limits = Limits(areas);
			return(true);
		}

		/// <summary>
		/// Moves the depths a zone's waves are sized by toward those they should have
		/// </summary>
		/// <param name="water">The zone's water</param>
		/// <param name="most">The most a depth changes by, as a share of the full depth</param>
		/// <returns>True when any changed</returns>
		private static bool Apply(WaterVolume water, float most)
		{
			// Water with no ground under it, like in a dungeon, has a depth set for it
			if (water == null || water.m_heightmap == null || water.m_forceDepth >= 0f)
			{
				return(false);
			}
			float[] depths = water.m_normalizedDepth;
			float[] ocean = water.m_heightmap.GetOceanDepth();
			Vector2s zone = ZoneSystem.GetZone(water.m_heightmap.transform.position);
			bool changed = false;
			for (int i = 0; i < depths.Length; i++)
			{
				float natural = Mathf.Clamp01(ocean[i] / FullDepth);
				float wanted = (limits.TryGetValue(new Vector2Int(zone.x, zone.y) + Corners[i], out float limit) ? Mathf.Min(natural, limit) : natural);
				if (depths[i] != wanted)
				{
					depths[i] = Mathf.MoveTowards(depths[i], wanted, most);
					changed = true;
				}
			}
			if (changed)
			{
				// The game's shortcut for a zone as deep all over, or -1 for one that isn't (see WaterVolume.Depth)
				water.m_oneDepth = ((depths[0] == depths[1] && depths[1] == depths[2] && depths[2] == depths[3]) ? depths[0] : -1f);
				water.SetupMaterial();
			}
			return(changed);
		}

		/// <summary>
		/// Works out how deep the zones' corners can count as with the waves in every area at most WaveShare. All start at
		/// the full depth, and each point with bigger waves lowers the corners around it, those nearest to it the most,
		/// until none has them
		/// </summary>
		/// <param name="areas">The areas</param>
		/// <returns>The depths that are lowered, as shares of the full depth, by the zone whose southwest corner it is</returns>
		internal static Dictionary<Vector2Int, float> Limits(List<Area> areas)
		{
			List<Vector2> points = new List<Vector2>();
			foreach (Area area in areas)
			{
				AddPoints(points, area);
			}
			Dictionary<Vector2Int, float> depths = new Dictionary<Vector2Int, float>();
			float[] weights = new float[Corners.Length];
			bool lowered = true;
			for (int round = 0; round < MostRounds && lowered; round++)
			{
				lowered = false;
				foreach (Vector2 point in points)
				{
					float over = Share(depths, point, weights, out Vector2Int zone) - WaveShare;
					if (over <= Slack)
					{
						continue;
					}
					lowered = true;
					float squares = 0f;
					foreach (float weight in weights)
					{
						squares += weight * weight;
					}
					for (int i = 0; i < Corners.Length; i++)
					{
						Vector2Int corner = zone + Corners[i];
						depths[corner] = Mathf.Max(0f, DepthOf(depths, corner) - over * weights[i] / squares);
					}
				}
			}
			return(depths);
		}

		/// <summary>
		/// Works out how big the waves are at a point over deep sea, blending the depths of its zone's corners as the game
		/// does (see WaterVolume.Depth)
		/// </summary>
		/// <param name="depths">The corners' lowered depths (see Limits)</param>
		/// <param name="point">The point, x east and y north</param>
		/// <param name="weights">Set to how much each corner counts, in the order of Corners</param>
		/// <param name="zone">Set to the point's zone</param>
		/// <returns>The waves' share of their full size</returns>
		internal static float Share(Dictionary<Vector2Int, float> depths, Vector2 point, float[] weights, out Vector2Int zone)
		{
			float x = (point.x + ZoneSystem.c_ZoneSizeHalf) / ZoneSystem.c_ZoneSize;
			float y = (point.y + ZoneSystem.c_ZoneSizeHalf) / ZoneSystem.c_ZoneSize;
			zone = new Vector2Int(Mathf.FloorToInt(x), Mathf.FloorToInt(y));
			x -= zone.x;
			y -= zone.y;
			float share = 0f;
			for (int i = 0; i < Corners.Length; i++)
			{
				weights[i] = ((Corners[i].x == 1) ? x : 1f - x) * ((Corners[i].y == 1) ? y : 1f - y);
				share += weights[i] * DepthOf(depths, zone + Corners[i]);
			}
			return(share);
		}

		/// <summary>
		/// Gets a corner's depth, as a share of the full depth
		/// </summary>
		/// <param name="depths">The lowered depths</param>
		/// <param name="corner">The corner</param>
		/// <returns>Its depth, 1 when it isn't lowered</returns>
		private static float DepthOf(Dictionary<Vector2Int, float> depths, Vector2Int corner)
		{
			return(depths.TryGetValue(corner, out float depth) ? depth : 1f);
		}

		/// <summary>
		/// Adds points all over an area, up to its edges and PointStep apart at most
		/// </summary>
		/// <param name="points">The points, added to</param>
		/// <param name="area">The area</param>
		internal static void AddPoints(List<Vector2> points, Area area)
		{
			float turn = area.Turn * Mathf.Deg2Rad;
			Vector2 along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
			Vector2 across = new Vector2(-along.y, along.x);
			int columns = Mathf.Max(1, Mathf.CeilToInt(area.Half.x * 2f / PointStep));
			int rows = Mathf.Max(1, Mathf.CeilToInt(area.Half.y * 2f / PointStep));
			for (int column = 0; column <= columns; column++)
			{
				for (int row = 0; row <= rows; row++)
				{
					points.Add(area.Middle + along * (area.Half.x * (2f * column / columns - 1f)) + across * (area.Half.y * (2f * row / rows - 1f)));
				}
			}
		}

		/// <summary>
		/// Writes an area as a global key, to the meter and the degree
		/// </summary>
		/// <param name="area">The area</param>
		/// <returns>The key</returns>
		internal static string Key(Area area)
		{
			return(string.Join(Separator.ToString(), KeyStart, Whole(area.Middle.x), Whole(area.Middle.y), Whole(Mathf.Ceil(area.Half.x)), Whole(Mathf.Ceil(area.Half.y)), Whole(area.Turn)));
		}

		/// <summary>
		/// Writes a number rounded to a whole one, the same in every language
		/// </summary>
		/// <param name="number">The number</param>
		/// <returns>The text</returns>
		private static string Whole(float number)
		{
			return(Mathf.RoundToInt(number).ToString(CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Reads an area from a global key (see Key)
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="area">Set to the area</param>
		/// <returns>False when the key isn't one of an area</returns>
		internal static bool TryRead(string key, out Area area)
		{
			area = new Area();
			if (!key.StartsWith(KeyStart, System.StringComparison.Ordinal))
			{
				return(false);
			}
			string[] fields = key.Split(Separator);
			if (fields.Length != 6 || !TryWhole(fields[1], out int x) || !TryWhole(fields[2], out int y) || !TryWhole(fields[3], out int halfX) || !TryWhole(fields[4], out int halfY) || !TryWhole(fields[5], out int turn))
			{
				return(false);
			}
			area.Middle = new Vector2(x, y);
			area.Half = new Vector2(halfX, halfY);
			area.Turn = turn;
			return(true);
		}

		/// <summary>
		/// Reads a whole number, the same in every language
		/// </summary>
		/// <param name="text">The text</param>
		/// <param name="number">Set to the number</param>
		/// <returns>False when it isn't one</returns>
		private static bool TryWhole(string text, out int number)
		{
			return(int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number));
		}
	}
}
