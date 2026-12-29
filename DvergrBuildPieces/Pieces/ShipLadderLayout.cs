using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Where a ship ladder's boards go, and where someone going up or down it is looked for room (see ShipLadder) - the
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
		/// How far under the spot a ladder leads up to someone can stand, and how far over it, and be at the top already, in
		/// meters
		/// </summary>
		private const float TopBelow = 0.5f;
		private const float TopAbove = 1f;

		/// <summary>
		/// How far under the terrain or a swimmer's feet a surface can be found and still count, in meters, as rays and
		/// waves aren't exact
		/// </summary>
		private const float Slack = 0.05f;

		/// <summary>
		/// How far under a ladder's bottom the ground or the water's surface can be to go down to it, in meters
		/// </summary>
		internal const float DropMost = 4f;

		/// <summary>
		/// How much nearer the ladder's bottom a place has to be to be picked over one tried before it, in meters - more
		/// than uneven ground differs between them, and less than a deck is from the water or ground seen through its gaps
		/// </summary>
		private const float NearerBy = 0.5f;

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

		/// <summary>
		/// Checks whether someone is at a ladder's top already, so using it takes them down
		/// </summary>
		/// <param name="over">How far their feet are over the spot the ladder leads up to</param>
		/// <returns>True when they are</returns>
		internal static bool AtTop(float over)
		{
			return(over >= -TopBelow && over <= TopAbove);
		}

		/// <summary>
		/// Lists the places a spot at the ladder's bottom is looked for - all of those across the ladder from whoever is
		/// going down first, which keeps them out from under the deck they're on, then those on their side
		/// </summary>
		/// <param name="side">How far out from the ladder they are, negative behind it</param>
		/// <returns>The places, as StandSpots gives them</returns>
		internal static IEnumerable<Vector2> SpotsAcross(float side)
		{
			foreach (bool across in new[] { true, false })
			{
				foreach (Vector2 at in StandSpots())
				{
					if ((at.y * side < 0f) == across)
					{
						yield return(at);
					}
				}
			}
		}

		/// <summary>
		/// Works out how far down a place by a ladder's bottom is looked for something to stand on - DropMost under the
		/// bottom, or as deep as someone can stand in water within reach. A ladder that ends high over the sea or the ground
		/// never leads to the bottom of either
		/// </summary>
		/// <param name="bottom">The height of the ladder's bottom</param>
		/// <param name="ground">The height of the ground there</param>
		/// <param name="afloat">The height of a swimmer's feet there, or negative infinity with no water within reach</param>
		/// <returns>The lowest height to look at</returns>
		internal static float LookDownTo(float bottom, float ground, float afloat)
		{
			float reach = bottom - DropMost;
			return(float.IsNegativeInfinity(afloat) ? reach : Mathf.Min(reach, Mathf.Max(ground, afloat) - Slack));
		}

		/// <summary>
		/// Lists how high the feet of someone going down a ladder can be at a place by its bottom, the best first - on the
		/// surface nearest the ladder's bottom, or afloat in water too deep to stand in, never under the ground or deeper
		/// than a swimmer floats
		/// </summary>
		/// <param name="surfaces">The heights that can be stood on there</param>
		/// <param name="bottom">The height of the ladder's bottom</param>
		/// <param name="ground">The height of the ground there</param>
		/// <param name="afloat">The height of a swimmer's feet there, or negative infinity with no water</param>
		/// <returns>The heights</returns>
		internal static List<float> BottomFeet(IEnumerable<float> surfaces, float bottom, float ground, float afloat)
		{
			float lowest = Mathf.Max(ground, afloat) - Slack;
			List<float> feet = new List<float>();
			foreach (float surface in surfaces)
			{
				if (surface >= lowest)
				{
					feet.Add(surface);
				}
			}
			if (afloat > ground)
			{
				feet.Add(afloat);
			}
			float nearest = Mathf.Max(bottom, afloat);
			feet.Sort((float a, float b) => Mathf.Abs(a - nearest).CompareTo(Mathf.Abs(b - nearest)));
			return(feet);
		}

		/// <summary>
		/// Works out how far what someone would stand on or float in is from a ladder's bottom. In water, wading or afloat,
		/// that's its surface, which a ladder that ends under it reaches
		/// </summary>
		/// <param name="feet">The height of their feet</param>
		/// <param name="bottom">The height of the ladder's bottom</param>
		/// <param name="water">The height of the water's surface there, or negative infinity with no water</param>
		/// <returns>How far, in meters</returns>
		internal static float OffBottom(float feet, float bottom, float water)
		{
			return(Mathf.Abs(Mathf.Max(feet, water) - Mathf.Max(bottom, water)));
		}

		/// <summary>
		/// Checks whether a place is enough nearer a ladder's bottom to be picked over the best one tried before it, so a
		/// deck at its foot is picked over the sea seen through a gap in the deck
		/// </summary>
		/// <param name="off">How far the place is from the bottom (see OffBottom)</param>
		/// <param name="best">How far the best one is, or positive infinity with none</param>
		/// <returns>True when it is</returns>
		internal static bool IsNearer(float off, float best)
		{
			return(off < best - NearerBy);
		}
	}
}
