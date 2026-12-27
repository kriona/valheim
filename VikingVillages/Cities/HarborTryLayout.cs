using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays out two harbor buildings joined by a bridge, for the vv_tryharbor command - the bridge's tiles and both
	/// buildings' decks on one grid, so the beams under their planks meet end to end and hold each other up
	/// </summary>
	/// <remarks>
	/// A deck is made of tiles 6 meters on a side, each with 2 beams under its planks (see Dvergr_Path_3), which run along
	/// the bridge. Heights count from the decks' tops, with x along the bridge
	/// </remarks>
	internal class HarborTryLayout
	{
		/// <summary>
		/// How long a tile is, how many tiles the bridge has, and which of a deck's rows of tiles it joins, counted from
		/// its low z - the middle of 3, clear of the poles at the corners
		/// </summary>
		internal const float Tile = 6f;
		internal const int BridgeTiles = 3;
		internal const int BridgeRow = 1;

		/// <summary>
		/// How far a deck's top stands over the middles of the beams under its planks, how near the lowest of the large
		/// beams another's height has to be to be one of those, and half a large beam's length and thickness, in meters
		/// </summary>
		private const float TopOverBeams = 1.2f;
		private const float SameHeight = 0.2f;
		private const float HalfBeam = 3f;
		private const float HalfThick = 0.4f;

		/// <summary>
		/// The marble pillar's prefab, and how far below its middle it ends, in meters
		/// </summary>
		private const string PillarPrefab = "blackmarble_column_3";
		private const float HalfPillar = 4f;

		private const string SignPrefab = "sign";

		/// <summary>
		/// A boat to moor - the boat its sign names, where its sign stood moved out to the deck's edge, the way out from
		/// the deck there, and which way along the edge its bow points
		/// </summary>
		internal struct Berth
		{
			public string Boat;
			public Vector3 Edge;
			public Vector3 Outward;
			public Vector3 Bow;
		}

		/// <summary>
		/// The pieces to build, the boats' signs and their poles left out
		/// </summary>
		public readonly List<VillageBlueprints.Part> Parts = new List<VillageBlueprints.Part>();

		/// <summary>
		/// The middle of each marble pillar's foot
		/// </summary>
		public readonly List<Vector3> Feet = new List<Vector3>();

		public readonly List<Berth> Berths = new List<Berth>();

		/// <summary>
		/// The corners of the box the middles of the pieces lie in
		/// </summary>
		public Vector3 Min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		public Vector3 Max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

		/// <summary>
		/// Lays out two buildings with the bridge between them
		/// </summary>
		/// <param name="first">The pieces of the building at the bridge's low x, as its blueprint has them</param>
		/// <param name="second">The pieces of the one at its high x</param>
		/// <param name="tile">The pieces of a tile of the bridge</param>
		/// <param name="isBoat">Whether a sign's text names a boat</param>
		/// <returns>The layout, or null when a blueprint has none of the large beams that hold a deck up</returns>
		internal static HarborTryLayout Make(List<VillageBlueprints.Part> first, List<VillageBlueprints.Part> second, List<VillageBlueprints.Part> tile, System.Func<string, bool> isBoat)
		{
			if (!FindBeams(first, out Vector3 firstLow, out Vector3 firstHigh) || !FindBeams(second, out Vector3 secondLow, out Vector3 _) || !FindBeams(tile, out Vector3 tileLow, out Vector3 _))
			{
				return(null);
			}
			HarborTryLayout layout = new HarborTryLayout();
			float end = firstHigh.x - firstLow.x;
			List<VillageBlueprints.Part> firstPlaced = layout.Add(first, firstLow, Vector3.zero);
			for (int i = 1; i <= BridgeTiles; i++)
			{
				layout.Add(tile, tileLow, new Vector3(end + i * Tile, 0f, BridgeRow * Tile));
			}
			List<VillageBlueprints.Part> secondPlaced = layout.Add(second, secondLow, new Vector3(end + (BridgeTiles + 1) * Tile, 0f, 0f));
			layout.TakeSigns(firstPlaced, isBoat);
			layout.TakeSigns(secondPlaced, isBoat);
			return(layout);
		}

		/// <summary>
		/// Checks whether a piece is one of the Dvergr's large beams, the game's or Dvergr Build Pieces' copy
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		private static bool IsLargeBeam(VillageBlueprints.Part part)
		{
			return(part.Prefab == "dvergrprops_wood_beam" || part.Prefab == "DvergrWoodBeamLarge");
		}

		/// <summary>
		/// Finds the beams under a deck's planks, the lowest of its large beams
		/// </summary>
		/// <param name="parts">The blueprint's pieces</param>
		/// <param name="low">Set to the lowest x, y and z of the beams' middles</param>
		/// <param name="high">Set to the highest</param>
		/// <returns>False when it has no large beams</returns>
		internal static bool FindBeams(List<VillageBlueprints.Part> parts, out Vector3 low, out Vector3 high)
		{
			low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
			high = new Vector3(float.MinValue, float.MinValue, float.MinValue);
			List<VillageBlueprints.Part> beams = parts.FindAll(IsLargeBeam);
			if (beams.Count == 0)
			{
				return(false);
			}
			float lowest = float.MaxValue;
			foreach (VillageBlueprints.Part beam in beams)
			{
				lowest = Mathf.Min(lowest, beam.Position.y);
			}
			foreach (VillageBlueprints.Part beam in beams)
			{
				if (beam.Position.y <= lowest + SameHeight)
				{
					low = Vector3.Min(low, beam.Position);
					high = Vector3.Max(high, beam.Position);
				}
			}
			return(true);
		}

		/// <summary>
		/// Adds a blueprint's pieces, its first beam moved to a spot and its deck's top to 0
		/// </summary>
		/// <param name="parts">The blueprint's pieces</param>
		/// <param name="beams">The lowest x, y and z of the beams under its planks</param>
		/// <param name="spot">Where its first beam goes</param>
		/// <returns>The pieces added</returns>
		private List<VillageBlueprints.Part> Add(List<VillageBlueprints.Part> parts, Vector3 beams, Vector3 spot)
		{
			Vector3 move = spot - beams - Vector3.up * TopOverBeams;
			List<VillageBlueprints.Part> added = new List<VillageBlueprints.Part>();
			foreach (VillageBlueprints.Part part in parts)
			{
				Vector3 position = part.Position + move;
				added.Add(new VillageBlueprints.Part { Prefab = part.Prefab, Position = position, Rotation = part.Rotation, Text = part.Text });
				Min = Vector3.Min(Min, position);
				Max = Vector3.Max(Max, position);
				if (part.Prefab == PillarPrefab)
				{
					Feet.Add(position - Vector3.up * HalfPillar);
				}
			}
			Parts.AddRange(added);
			return(added);
		}

		/// <summary>
		/// Takes the signs that name boats and the poles they stand on out of a building, each sign leaving a berth at the
		/// edge of the deck it faces out from, the boat's bow pointing away from the middle of the layout
		/// </summary>
		/// <param name="building">The building's pieces, already added</param>
		/// <param name="isBoat">Whether a sign's text names a boat</param>
		private void TakeSigns(List<VillageBlueprints.Part> building, System.Func<string, bool> isBoat)
		{
			Vector3 middle = (Min + Max) / 2f;
			HashSet<VillageBlueprints.Part> markers = new HashSet<VillageBlueprints.Part>();
			foreach (VillageBlueprints.Part sign in building)
			{
				if (sign.Prefab != SignPrefab || !isBoat(sign.Text))
				{
					continue;
				}
				markers.Add(sign);
				CityPlan.PoleUnder(building, sign, markers);
				Vector3 outward = sign.Rotation * Vector3.forward;
				outward.y = 0f;
				outward = outward.normalized;
				float edge = float.MinValue;
				foreach (VillageBlueprints.Part beam in building)
				{
					if (IsLargeBeam(beam) && beam.Position.y < 0f)
					{
						float along = Mathf.Abs(Vector3.Dot(beam.Rotation * Vector3.right, outward));
						edge = Mathf.Max(edge, Vector3.Dot(beam.Position, outward) + Mathf.Lerp(HalfThick, HalfBeam, along));
					}
				}
				Vector3 spot = sign.Position + outward * (edge - Vector3.Dot(sign.Position, outward));
				spot.y = 0f;
				Vector3 bow = Vector3.Cross(Vector3.up, outward);
				if (Vector3.Dot(bow, spot - middle) < 0f)
				{
					bow = -bow;
				}
				Berths.Add(new Berth { Boat = sign.Text, Edge = spot, Outward = outward, Bow = bow });
			}
			Parts.RemoveAll(markers.Contains);
		}
	}
}
