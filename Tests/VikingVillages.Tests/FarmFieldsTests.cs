using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which points of the ground move to level a field or pen, and how the ground in front of its gate is sloped
	/// to it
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
		/// The slope reaches far enough for the most a field's ground, or a pen's in any biome, can rise or fall, so the
		/// end of the way meets it
		/// </summary>
		[Fact]
		public void TheWayReachesTheMostUnevenGround()
		{
			float reached = FarmFields.GateWaySlope * FarmFields.GateWayLength;
			Assert.True(reached >= FarmPlots.MaxUnevenness - Tolerance);
			for (int biome = ResourceBook.Meadows; biome <= ResourceBook.DeepNorth; biome++)
			{
				Assert.True(reached >= FarmPens.Unevenness(biome) - Tolerance);
			}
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

		/// <summary>
		/// Works out the points that move in the zone 64 meters across around a place, a point a meter
		/// </summary>
		/// <param name="plots">The ground to level</param>
		/// <param name="zone">The zone's middle</param>
		/// <param name="ground">The ground's height at each place east and north</param>
		/// <param name="kept">Whether every point is beside a piece</param>
		/// <returns>The heights of the points that move, by where they stand</returns>
		private static Dictionary<Vector2, float> Moves(List<FarmFields.LeveledPlot> plots, Vector3 zone, System.Func<float, float, float> ground, bool kept = false)
		{
			Dictionary<int, float> moves = FarmFields.GroundMoves(plots, zone, 32, 1f, 65, (int index) => ground(zone.x + index % 65 - 32f, zone.z + index / 65 - 32f), (Vector3 point, float from, float to) => kept);
			Dictionary<Vector2, float> placed = new Dictionary<Vector2, float>();
			foreach (KeyValuePair<int, float> move in moves)
			{
				placed[new Vector2(zone.x + move.Key % 65 - 32f, zone.z + move.Key / 65 - 32f)] = move.Value;
			}
			return(placed);
		}

		/// <summary>
		/// Ground already level across a plot and the way to its gate has no points to move
		/// </summary>
		[Fact]
		public void LevelGroundHasNothingToMove()
		{
			List<FarmFields.LeveledPlot> plots = new List<FarmFields.LeveledPlot> { new FarmFields.LeveledPlot { Center = new Vector3(3f, Level, 5f), Yaw = 30f, Half = FarmPlots.FenceHalf(2), GateWay = true } };
			Assert.Empty(Moves(plots, Vector3.zero, (float x, float z) => Level + 0.005f));
		}

		/// <summary>
		/// For plots turned any way across the corner where four zones meet, the points that move are the ones checking
		/// every point finds, to the same heights, and the zones agree along the edges they share. Leveling the ground
		/// they leave moves nothing more
		/// </summary>
		/// <param name="yaw">Which way the first plot's turned</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(22.5f)]
		[InlineData(90f)]
		[InlineData(200f)]
		public void MovesThePointsCheckingEveryPointFinds(float yaw)
		{
			System.Func<float, float, float> ground = (float x, float z) => Level + Mathf.Sin(x * 0.7f) + (z - 32f) * 0.3f;
			List<FarmFields.LeveledPlot> plots = new List<FarmFields.LeveledPlot>
			{
				new FarmFields.LeveledPlot { Center = new Vector3(32f, Level, 32f), Yaw = yaw, Half = FarmPlots.FenceHalf(2), GateWay = true },
				new FarmFields.LeveledPlot { Center = new Vector3(62f, Level + 1f, 34f), Yaw = yaw + 15f, Half = new Vector2(4f, 4f) }
			};
			Dictionary<Vector2, float> found = new Dictionary<Vector2, float>();
			foreach (Vector3 zone in new[] { new Vector3(0f, 0f, 0f), new Vector3(64f, 0f, 0f), new Vector3(0f, 0f, 64f), new Vector3(64f, 0f, 64f) })
			{
				foreach (KeyValuePair<Vector2, float> move in Moves(plots, zone, ground))
				{
					if (found.TryGetValue(move.Key, out float other))
					{
						Assert.Equal(other, move.Value, Tolerance);
					}
					found[move.Key] = move.Value;
				}
			}
			int expected = 0;
			for (int x = -32; x <= 96; x++)
			{
				for (int z = -32; z <= 96; z++)
				{
					float height = ground(x, z);
					foreach (FarmFields.LeveledPlot plot in plots)
					{
						Vector3 local = FarmPlots.Turn(new Vector3(x, 0f, z) - plot.Center, -plot.Yaw);
						Vector2 reach = plot.Half + new Vector2(FarmFields.LevelReach, FarmFields.LevelReach);
						if (Mathf.Abs(local.x) <= reach.x && Mathf.Abs(local.z) <= reach.y)
						{
							height = plot.Center.y;
						}
						else if (plot.GateWay && FarmFields.InGateWay(local, plot.Half))
						{
							height = FarmFields.GateWayHeight(height, plot.Center.y, local.x - FarmFields.GateWayStart(plot.Half));
						}
					}
					bool moves = (Mathf.Abs(height - ground(x, z)) >= 0.01f);
					Assert.Equal(moves, found.TryGetValue(new Vector2(x, z), out float moved));
					if (moves)
					{
						Assert.Equal(height, moved, Tolerance);
						expected++;
					}
				}
			}
			Assert.True(expected > 0);
			Assert.Empty(Moves(plots, Vector3.zero, (float x, float z) => (found.TryGetValue(new Vector2(x, z), out float moved) ? moved : ground(x, z))));
		}

		/// <summary>
		/// The way to one plot's gate doesn't slope another plot's leveled ground, whichever comes first
		/// </summary>
		/// <param name="gateFirst">Whether the plot with the gate comes first</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AGatesWayLeavesAnotherPlotLevel(bool gateFirst)
		{
			Vector2 half = FarmPlots.FenceHalf(1);
			float start = FarmFields.GateWayStart(half);
			FarmFields.LeveledPlot gated = new FarmFields.LeveledPlot { Center = new Vector3(0f, Level, 0f), Half = half, GateWay = true };
			FarmFields.LeveledPlot beside = new FarmFields.LeveledPlot { Center = new Vector3(start + 1.5f + half.x + FarmFields.LevelReach, Level + 3f, 0f), Half = half };
			List<FarmFields.LeveledPlot> plots = (gateFirst ? new List<FarmFields.LeveledPlot> { gated, beside } : new List<FarmFields.LeveledPlot> { beside, gated });
			Dictionary<Vector2, float> moves = Moves(plots, Vector3.zero, (float x, float z) => Level + 5f);
			Vector2 inside = new Vector2(Mathf.Ceil(start + 1.5f), 1f);
			Assert.True(FarmFields.InGateWay(new Vector3(inside.x, 0f, inside.y), half));
			Assert.Equal(Level + 3f, moves[inside], Tolerance);
		}

		/// <summary>
		/// The ground beside a building piece isn't sloped for a gate, while a plot's own ground is leveled all the same
		/// </summary>
		[Fact]
		public void GroundBesideAPieceIsntSloped()
		{
			Vector2 half = FarmPlots.FenceHalf(1);
			List<FarmFields.LeveledPlot> plots = new List<FarmFields.LeveledPlot> { new FarmFields.LeveledPlot { Center = new Vector3(0f, Level, 0f), Half = half, GateWay = true } };
			Vector2 way = new Vector2(Mathf.Floor(FarmFields.GateWayStart(half)) + 1f, FarmPlots.GateAlong);
			Assert.True(Moves(plots, Vector3.zero, (float x, float z) => Level + 5f).ContainsKey(way));
			Dictionary<Vector2, float> kept = Moves(plots, Vector3.zero, (float x, float z) => Level + 5f, true);
			Assert.False(kept.ContainsKey(way));
			Assert.Equal(Level, kept[Vector2.zero], Tolerance);
		}
	}
}
