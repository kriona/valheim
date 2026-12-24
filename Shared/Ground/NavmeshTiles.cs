using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Ground
{
	/// <summary>
	/// The tiles the game builds its navmesh in - which one a point lies in, where the edges between them lie, and
	/// whether each has been built
	/// </summary>
	internal static partial class NavmeshPoints
	{
		/// <summary>
		/// How a navmesh tile stands against what's been built since a time (see TileStateOf)
		/// </summary>
		internal enum TileState
		{
			Unbuilt,
			Building,
			Stale,
			Current
		}

		/// <summary>
		/// Works out how a navmesh tile stands against what's been built since a time - never built, being built now,
		/// last built before then, so it doesn't have what went up since, or built since
		/// </summary>
		/// <param name="known">Whether the game has the tile at all</param>
		/// <param name="buildTime">When its last build started, by Time.time - when the game gathers what's on it</param>
		/// <param name="building">Whether it's the tile being built now</param>
		/// <param name="since">The time, by Time.time</param>
		/// <returns>How it stands</returns>
		internal static TileState TileStateOf(bool known, float buildTime, bool building, float since)
		{
			if (!known || buildTime < 0f)
			{
				return(TileState.Unbuilt);
			}
			if (building)
			{
				return(TileState.Building);
			}
			return((buildTime < since) ? TileState.Stale : TileState.Current);
		}

		/// <summary>
		/// Works out which navmesh tile along one axis a coordinate falls in, the way Pathfinding.GetTile does
		/// </summary>
		/// <param name="coordinate">The coordinate, in meters</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <returns>The tile's index along the axis</returns>
		internal static int TileIndex(float coordinate, float tileSize)
		{
			return(Mathf.FloorToInt((coordinate + tileSize / 2f) / tileSize));
		}

		/// <summary>
		/// Checks whether two points lie in different navmesh tiles, seen from above (see TileIndex)
		/// </summary>
		/// <param name="from">One point</param>
		/// <param name="to">The other</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <returns>True when they do</returns>
		internal static bool AcrossTileEdge(Vector3 from, Vector3 to, float tileSize)
		{
			return(TileIndex(from.x, tileSize) != TileIndex(to.x, tileSize) || TileIndex(from.z, tileSize) != TileIndex(to.z, tileSize));
		}

		/// <summary>
		/// Finds the edges between navmesh tiles along one axis within a stretch of it
		/// </summary>
		/// <param name="from">Where the stretch starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <returns>The edges' coordinates, lowest first</returns>
		internal static List<float> TileEdges(float from, float to, float tileSize)
		{
			List<float> edges = new List<float>();
			for (int tile = TileIndex(from, tileSize) + 1; tile <= TileIndex(to, tileSize); tile++)
			{
				edges.Add(tile * tileSize - tileSize / 2f);
			}
			return(edges);
		}

		/// <summary>
		/// Measures a path along its corners
		/// </summary>
		/// <param name="corners">The path's corners, in order</param>
		/// <returns>Its length, in meters</returns>
		internal static float PathLength(Vector3[] corners)
		{
			float length = 0f;
			for (int i = 1; i < corners.Length; i++)
			{
				length += Vector3.Distance(corners[i - 1], corners[i]);
			}
			return(length);
		}

		/// <summary>
		/// Describes how one navmesh tile stands, for the log - never built, being built now, or how long ago its last
		/// build started - without poking it, so looking changes nothing
		/// </summary>
		/// <param name="tile">The tile's column and row, across x and z</param>
		/// <param name="agentType">The kind of agent whose navmesh it is</param>
		/// <returns>The description, like "built 12.3s ago"</returns>
		public static string DescribeTile(Vector2Int tile, Pathfinding.AgentType agentType)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return("no navmesh");
			}
			Vector3Int id = new Vector3Int(tile.x, tile.y, (int)agentType);
			bool known = pathfinding.m_tiles.TryGetValue(id, out Pathfinding.NavMeshTile found);
			float buildTime = (known ? found.m_buildTime : -1f);
			switch (TileStateOf(known, buildTime, known && found == pathfinding.m_buildTile, float.MinValue))
			{
				case TileState.Unbuilt:
					return("never built");
				case TileState.Building:
					return("being built, its last build started " + (Time.time - buildTime).ToString("F1") + "s ago");
				default:
					return("built " + (Time.time - buildTime).ToString("F1") + "s ago");
			}
		}

		/// <summary>
		/// Checks whether every navmesh tile over an area has been built since a time, poking each that hasn't so the
		/// game builds it again (see Pathfinding.Buildtiles)
		/// </summary>
		/// <param name="middle">The area's middle</param>
		/// <param name="radius">How far it reaches from its middle, in meters</param>
		/// <param name="since">The time, by Time.time</param>
		/// <param name="agentType">The kind of agent whose navmesh it is</param>
		/// <returns>True when they all have</returns>
		public static bool TilesBuiltSince(Vector3 middle, float radius, float since, Pathfinding.AgentType agentType)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return(false);
			}
			float size = pathfinding.m_tileSize;
			bool built = true;
			for (int x = TileIndex(middle.x - radius, size); x <= TileIndex(middle.x + radius, size); x++)
			{
				for (int z = TileIndex(middle.z - radius, size); z <= TileIndex(middle.z + radius, size); z++)
				{
					Vector3Int id = new Vector3Int(x, z, (int)agentType);
					bool known = pathfinding.m_tiles.TryGetValue(id, out Pathfinding.NavMeshTile tile);
					float buildTime = (known ? tile.m_buildTime : -1f);
					if (TileStateOf(known, buildTime, known && tile == pathfinding.m_buildTile, since) != TileState.Current)
					{
						pathfinding.PokeTile(id);
						built = false;
					}
				}
			}
			return(built);
		}
	}
}
