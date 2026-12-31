using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that a harbor's moored boats keep a way out to open water (see HarborLanes), whatever buildings and bridges go
	/// around them
	/// </summary>
	public class HarborLanesTests
	{
		/// <summary>
		/// About the water a karve and a longship need, out from the deck by x and along it either way by y, in meters
		/// </summary>
		private static readonly Vector2 Karve = new Vector2(5f, 5f);
		private static readonly Vector2 Longship = new Vector2(7f, 11f);

		/// <summary>
		/// Gives the water a boat needs
		/// </summary>
		/// <param name="text">A sign's text</param>
		/// <returns>The water, or null when it names no boat</returns>
		private static Vector2? Room(string text)
		{
			return((text == "Karve") ? Karve : ((text == "Longship") ? Longship : (Vector2?)null));
		}

		/// <summary>
		/// Reads Base with a boat's sign in the middle of its deck's low z edge
		/// </summary>
		/// <param name="boat">The boat</param>
		/// <returns>The pieces</returns>
		private static List<VillageBlueprints.Part> Dock(string boat)
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts("Base_3x3");
			parts.Add(new VillageBlueprints.Part { Prefab = "sign", Position = new Vector3(0f, 1.65f, -8.4f), Rotation = HarborTryLayout.Turn(Vector3.forward, Vector3.back), Text = boat });
			return(parts);
		}

		/// <summary>
		/// Finds the lane of a karve lying at the low z edge of a deck of one tile, with more tiles taken
		/// </summary>
		/// <param name="more">The tiles</param>
		/// <returns>The lanes</returns>
		private static HarborLanes Lanes(params Vector2Int[] more)
		{
			HarborLanes.Berth berth = HarborLanes.BerthAt("Karve", new Vector3(3f, 0f, 0f), Vector3.back, Karve);
			return(new HarborLanes(HarborDeck.Tile, new List<Vector2Int>(more) { Vector2Int.zero }, new List<HarborLanes.Berth> { berth }, (Vector2 at) => true));
		}

		/// <summary>
		/// Lists the tiles of a ring around a karve's berth
		/// </summary>
		/// <param name="gap">How many tiles are left out of its low z side, from its middle to high x</param>
		/// <returns>The tiles</returns>
		private static Vector2Int[] Ring(int gap)
		{
			List<Vector2Int> ring = new List<Vector2Int>();
			for (int i = -4; i <= 4; i++)
			{
				ring.Add(new Vector2Int(i, 0));
				ring.Add(new Vector2Int(-4, -i - 4));
				ring.Add(new Vector2Int(4, -i - 4));
				if (i < 0 || i >= gap)
				{
					ring.Add(new Vector2Int(i, -8));
				}
			}
			return(ring.ToArray());
		}

		/// <summary>
		/// Checks that a boat inside a ring is shut in until the gap in it is wide enough to sail out by
		/// </summary>
		/// <param name="gap">How many tiles wide the gap is</param>
		/// <param name="shut">How many boats are shut in</param>
		[Theory]
		[InlineData(0, 1)]
		[InlineData(1, 1)]
		[InlineData(3, 0)]
		public void NeedsAGapToSailOutBy(int gap, int shut)
		{
			Assert.Equal(shut, Lanes(Ring(gap)).ShutIn().Count);
		}

		/// <summary>
		/// Checks that a boat with open water around it has a way out, and none with a deck on its berth
		/// </summary>
		[Fact]
		public void NeedsItsBerthClear()
		{
			Assert.Empty(Lanes().ShutIn());
			Assert.Single(Lanes(new Vector2Int(0, -1)).ShutIn());
		}

		/// <summary>
		/// Checks that a boat can't sail over land
		/// </summary>
		[Fact]
		public void NeedsDeepWater()
		{
			HarborLanes.Berth berth = HarborLanes.BerthAt("Karve", new Vector3(3f, 0f, 0f), Vector3.back, Karve);
			HarborLanes pond = new HarborLanes(HarborDeck.Tile, new[] { Vector2Int.zero }, new List<HarborLanes.Berth> { berth }, (Vector2 at) => at.magnitude < 15f);
			Assert.Single(pond.ShutIn());
		}

		/// <summary>
		/// Checks that two boats can't lie in the same water, and one moored across the only gap shuts the other in
		/// </summary>
		[Fact]
		public void BoatsAreInEachOthersWay()
		{
			HarborLanes.Berth inside = HarborLanes.BerthAt("Karve", new Vector3(3f, 0f, 0f), Vector3.back, Karve);
			HarborLanes.Berth across = HarborLanes.BerthAt("Longship", new Vector3(9f, 0f, -48f), Vector3.back, Longship);
			System.Predicate<Vector2> water = (Vector2 at) => true;
			Assert.Equal(new[] { 0 }, new HarborLanes(HarborDeck.Tile, Ring(3), new List<HarborLanes.Berth> { inside, across }, water).ShutIn());
			Assert.Equal(new[] { 0, 1 }, new HarborLanes(HarborDeck.Tile, new[] { Vector2Int.zero }, new List<HarborLanes.Berth> { inside, inside }, water).ShutIn());
		}

		/// <summary>
		/// Checks that tiles that close the last gap aren't allowed, and those that leave another way out are
		/// </summary>
		[Fact]
		public void KeepsTheLastGapOpen()
		{
			HarborLanes lanes = Lanes(Ring(3));
			Assert.False(lanes.Allows(new List<Vector2Int> { new Vector2Int(1, -8) }));
			Assert.True(lanes.Allows(new List<Vector2Int> { new Vector2Int(-3, -9) }));
			HarborLanes open = Lanes();
			List<Vector2Int> wall = Enumerable.Range(-3, 7).Select((int x) => new Vector2Int(x, -4)).ToList();
			Assert.True(open.Allows(wall));
			open.Take(wall);
			Assert.Empty(open.ShutIn());
		}

		/// <summary>
		/// Checks that the way a boat leaves its berth heads for the open side
		/// </summary>
		/// <param name="side">1 with the open side at high x, -1 at low x</param>
		[Theory]
		[InlineData(1)]
		[InlineData(-1)]
		public void LeavesByTheOpenSide(int side)
		{
			List<Vector2Int> walls = new List<Vector2Int>();
			for (int i = -3; i <= 6; i++)
			{
				walls.Add(new Vector2Int(i * side, 0));
				walls.Add(new Vector2Int(i * side, -5));
				walls.Add(new Vector2Int(-3 * side, Mathf.Clamp(-i, -5, 0)));
			}
			Assert.True(Lanes(walls.ToArray()).WayOut(0).x * side > 0f);
		}

		/// <summary>
		/// Checks that bridges never shut in a boat that has a way out before them, in many made-up harbors with a boat at
		/// most buildings, and still reach nearly every building
		/// </summary>
		[Fact]
		public void BridgesLeaveEveryBoatAWayOut()
		{
			HarborDeck[] docks = { HarborDeck.Find(Dock("Karve")), HarborDeck.Find(Dock("Longship")), HarborDeck.Find(HarborTryCommand.ReadParts("Base_3x3")) };
			int buildings = 0;
			int unreached = 0;
			int changed = 0;
			for (int seed = 0; seed < 25; seed++)
			{
				System.Random random = new System.Random(seed);
				List<HarborPlot> plots = new List<HarborPlot> { new HarborPlot(docks[2], Vector2Int.zero, 0, Room) };
				for (int tries = 0; tries < 200 && plots.Count < 4 + seed % 5; tries++)
				{
					Vector2Int low = new Vector2Int(random.Next(-12, 13), random.Next(-20, 1));
					if (plots.TrueForAll((HarborPlot other) => Mathf.Abs(other.Low.x - low.x) >= 6 || Mathf.Abs(other.Low.y - low.y) >= 6))
					{
						HarborPlot plot = HarborPlot.Beside(plots, docks[random.Next(3)], low, random.Next(4), Room);
						if (HarborLanes.For(new List<HarborPlot>(plots) { plot }).ShutIn().Count == 0)
						{
							plots.Add(plot);
						}
					}
				}
				HashSet<Vector2Int> covered = new HashSet<Vector2Int>(plots.SelectMany((HarborPlot plot) => plot.Covered));
				List<HarborBridges.Door> doors = plots.SelectMany((HarborPlot plot, int i) => plot.Doors(i)).ToList();
				HarborBridges bridges = HarborBridges.Plan(plots.Count, doors, covered.Contains, HarborLanes.For(plots));
				Assert.Empty(After(plots, bridges).ShutIn());
				changed += ((After(plots, HarborBridges.Plan(plots.Count, doors, covered.Contains)).ShutIn().Count > 0) ? 1 : 0);
				buildings += plots.Count;
				unreached += bridges.Unreached.Count;
			}
			Assert.True(changed > 0, "no harbor needed its bridges moved, so nothing was tested");
			Assert.True(unreached * 20 <= buildings, unreached + " of " + buildings + " buildings weren't reached");
		}

		/// <summary>
		/// Finds the boats' lanes anew once the bridges stand
		/// </summary>
		/// <param name="plots">The buildings</param>
		/// <param name="bridges">The bridges</param>
		/// <returns>The lanes</returns>
		private static HarborLanes After(List<HarborPlot> plots, HarborBridges bridges)
		{
			IEnumerable<Vector2Int> solid = plots.SelectMany((HarborPlot plot) => plot.Solid).Concat(bridges.Tiles.Select((HarborBridges.Tile tile) => tile.Spot));
			return(new HarborLanes(HarborDeck.Tile, solid, plots.SelectMany((HarborPlot plot) => plot.Berths).ToList(), (Vector2 at) => true));
		}

		/// <summary>
		/// Checks that a building whose boat would face another building is turned so it doesn't
		/// </summary>
		[Fact]
		public void TurnsABuildingWhoseBoatIsShutIn()
		{
			HarborDeck dock = HarborDeck.Find(Dock("Karve"));
			List<HarborPlot> placed = new List<HarborPlot> { new HarborPlot(HarborDeck.Find(HarborTryCommand.ReadParts("Base_3x3")), Vector2Int.zero, 0, Room) };
			// The boat's water is on the low z side as drawn, where the other building is right beside it
			Assert.Single(HarborLanes.For(new List<HarborPlot>(placed) { new HarborPlot(dock, new Vector2Int(0, 3), 0, Room) }).ShutIn());
			HarborPlot plot = HarborPlot.Beside(placed, dock, new Vector2Int(0, 3), 0, Room);
			placed.Add(plot);
			Assert.Empty(HarborLanes.For(placed).ShutIn());
			// Where it has a way out already, it stays as asked for
			HarborPlot open = HarborPlot.Beside(new List<HarborPlot>(), dock, Vector2Int.zero, 2, Room);
			Assert.True(Vector3.Distance(open.Turn * Vector3.back, HarborTryLayout.Turn(Vector3.forward, Vector3.back) * Vector3.back) < 0.001f);
		}

		/// <summary>
		/// Checks that every boat of the harbor vv_tryharbor layout builds gets out between the pieces themselves, with one
		/// at each Base
		/// </summary>
		/// <param name="boat">The boats</param>
		[Theory]
		[InlineData("Karve")]
		[InlineData("Longship")]
		public void TheTestHarborsBoatsGetOut(string boat)
		{
			Dictionary<string, List<VillageBlueprints.Part>> parts = new[] { "Gate", "Roost", "Bridge", "Bridge_Crossroads" }.ToDictionary((string name) => name, HarborTryCommand.ReadParts);
			parts["Base_3x3"] = Dock(boat);
			List<HarborPlot> plots = HarborTryCommand.Plots(parts, HarborTryCommand.PlainHarbor, Room);
			HarborTryLayout layout = HarborTryLayout.Joined(plots, parts["Bridge"], parts["Bridge_Crossroads"], (string text) => Room(text) != null, out HarborBridges bridges);
			Assert.Equal(3, layout.Berths.Count);
			Assert.Empty(bridges.Unreached);
			HarborLanes lanes = layout.Lanes(Room, (Vector3 spot) => true);
			Assert.Empty(lanes.ShutIn());
			layout.PointBows(lanes);
			for (int i = 0; i < layout.Berths.Count; i++)
			{
				Vector2 way = lanes.WayOut(i);
				Assert.True(way.x * layout.Berths[i].Bow.x + way.y * layout.Berths[i].Bow.z >= -1f);
			}
		}

		/// <summary>
		/// Checks that Base alone, with the starts of its bridges beside it, leaves its boat a way out
		/// </summary>
		[Fact]
		public void ABoatAloneGetsOut()
		{
			HarborTryLayout layout = HarborTryLayout.Alone(Dock("Longship"), HarborTryCommand.ReadParts("Bridge"), (string text) => text == "Longship");
			Assert.Empty(layout.Lanes(Room, (Vector3 spot) => true).ShutIn());
			Assert.Single(layout.Lanes(Room, (Vector3 spot) => false).ShutIn());
		}
	}
}
