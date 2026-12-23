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
