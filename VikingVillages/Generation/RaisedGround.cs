using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Raises the ground under what stands in deep water, like a harbor's buildings on their marble pillars, past the 8
	/// meters the game lets ground be raised from where the world made it (see TerrainComp.ApplyToHeightmap)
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
		/// How far a mound's sides come down for each meter out from its flat top, and how far out they go at most, in
		/// meters - enough to reach the seabed from a harbor's pillars at the deepest sites (see HarborSites)
		/// </summary>
		internal const float Fall = 1f;
		internal const float MostSlope = 25f;

		/// <summary>
		/// Ground to raise to a height in the world, flat on top with its sides sloping down to the ground around it. The
		/// top is a rectangle with a round edge Radius wide all around, or a circle when Half is 0
		/// </summary>
		internal struct Mound
		{
			public Vector3 Center;

			/// <summary>
			/// The way the rectangle's x runs, level and 1 long, and half its size, by x along that way and by y across it
			/// </summary>
			public Vector3 Along;
			public Vector2 Half;

			public float Radius;
			public float Height;

			/// <summary>
			/// How far from its middle its sides can go, in meters
			/// </summary>
			internal float Reach => Half.magnitude + Radius + MostSlope;

			/// <summary>
			/// Works out how far a spot is from its flat top, seen from above
			/// </summary>
			/// <param name="x">How far along the world's x the spot is from its middle, in meters</param>
			/// <param name="z">How far along the world's z</param>
			/// <returns>The distance in meters, 0 on the top</returns>
			internal float Outside(float x, float z)
			{
				float along = Mathf.Max(0f, Mathf.Abs(x * Along.x + z * Along.z) - Half.x);
				float across = Mathf.Max(0f, Mathf.Abs(x * Along.z - z * Along.x) - Half.y);
				return(Mathf.Max(0f, Mathf.Sqrt(along * along + across * across) - Radius));
			}
		}

		/// <summary>
		/// Raises ground to at least the heights of mounds, building it again at once, so what's placed next stands on it
		/// </summary>
		/// <param name="mounds">The mounds, the ground under their tops loaded. Sides reaching ground that isn't loaded end
		/// at its edge</param>
		/// <returns>How far the point raised the most went up, in meters, or -1 when some of the ground couldn't be
		/// changed</returns>
		internal static float Raise(List<Mound> mounds)
		{
			Dictionary<Heightmap, Dictionary<int, float>> raised = new Dictionary<Heightmap, Dictionary<int, float>>();
			List<Heightmap> maps = new List<Heightmap>();
			foreach (Mound mound in mounds)
			{
				maps.Clear();
				Heightmap.FindHeightmap(mound.Center, mound.Reach, maps);
				foreach (Heightmap map in maps)
				{
					if (!raised.TryGetValue(map, out Dictionary<int, float> points))
					{
						points = new Dictionary<int, float>();
						raised[map] = points;
					}
					AddMound(points, mound, map.transform.position, map.m_width, map.m_scale, map.m_heights);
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
		/// Adds the ground points of a zone that a mound covers to those raised in it - all those under its top, so none
		/// can be dug out, and those under its sides where the ground is lower
		/// </summary>
		/// <param name="points">The raised points' heights in the world, by their index, added to</param>
		/// <param name="mound">The mound</param>
		/// <param name="middle">The zone's middle</param>
		/// <param name="width">The zone's columns of ground (see Heightmap.m_width)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="ground">The heights of the zone's ground points now, from its middle's own height</param>
		internal static void AddMound(Dictionary<int, float> points, Mound mound, Vector3 middle, int width, float scale, List<float> ground)
		{
			int size = width + 1;
			float reach = mound.Reach;
			for (int row = 0; row < size; row++)
			{
				float z = middle.z + (row - width / 2) * scale - mound.Center.z;
				if (Mathf.Abs(z) > reach)
				{
					continue;
				}
				for (int column = 0; column < size; column++)
				{
					float x = middle.x + (column - width / 2) * scale - mound.Center.x;
					if (Mathf.Abs(x) > reach)
					{
						continue;
					}
					int index = row * size + column;
					float outside = mound.Outside(x, z);
					float height = mound.Height - outside * Fall;
					if (outside <= 0f || (outside <= MostSlope && height > middle.y + ground[index]))
					{
						Add(points, index, height);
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
