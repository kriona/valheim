using System;
using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the dock a village builds out to its moored boat, over made-up ground - the land to the west, x of 0 and
	/// below, a shallow shore out to x of 10 and deep water past it - what it's built of, its poles, and the tar its
	/// darkwood poles take
	/// </summary>
	public class VillageDocksTests
	{
		/// <summary>
		/// The sea's level, the land's height, the shallows' and the deep water's, and how far the boat reaches from its
		/// middle to either side and to its bow
		/// </summary>
		private const float Water = 30f;
		private const float Land = 31.6f;
		private const float Shallow = 29f;
		private const float Deep = 20f;
		private const float HalfBeam = 2f;
		private const float HalfLength = 5f;

		/// <summary>
		/// Gets the made-up ground's height - land west of x = 0, the shallows to x = 10, deep water past them
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <returns>The height</returns>
		private static float Shore(float x, float z)
		{
			if (x <= 0f)
			{
				return(Land);
			}
			return((x <= 10f) ? Shallow : Deep);
		}

		/// <summary>
		/// Works out how far past the edge of a village 20 meters west of the shore a point is
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The distance, 0 inside it</returns>
		private static float Outside(Vector3 point)
		{
			return(Math.Max(0f, point.x + 20f));
		}

		/// <summary>
		/// Finds the dock out to a boat at a spot over some ground
		/// </summary>
		/// <param name="spot">The boat's spot</param>
		/// <param name="height">The ground's height by x and z</param>
		/// <param name="otherSide">Whether a boat has room on the dock's other side</param>
		/// <param name="plan">Set to the dock</param>
		/// <returns>Whether one was found</returns>
		private static bool Find(Vector3 spot, Func<float, float, float> height, bool otherSide, out VillageDocks.Plan plan)
		{
			VillageDocks.Fitting fitting = new VillageDocks.Fitting();
			bool found = VillageBoatSite.Run(VillageDocks.FindSteps(spot, HalfBeam, HalfLength, Water, height, Outside, (Vector3 berth) => otherSide, fitting));
			plan = fitting.Plan;
			return(found);
		}

		/// <summary>
		/// Checks that a dock runs from the land out beside the boat - a whole number of floors, the deck DeckAbove over
		/// the sea, the boat lying where it was, Gap from the dock's side
		/// </summary>
		[Fact]
		public void DockRunsFromTheLandOutBesideTheBoat()
		{
			Vector3 spot = new Vector3(30f, Water, 0f);
			Assert.True(Find(spot, Shore, true, out VillageDocks.Plan plan));
			Assert.Equal(Water + VillageDocks.DeckAbove, plan.Deck(), 3);
			Assert.True(plan.Out.x > 0.9f, "the dock runs out to sea, eastward");
			Assert.InRange(plan.Point(-VillageDocks.StairRun, 0f).x, -1f, 1f);
			Assert.True(plan.Length <= VillageDocks.LengthMax);
			Assert.Equal(0f, plan.Length % VillageDocks.FloorSize, 3);
			Vector3 berth = plan.Berth(HalfBeam, false);
			Assert.Equal(spot.x, berth.x, 2);
			Assert.Equal(spot.z, berth.z, 2);
			Vector3 end = plan.Point(plan.Length, 0f);
			Assert.True(Vector3.Dot(end - berth, plan.Out) >= HalfLength - VillageDocks.FloorSize - 0.01f, "the dock reaches out level with the boat's bow, a floor short at most");
			Assert.Equal(VillageDocks.Width / 2f + VillageDocks.Gap + HalfBeam, Mathf.Abs(Vector3.Dot(berth - plan.Landing, plan.Side)), 2);
			Assert.True(plan.OtherSide);
		}

		/// <summary>
		/// Checks that a dock notes when its other side has no room for a boat
		/// </summary>
		[Fact]
		public void OtherSideNotedWithoutRoom()
		{
			Assert.True(Find(new Vector3(30f, Water, 0f), Shore, false, out VillageDocks.Plan plan));
			Assert.False(plan.OtherSide);
		}

		/// <summary>
		/// Checks that no dock reaches a boat farther out than LengthMax, onto a cliff, or over water too deep for its
		/// poles
		/// </summary>
		[Fact]
		public void NoDockTooLongOntoACliffOrTooDeep()
		{
			Assert.False(Find(new Vector3(60f, Water, 0f), Shore, true, out VillageDocks.Plan _));
			Assert.False(Find(new Vector3(30f, Water, 0f), (float x, float z) => ((x <= 0f) ? Water + 10f : Shore(x, z)), true, out VillageDocks.Plan _));
			Assert.False(Find(new Vector3(30f, Water, 0f), (float x, float z) => ((x <= 0f) ? Land : Water - VillageDocks.DeckAbove - VillageDocks.PoleDepthMax - 5f), true, out VillageDocks.Plan _));
		}

		/// <summary>
		/// Checks that a dock fitted again over ground raised out of the water keeps its way and its boat, and only gets
		/// shorter
		/// </summary>
		[Fact]
		public void RefitOverRaisedGroundIsShorter()
		{
			Vector3 spot = new Vector3(30f, Water, 0f);
			Assert.True(Find(spot, Shore, true, out VillageDocks.Plan plan));
			plan.Boat = "VikingShip";
			VillageDocks.Plan raised = VillageDocks.Refit(plan, HalfBeam, HalfLength, Water, (float x, float z) => ((x <= 8f) ? Land : Shore(x, z)));
			Assert.NotNull(raised);
			Assert.True(raised.Length < plan.Length);
			Assert.Equal(plan.Out.x, raised.Out.x, 3);
			Assert.Equal(plan.Out.z, raised.Out.z, 3);
			Assert.Equal("VikingShip", raised.Boat);
			Assert.True(raised.OtherSide);
			Vector3 berth = raised.Berth(HalfBeam, false);
			Assert.Equal(spot.x, berth.x, 2);
			Assert.Equal(spot.z, berth.z, 2);
			Assert.Null(VillageDocks.Refit(plan, HalfBeam, HalfLength, Water, (float x, float z) => Deep));
		}

		/// <summary>
		/// Checks that the ground meets the bottom of the stair at a dock's land end all across it, at a height its path
		/// stays dry at, on a sloping shore
		/// </summary>
		[Fact]
		public void TheLandStairMeetsTheGround()
		{
			Func<float, float, float> slope = (float x, float z) => Water - x * 0.1f;
			Assert.True(Find(new Vector3(20f, Water, 0f), slope, true, out VillageDocks.Plan plan));
			float highest = float.MinValue;
			for (int i = -1; i <= 1; i++)
			{
				Vector3 foot = plan.Point(-VillageDocks.StairRun, i * VillageDocks.Width / 2f);
				float ground = slope(foot.x, foot.z);
				Assert.True(ground >= plan.Deck() - VillageDocks.StairDrop, "the stair reaches the ground");
				highest = Mathf.Max(highest, ground);
			}
			Assert.InRange(highest, plan.Deck() - VillageDocks.StepDown, plan.Deck());
			Assert.True(slope(plan.Landing.x, plan.Landing.z) < plan.Deck() - VillageDocks.StepDown);
		}

		/// <summary>
		/// Checks that a dock's water stairs go on its side farther from the shore, whichever side of it the shore curves
		/// around to
		/// </summary>
		/// <param name="north">Whether the shore curves around to the north</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void TheWaterStairsAreOnTheSideFartherFromTheShore(bool north)
		{
			float toward = (north ? 1f : -1f);
			Func<float, float, float> cove = (float x, float z) => ((z * toward > 26f) ? Land : Shore(x, z));
			Assert.True(Find(new Vector3(30f, Water, 0f), cove, true, out VillageDocks.Plan plan));
			Assert.True(VillageDocks.ShoreOff(plan, -1f, Water, cove) >= VillageDocks.ShoreOff(plan, 1f, Water, cove));
		}

		/// <summary>
		/// Checks that a dock's stairs join up - from its end on the land down to the ground, and one after the other
		/// from its foot back toward the shore, right beside the dock, down past where a viking swims - with as many side
		/// by side as fill the width
		/// </summary>
		/// <param name="width">How wide a stair is, in meters</param>
		/// <param name="ashore">How many go side by side on the land</param>
		/// <param name="inWater">How many go down into the water</param>
		[Theory]
		[InlineData(2f, 2, 3)]
		[InlineData(1f, 4, 6)]
		public void StairsGoDownToTheLandAndIntoTheWater(float width, int ashore, int inWater)
		{
			VillageDocks.Plan plan = new VillageDocks.Plan { Landing = new Vector3(0f, 31f, 0f), Out = Vector3.right, Side = Vector3.forward, Length = 20f };
			List<Vector3> stairs = VillageDocks.StairSpots(plan, width);
			Assert.Equal(ashore + inWater, stairs.Count);
			Assert.All(stairs.GetRange(0, ashore), (Vector3 stair) =>
			{
				Assert.Equal(-1f, stair.x, 3);
				Assert.Equal(31f, stair.y, 3);
				Assert.True(Math.Abs(stair.z) + width / 2f <= VillageDocks.Width / 2f + 0.001f);
			});
			List<Vector3> down = stairs.GetRange(ashore, inWater);
			Assert.Equal(down, VillageDocks.WaterStairSpots(plan, width));
			Assert.All(down, (Vector3 stair) =>
			{
				Assert.InRange(stair.z, -4f + width / 2f, -2f - width / 2f);
				Assert.Equal(31f - (17f - stair.x) / 2f, stair.y, 3);
			});
			Assert.Equal(17f, down[0].x, 3);
			Assert.True(down[inWater - 1].y - VillageDocks.StairDrop <= Water - 2f + 0.001f);
		}

		/// <summary>
		/// Checks that a dock's foot and water stairs count as the dock, the open water inshore of them and on its boat's
		/// side doesn't, and its torch stands on it
		/// </summary>
		[Fact]
		public void TheFootAndStairsAreTheDocks()
		{
			VillageDocks.Plan plan = new VillageDocks.Plan { Landing = new Vector3(0f, 31f, 0f), Out = Vector3.right, Side = Vector3.forward, Length = 20f };
			Assert.True(VillageDocks.OnDock(plan, 19f, -3f));
			Assert.True(VillageDocks.OnDock(plan, 13f, -3f));
			Assert.False(VillageDocks.OnDock(plan, 11f, -3f));
			Assert.False(VillageDocks.OnDock(plan, 19f, 3f));
			Assert.False(VillageDocks.OnDock(plan, 19f, -5f));
			Vector3 torch = VillageDocks.TorchSpot(plan);
			Assert.True(VillageDocks.OnDock(plan, torch.x, torch.z));
			Vector3 deck = VillageDocks.ClimbOut(plan);
			Assert.Equal(new Vector3(19f, 31f, -3f), deck);
		}

		/// <summary>
		/// Checks that a dock has two floors for each FloorSize along it and one in its foot, and poles under both sides
		/// where every other floor meets the next, at its end, and under its foot and its water stairs
		/// </summary>
		[Fact]
		public void FloorsAndPolesAlongTheDock()
		{
			VillageDocks.Plan plan = new VillageDocks.Plan { Landing = new Vector3(0f, 31f, 0f), Out = Vector3.right, Side = Vector3.forward, Length = 10f };
			List<Vector3> floors = VillageDocks.FloorSpots(plan);
			Assert.Equal(11, floors.Count);
			Assert.Equal(new Vector3(9f, 31f, -3f), floors[10]);
			Assert.All(floors, (Vector3 floor) => Assert.Equal(31f, floor.y, 3));
			Assert.Equal(1f, floors[0].x, 3);
			Assert.Equal(9f, floors[9].x, 3);
			List<Vector3> poles = VillageDocks.PoleSpots(plan, 0.1f);
			Assert.Equal(16, poles.Count);
			Assert.Equal(new List<float> { 31f, 31f, 30f, 30f, 29f, 29f, 28f, 28f }, poles.GetRange(8, 8).ConvertAll((Vector3 pole) => (float)Math.Round(pole.y, 3)));
			Assert.All(poles.GetRange(8, 8), (Vector3 pole) => Assert.InRange(pole.z, -3.901f, -2.099f));
			poles = poles.GetRange(0, 8);
			Assert.Equal(new List<float> { 0f, 0f, 4f, 4f, 8f, 8f, 10f, 10f }, poles.ConvertAll((Vector3 pole) => (float)Math.Round(pole.x, 3)));
			Assert.All(poles, (Vector3 pole) => Assert.Equal(1.9f, Math.Abs(pole.z), 3));
		}

		/// <summary>
		/// Checks that poles are stacked long first, a short one finishing, reaching into the ground - and none where the
		/// floor rests on the ground
		/// </summary>
		[Fact]
		public void PolesStackDownIntoTheGround()
		{
			Assert.Equal(new List<bool> { true, false }, VillageDocks.PoleStack(5f, 4f, 2f));
			Assert.Equal(new List<bool> { true, true }, VillageDocks.PoleStack(7.5f, 4f, 2f));
			Assert.Equal(new List<bool> { true }, VillageDocks.PoleStack(1.5f, 2f, 1f));
			Assert.Equal(new List<bool> { false }, VillageDocks.PoleStack(0.4f, 2f, 1f));
			Assert.Empty(VillageDocks.PoleStack(0f, 4f, 2f));
			Assert.Empty(VillageDocks.PoleStack(-1f, 4f, 2f));
		}

		/// <summary>
		/// Checks what each biome's dock is built from, and that the Mountains have neither a boat nor a dock
		/// </summary>
		[Fact]
		public void EachBiomeBuildsItsOwnDock()
		{
			Assert.True(VillageDocks.MaterialsOf(ResourceBook.Meadows, out VillageDocks.Materials meadows));
			Assert.Equal("wood_floor", meadows.Floor);
			Assert.Equal("wood_pole2", meadows.LongPole);
			Assert.True(VillageDocks.MaterialsOf(ResourceBook.Swamp, out VillageDocks.Materials swamp));
			Assert.Equal("wood_pole_log_4", swamp.LongPole);
			Assert.True(VillageDocks.MaterialsOf(ResourceBook.Mistlands, out VillageDocks.Materials mistlands));
			Assert.Equal("darkwood_pole4", mistlands.LongPole);
			Assert.True(VillageDocks.MaterialsOf(ResourceBook.AshLands, out VillageDocks.Materials ashlands));
			Assert.Equal("ashwood_floor_2x2", ashlands.Floor);
			Assert.Equal("ashwood_pole_2m", ashlands.LongPole);
			Assert.Equal("ashwood_stair", ashlands.Stair);
			Assert.Equal(1f, ashlands.StairWidth);
			Assert.Equal("wood_stair", meadows.Stair);
			Assert.Equal(2f, meadows.StairWidth);
			Assert.True(VillageDocks.MaterialsOf(ResourceBook.DeepNorth, out VillageDocks.Materials deepNorth));
			Assert.Equal("wood_floor", deepNorth.Floor);
			Assert.Equal("stave_pole_4m", deepNorth.LongPole);
			Assert.False(VillageDocks.MaterialsOf(ResourceBook.Mountain, out VillageDocks.Materials _));
			Assert.False(VillageShoreBoat.GetsBoat(ResourceBook.Mountain));
			Assert.True(VillageShoreBoat.GetsBoat(ResourceBook.Meadows));
			Assert.True(VillageShoreBoat.GetsBoat(ResourceBook.DeepNorth));
		}

		/// <summary>
		/// Checks that a viking boards a boat at the dock from the dock's side the boat lies on, level with it, and that
		/// a boat away from the dock isn't at it
		/// </summary>
		[Fact]
		public void BoardedFromTheDocksSide()
		{
			VillageDocks.Plan plan = new VillageDocks.Plan { Landing = new Vector3(0f, 31f, 0f), Out = Vector3.right, Side = Vector3.forward, Length = 20f, BerthAlong = 16f };
			Vector3 berth = plan.Berth(HalfBeam, false);
			Assert.True(VillageDocks.JumpSpot(plan, berth, HalfBeam, HalfLength, out Vector3 spot));
			Assert.Equal(16f, spot.x, 3);
			Assert.Equal(VillageDocks.Width / 2f - VillageDocks.JumpInset, spot.z, 3);
			Assert.Equal(31f, spot.y, 3);
			Assert.True(VillageDocks.JumpSpot(plan, plan.Berth(HalfBeam, true), HalfBeam, HalfLength, out Vector3 other));
			Assert.Equal(-(VillageDocks.Width / 2f + VillageDocks.FootWidth - VillageDocks.JumpInset), other.z, 3);
			Assert.Equal(plan.Length - VillageDocks.FloorSize / 2f, other.x, 3);
			Assert.True(VillageDocks.JumpSpot(plan, new Vector3(22f, 30f, berth.z), HalfBeam, HalfLength, out Vector3 past));
			Assert.Equal(plan.Length - VillageDocks.FloorSize / 2f, past.x, 3);
			Assert.False(VillageDocks.JumpSpot(plan, new Vector3(16f, 30f, 40f), HalfBeam, HalfLength, out Vector3 _));
			Assert.False(VillageDocks.JumpSpot(plan, new Vector3(60f, 30f, berth.z), HalfBeam, HalfLength, out Vector3 _));
		}

		/// <summary>
		/// Checks that a boat coming home sails to a spot past the dock's end in line with its berth, on either side of the
		/// dock, and has the spot ashore beside the dock on that side
		/// </summary>
		/// <param name="otherSide">Whether the berth is on the dock's other side</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void ABoatComesInPastTheDocksEnd(bool otherSide)
		{
			Assert.True(Find(new Vector3(30f, Water, 0f), Shore, true, out VillageDocks.Plan plan));
			Vector3 berth = plan.Berth(HalfBeam, otherSide);
			Assert.True(WayIn(plan, berth, Shore, out TravelRoad road, out Vector3 ashore));
			Vector3 turnAt = road.Points[road.Count - 1];
			Assert.Equal(0f, Vector3.Dot(turnAt - berth, plan.Side), 2);
			Assert.True(Vector3.Dot(turnAt - plan.Landing, plan.Out) >= plan.Length + Room - 0.01f);
			Assert.True(road.SeaLeg(road.Count - 1));
			Assert.True(Shore(ashore.x, ashore.z) > Water);
			Assert.Equal(Mathf.Sign(Vector3.Dot(berth - plan.Landing, plan.Side)), Mathf.Sign(Vector3.Dot(ashore - plan.Landing, plan.Side)));
		}

		/// <summary>
		/// Checks that a boat has no way in to a dock with shallows across the water off its end, or in its berth
		/// </summary>
		[Fact]
		public void NoWayInOverShallows()
		{
			Assert.True(Find(new Vector3(30f, Water, 0f), Shore, true, out VillageDocks.Plan plan));
			Vector3 berth = plan.Berth(HalfBeam, false);
			Assert.False(WayIn(plan, berth, (float x, float z) => ((x > 60f && x < 70f) ? Shallow : Shore(x, z)), out TravelRoad _, out Vector3 _));
			Assert.False(WayIn(plan, berth, (float x, float z) => ((x < berth.x) ? Shallow : Shore(x, z)), out TravelRoad _, out Vector3 _));
		}

		/// <summary>
		/// How far around where it turns a boat needs deep water in these tests, in meters
		/// </summary>
		private const float Room = 8f;

		/// <summary>
		/// Finds the way in to a berth for a boat coming home from 150 meters out, north of the dock
		/// </summary>
		/// <param name="plan">The dock</param>
		/// <param name="berth">The berth</param>
		/// <param name="height">The ground's height by x and z</param>
		/// <param name="road">Set to its road</param>
		/// <param name="ashore">Set to the spot ashore beside the dock</param>
		/// <returns>Whether there's one</returns>
		private static bool WayIn(VillageDocks.Plan plan, Vector3 berth, Func<float, float, float> height, out TravelRoad road, out Vector3 ashore)
		{
			TravelRoad home = new TravelRoad();
			home.Add(new Vector3(150f, Water, 60f), TravelLeg.Foot);
			home.Add(new Vector3(100f, Water, 60f), TravelLeg.Sea);
			return(VillageDocks.WayIn(plan, home, berth, HalfBeam, HalfLength, Room, Water - 2f, height, out road, out ashore));
		}

		/// <summary>
		/// Checks that tar for darkwood poles comes from gathering it at the Plains' tar pits, where growths are fought
		/// </summary>
		[Fact]
		public void TarComesFromTheTarPits()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf("Tar"), (ResourceSource source) => source.Kind == SourceKind.Quest && source.Quest == QuestKind.GatherTar && source.MinBiome == ResourceBook.Plains);
			Assert.Equal(ResourceBook.Plains, book.RuleOf(QuestKind.GatherTar).MinBiome);
			Assert.Equal("tarpit", QuestTargets.LocationOf(QuestKind.GatherTar));
			Assert.Equal(ResourceBook.Plains, QuestTargets.BiomeOf(QuestKind.GatherTar, "", ResourceBook.Mistlands));
			List<QuestLoot.LootSource> sources = QuestLoot.Sources(QuestKind.GatherTar);
			Assert.Contains(sources, (QuestLoot.LootSource source) => source.Prefab == "Pickable_Tar" && !source.Kill);
			Assert.Contains(sources, (QuestLoot.LootSource source) => source.Prefab == "BlobTar" && source.Kill);
		}
	}
}
