using System.Collections.Generic;
using UnityEngine;
using Vertex = DvergrBuildPieces.MeshSlice.Vertex;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The shapes of the Dvergr roofs - the wood under the game's shingle roofs, laid with the Dvergr floor's planks, and
	/// the slabs of the game's 45° grausten roof laid over it in the same staggered rows at any slope (see DvergrRoof,
	/// which shows them)
	/// </summary>
	/// <remarks>
	/// Everything here is lists of triangles, three corners each. A roof slopes down toward +z, and a corner toward +x too
	/// </remarks>
	internal static class RoofShapes
	{
		/// <summary>
		/// How a roof is laid out - one slope, a ridge with a slope down either side, or two slopes that meet along a
		/// corner pointing in or out
		/// </summary>
		internal enum Form
		{
			Slope,
			Ridge,
			InnerCorner,
			OuterCorner
		}

		/// <summary>
		/// A roof - how it's laid out, how far each slope rises over 2 meters, and how high its bottom is in the piece
		/// </summary>
		internal class Roof
		{
			public Form Form;
			public float Rise;
			public float Bottom;
		}

		/// <summary>
		/// The roofs, by the game's shingle roof they're shown on
		/// </summary>
		private static readonly Dictionary<string, Roof> roofs = new Dictionary<string, Roof>
		{
			{ "darkwood_roof", new Roof { Form = Form.Slope, Rise = 1f } },
			{ "darkwood_roof_45", new Roof { Form = Form.Slope, Rise = 2f, Bottom = -1f } },
			{ "darkwood_roof_67", new Roof { Form = Form.Slope, Rise = 4f, Bottom = -1f } },
			{ "darkwood_roof_top", new Roof { Form = Form.Ridge, Rise = 1f } },
			{ "darkwood_roof_top_45", new Roof { Form = Form.Ridge, Rise = 2f } },
			{ "darkwood_roof_top_67", new Roof { Form = Form.Ridge, Rise = 4f } },
			{ "darkwood_roof_icorner", new Roof { Form = Form.InnerCorner, Rise = 1f } },
			{ "darkwood_roof_icorner_45", new Roof { Form = Form.InnerCorner, Rise = 2f } },
			{ "darkwood_roof_icorner_67", new Roof { Form = Form.InnerCorner, Rise = 4f } },
			{ "darkwood_roof_ocorner", new Roof { Form = Form.OuterCorner, Rise = 1f } },
			{ "darkwood_roof_ocorner_45", new Roof { Form = Form.OuterCorner, Rise = 2f } },
			{ "darkwood_roof_ocorner_67", new Roof { Form = Form.OuterCorner, Rise = 4f } }
		};

		/// <summary>
		/// The grausten roof's slope in degrees and how long it is in meters, how many rows of slabs it has, how far apart
		/// they are, and how far the middle of the lowest is from the bottom edge
		/// </summary>
		private const float SlabSlope = 45f;
		private const float SlabLength = 2.828427f;
		internal const int SlabRows = 8;
		private const float RowPitch = SlabLength / SlabRows;
		private const float FirstRow = 0.254f;

		/// <summary>
		/// How much lower the slabs lie than on the grausten roof, in meters, whose stone is thicker than the planks
		/// </summary>
		internal const float Sink = 0.05f;

		/// <summary>
		/// How far short of a ridge or corner the slabs end, in meters, so they stay under the wood that caps it, which
		/// reaches about 0.33 m to either side
		/// </summary>
		private const float RidgeGap = 0.04f;
		private const float CornerGap = 0.2f;

		/// <summary>
		/// How far a part of the wood reaches at least to both sides of a ridge or corner when it may be the cap over it, in
		/// meters
		/// </summary>
		private const float CapReach = 0.1f;

		/// <summary>
		/// How far a normal can lean along the cap and still be on its sides rather than an end, as the cosine of the angle
		/// between them
		/// </summary>
		private const float CapSideLean = 0.7f;

		/// <summary>
		/// The farthest across the shingle roofs' texture their shingles reach, which their wood is past
		/// </summary>
		private const float ShingleU = 0.45f;

		/// <summary>
		/// Finds the roof shown on one of the game's pieces
		/// </summary>
		/// <param name="source">The game piece's prefab name</param>
		/// <returns>The roof, or null when it's not a shingle roof</returns>
		public static Roof Of(string source)
		{
			return(roofs.TryGetValue(source, out Roof roof) ? roof : null);
		}

		/// <summary>
		/// Sorts the grausten roof's slabs into its rows, laid flat
		/// </summary>
		/// <param name="slabs">The slabs' triangles, in the grausten roof's space</param>
		/// <returns>Each row's triangles, the lowest row first, with the slope running along z and its middle at 0</returns>
		internal static List<Vertex>[] Rows(List<Vertex> slabs)
		{
			List<Vertex>[] rows = new List<Vertex>[SlabRows];
			for (int i = 0; i < SlabRows; i++)
			{
				rows[i] = new List<Vertex>();
			}
			foreach (List<Vertex> slab in TownShapes.Parts(Tilt(slabs, -SlabSlope, Vector3.zero)))
			{
				TownShapes.Box(slab, out Vector3 least, out Vector3 most);
				float fromBottom = SlabLength * 0.5f - (least.z + most.z) * 0.5f;
				rows[Mathf.Clamp(Mathf.RoundToInt((fromBottom - FirstRow) / RowPitch), 0, SlabRows - 1)].AddRange(slab);
			}
			return(rows);
		}

		/// <summary>
		/// Lays the slabs over a roof
		/// </summary>
		/// <param name="rows">The slabs in rows (see Rows)</param>
		/// <param name="roof">The roof</param>
		/// <returns>The slabs' triangles, in the roof's space</returns>
		internal static List<Vertex> Slabs(List<Vertex>[] rows, Roof roof)
		{
			float angle = Angle(roof);
			float length = Mathf.Sqrt(4f + roof.Rise * roof.Rise);
			if (roof.Form == Form.Ridge)
			{
				List<Vertex> side = Tilt(Lay(rows, length * 0.5f, false), angle, new Vector3(0f, roof.Bottom + roof.Rise * 0.25f, 0.5f));
				side = TownShapes.Clip(side, Vector3.forward, RidgeGap);
				List<Vertex> ridge = new List<Vertex>(side);
				ridge.AddRange(TownShapes.Place(side, Vector3.one, 0f, 180f, Vector3.zero));
				return(ridge);
			}
			List<Vertex> slope = Tilt(Lay(rows, length, true), angle, new Vector3(0f, roof.Bottom + roof.Rise * 0.5f, 0f));
			if (roof.Form == Form.Slope)
			{
				return(slope);
			}
			// The corner runs from -x, -z to +x, +z, with one slope down toward +z and the other, a quarter turn from it, toward +x
			float outward = ((roof.Form == Form.OuterCorner) ? 1f : -1f);
			if (roof.Form == Form.OuterCorner)
			{
				// Its top is a point, with nothing past it for the top row to reach onto
				slope = TownShapes.Clip(slope, Vector3.forward, -1f);
			}
			List<Vertex> corner = TownShapes.Clip(slope, new Vector3(-outward, 0f, outward).normalized, CornerGap);
			corner.AddRange(TownShapes.Place(TownShapes.Clip(slope, new Vector3(outward, 0f, outward).normalized, CornerGap), Vector3.one, 0f, 90f, Vector3.zero));
			return(corner);
		}

		/// <summary>
		/// How steep a roof's slopes are
		/// </summary>
		/// <param name="roof">The roof</param>
		/// <returns>The angle, in degrees</returns>
		private static float Angle(Roof roof)
		{
			return(Mathf.Atan2(roof.Rise, 2f) * Mathf.Rad2Deg);
		}

		/// <summary>
		/// Lays rows of slabs flat along a slope, about as far apart as on the grausten roof, with every other row
		/// staggered as they are there
		/// </summary>
		/// <param name="rows">The slabs in rows (see Rows)</param>
		/// <param name="length">How long the slope is, in meters</param>
		/// <param name="edged">Whether its top row is the short one that ends at the slope's top edge, or runs on past it</param>
		/// <returns>The slabs' triangles, with the slope running along z and its middle at 0</returns>
		internal static List<Vertex> Lay(List<Vertex>[] rows, float length, bool edged)
		{
			int count = RowCount(length);
			float pitch = length / count;
			List<Vertex> laid = new List<Vertex>();
			for (int row = 0; row < count; row++)
			{
				int from = row % (SlabRows - 2);
				float shift = (length - SlabLength) * 0.5f - row * pitch + from * RowPitch;
				if (edged && row == count - 1)
				{
					from = SlabRows - 1;
					shift = (SlabLength - length) * 0.5f;
				}
				laid.AddRange(TownShapes.Place(rows[from], Vector3.one, 0f, 0f, new Vector3(0f, -Sink, shift)));
			}
			return(laid);
		}

		/// <summary>
		/// Works out how many rows of slabs cover a slope
		/// </summary>
		/// <param name="length">How long the slope is, in meters</param>
		/// <returns>How many rows</returns>
		internal static int RowCount(float length)
		{
			return(Mathf.FloorToInt(length / RowPitch + 0.01f));
		}

		/// <summary>
		/// Turns triangles about the x axis and moves them, tipping +z down
		/// </summary>
		/// <param name="triangles">The triangles</param>
		/// <param name="angle">How far +z is tipped down, in degrees</param>
		/// <param name="at">Where their middle goes</param>
		/// <returns>A copy, tipped and moved</returns>
		internal static List<Vertex> Tilt(List<Vertex> triangles, float angle, Vector3 at)
		{
			float cos = Mathf.Cos(angle * Mathf.Deg2Rad);
			float sin = Mathf.Sin(angle * Mathf.Deg2Rad);
			List<Vertex> made = new List<Vertex>(triangles.Count);
			foreach (Vertex vertex in triangles)
			{
				Vertex moved = vertex;
				Vector3 position = vertex.Position;
				Vector3 normal = vertex.Normal;
				moved.Position = new Vector3(position.x, position.y * cos - position.z * sin, position.y * sin + position.z * cos) + at;
				moved.Normal = new Vector3(normal.x, normal.y * cos - normal.z * sin, normal.y * sin + normal.z * cos);
				made.Add(moved);
			}
			return(made);
		}

		/// <summary>
		/// Splits a shingle roof's mesh into its wood, laid with the Dvergr floor's planks, and its shingles
		/// </summary>
		/// <param name="corners">The mesh's corners, in the piece's space</param>
		/// <param name="triangles">Its triangles, three corners each</param>
		/// <param name="plank">Where the plank lies in its texture, or null to keep the wood's own texture coordinates</param>
		/// <param name="roof">The roof, or null for a fragment of one</param>
		/// <param name="wood">Gets the wood's triangles</param>
		/// <param name="shingles">Gets the shingles' triangles</param>
		internal static void Split(Vertex[] corners, IEnumerable<int> triangles, PlankMapping.Area plank, Roof roof, List<Vertex> wood, List<Vertex> shingles)
		{
			List<int> all = new List<int>(triangles);
			Dictionary<int, int> numbers = new Dictionary<int, int>();
			List<Vertex> used = new List<Vertex>();
			List<int> woodTriangles = new List<int>();
			for (int t = 0; t + 2 < all.Count; t += 3)
			{
				bool shingle = (Mathf.Max(corners[all[t]].Uv.x, corners[all[t + 1]].Uv.x, corners[all[t + 2]].Uv.x) <= ShingleU);
				for (int i = 0; i < 3; i++)
				{
					int corner = all[t + i];
					if (shingle)
					{
						shingles.Add(corners[corner]);
						continue;
					}
					if (!numbers.TryGetValue(corner, out int number))
					{
						number = used.Count;
						numbers[corner] = number;
						used.Add(corners[corner]);
					}
					woodTriangles.Add(number);
				}
			}
			if (plank != null && used.Count > 0)
			{
				// Planks are laid along the axes, so a single slope is laid flat first, or its crossbeam's sides would lie between them
				List<Vertex> flat = ((roof != null && roof.Form == Form.Slope) ? Tilt(used, -Angle(roof), Vector3.zero) : used);
				Vector2[] uvs = PlankMapping.Map(flat.ConvertAll(vertex => vertex.Position).ToArray(), flat.ConvertAll(vertex => vertex.Normal).ToArray(), woodTriangles.ToArray(), Vector3.one, plank);
				for (int i = 0; i < used.Count; i++)
				{
					Vertex vertex = used[i];
					vertex.Uv = uvs[i];
					used[i] = vertex;
				}
			}
			List<Vertex> made = woodTriangles.ConvertAll(number => used[number]);
			if (plank == null || roof == null || roof.Form == Form.Slope)
			{
				wood.AddRange(made);
				return;
			}
			List<List<Vertex>> parts = TownShapes.Parts(made);
			int cap = FindCap(parts, roof);
			for (int i = 0; i < parts.Count; i++)
			{
				wood.AddRange((i == cap) ? LayCap(parts[i], plank) : parts[i]);
			}
		}

		/// <summary>
		/// Finds the cap over a ridge or corner - the longest part of the wood that reaches to both sides of it
		/// </summary>
		/// <param name="parts">The parts of the wood</param>
		/// <param name="roof">The roof</param>
		/// <returns>The cap's number among the parts, or -1 when there's none</returns>
		internal static int FindCap(List<List<Vertex>> parts, Roof roof)
		{
			Vector3 across = ((roof.Form == Form.Ridge) ? Vector3.forward : new Vector3(-1f, 0f, 1f).normalized);
			Vector3 along = Vector3.Cross(Vector3.up, across);
			int cap = -1;
			float longest = 0f;
			for (int i = 0; i < parts.Count; i++)
			{
				Reach(parts[i], across, out float least, out float most);
				Reach(parts[i], along, out float start, out float end);
				if (least < -CapReach && most > CapReach && end - start > longest)
				{
					longest = end - start;
					cap = i;
				}
			}
			return(cap);
		}

		/// <summary>
		/// Finds how far triangles reach along a direction
		/// </summary>
		/// <param name="triangles">The triangles</param>
		/// <param name="way">The direction, of length one</param>
		/// <param name="least">Set to the least they reach</param>
		/// <param name="most">Set to the most they reach</param>
		private static void Reach(List<Vertex> triangles, Vector3 way, out float least, out float most)
		{
			least = float.MaxValue;
			most = float.MinValue;
			foreach (Vertex vertex in triangles)
			{
				float at = Vector3.Dot(vertex.Position, way);
				least = Mathf.Min(least, at);
				most = Mathf.Max(most, at);
			}
		}

		/// <summary>
		/// Lays a plank over a ridge's or corner's cap, bent over its crest - its two sides slant between the ways across a
		/// board that PlankMapping lays planks from, so the plank is measured along the sides instead
		/// </summary>
		/// <param name="cap">The cap's triangles</param>
		/// <param name="plank">Where the plank lies in its texture</param>
		/// <returns>A copy with the plank laid</returns>
		internal static List<Vertex> LayCap(List<Vertex> cap, PlankMapping.Area plank)
		{
			Vector3 center = Vector3.zero;
			foreach (Vertex vertex in cap)
			{
				center += vertex.Position / cap.Count;
			}
			Vector3 length = PlankMapping.LongAxis(cap.ConvertAll(vertex => vertex.Position).ToArray(), center);
			Vector3 across = Vector3.Cross(length, Vector3.up).normalized;
			Vector3 up = Vector3.Cross(across, length);
			Reach(cap, length, out float start, out float end);
			Reach(cap, across, out float left, out float right);
			Reach(cap, up, out float bottom, out float top);
			float middle = (left + right) * 0.5f;
			float widest = (right - left) * 0.5f + top - bottom;
			float uScale = Mathf.Min(plank.UPerMeter, (plank.U1 - plank.U0) / Mathf.Max(end - start, 0.001f));
			float vScale = Mathf.Min(plank.VPerMeter, plank.VHalf / Mathf.Max(widest, 0.001f));
			List<Vertex> laid = new List<Vertex>(cap.Count);
			foreach (Vertex vertex in cap)
			{
				Vertex moved = vertex;
				float side = Vector3.Dot(vertex.Position, across) - middle;
				float drop = top - Vector3.Dot(vertex.Position, up);
				if (Mathf.Abs(Vector3.Dot(vertex.Normal.normalized, length)) >= CapSideLean)
				{
					moved.Uv = new Vector2(plank.U0 + (side + (right - left) * 0.5f) * uScale, plank.VMid + (drop - (top - bottom) * 0.5f) * vScale);
				}
				else
				{
					moved.Uv = new Vector2(plank.U0 + (Vector3.Dot(vertex.Position, length) - start) * uScale, plank.VMid + ((side < 0f) ? (side - drop) : (side + drop)) * vScale);
				}
				laid.Add(moved);
			}
			return(laid);
		}
	}
}
