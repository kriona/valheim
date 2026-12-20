using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for where a viking can jump to - how high and low, how far out, how steep a landing and what a
	/// jump costs its paths
	/// </summary>
	public class JumpArcTests
	{
		/// <summary>
		/// Checks that a spot counts as within reach up to UpMost above the feet and DropMost below them
		/// </summary>
		/// <param name="rise">How far above the feet the spot lies</param>
		/// <param name="expected">Whether it's within reach</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(1.2f, true)]
		[InlineData(1.25f, false)]
		[InlineData(-1.8f, true)]
		[InlineData(-1.9f, false)]
		public void ReachesUpAndDown(float rise, bool expected)
		{
			Assert.Equal(expected, JumpArc.InReach(rise));
		}

		/// <summary>
		/// Checks that ground up to 50 degrees steep can be landed on, and steeper can't
		/// </summary>
		/// <param name="degrees">How steep the ground is</param>
		/// <param name="expected">Whether it can be landed on</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(45f, true)]
		[InlineData(55f, false)]
		[InlineData(90f, false)]
		public void LandsOnlyOnGroundFlatEnough(float degrees, bool expected)
		{
			Assert.Equal(expected, JumpArc.FlatEnough(Mathf.Cos(degrees * Mathf.Deg2Rad)));
		}

		/// <summary>
		/// Checks that a spot takes a jump when it lies a step's rise or more above or below, or can't be walked to
		/// straight across the navmesh, and not when it's level and can
		/// </summary>
		/// <param name="rise">How far above the feet the spot lies</param>
		/// <param name="walks">Whether it can be walked to straight across the navmesh</param>
		/// <param name="expected">Whether it takes a jump</param>
		[Theory]
		[InlineData(0f, true, false)]
		[InlineData(0.2f, true, false)]
		[InlineData(0.3f, true, true)]
		[InlineData(-0.5f, true, true)]
		[InlineData(0f, false, true)]
		public void NeedsAJumpOnlyWhereItCantStep(float rise, bool walks, bool expected)
		{
			Assert.Equal(expected, JumpArc.NeedsJump(rise, walks));
		}

		/// <summary>
		/// Checks that a spot counts as ahead only out in front of the feet, not too near and not past the farthest a
		/// jump lands
		/// </summary>
		/// <param name="x">How far to the side the spot lies</param>
		/// <param name="z">How far ahead it lies</param>
		/// <param name="expected">Whether it counts as ahead</param>
		[Theory]
		[InlineData(0f, 1f, true)]
		[InlineData(0f, 0.3f, false)]
		[InlineData(0f, -1f, false)]
		[InlineData(0f, 2.7f, true)]
		[InlineData(0f, 2.8f, false)]
		[InlineData(2f, 0.5f, true)]
		public void LandsOutInFront(float x, float z, bool expected)
		{
			Vector3 feet = new Vector3(10f, 30f, 20f);
			Assert.Equal(expected, JumpArc.Ahead(feet, Vector3.forward, feet + new Vector3(x, 1f, z)));
		}

		/// <summary>
		/// Checks that the top of a jump clears the higher of its two ends
		/// </summary>
		[Fact]
		public void ClearsTheHigherEnd()
		{
			Assert.Equal(31.3f, JumpArc.Apex(30f, 31f), 3);
			Assert.Equal(31.3f, JumpArc.Apex(31f, 30f), 3);
		}

		/// <summary>
		/// Checks that a jump's link costs JumpCost meters of walking whatever its length, and never less than walking
		/// the same length
		/// </summary>
		/// <param name="length">How long the link is</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(2f)]
		[InlineData(4f)]
		public void CostsTheSameWhateverItsLength(float length)
		{
			Assert.Equal(JumpArc.JumpCost, JumpArc.LinkCost(length) * length, 3);
		}

		/// <summary>
		/// Checks that a link longer than JumpCost costs no less than walking it
		/// </summary>
		[Fact]
		public void NeverCheaperThanWalking()
		{
			Assert.Equal(1f, JumpArc.LinkCost(20f), 3);
		}

		/// <summary>
		/// Checks that a jump is named up, down or across for the log by how far it rises
		/// </summary>
		[Fact]
		public void NamesTheWayItGoes()
		{
			Assert.Equal("up 0.8m", VillageLife.LedgeJumpWay(0.8f));
			Assert.Equal("down 1.5m", VillageLife.LedgeJumpWay(-1.5f));
			Assert.Equal("across", VillageLife.LedgeJumpWay(0.1f));
		}
	}
}
