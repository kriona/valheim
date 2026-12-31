using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a harbor's marble pieces are left out for being underground
	/// </summary>
	public class HarborBuriedTests
	{
		/// <summary>
		/// Gives the size of a tall pillar, 2 meters wide and 8 tall, for every piece
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>The size</returns>
		private static Bounds? PillarSize(VillageBlueprints.Part part)
		{
			return(new Bounds(Vector3.zero, new Vector3(2f, 8f, 2f)));
		}

		/// <summary>
		/// Makes a list of one piece at 0
		/// </summary>
		/// <param name="prefab">Its prefab</param>
		/// <returns>The list</returns>
		private static List<VillageBlueprints.Part> One(string prefab)
		{
			return(new List<VillageBlueprints.Part> { new VillageBlueprints.Part { Prefab = prefab, Position = Vector3.zero, Rotation = new Quaternion(0f, 0f, 0f, 1f) } });
		}

		/// <summary>
		/// Checks that a piece is left out only when it's marble and the ground is over its top
		/// </summary>
		/// <param name="prefab">The piece</param>
		/// <param name="ground">The ground's height, the pillar's top at 4</param>
		/// <param name="left">How many are left out</param>
		[Theory]
		[InlineData("DvergrMarbleColumnTall", 4.5f, 1)]
		[InlineData("blackmarble_2x1x1", 4.5f, 1)]
		[InlineData("DvergrMarbleColumnTall", 3.9f, 0)]
		[InlineData("DvergrMarbleColumnTall", -5f, 0)]
		[InlineData("DvergrWoodPoleLarge", 4.5f, 0)]
		public void LeavesOutBuriedMarble(string prefab, float ground, int left)
		{
			List<VillageBlueprints.Part> parts = One(prefab);
			Assert.Equal(left, HarborBuried.TakeOut(parts, PillarSize, (Vector3 spot) => ground));
			Assert.Equal(1 - left, parts.Count);
		}

		/// <summary>
		/// Checks that a pillar stays when one corner of it shows, or its size or the ground isn't known
		/// </summary>
		[Fact]
		public void KeepsWhatMightShow()
		{
			List<VillageBlueprints.Part> parts = One("DvergrMarbleColumnTall");
			Assert.Equal(0, HarborBuried.TakeOut(parts, PillarSize, (Vector3 spot) => ((spot.x > 0.9f && spot.z > 0.9f) ? 3f : 5f)));
			Assert.Equal(0, HarborBuried.TakeOut(parts, PillarSize, (Vector3 spot) => null));
			Assert.Equal(0, HarborBuried.TakeOut(parts, (VillageBlueprints.Part part) => null, (Vector3 spot) => 5f));
		}

		/// <summary>
		/// Checks that the Gate over a shore level enough to bury the pillars under its last stairs loses just those, with
		/// every stair that shows kept
		/// </summary>
		[Fact]
		public void TheGateLosesThePillarsUnderItsLastStairs()
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Gate"), HarborTryCommand.ReadParts("Bridge"), (string text) => false);
			System.Func<Vector3, float?> ground = (Vector3 spot) => ((spot.z > layout.Shore) ? -3.5f : -12f);
			Assert.Null(layout.CarryStairsOn(ground, out _));
			List<VillageBlueprints.Part> before = new List<VillageBlueprints.Part>(layout.Parts);
			Assert.Equal(3, HarborBuried.TakeOut(layout.Parts, PillarSize, ground));
			List<VillageBlueprints.Part> gone = before.FindAll((VillageBlueprints.Part part) => !layout.Parts.Contains(part));
			Assert.All(gone, (VillageBlueprints.Part part) => Assert.True(HarborTryLayout.IsPillar(part) && part.Position.y + 4f < -3.5f));
		}

		/// <summary>
		/// Checks that a stair goes once the ground covers its steps, though its box stands higher at the foot
		/// </summary>
		/// <param name="over">How far the ground is over the slope its steps come down</param>
		/// <param name="left">How many are left out</param>
		[Theory]
		[InlineData(0.2f, 1)]
		[InlineData(-0.2f, 0)]
		public void GoesByAStairsSteps(float over, int left)
		{
			Assert.Equal(left, HarborBuried.TakeOut(One("blackmarble_stair"), PillarSize, (Vector3 spot) => 0.5f - spot.z / 2f + over));
		}
	}
}
