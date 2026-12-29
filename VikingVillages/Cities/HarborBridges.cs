using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Plans the bridges between a harbor's buildings on its grid of tiles (see HarborDeck.Tile) - first joining every
	/// building to the rest the shortest way, then adding ways around, so that losing any one tile leaves every building
	/// reached where there's room for it. No bridge shuts a moored boat in, even when that leaves a building with one way
	/// or none (see HarborLanes). A crossroads, which stands on marble pillars, goes only where each bridge joining it is
	/// LeastToCrossroads tiles or longer, or where the bridges would break without it
	/// </summary>
	internal class HarborBridges
	{
		/// <summary>
		/// The fewest tiles each bridge joining a crossroads has, unless it's there to hold them up, as pillars look out
		/// of place on shorter ones
		/// </summary>
		internal const int LeastToCrossroads = 2;

		/// <summary>
		/// The most tiles a bridge runs on without a crossroads - with one more, it can have one with LeastToCrossroads
		/// tiles on each side
		/// </summary>
		internal const int MostSpan = LeastToCrossroads * 2;

		/// <summary>
		/// How many tiles from a deck or a crossroads, along the bridges, the game's support rules hold a tile up, even from
		/// the middle of a Base_3x3's side, the farthest from its posts
		/// </summary>
		internal const int Reach = 3;

		/// <summary>
		/// The ways out of a tile, each opposite the one two after it
		/// </summary>
		internal static readonly Vector2Int[] Ways = { new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0) };

		/// <summary>
		/// What a new tile costs, what a turn or a new junction does on top, which keeps bridges from turning and meeting
		/// more than they need to, and what each deck or bridge right beside a tile does, which keeps bridges from running
		/// along them
		/// </summary>
		private const int TileCost = 2;
		private const int TurnCost = 3;
		private const int BesideCost = 1;

		/// <summary>
		/// How far past the buildings' doors bridges can go, in tiles
		/// </summary>
		private const int Margin = 4;

		/// <summary>
		/// A place a bridge can join a building - the building's number, the tile outside its deck there and the way out
		/// to it, by its number in Ways
		/// </summary>
		internal struct Door
		{
			public int Building;
			public Vector2Int Tile;
			public int Way;
		}

		/// <summary>
		/// A tile of the bridges - where it is, the ways it's joined to the next tile or a deck, whether it's a crossroads
		/// and the way it's laid, by its number in Ways
		/// </summary>
		internal class Tile
		{
			public Vector2Int Spot;
			public readonly bool[] Joined = new bool[4];
			public readonly List<int> Buildings = new List<int>();
			public bool Post;
			public int Way;

			/// <summary>
			/// Whether a bridge runs on through it, joined on two opposite sides and no other
			/// </summary>
			internal bool RunsOn => (Joined[0] == Joined[2] && Joined[1] == Joined[3] && Joined[0] != Joined[1]);
		}

		/// <summary>
		/// A tile the search for a way reached, coming along a way
		/// </summary>
		private struct Reached : IEquatable<Reached>
		{
			public Vector2Int Spot;
			public int Way;

			/// <summary>
			/// Checks whether it's the same tile reached the same way
			/// </summary>
			/// <param name="other">The other</param>
			/// <returns>True when it is</returns>
			public bool Equals(Reached other)
			{
				return(Spot == other.Spot && Way == other.Way);
			}

			/// <summary>
			/// Gives a number to look it up by
			/// </summary>
			/// <returns>The number</returns>
			public override int GetHashCode()
			{
				return((Spot.x * 4096 + Spot.y) * 4 + Way);
			}
		}

		/// <summary>
		/// A way found between two parts of the harbor - what it costs, its new tiles in order, and what its first and last
		/// join to: a building, by its number, or a tile already there
		/// </summary>
		private class Route
		{
			public int Cost;
			public readonly List<Vector2Int> Tiles = new List<Vector2Int>();
			public int FromBuilding = -1;
			public int ToBuilding = -1;
			public Vector2Int FromTile;
			public Vector2Int ToTile;
		}

		/// <summary>
		/// No lost tiles
		/// </summary>
		private static readonly HashSet<Vector2Int> None = new HashSet<Vector2Int>();

		private readonly int buildings;
		private readonly List<Door> doors;
		private readonly Predicate<Vector2Int> blocked;

		/// <summary>
		/// The moored boats' lanes, or null with no boats, and the tiles left free for them in the search under way
		/// </summary>
		private readonly HarborLanes lanes;
		private HashSet<Vector2Int> free = None;
		private readonly Dictionary<Vector2Int, Tile> tiles = new Dictionary<Vector2Int, Tile>();
		private Vector2Int low = new Vector2Int(int.MaxValue, int.MaxValue);
		private Vector2Int high = new Vector2Int(int.MinValue, int.MinValue);

		/// <summary>
		/// The tiles, in the order they were laid
		/// </summary>
		internal readonly List<Tile> Tiles = new List<Tile>();

		/// <summary>
		/// The buildings no bridge could reach from the first one
		/// </summary>
		internal readonly List<int> Unreached = new List<int>();

		/// <summary>
		/// Notes the buildings the bridges join
		/// </summary>
		/// <param name="buildings">How many there are</param>
		/// <param name="doors">Where bridges can join them</param>
		/// <param name="blocked">Whether a tile can't have a bridge, like one under a building or at a berth</param>
		/// <param name="lanes">The moored boats' lanes, or null</param>
		private HarborBridges(int buildings, List<Door> doors, Predicate<Vector2Int> blocked, HarborLanes lanes)
		{
			this.lanes = lanes;
			this.buildings = buildings;
			this.doors = doors;
			this.blocked = blocked;
			foreach (Door door in doors)
			{
				low = Vector2Int.Min(low, door.Tile);
				high = Vector2Int.Max(high, door.Tile);
			}
			low -= new Vector2Int(Margin, Margin);
			high += new Vector2Int(Margin, Margin);
		}

		/// <summary>
		/// Plans the bridges
		/// </summary>
		/// <param name="buildings">How many buildings there are, the first the one the rest are reached from</param>
		/// <param name="doors">Where bridges can join them</param>
		/// <param name="blocked">Whether a tile can't have a bridge, like one under a building or at a berth</param>
		/// <param name="lanes">The lanes of the boats moored at them, kept open, or null when there are none</param>
		/// <returns>The bridges</returns>
		internal static HarborBridges Plan(int buildings, List<Door> doors, Predicate<Vector2Int> blocked, HarborLanes lanes = null)
		{
			HarborBridges bridges = new HarborBridges(buildings, doors, blocked, lanes);
			bridges.JoinAll();
			bridges.AddWaysAround();
			bridges.AddPosts();
			return(bridges);
		}

		/// <summary>
		/// Lists the buildings cut off from the first when a tile is lost
		/// </summary>
		/// <param name="lost">The tile</param>
		/// <returns>The buildings' numbers, those never reached left out</returns>
		internal List<int> CutOffWithout(Vector2Int lost)
		{
			Parts(new HashSet<Vector2Int> { lost }, out int[] parts, out _);
			return(CutOff(parts));
		}

		/// <summary>
		/// Joins the buildings to the first one, the cheapest to reach first
		/// </summary>
		private void JoinAll()
		{
			for (int i = 1; i < buildings; i++)
			{
				Parts(None, out int[] parts, out Dictionary<Vector2Int, int> partOf);
				Route route = FindOpen(parts, partOf, parts[0], None);
				if (route == null)
				{
					break;
				}
				Lay(route);
			}
			Parts(None, out int[] ends, out _);
			for (int i = 1; i < buildings; i++)
			{
				if (ends[i] != ends[0])
				{
					Unreached.Add(i);
				}
			}
		}

		/// <summary>
		/// Adds ways around the tiles whose loss would cut buildings off, where there's room - around all those that cut
		/// off the same buildings at once, or else around the first of them. When one of them has no way around it, like
		/// the one at a building's only door, the others get none either, since a second bridge that ends at the same tile
		/// is no second way
		/// </summary>
		private void AddWaysAround()
		{
			// The buildings cut off with no way around, as their groups written out
			HashSet<string> hopeless = new HashSet<string>();
			bool added = true;
			while (added)
			{
				added = false;
				Dictionary<string, List<Vector2Int>> cuts = new Dictionary<string, List<Vector2Int>>();
				foreach (Tile tile in Tiles)
				{
					Parts(new HashSet<Vector2Int> { tile.Spot }, out int[] parts, out _);
					string cut = string.Join(" ", parts);
					if (CutOff(parts).Count == 0 || hopeless.Contains(cut))
					{
						continue;
					}
					if (!cuts.TryGetValue(cut, out List<Vector2Int> same))
					{
						same = new List<Vector2Int>();
						cuts[cut] = same;
					}
					same.Add(tile.Spot);
				}
				foreach (KeyValuePair<string, List<Vector2Int>> cut in cuts)
				{
					Route first = Around(cut.Value);
					for (int i = 0; first == null && i < cut.Value.Count; i++)
					{
						if (Around(new List<Vector2Int> { cut.Value[i] }) == null)
						{
							hopeless.Add(cut.Key);
							break;
						}
					}
					if (first == null && !hopeless.Contains(cut.Key))
					{
						first = Around(new List<Vector2Int> { cut.Value[0] });
					}
					// Each way added changes what's cut off, so the rest are looked for again
					if (!hopeless.Contains(cut.Key))
					{
						Lay(first);
						added = true;
						break;
					}
				}
			}
		}

		/// <summary>
		/// Finds the cheapest way around tiles for the first of the buildings their loss cuts off that has one
		/// </summary>
		/// <param name="around">The tiles</param>
		/// <returns>The way, or null when there's no room for one</returns>
		private Route Around(List<Vector2Int> around)
		{
			HashSet<Vector2Int> lost = new HashSet<Vector2Int>(around);
			Parts(lost, out int[] parts, out Dictionary<Vector2Int, int> partOf);
			foreach (int building in CutOff(parts))
			{
				Route route = FindOpen(parts, partOf, parts[building], lost);
				if (route != null)
				{
					return(route);
				}
			}
			return(null);
		}

		/// <summary>
		/// Lists the buildings that aren't in the first one's group
		/// </summary>
		/// <param name="parts">Each building's group</param>
		/// <returns>The buildings' numbers, those never reached left out</returns>
		private List<int> CutOff(int[] parts)
		{
			List<int> cut = new List<int>();
			for (int i = 1; i < buildings; i++)
			{
				if (parts[i] != parts[0] && !Unreached.Contains(i))
				{
					cut.Add(i);
				}
			}
			return(cut);
		}

		/// <summary>
		/// Works out which buildings and tiles are joined to each other, giving each group a number, those with buildings
		/// first
		/// </summary>
		/// <param name="lost">Tiles to leave out</param>
		/// <param name="parts">Set to each building's group</param>
		/// <param name="partOf">Set to each tile's group</param>
		private void Parts(HashSet<Vector2Int> lost, out int[] parts, out Dictionary<Vector2Int, int> partOf)
		{
			parts = new int[buildings];
			partOf = new Dictionary<Vector2Int, int>();
			int count = 0;
			for (int i = 0; i < buildings; i++)
			{
				if (parts[i] != 0)
				{
					continue;
				}
				count++;
				parts[i] = count;
				Queue<int> open = new Queue<int>();
				open.Enqueue(i);
				while (open.Count > 0)
				{
					int building = open.Dequeue();
					foreach (Tile tile in Tiles)
					{
						if (tile.Buildings.Contains(building) && !lost.Contains(tile.Spot) &&!partOf.ContainsKey(tile.Spot))
						{
							Spread(tile, lost, count, parts, partOf, open);
						}
					}
				}
			}
			foreach (Tile tile in Tiles)
			{
				if (!lost.Contains(tile.Spot) && !partOf.ContainsKey(tile.Spot))
				{
					count++;
					Spread(tile, lost, count, parts, partOf, new Queue<int>());
				}
			}
		}

		/// <summary>
		/// Follows the bridges from a tile, giving every tile and building on the way its group
		/// </summary>
		/// <param name="first">The tile</param>
		/// <param name="lost">Tiles to leave out</param>
		/// <param name="part">The group's number</param>
		/// <param name="parts">Each building's group, 0 for one not reached yet</param>
		/// <param name="partOf">Each tile's group</param>
		/// <param name="reached">The buildings reached, added to</param>
		private void Spread(Tile first, HashSet<Vector2Int> lost, int part, int[] parts, Dictionary<Vector2Int, int> partOf, Queue<int> reached)
		{
			Queue<Tile> open = new Queue<Tile>();
			partOf[first.Spot] = part;
			open.Enqueue(first);
			while (open.Count > 0)
			{
				Tile tile = open.Dequeue();
				foreach (int building in tile.Buildings)
				{
					if (parts[building] == 0)
					{
						parts[building] = part;
						reached.Enqueue(building);
					}
				}
				for (int way = 0; way < Ways.Length; way++)
				{
					Vector2Int next = tile.Spot + Ways[way];
					if (tile.Joined[way] && !lost.Contains(next) &&!partOf.ContainsKey(next) && tiles.TryGetValue(next, out Tile beside))
					{
						partOf[next] = part;
						open.Enqueue(beside);
					}
				}
			}
		}

		/// <summary>
		/// Finds the cheapest way from one group of buildings and bridges to another that shuts no moored boat in - the
		/// cheapest of all when it doesn't, or else the cheapest that leaves the boats' lanes free
		/// </summary>
		/// <param name="parts">Each building's group</param>
		/// <param name="partOf">Each tile's group</param>
		/// <param name="from">The group it starts at</param>
		/// <param name="lost">The tiles left out of the groups, which it can't use</param>
		/// <returns>The way, or null when there's no room for one</returns>
		private Route FindOpen(int[] parts, Dictionary<Vector2Int, int> partOf, int from, HashSet<Vector2Int> lost)
		{
			Route route = Find(parts, partOf, from, lost);
			if (route == null || lanes == null || lanes.Allows(route.Tiles))
			{
				return(route);
			}
			route = null;
			foreach (HashSet<Vector2Int> choice in lanes.Choices())
			{
				free = choice;
				Route found = Find(parts, partOf, from, lost);
				if (found != null && (route == null || found.Cost < route.Cost))
				{
					route = found;
				}
			}
			free = None;
			return(route);
		}

		/// <summary>
		/// Finds the cheapest way from one group of buildings and bridges to any other with a building in it
		/// </summary>
		/// <param name="parts">Each building's group</param>
		/// <param name="partOf">Each tile's group</param>
		/// <param name="from">The group it starts at</param>
		/// <param name="lost">The tiles left out of the groups, which it can't use</param>
		/// <returns>The way, or null when there's no room for one</returns>
		private Route Find(int[] parts, Dictionary<Vector2Int, int> partOf, int from, HashSet<Vector2Int> lost)
		{
			int groups = Mathf.Max(parts);
			Func<int, bool> isEnd = (int part) => part != from && part <= groups;
			Dictionary<Reached, int> costs = new Dictionary<Reached, int>();
			Dictionary<Reached, Reached> before = new Dictionary<Reached, Reached>();
			Dictionary<Reached, int> firstBuilding = new Dictionary<Reached, int>();
			SortedDictionary<int, Queue<Reached>> open = new SortedDictionary<int, Queue<Reached>>();
			Action<Reached, int> reach = (Reached next, int cost) =>
			{
				costs[next] = cost;
				if (!open.TryGetValue(cost, out Queue<Reached> same))
				{
					same = new Queue<Reached>();
					open[cost] = same;
				}
				same.Enqueue(next);
			};
			int best = int.MaxValue;
			Route route = null;
			foreach (Door door in doors)
			{
				if (parts[door.Building] != from || lost.Contains(door.Tile))
				{
					continue;
				}
				if (partOf.TryGetValue(door.Tile, out int there))
				{
					if (isEnd(there) && TurnCost < best)
					{
						best = TurnCost;
						route = new Route { FromBuilding = door.Building, ToTile = door.Tile };
					}
					continue;
				}
				Reached first = new Reached { Spot = door.Tile, Way = door.Way };
				int cost = TileCost + BesideCost * Beside(door.Tile);
				if (IsOpen(door.Tile) &&(!costs.TryGetValue(first, out int known) || cost < known))
				{
					firstBuilding[first] = door.Building;
					reach(first, cost);
				}
			}
			foreach (Tile tile in Tiles)
			{
				if (lost.Contains(tile.Spot) || partOf[tile.Spot] != from)
				{
					continue;
				}
				for (int way = 0; way < Ways.Length; way++)
				{
					Reached first = new Reached { Spot = tile.Spot + Ways[way], Way = way };
					if (partOf.TryGetValue(first.Spot, out int there))
					{
						if (isEnd(there) &&TurnCost * 2 < best)
						{
							best = TurnCost * 2;
							route = new Route { FromTile = tile.Spot, ToTile = first.Spot };
						}
						continue;
					}
					int cost = TurnCost + TileCost + BesideCost * Beside(first.Spot);
					if (IsOpen(first.Spot) &&(!costs.TryGetValue(first, out int known) || cost < known))
					{
						firstBuilding.Remove(first);
						reach(first, cost);
					}
				}
			}
			while (open.Count > 0)
			{
				SortedDictionary<int, Queue<Reached>>.Enumerator lowest = open.GetEnumerator();
				lowest.MoveNext();
				int cost = lowest.Current.Key;
				Queue<Reached> same = lowest.Current.Value;
				if (cost >= best)
				{
					break;
				}
				Reached at = same.Dequeue();
				if (same.Count == 0)
				{
					open.Remove(cost);
				}
				if (costs[at] != cost)
				{
					continue;
				}
				foreach (Door door in doors)
				{
					int end = cost + ((door.Way == Opposite(at.Way)) ? 0 : TurnCost);
					if (door.Tile == at.Spot && parts[door.Building] != from && end < best)
					{
						best = end;
						route = Trace(at, before, firstBuilding);
						route.ToBuilding = door.Building;
					}
				}
				for (int way = 0; way < Ways.Length; way++)
				{
					Reached next = new Reached { Spot = at.Spot + Ways[way], Way = way };
					if (way == Opposite(at.Way))
					{
						continue;
					}
					int turn = ((way == at.Way) ? 0 : TurnCost);
					if (partOf.TryGetValue(next.Spot, out int there))
					{
						if (isEnd(there) && cost + turn + TurnCost < best)
						{
							best = cost + turn + TurnCost;
							route = Trace(at, before, firstBuilding);
							route.ToTile = next.Spot;
						}
						continue;
					}
					int total = cost + turn + TileCost + BesideCost * Beside(next.Spot);
					if (IsOpen(next.Spot) &&(!costs.TryGetValue(next, out int known) || total < known))
					{
						before[next] = at;
						firstBuilding.Remove(next);
						reach(next, total);
					}
				}
			}
			if (route != null)
			{
				route.Cost = best;
			}
			return(route);
		}

		/// <summary>
		/// Follows a way found back to where it started
		/// </summary>
		/// <param name="last">The last tile reached</param>
		/// <param name="before">The tile each was reached from</param>
		/// <param name="firstBuilding">The building each way that starts at one left from, by its first tile</param>
		/// <returns>The way, up to the last tile</returns>
		private static Route Trace(Reached last, Dictionary<Reached, Reached> before, Dictionary<Reached, int> firstBuilding)
		{
			Route route = new Route();
			Reached at = last;
			while (true)
			{
				route.Tiles.Add(at.Spot);
				if (firstBuilding.TryGetValue(at, out int building))
				{
					route.FromBuilding = building;
					break;
				}
				if (!before.TryGetValue(at, out Reached previous))
				{
					route.FromTile = at.Spot - Ways[at.Way];
					break;
				}
				at = previous;
			}
			route.Tiles.Reverse();
			return(route);
		}

		/// <summary>
		/// Lays the tiles of a way and joins them to each other and to what's at its ends
		/// </summary>
		/// <param name="route">The way</param>
		private void Lay(Route route)
		{
			lanes?.Take(route.Tiles);
			List<Vector2Int> spots = new List<Vector2Int>(route.Tiles);
			foreach (Vector2Int spot in route.Tiles)
			{
				Tile tile = new Tile { Spot = spot };
				tiles.Add(spot, tile);
				Tiles.Add(tile);
			}
			if (route.FromBuilding < 0)
			{
				spots.Insert(0, route.FromTile);
			}
			if (route.ToBuilding < 0)
			{
				spots.Add(route.ToTile);
			}
			for (int i = 1; i < spots.Count; i++)
			{
				int way = Array.IndexOf(Ways, spots[i] - spots[i - 1]);
				tiles[spots[i - 1]].Joined[way] = true;
				tiles[spots[i]].Joined[Opposite(way)] = true;
			}
			if (route.FromBuilding >= 0)
			{
				JoinBuilding(tiles[spots[0]], route.FromBuilding);
			}
			if (route.ToBuilding >= 0)
			{
				JoinBuilding(tiles[spots[spots.Count - 1]], route.ToBuilding);
			}
		}

		/// <summary>
		/// Joins a tile to the building whose door it's at
		/// </summary>
		/// <param name="tile">The tile</param>
		/// <param name="building">The building</param>
		private void JoinBuilding(Tile tile, int building)
		{
			Door door = doors.Find((Door one) => one.Building == building && one.Tile == tile.Spot);
			tile.Joined[Opposite(door.Way)] = true;
			tile.Buildings.Add(building);
		}

		/// <summary>
		/// Marks the crossroads - the tiles where bridges turn or meet with each LeastToCrossroads tiles or longer, those
		/// that split a longer run into even spans of MostSpan tiles or fewer, and any more it takes to hold the bridges up
		/// </summary>
		private void AddPosts()
		{
			foreach (Tile tile in Tiles)
			{
				tile.Way = Mathf.Max(0, Array.IndexOf(tile.Joined, true));
				for (int way = 0; way < 2; way++)
				{
					if (tile.Joined[way] && tile.Joined[Opposite(way)])
					{
						tile.Way = way;
						break;
					}
				}
				tile.Post = !tile.RunsOn;
				for (int way = 0; way < Ways.Length; way++)
				{
					if (tile.Joined[way] && Length(tile, way) < LeastToCrossroads)
					{
						tile.Post = false;
					}
				}
			}
			SplitRuns();
			HoldUp();
		}

		/// <summary>
		/// Counts the tiles of the bridge that joins a side of a tile, up to the next deck, turn or junction
		/// </summary>
		/// <param name="tile">The tile</param>
		/// <param name="way">The way out of it</param>
		/// <returns>How many, 0 for a deck, turn or junction right beside it</returns>
		private int Length(Tile tile, int way)
		{
			int count = 0;
			while (Next(tile, way, out tile))
			{
				count++;
			}
			return(count);
		}

		/// <summary>
		/// Marks the crossroads that split each run longer than MostSpan tiles into even spans no longer than that
		/// </summary>
		private void SplitRuns()
		{
			HashSet<Tile> seen = new HashSet<Tile>();
			foreach (Tile tile in Tiles)
			{
				if (!tile.RunsOn || seen.Contains(tile))
				{
					continue;
				}
				Tile first = tile;
				while (Next(first, Opposite(tile.Way), out Tile previous))
				{
					first = previous;
				}
				List<Tile> run = new List<Tile> { first };
				while (Next(run[run.Count - 1], tile.Way, out Tile next))
				{
					run.Add(next);
				}
				seen.UnionWith(run);
				int posts = Mathf.CeilToInt((run.Count - MostSpan) / (MostSpan + 1f));
				for (int i = 1; i <= posts; i++)
				{
					run[Mathf.RoundToInt((run.Count + 1f) * i / (posts + 1f)) - 1].Post = true;
				}
			}
		}

		/// <summary>
		/// Marks a crossroads at a time until every tile is held up, each where it holds up the most tiles that would
		/// break, at a turn or junction when one does as well
		/// </summary>
		private void HoldUp()
		{
			List<Tile> breaking = Breaking();
			while (breaking.Count > 0)
			{
				Tile best = null;
				int most = 0;
				foreach (Tile tile in Tiles)
				{
					if (tile.Post)
					{
						continue;
					}
					HashSet<Tile> near = Within(new List<Tile> { tile }, Reach);
					int held = breaking.FindAll(near.Contains).Count;
					if (held > most || (held == most && best != null && best.RunsOn && !tile.RunsOn))
					{
						best = tile;
						most = held;
					}
				}
				best.Post = true;
				breaking = Breaking();
			}
		}

		/// <summary>
		/// Lists the tiles too far along the bridges from any deck or crossroads to be held up (see Reach)
		/// </summary>
		/// <returns>The tiles</returns>
		internal List<Tile> Breaking()
		{
			HashSet<Tile> held = Within(Tiles.FindAll((Tile tile) => tile.Post), Reach);
			held.UnionWith(Within(Tiles.FindAll((Tile tile) => tile.Buildings.Count > 0), Reach - 1));
			return(Tiles.FindAll((Tile tile) => !held.Contains(tile)));
		}

		/// <summary>
		/// Finds the tiles near others along the bridges
		/// </summary>
		/// <param name="from">The tiles to start at</param>
		/// <param name="steps">How many tiles away they can be</param>
		/// <returns>The tiles, those started at too</returns>
		private HashSet<Tile> Within(List<Tile> from, int steps)
		{
			HashSet<Tile> near = new HashSet<Tile>(from);
			List<Tile> edge = from;
			for (int i = 0; i < steps; i++)
			{
				List<Tile> next = new List<Tile>();
				foreach (Tile tile in edge)
				{
					for (int way = 0; way < Ways.Length; way++)
					{
						if (tile.Joined[way] && tiles.TryGetValue(tile.Spot + Ways[way], out Tile beside) && near.Add(beside))
						{
							next.Add(beside);
						}
					}
				}
				edge = next;
			}
			return(near);
		}

		/// <summary>
		/// Finds the tile a run of bridge goes on to
		/// </summary>
		/// <param name="tile">The tile</param>
		/// <param name="way">The way it runs</param>
		/// <param name="next">Set to the next tile</param>
		/// <returns>False when the next is a deck, or a tile where bridges turn or meet</returns>
		private bool Next(Tile tile, int way, out Tile next)
		{
			return(tiles.TryGetValue(tile.Spot + Ways[way], out next) && tile.Joined[way] && next.RunsOn);
		}

		/// <summary>
		/// Checks whether a new tile can go at a spot
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it can</returns>
		private bool IsOpen(Vector2Int spot)
		{
			return(spot.x >= low.x && spot.y >= low.y && spot.x <= high.x && spot.y <= high.y && !tiles.ContainsKey(spot) && !blocked(spot) && !free.Contains(spot));
		}

		/// <summary>
		/// Counts the sides of a spot with something right beside it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>How many have a bridge or a tile that can't have one</returns>
		private int Beside(Vector2Int spot)
		{
			int count = 0;
			foreach (Vector2Int way in Ways)
			{
				count += ((tiles.ContainsKey(spot + way) || blocked(spot + way)) ? 1 : 0);
			}
			return(count);
		}

		/// <summary>
		/// Finds the way opposite another
		/// </summary>
		/// <param name="way">The way, by its number in Ways</param>
		/// <returns>The opposite's number</returns>
		internal static int Opposite(int way)
		{
			return((way + 2) % 4);
		}
	}
}
