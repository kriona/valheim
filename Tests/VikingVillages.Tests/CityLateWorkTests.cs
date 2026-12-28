using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city's Farmers, Farm Guards, Chef and Baker work late and hurry, and which gate guards go out with
	/// them (see CityLateWork)
	/// </summary>
	public class CityLateWorkTests
	{
		/// <summary>
		/// Checks that only a viking who works late with work left starts working late, and only as work gives way to
		/// time off
		/// </summary>
		[Fact]
		public void StartsOnlyForFarmersAndFarmGuardsWithPlotsLeft()
		{
			Assert.True(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true, false));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Work, CitySchedule.Activity.Free, false, false));
			Assert.True(CityLateWork.StartsLate(CityProfessions.Profession.FarmGuard, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true, false));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Hunter, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true, false));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Free, CitySchedule.Activity.Tavern, true, false));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Work, CitySchedule.Activity.Work, true, false));
		}

		/// <summary>
		/// Checks that a viking that stopped working late by running in doesn't start again that night, even with work
		/// left, and may once its schedule has it waking up or at work
		/// </summary>
		[Fact]
		public void RunningInStopsLateWorkForTheNight()
		{
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.FarmGuard, CitySchedule.Activity.Work, CitySchedule.Activity.Sleep, true, true));
			Assert.False(CityLateWork.StartsLate(CityProfessions.Profession.Farmer, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true, true));
			Assert.False(CityLateWork.StopEnds(CitySchedule.Activity.Free));
			Assert.False(CityLateWork.StopEnds(CitySchedule.Activity.Tavern));
			Assert.False(CityLateWork.StopEnds(CitySchedule.Activity.Sleep));
			Assert.True(CityLateWork.StopEnds(CitySchedule.Activity.WakeUp));
			Assert.True(CityLateWork.StopEnds(CitySchedule.Activity.Work));
		}

		/// <summary>
		/// Checks that working late lasts through free time, the tavern and sleep while plots are left, and ends with
		/// the plots done or the next day's wake-up
		/// </summary>
		[Fact]
		public void KeepsUntilDoneOrMorning()
		{
			Assert.True(CityLateWork.KeepsLate(CitySchedule.Activity.Free, true));
			Assert.True(CityLateWork.KeepsLate(CitySchedule.Activity.Tavern, true));
			Assert.True(CityLateWork.KeepsLate(CitySchedule.Activity.Sleep, true));
			Assert.False(CityLateWork.KeepsLate(CitySchedule.Activity.Sleep, false));
			Assert.False(CityLateWork.KeepsLate(CitySchedule.Activity.WakeUp, true));
			Assert.False(CityLateWork.KeepsLate(CitySchedule.Activity.Work, true));
		}

		/// <summary>
		/// Checks that working late ending is named by whether its work got done
		/// </summary>
		[Fact]
		public void NamesHowItEnded()
		{
			Assert.Equal("work done", CityLateWork.EndName(false));
			Assert.Equal("work left", CityLateWork.EndName(true));
		}

		/// <summary>
		/// Checks that the Chef and Baker work late too, but only while the city is low on food, has a Make order open
		/// for them, and they've been at their kitchen's work lately
		/// </summary>
		[Fact]
		public void CooksWorkLateOnlyWhileFoodIsLow()
		{
			Assert.True(CityLateWork.StartsLate(CityProfessions.Profession.Chef, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true, false));
			Assert.True(CityLateWork.StartsLate(CityProfessions.Profession.Baker, CitySchedule.Activity.Work, CitySchedule.Activity.Free, true, false));
			Assert.False(CityLateWork.CooksLate(CityProfessions.Profession.Brewer));
			Assert.True(CityLateWork.KitchenWorkLeft(CityFood.Level.Low, true, 1000f, true));
			Assert.True(CityLateWork.KitchenWorkLeft(CityFood.Level.VeryLow, true, CityLateWork.KitchenWorkRecent, false));
			Assert.False(CityLateWork.KitchenWorkLeft(CityFood.Level.Low, true, CityLateWork.KitchenWorkRecent + 1f, false));
			Assert.False(CityLateWork.KitchenWorkLeft(CityFood.Level.Enough, true, 0f, true));
			Assert.False(CityLateWork.KitchenWorkLeft(CityFood.Level.Low, false, 0f, true));
		}

		/// <summary>
		/// Checks that working late leaves a Farmer or Farm Guard only the fields and the farm's drops, and a cook only
		/// its cooking, meals and oven fuel, and that each gate has 2 guards' places
		/// </summary>
		[Fact]
		public void LimitsChoresAndGates()
		{
			Assert.True(CityLateWork.LateChore(CityProfessions.Profession.Farmer, CityChores.Chore.Farm));
			Assert.True(CityLateWork.LateChore(CityProfessions.Profession.FarmGuard, CityChores.Chore.FarmDrops));
			Assert.False(CityLateWork.LateChore(CityProfessions.Profession.Farmer, CityChores.Chore.Mill));
			Assert.False(CityLateWork.LateChore(CityProfessions.Profession.Farmer, CityChores.Chore.Cook));
			Assert.True(CityLateWork.LateChore(CityProfessions.Profession.Chef, CityChores.Chore.Cook));
			Assert.True(CityLateWork.LateChore(CityProfessions.Profession.Chef, CityChores.Chore.Meal));
			Assert.True(CityLateWork.LateChore(CityProfessions.Profession.Baker, CityChores.Chore.Mill));
			Assert.False(CityLateWork.LateChore(CityProfessions.Profession.Chef, CityChores.Chore.Fetch));
			Assert.False(CityLateWork.LateChore(CityProfessions.Profession.Baker, CityChores.Chore.Farm));
			Assert.Equal(0, CityLateWork.GateOf(0));
			Assert.Equal(0, CityLateWork.GateOf(1));
			Assert.Equal(1, CityLateWork.GateOf(2));
			Assert.Equal(1, CityLateWork.GateOf(3));
		}

		/// <summary>
		/// Checks that a Farmer takes in the farm's pelts and trophies in the last hour of their shift, and at any hour
		/// while working late
		/// </summary>
		/// <param name="workingLate">Whether the Farmer is working late</param>
		/// <param name="hoursLeft">How long until the part of their day they're in ends, in hours</param>
		/// <param name="expected">Whether they take them in</param>
		[Theory]
		[InlineData(false, 5f, false)]
		[InlineData(false, 1.01f, false)]
		[InlineData(false, 1f, true)]
		[InlineData(false, 0.2f, true)]
		[InlineData(true, 3f, true)]
		[InlineData(true, 7f, true)]
		[InlineData(true, 0.2f, true)]
		public void TakesInFarmDropsLate(bool workingLate, float hoursLeft, bool expected)
		{
			Assert.Equal(expected, CityLateWork.TakesInFarmDrops(workingLate, hoursLeft));
		}

		/// <summary>
		/// Checks that a Farmer, Chef or Baker runs while working late, even in the last hour of its schedule's part, and
		/// jogs in the last hour of work, and that no one else hurries
		/// </summary>
		[Fact]
		public void RunsLateAndJogsInTheLastHour()
		{
			Assert.Equal(WalkPace.Run, CityLateWork.HurryPace(CityProfessions.Profession.Farmer, true, CitySchedule.Activity.Work, 24f));
			Assert.Equal(WalkPace.Run, CityLateWork.HurryPace(CityProfessions.Profession.Chef, true, CitySchedule.Activity.Work, 0.5f));
			Assert.Equal(WalkPace.Jog, CityLateWork.HurryPace(CityProfessions.Profession.Chef, false, CitySchedule.Activity.Work, 1f));
			Assert.Equal(WalkPace.Jog, CityLateWork.HurryPace(CityProfessions.Profession.Baker, false, CitySchedule.Activity.Work, 0.5f));
			Assert.Equal(WalkPace.Walk, CityLateWork.HurryPace(CityProfessions.Profession.Baker, false, CitySchedule.Activity.Work, 1.5f));
			Assert.Equal(WalkPace.Walk, CityLateWork.HurryPace(CityProfessions.Profession.Chef, false, CitySchedule.Activity.Free, 0.5f));
			Assert.Equal(WalkPace.Walk, CityLateWork.HurryPace(CityProfessions.Profession.FarmGuard, true, CitySchedule.Activity.Work, 0.5f));
			Assert.Equal(WalkPace.Walk, CityLateWork.HurryPace(CityProfessions.Profession.Brewer, false, CitySchedule.Activity.Work, 0.5f));
		}

		/// <summary>
		/// Checks that a Farm Guard starts working late while the Farmers of its farm do or its plots are left, so it
		/// starts even before they do, and keeps at it only while they do - or with no Farmer left, while its plots are
		/// </summary>
		[Fact]
		public void FarmGuardWorksLateWithItsFarmers()
		{
			Assert.True(CityLateWork.GuardStartsLate(true, false));
			Assert.True(CityLateWork.GuardStartsLate(false, true));
			Assert.False(CityLateWork.GuardStartsLate(false, false));
			Assert.True(CityLateWork.GuardKeepsLate(2, true, false));
			Assert.False(CityLateWork.GuardKeepsLate(2, false, true));
			Assert.True(CityLateWork.GuardKeepsLate(0, false, true));
			Assert.False(CityLateWork.GuardKeepsLate(0, false, false));
		}

		/// <summary>
		/// Checks that a Farm Guard off work - in free time, at the tavern or asleep - joins the Farmers of its farm
		/// working late, and never at work or waking up, or with none of them working late
		/// </summary>
		/// <param name="now">What its schedule has it doing, by the name of its CitySchedule.Activity</param>
		/// <param name="farmersLate">Whether a Farmer of its farm works late</param>
		/// <param name="expected">Whether it joins them</param>
		[Theory]
		[InlineData("Free", true, true)]
		[InlineData("Tavern", true, true)]
		[InlineData("Sleep", true, true)]
		[InlineData("Work", true, false)]
		[InlineData("WakeUp", true, false)]
		[InlineData("Tavern", false, false)]
		[InlineData("Sleep", false, false)]
		public void FarmGuardJoinsLateFarmersOffWork(string now, bool farmersLate, bool expected)
		{
			Assert.Equal(expected, CityLateWork.GuardJoinsLate(System.Enum.Parse<CitySchedule.Activity>(now), farmersLate));
		}

		/// <summary>
		/// Checks that running in from a fight at night stops a viking's late work for the night, all but a Farm Guard's
		/// while a Farmer of its farm still works late
		/// </summary>
		/// <param name="farmGuard">Whether the viking is a Farm Guard</param>
		/// <param name="farmersLate">Whether a Farmer of its farm works late</param>
		/// <param name="expected">Whether it stops</param>
		[Theory]
		[InlineData(false, false, true)]
		[InlineData(false, true, true)]
		[InlineData(true, false, true)]
		[InlineData(true, true, false)]
		public void RunningInStopsLateWork(bool farmGuard, bool farmersLate, bool expected)
		{
			Assert.Equal(expected, CityLateWork.StopsOnRunIn(farmGuard, farmersLate));
		}

		/// <summary>
		/// Checks that a Farm Guard working late waits for its Farmers only after dark, while they work late and are all
		/// inside the walls
		/// </summary>
		/// <param name="dark">Whether it's dusk or night</param>
		/// <param name="farmersLate">Whether a Farmer of its farm works late</param>
		/// <param name="farmersOutside">Whether any of them is outside the walls</param>
		/// <param name="expected">Whether it waits</param>
		[Theory]
		[InlineData(true, true, false, true)]
		[InlineData(true, true, true, false)]
		[InlineData(true, false, false, false)]
		[InlineData(false, true, false, false)]
		public void FarmGuardWaitsForFarmersInside(bool dark, bool farmersLate, bool farmersOutside, bool expected)
		{
			Assert.Equal(expected, CityLateWork.GuardWaitsInside(dark, farmersLate, farmersOutside));
		}

		/// <summary>
		/// Checks that a gate guard whose watch is over stays by its Farmer until its relief is near, or until it has
		/// waited the 90 seconds a guard waits at its post
		/// </summary>
		/// <param name="reliefNear">Whether the relief is near</param>
		/// <param name="waited">How long it has waited, in seconds</param>
		/// <param name="expected">Whether it's done waiting</param>
		[Theory]
		[InlineData(true, 0f, true)]
		[InlineData(false, 0f, false)]
		[InlineData(false, 89.9f, false)]
		[InlineData(false, 90f, true)]
		public void EscortWaitsForItsRelief(bool reliefNear, float waited, bool expected)
		{
			Assert.Equal(expected, VillageLife.EscortWaitEnds(reliefNear, waited));
		}

		/// <summary>
		/// Checks that a point counts as near others within the reach, seen from above, and never with none to be near
		/// </summary>
		[Fact]
		public void FindsPointsNearOthers()
		{
			List<Vector3> farmers = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(40f, 0f, 0f) };
			Assert.True(CityLateWork.NearAny(new Vector3(10f, 20f, 0f), farmers, CityLateWork.GuardWorkReach));
			Assert.True(CityLateWork.NearAny(new Vector3(52f, 0f, 0f), farmers, CityLateWork.GuardWorkReach));
			Assert.False(CityLateWork.NearAny(new Vector3(20f, 0f, 0f), farmers, CityLateWork.GuardWorkReach));
			Assert.True(CityLateWork.NearAny(new Vector3(20f, 0f, 0f), farmers, CityLateWork.GuardFightReach));
			Assert.False(CityLateWork.NearAny(Vector3.zero, new List<Vector3>(), CityLateWork.GuardFightReach));
		}

		/// <summary>
		/// Checks that a gate guard's escort ending is put down to the first reason that holds - its watch, the Farmer
		/// gone, done working late, the day, the Farmer back in, another Farmer's turn - and otherwise to the Farmer being
		/// nearer another gate
		/// </summary>
		/// <param name="onWatch">Whether the guard is still on watch</param>
		/// <param name="gone">Whether the Farmer is gone</param>
		/// <param name="late">Whether the Farmer still works late</param>
		/// <param name="night">Whether it's still night</param>
		/// <param name="inside">Whether the Farmer is inside the walls</param>
		/// <param name="another">Whether the guard goes out with another Farmer next</param>
		/// <param name="expected">The reason</param>
		[Theory]
		[InlineData(false, true, false, false, true, true, "its watch ended")]
		[InlineData(true, true, false, false, true, true, "the Farmer died or unloaded")]
		[InlineData(true, false, false, false, true, true, "the Farmer stopped working late")]
		[InlineData(true, false, true, false, true, true, "day came")]
		[InlineData(true, false, true, true, true, true, "the Farmer came back in")]
		[InlineData(true, false, true, true, false, true, "it goes over to another Farmer")]
		[InlineData(true, false, true, true, false, false, "the Farmer is nearer another gate")]
		public void NamesWhyAnEscortEnded(bool onWatch, bool gone, bool late, bool night, bool inside, bool another, string expected)
		{
			Assert.Equal(expected, VillageLife.EscortEndWhy(onWatch, gone, late, night, inside, another));
		}

		/// <summary>
		/// Checks that a gate guard goes out with each Farmer in turn, starting with the first, and keeps to the only one
		/// </summary>
		[Fact]
		public void GoesOutWithEachFarmerInTurn()
		{
			Assert.Equal(0, VillageLife.EscortTurn(2, -1));
			Assert.Equal(1, VillageLife.EscortTurn(2, 0));
			Assert.Equal(0, VillageLife.EscortTurn(2, 1));
			Assert.Equal(0, VillageLife.EscortTurn(1, 0));
		}
	}
}
