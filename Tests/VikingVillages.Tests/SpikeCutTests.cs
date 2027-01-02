using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests cutting the spikes off the charred fortresses' gate (see SpikeCut), on boxes laid out like its planks and
	/// spikes
	/// </summary>
	public class SpikeCutTests
	{
		/// <summary>
		/// How far forward a part can reach and stay, in meters
		/// </summary>
		private const float Reach = 0.5f;

		/// <summary>
		/// Adds a box to a mesh, each side with its own four vertices as a mesh with flat shading has them
		/// </summary>
		/// <param name="vertices">The mesh's vertices, added to</param>
		/// <param name="triangles">Its triangles, added to</param>
		/// <param name="min">The box's lowest corner</param>
		/// <param name="max">Its highest corner</param>
		private static void AddBox(List<Vector3> vertices, List<int> triangles, Vector3 min, Vector3 max)
		{
			int[][] sides =
			{
				new int[] { 0, 1, 3, 2 },
				new int[] { 4, 5, 7, 6 },
				new int[] { 0, 1, 5, 4 },
				new int[] { 2, 3, 7, 6 },
				new int[] { 0, 2, 6, 4 },
				new int[] { 1, 3, 7, 5 }
			};
			foreach (int[] side in sides)
			{
				int first = vertices.Count;
				foreach (int corner in side)
				{
					vertices.Add(new Vector3((((corner & 1) != 0) ? max.x : min.x), (((corner & 2) != 0) ? max.y : min.y), (((corner & 4) != 0) ? max.z : min.z)));
				}
				triangles.AddRange(new int[] { first, first + 1, first + 2, first, first + 2, first + 3 });
			}
		}

		/// <summary>
		/// Checks that the spikes go, each whole though it starts inside the planks, and the planks stay as they were
		/// </summary>
		[Fact]
		public void CutsSpikesAndKeepsPlanks()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(vertices, triangles, new Vector3(0.3f, 0.3f, -1.29f), new Vector3(0.5f, 0.5f, 0.21f));
			int planksFrom = triangles.Count;
			AddBox(vertices, triangles, new Vector3(0f, 0f, -0.25f), new Vector3(2f, 5.5f, 0.25f));
			List<int> planks = triangles.GetRange(planksFrom, triangles.Count - planksFrom);
			AddBox(vertices, triangles, new Vector3(1.6f, 0.3f, -1.29f), new Vector3(1.8f, 0.5f, 0.21f));
			Assert.Equal(planks, SpikeCut.Cut(vertices.ToArray(), triangles.ToArray(), Reach));
		}

		/// <summary>
		/// Checks that a mesh with nothing reaching too far forward stays whole, one reaching far back included
		/// </summary>
		[Fact]
		public void KeepsMeshWithoutSpikes()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(vertices, triangles, new Vector3(0f, 0f, -0.38f), new Vector3(2f, 5.5f, 0.38f));
			AddBox(vertices, triangles, new Vector3(0.5f, 1f, 0.3f), new Vector3(0.7f, 1.2f, 1.5f));
			Assert.Equal(triangles, SpikeCut.Cut(vertices.ToArray(), triangles.ToArray(), Reach));
		}

		/// <summary>
		/// Checks that the bounds of what's left leave out the spikes, whose vertices the mesh still has
		/// </summary>
		[Fact]
		public void BoundsLeaveOutSpikes()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(vertices, triangles, new Vector3(0f, 0f, -0.25f), new Vector3(2f, 5.5f, 0.25f));
			AddBox(vertices, triangles, new Vector3(0.3f, 0.3f, -1.29f), new Vector3(0.5f, 0.5f, 0.21f));
			int[] kept = SpikeCut.Cut(vertices.ToArray(), triangles.ToArray(), Reach);
			Bounds bounds = SpikeCut.BoundsOf(vertices.ToArray(), kept);
			Assert.Equal(-0.25f, bounds.min.z, 4);
			Assert.Equal(0.25f, bounds.max.z, 4);
			Assert.Equal(5.5f, bounds.max.y, 4);
		}
	}
}
