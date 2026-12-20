using System;
using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests of how a plank of the floor's texture is laid along a beam
	/// </summary>
	public class PlankMappingTests
	{
		/// <summary>
		/// The plank used in the tests - a meter of the floor is a quarter of the texture each way
		/// </summary>
		private static readonly PlankMapping.Area Plank = new PlankMapping.Area { U0 = 0.1f, U1 = 0.7f, VMid = 0.5f, VHalf = 0.1f, UPerMeter = 0.25f, VPerMeter = 0.25f };

		/// <summary>
		/// Builds a unit cube's vertices, four to a side, each with its side's normal
		/// </summary>
		/// <param name="normals">Set to the vertices' normals</param>
		/// <returns>The vertices</returns>
		private static Vector3[] Cube(out Vector3[] normals)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<Vector3> sides = new List<Vector3>();
			Vector3[] faces = new Vector3[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
			foreach (Vector3 face in faces)
			{
				for (int a = -1; a <= 1; a += 2)
				{
					for (int b = -1; b <= 1; b += 2)
					{
						Vector3 corner = face * 0.5f;
						if (face.x != 0f)
						{
							corner += new Vector3(0f, a * 0.5f, b * 0.5f);
						}
						else if (face.y != 0f)
						{
							corner += new Vector3(a * 0.5f, 0f, b * 0.5f);
						}
						else
						{
							corner += new Vector3(a * 0.5f, b * 0.5f, 0f);
						}
						vertices.Add(corner);
						sides.Add(face);
					}
				}
			}
			normals = sides.ToArray();
			return(vertices.ToArray());
		}

		/// <summary>
		/// Checks that a beam's length is found along the way it's stretched, and along a slant
		/// </summary>
		[Fact]
		public void FindsTheLength()
		{
			Vector3[] cube = Cube(out _);
			Vector3[] stretched = Array.ConvertAll(cube, p => Vector3.Scale(p, new Vector3(0.4f, 0.6f, 2.24f)));
			Assert.Equal(1f, Mathf.Abs(PlankMapping.LongAxis(stretched, Vector3.zero).z), 3);
			Vector3 slant = new Vector3(0.39f, 0.92f, 0f).normalized;
			Vector3[] line = new Vector3[] { slant * -1f, slant * -0.5f, slant * 0.5f, slant * 1f, new Vector3(0f, 0f, 0.1f), new Vector3(0f, 0f, -0.1f) };
			Assert.Equal(1f, Mathf.Abs(Vector3.Dot(PlankMapping.LongAxis(line, Vector3.zero), slant)), 3);
		}

		/// <summary>
		/// Checks that the way across a beam is the mesh's own axis most square to its length
		/// </summary>
		[Fact]
		public void PicksTheWayAcross()
		{
			Assert.Equal(Vector3.up, PlankMapping.Perpendicular(Vector3.right));
			Assert.Equal(Vector3.right, PlankMapping.Perpendicular(Vector3.forward));
			Vector3 slant = new Vector3(0.39f, 0.92f, 0f).normalized;
			Assert.Equal(Vector3.forward, PlankMapping.Perpendicular(slant));
		}

		/// <summary>
		/// Checks that each side of a 2m beam runs the plank's grain along its length at the floor's scale, centered
		/// across the plank
		/// </summary>
		[Fact]
		public void RunsTheGrainAlongTheSides()
		{
			Vector3[] vertices = Cube(out Vector3[] normals);
			Vector2[] uvs = PlankMapping.Map(vertices, normals, new Vector3(2f, 0.4f, 0.4f), Plank);
			for (int i = 0; i < vertices.Length; i++)
			{
				if (normals[i].x != 0f)
				{
					continue;
				}
				// Along the beam, from the plank's start, a quarter of the texture a meter
				float along = vertices[i].x * 2f + 1f;
				Assert.Equal(Plank.U0 + along * 0.25f, uvs[i].x, 4);
				// Across, 0.2m to either side of the plank's middle
				Assert.Equal(0.05f, Mathf.Abs(uvs[i].y - Plank.VMid), 4);
			}
		}

		/// <summary>
		/// Checks that a beam longer than the plank is squeezed to fit it, and one wider than it is squeezed across
		/// </summary>
		[Fact]
		public void SqueezesABeamLongerThanThePlank()
		{
			Vector3[] vertices = Cube(out Vector3[] normals);
			Vector2[] uvs = PlankMapping.Map(vertices, normals, new Vector3(4f, 1f, 0.4f), Plank);
			float minU = float.MaxValue;
			float maxU = float.MinValue;
			for (int i = 0; i < vertices.Length; i++)
			{
				if (normals[i].x != 0f)
				{
					continue;
				}
				minU = Mathf.Min(minU, uvs[i].x);
				maxU = Mathf.Max(maxU, uvs[i].x);
				Assert.True(Mathf.Abs(uvs[i].y - Plank.VMid) <= Plank.VHalf + 0.0001f);
			}
			Assert.Equal(Plank.U0, minU, 4);
			Assert.Equal(Plank.U1, maxU, 4);
		}

		/// <summary>
		/// Checks that with normals rounded toward the corners, as the game's beams have them, an end's corners are still
		/// laid as the end, in the middle of the plank, and a side's as the side
		/// </summary>
		[Fact]
		public void KeepsRoundedCornersOnTheirOwnFaces()
		{
			Vector3[] vertices = new Vector3[] { new Vector3(0.5f, 0.479f, 0.479f), new Vector3(0.479f, 0.5f, 0.479f), new Vector3(-0.5f, -0.479f, -0.479f), new Vector3(-0.479f, -0.5f, -0.479f) };
			Vector3[] normals = new Vector3[] { new Vector3(0.88f, 0.34f, 0.34f), new Vector3(0.34f, 0.88f, 0.34f), new Vector3(-0.88f, -0.34f, -0.34f), new Vector3(-0.34f, -0.88f, -0.34f) };
			Vector2[] uvs = PlankMapping.Map(vertices, normals, new Vector3(2f, 0.4f, 0.4f), Plank);
			float uMid = (Plank.U0 + Plank.U1) / 2f;
			// The ends sit around the plank's middle, a cross-section's width at most from it
			Assert.InRange(uvs[0].x, uMid - 0.06f, uMid + 0.06f);
			Assert.InRange(uvs[2].x, uMid - 0.06f, uMid + 0.06f);
			// The sides run out to the plank's ends
			Assert.True(Mathf.Abs(uvs[1].x - uvs[3].x) > 0.4f);
		}

		/// <summary>
		/// Builds a box as the game's boards are - each corner's vertices on its three sides sharing one normal, rounded
		/// toward the corner, joined by triangles on each side
		/// </summary>
		/// <param name="center">The box's middle</param>
		/// <param name="size">Its size each way</param>
		/// <param name="positions">Gets the box's vertices</param>
		/// <param name="normals">Gets their normals</param>
		/// <param name="triangles">Gets its triangles, numbered from the first vertex added</param>
		private static void AddBox(Vector3 center, Vector3 size, List<Vector3> positions, List<Vector3> normals, List<int> triangles)
		{
			Vector3[] faces = new Vector3[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
			foreach (Vector3 face in faces)
			{
				Vector3 a = ((face.x != 0f) ? Vector3.up : Vector3.right);
				Vector3 b = Vector3.Cross(face, a);
				int first = positions.Count;
				for (int corner = 0; corner < 4; corner++)
				{
					float sa = ((corner == 1 || corner == 2) ? 1f : -1f);
					float sb = ((corner >= 2) ? 1f : -1f);
					Vector3 unit = face + a * sa + b * sb;
					positions.Add(center + Vector3.Scale(unit * 0.5f, size));
					normals.Add(unit.normalized);
				}
				triangles.AddRange(new int[] { first, first + 1, first + 2, first, first + 2, first + 3 });
			}
		}

		/// <summary>
		/// Checks that boards in one mesh are told apart even where they touch, while each board's sides stay together
		/// </summary>
		[Fact]
		public void TellsTouchingBoardsApart()
		{
			List<Vector3> positions = new List<Vector3>();
			List<Vector3> normals = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(new Vector3(-0.25f, 0f, 0f), new Vector3(0.5f, 2f, 0.1f), positions, normals, triangles);
			AddBox(new Vector3(0.25f, 0f, 0f), new Vector3(0.5f, 2f, 0.1f), positions, normals, triangles);
			int[] board = PlankMapping.Boards(positions.ToArray(), normals.ToArray(), triangles.ToArray());
			for (int i = 0; i < 24; i++)
			{
				Assert.Equal(board[0], board[i]);
				Assert.Equal(board[24], board[24 + i]);
			}
			Assert.NotEqual(board[0], board[24]);
		}

		/// <summary>
		/// Checks that each board of a wall runs the grain its own length, and that boards side by side don't show the
		/// plank the same way
		/// </summary>
		[Fact]
		public void LaysAPlankAlongEachBoard()
		{
			List<Vector3> positions = new List<Vector3>();
			List<Vector3> normals = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(new Vector3(-0.25f, 0f, 0f), new Vector3(0.5f, 1f, 0.1f), positions, normals, triangles);
			AddBox(new Vector3(0.25f, 0f, 0f), new Vector3(0.5f, 1f, 0.1f), positions, normals, triangles);
			Vector2[] uvs = PlankMapping.Map(positions.ToArray(), normals.ToArray(), triangles.ToArray(), Vector3.one, Plank);
			// The front of each board, facing forward - its grain runs up it, a quarter of the texture a meter
			int front = 16;
			for (int b = 0; b < 2; b++)
			{
				int at = b * 24 + front;
				float bottomU = Mathf.Min(uvs[at].x, uvs[at + 2].x);
				float topU = Mathf.Max(uvs[at].x, uvs[at + 2].x);
				Assert.Equal(0.25f, topU - bottomU, 3);
				Assert.InRange(bottomU, Plank.U0 - 0.0001f, Plank.U1 + 0.0001f);
				Assert.InRange(topU, Plank.U0 - 0.0001f, Plank.U1 + 0.0001f);
			}
			// The two boards' fronts show different parts of the plank or run it different ways
			Assert.NotEqual(uvs[front].x, uvs[24 + front].x, 3);
		}

		/// <summary>
		/// Checks that a distance folds back and forth along a stretch, the same either way from 0
		/// </summary>
		[Fact]
		public void FoldsTheDistanceBackAndForth()
		{
			Assert.Equal(3f, PlankMapping.Mirror(3f, 10f), 4);
			Assert.Equal(7f, PlankMapping.Mirror(13f, 10f), 4);
			Assert.Equal(3f, PlankMapping.Mirror(23f, 10f), 4);
			Assert.Equal(3f, PlankMapping.Mirror(-3f, 10f), 4);
		}

		/// <summary>
		/// Checks that a board of sharp-edged faces is laid a face at a time, its grain along each face's length, and its
		/// top and side running on from each other where they meet
		/// </summary>
		[Fact]
		public void LaysSharpEdgedFacesSoTheyMeet()
		{
			// A board 2m along x, its top and its front side each four vertices with their own flat normal, sharing an edge
			Vector3[] positions = new Vector3[]
			{
				new Vector3(0f, 0.1f, 0f), new Vector3(2f, 0.1f, 0f), new Vector3(2f, 0.1f, 0.3f), new Vector3(0f, 0.1f, 0.3f),
				new Vector3(0f, -0.1f, 0.3f), new Vector3(2f, -0.1f, 0.3f), new Vector3(2f, 0.1f, 0.3f), new Vector3(0f, 0.1f, 0.3f)
			};
			Vector3[] normals = new Vector3[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
			int[] triangles = new int[] { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7 };
			Assert.True(PlankMapping.Flat(new Vector3[] { Vector3.up, Vector3.up }));
			Assert.False(PlankMapping.Flat(new Vector3[] { Vector3.up, Vector3.forward }));
			Vector2[] uvs = PlankMapping.Map(positions, normals, triangles, Vector3.one, Plank);
			// Along the board, a quarter of the texture a meter, folded inside the plank
			Assert.Equal(0.5f, Mathf.Abs(uvs[1].x - uvs[0].x), 3);
			foreach (Vector2 uv in uvs)
			{
				Assert.InRange(uv.x, Plank.U0 - 0.0001f, Plank.U1 + 0.0001f);
				Assert.InRange(uv.y, Plank.VMid - Plank.VHalf - 0.0001f, Plank.VMid + Plank.VHalf + 0.0001f);
			}
			// Where the top and the side share an edge, the grain is at the same place along the plank
			Assert.Equal(uvs[2].x, uvs[6].x, 4);
			Assert.Equal(uvs[3].x, uvs[7].x, 4);
		}

		/// <summary>
		/// Checks that the ends are laid inside the plank too
		/// </summary>
		[Fact]
		public void KeepsTheEndsInsideThePlank()
		{
			Vector3[] vertices = Cube(out Vector3[] normals);
			Vector2[] uvs = PlankMapping.Map(vertices, normals, new Vector3(2f, 0.6f, 0.4f), Plank);
			for (int i = 0; i < vertices.Length; i++)
			{
				if (normals[i].x == 0f)
				{
					continue;
				}
				Assert.InRange(uvs[i].x, Plank.U0, Plank.U1);
				Assert.InRange(uvs[i].y, Plank.VMid - Plank.VHalf - 0.0001f, Plank.VMid + Plank.VHalf + 0.0001f);
			}
		}
	}
}
