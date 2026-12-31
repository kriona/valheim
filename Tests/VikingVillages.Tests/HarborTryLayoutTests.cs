using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how harbor buildings, bridges and boats are laid out, from the blueprints themselves
	/// </summary>
	public class HarborTryLayoutTests
	{
		/// <summary>
		/// Lays out two Roosts joined by a bridge, with a boat moored at the first
		/// </summary>
		/// <returns>The layout</returns>
		private static HarborTryLayout Layout()
		{
			return(HarborTryLayout.Make(WithKarve(HarborTryCommand.ReadParts("Roost")), HarborTryCommand.ReadParts("Roost"), HarborTryCommand.ReadParts("Bridge"), (string text) => text == "Karve"));
		}

		/// <summary>
		/// Adds a sign reading Karve on a wood pole to Base or the Roost, at its deck's low z edge
		/// </summary>
		/// <param name="parts">The building's pieces</param>
		/// <returns>The pieces</returns>
		private static List<VillageBlueprints.Part> WithKarve(List<VillageBlueprints.Part> parts)
		{
			parts.Add(new VillageBlueprints.Part { Prefab = "sign", Position = new Vector3(-0.5f, 1.65f, -8.4f), Rotation = HarborTryLayout.Turn(Vector3.forward, Vector3.back), Text = "Karve" });
			parts.Add(new VillageBlueprints.Part { Prefab = "wood_pole2", Position = new Vector3(-0.5f, 1f, -8.15f), Rotation = Quaternion.identity, Text = "" });
			return(parts);
		}

		/// <summary>
		/// Checks that the Gate and the Roost stand 18 meters apart with the bridge between them, the Gate's stairs coming
		/// down along z on the far side from the bridge and only its landing past the shore
		/// </summary>
		[Fact]
		public void TheGateJoinsTheRoost()
		{
			List<VillageBlueprints.Part> gate = HarborTryCommand.ReadParts("Gate");
			List<VillageBlueprints.Part> roost = HarborTryCommand.ReadParts("Roost");
			List<VillageBlueprints.Part> tile = HarborTryCommand.ReadParts("Bridge");
			HarborTryLayout layout = HarborTryLayout.Make(gate, roost, tile, (string text) => false);
			Assert.Equal(gate.Count - 10 + roost.Count - 10 + 3 * tile.Count, layout.Parts.Count);
			Assert.DoesNotContain(layout.Parts, (VillageBlueprints.Part part) => part.Prefab == "sign" || part.Prefab == "wood_pole2");
			Assert.InRange(layout.Shore - layout.Min.z, 53.5f, 56f);
			Assert.InRange(layout.Max.z - layout.Shore, 13f, 15f);
			Assert.All(HarborStairs.Find(layout.Parts), (HarborStairs stair) => Assert.True(Vector3.Distance(stair.Outward, Vector3.forward) < 0.001f));
		}

		/// <summary>
		/// Checks that the Gate's Idle signs mark 4 spots for the Watch, 2 on its deck and 2 upstairs, all facing land
		/// </summary>
		[Fact]
		public void TheGateMarksTheWatchsSpots()
		{
			HarborDeck deck = HarborDeck.Find(HarborTryCommand.ReadParts("Gate"));
			Vector3 inland = HarborStairs.Find(deck.Parts)[0].Outward;
			Assert.Equal(4, deck.IdleSpots.Count);
			Assert.All(deck.IdleSpots, (KeyValuePair<Vector3, Quaternion> spot) => Assert.True(Vector3.Dot(spot.Value * Vector3.forward, inland) > 0.99f));
			Assert.Equal(2, deck.IdleSpots.FindAll((KeyValuePair<Vector3, Quaternion> spot) => Mathf.Abs(spot.Key.y - deck.Top) < 0.1f).Count);
			Assert.Equal(2, deck.IdleSpots.FindAll((KeyValuePair<Vector3, Quaternion> spot) => spot.Key.y > deck.Top + 3f).Count);
		}

		/// <summary>
		/// Checks that the Roost's Valkyrie and Landing signs are taken away with their poles, whatever case they're
		/// written in, and other signs stay
		/// </summary>
		[Fact]
		public void TakesTheRoostsSignsAway()
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts("Roost");
			Assert.Equal(5, parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "sign").Count);
			parts.Add(new VillageBlueprints.Part { Prefab = "sign", Position = new Vector3(4f, 1f, 0f), Rotation = Quaternion.identity, Text = " valkyrie " });
			parts.Add(new VillageBlueprints.Part { Prefab = "sign", Position = new Vector3(-4f, 1f, 0f), Rotation = Quaternion.identity, Text = "Welcome" });
			HarborTryLayout layout = HarborTryLayout.Alone(parts, null, (string text) => false);
			Assert.Equal("Welcome", Assert.Single(layout.Parts, (VillageBlueprints.Part part) => part.Prefab == "sign").Text);
			Assert.Equal(parts.Count - 11, layout.Parts.Count);
			Assert.Empty(HarborDeck.Find(parts).Joints);
		}

		/// <summary>
		/// Checks that beams run under the whole length of the layout, each meeting the next, along both sides of the
		/// bridge
		/// </summary>
		[Fact]
		public void BeamsMeetFromEndToEnd()
		{
			List<VillageBlueprints.Part> parts = Layout().Parts;
			foreach (float z in new[] { 6f, 10.2f })
			{
				for (int i = 0; i < 9; i++)
				{
					Vector3 spot = new Vector3(i * 6f, -1.2f, z);
					Assert.Contains(parts, (VillageBlueprints.Part part) => part.Prefab.Contains("eam") && Vector3.Distance(part.Position, spot) < 0.05f);
				}
			}
		}

		/// <summary>
		/// Checks that every blueprint's planks lie level, their tops at 0
		/// </summary>
		[Fact]
		public void DecksAreLevel()
		{
			List<VillageBlueprints.Part> planks = Layout().Parts.FindAll((VillageBlueprints.Part part) => (part.Prefab == "dvergrprops_wood_beam" || part.Prefab == "DvergrWoodBeamLarge") && Mathf.Abs(part.Position.y + 0.4f) < 0.05f);
			Assert.Equal(54 + 18 + 54, planks.Count);
		}

		/// <summary>
		/// Checks that each building's 4 pillars end about 13 meters under the decks
		/// </summary>
		[Fact]
		public void FindsThePillarsFeet()
		{
			List<Vector3> feet = Layout().Feet;
			Assert.Equal(8, feet.Count);
			Assert.All(feet, (Vector3 foot) => Assert.InRange(foot.y, -13.7f, -12.7f));
		}

		/// <summary>
		/// Checks that the ground is raised level under all of each building on pillars, to just over their feet, and left
		/// alone under a bridge
		/// </summary>
		/// <param name="name">The blueprint</param>
		[Theory]
		[InlineData("Base_3x3")]
		[InlineData("Base_2x2")]
		[InlineData("Base_Extension_3x3")]
		[InlineData("Base_Extension_2x2")]
		[InlineData("Roost")]
		[InlineData("Bridge_Crossroads")]
		public void RaisesTheGroundUnderAWholeBuilding(string name)
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts(name), null, (string text) => false);
			Vector3 origin = new Vector3(200f, 34f, -300f);
			Quaternion turn = HarborTryLayout.Turn(Vector3.forward, HarborTryLayout.HammerWay(new Vector3(0.4f, 0f, 0.9f)));
			List<RaisedGround.Mound> mounds = layout.Mounds(origin, turn);
			float height = origin.y + layout.Feet[0].y + 0.5f;
			Assert.All(mounds, (RaisedGround.Mound mound) => Assert.Equal(height, mound.Height, 2));
			Assert.All(layout.Parts, (VillageBlueprints.Part part) =>
			{
				Vector3 spot = origin + turn * part.Position - mounds[0].Center;
				Assert.Equal(0f, mounds[0].Outside(spot.x, spot.z));
			});
			Assert.Empty(HarborTryLayout.Alone(HarborTryCommand.ReadParts("Bridge"), null, (string text) => false).Mounds(origin, turn));
		}

		/// <summary>
		/// Checks that no blueprint's raised ground comes nearer the surface than a boat needs or than it takes to jump in
		/// safely from a deck
		/// </summary>
		[Fact]
		public void KeepsRaisedGroundDeepUnderWater()
		{
			foreach (string name in HarborTryCommand.Words().Except(HarborTryCommand.OtherWords))
			{
				HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts(name), null, (string text) => false);
				Assert.All(layout.Mounds(Vector3.up * HarborDeck.DeckAbove, Quaternion.identity), (RaisedGround.Mound mound) => Assert.True(mound.Height < -3f, name + " raises the ground to " + mound.Height));
			}
		}

		/// <summary>
		/// Checks that the ground under the Gate is level under its deck, as deep as its longest pillars reach, and only
		/// comes higher around its shorter ones
		/// </summary>
		[Fact]
		public void RaisesTheGateByItsLongestPillars()
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Gate"), null, (string text) => false);
			List<RaisedGround.Mound> mounds = layout.Mounds(Vector3.zero, Quaternion.identity);
			Assert.Equal(layout.Feet.Min((Vector3 foot) => foot.y) + 0.5f, mounds[0].Height, 3);
			Assert.InRange(mounds[0].Half.x, 9f, 12f);
			Assert.InRange(mounds[0].Half.y, 9f, 12f);
			Assert.Equal(layout.Feet.Count + 1, mounds.Count);
			Assert.Equal(15, mounds.FindAll((RaisedGround.Mound mound) => mound.Height > mounds[0].Height + 1f).Count);
		}

		/// <summary>
		/// Checks that each Base stands alone with every piece it's drawn with, its planks level at 0 and its 4 pillars
		/// ending about 13 meters under them
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <param name="planks">How many walking beams it has</param>
		[Theory]
		[InlineData("Base_3x3", 54)]
		[InlineData("Base_2x2", 24)]
		public void BasesStandAlone(string name, int planks)
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts(name);
			HarborTryLayout layout = HarborTryLayout.Alone(parts, null, (string text) => false);
			Assert.Equal(parts.Count, layout.Parts.Count);
			Assert.Equal(planks, layout.Parts.FindAll((VillageBlueprints.Part part) => (part.Prefab == "dvergrprops_wood_beam" || part.Prefab == "DvergrWoodBeamLarge") && Mathf.Abs(part.Position.y + 0.4f) < 0.05f).Count);
			Assert.Equal(4, layout.Feet.Count);
			Assert.All(layout.Feet, (Vector3 foot) => Assert.InRange(foot.y, -13.7f, -12.7f));
		}

		/// <summary>
		/// Checks that the Bases, their extensions, Roost, Bridge and Bridge_Crossroads are built on the same grid of 6 meter
		/// tiles, whichever way each was turned when it was saved - their walking beams 1 meter apart, their support beams
		/// 4.2 meters apart and centered under each tile, touching the walking beams
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <param name="tiles">How many tiles it is on a side</param>
		[Theory]
		[InlineData("Base_3x3", 3)]
		[InlineData("Base_2x2", 2)]
		[InlineData("Base_Extension_3x3", 3)]
		[InlineData("Base_Extension_2x2", 2)]
		[InlineData("Roost", 3)]
		[InlineData("Bridge", 1)]
		[InlineData("Bridge_Crossroads", 1)]
		public void DecksShareOneGrid(string name, int tiles)
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts(name);
			HarborDeck deck = HarborDeck.Find(parts);
			Vector3 across = new Vector3(deck.Along.z, 0f, deck.Along.x);
			List<VillageBlueprints.Part> beams = parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "dvergrprops_wood_beam" || part.Prefab == "DvergrWoodBeamLarge");
			// Where each beam is along the support beams and across them, from the corner of the first tile
			List<Vector3> spots = beams.ConvertAll((VillageBlueprints.Part beam) => new Vector3(Vector3.Dot(beam.Position - deck.Low, deck.Along) + 3f, beam.Position.y - deck.Low.y, Vector3.Dot(beam.Position - deck.Low, across) + 0.9f));
			List<Vector3> expected = new List<Vector3>();
			for (int x = 0; x < tiles; x++)
			{
				for (int z = 0; z < tiles; z++)
				{
					Vector3 corner = new Vector3(x * 6f, 0f, z * 6f);
					expected.Add(corner + new Vector3(3f, 0f, 0.9f));
					expected.Add(corner + new Vector3(3f, 0f, 5.1f));
					for (int i = 0; i < 6; i++)
					{
						expected.Add(corner + new Vector3(0.5f + i, 0.8f, 3f));
					}
				}
			}
			Assert.Equal(expected.Count, beams.Count);
			Assert.All(expected, (Vector3 spot) => Assert.Single(spots, (Vector3 beam) => Vector3.Distance(beam, spot) < 0.001f));
		}

		/// <summary>
		/// Reads a Mistlands blueprint's snap points, which PlanBuild places it by
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <returns>The points, in the blueprint's space</returns>
		private static List<Vector3> SnapPoints(string name)
		{
			string resource = VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder).Find((string path) => path.Replace('\\', '/').EndsWith("/Mistlands/" + name + ".blueprint"));
			return(VillageBlueprints.ReadResource(resource).SkipWhile((string line) => line != "#SnapPoints").Skip(1).TakeWhile((string line) => !line.StartsWith("#")).Select((string line) =>
			{
				float[] numbers = line.Split(';').Select((string number) => float.Parse(number, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
				return(new Vector3(numbers[0], numbers[1], numbers[2]));
			}).ToList());
		}

		/// <summary>
		/// Checks that a blueprint joined to one already built, by any side of each, has a snap point where a large beam
		/// of the other ends, with that beam as near its origin as the game looks for snap points
		/// </summary>
		/// <param name="placed">The blueprint being placed</param>
		/// <param name="standing">The one already built</param>
		[Theory]
		[InlineData("Base_3x3", "Base_3x3")]
		[InlineData("Base_3x3", "Bridge")]
		[InlineData("Base_3x3", "Bridge_Crossroads")]
		[InlineData("Roost", "Base_3x3")]
		[InlineData("Roost", "Roost")]
		[InlineData("Roost", "Bridge")]
		[InlineData("Roost", "Bridge_Crossroads")]
		[InlineData("Base_3x3", "Roost")]
		[InlineData("Bridge", "Roost")]
		[InlineData("Bridge_Crossroads", "Roost")]
		[InlineData("Bridge", "Base_3x3")]
		[InlineData("Bridge", "Bridge")]
		[InlineData("Bridge", "Bridge_Crossroads")]
		[InlineData("Bridge_Crossroads", "Base_3x3")]
		[InlineData("Bridge_Crossroads", "Bridge")]
		[InlineData("Bridge_Crossroads", "Bridge_Crossroads")]
		[InlineData("Base_2x2", "Base_2x2")]
		[InlineData("Base_2x2", "Base_3x3")]
		[InlineData("Base_2x2", "Roost")]
		[InlineData("Base_2x2", "Bridge")]
		[InlineData("Base_2x2", "Bridge_Crossroads")]
		[InlineData("Base_3x3", "Base_2x2")]
		[InlineData("Roost", "Base_2x2")]
		[InlineData("Bridge", "Base_2x2")]
		[InlineData("Bridge_Crossroads", "Base_2x2")]
		[InlineData("Base_Extension_3x3", "Base_3x3")]
		[InlineData("Base_Extension_2x2", "Base_2x2")]
		[InlineData("Refinery", "Base_3x3")]
		[InlineData("Refinery", "Bridge")]
		[InlineData("Bridge", "Refinery")]
		public void SnapsTogetherByAnySide(string placed, string standing)
		{
			Vector3[] ways = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
			AssertSnaps(placed, ways, standing, ways);
		}

		/// <summary>
		/// Checks that a Base's extension, whichever way it was turned when it was saved, is the Base without the posts at
		/// the 2 corners of one side its walking beams end at, so it joins there onto the posts of the Base it extends
		/// </summary>
		/// <param name="name">The extension's blueprint</param>
		/// <param name="extended">The Base's</param>
		/// <param name="edge">How far the posts are from the deck's middle each way, in meters</param>
		[Theory]
		[InlineData("Base_Extension_3x3", "Base_3x3", 9f)]
		[InlineData("Base_Extension_2x2", "Base_2x2", 6f)]
		public void ExtensionsLeaveOneSideToTheBase(string name, string extended, float edge)
		{
			List<VillageBlueprints.Part> extension = HarborTryCommand.ReadParts(name);
			List<VillageBlueprints.Part> whole = HarborTryCommand.ReadParts(extended);
			List<VillageBlueprints.Part> missing = whole;
			foreach (Vector3 way in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
			{
				Vector3 right = new Vector3(way.z, 0f, -way.x);
				List<VillageBlueprints.Part> left = whole.FindAll((VillageBlueprints.Part part) => !extension.Exists((VillageBlueprints.Part other) => other.Prefab == part.Prefab && Vector3.Distance(right * other.Position.x + Vector3.up * other.Position.y + way * other.Position.z, part.Position) < 0.01f));
				missing = ((left.Count < missing.Count) ? left : missing);
			}
			Assert.Equal(whole.Count - extension.Count, missing.Count);
			Assert.Equal(14, missing.Count);
			VillageBlueprints.Part plank = whole.Find((VillageBlueprints.Part part) => part.Prefab == "DvergrWoodBeamLarge" && Mathf.Abs(part.Position.y + 0.4f) < 0.01f);
			Vector3 along = plank.Rotation * Vector3.right;
			float side = Vector3.Dot(missing[0].Position, along);
			Assert.Equal(edge, Mathf.Abs(side), 2);
			Assert.All(missing, (VillageBlueprints.Part part) => Assert.Equal(side, Vector3.Dot(part.Position, along), 2));
			Assert.All(missing, (VillageBlueprints.Part part) => Assert.Equal(edge, Mathf.Abs(Vector3.Dot(part.Position, new Vector3(along.z, 0f, along.x))), 2));
		}

		/// <summary>
		/// Checks that the Gate has snap points on the side with its Bridge sign and no other
		/// </summary>
		[Fact]
		public void TheGateSnapsOnlyByItsBridgeSide()
		{
			HarborDeck.Joint joint = Assert.Single(HarborDeck.Find(HarborTryCommand.ReadParts("Gate")).Joints);
			List<Vector3> points = SnapPoints("Gate");
			Assert.Equal(6, points.Count);
			Assert.All(points, (Vector3 point) => Assert.InRange(Vector3.Dot(point - joint.Spot, joint.Outward), -0.01f, 0.01f));
		}

		/// <summary>
		/// Checks that the Gate's bridge side joins any side of what's already built, and the other way around
		/// </summary>
		/// <param name="other">The blueprint it's joined to</param>
		[Theory]
		[InlineData("Base_3x3")]
		[InlineData("Base_2x2")]
		[InlineData("Roost")]
		[InlineData("Bridge")]
		[InlineData("Bridge_Crossroads")]
		public void TheGateSnapsToAnySide(string other)
		{
			Vector3[] ways = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
			Vector3[] bridge = { HarborDeck.Find(HarborTryCommand.ReadParts("Gate")).Joints[0].Outward };
			AssertSnaps("Gate", bridge, other, ways);
			AssertSnaps(other, ways, "Gate", bridge);
		}

		/// <summary>
		/// Checks that the sides of a building with Bridge signs join a bridge already built, and the other way around
		/// </summary>
		/// <param name="building">The building's blueprint</param>
		/// <param name="bridge">The bridge's</param>
		[Theory]
		[InlineData("City_Dock", "Bridge")]
		[InlineData("City_Dock", "Bridge_Crossroads")]
		[InlineData("Visitors_Dock", "Bridge")]
		[InlineData("Visitors_Dock", "Bridge_Crossroads")]
		[InlineData("Smithy", "Bridge")]
		[InlineData("Smithy", "Bridge_Crossroads")]
		public void ABuildingsBridgeSidesSnap(string building, string bridge)
		{
			Vector3[] ways = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
			Vector3[] sides = HarborDeck.Find(HarborTryCommand.ReadParts(building)).Joints.Select((HarborDeck.Joint joint) => joint.Outward).ToArray();
			AssertSnaps(building, sides, bridge, ways);
			AssertSnaps(bridge, ways, building, sides);
		}

		/// <summary>
		/// Checks that a blueprint joined to one already built has a snap point where a large beam of the other ends, with
		/// that beam as near its origin as the game looks for snap points
		/// </summary>
		/// <param name="placed">The blueprint being placed</param>
		/// <param name="sides">The sides of it to join</param>
		/// <param name="standing">The one already built</param>
		/// <param name="others">The sides of that one to join</param>
		private static void AssertSnaps(string placed, Vector3[] sides, string standing, Vector3[] others)
		{
			List<Vector3> points = SnapPoints(placed);
			HarborDeck placedDeck = HarborDeck.Find(HarborTryCommand.ReadParts(placed));
			HarborDeck standingDeck = HarborDeck.Find(HarborTryCommand.ReadParts(standing));
			List<Vector3> ends = new List<Vector3>();
			foreach (VillageBlueprints.Part beam in standingDeck.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "DvergrWoodBeamLarge"))
			{
				ends.Add(beam.Position + beam.Rotation * Vector3.right * 3f);
				ends.Add(beam.Position - beam.Rotation * Vector3.right * 3f);
			}
			foreach (Vector3 side in sides)
			{
				foreach (Vector3 other in others)
				{
					HarborDeck.Joint from = placedDeck.MiddleOf(side);
					HarborDeck.Joint to = standingDeck.MiddleOf(other);
					Quaternion turn = HarborTryLayout.Turn(from.Outward, -to.Outward);
					Vector3 origin = to.Spot - turn * from.Spot;
					Assert.Contains(points, (Vector3 point) => ends.Exists((Vector3 end) => Vector3.Distance(origin + turn * point, end) < 0.01f && Vector3.Distance(origin, end) < 10f));
				}
			}
		}

		/// <summary>
		/// Checks that the beams under a bridge run along it whichever way its blueprint was turned when it was saved
		/// </summary>
		/// <param name="turned">Whether it's turned a quarter from how it's saved</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void BridgeBeamsRunAlongIt(bool turned)
		{
			List<VillageBlueprints.Part> tile = HarborTryCommand.ReadParts("Bridge");
			if (turned)
			{
				Quaternion quarter = HarborTryLayout.Turn(Vector3.forward, Vector3.right);
				tile = tile.ConvertAll((VillageBlueprints.Part part) => new VillageBlueprints.Part { Prefab = part.Prefab, Position = quarter * part.Position, Rotation = quarter * part.Rotation, Text = part.Text });
			}
			HarborTryLayout layout = HarborTryLayout.Make(HarborTryCommand.ReadParts("Roost"), HarborTryCommand.ReadParts("Roost"), tile, (string text) => false);
			foreach (float x in new[] { 18f, 24f, 30f })
			{
				foreach (float z in new[] { 6f, 10.2f })
				{
					Assert.Single(layout.Parts, (VillageBlueprints.Part part) => part.Prefab.Contains("eam") && Vector3.Distance(part.Position, new Vector3(x, -1.2f, z)) < 0.05f);
				}
			}
		}

		/// <summary>
		/// Checks that bridges leaving a crossroads by all four sides are centered on it, end where it does and have no
		/// beams laid through its own
		/// </summary>
		[Fact]
		public void BridgesLeaveACrossroadsOnEverySide()
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts("Bridge_Crossroads");
			int drawn = parts.Count;
			HarborDeck plain = HarborDeck.Find(parts);
			Vector3 middle = (plain.Low + plain.High) / 2f;
			middle.y = plain.Top;
			Vector3[] ways = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
			foreach (Vector3 way in ways)
			{
				parts.Add(new VillageBlueprints.Part { Prefab = "sign", Position = middle + Vector3.up * 1.4f + way * 2.5f, Rotation = HarborTryLayout.Turn(Vector3.forward, way), Text = "Bridge" });
			}
			HarborDeck deck = HarborDeck.Find(parts);
			Assert.Equal(4, deck.Joints.Count);
			for (int i = 0; i < ways.Length; i++)
			{
				Assert.True(Vector3.Distance(deck.Joints[i].Spot, middle + ways[i] * 3f) < 0.01f);
			}
			List<VillageBlueprints.Part> tile = HarborTryCommand.ReadParts("Bridge");
			HarborTryLayout layout = HarborTryLayout.Alone(parts, tile, (string text) => false);
			Assert.Equal(drawn + 4 * tile.Count, layout.Parts.Count);
			Assert.Equal(1, MostInOnePlace(layout));
			Assert.Equal(4, layout.Feet.Count);
		}

		/// <summary>
		/// Checks that a building alone with no Bridge sign gets the start of a bridge at the middle of all 4 sides, none
		/// laid through its own beams - lined up with a tile next to the middle on a side with two
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <param name="reach">How far the deck's edge is from its middle, in meters</param>
		/// <param name="aside">How far along the edge from its middle the bridge starts, in meters</param>
		[Theory]
		[InlineData("Base_3x3", 9f, 0f)]
		[InlineData("Base_2x2", 6f, 3f)]
		[InlineData("Roost", 9f, 0f)]
		public void WithNoSignEverySideStartsABridge(string name, float reach, float aside)
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts(name);
			List<VillageBlueprints.Part> tile = HarborTryCommand.ReadParts("Bridge");
			HarborTryLayout layout = HarborTryLayout.Alone(parts, tile, (string text) => false);
			HarborDeck deck = HarborDeck.Find(parts);
			Assert.Equal(HarborTryLayout.Alone(parts, null, (string text) => false).Parts.Count + 4 * tile.Count, layout.Parts.Count);
			Assert.Equal(1, MostInOnePlace(layout));
			Vector3 middle = (deck.Low + deck.High) / 2f;
			middle.y = deck.Top;
			Assert.Equal(4, deck.Connections.Count);
			Assert.All(deck.Connections, (HarborDeck.Joint joint) => Assert.InRange(Vector3.Distance(joint.Spot, middle + joint.Outward * reach), aside - 0.01f, aside + 0.01f));
		}

		/// <summary>
		/// Checks that a building with no Bridge sign starts none where its boat is moored
		/// </summary>
		[Fact]
		public void StartsNoBridgeThroughABoat()
		{
			List<VillageBlueprints.Part> parts = WithKarve(HarborTryCommand.ReadParts("Base_3x3"));
			List<VillageBlueprints.Part> tile = HarborTryCommand.ReadParts("Bridge");
			HarborTryLayout layout = HarborTryLayout.Alone(parts, tile, (string text) => text == "Karve");
			Assert.Single(layout.Berths);
			Assert.Equal(parts.Count - 2 + 3 * tile.Count, layout.Parts.Count);
		}

		/// <summary>
		/// Checks that a building alone gets the start of a bridge at its Bridge sign and none anywhere else
		/// </summary>
		[Fact]
		public void OneAloneStartsABridgeAtItsSign()
		{
			List<VillageBlueprints.Part> tile = HarborTryCommand.ReadParts("Bridge");
			int drawn = HarborTryCommand.ReadParts("Base_3x3").Count;
			HarborTryLayout layout = HarborTryLayout.Alone(WithBridge(HarborTryCommand.ReadParts("Base_3x3"), 9f, 0f, Vector3.right), tile, (string text) => false);
			Assert.Equal(drawn + tile.Count, layout.Parts.Count);
			Assert.InRange(MostInOnePlace(layout), 1, 1);
		}

		/// <summary>
		/// Checks that the command takes the Mistlands' blueprints by name, and clear
		/// </summary>
		[Fact]
		public void TakesTheBlueprintsByName()
		{
			List<string> words = HarborTryCommand.Words();
			Assert.Contains("Base_3x3", words);
			Assert.Contains("clear", words);
			Assert.Contains("sail", words);
			Assert.Contains("fish", words);
			Assert.DoesNotContain(words, (string word) => word.Contains("/") || word.Contains("."));
		}

		/// <summary>
		/// Checks that the Karve sign and its pole are taken away for a berth at the deck's low z edge, its bow away from
		/// the bridge
		/// </summary>
		[Fact]
		public void TheSignBecomesABerth()
		{
			HarborTryLayout layout = Layout();
			Assert.DoesNotContain(layout.Parts, (VillageBlueprints.Part part) => part.Text == "Karve" || part.Prefab == "wood_pole2");
			HarborTryLayout.Berth berth = Assert.Single(layout.Berths);
			Assert.Equal("Karve", berth.Boat);
			Assert.True(Vector3.Distance(berth.Outward, Vector3.back) < 0.01f);
			Assert.True(Vector3.Distance(berth.Bow, Vector3.left) < 0.01f);
			Assert.InRange(berth.Edge.z, -0.95f, -0.75f);
			Assert.InRange(berth.Edge.x, 5.45f, 5.55f);
		}

		/// <summary>
		/// Checks that a Fishing sign and its pole are taken away for a spot to stand by the deck edge it faces out from,
		/// without leaving a berth
		/// </summary>
		[Fact]
		public void TheSignBecomesAFishingSpot()
		{
			List<VillageBlueprints.Part> parts = WithKarve(HarborTryCommand.ReadParts("Roost"));
			VillageBlueprints.Part sign = parts.Find((VillageBlueprints.Part part) => part.Text == "Karve");
			parts.Remove(sign);
			parts.Add(new VillageBlueprints.Part { Prefab = sign.Prefab, Position = sign.Position, Rotation = sign.Rotation, Text = "fishing " });
			HarborTryLayout layout = HarborTryLayout.Make(parts, HarborTryCommand.ReadParts("Roost"), HarborTryCommand.ReadParts("Bridge"), (string text) => text == "Karve");
			Assert.DoesNotContain(layout.Parts, (VillageBlueprints.Part part) => FishingSpots.IsSign(part.Text) || part.Prefab == "wood_pole2");
			Assert.Empty(layout.Berths);
			HarborTryLayout.FishingSpot spot = Assert.Single(layout.Fishing);
			HarborTryLayout.Berth edge = Assert.Single(Layout().Berths);
			Assert.True(Vector3.Distance(spot.Outward, edge.Outward) < 0.01f);
			Assert.True(Vector3.Distance(spot.Stand + spot.Outward * FishingSpots.Inset, edge.Edge) < 0.01f);
		}

		/// <summary>
		/// Checks that the Roost's signs leave 4 perches 3 meters or more over its deck, about 12 meters apart or farther,
		/// and a landing spot on the deck clear of them, and that the signs and poles are taken away
		/// </summary>
		[Fact]
		public void TheRoostsSignsBecomePerchesAndALandingSpot()
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Roost"), null, (string text) => false);
			Assert.DoesNotContain(layout.Parts, (VillageBlueprints.Part part) => part.Prefab == "sign" || part.Prefab.StartsWith("wood_pole"));
			DeckSpots.Spot landing = Assert.Single(layout.Landings);
			Assert.InRange(landing.Stand.y, -0.5f, 0.5f);
			Assert.Equal(4, layout.Perches.Count);
			for (int i = 0; i < layout.Perches.Count; i++)
			{
				DeckSpots.Spot perch = layout.Perches[i];
				Assert.InRange(perch.Stand.y, 2.5f, 4f);
				Assert.Equal(1f, perch.Way.magnitude, 3);
				Assert.Equal(0f, perch.Way.y, 3);
				Assert.True(new Vector2(perch.Stand.x - landing.Stand.x, perch.Stand.z - landing.Stand.z).magnitude > 8f);
				for (int j = 0; j < i; j++)
				{
					Assert.True(Vector3.Distance(perch.Stand, layout.Perches[j].Stand) > 11f);
				}
			}
		}

		/// <summary>
		/// Adds a sign reading Bridge on a wood pole to Base or the Roost, near the middle of one of its deck's sides
		/// </summary>
		/// <param name="parts">The building's pieces</param>
		/// <param name="x">How far along x the sign stands from the deck's middle</param>
		/// <param name="z">How far along z</param>
		/// <param name="outward">The way its text faces</param>
		/// <returns>The pieces</returns>
		private static List<VillageBlueprints.Part> WithBridge(List<VillageBlueprints.Part> parts, float x, float z, Vector3 outward)
		{
			Vector3 spot = new Vector3(x, 1.65f, z);
			parts.Add(new VillageBlueprints.Part { Prefab = "sign", Position = spot, Rotation = HarborTryLayout.Turn(Vector3.forward, outward), Text = "bridge" });
			parts.Add(new VillageBlueprints.Part { Prefab = "wood_pole", Position = spot + Vector3.down * 0.6f - outward * 0.2f, Rotation = Quaternion.identity, Text = "" });
			return(parts);
		}

		/// <summary>
		/// Counts the large beams of a layout in each half meter of space, for finding ones laid through each other
		/// </summary>
		/// <param name="layout">The layout</param>
		/// <returns>The most in one place</returns>
		private static int MostInOnePlace(HarborTryLayout layout)
		{
			List<VillageBlueprints.Part> beams = layout.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "dvergrprops_wood_beam" || part.Prefab == "DvergrWoodBeamLarge");
			int most = 0;
			foreach (VillageBlueprints.Part beam in beams)
			{
				most = Mathf.Max(most, beams.FindAll((VillageBlueprints.Part other) => Vector3.Distance(other.Position, beam.Position) < 0.5f).Count);
			}
			return(most);
		}

		/// <summary>
		/// Checks that a bridge joins at the signs, whichever sides they're on - its 18 meters between the two decks'
		/// edges, its planks level with theirs, and the signs and poles taken away
		/// </summary>
		/// <param name="firstX">The way out at the first building's sign, along x</param>
		/// <param name="firstZ">Along z</param>
		/// <param name="secondX">The way out at the second's, along x</param>
		/// <param name="secondZ">Along z</param>
		[Theory]
		[InlineData(1f, 0f, -1f, 0f)]
		[InlineData(0f, 1f, 0f, 1f)]
		[InlineData(-1f, 0f, 0f, -1f)]
		[InlineData(0f, -1f, 1f, 0f)]
		public void BridgesJoinAtTheSigns(float firstX, float firstZ, float secondX, float secondZ)
		{
			Vector3 from = new Vector3(firstX, 0f, firstZ);
			Vector3 to = new Vector3(secondX, 0f, secondZ);
			List<VillageBlueprints.Part> first = WithBridge(HarborTryCommand.ReadParts("Roost"), firstX * 8f, firstZ * 8f, from);
			List<VillageBlueprints.Part> second = WithBridge(HarborTryCommand.ReadParts("Roost"), secondX * 8f, secondZ * 8f, to);
			HarborTryLayout layout = HarborTryLayout.Make(first, second, HarborTryCommand.ReadParts("Bridge"), (string text) => text == "Karve");
			Assert.DoesNotContain(layout.Parts, (VillageBlueprints.Part part) => part.Prefab == "sign" || part.Prefab == "wood_pole");
			List<VillageBlueprints.Part> planks = layout.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab.ToLowerInvariant().Contains("beam") && Mathf.Abs(part.Position.y + 0.4f) < 0.05f);
			Assert.Equal(54 + 18 + 54, planks.Count);
			Assert.Equal(1, MostInOnePlace(layout));
			// Two decks and a bridge of 18 meters each, less half a plank at each end, which is 0.5 meters or 3
			List<float> spots = planks.ConvertAll((VillageBlueprints.Part plank) => Vector3.Dot(plank.Position, from));
			spots.Sort();
			float ends = ((firstX != 0f) ? 0.5f : 3f) + ((secondX != 0f) ? 0.5f : 3f);
			Assert.InRange(spots[spots.Count - 1] - spots[0], 54f - ends - 0.4f, 54f - ends + 0.4f);
		}

		/// <summary>
		/// Checks that a sign off to one side of a tile's middle still lines its bridge up with the tile
		/// </summary>
		[Fact]
		public void BridgesLineUpWithTheTiles()
		{
			HarborDeck deck = HarborDeck.Find(WithBridge(WithBridge(HarborTryCommand.ReadParts("Base_3x3"), 8f, 4.5f, Vector3.right), -7f, 8f, Vector3.forward));
			Assert.Equal(2, deck.Joints.Count);
			Assert.True(Vector3.Distance(deck.Joints[0].Spot, new Vector3(9f, 0f, 6f)) < 0.05f);
			Assert.True(Vector3.Distance(deck.Joints[1].Spot, new Vector3(-6f, 0f, 9f)) < 0.05f);
		}

		/// <summary>
		/// Checks that a Base can go half a meter from one already built, and not edge to edge, where their corner poles
		/// would stand in the same spots, a meter into it or on top of it, whichever way both are turned
		/// </summary>
		/// <param name="apart">How far apart their middles are, in meters</param>
		/// <param name="blocked">Whether the one built is in the way</param>
		[Theory]
		[InlineData(28f, false)]
		[InlineData(18.5f, false)]
		[InlineData(18f, true)]
		[InlineData(17f, true)]
		[InlineData(9f, true)]
		[InlineData(0f, true)]
		public void BuildsBesideWhatStandsButNotInIt(float apart, bool blocked)
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Base_3x3"), null, (string text) => false);
			Vector3[] ways = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
			for (int step = 0; step < 16; step++)
			{
				float yaw = step * 22.5f * Mathf.Deg2Rad;
				Quaternion turn = HarborTryLayout.Turn(Vector3.forward, new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)));
				foreach (Vector3 way in ways)
				{
					Vector3 origin = turn * way * apart;
					Assert.Equal(blocked, layout.Parts.Exists((VillageBlueprints.Part part) => HarborTryLayout.Covers(turn * part.Position, origin, turn, layout.Min, layout.Max)));
				}
			}
		}

		/// <summary>
		/// Checks that a way turns to the nearest of the hammer's steps, whichever way it points
		/// </summary>
		[Fact]
		public void TurnsInTheHammersSteps()
		{
			for (int step = 0; step < 16; step++)
			{
				foreach (float off in new[] { -11f, -1.5f, 0f, 2f, 11f })
				{
					float expected = step * 22.5f * Mathf.Deg2Rad;
					float yaw = expected + off * Mathf.Deg2Rad;
					Vector3 way = HarborTryLayout.HammerWay(new Vector3(Mathf.Sin(yaw), 0.4f, Mathf.Cos(yaw)));
					Assert.True(Vector3.Distance(way, new Vector3(Mathf.Sin(expected), 0f, Mathf.Cos(expected))) < 0.001f);
				}
			}
		}

		/// <summary>
		/// Checks that each place marked past the first gets one tile of a bridge
		/// </summary>
		[Fact]
		public void OtherSignsStartABridge()
		{
			List<VillageBlueprints.Part> first = WithBridge(WithBridge(WithKarve(HarborTryCommand.ReadParts("Roost")), 8f, 0f, Vector3.right), 0f, 8f, Vector3.forward);
			HarborTryLayout layout = HarborTryLayout.Make(first, HarborTryCommand.ReadParts("Roost"), HarborTryCommand.ReadParts("Bridge"), (string text) => text == "Karve");
			Assert.Equal(Layout().Parts.Count + HarborTryCommand.ReadParts("Bridge").Count, layout.Parts.Count);
			Assert.Equal(1, MostInOnePlace(layout));
		}
	}
}
