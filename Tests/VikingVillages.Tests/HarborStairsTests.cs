using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a harbor's marble stairs carry on down into the ground, from the Gate blueprint
	/// </summary>
	public class HarborStairsTests
	{
		/// <summary>
		/// Lays the Gate out alone
		/// </summary>
		/// <returns>The layout, its deck's top at 0 and its stairs coming down along z</returns>
		private static HarborTryLayout Gate()
		{
			return(HarborTryLayout.Alone(HarborTryCommand.ReadParts("Gate"), HarborTryCommand.ReadParts("Bridge"), (string text) => false));
		}

		/// <summary>
		/// Lists a layout's marble stairs
		/// </summary>
		/// <param name="parts">The pieces</param>
		/// <returns>The stairs</returns>
		private static List<VillageBlueprints.Part> Stairs(List<VillageBlueprints.Part> parts)
		{
			return(parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "blackmarble_stair"));
		}

		/// <summary>
		/// Checks that the Gate has 3 stairs that carry on, coming down along z past the deck's edge
		/// </summary>
		[Fact]
		public void TheGateStairsFaceTheShore()
		{
			HarborTryLayout layout = Gate();
			List<HarborStairs> stairs = HarborStairs.Find(layout.Parts);
			Assert.Equal(3, stairs.Count);
			Assert.All(stairs, (HarborStairs stair) => Assert.True(Vector3.Distance(stair.Outward, Vector3.forward) < 0.001f));
			Assert.All(Stairs(layout.Parts), (VillageBlueprints.Part stair) => Assert.InRange(stair.Position.z, layout.Shore + 10f, layout.Max.z));
		}

		/// <summary>
		/// Checks that over flat ground a row is added for each meter down to it, the last stair's top over the ground
		/// and the next one's not
		/// </summary>
		/// <param name="ground">The ground's height from the deck's top</param>
		/// <param name="rows">How many rows are added</param>
		[Theory]
		[InlineData(-0.5f, 0)]
		[InlineData(-1.5f, 1)]
		[InlineData(-2.5f, 2)]
		[InlineData(-6.5f, 6)]
		public void ReachesFlatGround(float ground, int rows)
		{
			HarborTryLayout layout = Gate();
			int feet = layout.Feet.Count;
			Assert.Null(layout.CarryStairsOn((Vector3 spot) => ground, out List<VillageBlueprints.Part> added));
			Assert.Equal(rows * 3, Stairs(added).Count);
			Assert.Equal(rows * 6, added.Count);
			Assert.Equal(feet + rows * 3, layout.Feet.Count);
			Assert.Equal((rows + 1) * 3, Stairs(layout.Parts).Count);
		}

		/// <summary>
		/// Checks that each added stair meets the one above it and stands on its own pillar
		/// </summary>
		[Fact]
		public void EachStairMeetsTheLastOnItsPillar()
		{
			HarborTryLayout layout = Gate();
			layout.CarryStairsOn((Vector3 spot) => -6.5f, out List<VillageBlueprints.Part> added);
			List<VillageBlueprints.Part> all = Stairs(layout.Parts);
			foreach (VillageBlueprints.Part stair in Stairs(added))
			{
				Assert.Single(all, (VillageBlueprints.Part other) => Vector3.Distance(other.Position, stair.Position + new Vector3(0f, 1f, -2f)) < 0.01f);
				Assert.Single(layout.Parts, (VillageBlueprints.Part part) => HarborTryLayout.IsPillar(part) && Vector3.Distance(part.Position, stair.Position + Vector3.down * 4f) < 0.01f);
			}
		}

		/// <summary>
		/// Checks that each of the 3 stairs side by side goes down as far as its own ground does
		/// </summary>
		[Fact]
		public void EachStairGoesToItsOwnGround()
		{
			HarborTryLayout layout = Gate();
			List<float> across = Stairs(layout.Parts).ConvertAll((VillageBlueprints.Part stair) => stair.Position.x);
			across.Sort();
			Assert.Null(layout.CarryStairsOn((Vector3 spot) => ((spot.x < across[0] + 0.9f) ? -5.5f : -2.5f), out List<VillageBlueprints.Part> added));
			Assert.Equal(5, Stairs(added).FindAll((VillageBlueprints.Part stair) => Mathf.Abs(stair.Position.x - across[0]) < 0.01f).Count);
			Assert.Equal(2, Stairs(added).FindAll((VillageBlueprints.Part stair) => Mathf.Abs(stair.Position.x - across[2]) < 0.01f).Count);
		}

		/// <summary>
		/// Checks that stairs stop on ground sloping down with them once it covers their steps, and never do while the
		/// steps show
		/// </summary>
		/// <param name="over">How high the ground is over the line the stairs' lower edges run along</param>
		/// <param name="stops">Whether they stop</param>
		[Theory]
		[InlineData(0.2f, true)]
		[InlineData(0.05f, false)]
		public void SlopingGroundCoversTheSteps(float over, bool stops)
		{
			HarborTryLayout layout = Gate();
			VillageBlueprints.Part first = Stairs(layout.Parts)[0];
			int before = layout.Parts.Count;
			Vector3? stopped = layout.CarryStairsOn((Vector3 spot) => first.Position.y - (spot.z - first.Position.z - 1f) / 2f + over, out List<VillageBlueprints.Part> added);
			Assert.Equal(stops, stopped == null);
			Assert.Equal((stops ? 0 : HarborStairs.MostAdded), Stairs(added).Count);
			Assert.Equal(before, layout.Parts.Count);
		}

		/// <summary>
		/// Checks that nothing is added to the layout where the ground isn't known
		/// </summary>
		[Fact]
		public void StopsWhereTheGroundIsntKnown()
		{
			HarborTryLayout layout = Gate();
			int before = layout.Parts.Count;
			Assert.NotNull(layout.CarryStairsOn((Vector3 spot) => null, out _));
			Assert.Equal(before, layout.Parts.Count);
		}

		/// <summary>
		/// Checks that a stair with no tall pillar under it, or with the next one already drawn, stays as it is
		/// </summary>
		[Fact]
		public void OtherStairsStayAsDrawn()
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts("Gate");
			Assert.Empty(HarborStairs.Find(parts.FindAll((VillageBlueprints.Part part) => !HarborTryLayout.IsPillar(part))));
			VillageBlueprints.Part first = Stairs(parts)[0];
			parts.Add(new VillageBlueprints.Part { Prefab = first.Prefab, Position = first.Position + new Vector3(-2f, -1f, 0f), Rotation = first.Rotation });
			Assert.Equal(2, HarborStairs.Find(parts).Count);
		}
	}
}
