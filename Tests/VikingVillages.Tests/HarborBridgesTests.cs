using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests planning the bridges between a harbor's buildings, and the buildings' places on its grid
	/// </summary>
	public class HarborBridgesTests
	{
		/// <summary>
		/// Plans the bridges between buildings 3 tiles on a side, each with a door in the middle of the sides given
		/// </summary>
		/// <param name="lows">The buildings' low tiles</param>
		/// <param name="covered">Set to the tiles under the buildings</param>
		/// <param name="sides">The sides with doors, by their numbers in HarborBridges.Ways, for each building, or null for
		/// all 4 of every one</param>
		/// <param name="blocked">More tiles that can't have a bridge, or null for none</param>
		/// <returns>The bridges</returns>
		private static HarborBridges Plan(Vector2Int[] lows, out HashSet<Vector2Int> covered, int[][] sides = null, System.Predicate<Vector2Int> blocked = null)
		{
			HashSet<Vector2Int> under = new HashSet<Vector2Int>();
			List<HarborBridges.Door> doors = new List<HarborBridges.Door>();
			for (int i = 0; i < lows.Length; i++)
			{
				for (int x = 0; x < 3; x++)
				{
					for (int z = 0; z < 3; z++)
					{
						under.Add(lows[i] + new Vector2Int(x, z));
					}
				}
				foreach (int way in ((sides != null) ? sides[i] : new[] { 0, 1, 2, 3 }))
				{
					doors.Add(new HarborBridges.Door { Building = i, Tile = lows[i] + Vector2Int.one + HarborBridges.Ways[way] * 2, Way = way });
				}
			}
			doors.RemoveAll((HarborBridges.Door door) => under.Contains(door.Tile));
			covered = under;
			return(HarborBridges.Plan(lows.Length, doors, (Vector2Int spot) => under.Contains(spot) || (blocked != null && blocked(spot))));
		}

		/// <summary>
		/// Checks what every plan has to keep to - no tile under a building or twice in one spot, each joined to the tile
		/// beside it both ways, a crossroads at every turn and junction, and no more than MostSpan tiles between two
		/// </summary>
		/// <param name="bridges">The bridges</param>
		/// <param name="covered">The tiles under the buildings</param>
		private static void CheckRules(HarborBridges bridges, HashSet<Vector2Int> covered)
		{
			Dictionary<Vector2Int, HarborBridges.Tile> tiles = bridges.Tiles.ToDictionary((HarborBridges.Tile tile) => tile.Spot);
			foreach (HarborBridges.Tile tile in bridges.Tiles)
			{
				Assert.DoesNotContain(tile.Spot, covered);
				Assert.True(tile.Post || tile.RunsOn);
				Assert.True(tile.Joined[tile.Way]);
				for (int way = 0; way < 4; way++)
				{
					if (!tile.Joined[way])
					{
						continue;
					}
					Vector2Int next = tile.Spot + HarborBridges.Ways[way];
					Assert.True(covered.Contains(next) || tiles[next].Joined[HarborBridges.Opposite(way)]);
					int span = 0;
					Vector2Int at = tile.Spot;
					while (tiles.TryGetValue(at, out HarborBridges.Tile along) && !along.Post)
					{
						span++;
						at += HarborBridges.Ways[way];
					}
					Assert.True(span <= HarborBridges.MostSpan);
				}
			}
		}

		/// <summary>
		/// Checks that two buildings across from each other get the shortest bridge, held up by a crossroads once it's
		/// longer than MostSpan
		/// </summary>
		/// <param name="gap">How many tiles are between them</param>
		/// <param name="posts">How many crossroads the bridge needs</param>
		[Theory]
		[InlineData(1, 0)]
		[InlineData(3, 0)]
		[InlineData(4, 1)]
		[InlineData(7, 1)]
		[InlineData(8, 2)]
		[InlineData(11, 2)]
		public void SpansAGap(int gap, int posts)
		{
			HarborBridges bridges = Plan(new[] { Vector2Int.zero, new Vector2Int(0, 3 + gap) }, out HashSet<Vector2Int> covered, new[] { new[] { 0 }, new[] { 2 } });
			Assert.Equal(gap, bridges.Tiles.Count);
			Assert.Equal(posts, bridges.Tiles.Count((HarborBridges.Tile tile) => tile.Post));
			Assert.Empty(bridges.Unreached);
			CheckRules(bridges, covered);
		}

		/// <summary>
		/// Checks that losing any tile never cuts a building off from the rest when they have doors on all sides and room
		/// around them, in many made-up harbors
		/// </summary>
		[Fact]
		public void EveryBuildingHasTwoWays()
		{
			for (int seed = 0; seed < 60; seed++)
			{
				System.Random random = new System.Random(seed);
				List<Vector2Int> lows = new List<Vector2Int> { Vector2Int.zero };
				while (lows.Count < 2 + seed % 12)
				{
					Vector2Int low = new Vector2Int(random.Next(-12, 13), random.Next(-24, 1));
					if (lows.TrueForAll((Vector2Int other) => Mathf.Abs(other.x - low.x) >= 5 || Mathf.Abs(other.y - low.y) >= 5))
					{
						lows.Add(low);
					}
				}
				HarborBridges bridges = Plan(lows.ToArray(), out HashSet<Vector2Int> covered);
				CheckRules(bridges, covered);
				Assert.Empty(bridges.Unreached);
				foreach (HarborBridges.Tile tile in bridges.Tiles)
				{
					Assert.Empty(bridges.CutOffWithout(tile.Spot));
				}
			}
		}

		/// <summary>
		/// Checks that a building with one door, like the Gate, is reached by its one way, with no second bridge to the
		/// same door, and the rest still have two
		/// </summary>
		[Fact]
		public void OneDoorHasOneWay()
		{
			HarborBridges bridges = Plan(new[] { Vector2Int.zero, new Vector2Int(-3, -6), new Vector2Int(3, -6) }, out HashSet<Vector2Int> covered, new[] { new[] { 2 }, new[] { 0, 1, 2, 3 }, new[] { 0, 1, 2, 3 } });
			CheckRules(bridges, covered);
			Assert.Empty(bridges.Unreached);
			List<Vector2Int> only = bridges.Tiles.ConvertAll((HarborBridges.Tile tile) => tile.Spot).FindAll((Vector2Int spot) => bridges.CutOffWithout(spot).Count > 0);
			Assert.NotEmpty(only);
			Assert.All(only, (Vector2Int spot) => Assert.Equal(2, bridges.CutOffWithout(spot).Count));
		}

		/// <summary>
		/// Checks that bridges go around what's in the way, and that a building walled off from the rest is told
		/// </summary>
		[Fact]
		public void GoesAroundWhatsInTheWay()
		{
			Vector2Int[] lows = { Vector2Int.zero, new Vector2Int(0, 8) };
			HarborBridges bridges = Plan(lows, out HashSet<Vector2Int> covered, null, (Vector2Int spot) => spot.y == 5 && spot.x < 4);
			CheckRules(bridges, covered);
			Assert.Empty(bridges.Unreached);
			Assert.DoesNotContain(bridges.Tiles, (HarborBridges.Tile tile) => tile.Spot.y == 5 && tile.Spot.x < 4);
			Assert.Equal(new List<int> { 1 }, Plan(lows, out _, null, (Vector2Int spot) => spot.y == 5).Unreached);
		}

		/// <summary>
		/// Checks that every harbor deck covers whole tiles whichever way it's turned, its beams within them, and its
		/// doors are just outside the deck
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <param name="size">How many tiles its deck is on a side</param>
		/// <param name="doors">How many doors it has</param>
		[Theory]
		[InlineData("Base_3x3", 3, 4)]
		[InlineData("Base_2x2", 2, 4)]
		[InlineData("Base_Extension_3x3", 3, 4)]
		[InlineData("Base_Extension_2x2", 2, 4)]
		[InlineData("Roost", 3, 4)]
		[InlineData("Bridge", 1, 4)]
		[InlineData("Bridge_Crossroads", 1, 4)]
		[InlineData("Gate", 3, 1)]
		public void DecksCoverWholeTiles(string name, int size, int doors)
		{
			HarborDeck deck = HarborDeck.Find(HarborTryCommand.ReadParts(name));
			Vector2Int low = new Vector2Int(-2, 5);
			for (int quarters = 0; quarters < 4; quarters++)
			{
				HarborPlot plot = new HarborPlot(deck, low, quarters, (string text) => null);
				Assert.Equal(new Vector2Int(size, size), plot.Size);
				foreach (Vector3 corner in new[] { plot.At(deck.Low), plot.At(deck.High) })
				{
					Assert.InRange(corner.x, low.x * 6f + 0.89f, (low.x + size) * 6f - 0.89f);
					Assert.InRange(corner.z, low.y * 6f + 0.89f, (low.y + size) * 6f - 0.89f);
				}
				List<HarborBridges.Door> found = plot.Doors(0);
				Assert.Equal(doors, found.Count);
				foreach (HarborBridges.Door door in found)
				{
					Vector2Int inside = door.Tile - HarborBridges.Ways[door.Way] - low;
					Assert.InRange(inside.x, 0, size - 1);
					Assert.InRange(inside.y, 0, size - 1);
					Assert.DoesNotContain(door.Tile, plot.Covered);
				}
			}
		}

		/// <summary>
		/// Checks that a side with a boat moored at it has no door, and no bridge can cross the boat's water
		/// </summary>
		[Fact]
		public void KeepsClearOfBoats()
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts("Base_3x3");
			parts.Add(new VillageBlueprints.Part { Prefab = "sign", Position = new Vector3(0f, 1.65f, -8.4f), Rotation = HarborTryLayout.Turn(Vector3.forward, Vector3.back), Text = "Karve" });
			HarborPlot plot = new HarborPlot(HarborDeck.Find(parts), Vector2Int.zero, 0, (string text) => ((text == "Karve") ? new Vector2(5f, 5f) : (Vector2?)null));
			Assert.Equal(3, plot.Doors(0).Count);
			Assert.DoesNotContain(plot.Doors(0), (HarborBridges.Door door) => door.Way == 2);
			Assert.Contains(new Vector2Int(1, -1), plot.Covered);
			Assert.Equal(9 + 3, plot.Covered.Count);
		}

		/// <summary>
		/// Checks the harbor vv_tryharbor layout builds - every building reached, only the Gate by one way, every bridge
		/// tile's large beams level with the decks' and meeting what's beside them, and nothing built in one spot twice
		/// </summary>
		[Fact]
		public void JoinsTheTestHarbor()
		{
			Dictionary<string, List<VillageBlueprints.Part>> parts = new[] { "Gate", "Roost", "Base_3x3", "Bridge", "Bridge_Crossroads" }.ToDictionary((string name) => name, HarborTryCommand.ReadParts);
			List<HarborPlot> plots = HarborTryCommand.Plots(parts, (string text) => null);
			HarborTryLayout layout = HarborTryLayout.Joined(plots, parts["Bridge"], parts["Bridge_Crossroads"], (string text) => false, out HarborBridges bridges);
			HashSet<Vector2Int> covered = new HashSet<Vector2Int>(plots.SelectMany((HarborPlot plot) => plot.Covered));
			CheckRules(bridges, covered);
			Assert.Empty(bridges.Unreached);
			foreach (HarborBridges.Tile tile in bridges.Tiles)
			{
				List<int> cut = bridges.CutOffWithout(tile.Spot);
				Assert.True(cut.Count == 0 || cut.Count == plots.Count - 1);
			}
			Assert.All(HarborStairs.Find(layout.Parts), (HarborStairs stair) => Assert.True(Vector3.Distance(stair.Outward, Vector3.forward) < 0.001f));
			Assert.Equal(3, HarborStairs.Find(layout.Parts).Count);
			Assert.Single(layout.OnLand);
			List<VillageBlueprints.Part> beams = layout.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "DvergrWoodBeamLarge" && part.Position.y < 0f);
			Assert.All(beams, (VillageBlueprints.Part beam) => Assert.True(Mathf.Abs(beam.Position.y + 0.4f) < 0.05f || Mathf.Abs(beam.Position.y + 1.2f) < 0.05f));
			// Each of a tile's beams, 6 meters long and 0.8 thick, has to come within the 0.15 meters the game allows of
			// others for the bridge to be held up from both ends
			foreach (HarborBridges.Tile tile in bridges.Tiles)
			{
				for (int way = 0; way < 4; way++)
				{
					if (tile.Joined[way])
					{
						Assert.True(Touches(beams, tile.Spot, way));
					}
				}
			}
			for (int i = 0; i < beams.Count; i++)
			{
				for (int j = i + 1; j < beams.Count; j++)
				{
					Assert.True(Vector3.Distance(beams[i].Position, beams[j].Position) > 0.5f);
				}
			}
		}

		/// <summary>
		/// Checks whether a beam on one side of a tile's edge touches one on the other
		/// </summary>
		/// <param name="beams">All the beams</param>
		/// <param name="spot">The tile</param>
		/// <param name="way">The way out of it, by its number in HarborBridges.Ways</param>
		/// <returns>True when one does</returns>
		private static bool Touches(List<VillageBlueprints.Part> beams, Vector2Int spot, int way)
		{
			List<VillageBlueprints.Part> inside = beams.FindAll((VillageBlueprints.Part beam) => HarborPlot.TileAt(beam.Position) == spot);
			List<VillageBlueprints.Part> outside = beams.FindAll((VillageBlueprints.Part beam) => HarborPlot.TileAt(beam.Position) == spot + HarborBridges.Ways[way]);
			return(inside.Exists((VillageBlueprints.Part one) => outside.Exists((VillageBlueprints.Part other) =>
			{
				Vector3 apart = other.Position - one.Position;
				Vector3 reach = HalfSize(one) + HalfSize(other) + Vector3.one * 0.15f;
				return(Mathf.Abs(apart.x) <= reach.x && Mathf.Abs(apart.y) <= reach.y && Mathf.Abs(apart.z) <= reach.z);
			})));
		}

		/// <summary>
		/// Works out how far a large beam reaches from its middle
		/// </summary>
		/// <param name="beam">The beam, lying along x or z</param>
		/// <returns>How far each way</returns>
		private static Vector3 HalfSize(VillageBlueprints.Part beam)
		{
			Vector3 along = beam.Rotation * Vector3.right;
			return(new Vector3(Mathf.Lerp(0.4f, 3f, Mathf.Abs(along.x)), 0.4f, Mathf.Lerp(0.4f, 3f, Mathf.Abs(along.z))));
		}
	}
}
