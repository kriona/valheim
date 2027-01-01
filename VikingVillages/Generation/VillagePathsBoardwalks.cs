using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The boardwalks out to the ladders of a village's raised blueprint buildings standing in the water, like Swamp
	/// houses on stilts deep in the Swamp - a walkway of floors on stacked poles from under the ladders out to the nearest
	/// dry ground, so no one wades to them, built of the village's dock pieces (see VillageDocks.MaterialsOf)
	/// </summary>
	internal static partial class VillagePaths
	{
		/// <summary>
		/// The piece a raised building's ladders are, and how far in front of its pivot a ladder's foot is, in meters
		/// (see LadderLinks)
		/// </summary>
		private const string LadderPrefab = "wood_stepladder";
		private const float LadderFoot = 1f;

		/// <summary>
		/// How far apart two ladders facing the same way can stand to share a boardwalk, and how wide a ladder is, in
		/// meters
		/// </summary>
		internal const float LadderGroupGap = 1.5f;
		internal const float LadderWidth = 1f;

		/// <summary>
		/// How high above the water a boardwalk's deck stands, at least, how long a boardwalk can run from its ladders to
		/// dry ground, and how wide each of its floors is, in meters
		/// </summary>
		internal const float BoardwalkAbove = 0.5f;
		internal const float BoardwalkReach = 30f;
		internal const float BoardwalkFloor = 2f;

		/// <summary>
		/// How far from where a boardwalk leaves its ladders the building pieces around it, like the ladders themselves,
		/// don't stand in its way, in meters
		/// </summary>
		private const float BoardwalkStartClear = 2f;

		/// <summary>
		/// A boardwalk out to a raised building's ladders - the deck's height, the middles of the floors laid across under
		/// the ladders, which way it leaves them, and the turns of its way from there out to the landing on dry ground
		/// </summary>
		internal class Boardwalk
		{
			public float Deck;
			public List<Vector3> Row = new List<Vector3>();
			public Vector3 Out;
			public List<Vector3> Route = new List<Vector3>();

			/// <summary>
			/// Gets where it meets dry ground, on the ground
			/// </summary>
			/// <returns>The landing</returns>
			public Vector3 Landing()
			{
				return(Route[Route.Count - 1]);
			}
		}

		/// <summary>
		/// Finds the boardwalks out to the ladders of a village's raised blueprint buildings whose ladders stand in the
		/// water, one for each group of ladders side by side (see LadderGroups), and makes each building's landings its
		/// doors for the paths, so they lead to them - noting the water under each, so no path or bridge crosses it
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses, each with a boardwalk given its landings as its doors</param>
		/// <param name="blockers">The objects around the village</param>
		/// <param name="grid">The village's ground, marked</param>
		/// <returns>The boardwalks</returns>
		private static List<Boardwalk> FindBoardwalks(ZDO zdo, List<House> houses, List<Blocker> blockers, Grid grid)
		{
			List<Boardwalk> boardwalks = new List<Boardwalk>();
			float water = ZoneSystem.instance.m_waterLevel;
			for (int h = 0; h < houses.Count; h++)
			{
				House house = houses[h];
				if (!VillageBlueprints.IsBlueprintHouse(zdo, house) || !VillageBlueprints.IsRaisedHouse(zdo, house))
				{
					continue;
				}
				List<Vector3> feet = new List<Vector3>();
				List<Vector3> outs = new List<Vector3>();
				foreach (Blocker blocker in blockers)
				{
					if (blocker.View == null || !blocker.View.IsValid() || Utils.GetPrefabName(blocker.View.gameObject) != LadderPrefab || !Village.InHouse(house, blocker.View.transform.position, 1f))
					{
						continue;
					}
					Vector3 forward = blocker.View.transform.forward;
					forward.y = 0f;
					if (forward.sqrMagnitude < 0.01f)
					{
						continue;
					}
					forward.Normalize();
					feet.Add(blocker.View.transform.position + forward * LadderFoot);
					outs.Add(forward);
				}
				List<Vector3> landings = new List<Vector3>();
				foreach (List<int> group in LadderGroups(feet, outs))
				{
					Boardwalk boardwalk = PlanBoardwalk(group.ConvertAll((int i) => feet[i]), outs[group[0]], water, house, houses, grid);
					if (boardwalk == null)
					{
						continue;
					}
					boardwalks.Add(boardwalk);
					landings.Add(boardwalk.Landing());
					grid.MarkBoardwalk(boardwalk);
				}
				if (landings.Count > 0)
				{
					house.Doors = landings;
					houses[h] = house;
				}
			}
			return(boardwalks);
		}

		/// <summary>
		/// Plans the boardwalk out to a group of ladders standing in the water - its deck at the ladders' feet or
		/// BoardwalkAbove over the water, whichever is higher (see BoardwalkDeck), floors laid across under the ladders
		/// out from where their steps come up out of the deck, and from there the shortest way to dry ground (see
		/// Grid.FindBoardwalkRoute)
		/// </summary>
		/// <param name="feet">Where the ladders' feet stand</param>
		/// <param name="outward">Which way they face out from the building, flat</param>
		/// <param name="water">The water's height</param>
		/// <param name="house">The building</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="grid">The village's ground, marked</param>
		/// <returns>The boardwalk, or null when the ladders' feet are dry or no dry ground is within BoardwalkReach</returns>
		private static Boardwalk PlanBoardwalk(List<Vector3> feet, Vector3 outward, float water, House house, List<House> houses, Grid grid)
		{
			Vector3 middle = Vector3.zero;
			float foot = float.MaxValue;
			foreach (Vector3 spot in feet)
			{
				middle += spot;
				foot = Mathf.Min(foot, spot.y);
			}
			middle /= feet.Count;
			if (!grid.IsWet(middle))
			{
				return(null);
			}
			Boardwalk boardwalk = new Boardwalk { Deck = BoardwalkDeck(foot, water), Out = outward };
			Vector3 across = new Vector3(outward.z, 0f, -outward.x);
			float least = float.MaxValue;
			float most = float.MinValue;
			foreach (Vector3 spot in feet)
			{
				float side = Vector3.Dot(spot - middle, across);
				least = Mathf.Min(least, side);
				most = Mathf.Max(most, side);
			}
			Vector3 rowMiddle = middle + across * ((least + most) / 2f) + outward * (BoardwalkFloor / 2f - (boardwalk.Deck - foot));
			foreach (float side in RowSides(most - least + LadderWidth))
			{
				Vector3 spot = rowMiddle + across * side;
				boardwalk.Row.Add(new Vector3(spot.x, boardwalk.Deck, spot.z));
			}
			Vector3 start = rowMiddle + outward * (BoardwalkFloor / 2f);
			if (!grid.FindBoardwalkRoute(start, houses, BoardwalkReach, out List<Vector3> route))
			{
				Plugin.Log.LogInfo("No dry ground within " + BoardwalkReach.ToString("F0") + "m of the ladders at " + Coords.Of(middle) + " of the raised house at " + Coords.Of(house.Center) + " for a boardwalk to reach, so it has none");
				return(null);
			}
			boardwalk.Route = route;
			return(boardwalk);
		}

		/// <summary>
		/// Works out the height of a boardwalk's deck - at its ladders' feet, or BoardwalkAbove over the water when
		/// they're lower, so their steps come up out of it
		/// </summary>
		/// <param name="foot">The height of the lowest of the ladders' feet</param>
		/// <param name="water">The water's height</param>
		/// <returns>The deck's height</returns>
		internal static float BoardwalkDeck(float foot, float water)
		{
			return(Mathf.Max(foot, water + BoardwalkAbove));
		}

		/// <summary>
		/// Groups a building's ladders that share a boardwalk - those facing the same way, each within LadderGroupGap of
		/// another of the group
		/// </summary>
		/// <param name="feet">Where each ladder's foot stands</param>
		/// <param name="outs">Which way each faces out, flat</param>
		/// <returns>The groups, each the indexes of its ladders</returns>
		internal static List<List<int>> LadderGroups(List<Vector3> feet, List<Vector3> outs)
		{
			List<List<int>> groups = new List<List<int>>();
			bool[] grouped = new bool[feet.Count];
			for (int first = 0; first < feet.Count; first++)
			{
				if (grouped[first])
				{
					continue;
				}
				List<int> group = new List<int> { first };
				grouped[first] = true;
				for (int k = 0; k < group.Count; k++)
				{
					for (int other = 0; other < feet.Count; other++)
					{
						if (!grouped[other] && Vector3.Dot(outs[other], outs[first]) > 0.9f && Utils.DistanceXZ(feet[other], feet[group[k]]) <= LadderGroupGap)
						{
							grouped[other] = true;
							group.Add(other);
						}
					}
				}
				groups.Add(group);
			}
			return(groups);
		}

		/// <summary>
		/// Works out where the floors laid across under a group of ladders go, across from their middle - as many floors
		/// side by side as cover the ladders' width
		/// </summary>
		/// <param name="width">How wide the ladders are together, in meters</param>
		/// <returns>Each floor's middle, across from the ladders' middle, in meters</returns>
		internal static List<float> RowSides(float width)
		{
			int count = Mathf.Max(1, Mathf.CeilToInt(width / BoardwalkFloor - 0.01f));
			List<float> sides = new List<float>();
			for (int i = 0; i < count; i++)
			{
				sides.Add((i - (count - 1) / 2f) * BoardwalkFloor);
			}
			return(sides);
		}

		/// <summary>
		/// Works out where the floors along a straight stretch of a boardwalk go - as few as cover it from end to end,
		/// evenly spaced, so each overlaps the next a little
		/// </summary>
		/// <param name="from">Where the stretch starts</param>
		/// <param name="to">Where it ends</param>
		/// <returns>Each floor's middle</returns>
		internal static List<Vector3> StretchFloors(Vector3 from, Vector3 to)
		{
			List<Vector3> floors = new List<Vector3>();
			float length = Utils.DistanceXZ(from, to);
			if (length < 0.01f)
			{
				return(floors);
			}
			int count = Mathf.CeilToInt(length / BoardwalkFloor - 0.01f);
			for (int i = 0; i < count; i++)
			{
				floors.Add(Vector3.Lerp(from, to, (i + 0.5f) / count));
			}
			return(floors);
		}

		/// <summary>
		/// Builds a village's boardwalks - their floors at their decks' height, each on a stack of poles down into the
		/// ground under its middle (see VillageDocks.PoleStack) - noting those within the village among its pieces so its
		/// vikings repair and rebuild them
		/// </summary>
		/// <param name="farm">Where the farm's generator stands</param>
		/// <param name="boardwalks">The boardwalks</param>
		/// <returns>How many were built</returns>
		private static int BuildBoardwalks(Vector3 farm, List<Boardwalk> boardwalks)
		{
			if (boardwalks.Count == 0)
			{
				return(0);
			}
			if (!VillageDocks.MaterialsOf(VillageCooking.BiomeAt(farm), out VillageDocks.Materials materials) || !VillageFurnishing.Footprint(materials.Floor, out Bounds floor) || !VillageFurnishing.Footprint(materials.LongPole, out Bounds longPole) || !VillageFurnishing.Footprint(materials.ShortPole, out Bounds shortPole))
			{
				Plugin.Log.LogWarning("Couldn't find the pieces for the boardwalks of the village at " + Coords.Of(farm));
				return(0);
			}
			List<PieceRecord> placed = new List<PieceRecord>();
			foreach (Boardwalk boardwalk in boardwalks)
			{
				foreach (Vector3 spot in boardwalk.Row)
				{
					PlaceBoardwalkFloor(materials, floor, longPole, shortPole, spot, Quaternion.LookRotation(boardwalk.Out), boardwalk.Deck, placed);
				}
				for (int i = 1; i < boardwalk.Route.Count; i++)
				{
					Vector3 along = boardwalk.Route[i] - boardwalk.Route[i - 1];
					along.y = 0f;
					if (along.sqrMagnitude < 0.0001f)
					{
						continue;
					}
					Quaternion rotation = Quaternion.LookRotation(along.normalized);
					foreach (Vector3 spot in StretchFloors(boardwalk.Route[i - 1], boardwalk.Route[i]))
					{
						PlaceBoardwalkFloor(materials, floor, longPole, shortPole, spot, rotation, boardwalk.Deck, placed);
					}
				}
				Plugin.Log.LogInfo("Built a boardwalk at " + boardwalk.Deck.ToString("F1") + "m from the ladders at " + Coords.Of(boardwalk.Route[0]) + " out to the dry ground at " + Coords.Of(boardwalk.Landing()));
			}
			Village village = Village.ForFarm(farm);
			if (village != null)
			{
				VillageRecords.Add(village, placed.FindAll((PieceRecord piece) => village.OwnsPiece(piece.Position)));
			}
			return(boardwalks.Count);
		}

		/// <summary>
		/// Puts up one of a boardwalk's floors at its deck's height, with poles stacked under its middle down into the
		/// ground, as the village's own
		/// </summary>
		/// <param name="materials">The village's dock pieces</param>
		/// <param name="floor">The floor's size</param>
		/// <param name="longPole">The long pole's size</param>
		/// <param name="shortPole">The short pole's size</param>
		/// <param name="spot">The floor's middle</param>
		/// <param name="rotation">Which way it's turned</param>
		/// <param name="deck">The deck's height</param>
		/// <param name="placed">The pieces put up, added to</param>
		private static void PlaceBoardwalkFloor(VillageDocks.Materials materials, Bounds floor, Bounds longPole, Bounds shortPole, Vector3 spot, Quaternion rotation, float deck, List<PieceRecord> placed)
		{
			VillageDocks.Place(materials.Floor, new Vector3(spot.x, deck - floor.max.y, spot.z), rotation, placed);
			float top = deck - floor.size.y;
			foreach (bool isLong in VillageDocks.PoleStack(top - VillageShoreBoat.GroundHeight(spot.x, spot.z), longPole.size.y, shortPole.size.y))
			{
				Bounds size = (isLong ? longPole : shortPole);
				VillageDocks.Place((isLong ? materials.LongPole : materials.ShortPole), new Vector3(spot.x, top - size.max.y, spot.z), rotation, placed);
				top -= size.size.y;
			}
		}

		internal partial class Grid
		{
			/// <summary>
			/// Checks whether the ground at a point is water, or ground that burns whoever stands on it
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>True when it is - false off the grid</returns>
			public bool IsWet(Vector3 point)
			{
				int cell = Cell(point);
				return(cell >= 0 && wet[cell]);
			}

			/// <summary>
			/// Finds the shortest way for a boardwalk from where it leaves its ladders to the nearest open dry ground, no
			/// farther than a reach - around the houses and what paths steer around, but for what stands within
			/// BoardwalkStartClear of where it starts, like the ladders themselves - as the turns of a line from there
			/// that keeps clear of them
			/// </summary>
			/// <param name="start">Where it leaves its ladders</param>
			/// <param name="houses">The village's houses</param>
			/// <param name="reach">How far it can run, in meters</param>
			/// <param name="route">Set to the turns of its way, starting with start and ending at the middle of the dry
			/// ground's cell, on the ground</param>
			/// <param name="joined">Which cells of dry ground it may end on, going around the rest, or null for any</param>
			/// <returns>False when there's no dry ground within reach</returns>
			public bool FindBoardwalkRoute(Vector3 start, List<House> houses, float reach, out List<Vector3> route, bool[] joined = null)
			{
				route = null;
				int from = Cell(start);
				if (from < 0)
				{
					return(false);
				}
				int count = width * depth;
				bool[] closed = new bool[count];
				for (int i = 0; i < count; i++)
				{
					Vector3 point = Position(i % width, i / width, 0f);
					bool structure = (solid[i] && Utils.DistanceXZ(point, start) > BoardwalkStartClear);
					bool apart = (joined != null && !joined[i]);
					closed[i] = (structure || (!wet[i] && (blocked[i] || apart)) || houses.Exists((House house) => Village.InHouse(house, point, 0f)));
				}
				float[] cost = new float[count];
				int[] came = new int[count];
				for (int i = 0; i < count; i++)
				{
					cost[i] = float.MaxValue;
					came[i] = -1;
				}
				cost[from] = 0f;
				SortedSet<KeyValuePair<float, int>> open = new SortedSet<KeyValuePair<float, int>>(Comparer<KeyValuePair<float, int>>.Create((a, b) => ((a.Key != b.Key) ? a.Key.CompareTo(b.Key) : a.Value.CompareTo(b.Value))));
				open.Add(new KeyValuePair<float, int>(0f, from));
				int goal = -1;
				while (open.Count > 0)
				{
					KeyValuePair<float, int> best = open.Min;
					open.Remove(best);
					int current = best.Value;
					if (!wet[current] && !blocked[current] && (joined == null || joined[current]))
					{
						goal = current;
						break;
					}
					int cx = current % width;
					int cz = current / width;
					for (int dz = -1; dz <= 1; dz++)
					{
						for (int dx = -1; dx <= 1; dx++)
						{
							int nx = cx + dx;
							int nz = cz + dz;
							if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= width || nz >= depth)
							{
								continue;
							}
							int next = nz * width + nx;
							float through = cost[current] + ((dx != 0 && dz != 0) ? 1.4142f : 1f) * CellSize;
							if (closed[next] || through > reach || through >= cost[next])
							{
								continue;
							}
							open.Remove(new KeyValuePair<float, int>(cost[next], next));
							cost[next] = through;
							came[next] = current;
							open.Add(new KeyValuePair<float, int>(through, next));
						}
					}
				}
				if (goal < 0)
				{
					return(false);
				}
				List<int> cells = new List<int>();
				for (int cell = goal; cell >= 0; cell = came[cell])
				{
					cells.Insert(0, cell);
				}
				route = new List<Vector3> { start };
				Vector3 anchor = start;
				int reached = 0;
				while (reached < cells.Count - 1)
				{
					int farthest = reached + 1;
					for (int j = cells.Count - 1; j > reached + 1; j--)
					{
						if (!Crosses(anchor, CellPoint(cells[j]), closed))
						{
							farthest = j;
							break;
						}
					}
					anchor = CellPoint(cells[farthest]);
					route.Add(anchor);
					reached = farthest;
				}
				if (cells.Count == 1)
				{
					route.Add(CellPoint(goal));
				}
				return(true);
			}

			/// <summary>
			/// Gets the middle of a cell, on the ground
			/// </summary>
			/// <param name="cell">The cell</param>
			/// <returns>The point</returns>
			private Vector3 CellPoint(int cell)
			{
				return(Position(cell % width, cell / width, heights[cell]));
			}

			/// <summary>
			/// Notes the water under a boardwalk and beside it, as wide as its floors, as something paths steer around, so
			/// no path wades under it and no bridge crosses it
			/// </summary>
			/// <param name="boardwalk">The boardwalk</param>
			public void MarkBoardwalk(Boardwalk boardwalk)
			{
				List<KeyValuePair<Vector3, Vector3>> stretches = new List<KeyValuePair<Vector3, Vector3>>();
				foreach (Vector3 spot in boardwalk.Row)
				{
					stretches.Add(new KeyValuePair<Vector3, Vector3>(spot - boardwalk.Out * (BoardwalkFloor / 2f), spot + boardwalk.Out * (BoardwalkFloor / 2f)));
				}
				for (int i = 1; i < boardwalk.Route.Count; i++)
				{
					stretches.Add(new KeyValuePair<Vector3, Vector3>(boardwalk.Route[i - 1], boardwalk.Route[i]));
				}
				foreach (KeyValuePair<Vector3, Vector3> stretch in stretches)
				{
					int steps = Mathf.CeilToInt(Utils.DistanceXZ(stretch.Key, stretch.Value) / (CellSize / 2f));
					for (int i = 0; i <= steps; i++)
					{
						int cell = Cell(Vector3.Lerp(stretch.Key, stretch.Value, (steps > 0) ? i / (float)steps : 0f));
						if (cell < 0)
						{
							continue;
						}
						int cx = cell % width;
						int cz = cell / width;
						for (int z = Mathf.Max(0, cz - 1); z <= Mathf.Min(depth - 1, cz + 1); z++)
						{
							for (int x = Mathf.Max(0, cx - 1); x <= Mathf.Min(width - 1, cx + 1); x++)
							{
								int index = z * width + x;
								if (wet[index])
								{
									blocked[index] = true;
									solid[index] = true;
								}
							}
						}
					}
				}
			}
		}
	}
}
