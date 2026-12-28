using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Makes a harbor's whole area count as Mistlands, even where the game makes it ocean - its weather, music, raids and
	/// what spawns, so no serpents do there, and the mod's own rules that go by the biome
	/// </summary>
	/// <remarks>
	/// A harbor is where the water is kept calm (see CalmWater), which the server and every client know from the world's
	/// global keys. The game gives a zone's ground the biomes of its 4 corners, so the corners of every zone a harbor
	/// touches count as Mistlands, and a point has the biome of the corner nearest to it. The ground's height comes from
	/// the biome too, and stays as the game made it - the game works that out from the lookups that take x and z, so only
	/// those that take a Vector3 and the corners of the loaded ground are changed (see HarborBiomePatches). The trees,
	/// rocks and plants a zone starts with are the game's too, so no cliffs rise from the harbor's water
	/// </remarks>
	internal static class HarborBiome
	{
		/// <summary>
		/// How far from a harbor the Mistlands it belongs to are looked for, in meters
		/// </summary>
		private const float SectorReach = 1500f;

		/// <summary>
		/// The part of the world a harbor belongs to when there are no Mistlands near it, like a test one off another
		/// shore
		/// </summary>
		private static readonly BiomeSector Apart = new BiomeSector(null, Heightmap.Biome.Mistlands);

		/// <summary>
		/// The corners that count as Mistlands, each by the zone whose southwest corner it is, with the part of the
		/// Mistlands it belongs to, and the areas they were worked out from
		/// </summary>
		private static Dictionary<Vector2Int, BiomeSector> corners = new Dictionary<Vector2Int, BiomeSector>();
		private static List<CalmWater.Area> read;

		/// <summary>
		/// Whether the biomes are the game's own for now, while a zone's trees, rocks and plants are placed
		/// </summary>
		private static bool natural;

		/// <summary>
		/// Works out the corners again when the harbors change, and gives the loaded ground its biomes - call it from the
		/// plugin's Update, after CalmWater's
		/// </summary>
		internal static void Update()
		{
			AltBiomeWorldData world = WorldGenerator.instance?.m_world?.m_biomeData;
			if (read == CalmWater.Areas || world == null || !world.IsReady)
			{
				return;
			}
			read = CalmWater.Areas;
			Dictionary<Vector2Int, BiomeSector> found = new Dictionary<Vector2Int, BiomeSector>();
			foreach (CalmWater.Area area in read)
			{
				BiomeSector sector = SectorNear(world, area.Middle);
				foreach (Vector2Int corner in Corners(area))
				{
					found[corner] = sector;
				}
			}
			if (found.Count > 0 || corners.Count > 0)
			{
				corners = found;
				Refresh();
			}
		}

		/// <summary>
		/// Forgets the harbors, as the world is left
		/// </summary>
		internal static void Forget()
		{
			corners = new Dictionary<Vector2Int, BiomeSector>();
			read = null;
			natural = false;
		}

		/// <summary>
		/// Gives the loaded ground the game's own biomes back, as the mod is turned off
		/// </summary>
		internal static void Restore()
		{
			Forget();
			Refresh();
		}

		/// <summary>
		/// Finds the part of the Mistlands a point in a harbor belongs to
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="sector">Set to the part</param>
		/// <returns>False when the point isn't in a harbor, or the biomes are the game's own for now</returns>
		internal static bool At(Vector3 point, out BiomeSector sector)
		{
			sector = null;
			return(corners.Count > 0 && !natural && corners.TryGetValue(NearestCorner(point.x, point.z), out sector));
		}

		/// <summary>
		/// Gives a zone's ground its biomes, those of its corners in a harbor the Mistlands and the rest the game's own
		/// </summary>
		/// <param name="ground">The ground</param>
		/// <returns>True when any changed</returns>
		internal static bool Apply(Heightmap ground)
		{
			if (ground.m_isDistantLod || ground.m_buildData == null)
			{
				return(false);
			}
			// In the order the game keeps them (see HeightmapBuilder.Build). The build data keeps the game's own
			BiomeSector[] own = ground.m_buildData.m_cornerBiomes;
			BiomeSector[] wanted = new BiomeSector[own.Length];
			float half = ground.m_width * ground.m_scale / 2f;
			Vector3 middle = ground.transform.position;
			bool changed = false;
			for (int i = 0; i < own.Length; i++)
			{
				wanted[i] = own[i];
				Vector3 corner = middle + new Vector3(((i % 2 == 1) ? half : -half), 0f, ((i >= 2) ? half : -half));
				if (own[i].Biome != Heightmap.Biome.Mistlands && At(corner, out BiomeSector sector))
				{
					wanted[i] = sector;
				}
				changed |= (ground.m_cornerBiomes[i] != wanted[i]);
			}
			if (changed)
			{
				ground.m_cornerBiomes = wanted;
			}
			return(changed);
		}

		/// <summary>
		/// Gives everything the game's own biomes while a zone's trees, rocks and plants are placed, or ends that
		/// </summary>
		/// <param name="ground">The zone's ground</param>
		/// <param name="placing">Whether they're being placed</param>
		internal static void Place(Heightmap ground, bool placing)
		{
			if (corners.Count == 0 && !natural)
			{
				return;
			}
			natural = placing;
			if (ground != null)
			{
				Apply(ground);
			}
		}

		/// <summary>
		/// Lists the zone corners a harbor covers - all 4 of every zone it touches
		/// </summary>
		/// <param name="area">The harbor's area</param>
		/// <returns>The corners, each by the zone whose southwest corner it is</returns>
		internal static HashSet<Vector2Int> Corners(CalmWater.Area area)
		{
			List<Vector2> points = new List<Vector2>();
			CalmWater.AddPoints(points, area);
			HashSet<Vector2Int> covered = new HashSet<Vector2Int>();
			foreach (Vector2 point in points)
			{
				Vector2Int low = new Vector2Int(Mathf.FloorToInt(Zones(point.x)), Mathf.FloorToInt(Zones(point.y)));
				covered.Add(low);
				covered.Add(low + Vector2Int.right);
				covered.Add(low + Vector2Int.up);
				covered.Add(low + Vector2Int.one);
			}
			return(covered);
		}

		/// <summary>
		/// Finds the zone corner nearest a point
		/// </summary>
		/// <param name="x">The point, east</param>
		/// <param name="z">The point, north</param>
		/// <returns>The corner, by the zone whose southwest corner it is</returns>
		internal static Vector2Int NearestCorner(float x, float z)
		{
			return(new Vector2Int(Mathf.FloorToInt(Zones(x) + 0.5f), Mathf.FloorToInt(Zones(z) + 0.5f)));
		}

		/// <summary>
		/// Measures how far along the zones a point is
		/// </summary>
		/// <param name="along">The point's x or z</param>
		/// <returns>How many zones past the southwest corner of the world's middle zone</returns>
		private static float Zones(float along)
		{
			return((along + ZoneSystem.c_ZoneSizeHalf) / ZoneSystem.c_ZoneSize);
		}

		/// <summary>
		/// Finds the Mistlands nearest a point, so a harbor has the same weather and name as the shore it stands by
		/// </summary>
		/// <param name="world">The world's biomes</param>
		/// <param name="point">The point, x east and y north</param>
		/// <returns>The part of the Mistlands, or Apart when there's none within SectorReach</returns>
		private static BiomeSector SectorNear(AltBiomeWorldData world, Vector2 point)
		{
			int x = AltBiomeWorldData.WorldSpaceToMapSpace(point.x);
			int y = AltBiomeWorldData.WorldSpaceToMapSpace(point.y);
			int size = world.PointSectors.GetLength(0);
			int most = AltBiomeWorldData.WorldSpaceToMapSpace(SectorReach) - AltBiomeWorldData.WorldSpaceToMapSpace(0f);
			for (int ring = 0; ring <= most; ring++)
			{
				for (int i = -ring; i <= ring; i++)
				{
					foreach (Vector2Int spot in new[] { new Vector2Int(x + i, y - ring), new Vector2Int(x + i, y + ring), new Vector2Int(x - ring, y + i), new Vector2Int(x + ring, y + i) })
					{
						if (spot.x < 0 || spot.y < 0 || spot.x >= size || spot.y >= size)
						{
							continue;
						}
						BiomeSector sector = world.PointSectors[spot.x, spot.y];
						if (sector != null && sector.Biome == Heightmap.Biome.Mistlands)
						{
							return(sector);
						}
					}
				}
			}
			return(Apart);
		}

		/// <summary>
		/// Gives all the loaded ground its biomes, with the colors and grass that come with them
		/// </summary>
		private static void Refresh()
		{
			foreach (Heightmap ground in Heightmap.s_heightmaps)
			{
				if (!Apply(ground) || ground.m_collisionMesh == null)
				{
					continue;
				}
				ground.RebuildRenderMesh();
				if (ClutterSystem.instance != null)
				{
					ClutterSystem.instance.ResetGrass(ground.transform.position, ground.m_width * ground.m_scale / 2f);
				}
			}
		}
	}
}
