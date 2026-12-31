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
		/// beside it both ways, no more than MostSpan tiles in a run without a crossroads, none too far from what holds it
		/// up, and a crossroads only between bridges of LeastToCrossroads tiles or longer or where they'd break without it
		/// </summary>
		/// <param name="bridges">The bridges</param>
		/// <param name="covered">The tiles under the buildings</param>
		private static void CheckRules(HarborBridges bridges, HashSet<Vector2Int> covered)
		{
			Dictionary<Vector2Int, HarborBridges.Tile> tiles = bridges.Tiles.ToDictionary((HarborBridges.Tile tile) => tile.Spot);
			Assert.Empty(bridges.Breaking());
			foreach (HarborBridges.Tile tile in bridges.Tiles)
			{
				Assert.DoesNotContain(tile.Spot, covered);
				Assert.True(tile.Joined[tile.Way]);
				int shortest = int.MaxValue;
				for (int way = 0; way < 4; way++)
				{
					if (!tile.Joined[way])
					{
						continue;
					}
					Vector2Int next = tile.Spot + HarborBridges.Ways[way];
					Assert.True(covered.Contains(next) || tiles[next].Joined[HarborBridges.Opposite(way)]);
					int span = 0;
					while (tiles.TryGetValue(next, out HarborBridges.Tile along) && along.RunsOn && !along.Post)
					{
						span++;
						next += HarborBridges.Ways[way];
					}
					Assert.True(span <= HarborBridges.MostSpan);
					shortest = Mathf.Min(shortest, span);
				}
				if (tile.Post && shortest < HarborBridges.LeastToCrossroads)
				{
					tile.Post = false;
					Assert.NotEmpty(bridges.Breaking());
					tile.Post = true;
				}
			}
		}

		/// <summary>
		/// Checks that two buildings across from each other get the shortest bridge, with a crossroads once it's longer
		/// than MostSpan
		/// </summary>
		/// <param name="gap">How many tiles are between them</param>
		/// <param name="posts">How many crossroads the bridge has</param>
		[Theory]
		[InlineData(1, 0)]
		[InlineData(4, 0)]
		[InlineData(5, 1)]
		[InlineData(9, 1)]
		[InlineData(10, 2)]
		[InlineData(14, 2)]
		public void SpansAGap(int gap, int posts)
		{
			HarborBridges bridges = Plan(new[] { Vector2Int.zero, new Vector2Int(0, 3 + gap) }, out HashSet<Vector2Int> covered, new[] { new[] { 0 }, new[] { 2 } });
			Assert.Equal(gap, bridges.Tiles.Count);
			Assert.Equal(posts, bridges.Tiles.Count((HarborBridges.Tile tile) => tile.Post));
			Assert.Empty(bridges.Unreached);
			CheckRules(bridges, covered);
		}

		/// <summary>
		/// Checks that where the bridges of three buildings meet, there's a crossroads only when they're all long enough
		/// </summary>
		/// <param name="ahead">How many tiles the first building is from where they meet</param>
		/// <param name="aside">How many tiles the two to its sides are</param>
		/// <param name="post">Whether there's a crossroads</param>
		[Theory]
		[InlineData(1, 1, false)]
		[InlineData(2, 1, false)]
		[InlineData(1, 2, false)]
		[InlineData(2, 2, true)]
		[InlineData(3, 4, true)]
		public void MeetsAtACrossroadsWhenLongEnough(int ahead, int aside, bool post)
		{
			Vector2Int[] lows = { Vector2Int.zero, new Vector2Int(-2 - aside, -2 - ahead), new Vector2Int(2 + aside, -2 - ahead) };
			Vector2Int meet = new Vector2Int(1, -1 - ahead);
			HarborBridges bridges = Plan(lows, out HashSet<Vector2Int> covered, new[] { new[] { 2 }, new[] { 1 }, new[] { 3 } }, (Vector2Int spot) => spot.x != meet.x && spot.y != meet.y);
			CheckRules(bridges, covered);
			Assert.Empty(bridges.Unreached);
			Assert.Equal(ahead + aside * 2 + 1, bridges.Tiles.Count);
			Assert.Equal((post ? 1 : 0), bridges.Tiles.Count((HarborBridges.Tile tile) => tile.Post));
			Assert.Equal(post, bridges.Tiles.Find((HarborBridges.Tile tile) => tile.Spot == meet).Post);
		}

		/// <summary>
		/// Checks that none of the decks' and bridges' pieces break under the game's support rules, in many made-up
		/// harbors of Bases turned different ways
		/// </summary>
		[Fact]
		public void EveryPieceIsHeldUp()
		{
			Dictionary<string, List<VillageBlueprints.Part>> parts = new[] { "Base_3x3", "Base_2x2", "Bridge", "Bridge_Crossroads" }.ToDictionary((string name) => name, HarborTryCommand.ReadParts);
			for (int seed = 0; seed < 30; seed++)
			{
				System.Random random = new System.Random(seed);
				List<HarborPlot> plots = new List<HarborPlot>();
				while (plots.Count < 2 + seed % 5)
				{
					Vector2Int low = new Vector2Int(random.Next(-9, 10), random.Next(-16, 1));
					if (plots.TrueForAll((HarborPlot other) => Mathf.Abs(other.Low.x - low.x) >= 4 || Mathf.Abs(other.Low.y - low.y) >= 4))
					{
						plots.Add(new HarborPlot(HarborDeck.Find(parts[((random.Next(3) == 0) ? "Base_2x2" : "Base_3x3")]), low, random.Next(4), (string text) => null));
					}
				}
				HarborTryLayout layout = HarborTryLayout.Joined(plots, parts["Bridge"], parts["Bridge_Crossroads"], (string text) => false, out HarborBridges bridges);
				Assert.NotEmpty(bridges.Tiles);
				Assert.Empty(HarborSupport.Breaking(layout.Parts));
			}
		}

		/// <summary>
		/// Makes a Base_2x2 with a Bridge sign in the middle of sides, each on a pole lower down
		/// </summary>
		/// <param name="outward">The ways out at the signs</param>
		/// <returns>The deck</returns>
		private static HarborDeck CenteredBase(params Vector3[] outward)
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts("Base_2x2");
			HarborDeck plain = HarborDeck.Find(parts);
			Vector3 middle = (plain.Low + plain.High) / 2f;
			middle.y = plain.Top;
			foreach (Vector3 way in outward)
			{
				parts.Add(new VillageBlueprints.Part { Prefab = "sign", Position = middle + way * 5.7f + Vector3.up * 1.6f, Rotation = HarborTryLayout.Turn(Vector3.forward, way), Text = "Bridge" });
				parts.Add(new VillageBlueprints.Part { Prefab = "wood_pole2", Position = middle + way * 5.5f + Vector3.up * 0.3f, Rotation = Quaternion.identity, Text = "" });
			}
			return(HarborDeck.Find(parts));
		}

		/// <summary>
		/// Checks that signs in the middle of opposite sides of a Base_2x2 get bridges centered on it that meet its edge,
		/// whichever way it's turned, are held up as far as Reach, and that the signs and poles are taken away
		/// </summary>
		/// <param name="alongX">Whether the signs face along x rather than z</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void MiddleSignsCenterTheBridge(bool alongX)
		{
			Vector3 way = (alongX ? Vector3.right : Vector3.forward);
			HarborDeck deck = CenteredBase(way, -way);
			HarborDeck tile = HarborDeck.Find(HarborTryCommand.ReadParts("Bridge"));
			Assert.True(deck.Centered);
			Assert.DoesNotContain(deck.Parts, (VillageBlueprints.Part part) => part.Prefab == "sign" || part.Prefab == "wood_pole2");
			for (int quarters = 0; quarters < 4; quarters++)
			{
				HarborPlot plot = new HarborPlot(deck, new Vector2Int(-2, 5), quarters, (string text) => null);
				Assert.Equal(6, plot.Size.x * plot.Size.y);
				Assert.Equal(6, plot.Covered.Count);
				List<HarborBridges.Door> doors = plot.Doors(0);
				Assert.Equal(2, doors.Count);
				List<VillageBlueprints.Part> parts = Placed(plot);
				for (int i = 0; i < doors.Count; i++)
				{
					Vector3 center = new Vector3(doors[i].Tile.x + 0.5f, 0f, doors[i].Tile.y + 0.5f) * HarborDeck.Tile;
					Vector3 outward = HarborPlot.WayOf(doors[i].Way);
					Assert.True(Vector3.Distance(center, plot.Spot + outward * 9f) < 0.05f);
					Assert.True(Vector3.Distance(center, plot.At(deck.Joints[i].Spot) + outward * 3f) < 0.05f);
					int turn = ((Mathf.Abs(Vector3.Dot(tile.Along, outward)) > 0.5f) ? 0 : 1);
					for (int step = 0; step < HarborBridges.Reach; step++)
					{
						parts.AddRange(Placed(new HarborPlot(tile, doors[i].Tile + HarborBridges.Ways[doors[i].Way] * step, turn, (string text) => null)));
					}
				}
				Assert.Empty(HarborSupport.Breaking(parts));
			}
		}

		/// <summary>
		/// Checks that a Base_2x2 with signs in the middle of sides next to each other keeps its bridges on its tiles
		/// </summary>
		[Fact]
		public void MiddleSignsAroundACornerStayOnTheTiles()
		{
			HarborDeck deck = CenteredBase(Vector3.right, Vector3.forward);
			Assert.False(deck.Centered);
			HarborPlot plot = new HarborPlot(deck, Vector2Int.zero, 0, (string text) => null);
			Assert.Equal(new Vector2Int(2, 2), plot.Size);
			Assert.Equal(2, plot.Doors(0).Count);
		}

		/// <summary>
		/// Checks that a Base_2x2 with a centered bridge is joined to a Base_3x3 off to its side, with every piece held up
		/// </summary>
		[Fact]
		public void CenteredBridgesJoinOtherBuildings()
		{
			Dictionary<string, List<VillageBlueprints.Part>> parts = new[] { "Base_3x3", "Bridge", "Bridge_Crossroads" }.ToDictionary((string name) => name, HarborTryCommand.ReadParts);
			for (int quarters = 0; quarters < 4; quarters++)
			{
				List<HarborPlot> plots = new List<HarborPlot>
				{
					new HarborPlot(HarborDeck.Find(parts["Base_3x3"]), Vector2Int.zero, 0, (string text) => null),
					new HarborPlot(CenteredBase(Vector3.back), new Vector2Int(5, 7), quarters, (string text) => null)
				};
				HarborTryLayout layout = HarborTryLayout.Joined(plots, parts["Bridge"], parts["Bridge_Crossroads"], (string text) => false, out HarborBridges bridges);
				Assert.Empty(bridges.Unreached);
				Assert.Contains(bridges.Tiles, (HarborBridges.Tile tile) => tile.Buildings.Contains(1));
				Assert.Empty(HarborSupport.Breaking(layout.Parts));
			}
		}

		/// <summary>
		/// Checks how far a bridge holds from the middle of a Base's side with the far end open, or joined to another Base,
		/// which HarborBridges.Reach goes by
		/// </summary>
		[Fact]
		public void BridgesHoldAsFarAsReach()
		{
			HarborDeck deck = HarborDeck.Find(HarborTryCommand.ReadParts("Base_3x3"));
			HarborDeck tile = HarborDeck.Find(HarborTryCommand.ReadParts("Bridge"));
			for (int length = 1; length <= HarborBridges.Reach * 2 + 2; length++)
			{
				HarborPlot near = new HarborPlot(deck, Vector2Int.zero, 0, (string text) => null);
				HarborPlot far = new HarborPlot(deck, new Vector2Int(0, 3 + length), 0, (string text) => null);
				List<VillageBlueprints.Part> open = Placed(near);
				for (int i = 0; i < length; i++)
				{
					open.AddRange(Placed(new HarborPlot(tile, new Vector2Int(1, 3 + i), 0, (string text) => null)));
				}
				Assert.Equal(length <= HarborBridges.Reach, HarborSupport.Breaking(open).Count == 0);
				Assert.Equal(length <= HarborBridges.Reach * 2, HarborSupport.Breaking(open.Concat(Placed(far)).ToList()).Count == 0);
			}
		}

		/// <summary>
		/// Lists a building's pieces where they stand in the harbor
		/// </summary>
		/// <param name="plot">The building</param>
		/// <returns>The pieces</returns>
		private static List<VillageBlueprints.Part> Placed(HarborPlot plot)
		{
			return(plot.Deck.Parts.ConvertAll((VillageBlueprints.Part part) => new VillageBlueprints.Part { Prefab = part.Prefab, Position = plot.At(part.Position), Rotation = plot.Turn * part.Rotation, Text = part.Text }));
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
		/// Checks that the Smithy, a 3x3 deck with a 2x2 centered on two opposite sides, lines up with the harbor's grid
		/// whichever way it's turned, gets a bridge in the middle of each of its other two sides, and holds up alone and with
		/// those bridges
		/// </summary>
		[Fact]
		public void SmithyStandsBetweenItsBridges()
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts("Smithy");
			HarborDeck deck = HarborDeck.Find(parts);
			Assert.Equal(2, deck.Joints.Count);
			Assert.All(deck.Joints, (HarborDeck.Joint joint) =>
			{
				Assert.Equal(0f, joint.Spot.x, 3);
				Assert.Equal(9f, Mathf.Abs(joint.Spot.z), 3);
			});
			for (int quarters = 0; quarters < 4; quarters++)
			{
				HarborPlot plot = new HarborPlot(deck, Vector2Int.zero, quarters, (string text) => null);
				Assert.Equal(((quarters % 2 == 0) ? new Vector2Int(7, 3) : new Vector2Int(3, 7)), plot.Size);
				Assert.Equal(2, plot.Doors(0).Select((HarborBridges.Door door) => door.Way).Distinct().Count());
			}
			Assert.Empty(HarborSupport.Breaking(parts));
			Assert.Empty(HarborSupport.Breaking(HarborTryLayout.Alone(parts, HarborTryCommand.ReadParts("Bridge"), (string text) => false).Parts));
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
			List<HarborPlot> plots = HarborTryCommand.Plots(parts, HarborTryCommand.PlainHarbor, (string text) => null);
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
			Assert.Empty(HarborSupport.Breaking(layout.Parts));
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
