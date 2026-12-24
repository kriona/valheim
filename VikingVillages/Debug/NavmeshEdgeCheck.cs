using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lists, for Kriona Dev Tools' navmesh command (see Link.DescribeTileEdge), the floors at each meter along the
	/// navmesh tile edge nearest a spot - those the humanoids' navmesh tiles are joined at there now, those the game would
	/// keep going through what it hits in the physics engine's order, and those it keeps from the top down (see
	/// NavmeshStitch), so a floor left unjoined shows
	/// </summary>
	internal static class NavmeshEdgeCheck
	{
		/// <summary>
		/// How far from the spot the edge can be, and how far along it either side of the spot it's listed, in meters
		/// </summary>
		private const float EdgeReach = 8f;
		private const float Span = 6f;

		/// <summary>
		/// How high the game looks down from, and how far
		/// </summary>
		private const float LookFrom = 6000f;
		private const float LookReach = 10000f;

		/// <summary>
		/// How near a link's point has to be to a point on the edge to be the game's link there, in meters
		/// </summary>
		private const float SamePoint = 0.1f;

		/// <summary>
		/// The surfaces hit looking down
		/// </summary>
		private static readonly RaycastHit[] found = new RaycastHit[255];

		/// <summary>
		/// Lists the floors along the tile edge nearest a spot, for the console
		/// </summary>
		/// <param name="at">The spot, where the player stands</param>
		/// <returns>The list, a line for each meter along the edge</returns>
		public static string Describe(Vector3 at)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			float tileSize = pathfinding.m_tileSize;
			bool alongZ = false;
			float edge = 0f;
			float nearest = float.MaxValue;
			foreach (float x in NavmeshPoints.TileEdges(at.x - EdgeReach, at.x + EdgeReach, tileSize))
			{
				if (Mathf.Abs(x - at.x) < nearest)
				{
					nearest = Mathf.Abs(x - at.x);
					edge = x;
					alongZ = true;
				}
			}
			foreach (float z in NavmeshPoints.TileEdges(at.z - EdgeReach, at.z + EdgeReach, tileSize))
			{
				if (Mathf.Abs(z - at.z) < nearest)
				{
					nearest = Mathf.Abs(z - at.z);
					edge = z;
					alongZ = false;
				}
			}
			if (nearest == float.MaxValue)
			{
				return("No navmesh tile edge within " + EdgeReach.ToString("F0") + " meters of you");
			}
			Pathfinding.AgentSettings settings = pathfinding.GetSettings(Pathfinding.AgentType.Humanoid);
			float agentHeight = settings.m_build.agentHeight;
			int layers = (settings.m_canSwim ? (pathfinding.m_layers.value | pathfinding.m_waterLayers.value) : pathfinding.m_layers.value);
			string axis = (alongZ ? "x" : "z");
			string other = (alongZ ? "z" : "x");
			List<string> lines = new List<string>();
			lines.Add("The navmesh tile edge at " + axis + " " + edge.ToString("F0") + ", " + nearest.ToString("F1") + "m from you - at each meter along it, the floors the tiles are joined at now, those the game keeps going through what it hits in the physics engine's order, and those kept from the top down:");
			float along = (alongZ ? at.z : at.x);
			int missed = 0;
			for (float spot = Mathf.Floor(along - Span) + 0.5f; spot <= along + Span; spot += 1f)
			{
				Vector3 point = (alongZ ? new Vector3(edge, LookFrom, spot) : new Vector3(spot, LookFrom, edge));
				int count = Physics.RaycastNonAlloc(point, Vector3.down, found, LookReach, layers);
				List<float> heights = new List<float>();
				for (int i = 0; i < count; i++)
				{
					heights.Add(found[i].point.y);
				}
				List<float> gameWay = NavmeshStitch.Floors(heights, agentHeight, false);
				List<float> topDown = NavmeshStitch.Floors(heights, agentHeight, true);
				List<float> joined = JoinedAt(pathfinding, point, alongZ, edge, tileSize);
				bool differs = !SameFloors(gameWay, topDown);
				missed += (differs ? 1 : 0);
				lines.Add("  " + other + " " + spot.ToString("F1") + ": joined at " + Heights(joined) + " - the game's way " + Heights(gameWay) + ", from the top " + Heights(topDown) + (differs ? " - DIFFERS" : ""));
			}
			lines.Add((missed > 0) ? ("The game's way leaves out a floor at " + missed + " of these points") : "The game's way keeps the same floors as from the top at every point");
			return(string.Join("\n", lines));
		}

		/// <summary>
		/// Finds the heights of the game's links between two tiles at a point on the edge between them - kept by the tile
		/// on the lower side of the edge, whose links run along its far edges (see Pathfinding.RebuildLinks)
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		/// <param name="point">The point</param>
		/// <param name="alongZ">Whether the edge runs along z, at an x</param>
		/// <param name="edge">Where the edge lies across it</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <returns>The links' heights, none when the tile isn't built</returns>
		private static List<float> JoinedAt(Pathfinding pathfinding, Vector3 point, bool alongZ, float edge, float tileSize)
		{
			List<float> heights = new List<float>();
			int x = NavmeshPoints.TileIndex(alongZ ? (edge - 1f) : point.x, tileSize);
			int z = NavmeshPoints.TileIndex(alongZ ? point.z : (edge - 1f), tileSize);
			if (!pathfinding.m_tiles.TryGetValue(new Vector3Int(x, z, (int)Pathfinding.AgentType.Humanoid), out Pathfinding.NavMeshTile tile))
			{
				return(heights);
			}
			foreach (KeyValuePair<Vector3, UnityEngine.AI.NavMeshLinkInstance> link in (alongZ ? tile.m_links1 : tile.m_links2))
			{
				if (Utils.DistanceXZ(link.Key, point) <= SamePoint)
				{
					heights.Add(link.Key.y);
				}
			}
			return(heights);
		}

		/// <summary>
		/// Checks whether two lists of floors hold the same heights
		/// </summary>
		/// <param name="a">One list</param>
		/// <param name="b">The other</param>
		/// <returns>True when they do, whatever their order</returns>
		private static bool SameFloors(List<float> a, List<float> b)
		{
			if (a.Count != b.Count)
			{
				return(false);
			}
			foreach (float height in a)
			{
				if (!b.Contains(height))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Lists heights from the top down, for the console
		/// </summary>
		/// <param name="heights">The heights</param>
		/// <returns>The list, like "50.4, 42.3", or "none"</returns>
		private static string Heights(List<float> heights)
		{
			if (heights.Count == 0)
			{
				return("none");
			}
			List<float> sorted = new List<float>(heights);
			sorted.Sort((float a, float b) => b.CompareTo(a));
			List<string> text = new List<string>();
			foreach (float height in sorted)
			{
				text.Add(height.ToString("F1"));
			}
			return(string.Join(", ", text));
		}
	}
}
