using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's gates held open at night for those who wave at them, and its Vikings picking a gate and calling at
	/// it (see CityGates and CityGateHolds)
	/// </summary>
	public class CityGateCallTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with gates in the middle of its north and east sides
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2[] Gates = { new Vector2(0f, 40f), new Vector2(50f, 0f) };

		/// <summary>
		/// Checks that a gate is held for someone until a while after it opened or they last waved, whichever is later, and
		/// longer while no guard has opened it
		/// </summary>
		[Fact]
		public void HoldsAGateAWhile()
		{
			Assert.True(CityGateHolds.TimeLeft(0f, null));
			Assert.True(CityGateHolds.TimeLeft(CityGateHolds.OpenWait - 1f, null));
			Assert.False(CityGateHolds.TimeLeft(CityGateHolds.OpenWait, null));
			Assert.True(CityGateHolds.TimeLeft(60f, CityGateHolds.HoldOpen - 1f));
			Assert.True(CityGateHolds.TimeLeft(5f, 60f));
			Assert.False(CityGateHolds.TimeLeft(60f, CityGateHolds.HoldOpen));
		}

		/// <summary>
		/// Checks that someone coming in is through a gate only well inside the walls, and someone heading out only past
		/// the moat, where those shut out call from
		/// </summary>
		[Fact]
		public void ThroughOnlyClearOfTheGate()
		{
			Assert.False(CityGateHolds.Through(Line, 8.5f, new Vector2(0f, 60f), false));
			Assert.False(CityGateHolds.Through(Line, 8.5f, new Vector2(0f, 40f - CityGateHolds.ThroughIn + 0.5f), false));
			Assert.True(CityGateHolds.Through(Line, 8.5f, new Vector2(0f, 40f - CityGateHolds.ThroughIn - 0.5f), false));
			Assert.False(CityGateHolds.Through(Line, 8.5f, new Vector2(0f, 20f), true));
			Assert.False(CityGateHolds.Through(Line, 8.5f, new Vector2(0f, 40f + 8.5f), true));
			Assert.True(CityGateHolds.Through(Line, 8.5f, new Vector2(0f, 40f + 8.5f + CityGates.CallPast + 0.5f), true));
		}

		/// <summary>
		/// Checks that a Viking goes to the nearest gate with guards, to the nearest when none has any, and to none once
		/// they've given up on them all
		/// </summary>
		[Fact]
		public void PicksTheNearestGuardedGate()
		{
			Vector2 north = new Vector2(0f, 60f);
			Assert.Equal(0, CityGateWait.PickGate(Gates, north, new bool[] { true, true }, (int gate) => false, -1));
			Assert.Equal(1, CityGateWait.PickGate(Gates, north, new bool[] { false, true }, (int gate) => false, -1));
			Assert.Equal(0, CityGateWait.PickGate(Gates, north, new bool[] { false, false }, (int gate) => false, -1));
			Assert.Equal(1, CityGateWait.PickGate(Gates, north, new bool[] { true, true }, (int gate) => gate == 0, 0));
			Assert.Equal(-1, CityGateWait.PickGate(Gates, north, new bool[] { true, true }, (int gate) => true, 0));
		}

		/// <summary>
		/// Checks that a Viking keeps to the gate they were going to while another is only a little nearer, but not once
		/// it's much nearer or theirs has no guards left
		/// </summary>
		[Fact]
		public void KeepsToItsGate()
		{
			bool[] guarded = { true, true };
			// The gates are 55 m and 45 m off, then 81 m and 20 m
			Assert.Equal(0, CityGateWait.PickGate(Gates, new Vector2(55f, 45f), guarded, (int gate) => false, 0));
			Assert.Equal(1, CityGateWait.PickGate(Gates, new Vector2(70f, 0f), guarded, (int gate) => false, 0));
			Assert.Equal(1, CityGateWait.PickGate(Gates, new Vector2(55f, 45f), new bool[] { false, true }, (int gate) => false, 0));
		}

		/// <summary>
		/// Checks that a Viking passes over a gate an enemy keeps shut for another, however near or guarded it is and even
		/// when they were going to it, and picks as with no enemy about when all of them are kept shut
		/// </summary>
		[Fact]
		public void PassesOverAGateKeptShut()
		{
			Vector2 north = new Vector2(0f, 60f);
			bool[] guarded = { true, true };
			bool[] northShut = { true, false };
			Assert.Equal(1, CityGateWait.PickGate(Gates, north, guarded, (int gate) => false, -1, northShut));
			Assert.Equal(1, CityGateWait.PickGate(Gates, north, guarded, (int gate) => false, 0, northShut));
			Assert.Equal(1, CityGateWait.PickGate(Gates, north, new bool[] { true, false }, (int gate) => false, -1, northShut));
			Assert.Equal(0, CityGateWait.PickGate(Gates, north, guarded, (int gate) => gate == 1, -1, northShut));
			Assert.Equal(0, CityGateWait.PickGate(Gates, north, guarded, (int gate) => false, -1, new bool[] { true, true }));
			Assert.Equal(0, CityGateWait.PickGate(Gates, new Vector2(55f, 45f), guarded, (int gate) => false, 0, new bool[] { true, true }));
		}

		/// <summary>
		/// Checks that the gate nearest a Viking outside is the one kept open for them through a raid, staying theirs while
		/// another is only a little nearer
		/// </summary>
		[Fact]
		public void KeepsTheNearestGateOpenInARaid()
		{
			Assert.Equal(0, CityGateWait.NearestGate(Gates, new Vector2(0f, 60f), -1));
			Assert.Equal(1, CityGateWait.NearestGate(Gates, new Vector2(55f, 45f), -1));
			Assert.Equal(0, CityGateWait.NearestGate(Gates, new Vector2(55f, 45f), 0));
			Assert.Equal(1, CityGateWait.NearestGate(Gates, new Vector2(70f, 0f), 0));
			Assert.Equal(-1, CityGateWait.NearestGate(new Vector2[0], Vector2.zero, -1));
		}

		/// <summary>
		/// Checks that a gate opens at night for any Viking passing through with no enemy near it, and with an enemy near
		/// it, only for a Viking coming in who is nearer it than the enemy is
		/// </summary>
		/// <param name="outside">Whether the Viking is outside the walls, coming in</param>
		/// <param name="fromGate">How far the Viking is from the gate, in meters</param>
		/// <param name="enemyFromGate">How far the enemy is from the gate, in meters, or null with none</param>
		/// <param name="expected">True when the gate opens for the Viking</param>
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
		/// How far a Viking's body reaches out from its middle, from the player's prefab, in meters
		/// </summary>
		private const float Body = 0.49f;

		/// <summary>
		/// Checks that Vikings calling from past the moat are clear of where the drawbridge comes down at a gate on every
		/// side, wherever within reach of the spot they stop, while those standing where its deck lands aren't
		/// </summary>
		/// <param name="side">The side the gate is on</param>
		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void CallsClearOfTheBridge(int side)
		{
			Vector2 outward = CityLayout.Sides[side];
			Vector2 axis = CityWalls.AxisOf(side);
			Vector2 gate = outward * CityLayout.Reach(Line, side);
			Vector2 call = CityGates.CallPoint(Line, gate, 8.5f);
			Assert.Equal(VillageLife.GateCallReach, CityGates.CallReach(Line, 4f, call));
			Assert.False(CityGates.UnderLanding(Line, gate, call, Body));
			Assert.False(CityGates.UnderLanding(Line, gate, call - outward * VillageLife.GateCallReach, Body));
			Assert.True(CityGates.UnderLanding(Line, gate, gate + outward * 10f, Body));
			Assert.True(CityGates.UnderLanding(Line, gate, gate + outward * 11f, Body));
			Assert.True(CityGates.UnderLanding(Line, gate, gate + outward * 10f + axis * 2.5f, Body));
			Vector2 strip = CityGates.CallPoint(Line, gate, 1f, 4f, 8.5f, gate + outward * 2f + axis);
			Assert.Equal(CityGates.StripCallReach, CityGates.CallReach(Line, 4f, strip));
			Assert.False(CityGates.UnderLanding(Line, gate, strip, Body));
			Assert.False(CityGates.UnderLanding(Line, gate, strip - axis * CityGates.StripCallReach, Body));
		}

		/// <summary>
		/// Checks that a Viking keeps clear of a drawbridge about to come down only out of danger - never with an enemy to
		/// fight or hurt lately, and running from one only while it's far off and not after them
		/// </summary>
		/// <param name="enemy">How far their enemy is, or null with none</param>
		/// <param name="afterIt">Whether the enemy is after them</param>
		/// <param name="hurt">Whether they were hurt lately</param>
		/// <param name="runs">Whether they're running from danger</param>
		/// <param name="expected">Whether they step clear</param>
		[Theory]
		[InlineData(null, false, false, false, true)]
		[InlineData(null, false, false, true, true)]
		[InlineData(null, false, true, true, false)]
		[InlineData(40f, false, false, false, false)]
		[InlineData(40f, false, false, true, true)]
		[InlineData(40f, true, false, true, false)]
		[InlineData(10f, false, false, true, false)]
		public void StepsClearOnlyOutOfDanger(float? enemy, bool afterIt, bool hurt, bool runs, bool expected)
		{
			Assert.Equal(expected, VillageLife.StandsClear(enemy, afterIt, hurt, runs));
		}

		/// <summary>
		/// Checks that those who called at a gate stay put as its drawbridge comes down, unless they're in danger, and that
		/// the gate is held open for them well past that
		/// </summary>
		[Fact]
		public void CallersWaitForTheDeck()
		{
			Assert.True(CityGates.WaitsForDeck(true, 0f, false));
			Assert.True(CityGates.WaitsForDeck(true, CityGates.BridgeFall - 0.1f, false));
			Assert.False(CityGates.WaitsForDeck(true, CityGates.BridgeFall, false));
			Assert.False(CityGates.WaitsForDeck(true, 0f, true));
			Assert.False(CityGates.WaitsForDeck(false, 0f, false));
			Assert.True(CityGateHolds.TimeLeft(60f, VillageLife.GateLookInterval + CityGates.BridgeFall));
		}

		/// <summary>
		/// Checks that a Viking waits clear of a drawbridge until after another gate's guards step in to open it, and is
		/// left alone for longer than that once they give up
		/// </summary>
		[Fact]
		public void WaitsForTheBridgeLongEnough()
		{
			Assert.True(CityGates.BridgeWaitMost > CityGates.OthersAfter);
			Assert.True(CityGates.BridgeWaitAgain > CityGates.BridgeWaitMost);
			Assert.True(CityGates.BridgeFall > 1f);
		}

		/// <summary>
		/// Checks that the box looked in for someone under a raised drawbridge lies out from it whichever way it faces,
		/// from under the ground, which lies 0.2 meters above where the drawbridge stands, to over a Viking's knees there
		/// </summary>
		/// <param name="x">The outward direction along x</param>
		/// <param name="z">The outward direction along z</param>
		/// <param name="turnY">The y of the rotation turning the drawbridge's x axis that way</param>
		/// <param name="turnW">The w of that rotation</param>
		[Theory]
		[InlineData(1f, 0f, 0f, 1f)]
		[InlineData(-1f, 0f, 1f, 0f)]
		[InlineData(0f, 1f, -0.70710678f, 0.70710678f)]
		[InlineData(0f, -1f, 0.70710678f, 0.70710678f)]
		public void LooksWhereTheBridgeLands(float x, float z, float turnY, float turnW)
		{
			Vector3 bridge = new Vector3(5800f, 46.5f, 2131.75f);
			Vector3 middle = CityGates.LandingMiddle(bridge, new Quaternion(0f, turnY, 0f, turnW));
			Vector3 half = CityGates.LandingHalf();
			Vector3 outward = new Vector3(x, 0f, z);
			Vector3 offset = middle - bridge;
			Assert.Equal(half.x, Vector3.Dot(offset, outward), 2);
			Assert.Equal(0f, Vector3.Dot(offset, new Vector3(-z, 0f, x)), 2);
			Assert.True(middle.y - half.y < 46.5f - 0.8f);
			Assert.True(middle.y + half.y > 46.7f + 0.5f);
			Assert.True(half.x * 2f > CityGates.BridgeLength);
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
		/// Checks that a Viking leaves a gate they gave up on be longer each time they give up, up to a most
		/// </summary>
		[Fact]
		public void LeavesAGivenUpGateBeLongerEachTime()
		{
			Assert.Equal(60f, VillageLife.GateRetryAfter(1), 3);
			Assert.Equal(120f, VillageLife.GateRetryAfter(2), 3);
			Assert.Equal(240f, VillageLife.GateRetryAfter(3), 3);
			Assert.Equal(240f, VillageLife.GateRetryAfter(9), 3);
		}

		/// <summary>
		/// Checks that the rest of a party stay quiet after one of them calls at a gate until that one has had time to call
		/// again, and call themselves once it has stopped
		/// </summary>
		[Fact]
		public void OnePartyMemberCallsForAll()
		{
			long now = NetTime.Ticks(1000f);
			Assert.False(CityGateParty.Quiet(now, 0L));
			Assert.True(CityGateParty.Quiet(now, now));
			Assert.True(CityGateParty.Quiet(now, now - NetTime.Ticks(VillageLife.GateCallAgain + CityGateParty.HearAgain)));
			Assert.False(CityGateParty.Quiet(now, now - NetTime.Ticks(CityGateParty.QuietFor)));
		}

		/// <summary>
		/// Checks that each of a party getting to a gate together first calls after the one before them, whatever their
		/// rolls, so the later ones hear the first
		/// </summary>
		[Fact]
		public void PartyMembersDontCallAtOnce()
		{
			Assert.Equal(VillageLife.GateFirstCallMin, CityGateParty.FirstCallAfter(0, 0f), 3);
			Assert.Equal(VillageLife.GateFirstCallMax, CityGateParty.FirstCallAfter(0, 1f), 3);
			for (int ahead = 0; ahead < 4; ahead++)
			{
				Assert.True(CityGateParty.FirstCallAfter(ahead + 1, 0f) > CityGateParty.FirstCallAfter(ahead, 1f) + VillageLife.GateLookInterval);
			}
		}

		/// <summary>
		/// Checks that guests never call at a gate in the vikings' words, and that the Ambassador and an envoy's Dvergr
		/// vikings each have their own
		/// </summary>
		[Fact]
		public void GuestsCallInTheirOwnWords()
		{
			Dictionary<string, string> values = EnvoySpeech.Values("", "Grenvik", "", "", false);
			values[EnvoySpeech.JarlToken] = "Sigrid";
			foreach (string[] lines in new[] { EnvoySpeech.DvergrGateCalls, EnvoySpeech.AmbassadorGateCalls, EnvoySpeech.VikingGateCalls })
			{
				foreach (string line in lines)
				{
					Assert.True(EnvoySpeech.Fits(line, values));
					Assert.DoesNotContain(line, CityGates.LetMeIn);
				}
			}
			Assert.Same(EnvoySpeech.DvergrGateCalls, EnvoySpeech.GateCalls(false, false));
			Assert.Same(EnvoySpeech.VikingGateCalls, EnvoySpeech.GateCalls(true, false));
			Assert.Same(EnvoySpeech.AmbassadorGateCalls, EnvoySpeech.GateCalls(false, true));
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
