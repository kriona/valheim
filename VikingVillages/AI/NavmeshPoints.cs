using UnityEngine;

namespace Kriona.Ground
{
	/// <summary>
	/// How far the navmesh tiles over an area have been built, for the villages' farms - finding points on the navmesh
	/// is shared with Flight of the Valkyrie (see Shared\Ground\NavmeshPoints.cs)
	/// </summary>
	internal static partial class NavmeshPoints
	{
		/// <summary>
		/// Counts in the test log whether a point out of the water was found when the nearest navmesh point lay under the
		/// ground (see PassedUnderGround)
		/// </summary>
		/// <param name="found">Whether one was</param>
		internal static void CountPassedUnderGround(bool found)
		{
			VikingVillages.TestLog.Count("Navmesh points under the ground passed over", (found ? "one out of the water found instead" : "none out of the water"));
		}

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
		/// Finds the two navmesh tiles either side of the tile edge nearest a point, seen from above - the tile the point
		/// lies in and the one across that edge from it, where the game joins their navmesh only by the links it laid
		/// along the edge
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <param name="near">Set to the tile the point lies in, its column and row across x and z</param>
		/// <param name="far">Set to the tile across the nearest edge</param>
		internal static void TilesAcrossEdge(Vector3 point, float tileSize, out Vector2Int near, out Vector2Int far)
		{
			int x = TileIndex(point.x, tileSize);
			int z = TileIndex(point.z, tileSize);
			near = new Vector2Int(x, z);
			float intoX = Mathf.Repeat(point.x + tileSize / 2f, tileSize);
			float intoZ = Mathf.Repeat(point.z + tileSize / 2f, tileSize);
			float edgeX = Mathf.Min(intoX, tileSize - intoX);
			float edgeZ = Mathf.Min(intoZ, tileSize - intoZ);
			if (edgeX <= edgeZ)
			{
				far = new Vector2Int(x + ((intoX < tileSize / 2f) ? -1 : 1), z);
			}
			else
			{
				far = new Vector2Int(x, z + ((intoZ < tileSize / 2f) ? -1 : 1));
			}
		}

		/// <summary>
		/// Finds the navmesh tile edge nearest a point, seen from above, and how far the point is from it - where the game
		/// joins two tiles' navmesh only by the links laid along the edge (see SeamLinks)
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <param name="acrossX">Set to true when the edge is a line of constant x, and false when it's one of constant z</param>
		/// <param name="line">Set to the x or z the edge lies along</param>
		/// <returns>How far the point is from the edge, in meters</returns>
		internal static float NearestTileEdge(Vector3 point, float tileSize, out bool acrossX, out float line)
		{
			float intoX = Mathf.Repeat(point.x + tileSize / 2f, tileSize);
			float intoZ = Mathf.Repeat(point.z + tileSize / 2f, tileSize);
			float edgeX = Mathf.Min(intoX, tileSize - intoX);
			float edgeZ = Mathf.Min(intoZ, tileSize - intoZ);
			acrossX = (edgeX <= edgeZ);
			float into = (acrossX ? intoX : intoZ);
			float coordinate = (acrossX ? point.x : point.z);
			line = ((into < tileSize / 2f) ? coordinate - into : coordinate - into + tileSize);
			return(Mathf.Min(edgeX, edgeZ));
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

		/// <summary>
		/// Checks whether every navmesh tile over an area has been built and none is being built now, poking each that
		/// hasn't so the game builds it (see TilesBuiltSince)
		/// </summary>
		/// <param name="middle">The area's middle</param>
		/// <param name="radius">How far it reaches from its middle, in meters</param>
		/// <param name="agentType">The kind of agent whose navmesh it is</param>
		/// <returns>True when they all have</returns>
		public static bool TilesBuilt(Vector3 middle, float radius, Pathfinding.AgentType agentType)
		{
			return(TilesBuiltSince(middle, radius, float.MinValue, agentType));
		}

		/// <summary>
		/// Has the game build every navmesh tile over an area that it has again before any other it has built, as when
		/// something on it moved - setting each tile's m_buildTime to 0 and poking it, so it's the longest since built of
		/// all (see Pathfinding.Buildtiles). Until the game builds it again, its m_buildTime stays 0 while its navmesh is
		/// still the old one, so it counts as built (see TileStateOf) but stale against any time since the game started,
		/// and differs from the build time JumpLinks noted for it. A tile being built now is built again after, since the
		/// game sets its m_buildTime as the build starts. A tile the game doesn't have yet is left alone, as it's built
		/// from what's there when first used
		/// </summary>
		/// <param name="middle">The area's middle</param>
		/// <param name="radius">How far it reaches from its middle, in meters</param>
		/// <param name="agentType">The kind of agent whose navmesh it is</param>
		/// <returns>How many tiles are to be built again</returns>
		public static int RebuildNext(Vector3 middle, float radius, Pathfinding.AgentType agentType)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return(0);
			}
			float size = pathfinding.m_tileSize;
			int count = 0;
			for (int x = TileIndex(middle.x - radius, size); x <= TileIndex(middle.x + radius, size); x++)
			{
				for (int z = TileIndex(middle.z - radius, size); z <= TileIndex(middle.z + radius, size); z++)
				{
					Vector3Int id = new Vector3Int(x, z, (int)agentType);
					if (!pathfinding.m_tiles.TryGetValue(id, out Pathfinding.NavMeshTile tile))
					{
						continue;
					}
					tile.m_buildTime = 0f;
					pathfinding.PokeTile(id);
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Counts the navmesh tiles over an area that the game has never built, without poking them, so looking changes
		/// nothing (see TileStateOf)
		/// </summary>
		/// <param name="middle">The area's middle</param>
		/// <param name="radius">How far it reaches from its middle, in meters</param>
		/// <param name="agentType">The kind of agent whose navmesh it is</param>
		/// <returns>How many there are, or 0 with no pathfinding</returns>
		public static int TilesNotBuilt(Vector3 middle, float radius, Pathfinding.AgentType agentType)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return(0);
			}
			float size = pathfinding.m_tileSize;
			int count = 0;
			for (int x = TileIndex(middle.x - radius, size); x <= TileIndex(middle.x + radius, size); x++)
			{
				for (int z = TileIndex(middle.z - radius, size); z <= TileIndex(middle.z + radius, size); z++)
				{
					Vector3Int id = new Vector3Int(x, z, (int)agentType);
					bool known = pathfinding.m_tiles.TryGetValue(id, out Pathfinding.NavMeshTile tile);
					float buildTime = (known ? tile.m_buildTime : -1f);
					if (TileStateOf(known, buildTime, known && tile == pathfinding.m_buildTile, float.MinValue) == TileState.Unbuilt)
					{
						count++;
					}
				}
			}
			return(count);
		}

		/// <summary>
		/// Describes how far the navmesh tiles over an area have caught up with what's been built since a time, for the
		/// log - how many there are, and how many of them were never built, are being built now, were last built before
		/// then or have been built since, with how long ago the oldest was built
		/// </summary>
		/// <param name="middle">The area's middle</param>
		/// <param name="radius">How far it reaches from its middle, in meters</param>
		/// <param name="since">How many seconds ago the time was, or below 0 when it isn't known</param>
		/// <param name="agentType">The kind of agent whose navmesh it is</param>
		/// <param name="sinceWhat">What happened at the time, like "the farm was generated", for a time that's
		/// known</param>
		/// <returns>The description</returns>
		public static string DescribeTiles(Vector3 middle, float radius, float since, Pathfinding.AgentType agentType, string sinceWhat = "")
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return("no navmesh");
			}
			float size = pathfinding.m_tileSize;
			float from = ((since >= 0f) ? Time.time - since : float.MinValue);
			int[] counts = new int[4];
			float oldest = -1f;
			for (int x = TileIndex(middle.x - radius, size); x <= TileIndex(middle.x + radius, size); x++)
			{
				for (int z = TileIndex(middle.z - radius, size); z <= TileIndex(middle.z + radius, size); z++)
				{
					Vector3Int id = new Vector3Int(x, z, (int)agentType);
					bool known = pathfinding.m_tiles.TryGetValue(id, out Pathfinding.NavMeshTile tile);
					float buildTime = (known ? tile.m_buildTime : -1f);
					counts[(int)TileStateOf(known, buildTime, known && tile == pathfinding.m_buildTile, from)]++;
					if (known && buildTime >= 0f)
					{
						oldest = Mathf.Max(oldest, Time.time - buildTime);
					}
				}
			}
			int total = counts[0] + counts[1] + counts[2] + counts[3];
			string text = "navmesh: " + total + " tiles of " + size.ToString("F0") + "m over it - " + counts[(int)TileState.Unbuilt] + " never built, " + counts[(int)TileState.Building] + " being built";
			if (since >= 0f)
			{
				text += ", " + counts[(int)TileState.Stale] + " last built before " + sinceWhat + " " + since.ToString("F1") + "s ago and " + counts[(int)TileState.Current] + " built since";
			}
			return(text + ((oldest >= 0f) ? ", the oldest built " + oldest.ToString("F1") + "s ago" : ""));
		}
	}
}
