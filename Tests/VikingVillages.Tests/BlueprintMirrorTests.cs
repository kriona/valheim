using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests mirroring a design - each piece moved and turned to stand as its mirror image, and the design's doors,
	/// ground markers and chest roles following
	/// </summary>
	public class BlueprintMirrorTests
	{
		/// <summary>
		/// Places points on a piece the way a design does, at its spot and turned by its rotation
		/// </summary>
		/// <param name="part">The piece</param>
		/// <param name="points">The points, in the piece's own coordinates</param>
		/// <returns>The points, in the design's coordinates</returns>
		private static List<Vector3> Place(VillageBlueprints.Part part, Vector3[] points)
		{
			List<Vector3> placed = new List<Vector3>();
			foreach (Vector3 point in points)
			{
				placed.Add(part.Position + part.Rotation * point);
			}
			return(placed);
		}

		/// <summary>
		/// Checks that a mirrored piece's points land on the mirror images of the piece's own, in any order
		/// </summary>
		/// <param name="prefab">The piece's prefab</param>
		/// <param name="points">Points marking its shape, which its symmetry maps onto each other, in its own
		/// coordinates</param>
		private static void AssertMirrors(string prefab, Vector3[] points)
		{
			foreach (float yaw in new float[] { 0f, 37f, 90f, 200f })
			{
				VillageBlueprints.Part part = new VillageBlueprints.Part { Prefab = prefab, Position = new Vector3(3f, 1f, -2f), Rotation = CityPlan.Yaw(yaw) };
				VillageBlueprints.Part copy = BlueprintMirror.MirrorPart(part);
				List<Vector3> expected = Place(part, points).ConvertAll(BlueprintMirror.Flip);
				foreach (Vector3 point in Place(copy, points))
				{
					Assert.True(expected.Exists((Vector3 each) => Vector3.Distance(each, point) < 0.001f), prefab + " turned " + yaw + " puts a point at " + point + " that isn't on its mirror image");
				}
			}
		}

		/// <summary>
		/// Checks that a wall, the same on its left and right, turns the other way to mirror
		/// </summary>
		[Fact]
		public void MirrorsWall()
		{
			AssertMirrors("stone_wall_4x2", new Vector3[] { new Vector3(2f, 1f, 0.5f), new Vector3(-2f, 1f, 0.5f), new Vector3(2f, -1f, -0.5f), new Vector3(-2f, -1f, -0.5f) });
			Assert.Equal(0f, BlueprintMirror.TurnOf("stone_wall_4x2"));
		}

		/// <summary>
		/// Checks that a sloped beam, the same only front and back, turns half round on top to mirror, its top end landing
		/// on its mirrored top
		/// </summary>
		[Fact]
		public void MirrorsSlopedBeam()
		{
			AssertMirrors("wood_beam_45", new Vector3[] { new Vector3(1f, 1f, 0.2f), new Vector3(1f, 1f, -0.2f), new Vector3(-1f, -1f, 0.2f), new Vector3(-1f, -1f, -0.2f) });
			Assert.Equal(180f, BlueprintMirror.TurnOf("darkwood_beam_26"));
		}

		/// <summary>
		/// Checks that the inverted 67-degree wall, a triangle hanging from its top edge and the same only front and back,
		/// turns half round on top to mirror, its point landing on its mirrored point - and that the sloped log does too
		/// </summary>
		[Fact]
		public void MirrorsInvertedSteepWall()
		{
			AssertMirrors("wood_wall_roof_67_upsidedown", new Vector3[] { new Vector3(1f, 2f, 0.1f), new Vector3(1f, 2f, -0.1f), new Vector3(-1f, 2f, 0.1f), new Vector3(-1f, 2f, -0.1f), new Vector3(1f, -2f, 0.1f), new Vector3(1f, -2f, -0.1f) });
			Assert.Equal(180f, BlueprintMirror.TurnOf("wood_log_26"));
		}

		/// <summary>
		/// Checks that a roof corner, the same across its diagonal, turns a quarter on top to mirror
		/// </summary>
		[Fact]
		public void MirrorsRoofCorner()
		{
			AssertMirrors("darkwood_roof_ocorner_45", new Vector3[] { new Vector3(1f, 0f, 1f), new Vector3(-1f, 2f, -1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, 1f) });
			Assert.Equal(-90f, BlueprintMirror.TurnOf("wood_roof_icorner"));
		}

		/// <summary>
		/// Checks that a gate hinged on one side, the Ashlands Gate and the Flametal Gate it's built from included,
		/// mirrors to one hinged on the other
		/// </summary>
		/// <param name="gate">The gate's prefab</param>
		[Theory]
		[InlineData(AshlandsGate.PrefabName)]
		[InlineData("flametal_gate")]
		[InlineData("darkwood_gate")]
		public void HingedGateTurnsHalfRound(string gate)
		{
			Assert.Equal(180f, BlueprintMirror.TurnOf(gate));
		}

		/// <summary>
		/// Checks that Dvergr Build Pieces' sloped pieces and gates turn as the game's pieces they're drawn over do, and
		/// its roof corners as the game's
		/// </summary>
		/// <param name="dvergr">The Dvergr piece's name</param>
		/// <param name="game">The game's piece</param>
		/// <param name="turn">How far both turn, in degrees</param>
		[Theory]
		[InlineData("DvergrTownBeam26", "wood_beam_26", 180f)]
		[InlineData("DvergrWoodBeam45", "wood_beam_45", 180f)]
		[InlineData("DvergrTownWall26", "wood_wall_roof_a", 180f)]
		[InlineData("DvergrTownWall45Inverted", "wood_wall_roof_45_upsidedown", 180f)]
		[InlineData("DvergrWoodWall67Inverted", "wood_wall_roof_67_upsidedown", 180f)]
		[InlineData("DvergrTownGate", "wood_gate", 180f)]
		[InlineData("DvergrWoodHexagonalGate", "piece_hexagonal_door", 180f)]
		[InlineData("DvergrTownShutter", "wood_window", 180f)]
		[InlineData("DvergrTownRoofOuterCorner45", "darkwood_roof_ocorner_45", -90f)]
		[InlineData("DvergrTownRoofInnerCorner45", "darkwood_roof_icorner_45", -90f)]
		[InlineData("DvergrTownRoof45", "darkwood_roof_45", 0f)]
		[InlineData("DvergrTownShipLadder", "wood_pole2", 0f)]
		public void DvergrPieceTurnsLikeGames(string dvergr, string game, float turn)
		{
			Assert.Equal(turn, BlueprintMirror.TurnOf(dvergr));
			Assert.Equal(turn, BlueprintMirror.TurnOf(game));
			Assert.Equal(dvergr, BlueprintMirror.SwapOf(dvergr));
			Assert.Equal(Vector3.zero, BlueprintMirror.SpotOf(dvergr));
		}

		/// <summary>
		/// Checks that a spiral staircase and its base swap with the ones climbing the other way, and back, turning only
		/// the other way
		/// </summary>
		/// <param name="left">The left one's prefab</param>
		/// <param name="right">The right one's</param>
		[Theory]
		[InlineData("piece_dvergr_spiralstair", "piece_dvergr_spiralstair_right")]
		[InlineData("DvergrWoodSpiralStairsLeft", "DvergrWoodSpiralStairsRight")]
		[InlineData("DvergrWoodSpiralStairsBaseLeft", "DvergrWoodSpiralStairsBaseRight")]
		[InlineData("DvergrTownSpiralStairsBaseLeft", "DvergrTownSpiralStairsBaseRight")]
		public void SwapsSpirals(string left, string right)
		{
			Assert.Equal(right, BlueprintMirror.SwapOf(left));
			Assert.Equal(left, BlueprintMirror.SwapOf(right));
			Assert.Equal(0f, BlueprintMirror.TurnOf(left));
			Assert.Equal(0f, BlueprintMirror.TurnOf(right));
		}

		/// <summary>
		/// Checks that a curved floor's cut corner lands on its mirror image, and that it swaps with the floor whose
		/// planks run the other way, so once turned a quarter they still run the way the mirror image's do
		/// </summary>
		/// <param name="floor">The floor's prefab, without the end that turns its planks</param>
		[Theory]
		[InlineData("DvergrTownFloor2x2Concave")]
		[InlineData("DvergrWoodFloor2x2Convex")]
		[InlineData("CurvedWoodFloor2x2Convex")]
		public void MirrorsCurvedFloor(string floor)
		{
			// The pole's corner and the curve's two ends
			AssertMirrors(floor, new Vector3[] { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0.1f, -1f), new Vector3(-1f, 0.1f, 1f) });
			Assert.Equal(floor + "Turned", BlueprintMirror.SwapOf(floor));
			Assert.Equal(floor, BlueprintMirror.SwapOf(floor + "Turned"));
		}

		/// <summary>
		/// Checks that a curved wall or beam bends around the mirror image of its pole, between the mirror images of its
		/// ends, whichever side it bends to and however far around
		/// </summary>
		/// <param name="prefab">The piece's prefab</param>
		/// <param name="halfWall">Half the length of each half's wall</param>
		/// <param name="angle">How many degrees the curve covers</param>
		/// <param name="side">Which side of the first half the pole is on</param>
		[Theory]
		[InlineData("DvergrTownWallCurved", 1f, 90f, 1)]
		[InlineData("DvergrTownBeamCurved", 1f, 90f, 1)]
		[InlineData("DvergrWoodWallHalfCurvedOutside", 1f, 90f, -1)]
		[InlineData("DvergrTownWallQuarterCurved", 0.5f, 45f, 1)]
		[InlineData("DvergrTownBeamCurved2", 0.5f, 45f, 1)]
		[InlineData("CurvedWoodWallQuarterOutside", 0.5f, 45f, -1)]
		public void MirrorsCurve(string prefab, float halfWall, float angle, int side)
		{
			Vector3 pole = new Vector3(-halfWall, 0f, side * 2f);
			Vector3 start = new Vector3(-halfWall, 0.1f, 0f);
			Vector3 end = pole + new Vector3(2f * Mathf.Sin(angle * Mathf.Deg2Rad), 0.1f, -side * 2f * Mathf.Cos(angle * Mathf.Deg2Rad));
			AssertMirrors(prefab, new Vector3[] { pole, start, end });
			VillageBlueprints.Part drawn = new VillageBlueprints.Part { Prefab = prefab, Position = new Vector3(3f, 1f, -2f), Rotation = CityPlan.Yaw(37f) };
			VillageBlueprints.Part back = BlueprintMirror.MirrorPart(BlueprintMirror.MirrorPart(drawn));
			Assert.True(Vector3.Distance(drawn.Position, back.Position) < 0.001f, prefab + " mirrored twice stands at " + back.Position);
			Assert.True(Vector3.Distance(drawn.Rotation * Vector3.forward, back.Rotation * Vector3.forward) < 0.001f, prefab + " mirrored twice faces another way");
		}

		/// <summary>
		/// Checks that pieces from one side of the harbor's gate, whose stairs were drawn as mirror images of each other,
		/// mirror to the pieces drawn on its other side - with the gate turned so the two sides are across x
		/// </summary>
		/// <param name="prefab">The piece's prefab on one side</param>
		/// <param name="x">Where it stands along x</param>
		/// <param name="z">Where it stands along z</param>
		/// <param name="yaw">How it's turned, in degrees</param>
		/// <param name="otherPrefab">The piece's prefab on the other side</param>
		/// <param name="otherX">Where that stands along x</param>
		/// <param name="otherZ">Where that stands along z</param>
		/// <param name="otherYaw">How that's turned, in degrees</param>
		[Theory]
		[InlineData("DvergrTownWallCurved", -5f, -7f, 90f, "DvergrTownWallCurved", -4f, 8f, 180f)]
		[InlineData("DvergrTownWallCurved", -2f, -8f, 0f, "DvergrTownWallCurved", -1f, 7f, -90f)]
		[InlineData("piece_dvergr_spiralstair_right", -3f, -6f, 90f, "piece_dvergr_spiralstair", -3f, 6f, 90f)]
		[InlineData("DvergrTownSpiralStairsBaseRight", -3f, -6f, 0f, "DvergrTownSpiralStairsBaseLeft", -3f, 6f, 180f)]
		[InlineData("DvergrTownFloor2x2ConcaveTurned", -2f, -7f, 90f, "DvergrTownFloor2x2Concave", -2f, 7f, 0f)]
		public void MirrorsLikeDrawnGate(string prefab, float x, float z, float yaw, string otherPrefab, float otherX, float otherZ, float otherYaw)
		{
			Quaternion quarter = CityPlan.Yaw(90f);
			VillageBlueprints.Part copy = BlueprintMirror.MirrorPart(new VillageBlueprints.Part { Prefab = prefab, Position = quarter * new Vector3(x, 0f, z), Rotation = quarter * CityPlan.Yaw(yaw) });
			Vector3 expected = quarter * new Vector3(otherX, 0f, otherZ);
			Vector3 facing = quarter * CityPlan.Yaw(otherYaw) * Vector3.forward;
			Assert.Equal(otherPrefab, copy.Prefab);
			Assert.True(Vector3.Distance(expected, copy.Position) < 0.001f, prefab + " stands at " + copy.Position + " mirrored, not " + expected);
			Assert.True(Vector3.Distance(facing, copy.Rotation * Vector3.forward) < 0.001f, prefab + " faces " + copy.Rotation * Vector3.forward + " mirrored, not " + facing);
		}

		/// <summary>
		/// Checks that a forge, turned half round to stand as its mirror image, faces away from the mirror image of the
		/// way it faced as drawn - so a mirrored Smithy's forge, drawn facing its yard, faces the wall behind it, and the
		/// vikings work at it from behind (see VillageLife.StationFrontBehind)
		/// </summary>
		[Fact]
		public void MirroredForgeFacesBack()
		{
			foreach (float yaw in new float[] { -90f, 0f, 37f, 180f })
			{
				VillageBlueprints.Part part = new VillageBlueprints.Part { Prefab = "forge", Position = new Vector3(20.3f, 1.2f, 11f), Rotation = CityPlan.Yaw(yaw) };
				VillageBlueprints.Part copy = BlueprintMirror.MirrorPart(part);
				Vector3 drawnFacing = BlueprintMirror.Flip(part.Rotation * Vector3.forward);
				Vector3 facing = copy.Rotation * Vector3.forward;
				Assert.True(Vector3.Distance(facing, -drawnFacing) < 0.001f, "the forge turned " + yaw + " faces " + facing + " mirrored, not away from " + drawnFacing);
			}
		}

		/// <summary>
		/// Checks that a mirrored design has its pieces and ground markers mirrored, its doors facing the mirrored way,
		/// and its size the same - and that mirroring it again gives back the design as drawn
		/// </summary>
		[Fact]
		public void MirrorsDesign()
		{
			VillageBlueprints.Design design = CityLayoutTests.Marked("Bakery");
			design.DoorDirection = new Vector3(0.6f, 0f, 0.8f);
			VillageBlueprints.Design copy = BlueprintMirror.Mirrored(design);
			Assert.Same(copy, BlueprintMirror.Mirrored(design));
			Assert.Same(design, BlueprintMirror.Mirrored(copy));
			Assert.Equal(design.Parts.Count, copy.Parts.Count);
			Assert.Equal(design.DirtMarkers.Count, copy.DirtMarkers.Count);
			Assert.Equal(design.Half, copy.Half);
			Assert.Equal(-0.6f, copy.DoorDirection.x, 3);
			Assert.Equal(0.8f, copy.DoorDirection.z, 3);
			for (int i = 0; i < design.Parts.Count; i++)
			{
				Assert.Equal(-design.Parts[i].Position.x, copy.Parts[i].Position.x, 3);
				Assert.Equal(design.Parts[i].Position.y, copy.Parts[i].Position.y, 3);
				Assert.Equal(design.Parts[i].Position.z, copy.Parts[i].Position.z, 3);
				Assert.Same(design.Parts[i], BlueprintMirror.DrawnOf(copy.Parts[i]));
			}
		}

		/// <summary>
		/// Checks that a mirrored building's chests keep the roles of the chests they mirror, though they now stand the
		/// other way round along x
		/// </summary>
		[Fact]
		public void MirroredChestsKeepRoles()
		{
			VillageBlueprints.Design design = CityLayoutTests.Marked("Storage_Hall");
			VillageBlueprints.Design copy = BlueprintMirror.Mirrored(design);
			Dictionary<VillageBlueprints.Part, CityStock.Chest> drawn = CityStock.ChestsOf(design);
			Dictionary<VillageBlueprints.Part, CityStock.Chest> mirrored = CityStock.ChestsOf(copy);
			Assert.NotEmpty(drawn);
			Assert.Equal(drawn.Count, mirrored.Count);
			foreach (KeyValuePair<VillageBlueprints.Part, CityStock.Chest> chest in mirrored)
			{
				Assert.Equal(drawn[BlueprintMirror.DrawnOf(chest.Key)].Label, chest.Value.Label);
			}
		}

		/// <summary>
		/// Checks that threads mirroring designs at the same time all get the same copy of each, as the tests do when they
		/// lay out cities beside each other
		/// </summary>
		[Fact]
		public void MirrorsOnceAcrossThreads()
		{
			VillageBlueprints.Design[] designs = new VillageBlueprints.Design[200];
			for (int i = 0; i < designs.Length; i++)
			{
				designs[i] = new VillageBlueprints.Design { Name = "Design " + i, Problems = new List<string>(), Stations = new List<string>() };
			}
			VillageBlueprints.Design[][] copies = new VillageBlueprints.Design[8][];
			System.Threading.Tasks.Parallel.For(0, copies.Length, (int thread) => copies[thread] = System.Array.ConvertAll(designs, BlueprintMirror.Mirrored));
			foreach (VillageBlueprints.Design[] each in copies)
			{
				for (int i = 0; i < designs.Length; i++)
				{
					Assert.Same(copies[0][i], each[i]);
					Assert.Same(designs[i], each[i].Drawn);
				}
			}
		}
	}
}
