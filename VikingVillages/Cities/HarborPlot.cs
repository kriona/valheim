using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A building on a harbor's grid of tiles - its deck covers whole tiles, turned by quarter turns, so the bridges
	/// between buildings line up with every deck (see HarborBridges). A deck with bridges in the middle of sides an even
	/// number of tiles long (see HarborDeck.Centered) stands half a tile along those sides, in the middle of one tile more
	/// than it's long, so its bridges line up too. A tile's low corner is at its spot times HarborDeck.Tile
	/// </summary>
	internal class HarborPlot
	{
		/// <summary>
		/// How far a building's pieces can reach over a tile's edge and still leave room for a bridge there, in meters,
		/// like the Roost's perches do over the edges of its deck
		/// </summary>
		internal const float Overhang = 1.2f;

		/// <summary>
		/// How far apart the under-beams of a tile are from its sides, across them, in meters
		/// </summary>
		private const float BeamInset = 0.9f;

		internal readonly HarborDeck Deck;

		/// <summary>
		/// The spot in the blueprint the building is placed by, in the middle of its deck's top, where that goes in the
		/// harbor, and how it's turned
		/// </summary>
		internal readonly Vector3 Pivot;
		internal readonly Vector3 Spot;
		internal readonly Quaternion Turn;

		/// <summary>
		/// The deck's low tile and how many tiles it covers each way, some only half when it's Centered, once turned
		/// </summary>
		internal readonly Vector2Int Low;
		internal readonly Vector2Int Size;

		/// <summary>
		/// The tiles bridges can't cross - the deck's, those its other pieces reach over and those its boats need
		/// </summary>
		internal readonly HashSet<Vector2Int> Covered = new HashSet<Vector2Int>();

		/// <summary>
		/// The tiles boats can't cross - the deck's and those its other pieces reach over - and the berths of its boats
		/// </summary>
		internal readonly HashSet<Vector2Int> Solid = new HashSet<Vector2Int>();
		internal readonly List<HarborLanes.Berth> Berths = new List<HarborLanes.Berth>();

		/// <summary>
		/// Places a building on the grid
		/// </summary>
		/// <param name="deck">The building's deck</param>
		/// <param name="low">The tile its deck's low corner goes on</param>
		/// <param name="quarters">How many quarter turns clockwise it's turned, seen from above</param>
		/// <param name="berth">Gives how much water a boat a sign names needs, out from the deck by x and along it either
		/// way by y, or null for a text that names none</param>
		internal HarborPlot(HarborDeck deck, Vector2Int low, int quarters, System.Func<string, Vector2?> berth)
		{
			Deck = deck;
			Low = low;
			Vector3 side = new Vector3(deck.Along.z, 0f, deck.Along.x);
			Vector3 extent = deck.High - deck.Low;
			Vector3 inset = deck.Along * (HarborDeck.Tile / 2f) + side * BeamInset;
			Vector2Int tiles = new Vector2Int(Mathf.RoundToInt((extent.x + inset.x * 2f) / HarborDeck.Tile), Mathf.RoundToInt((extent.z + inset.z * 2f) / HarborDeck.Tile));
			Pivot = deck.Low - inset + new Vector3(tiles.x, 0f, tiles.y) * (HarborDeck.Tile / 2f);
			Pivot.y = deck.Top;
			if (deck.Centered)
			{
				Vector3 shifted = HarborDeck.SideOf(deck.Joints[0].Outward);
				tiles += new Vector2Int(Mathf.RoundToInt(shifted.x), Mathf.RoundToInt(shifted.z));
			}
			Size = ((quarters % 2 == 0) ? tiles : new Vector2Int(tiles.y, tiles.x));
			Turn = HarborTryLayout.Turn(Vector3.forward, WayOf(quarters % 4));
			Spot = new Vector3(low.x + Size.x / 2f, 0f, low.y + Size.y / 2f) * HarborDeck.Tile;
			for (int x = 0; x < Size.x; x++)
			{
				for (int z = 0; z < Size.y; z++)
				{
					Solid.Add(low + new Vector2Int(x, z));
				}
			}
			List<VillageBlueprints.Part> signs = deck.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == HarborDeck.SignPrefab && berth(part.Text) != null);
			foreach (VillageBlueprints.Part part in deck.Parts)
			{
				if (!signs.Contains(part))
				{
					Cover(At(part.Position), Vector3.zero, Solid);
				}
			}
			Covered.UnionWith(Solid);
			foreach (VillageBlueprints.Part part in signs)
			{
				Vector2? room = berth(part.Text);
				Vector3 way = HarborDeck.Cardinal(part.Rotation * Vector3.forward);
				Vector3 outward = Turn * way;
				Vector3 along = new Vector3(Mathf.Abs(outward.z), 0f, Mathf.Abs(outward.x));
				float edge = HarborDeck.Edge(deck.Parts, way, deck.Top) - Vector3.Dot(part.Position, way);
				Vector3 half = new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z)) * (room.Value.x / 2f) + along * room.Value.y;
				Cover(At(part.Position) + outward * (edge + room.Value.x / 2f), half + new Vector3(Overhang, 0f, Overhang), Covered);
				Berths.Add(HarborLanes.BerthAt(part.Text, At(part.Position) + outward * edge, outward, room.Value, Overhang));
			}
		}

		/// <summary>
		/// Places a building beside those already placed, turned so that every boat has a way out to open water (see
		/// HarborLanes) - the way asked for when that leaves them one, or the first quarter turn on from it that does
		/// </summary>
		/// <param name="placed">The buildings already placed</param>
		/// <param name="deck">The building's deck</param>
		/// <param name="low">The tile its deck's low corner goes on</param>
		/// <param name="quarters">How many quarter turns clockwise it's turned if it can be, seen from above</param>
		/// <param name="berth">Gives how much water a boat a sign names needs, as the constructor takes it</param>
		/// <returns>The building, turned the way asked for when a boat is shut in whichever way it's turned</returns>
		internal static HarborPlot Beside(List<HarborPlot> placed, HarborDeck deck, Vector2Int low, int quarters, System.Func<string, Vector2?> berth)
		{
			HarborPlot asked = null;
			for (int i = 0; i < 4; i++)
			{
				HarborPlot plot = new HarborPlot(deck, low, (quarters + i) % 4, berth);
				asked = asked ?? plot;
				if (!placed.Exists((HarborPlot other) => other.Solid.Overlaps(plot.Solid)) && HarborLanes.For(new List<HarborPlot>(placed) { plot }).ShutIn().Count == 0)
				{
					return(plot);
				}
			}
			return(asked);
		}

		/// <summary>
		/// Plans the bridges that join buildings, leaving their boats a way out
		/// </summary>
		/// <param name="plots">The buildings, the first the one the rest are reached from</param>
		/// <returns>The bridges</returns>
		internal static HarborBridges Bridges(List<HarborPlot> plots)
		{
			List<HarborBridges.Door> doors = new List<HarborBridges.Door>();
			HashSet<Vector2Int> covered = new HashSet<Vector2Int>();
			for (int i = 0; i < plots.Count; i++)
			{
				doors.AddRange(plots[i].Doors(i));
				covered.UnionWith(plots[i].Covered);
			}
			return(HarborBridges.Plan(plots.Count, doors, covered.Contains, HarborLanes.For(plots)));
		}

		/// <summary>
		/// Works out where a spot in the blueprint goes in the harbor
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>Where it goes, heights counting from the deck's top</returns>
		internal Vector3 At(Vector3 spot)
		{
			return(Spot + Turn * (spot - Pivot));
		}

		/// <summary>
		/// Lists where bridges can join the building - the places it marks, or the middle of each side when it marks none,
		/// leaving out those with something of its own in the way, like a boat or stairs
		/// </summary>
		/// <param name="building">The building's number</param>
		/// <returns>The places</returns>
		internal List<HarborBridges.Door> Doors(int building)
		{
			List<HarborBridges.Door> doors = new List<HarborBridges.Door>();
			foreach (HarborDeck.Joint joint in Deck.Connections)
			{
				Vector3 outward = Turn * joint.Outward;
				Vector2Int tile = TileAt(At(joint.Spot) + outward * (HarborDeck.Tile / 2f));
				if (!Covered.Contains(tile))
				{
					doors.Add(new HarborBridges.Door { Building = building, Tile = tile, Way = System.Array.IndexOf(HarborBridges.Ways, new Vector2Int(Mathf.RoundToInt(outward.x), Mathf.RoundToInt(outward.z))) });
				}
			}
			return(doors);
		}

		/// <summary>
		/// Finds the tile a spot in the harbor is on
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The tile</returns>
		internal static Vector2Int TileAt(Vector3 spot)
		{
			return(new Vector2Int(Mathf.FloorToInt(spot.x / HarborDeck.Tile), Mathf.FloorToInt(spot.z / HarborDeck.Tile)));
		}

		/// <summary>
		/// Gives the level way of one of HarborBridges' ways
		/// </summary>
		/// <param name="way">The way's number</param>
		/// <returns>The way, 1 long</returns>
		internal static Vector3 WayOf(int way)
		{
			return(new Vector3(HarborBridges.Ways[way].x, 0f, HarborBridges.Ways[way].y));
		}

		/// <summary>
		/// Notes the tiles that something reaches farther than Overhang into
		/// </summary>
		/// <param name="middle">Its middle in the harbor</param>
		/// <param name="half">How far it reaches from there each way</param>
		/// <param name="tiles">The tiles, added to</param>
		private static void Cover(Vector3 middle, Vector3 half, HashSet<Vector2Int> tiles)
		{
			Vector2Int from = TileAt(middle - half);
			Vector2Int to = TileAt(middle + half);
			for (int x = from.x; x <= to.x; x++)
			{
				for (int z = from.y; z <= to.y; z++)
				{
					Vector3 center = new Vector3(x + 0.5f, 0f, z + 0.5f) * HarborDeck.Tile;
					float inside = HarborDeck.Tile / 2f - Overhang;
					if (Mathf.Abs(middle.x - center.x) - half.x < inside && Mathf.Abs(middle.z - center.z) - half.z < inside)
					{
						tiles.Add(new Vector2Int(x, z));
					}
				}
			}
		}
	}
}
