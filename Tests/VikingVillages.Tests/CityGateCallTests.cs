using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's gates staying open at night for its Vikings coming in, and those shut out calling at a gate (see
	/// CityGates)
	/// </summary>
	public class CityGateCallTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with gates in the middle of its north and east sides
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2[] Gates = { new Vector2(0f, 40f), new Vector2(50f, 0f) };

		/// <summary>
		/// Checks that a Viking's note that it's passing through the gates counts for PassFresh seconds and no longer, and
		/// never before it's noted
		/// </summary>
		[Fact]
		public void PassingLastsAWhile()
		{
			long noted = new System.DateTime(2026, 12, 9, 22, 0, 0).Ticks;
			long second = System.TimeSpan.TicksPerSecond;
			Assert.True(CityGates.StillPassing(noted, noted));
			Assert.True(CityGates.StillPassing(noted, noted + (long)(CityGates.PassFresh * second) - 1L));
			Assert.False(CityGates.StillPassing(noted, noted + (long)(CityGates.PassFresh * second)));
			Assert.False(CityGates.StillPassing(0L, noted));
		}

		/// <summary>
		/// Checks that the gates open at night for any Viking passing through with no enemy near one, and with an enemy
		/// near one, only for a Viking coming in who is nearer their gate than the enemy is to its own
		/// </summary>
		/// <param name="outside">Whether the Viking is outside the walls, coming in</param>
		/// <param name="fromGate">How far the Viking is from their gate, in meters</param>
		/// <param name="enemyFromGate">How far the enemy is from its gate, in meters, or null with none</param>
		/// <param name="expected">True when the gates open for the Viking</param>
		[Theory]
		[InlineData(true, 40f, null, true)]
		[InlineData(false, 40f, null, true)]
		[InlineData(false, 5f, 25f, false)]
		[InlineData(true, 12f, 25f, true)]
		[InlineData(true, 28f, 25f, false)]
		[InlineData(true, 25f, 25f, false)]
		public void CountsOnlyAheadOfAnEnemy(bool outside, float fromGate, float? enemyFromGate, bool expected)
		{
			Assert.Equal(expected, CityGates.CountsPassing(outside, fromGate, enemyFromGate));
		}

		/// <summary>
		/// Checks that the distance from the gates is to the nearest of them
		/// </summary>
		[Fact]
		public void MeasuresFromTheNearestGate()
		{
			Assert.Equal(10f, CityGates.FromNearestGate(Gates, new Vector2(0f, 50f)), 3);
			Assert.Equal(5f, CityGates.FromNearestGate(Gates, new Vector2(53f, 4f)), 3);
		}

		/// <summary>
		/// Checks that only a Viking within PassReach of a gate counts as near one, inside the walls or out, whichever
		/// gate it is
		/// </summary>
		[Fact]
		public void NearOnlyWithinReach()
		{
			Assert.True(CityGates.NearGate(Gates, new Vector2(0f, 40f + CityGates.PassReach)));
			Assert.True(CityGates.NearGate(Gates, new Vector2(0f, 40f - 30f)));
			Assert.True(CityGates.NearGate(Gates, new Vector2(50f + 20f, 10f)));
			Assert.False(CityGates.NearGate(Gates, new Vector2(0f, 40f + CityGates.PassReach + 1f)));
			Assert.False(CityGates.NearGate(Gates, new Vector2(-50f - 60f, -40f - 60f)));
		}

		/// <summary>
		/// Checks that a Viking shut out calls from straight out of the gate, just past the moat, within sight of the
		/// guards
		/// </summary>
		[Fact]
		public void CallsFromPastTheMoat()
		{
			Vector2 north = CityGates.CallPoint(Line, Gates[0], 8.5f);
			Assert.Equal(0f, north.x, 3);
			Assert.Equal(40f + 8.5f + CityGates.CallPast, north.y, 3);
			Vector2 east = CityGates.CallPoint(Line, Gates[1], 8.5f);
			Assert.Equal(50f + 8.5f + CityGates.CallPast, east.x, 3);
			Assert.Equal(0f, east.y, 3);
			Assert.True(CityGates.ShutOut(Line, 3f, north, 0f));
		}

		/// <summary>
		/// Checks that a Viking shut out on the stakes' strip between the walls and the moat calls from beside the gate's
		/// drawbridge on its own side of it, halfway across the strip - clear of the deck and short of the nearest stakes
		/// - and one past the moat from past it as before
		/// </summary>
		[Fact]
		public void CallsFromBesideTheBridgeOnTheStrip()
		{
			float aside = CityPlan.DrawbridgeHalf + CityGates.StripCallAside;
			Vector2 west = CityGates.CallPoint(Line, Gates[0], 1f, 4f, 8.5f, new Vector2(-1f, 42f));
			Assert.Equal(-aside, west.x, 3);
			Assert.Equal(42.5f, west.y, 3);
			Vector2 east = CityGates.CallPoint(Line, Gates[0], 1f, 4f, 8.5f, new Vector2(2f, 43.5f));
			Assert.Equal(aside, east.x, 3);
			Assert.Equal(42.5f, east.y, 3);
			Vector2 south = CityGates.CallPoint(Line, Gates[1], 1f, 4f, 8.5f, new Vector2(52f, -1f));
			Assert.Equal(52.5f, south.x, 3);
			Assert.Equal(-aside, south.y, 3);
			Assert.True(aside > CityPlan.DrawbridgeHalf);
			Assert.True(aside < CityPlan.StakeGateClear - CityPlan.StakeHalfWidth);
			Assert.True(CityGates.ShutOut(Line, 4f, west, 0f));
			Assert.False(CityMoat.InMoat(Line, Gates, Line.Grow(4f), Line.Grow(8.5f), west, 0f));
			Vector2 past = CityGates.CallPoint(Line, Gates[0], 1f, 4f, 8.5f, new Vector2(1f, 52f));
			Assert.Equal(0f, past.x, 3);
			Assert.Equal(40f + 8.5f + CityGates.CallPast, past.y, 3);
		}

		/// <summary>
		/// Checks that a Viking gives up calling at a gate only when its walk to call there failed out of the guards'
		/// sight, and calls from where it got to otherwise
		/// </summary>
		[Fact]
		public void GivesUpCallingOutOfSight()
		{
			Assert.True(VillageLife.GivesUpCalling(true, CityGates.WaveReach + 1f));
			Assert.True(VillageLife.GivesUpCalling(true, 64f));
			Assert.False(VillageLife.GivesUpCalling(true, CityGates.WaveReach));
			Assert.False(VillageLife.GivesUpCalling(true, 12f));
			Assert.False(VillageLife.GivesUpCalling(false, 64f));
		}

		/// <summary>
		/// Checks that a Viking leaves the gate it gave up calling at be until its time is up, and calls at any other gate
		/// meanwhile
		/// </summary>
		[Fact]
		public void LeavesAGivenUpGateBeAWhile()
		{
			Vector3 north = new Vector3(0f, 39.5f, 40f);
			Vector3 east = new Vector3(50f, 39.5f, 0f);
			Assert.True(VillageLife.GateCallHeldOff(north, north, 100f, 160f));
			Assert.True(VillageLife.GateCallHeldOff(new Vector3(0.5f, 41f, 40f), north, 159.9f, 160f));
			Assert.False(VillageLife.GateCallHeldOff(north, north, 160f, 160f));
			Assert.False(VillageLife.GateCallHeldOff(east, north, 100f, 160f));
			Assert.False(VillageLife.GateCallHeldOff(north, Vector3.zero, 100f, -1f));
		}

		/// <summary>
		/// Checks that the Watch Viking calling down to the guard by the gate names them by the name they're given, and
		/// with no name just calls for the gates
		/// </summary>
		[Fact]
		public void CallsDownToTheGuardByName()
		{
			Assert.Equal("Astrid, open the gates!", VikingSpeech.Address(CityGates.CallDown, "Astrid", "", "", "", ""));
			Assert.Equal("Open the gates!", VikingSpeech.Address(CityGates.CallDown, "", "", "", "", ""));
		}
	}
}
