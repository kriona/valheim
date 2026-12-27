using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test harbor's two buildings, bridge and boat are laid out, from the blueprints themselves
	/// </summary>
	public class HarborTryLayoutTests
	{
		/// <summary>
		/// Lays the test harbor out
		/// </summary>
		/// <returns>The layout</returns>
		private static HarborTryLayout Layout()
		{
			return(HarborTryLayout.Make(HarborTryCommand.ReadParts("Harbor_Test_1"), HarborTryCommand.ReadParts("Harbor_Test_2"), HarborTryCommand.ReadParts("Dvergr_Path_3"), (string text) => text == "Karve"));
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
			Assert.All(feet, (Vector3 foot) => Assert.InRange(foot.y, -13.4f, -12.7f));
		}

		/// <summary>
		/// Checks that Base stands alone with every piece it's drawn with, its planks level at 0 and its 4 pillars ending
		/// about 13 meters under them
		/// </summary>
		[Fact]
		public void BaseStandsAlone()
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts("Base");
			HarborTryLayout layout = HarborTryLayout.Alone(parts, HarborTryCommand.ReadParts("Dvergr_Path_3"), (string text) => false);
			Assert.Equal(parts.Count, layout.Parts.Count);
			Assert.Equal(54, layout.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "dvergrprops_wood_beam" && Mathf.Abs(part.Position.y + 0.4f) < 0.05f).Count);
			Assert.Equal(4, layout.Feet.Count);
			Assert.All(layout.Feet, (Vector3 foot) => Assert.InRange(foot.y, -13.4f, -12.7f));
		}

		/// <summary>
		/// Checks that a building alone gets the start of a bridge at its Bridge sign and none anywhere else
		/// </summary>
		[Fact]
		public void OneAloneStartsABridgeAtItsSign()
		{
			List<VillageBlueprints.Part> tile = HarborTryCommand.ReadParts("Dvergr_Path_3");
			int drawn = HarborTryCommand.ReadParts("Harbor_Test_2").Count;
			HarborTryLayout layout = HarborTryLayout.Alone(WithBridge(HarborTryCommand.ReadParts("Harbor_Test_2"), 9f, 0f, Vector3.right), tile, (string text) => false);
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
			Assert.Contains("Base", words);
			Assert.Contains("clear", words);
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
			Assert.InRange(berth.Edge.x, 5.4f, 5.5f);
		}

		/// <summary>
		/// Adds a sign reading Bridge on a wood pole to a test building, near the middle of one of its deck's sides
		/// </summary>
		/// <param name="parts">The building's pieces</param>
		/// <param name="x">How far along x the sign stands from the deck's middle</param>
		/// <param name="z">How far along z</param>
		/// <param name="outward">The way its text faces</param>
		/// <returns>The pieces</returns>
		private static List<VillageBlueprints.Part> WithBridge(List<VillageBlueprints.Part> parts, float x, float z, Vector3 outward)
		{
			Vector3 spot = new Vector3(9.1f + x, 10.9f, 8.7f + z);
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
			List<VillageBlueprints.Part> first = WithBridge(HarborTryCommand.ReadParts("Harbor_Test_1"), firstX * 8f, firstZ * 8f, from);
			List<VillageBlueprints.Part> second = WithBridge(HarborTryCommand.ReadParts("Harbor_Test_2"), secondX * 8f, secondZ * 8f, to);
			HarborTryLayout layout = HarborTryLayout.Make(first, second, HarborTryCommand.ReadParts("Dvergr_Path_3"), (string text) => text == "Karve");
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
			HarborDeck deck = HarborDeck.Find(WithBridge(WithBridge(HarborTryCommand.ReadParts("Harbor_Test_2"), 8f, 4.5f, Vector3.right), -7f, 8f, Vector3.forward));
			Assert.Equal(2, deck.Joints.Count);
			Assert.True(Vector3.Distance(deck.Joints[0].Spot, new Vector3(18.12f, 9.26f, 14.52f)) < 0.05f);
			Assert.True(Vector3.Distance(deck.Joints[1].Spot, new Vector3(3.12f, 9.26f, 17.48f)) < 0.05f);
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
			List<VillageBlueprints.Part> first = WithBridge(WithBridge(HarborTryCommand.ReadParts("Harbor_Test_1"), 8f, 0f, Vector3.right), 0f, 8f, Vector3.forward);
			HarborTryLayout layout = HarborTryLayout.Make(first, HarborTryCommand.ReadParts("Harbor_Test_2"), HarborTryCommand.ReadParts("Dvergr_Path_3"), (string text) => text == "Karve");
			Assert.Equal(Layout().Parts.Count + HarborTryCommand.ReadParts("Dvergr_Path_3").Count, layout.Parts.Count);
			Assert.Equal(1, MostInOnePlace(layout));
		}
	}
}
