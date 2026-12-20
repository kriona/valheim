using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Lays a plank of the Dvergr wood floor's texture along each board of a piece - works out texture coordinates for a
	/// board's mesh so each side shows the plank with its grain running the length of the board, at the floor's own
	/// scale, and each end a piece of it
	/// </summary>
	/// <remarks>
	/// A piece like a wall is one mesh of several boards, each a box whose faces share their edges' vertices with the
	/// faces beside them, normals matching. Boards that touch meet with their own faces, whose normals don't match, so
	/// they're told apart by that (see Boards). The 67° pieces' boards have sharp edges instead, each face apart from
	/// the next, so each face is laid on its own, measured from the same spot so a board's faces meet (see MapFace)
	/// </remarks>
	internal static class PlankMapping
	{
		/// <summary>
		/// How alike two normals at the same spot have to be for their vertices to be on the same board, as the cosine
		/// of the angle between them, and how near two vertices have to be to be at the same spot
		/// </summary>
		private const float SameBoardNormal = 0.99f;
		private const float SameSpot = 0.0001f;

		/// <summary>
		/// The share of the way along the slack in the plank each board after the first starts at, so boards shorter than
		/// the plank don't all show the same part of it
		/// </summary>
		private const float StartStep = 0.618034f;
		/// <summary>
		/// How far a vertex's normal can lean along the beam and still be on one of its sides rather than an end, as the
		/// cosine of the angle between them
		/// </summary>
		private const float SideLean = 0.7f;

		/// <summary>
		/// How many rounds of power iteration find the beam's length
		/// </summary>
		private const int LengthRounds = 32;

		/// <summary>
		/// Where a plank lies in a texture - its grain running along u from U0 to U1, its middle across at VMid with
		/// VHalf to either side - and how much of the texture a meter of the floor takes each way
		/// </summary>
		internal class Area
		{
			public float U0;
			public float U1;
			public float VMid;
			public float VHalf;
			public float UPerMeter;
			public float VPerMeter;
		}

		/// <summary>
		/// Works out the texture coordinates that lay a plank along each board of a mesh
		/// </summary>
		/// <param name="positions">The mesh's vertices</param>
		/// <param name="normals">Their normals</param>
		/// <param name="triangles">The mesh's triangles, three vertices each, from all its parts</param>
		/// <param name="scale">The scale the mesh is drawn at, which sets how long and wide it is</param>
		/// <param name="area">Where the plank lies in the texture</param>
		/// <returns>The texture coordinate for each vertex</returns>
		internal static Vector2[] Map(Vector3[] positions, Vector3[] normals, int[] triangles, Vector3 scale, Area area)
		{
			int[] board = Boards(positions, normals, triangles);
			Dictionary<int, List<int>> byBoard = new Dictionary<int, List<int>>();
			List<int> order = new List<int>();
			for (int i = 0; i < board.Length; i++)
			{
				if (!byBoard.TryGetValue(board[i], out List<int> members))
				{
					members = new List<int>();
					byBoard[board[i]] = members;
					order.Add(board[i]);
				}
				members.Add(i);
			}
			Vector2[] uvs = new Vector2[positions.Length];
			for (int b = 0; b < order.Count; b++)
			{
				List<int> members = byBoard[order[b]];
				Vector3[] boardPositions = new Vector3[members.Count];
				Vector3[] boardNormals = new Vector3[members.Count];
				for (int i = 0; i < members.Count; i++)
				{
					boardPositions[i] = positions[members[i]];
					boardNormals[i] = normals[members[i]];
				}
				Vector2[] boardUvs = (Flat(boardNormals) ? MapFace(boardPositions, boardNormals, scale, area) : MapBoard(boardPositions, boardNormals, scale, area, b));
				for (int i = 0; i < members.Count; i++)
				{
					uvs[members[i]] = boardUvs[i];
				}
			}
			return(uvs);
		}

		/// <summary>
		/// Sorts a mesh's vertices into boards - joined by its triangles, and at the same spot with alike normals
		/// </summary>
		/// <param name="positions">The mesh's vertices</param>
		/// <param name="normals">Their normals</param>
		/// <param name="triangles">The mesh's triangles, three vertices each</param>
		/// <returns>Each vertex's board, as the lowest vertex on it</returns>
		internal static int[] Boards(Vector3[] positions, Vector3[] normals, int[] triangles)
		{
			int count = positions.Length;
			int[] parent = new int[count];
			for (int i = 0; i < count; i++)
			{
				parent[i] = i;
			}
			for (int t = 0; t + 2 < triangles.Length; t += 3)
			{
				Join(parent, triangles[t], triangles[t + 1]);
				Join(parent, triangles[t], triangles[t + 2]);
			}
			Dictionary<long, List<int>> bySpot = new Dictionary<long, List<int>>();
			for (int i = 0; i < count; i++)
			{
				long spot = Spot(positions[i]);
				if (bySpot.TryGetValue(spot, out List<int> here))
				{
					Vector3 normal = normals[i].normalized;
					foreach (int other in here)
					{
						if (Vector3.Dot(normal, normals[other].normalized) >= SameBoardNormal && (positions[i] - positions[other]).sqrMagnitude <= SameSpot * SameSpot * 4f)
						{
							Join(parent, i, other);
						}
					}
				}
				else
				{
					here = new List<int>();
					bySpot[spot] = here;
				}
				here.Add(i);
			}
			int[] board = new int[count];
			for (int i = 0; i < count; i++)
			{
				board[i] = Root(parent, i);
			}
			return(board);
		}

		/// <summary>
		/// Turns a position into a key shared by positions at the same spot, rounded to SameSpot
		/// </summary>
		/// <param name="position">The position</param>
		/// <returns>The key</returns>
		private static long Spot(Vector3 position)
		{
			long x = Mathf.RoundToInt(position.x / SameSpot) & 0x1FFFFF;
			long y = Mathf.RoundToInt(position.y / SameSpot) & 0x1FFFFF;
			long z = Mathf.RoundToInt(position.z / SameSpot) & 0x1FFFFF;
			return((x << 42) | (y << 21) | z);
		}

		/// <summary>
		/// Finds the vertex that stands for a vertex's board
		/// </summary>
		/// <param name="parent">Each vertex's link toward its board's vertex</param>
		/// <param name="vertex">The vertex</param>
		/// <returns>The board's vertex</returns>
		private static int Root(int[] parent, int vertex)
		{
			while (parent[vertex] != vertex)
			{
				parent[vertex] = parent[parent[vertex]];
				vertex = parent[vertex];
			}
			return(vertex);
		}

		/// <summary>
		/// Puts two vertices on the same board, the lower vertex standing for it
		/// </summary>
		/// <param name="parent">Each vertex's link toward its board's vertex</param>
		/// <param name="a">One vertex</param>
		/// <param name="b">The other</param>
		private static void Join(int[] parent, int a, int b)
		{
			int rootA = Root(parent, a);
			int rootB = Root(parent, b);
			if (rootA < rootB)
			{
				parent[rootB] = rootA;
			}
			else if (rootB < rootA)
			{
				parent[rootA] = rootB;
			}
		}

		/// <summary>
		/// Works out the texture coordinates that lay a plank along one board, as a whole mesh of its own
		/// </summary>
		/// <param name="positions">The board's vertices</param>
		/// <param name="normals">Their normals</param>
		/// <param name="scale">The scale the mesh is drawn at, which sets how long and wide it is</param>
		/// <param name="area">Where the plank lies in the texture</param>
		/// <returns>The texture coordinate for each vertex</returns>
		internal static Vector2[] Map(Vector3[] positions, Vector3[] normals, Vector3 scale, Area area)
		{
			return(MapBoard(positions, normals, scale, area, 0));
		}

		/// <summary>
		/// Works out the texture coordinates that lay a plank along one board - boards after the first starting at a
		/// different part of the plank when they're shorter than it, and every other one running it the other way
		/// </summary>
		/// <param name="positions">The board's vertices</param>
		/// <param name="normals">Their normals</param>
		/// <param name="scale">The scale the mesh is drawn at</param>
		/// <param name="area">Where the plank lies in the texture</param>
		/// <param name="index">Which board of the mesh it is, from 0</param>
		/// <returns>The texture coordinate for each vertex</returns>
		private static Vector2[] MapBoard(Vector3[] positions, Vector3[] normals, Vector3 scale, Area area, int index)
		{
			int count = positions.Length;
			Vector3[] points = new Vector3[count];
			Vector3 center = Vector3.zero;
			for (int i = 0; i < count; i++)
			{
				points[i] = Vector3.Scale(positions[i], scale);
				center += points[i];
			}
			center /= Mathf.Max(count, 1);
			Vector3 length = LongAxis(points, center);
			Vector3 across1 = Perpendicular(length);
			Vector3 across2 = Vector3.Cross(length, across1);
			float minAlong = float.MaxValue;
			float maxAlong = float.MinValue;
			float half1 = 0f;
			float half2 = 0f;
			for (int i = 0; i < count; i++)
			{
				Vector3 offset = points[i] - center;
				float along = Vector3.Dot(offset, length);
				minAlong = Mathf.Min(minAlong, along);
				maxAlong = Mathf.Max(maxAlong, along);
				half1 = Mathf.Max(half1, Mathf.Abs(Vector3.Dot(offset, across1)));
				half2 = Mathf.Max(half2, Mathf.Abs(Vector3.Dot(offset, across2)));
			}
			float uLength = area.U1 - area.U0;
			float uMid = (area.U0 + area.U1) / 2f;
			// Each way is at the floor's scale, squeezed only where the beam is longer or wider than the plank
			float uScale = Mathf.Min(area.UPerMeter, uLength / Mathf.Max(maxAlong - minAlong, 0.001f));
			float vScale1 = Mathf.Min(area.VPerMeter, area.VHalf / Mathf.Max(half1, 0.001f));
			float vScale2 = Mathf.Min(area.VPerMeter, area.VHalf / Mathf.Max(half2, 0.001f));
			float uEndScale = Mathf.Min(area.UPerMeter, (uLength / 2f) / Mathf.Max(half1, 0.001f));
			float slack = Mathf.Max(0f, uLength - (maxAlong - minAlong) * uScale);
			float start = slack * Fraction(index * StartStep);
			bool reversed = (index % 2 == 1);
			Vector2[] uvs = new Vector2[count];
			for (int i = 0; i < count; i++)
			{
				Vector3 offset = points[i] - center;
				// The mesh's own normal, not one bent by the scale - the game's beams round their normals toward the corners,
				// and stretching them along the beam would tip an end's corners over onto its sides
				Vector3 normal = normals[i].normalized;
				float along = Vector3.Dot(offset, length);
				float on1 = Vector3.Dot(offset, across1);
				float on2 = Vector3.Dot(offset, across2);
				float u = (reversed ? area.U1 - start - (along - minAlong) * uScale : area.U0 + start + (along - minAlong) * uScale);
				if (Mathf.Abs(Vector3.Dot(normal, length)) >= SideLean)
				{
					uvs[i] = new Vector2(uMid + on1 * uEndScale, area.VMid + on2 * vScale2);
				}
				else if (Mathf.Abs(Vector3.Dot(normal, across1)) >= Mathf.Abs(Vector3.Dot(normal, across2)))
				{
					// A side facing across1 runs across2's way, and the other the other's
					uvs[i] = new Vector2(u, area.VMid + on2 * vScale2);
				}
				else
				{
					uvs[i] = new Vector2(u, area.VMid + on1 * vScale1);
				}
			}
			return(uvs);
		}

		/// <summary>
		/// Whether a board is one flat face - every normal alike
		/// </summary>
		/// <param name="normals">The board's normals</param>
		/// <returns>True for a flat face</returns>
		internal static bool Flat(Vector3[] normals)
		{
			if (normals.Length == 0)
			{
				return(false);
			}
			Vector3 first = normals[0].normalized;
			foreach (Vector3 normal in normals)
			{
				if (Vector3.Dot(first, normal.normalized) < SameBoardNormal)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Works out the texture coordinates that lay a plank on one flat face of a sharp-edged board, its grain along the
		/// face's length at the floor's scale - measured from the mesh's origin rather than the face's middle, so the faces
		/// of a board run on from each other at its edges, and the plank folded back and forth to cover a face of any
		/// size
		/// </summary>
		/// <param name="positions">The face's vertices</param>
		/// <param name="normals">Their normals</param>
		/// <param name="scale">The scale the mesh is drawn at</param>
		/// <param name="area">Where the plank lies in the texture</param>
		/// <returns>The texture coordinate for each vertex</returns>
		internal static Vector2[] MapFace(Vector3[] positions, Vector3[] normals, Vector3 scale, Area area)
		{
			int count = positions.Length;
			Vector3[] points = new Vector3[count];
			Vector3 center = Vector3.zero;
			for (int i = 0; i < count; i++)
			{
				points[i] = Vector3.Scale(positions[i], scale);
				center += points[i];
			}
			center /= Mathf.Max(count, 1);
			Vector3 length = LongAxis(points, center);
			Vector3 across = Vector3.Cross(normals[0].normalized, length).normalized;
			float uLength = area.U1 - area.U0;
			float vLength = area.VHalf * 2f;
			Vector2[] uvs = new Vector2[count];
			for (int i = 0; i < count; i++)
			{
				// Folding is the same either way from the middle, so faces whose length or across point opposite ways still match
				float u = area.U0 + Mirror(Vector3.Dot(points[i], length) * area.UPerMeter, uLength);
				float v = area.VMid - area.VHalf + Mirror(Vector3.Dot(points[i], across) * area.VPerMeter, vLength);
				uvs[i] = new Vector2(u, v);
			}
			return(uvs);
		}

		/// <summary>
		/// Folds a distance into a stretch, running back and forth along it, so a plank repeats with no seam
		/// </summary>
		/// <param name="value">The distance</param>
		/// <param name="length">The stretch's length</param>
		/// <returns>The distance folded, from 0 to length</returns>
		internal static float Mirror(float value, float length)
		{
			if (length <= 0f)
			{
				return(0f);
			}
			float folded = Mathf.Repeat(value, length * 2f);
			return((folded <= length) ? folded : length * 2f - folded);
		}

		/// <summary>
		/// The part of a number past its whole
		/// </summary>
		/// <param name="value">The number</param>
		/// <returns>Its fraction, from 0 up to 1</returns>
		private static float Fraction(float value)
		{
			return(value - Mathf.Floor(value));
		}

		/// <summary>
		/// Finds the way a set of points runs farthest - the main axis of how they spread, by power iteration
		/// </summary>
		/// <param name="points">The points</param>
		/// <param name="center">Their middle</param>
		/// <returns>The axis, of length one</returns>
		internal static Vector3 LongAxis(Vector3[] points, Vector3 center)
		{
			float xx = 0f;
			float xy = 0f;
			float xz = 0f;
			float yy = 0f;
			float yz = 0f;
			float zz = 0f;
			foreach (Vector3 point in points)
			{
				Vector3 d = point - center;
				xx += d.x * d.x;
				xy += d.x * d.y;
				xz += d.x * d.z;
				yy += d.y * d.y;
				yz += d.y * d.z;
				zz += d.z * d.z;
			}
			// Started off the axis that spreads most, so it can't start square to the answer
			Vector3 axis = ((xx >= yy && xx >= zz) ? new Vector3(1f, 0.1f, 0.1f) : ((yy >= zz) ? new Vector3(0.1f, 1f, 0.1f) : new Vector3(0.1f, 0.1f, 1f)));
			for (int round = 0; round < LengthRounds; round++)
			{
				Vector3 next = new Vector3(xx * axis.x + xy * axis.y + xz * axis.z, xy * axis.x + yy * axis.y + yz * axis.z, xz * axis.x + yz * axis.y + zz * axis.z);
				if (next.sqrMagnitude < 1e-12f)
				{
					break;
				}
				axis = next.normalized;
			}
			return(axis.normalized);
		}

		/// <summary>
		/// Picks the mesh's own axis that's most square to the beam's length, made exactly square to it - so for a box,
		/// the way across one pair of its sides
		/// </summary>
		/// <param name="length">The beam's length, of length one</param>
		/// <returns>The way across, of length one</returns>
		internal static Vector3 Perpendicular(Vector3 length)
		{
			Vector3[] axes = new Vector3[] { Vector3.right, Vector3.up, Vector3.forward };
			Vector3 best = axes[0];
			float bestDot = float.MaxValue;
			foreach (Vector3 axis in axes)
			{
				float dot = Mathf.Abs(Vector3.Dot(axis, length));
				if (dot < bestDot - 0.0001f)
				{
					bestDot = dot;
					best = axis;
				}
			}
			return((best - length * Vector3.Dot(best, length)).normalized);
		}
	}
}
