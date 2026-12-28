using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Where a ship ladder's boards go, and where someone using it is looked for room to stand (see ShipLadder) - the
	/// Drakkar's ladder made upright and twice as long, so it reaches from a deck 2 meters over the water to 2 meters
	/// under it. Places are from the middle of the ladder, in meters, with x across it, y up it and z through it
	/// </summary>
	internal static class ShipLadderLayout
	{
		/// <summary>
		/// Half the ladder's height and width, and half its depth, which is its rails'
		/// </summary>
		internal const float HalfHeight = 2f;
		internal const float HalfWidth = 0.36f;
		internal const float HalfDepth = 0.085f;

		/// <summary>
		/// How wide a rail is, how thick a rung is, and how far apart the rungs are
		/// </summary>
		private const float RailWidth = 0.065f;
		private const float RungThickness = 0.11f;
		private const float RungStep = 0.5f;

		/// <summary>
		/// How far out from the ladder, and how far to either side of its middle, a spot to stand is looked for, nearest
		/// first
		/// </summary>
		private static readonly float[] Outs = { 0.6f, 0.9f, 1.2f, 1.6f, 2f };
		private static readonly float[] Sides = { 0f, 0.6f, -0.6f, 1.2f, -1.2f };

		/// <summary>
		/// How far another ladder can be to the side of one and in front of or behind it and still carry it on, how far
		/// apart their ends can be, and how much higher it has to reach, in meters - enough for ladders joined at either
		/// face's snap points
		/// </summary>
		private const float ChainAside = 0.2f;
		private const float ChainThrough = 0.25f;
		private const float ChainGap = 0.25f;
		private const float ChainRise = 0.5f;

		/// <summary>
		/// A board of the ladder
		/// </summary>
		internal struct Board
		{
			public Vector3 Center;
			public Vector3 Size;
		}

		/// <summary>
		/// Lists the ladder's boards - each rail in an upper and a lower half, no longer than a plank, and the rungs
		/// between them
		/// </summary>
		/// <returns>The boards</returns>
		internal static List<Board> Boards()
		{
			List<Board> boards = new List<Board>();
			float railX = HalfWidth - RailWidth / 2f;
			for (int side = -1; side <= 1; side += 2)
			{
				for (int half = -1; half <= 1; half += 2)
				{
					boards.Add(new Board { Center = new Vector3(side * railX, half * HalfHeight / 2f, 0f), Size = new Vector3(RailWidth, HalfHeight, HalfDepth * 2f) });
				}
			}
			int rungs = Mathf.RoundToInt(HalfHeight * 2f / RungStep);
			for (int i = 0; i < rungs; i++)
			{
				float y = HalfHeight - RungStep * (i + 0.5f);
				boards.Add(new Board { Center = new Vector3(0f, y, 0f), Size = new Vector3((HalfWidth - RailWidth) * 2f, RungThickness, RungThickness) });
			}
			return(boards);
		}

		/// <summary>
		/// Lists a board's corners, three for each triangle, with each side's own normal
		/// </summary>
		/// <param name="board">The board</param>
		/// <param name="positions">Gets the corners</param>
		/// <param name="normals">Gets their normals</param>
		internal static void Triangles(Board board, List<Vector3> positions, List<Vector3> normals)
		{
			foreach (Vector3 facing in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
			{
				Vector3 up = ((facing.y != 0f) ? Vector3.forward : Vector3.up);
				Vector3 across = Vector3.Cross(facing, up);
				Vector3[] corners = { facing - across - up, facing - across + up, facing + across + up, facing + across - up };
				foreach (int corner in new[] { 0, 1, 2, 0, 2, 3 })
				{
					positions.Add(board.Center + Vector3.Scale(corners[corner], board.Size) / 2f);
					normals.Add(facing);
				}
			}
		}

		/// <summary>
		/// Checks whether another ladder carries this one on upward - right above it, or overlapping it and reaching higher
		/// </summary>
		/// <param name="offset">Where the other's middle is from this one's, x across it, y up it and z through it</param>
		/// <returns>True when it does</returns>
		internal static bool CarriesOn(Vector3 offset)
		{
			return(Mathf.Abs(offset.x) <= ChainAside && Mathf.Abs(offset.z) <= ChainThrough && offset.y >= ChainRise && offset.y <= HalfHeight * 2f + ChainGap);
		}

		/// <summary>
		/// Lists the places a spot to stand is looked for, on both faces of the ladder since either can be the deck's
		/// </summary>
		/// <returns>The places, x across the ladder and y out from it, nearest first</returns>
		internal static IEnumerable<Vector2> StandSpots()
		{
			foreach (float away in Outs)
			{
				foreach (float side in Sides)
				{
					yield return(new Vector2(side, away));
					yield return(new Vector2(side, -away));
				}
			}
		}
	}
}
