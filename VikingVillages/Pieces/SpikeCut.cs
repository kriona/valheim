using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Cuts the spikes off the charred fortresses' gate (see AshlandsGate). Each spike is a closed part of the gate's
	/// mesh, sharing no corner with the rest, and reaches much further forward than anything else on it, so leaving those
	/// parts out takes the spikes off and leaves no hole behind
	/// </summary>
	internal static class SpikeCut
	{
		/// <summary>
		/// How many steps a meter is split into when telling whether two vertices are at the same spot
		/// </summary>
		private const float Steps = 10000f;

		/// <summary>
		/// Gets a mesh's triangles without those of the parts that reach too far forward, toward -z
		/// </summary>
		/// <param name="vertices">The mesh's vertices</param>
		/// <param name="triangles">Its triangles, three vertex numbers each</param>
		/// <param name="reach">How far forward a part can reach and stay, in meters</param>
		/// <returns>The triangles that stay, in the same order</returns>
		internal static int[] Cut(Vector3[] vertices, int[] triangles, float reach)
		{
			int[] parts = Parts(vertices, triangles);
			HashSet<int> spikes = new HashSet<int>();
			foreach (int vertex in triangles)
			{
				if (vertices[vertex].z < -reach)
				{
					spikes.Add(parts[vertex]);
				}
			}
			List<int> kept = new List<int>(triangles.Length);
			for (int i = 0; i + 2 < triangles.Length; i += 3)
			{
				if (spikes.Contains(parts[triangles[i]]))
				{
					continue;
				}
				kept.Add(triangles[i]);
				kept.Add(triangles[i + 1]);
				kept.Add(triangles[i + 2]);
			}
			return(kept.ToArray());
		}

		/// <summary>
		/// Gets the bounds of the vertices a mesh's triangles use, leaving out those only the spikes did
		/// </summary>
		/// <param name="vertices">The mesh's vertices</param>
		/// <param name="triangles">Its triangles</param>
		/// <returns>The bounds, empty without triangles</returns>
		internal static Bounds BoundsOf(Vector3[] vertices, int[] triangles)
		{
			if (triangles.Length == 0)
			{
				return(new Bounds());
			}
			Bounds bounds = new Bounds(vertices[triangles[0]], Vector3.zero);
			foreach (int vertex in triangles)
			{
				bounds.Encapsulate(vertices[vertex]);
			}
			return(bounds);
		}

		/// <summary>
		/// Works out which part of a mesh each vertex is in. Triangles are in the same part when they share a corner's
		/// spot, since a mesh has a vertex there for each side with its own shading
		/// </summary>
		/// <param name="vertices">The mesh's vertices</param>
		/// <param name="triangles">Its triangles</param>
		/// <returns>A number for each vertex, the same for all of a part's</returns>
		private static int[] Parts(Vector3[] vertices, int[] triangles)
		{
			int[] parents = new int[vertices.Length];
			Dictionary<Vector3Int, int> spots = new Dictionary<Vector3Int, int>();
			for (int i = 0; i < vertices.Length; i++)
			{
				Vector3 at = vertices[i] * Steps;
				Vector3Int spot = new Vector3Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y), Mathf.RoundToInt(at.z));
				if (!spots.TryGetValue(spot, out int first))
				{
					first = i;
					spots[spot] = i;
				}
				parents[i] = first;
			}
			for (int i = 0; i + 2 < triangles.Length; i += 3)
			{
				int part = Root(parents, triangles[i]);
				parents[Root(parents, triangles[i + 1])] = part;
				parents[Root(parents, triangles[i + 2])] = part;
			}
			int[] parts = new int[vertices.Length];
			for (int i = 0; i < parts.Length; i++)
			{
				parts[i] = Root(parents, i);
			}
			return(parts);
		}

		/// <summary>
		/// Follows a vertex to the one that stands for its part, shortening the way for the next time
		/// </summary>
		/// <param name="parents">The vertex each one leads to, itself for one that stands for its part</param>
		/// <param name="vertex">The vertex</param>
		/// <returns>The vertex that stands for its part</returns>
		private static int Root(int[] parents, int vertex)
		{
			while (parents[vertex] != vertex)
			{
				parents[vertex] = parents[parents[vertex]];
				vertex = parents[vertex];
			}
			return(vertex);
		}
	}
}
