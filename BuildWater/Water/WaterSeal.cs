using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// Finds which parts of a water piece are held in - closed on every side and underneath by other water, the ground,
	/// or anything solid, like a wall or a floor - so the parts that aren't are left out, and the piece drains when no
	/// part is
	/// </summary>
	/// <remarks>
	/// The piece is cut into cells (see WaterGrid). A cell whose middle is inside something solid is blocked, and two
	/// cells beside each other join up unless something solid lies between them, so a wall across the piece splits it
	/// into parts. A part is held in when every point on the piece's sides along its cells, in rows, and under each of
	/// its cells is closed - in other water, under the ground, or inside a solid collider, or when a line from the
	/// cell's middle out through the point meets a solid collider within Reach, which finds thin walls, and colliders
	/// whose inside a point can't be found in, like a mesh's. A part that meets a blocked cell or another part is closed
	/// there by what blocks or splits them
	/// </remarks>
	internal static class WaterSeal
	{
		/// <summary>
		/// The rows' heights on the piece's sides, as shares of its height, and the height the cells are split at
		/// </summary>
		private static readonly float[] Rows = { 0.15f, 0.5f, 0.85f };
		private const float Middle = 0.5f;

		/// <summary>
		/// How far outside the piece a point is looked at, the radius of what's looked for there, and how far past the
		/// piece a line out from a cell's middle reaches, all in meters
		/// </summary>
		private const float Probe = 0.05f;
		private const float ProbeRadius = 0.03f;
		private const float Reach = 0.3f;

		/// <summary>
		/// The layers of what holds water in
		/// </summary>
		private static int solidMask;

		/// <summary>
		/// Finds which parts of a piece are held in
		/// </summary>
		/// <param name="block">The piece</param>
		/// <param name="removed">Set to whether each of its cells (see WaterGrid) is left out, or null when none is</param>
		/// <param name="opening">Set to the first opening found, on the piece's side or bottom, in world space</param>
		/// <param name="outward">Set to the way out of the piece there</param>
		/// <returns>True when some part of it is held in, or every cell is blocked, and false when it drains</returns>
		public static bool Sealed(WaterBlock block, out bool[] removed, out Vector3 opening, out Vector3 outward)
		{
			if (solidMask == 0)
			{
				solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			opening = Vector3.zero;
			outward = Vector3.zero;
			Transform transform = block.transform;
			WaterGrid grid = WaterGrid.For(block.Shape);
			float middle = Middle * WaterShapes.Height;
			bool[] blocked = new bool[grid.Count];
			for (int i = 0; i < grid.Count; i++)
			{
				Vector3 center = transform.TransformPoint(new Vector3(grid.Centers[i].x, middle, grid.Centers[i].y));
				blocked[i] = Solid(center);
			}
			bool[] open = new bool[grid.Links.Count];
			for (int i = 0; i < grid.Links.Count; i++)
			{
				Vector2Int link = grid.Links[i];
				if (blocked[link.x] || blocked[link.y])
				{
					continue;
				}
				Vector3 from = transform.TransformPoint(new Vector3(grid.Centers[link.x].x, middle, grid.Centers[link.x].y));
				Vector3 to = transform.TransformPoint(new Vector3(grid.Centers[link.y].x, middle, grid.Centers[link.y].y));
				open[i] = !Between(from, to);
			}
			int[] group = grid.Group(blocked, open, out int groups);
			bool[] leaks = new bool[groups];
			for (int i = 0; i < grid.Edges.Count; i++)
			{
				int cell = grid.EdgeCells[i];
				if (group[cell] < 0 || leaks[group[cell]])
				{
					continue;
				}
				EdgeSample edge = grid.Edges[i];
				Vector3 side = transform.TransformDirection(new Vector3(edge.Normal.x, 0f, edge.Normal.y));
				foreach (float row in Rows)
				{
					float height = row * WaterShapes.Height;
					Vector3 face = transform.TransformPoint(new Vector3(edge.Point.x, height, edge.Point.y));
					Vector3 from = transform.TransformPoint(new Vector3(grid.Centers[cell].x, height, grid.Centers[cell].y));
					if (!Closed(block, face, side, from))
					{
						leaks[group[cell]] = true;
						if (outward == Vector3.zero)
						{
							opening = face;
							outward = side;
						}
						break;
					}
				}
			}
			Vector3 down = -transform.up;
			for (int i = 0; i < grid.Count; i++)
			{
				if (group[i] < 0 || leaks[group[i]])
				{
					continue;
				}
				Vector3 face = transform.TransformPoint(new Vector3(grid.Centers[i].x, 0f, grid.Centers[i].y));
				Vector3 from = transform.TransformPoint(new Vector3(grid.Centers[i].x, middle, grid.Centers[i].y));
				if (!Closed(block, face, down, from))
				{
					leaks[group[i]] = true;
					if (outward == Vector3.zero)
					{
						opening = face;
						outward = down;
					}
				}
			}
			return(Decide(group, leaks, out removed));
		}

		/// <summary>
		/// Works out which cells are left out once each part is known to leak or not - the cells of every part that
		/// leaks, while any part holds
		/// </summary>
		/// <param name="group">Each cell's part, or -1 for a blocked cell</param>
		/// <param name="leaks">Whether each part leaks</param>
		/// <param name="removed">Set to whether each cell is left out, or null when none is or the piece drains</param>
		/// <returns>True when some part holds, or there's no part, every cell being blocked - false when the piece
		/// drains</returns>
		internal static bool Decide(int[] group, bool[] leaks, out bool[] removed)
		{
			removed = null;
			bool holds = (leaks.Length == 0);
			bool leaking = false;
			foreach (bool leak in leaks)
			{
				holds = (holds || !leak);
				leaking = (leaking || leak);
			}
			if (!holds)
			{
				return(false);
			}
			if (leaking)
			{
				removed = new bool[group.Length];
				for (int i = 0; i < group.Length; i++)
				{
					removed[i] = (group[i] >= 0 && leaks[group[i]]);
				}
			}
			return(true);
		}

		/// <summary>
		/// Whether a point is inside something solid or under the ground
		/// </summary>
		/// <param name="point">The point, in world space</param>
		/// <returns>True when it is</returns>
		private static bool Solid(Vector3 point)
		{
			if (Heightmap.GetHeight(point, out float ground) && point.y < ground)
			{
				return(true);
			}
			return(Physics.CheckSphere(point, ProbeRadius, solidMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Whether something solid lies between two points
		/// </summary>
		/// <param name="from">The first point, in world space</param>
		/// <param name="to">The second point</param>
		/// <returns>True when it does</returns>
		private static bool Between(Vector3 from, Vector3 to)
		{
			Vector3 line = to - from;
			float length = line.magnitude;
			return(Physics.Raycast(from, line / length, length, solidMask, QueryTriggerInteraction.Ignore) || Physics.Raycast(to, -line / length, length, solidMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Whether a point on a piece's side or bottom is closed - by other water, the ground, or something solid
		/// </summary>
		/// <param name="block">The piece</param>
		/// <param name="face">The point, on the piece's side or bottom, in world space</param>
		/// <param name="outward">The way out of the piece there</param>
		/// <param name="from">The middle of the cell the point belongs to, at the point's height or above it</param>
		/// <returns>True when it's closed</returns>
		private static bool Closed(WaterBlock block, Vector3 face, Vector3 outward, Vector3 from)
		{
			Vector3 outside = face + (outward * Probe);
			if (WaterBlock.FindAt(outside, block) != null)
			{
				return(true);
			}
			if (Solid(outside))
			{
				return(true);
			}
			float distance = Mathf.Max(0f, Vector3.Dot(face - from, outward)) + Reach;
			return(Physics.Raycast(from, outward, distance, solidMask, QueryTriggerInteraction.Ignore));
		}
	}
}
