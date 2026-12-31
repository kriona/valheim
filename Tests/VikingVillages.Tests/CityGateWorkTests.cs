using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's gate guards opening and closing the gates - which of a gate's two does it, and where they stand
	/// (see CityGates.WorksGates and CityWatch.GatePoint)
	/// </summary>
	public class CityGateWorkTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with a gate in the middle of its north side
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2 Gate = new Vector2(0f, 40f);

		/// <summary>
		/// Checks that the guard on the ground works their gate at once, and the one on the wall only once it has waited for
		/// the other a while, or at once while the other is away - and another gate's guards only once it has waited longer
		/// </summary>
		[Fact]
		public void WallGuardBacksUp()
		{
			Assert.True(CityGates.WorksGates(true, 0, 0.0, false));
			Assert.False(CityGates.WorksGates(true, 1, 0.0, false));
			Assert.False(CityGates.WorksGates(true, 1, CityGates.BackupAfter - 0.1, false));
			Assert.True(CityGates.WorksGates(true, 1, CityGates.BackupAfter, false));
			Assert.True(CityGates.WorksGates(true, 1, 0.0, true));
			Assert.False(CityGates.WorksGates(false, 0, CityGates.BackupAfter, false));
			Assert.False(CityGates.WorksGates(false, 0, CityGates.OthersAfter - 0.1, false));
			Assert.True(CityGates.WorksGates(false, 0, CityGates.OthersAfter, false));
			Assert.True(CityGates.WorksGates(false, 1, CityGates.OthersAfter, false));
		}

		/// <summary>
		/// Checks that someone on the ground in a gate's gateway, from just inside the gate out to the moat, is in it, and
		/// not one farther in, beside it, out past the moat's near bank, at another side's gate or up on the walkway
		/// </summary>
		[Fact]
		public void FindsWhoIsInTheGateway()
		{
			Assert.True(CityGates.InGateway(Line, Gate, 4f, new Vector2(0f, 40f), 0f));
			Assert.True(CityGates.InGateway(Line, Gate, 4f, new Vector2(2f, 43.5f), 0.5f));
			Assert.True(CityGates.InGateway(Line, Gate, 4f, new Vector2(-1f, 40f - CityGates.GatewayIn), 0f));
			Assert.False(CityGates.InGateway(Line, Gate, 4f, new Vector2(0f, 40f - CityGates.GatewayIn - 0.1f), 0f));
			Assert.False(CityGates.InGateway(Line, Gate, 4f, new Vector2(3f, 40f), 0f));
			Assert.False(CityGates.InGateway(Line, Gate, 4f, new Vector2(0f, 44.5f), 0f));
			Assert.False(CityGates.InGateway(Line, Gate, 4f, new Vector2(50f, 0f), 0f));
			Assert.False(CityGates.InGateway(Line, Gate, 4f, new Vector2(0f, 41f), CityGates.GatewayRise + 0.1f));
		}

		/// <summary>
		/// Checks that a cart in a gateway or anywhere on its lowered drawbridge is in the way through the gate, and one
		/// past the way's edges, down in the moat or up on the walkway isn't
		/// </summary>
		/// <param name="along">How far along the wall from the gate it stands, in meters</param>
		/// <param name="outward">How far out from the walls' line it stands, in meters</param>
		/// <param name="rise">How far above the city's ground it stands, in meters</param>
		/// <param name="blocks">Whether it's in the way</param>
		[Theory]
		[InlineData(0f, 0f, 0f, true)]
		[InlineData(1.6f, 1.2f, 0.6f, true)]
		[InlineData(-1.4f, 4.4f, 0.8f, true)]
		[InlineData(-0.6f, 0.6f, 0.6f, true)]
		[InlineData(0f, 10.7f, 0.2f, true)]
		[InlineData(0f, 10.9f, 0.2f, false)]
		[InlineData(0f, -2.9f, 0f, true)]
		[InlineData(0f, -3.1f, 0f, false)]
		[InlineData(2.4f, 1f, 0f, false)]
		[InlineData(-2.4f, 1f, 0f, false)]
		[InlineData(0f, 5f, -4f, false)]
		[InlineData(0f, 1f, 3.1f, false)]
		public void FindsWhatBlocksTheGate(float along, float outward, float rise, bool blocks)
		{
			Assert.Equal(blocks, CityGates.BlocksGate(Line, Gate, Gate + new Vector2(along, outward), rise, 0f));
		}

		/// <summary>
		/// Checks that a margin widens the way through a gate on every side
		/// </summary>
		[Fact]
		public void MarginWidensTheWayThroughTheGate()
		{
			Assert.True(CityGates.BlocksGate(Line, Gate, Gate + new Vector2(3.2f, 1f), 0f, 1f));
			Assert.True(CityGates.BlocksGate(Line, Gate, Gate + new Vector2(0f, -3.9f), 0f, 1f));
			Assert.True(CityGates.BlocksGate(Line, Gate, Gate + new Vector2(0f, 11.7f), 0f, 1f));
			Assert.False(CityGates.BlocksGate(Line, Gate, Gate + new Vector2(3.4f, 1f), 0f, 1f));
			Assert.False(CityGates.BlocksGate(Line, Gate, Gate + new Vector2(0f, -4.1f), 0f, 1f));
		}

		/// <summary>
		/// Checks that the gate a path leads through is found, the first of two, wherever along a stretch it stands, and
		/// none for a path that only passes by one, or with no path
		/// </summary>
		[Fact]
		public void FindsTheGateOnAPath()
		{
			Vector2[] gates = { new Vector2(0f, 40f), new Vector2(0f, -40f) };
			Vector3 anchor = new Vector3(1000f, 30f, 2000f);
			Vector3 middle = anchor;
			Vector3 north = anchor + new Vector3(1f, 5f, 60f);
			Vector3 south = anchor + new Vector3(-1f, 0f, -60f);
			Assert.Equal(0, CityGates.GateAlong(gates, anchor, middle, new List<Vector3> { north }));
			Assert.Equal(1, CityGates.GateAlong(gates, anchor, middle, new List<Vector3> { anchor + new Vector3(5f, 0f, -10f), south }));
			Assert.Equal(1, CityGates.GateAlong(gates, anchor, south, new List<Vector3> { north }));
			Assert.Equal(0, CityGates.GateAlong(gates, anchor, north, new List<Vector3> { south }));
			Assert.Equal(-1, CityGates.GateAlong(gates, anchor, middle, new List<Vector3> { anchor + new Vector3(5f, 0f, 60f), anchor + new Vector3(30f, 0f, 60f) }));
			Assert.Equal(-1, CityGates.GateAlong(gates, anchor, anchor + new Vector3(0f, 0f, 40f), new List<Vector3>()));
		}

		/// <summary>
		/// Checks that a walk's length, how far it ended from its start and the farthest it got are measured across the
		/// ground, for one walking a loop back to where it started, and one that never moved
		/// </summary>
		[Fact]
		public void MeasuresAWalk()
		{
			List<Vector3> loop = new List<Vector3> { Vector3.zero, new Vector3(3f, 1f, 0f), new Vector3(3f, 2f, 4f), Vector3.zero };
			VillageLife.MeasureWalk(loop, out float covered, out float ended, out float farthest);
			Assert.Equal(12f, covered, 3);
			Assert.Equal(0f, ended, 3);
			Assert.Equal(5f, farthest, 3);
			VillageLife.MeasureWalk(new List<Vector3> { Vector3.one }, out covered, out ended, out farthest);
			Assert.Equal(0f, covered + ended + farthest, 3);
		}

		/// <summary>
		/// Checks that a guard shouts the lines for what it's doing - opening by day or night, in a raid too for someone
		/// outside, going out to fight a raid, and closing for the night or a raid
		/// </summary>
		[Fact]
		public void ShoutsWhatItDoes()
		{
			Assert.Same(CityGates.OpenLines, CityGates.WorkLines(true, false, false, false));
			Assert.Same(CityGates.NightOpenLines, CityGates.WorkLines(true, false, true, false));
			Assert.Same(CityGates.OpenLines, CityGates.WorkLines(true, true, false, false));
			Assert.Same(CityGates.NightOpenLines, CityGates.WorkLines(true, true, true, false));
			Assert.Same(CityGates.SallyLines, CityGates.WorkLines(true, true, false, true));
			Assert.Same(CityGates.SallyLines, CityGates.WorkLines(true, true, true, true));
			Assert.Same(CityGates.CloseLines, CityGates.WorkLines(false, false, true, false));
			Assert.Same(CityGates.RaidCloseLines, CityGates.WorkLines(false, true, false, false));
			Assert.Same(CityGates.RaidCloseLines, CityGates.WorkLines(false, true, true, false));
		}

		/// <summary>
		/// Checks that a guard stands to work the gates straight in from its post, on the same side of the way in, nearer
		/// the gate
		/// </summary>
		[Fact]
		public void StandsInFrontOfItsPost()
		{
			for (int place = 0; place < 2; place++)
			{
				Vector2 post = CityWatch.GatePoint(Line, Gate, place, 6f);
				Vector2 work = CityWatch.GatePoint(Line, Gate, place, CityWatch.GateWorkIn);
				Assert.Equal(post.x, work.x, 3);
				Assert.Equal(40f - CityWatch.GateWorkIn, work.y, 3);
				Assert.Equal(2f, Mathf.Abs(work.x), 3);
			}
			Assert.NotEqual(CityWatch.GatePoint(Line, Gate, 0, CityWatch.GateWorkIn).x, CityWatch.GatePoint(Line, Gate, 1, CityWatch.GateWorkIn).x);
		}

		/// <summary>
		/// Checks that a guard held up on its way works the gates from where it stands only near its spot, inside the
		/// gate and on the city's ground - not in the gateway on the gate's line, outside it, farther off or up on the
		/// walls
		/// </summary>
		[Fact]
		public void WorksTheGatesFromNearItsSpot()
		{
			Vector2 work = CityWatch.GatePoint(Line, Gate, 0, CityWatch.GateWorkIn);
			Vector3 spot = new Vector3(work.x, 10f, work.y);
			Vector3 gate = new Vector3(Gate.x, 10f, Gate.y);
			Vector2 inward = CityWatch.Inward(Line, Gate);
			Assert.True(VillageLife.WorksGatesFrom(spot, spot, gate, inward));
			Assert.True(VillageLife.WorksGatesFrom(new Vector3(spot.x - 0.5f, 10.2f, 39f), spot, gate, inward));
			Assert.False(VillageLife.WorksGatesFrom(new Vector3(spot.x - 0.5f, 10f, 39.7f), spot, gate, inward));
			Assert.False(VillageLife.WorksGatesFrom(new Vector3(0f, 10f, 41f), spot, gate, inward));
			Assert.False(VillageLife.WorksGatesFrom(new Vector3(-spot.x, 10f, spot.z), spot, gate, inward));
			Assert.False(VillageLife.WorksGatesFrom(new Vector3(spot.x, 13f, spot.z), spot, gate, inward));
		}

		/// <summary>
		/// Checks that a gate guard works the gates in a fight only while it keeps clear of a tough monster or takes cover
		/// from it, with the monster farther from its spot than the vikings keeping clear stand
		/// </summary>
		/// <param name="keepsClear">Whether it keeps clear of the monster</param>
		/// <param name="charging">Whether it charges the monster</param>
		/// <param name="holdingOff">Whether it holds the monster off</param>
		/// <param name="caught">Whether the monster caught it</param>
		/// <param name="afterIt">Whether the monster is after it</param>
		/// <param name="toSpot">How far the monster is from its spot</param>
		/// <param name="expected">True when it works the gates</param>
		[Theory]
		[InlineData(true, false, false, false, false, 30f, true)]
		[InlineData(false, false, false, false, false, 30f, false)]
		[InlineData(true, true, false, false, false, 30f, false)]
		[InlineData(true, false, true, false, false, 30f, false)]
		[InlineData(true, false, false, true, false, 30f, false)]
		[InlineData(true, false, false, false, true, 30f, false)]
		[InlineData(true, false, false, false, false, 10f, false)]
		public void WorksTheGatesWhileKeepingClear(bool keepsClear, bool charging, bool holdingOff, bool caught, bool afterIt, float toSpot, bool expected)
		{
			Assert.Equal(expected, VillageLife.WorksGatesInFight(keepsClear, charging, holdingOff, caught, afterIt, toSpot, 11f));
		}
	}
}
