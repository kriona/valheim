using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the ground in front of a field's or pen's gate is sloped to its leveled ground
	/// </summary>
	public class FarmFieldsTests
	{
		/// <summary>
		/// How much a height can be off from float rounding, in meters
		/// </summary>
		private const float Tolerance = 0.001f;

		/// <summary>
		/// The height the tests' field is leveled at
		/// </summary>
		private const float Level = 38.9f;

		/// <summary>
		/// Ground far above the level is lowered to no more than the slope's rise above it
		/// </summary>
		[Fact]
		public void HighGroundIsLoweredToTheSlope()
		{
			Assert.Equal(Level + FarmFields.GateWaySlope * 2f, FarmFields.GateWayHeight(Level + 3f, Level, 2f), Tolerance);
		}

		/// <summary>
		/// Ground far below the level is raised to no more than the slope's drop below it
		/// </summary>
		[Fact]
		public void LowGroundIsRaisedToTheSlope()
		{
			Assert.Equal(Level - FarmFields.GateWaySlope * 2f, FarmFields.GateWayHeight(Level - 3f, Level, 2f), Tolerance);
		}

		/// <summary>
		/// Ground already within the slope of the level is left where it stands
		/// </summary>
		[Fact]
		public void GroundWithinTheSlopeIsLeft()
		{
			Assert.Equal(Level + 0.4f, FarmFields.GateWayHeight(Level + 0.4f, Level, 2f), Tolerance);
		}

		/// <summary>
		/// Right at the leveled ground's edge, the ground is at the level
		/// </summary>
		[Fact]
		public void GroundAtTheEdgeIsAtTheLevel()
		{
			Assert.Equal(Level, FarmFields.GateWayHeight(Level + 2f, Level, 0f), Tolerance);
		}

		/// <summary>
		/// The slope reaches far enough for the most a plot's ground can rise or fall, so the end of the way meets it
		/// </summary>
		[Fact]
		public void TheWayReachesTheMostUnevenGround()
		{
			Assert.True(FarmFields.GateWaySlope * FarmFields.GateWayLength >= FarmPlots.MaxUnevenness - Tolerance);
		}

		/// <summary>
		/// A viking at the point just out from a field's gate, where it starts through it, stands near enough the gate's
		/// floor to cross however uneven the field's ground was - the step that kept it from crossing a gate whose field
		/// was leveled two meters below it
		/// </summary>
		[Fact]
		public void TheGatesOutsidePointIsNearEnoughItsFloor()
		{
			Vector2 half = FarmPlots.FenceHalf(2);
			float outside = half.x + VikingDoors.StepOut;
			float distance = outside - FarmFields.GateWayStart(half);
			Assert.InRange(FarmFields.GateWayHeight(Level + FarmPlots.MaxUnevenness, Level, distance) - Level, 0f, VikingDoors.FloorReach);
			Assert.InRange(Level - FarmFields.GateWayHeight(Level - FarmPlots.MaxUnevenness, Level, distance), 0f, VikingDoors.FloorReach);
		}

		/// <summary>
		/// The point just out from a field's gate lies in the sloped way, and the leveled ground and the ground beside the
		/// gate don't
		/// </summary>
		[Fact]
		public void TheWayLiesInFrontOfTheGate()
		{
			Vector2 half = FarmPlots.FenceHalf(2);
			Assert.True(FarmFields.InGateWay(new Vector3(half.x + VikingDoors.StepOut, 0f, FarmPlots.GateAlong), half));
			Assert.False(FarmFields.InGateWay(new Vector3(half.x, 0f, FarmPlots.GateAlong), half));
			Assert.False(FarmFields.InGateWay(new Vector3(half.x + VikingDoors.StepOut, 0f, FarmPlots.GateAlong + FarmFields.GateWayHalf + 0.5f), half));
			Assert.False(FarmFields.InGateWay(new Vector3(-half.x - VikingDoors.StepOut, 0f, FarmPlots.GateAlong), half));
			Assert.False(FarmFields.InGateWay(new Vector3(FarmFields.GateWayStart(half) + FarmFields.GateWayLength + 0.5f, 0f, FarmPlots.GateAlong), half));
		}
	}
}
