using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's Farmers waiting at a gate for it to open in the morning (see CityGateWait and GateWaitSpeech)
	/// </summary>
	public class CityGateWaitTests
	{
		/// <summary>
		/// Checks that a Farmer sets out early enough to walk the roads to the gate by 5:55, and waits until 6:00
		/// </summary>
		[Fact]
		public void SetsOutToReachTheGateBy555()
		{
			// 1800 seconds a day makes an hour before dawn 45 seconds - 50 m at 2 m/s, through roads 1.4 times as long, is
			// 35 seconds, or 47 minutes on the clock
			float leave = CityGateWait.LeaveHour(50f, 2f, 1800f);
			Assert.Equal(CityGateWait.ReachHour - 35f / 45f, leave, 3);
			Assert.Equal(35f, DayClock.SecondsUntil(leave, CityGateWait.ReachHour - leave, 1800f), 2);
			Assert.False(CityGateWait.Due(leave - 0.01f, leave));
			Assert.True(CityGateWait.Due(leave, leave));
			Assert.True(CityGateWait.Due(5.99f, leave));
			Assert.False(CityGateWait.Due(6f, leave));
			Assert.Equal(CityGateWait.ReachHour, CityGateWait.LeaveHour(50f, 0f, 1800f));
			Assert.True(CityGateWait.Waits(CityProfessions.Profession.Farmer, false));
			Assert.True(CityGateWait.Waits(CityProfessions.Profession.Weaver, true));
			Assert.False(CityGateWait.Waits(CityProfessions.Profession.Weaver, false));
			Assert.False(CityGateWait.Waits(CityProfessions.Profession.Baker, true));
			Assert.Equal(CitySchedule.Activity.WakeUp, CitySchedule.OnTime(CityProfessions.Profession.Weaver, CityProfessions.Shift.Morning, 5.5f));
			Assert.Equal(CitySchedule.Activity.Work, CitySchedule.OnTime(CityProfessions.Profession.Weaver, CityProfessions.Shift.Morning, 6f));
		}

		/// <summary>
		/// Checks that the Farmers take turns over the gates with a farm, any past the last starting over from the first,
		/// and none for a viking that isn't a Farmer or a city with no farm
		/// </summary>
		[Fact]
		public void FarmersTakeTurnsOverTheFarmGates()
		{
			Assert.Equal(0, CityGateWait.FarmerGate(0, 2));
			Assert.Equal(1, CityGateWait.FarmerGate(1, 2));
			Assert.Equal(0, CityGateWait.FarmerGate(2, 2));
			Assert.Equal(0, CityGateWait.FarmerGate(1, 1));
			Assert.Equal(-1, CityGateWait.FarmerGate(-1, 2));
			Assert.Equal(-1, CityGateWait.FarmerGate(0, 0));
			// The city's 4th Farmer goes to the second gate with the second
			Assert.Equal(1, CityGateWait.FarmerGate(3, 2));
		}

		/// <summary>
		/// Checks that two Farmers waiting at the same gate stand at different places across its road
		/// </summary>
		[Fact]
		public void FarmersAtOneGateStandApart()
		{
			Assert.Equal(0, CityGateWait.FarmerPlace(0, 2));
			Assert.Equal(0, CityGateWait.FarmerPlace(1, 2));
			Assert.Equal(1, CityGateWait.FarmerPlace(2, 2));
			Assert.Equal(1, CityGateWait.FarmerPlace(3, 2));
			Assert.Equal(3, CityGateWait.FarmerPlace(3, 1));
			Assert.Equal(0, CityGateWait.FarmerPlace(-1, 2));
			Assert.Equal(0, CityGateWait.FarmerPlace(1, 0));
			Assert.NotEqual(CityGateWait.Spot(Vector2.zero, Vector2.up, CityGateWait.FarmerPlace(0, 2)), CityGateWait.Spot(Vector2.zero, Vector2.up, CityGateWait.FarmerPlace(2, 2)));
		}

		/// <summary>
		/// Checks that the Weaver waits inside the nearest gate with a farm, and the Farmers spread across its road
		/// </summary>
		[Fact]
		public void WaitsInsideTheNearestFarmGate()
		{
			Vector2[] gates = { new Vector2(0f, 40f), new Vector2(50f, 0f), new Vector2(0f, -40f) };
			Assert.Equal(1, CityGateWait.GateFor(gates, 2, new Vector2(30f, 0f)));
			Assert.Equal(0, CityGateWait.GateFor(gates, 2, new Vector2(-10f, 20f)));
			// The third gate is nearer, but has no farm
			Assert.Equal(1, CityGateWait.GateFor(gates, 2, new Vector2(0f, -35f)));
			Assert.Equal(-1, CityGateWait.GateFor(gates, 0, Vector2.zero));
			Vector2 inward = new Vector2(0f, -1f);
			Vector2 first = CityGateWait.Spot(gates[0], inward, 0);
			Vector2 last = CityGateWait.Spot(gates[0], inward, CityGateWait.Places - 1);
			Assert.Equal(40f - CityGateWait.WaitIn, first.y, 3);
			Assert.Equal(CityGateWait.WaitApart * (CityGateWait.Places - 1), Mathf.Abs(last.x - first.x), 3);
			Assert.Equal(CityGateWait.Spot(gates[0], inward, -1), CityGateWait.Spot(gates[0], inward, CityGateWait.Places - 1));
		}

		/// <summary>
		/// Checks that the guard answers what the Farmer talked about, by the city's food stores
		/// </summary>
		[Fact]
		public void AnswersInKind()
		{
			Assert.Same(GateWaitSpeech.FarmerDay, GateWaitSpeech.FarmerLines(false, CityFood.Level.VeryLow));
			Assert.Same(GateWaitSpeech.GuardDay, GateWaitSpeech.GuardLines(false, CityFood.Level.VeryLow));
			Assert.Same(GateWaitSpeech.FarmerFoodLow, GateWaitSpeech.FarmerLines(true, CityFood.Level.Low));
			Assert.Same(GateWaitSpeech.GuardFoodVeryLow, GateWaitSpeech.GuardLines(true, CityFood.Level.VeryLow));
			Assert.Same(GateWaitSpeech.GuardFoodEnough, GateWaitSpeech.GuardLines(true, CityFood.Level.Enough));
			Assert.Same(GateWaitSpeech.WeaverDay, GateWaitSpeech.WaiterLines(true, false, CityFood.Level.Enough));
			Assert.Same(GateWaitSpeech.FarmerFoodLow, GateWaitSpeech.WaiterLines(false, true, CityFood.Level.Low));
			Assert.False(CityGateWait.TalksFood(CityProfessions.Profession.Weaver));
			Assert.Equal(CityRange.Range.CityAndFarm, CityRange.Of(CityProfessions.Profession.Weaver));
			Assert.Equal("Quiet night, Astrid?", GateWaitSpeech.Fill("Quiet night, {0}?", "Astrid"));
		}

		/// <summary>
		/// Checks that an enemy keeps a Farmer in only when it's near their own farm - its gate, the path out or its
		/// ground - and not one across the city from it
		/// </summary>
		[Fact]
		public void HeldOnlyByEnemiesNearTheirFarm()
		{
			// The gate stands 40 m north, the path runs 10 m out from it, and the farm's ground lies 60 m across past that
			Vector2 gate = new Vector2(0f, 40f);
			CityFarms.Farm farm = new CityFarms.Farm { Gate = gate, Out = new Vector2(0f, 1f) };
			farm.Path = CityLayout.Box.Of(new Vector2(-3f, 40f), new Vector2(3f, 50f));
			farm.Ground.Add(CityLayout.Box.Of(new Vector2(-30f, 50f), new Vector2(30f, 90f)));
			Assert.True(CityGateWait.NearFarm(farm, gate, new Vector2(0f, 70f), 30f));
			Assert.True(CityGateWait.NearFarm(farm, gate, new Vector2(59f, 70f), 30f));
			Assert.False(CityGateWait.NearFarm(farm, gate, new Vector2(61f, 70f), 30f));
			Assert.True(CityGateWait.NearFarm(farm, gate, new Vector2(0f, 120f), 30f));
			Assert.True(CityGateWait.NearFarm(farm, gate, new Vector2(29f, 40f), 30f));
			// Across the city, past the south wall
			Assert.False(CityGateWait.NearFarm(farm, gate, new Vector2(0f, -60f), 30f));
		}

		/// <summary>
		/// Checks that an enemy near any farm or gate counts at night, a gate with no farm outside among them, and one
		/// away from them all doesn't
		/// </summary>
		[Fact]
		public void AnyFarmOrGateCountsAtNight()
		{
			Vector2[] gates = { new Vector2(0f, 40f), new Vector2(0f, -40f) };
			CityFarms.Farm farm = new CityFarms.Farm { Gate = gates[0], Out = new Vector2(0f, 1f) };
			farm.Path = CityLayout.Box.Of(new Vector2(-3f, 40f), new Vector2(3f, 50f));
			farm.Ground.Add(CityLayout.Box.Of(new Vector2(-30f, 50f), new Vector2(30f, 90f)));
			List<CityFarms.Farm> farms = new List<CityFarms.Farm> { farm };
			Assert.True(CityGateWait.NearAnyFarm(farms, gates, new Vector2(0f, 115f), 30f));
			Assert.True(CityGateWait.NearAnyFarm(farms, gates, new Vector2(0f, -65f), 30f));
			Assert.False(CityGateWait.NearAnyFarm(farms, gates, new Vector2(0f, -75f), 30f));
			Assert.False(CityGateWait.NearAnyFarm(farms, gates, new Vector2(80f, 0f), 30f));
		}
	}
}
