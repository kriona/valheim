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
			return(VillageDocks.Find(spot, HalfBeam, HalfLength, Water, height, Outside, (Vector3 berth) => otherSide, out plan));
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
			Assert.InRange(plan.Landing.x, -1f, 1f);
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
		/// Checks that a dock has two floors for each FloorSize along it, and poles under both sides where every other
		/// floor meets the next, and at its end
		/// </summary>
		[Fact]
		public void FloorsAndPolesAlongTheDock()
		{
			VillageDocks.Plan plan = new VillageDocks.Plan { Landing = new Vector3(0f, 31f, 0f), Out = Vector3.right, Side = Vector3.forward, Length = 10f };
			List<Vector3> floors = VillageDocks.FloorSpots(plan);
			Assert.Equal(10, floors.Count);
			Assert.All(floors, (Vector3 floor) => Assert.Equal(31f, floor.y, 3));
			Assert.Equal(1f, floors[0].x, 3);
			Assert.Equal(9f, floors[9].x, 3);
			List<Vector3> poles = VillageDocks.PoleSpots(plan, 0.1f);
			Assert.Equal(8, poles.Count);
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
			Assert.Equal(-(VillageDocks.Width / 2f - VillageDocks.JumpInset), other.z, 3);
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
