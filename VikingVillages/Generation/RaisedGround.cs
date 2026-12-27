using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Raises the ground under what stands in deep water, like a harbor's marble pillars, past the 8 meters the game lets
	/// ground be raised from where the world made it (see TerrainComp.ApplyToHeightmap)
	/// </summary>
	/// <remarks>
	/// The points raised and their heights are kept on the ZDO of their zone's terrain compiler, beside the game's own
	/// changes to the ground, and every client raises them as it builds the zone's ground (see RaisedGroundPatches). A
	/// point never lies lower than it was raised to, so digging can't take the ground out from under a pillar
	/// </remarks>
	internal static class RaisedGround
	{
		/// <summary>
		/// On a zone's terrain compiler, the ground points raised in it (see Write)
		/// </summary>
		private static readonly int RaisedKey = "kriona.VikingVillages.raisedGround".GetStableHashCode();

		/// <summary>
		/// A circle of ground to raise, and the height in the world it's raised to
		/// </summary>
		internal struct Mound
		{
			public Vector3 Center;
			public float Radius;
			public float Height;
		}

		/// <summary>
		/// Raises circles of ground to at least their heights, building the ground they're in again at once, so what's
		/// placed next stands on it
		/// </summary>
		/// <param name="mounds">The circles, all of their ground loaded</param>
		/// <returns>How far the point raised the most went up, in meters, or -1 when some of the ground couldn't be
		/// changed</returns>
		internal static float Raise(List<Mound> mounds)
		{
			Dictionary<Heightmap, Dictionary<int, float>> raised = new Dictionary<Heightmap, Dictionary<int, float>>();
			List<Heightmap> maps = new List<Heightmap>();
			foreach (Mound mound in mounds)
			{
				maps.Clear();
				Heightmap.FindHeightmap(mound.Center, mound.Radius, maps);
				foreach (Heightmap map in maps)
				{
					if (!raised.TryGetValue(map, out Dictionary<int, float> points))
					{
						points = new Dictionary<int, float>();
						raised[map] = points;
					}
					AddCircle(points, mound, map.transform.position, map.m_width, map.m_scale);
				}
			}
			float most = 0f;
			bool failed = false;
			foreach (KeyValuePair<Heightmap, Dictionary<int, float>> entry in raised)
			{
				if (entry.Value.Count == 0)
				{
					continue;
				}
				Heightmap map = entry.Key;
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
				{
					failed = true;
					continue;
				}
				foreach (KeyValuePair<int, float> point in entry.Value)
				{
					most = Mathf.Max(most, point.Value - map.transform.position.y - map.m_heights[point.Key]);
				}
				Dictionary<int, float> all = Read(terrain.m_nview.GetZDO().GetByteArray(RaisedKey));
				foreach (KeyValuePair<int, float> point in entry.Value)
				{
					Add(all, point.Key, point.Value);
				}
				Keep(terrain, all);
			}
			return(failed ? -1f : most);
		}

		/// <summary>
		/// Lets all the raised ground in the zones around a point back down to where the game has it
		/// </summary>
		/// <param name="center">The point</param>
		/// <param name="reach">How far from it to look for zones, in meters</param>
		internal static void Clear(Vector3 center, float reach)
		{
			List<Heightmap> maps = new List<Heightmap>();
			Heightmap.FindHeightmap(center, reach, maps);
			foreach (Heightmap map in maps)
			{
				TerrainComp terrain = TerrainComp.FindTerrainCompiler(map.transform.position);
				if (terrain != null && terrain.m_initialized && terrain.m_nview != null && terrain.m_nview.IsValid() && Read(terrain.m_nview.GetZDO().GetByteArray(RaisedKey)).Count > 0)
				{
					Keep(terrain, new Dictionary<int, float>());
				}
			}
		}

		/// <summary>
		/// Raises a zone's heights, as its ground is built, to those kept for it
		/// </summary>
		/// <param name="terrain">The zone's terrain compiler</param>
		/// <param name="heights">The heights of the zone's ground points from its heightmap's own height, changed</param>
		/// <param name="bottom">The heightmap's own height</param>
		internal static void Apply(TerrainComp terrain, List<float> heights, float bottom)
		{
			if (!terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
			{
				return;
			}
			Lift(heights, Read(terrain.m_nview.GetZDO().GetByteArray(RaisedKey)), bottom);
		}

		/// <summary>
		/// Raises heights to at least those of raised points
		/// </summary>
		/// <param name="heights">The heights, from the bottom, changed</param>
		/// <param name="points">The raised points' heights in the world, by their index into the heights</param>
		/// <param name="bottom">The height in the world the heights count from</param>
		internal static void Lift(List<float> heights, Dictionary<int, float> points, float bottom)
		{
			foreach (KeyValuePair<int, float> point in points)
			{
				if (point.Key >= 0 && point.Key < heights.Count)
				{
					heights[point.Key] = Mathf.Max(heights[point.Key], point.Value - bottom);
				}
			}
		}

		/// <summary>
		/// Adds the ground points of a zone that lie in a circle to those raised in it
		/// </summary>
		/// <param name="points">The raised points' heights in the world, by their index, added to</param>
		/// <param name="mound">The circle</param>
		/// <param name="middle">The zone's middle</param>
		/// <param name="width">The zone's columns of ground (see Heightmap.m_width)</param>
		/// <param name="scale">The zone's meters a column</param>
		internal static void AddCircle(Dictionary<int, float> points, Mound mound, Vector3 middle, int width, float scale)
		{
			int size = width + 1;
			for (int row = 0; row < size; row++)
			{
				float z = middle.z + (row - width / 2) * scale - mound.Center.z;
				if (Mathf.Abs(z) > mound.Radius)
				{
					continue;
				}
				for (int column = 0; column < size; column++)
				{
					float x = middle.x + (column - width / 2) * scale - mound.Center.x;
					if (x * x + z * z <= mound.Radius * mound.Radius)
					{
						Add(points, row * size + column, mound.Height);
					}
				}
			}
		}

		/// <summary>
		/// Adds a raised point, keeping the higher height when it's raised already
		/// </summary>
		/// <param name="points">The raised points' heights, by their index, added to</param>
		/// <param name="index">The point's index</param>
		/// <param name="height">Its height in the world</param>
		private static void Add(Dictionary<int, float> points, int index, float height)
		{
			points[index] = (points.TryGetValue(index, out float before) ? Mathf.Max(before, height) : height);
		}

		/// <summary>
		/// Keeps a zone's raised points and builds its ground again. The terrain compiler is saved with them, which has
		/// every other client build the ground again too (see TerrainComp.CheckLoad)
		/// </summary>
		/// <param name="terrain">The zone's terrain compiler</param>
		/// <param name="points">The raised points' heights in the world, by their index</param>
		private static void Keep(TerrainComp terrain, Dictionary<int, float> points)
		{
			terrain.m_nview.ClaimOwnership();
			terrain.m_nview.GetZDO().Set(RaisedKey, Write(points));
			terrain.Save();
			terrain.m_hmap.Poke(0, false);
		}

		/// <summary>
		/// Packs raised points for a ZDO
		/// </summary>
		/// <param name="points">Their heights in the world, by their index</param>
		/// <returns>The packed points</returns>
		internal static byte[] Write(Dictionary<int, float> points)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(points.Count);
			foreach (KeyValuePair<int, float> point in points)
			{
				pkg.Write(point.Key);
				pkg.Write(point.Value);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Unpacks the raised points kept in a ZDO (see Write)
		/// </summary>
		/// <param name="bytes">The packed points, or null when none were kept</param>
		/// <returns>Their heights in the world, by their index</returns>
		internal static Dictionary<int, float> Read(byte[] bytes)
		{
			Dictionary<int, float> points = new Dictionary<int, float>();
			if (bytes == null || bytes.Length == 0)
			{
				return(points);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				int index = pkg.ReadInt();
				points[index] = pkg.ReadSingle();
			}
			return(points);
		}
	}
}
