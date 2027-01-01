using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of the boats vikings build - how many a group takes, who sits where, how they steer, and how long
	/// a viking swims before it drowns
	/// </summary>
	public class BoatRulesTests
	{
		[Theory]
		[InlineData(0, 4, 0)]
		[InlineData(1, 4, 1)]
		[InlineData(4, 4, 1)]
		[InlineData(5, 4, 2)]
		[InlineData(9, 2, 5)]
		public void GroupTakesAsManyBoatsAsItFills(int vikings, int crew, int expected)
		{
			Assert.Equal(expected, BoatRules.BoatsFor(vikings, crew));
		}

		[Fact]
		public void CrewsAreSharedOutEvenly()
		{
			List<string> ids = new List<string> { "e", "a", "d", "b", "c" };
			List<List<string>> crews = BoatRules.Crews(ids, 4);
			Assert.Equal(2, crews.Count);
			Assert.Equal(new List<string> { "a", "b", "c" }, crews[0]);
			Assert.Equal(new List<string> { "d", "e" }, crews[1]);
		}

		[Fact]
		public void OneBoatTakesTheWholeGroupWhenItFits()
		{
			List<List<string>> crews = BoatRules.Crews(new List<string> { "b", "a" }, 8);
			Assert.Single(crews);
			Assert.Equal("a", crews[0][0]);
		}

		[Fact]
		public void TheHardestBiomeBuildsTheBoats()
		{
			Assert.Equal(1, BoatRules.Builder(new List<string> { "a", "b", "c" }, new List<int> { 1, 3, 2 }));
			// A tie goes to the lowest ID
			Assert.Equal(2, BoatRules.Builder(new List<string> { "c", "b", "a" }, new List<int> { 3, 1, 3 }));
			// The Ashlands' drakkar over the Deep North's longship, and the Deep North over the Mistlands with a longship each
			Assert.Equal(1, BoatRules.Builder(new List<string> { "a", "b", "c" }, new List<int> { 7, 6, 5 }));
			Assert.Equal(1, BoatRules.Builder(new List<string> { "a", "b" }, new List<int> { 5, 7 }));
			Assert.Equal(-1, BoatRules.Builder(new List<string>(), new List<int>()));
		}

		/// <summary>
		/// Checks that only the one of the hardest biome builds, for everyone gathering, while the rest wait
		/// </summary>
		[Fact]
		public void TheBuilderBuildsForEveryoneGathering()
		{
			List<string> gathering = new List<string> { "a", "b", "c" };
			List<int> biomes = new List<int> { 1, 3, 2 };
			Assert.Equal(gathering, BoatRules.CrewToBuildFor("b", gathering, biomes, false, false));
			Assert.Empty(BoatRules.CrewToBuildFor("a", gathering, biomes, false, false));
			Assert.Empty(BoatRules.CrewToBuildFor("c", gathering, biomes, false, false));
		}

		/// <summary>
		/// Checks that no one starts building while another of the group is, until they've waited too long
		/// </summary>
		[Fact]
		public void NoOneBuildsWhileAnotherIsBuilding()
		{
			List<string> gathering = new List<string> { "a", "b" };
			List<int> biomes = new List<int> { 3, 1 };
			Assert.Empty(BoatRules.CrewToBuildFor("a", gathering, biomes, true, false));
			Assert.Empty(BoatRules.CrewToBuildFor("b", gathering, biomes, true, false));
			Assert.Equal(new List<string> { "a" }, BoatRules.CrewToBuildFor("a", gathering, biomes, true, true));
		}

		/// <summary>
		/// Checks that a viking that has waited too long on a builder builds for itself alone, so it's never left ashore
		/// </summary>
		[Fact]
		public void OneThatWaitedTooLongBuildsItsOwn()
		{
			List<string> gathering = new List<string> { "a", "b" };
			List<int> biomes = new List<int> { 3, 1 };
			Assert.Equal(new List<string> { "b" }, BoatRules.CrewToBuildFor("b", gathering, biomes, false, true));
			Assert.Equal(gathering, BoatRules.CrewToBuildFor("a", gathering, biomes, false, true));
		}

		/// <summary>
		/// Checks that a new boat gets the lowest number none of the group's boats has
		/// </summary>
		[Fact]
		public void ANewBoatGetsTheFirstFreeNumber()
		{
			Assert.Equal(0, BoatRules.FreeNumber(new List<int>()));
			Assert.Equal(1, BoatRules.FreeNumber(new List<int> { 0 }));
			Assert.Equal(2, BoatRules.FreeNumber(new List<int> { 1, 0 }));
			Assert.Equal(1, BoatRules.FreeNumber(new List<int> { 2, 0 }));
		}

		/// <summary>
		/// Checks that a group's boats go where the water was found and to either side of it in turn
		/// </summary>
		[Fact]
		public void BoatsGoInTheWaterSideBySide()
		{
			List<Vector3> spots = BoatRules.LaunchSpots(Vector3.zero, Vector3.forward * 40f, Vector3.right, new List<Vector3>(), 4, 12f);
			Assert.Equal(new List<Vector3> { Vector3.zero, Vector3.right * 12f, Vector3.left * 12f, Vector3.right * 24f }, spots);
		}

		/// <summary>
		/// Checks that a new boat goes beside one of the group's already lying there, and where the water was found once
		/// that one has sailed off
		/// </summary>
		[Fact]
		public void ANewBoatKeepsClearOfThoseInTheWater()
		{
			List<Vector3> near = new List<Vector3> { new Vector3(1f, 0f, 1f) };
			Assert.Equal(new List<Vector3> { Vector3.right * 12f, Vector3.left * 12f }, BoatRules.LaunchSpots(Vector3.zero, Vector3.forward, Vector3.right, near, 2, 12f));
			List<Vector3> gone = new List<Vector3> { new Vector3(0f, 0f, 60f) };
			Assert.Equal(new List<Vector3> { Vector3.zero }, BoatRules.LaunchSpots(Vector3.zero, Vector3.forward, Vector3.right, gone, 1, 12f));
		}

		[Fact]
		public void RudderTurnsTowardTheWaypoint()
		{
			Assert.Equal(0f, BoatRules.Rudder(Vector3.forward, Vector3.forward), 3);
			Assert.Equal(1f, BoatRules.Rudder(Vector3.forward, Vector3.right), 3);
			Assert.Equal(-1f, BoatRules.Rudder(Vector3.forward, Vector3.left), 3);
			Assert.Equal(0.5f, BoatRules.Rudder(Vector3.forward, new Vector3(Mathf.Tan(22.5f * Mathf.Deg2Rad), 0f, 1f)), 2);
			Assert.Equal(0f, BoatRules.Rudder(Vector3.forward, Vector3.zero), 3);
		}

		[Fact]
		public void SwimmingLastsAsLongAsAPlayersStamina()
		{
			// 50 base stamina at 6 a second with no skill
			Assert.Equal(50f / 6f, BoatRules.SwimSeconds(0f, 0f, 1f), 3);
			// More with food and skill
			Assert.Equal(100f / 3f, BoatRules.SwimSeconds(50f, 1f, 1f), 3);
			// A world that uses stamina at double the rate halves it
			Assert.Equal(25f / 6f, BoatRules.SwimSeconds(0f, 0f, 2f), 3);
		}

		[Fact]
		public void SwimmingDrainsLessStaminaWithMoreSkill()
		{
			Assert.Equal(6f, BoatRules.SwimDrain(0f), 3);
			Assert.Equal(4.5f, BoatRules.SwimDrain(0.5f), 3);
			Assert.Equal(3f, BoatRules.SwimDrain(1f), 3);
			Assert.Equal(3f, BoatRules.SwimDrain(2f), 3);
		}

		[Fact]
		public void StaminaComesBackFasterTheLessIsLeft()
		{
			// A player's regen - 6 a second when full, twice that when empty
			Assert.Equal(12f, BoatRules.StaminaRegain(0f, 100f), 3);
			Assert.Equal(9f, BoatRules.StaminaRegain(50f, 100f), 3);
			Assert.Equal(6f, BoatRules.StaminaRegain(100f, 100f), 3);
			Assert.Equal(0f, BoatRules.StaminaRegain(0f, 0f), 3);
		}

		[Fact]
		public void SwimDistanceIsSwimTimeAtSwimSpeed()
		{
			// A little over 8 seconds at 2 meters a second
			Assert.Equal(50f / 6f * 2f, BoatRules.SwimMeters(0f, 0f, 1f, 2f), 3);
			Assert.Equal(100f / 3f * 2.5f, BoatRules.SwimMeters(50f, 1f, 1f, 2.5f), 3);
		}

		[Theory]
		[InlineData(100f, 5f)]
		[InlineData(110f, 6f)]
		[InlineData(0f, 0f)]
		public void DrowningTakesAShareOfMaxHealth(float maxHealth, float expected)
		{
			Assert.Equal(expected, BoatRules.DrownDamage(maxHealth), 3);
		}

		[Fact]
		public void SeaStretchEndsAtTheFirstWaypointAshore()
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(10f, 0f, 0f), TravelLeg.Foot);
			road.Add(new Vector3(70f, 0f, 0f), TravelLeg.Sea);
			road.Add(new Vector3(130f, 0f, 0f), TravelLeg.Sea);
			road.Add(new Vector3(150f, 0f, 0f), TravelLeg.Foot);
			Assert.Equal(4, BoatRules.Ashore(road, 2, out int lastSea));
			Assert.Equal(3, lastSea);
			road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(70f, 0f, 0f), TravelLeg.Sea);
			Assert.Equal(2, BoatRules.Ashore(road, 1, out lastSea));
			Assert.Equal(1, lastSea);
		}

		/// <summary>
		/// Finds the leg into the Ashlands, taken as everywhere past 1000 meters south, of a way through the points given
		/// by how far south each is, in meters, the last of them where the boat lands
		/// </summary>
		/// <param name="south">How far south each point is</param>
		/// <returns>The leg</returns>
		private static int LegIn(params float[] south)
		{
			List<Vector3> points = new List<float>(south).ConvertAll((float at) => new Vector3(0f, 0f, -at));
			Vector3 land = points[points.Count - 1];
			points.RemoveAt(points.Count - 1);
			return(BoatRules.AshlandsLeg(points, land, (float x, float z) => z < -1000f, 16f));
		}

		/// <summary>
		/// Checks that a way into the Ashlands is known by the leg that leads in, to a point at sea or the land past it,
		/// and one that keeps out or only leaves has none
		/// </summary>
		[Fact]
		public void AWayIntoTheAshlandsIsKnownByTheLegIn()
		{
			Assert.Equal(0, LegIn(0f, 400f, 900f));
			Assert.Equal(2, LegIn(0f, 800f, 1200f, 1300f));
			Assert.Equal(2, LegIn(0f, 900f, 1100f));
			Assert.Equal(0, LegIn(1500f, 1200f, 800f, 0f));
			Assert.Equal(3, LegIn(1500f, 800f, 500f, 1200f, 1300f));
			Assert.Equal(0, BoatRules.AshlandsLeg(new List<Vector3>(), Vector3.zero, (float x, float z) => true, 16f));
		}

		/// <summary>
		/// Checks that a way back starts where the boat is and goes by sea through the points it came by to where it set
		/// sail, leaving out the last, which it's at
		/// </summary>
		[Fact]
		public void TheWayBackEndsWhereTheBoatSetSail()
		{
			TravelRoad way = new TravelRoad();
			way.Add(Vector3.zero, TravelLeg.Foot);
			way.Add(new Vector3(100f, 0f, 0f), TravelLeg.Sea);
			way.Add(new Vector3(200f, 0f, 0f), TravelLeg.Sea);
			Vector3 at = new Vector3(195f, 0f, 3f);
			TravelRoad back = BoatRules.WayBack(way, at);
			Assert.Equal(new List<Vector3> { at, new Vector3(100f, 0f, 0f), Vector3.zero }, back.Points);
			Assert.True(back.SeaLeg(1));
			Assert.True(back.SeaLeg(2));
			TravelRoad only = new TravelRoad();
			only.Add(Vector3.zero, TravelLeg.Foot);
			Assert.Equal(new List<Vector3> { at, Vector3.zero }, BoatRules.WayBack(only, at).Points);
			Assert.Single(BoatRules.WayBack(new TravelRoad(), at).Points);
		}

		/// <summary>
		/// Checks that a leg only crossing a corner of the Ashlands between its points counts, and the last such leg is
		/// the one found
		/// </summary>
		[Fact]
		public void AWayThroughTheAshlandsCounts()
		{
			System.Func<float, float, bool> middle = (float x, float z) => x > 200f && x < 300f;
			List<Vector3> way = new List<Vector3> { Vector3.zero, new Vector3(500f, 0f, 0f), new Vector3(900f, 0f, 0f) };
			Assert.Equal(1, BoatRules.AshlandsLeg(way, new Vector3(950f, 0f, 0f), middle, 16f));
			way.Add(new Vector3(0f, 0f, 0f));
			Assert.Equal(3, BoatRules.AshlandsLeg(way, Vector3.zero, middle, 16f));
		}

		[Theory]
		[InlineData(0, 6)]
		[InlineData(1, 10)]
		[InlineData(3, 25)]
		[InlineData(6, 44)]
		public void BiggerBoatsCarryMore(int biome, int expected)
		{
			Assert.Equal(expected, TravelTime.BoatCrew(biome));
		}

		[Fact]
		public void TheDrakkarsStepsAreSatOnEvenlySpaced()
		{
			foreach (string bench in new[] { "sit_bench", "sit_bench (4)" })
			{
				List<float> across = new List<BoatSeats.Plan>(BoatSeats.For("VikingShip_Ashlands")).FindAll((BoatSeats.Plan seat) => seat.Beside && seat.Chair == bench).ConvertAll((BoatSeats.Plan seat) => seat.X);
				across.Sort();
				Assert.Equal(4, across.Count);
				Assert.Equal(-across[0], across[across.Count - 1], 3);
				for (int i = 2; i < across.Count; i++)
				{
					Assert.Equal(across[1] - across[0], across[i] - across[i - 1], 3);
				}
			}
		}

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(3)]
		[InlineData(6)]
		public void EveryBoatHasASeatForEachOfItsCrewTheHelmFirst(int biome)
		{
			BoatSeats.Plan[] plan = BoatSeats.For(TravelTime.BoatPrefab(biome));
			Assert.NotNull(plan);
			Assert.Equal(TravelTime.BoatCrew(biome), plan.Length);
			Assert.Equal(BoatSeats.Helm, plan[0].Chair);
			Assert.Single(plan, (BoatSeats.Plan seat) => seat.Chair == BoatSeats.Helm);
			Assert.Single(plan, (BoatSeats.Plan seat) => seat.Chair == "mast");
		}

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(3)]
		[InlineData(6)]
		public void SpotsOnTheDeckKeepApart(int biome)
		{
			List<BoatSeats.Plan> deck = new List<BoatSeats.Plan>(BoatSeats.For(TravelTime.BoatPrefab(biome))).FindAll((BoatSeats.Plan seat) => seat.OnDeck);
			for (int i = 0; i < deck.Count; i++)
			{
				for (int j = i + 1; j < deck.Count; j++)
				{
					float apart = Mathf.Sqrt((deck[i].X - deck[j].X) * (deck[i].X - deck[j].X) + (deck[i].Z - deck[j].Z) * (deck[i].Z - deck[j].Z));
					Assert.True(apart >= 0.9f, "Two spots on the deck are only " + apart + " m apart");
				}
			}
		}

		[Fact]
		public void BoatsAreFoundByName()
		{
			Assert.Equal(0, TravelTime.BiomeOfBoat("raft"));
			Assert.Equal(1, TravelTime.BiomeOfBoat("Karve"));
			Assert.Equal(3, TravelTime.BiomeOfBoat("LONGSHIP"));
			Assert.Equal(6, TravelTime.BiomeOfBoat("drakkar"));
			Assert.Equal(-1, TravelTime.BiomeOfBoat("canoe"));
			Assert.Equal(3, TravelTime.BiomeOfBoat("VikingShip"));
			Assert.Equal(6, TravelTime.BiomeOfBoat("vikingship_ashlands"));
			Assert.Equal(new[] { "Raft", "Karve", "VikingShip", "VikingShip_Ashlands" }, TravelTime.BoatPrefabNames());
			Assert.Equal(new[] { "raft", "karve", "longship", "drakkar" }, TravelTime.BoatNames());
		}

		[Theory]
		[InlineData(6, 1, false, 1)]
		[InlineData(3, 1, false, 1)]
		[InlineData(1, 1, false, 1)]
		[InlineData(0, 1, false, 0)]
		[InlineData(6, 1, true, 6)]
		[InlineData(6, 2, false, 6)]
		[InlineData(3, 4, false, 3)]
		public void OneCrossingAloneTakesAKarveUnlessTheSeaBoils(int best, int crew, bool burning, int expected)
		{
			Assert.Equal(expected, TravelTime.CrossingBoatBiome(best, crew, burning));
		}

		/// <summary>
		/// Checks that a group is timed by the slowest boat it sails in, and by its own biome's when it sails in none
		/// </summary>
		[Fact]
		public void AGroupGoesByItsSlowestBoat()
		{
			Assert.Equal("karve", TravelTime.BoatName(TravelTime.SlowestBoat(new[] { "VikingShip", "Karve" }, 5)));
			Assert.Equal("longship", TravelTime.BoatName(TravelTime.SlowestBoat(new[] { "VikingShip" }, 1)));
			Assert.Equal("drakkar", TravelTime.BoatName(TravelTime.SlowestBoat(new[] { "VikingShip_Ashlands" }, 5)));
			Assert.Equal(5, TravelTime.SlowestBoat(new string[0], 5));
			Assert.Equal(5, TravelTime.SlowestBoat(new[] { "canoe" }, 5));
		}

		/// <summary>
		/// Checks that 900 meters of sea planned in a Mistlands longship take 150 seconds in a karve rather than 120, and
		/// less in a faster boat
		/// </summary>
		[Fact]
		public void ASlowerBoatTakesLonger()
		{
			Assert.Equal(30f, TravelTime.ExtraSeaSeconds(900f, 5, 1), 3);
			Assert.Equal(-30f, TravelTime.ExtraSeaSeconds(900f, 1, 3), 3);
			Assert.Equal(0f, TravelTime.ExtraSeaSeconds(900f, 5, 3), 3);
			Assert.Equal(0f, TravelTime.ExtraSeaSeconds(0f, 5, 1), 3);
		}

		/// <summary>
		/// Checks that a quest is timed by the slowest boat with anyone in it, and by its village's biome on foot
		/// </summary>
		[Fact]
		public void AQuestGoesByTheBoatsItSailsIn()
		{
			QuestRecord record = new QuestRecord();
			Assert.Equal(5, record.BoatBiome(5));
			record.Boats.Add(new QuestBoat { Prefab = "VikingShip", Crew = new List<string> { "a" } });
			record.Boats.Add(new QuestBoat { Prefab = "Karve", Crew = new List<string> { "b" } });
			Assert.Equal("karve", TravelTime.BoatName(record.BoatBiome(5)));
			record.Boats[1].Crew.Clear();
			Assert.Equal("longship", TravelTime.BoatName(record.BoatBiome(5)));
		}

		[Fact]
		public void SwimLeftGoesByTheStaminaLeft()
		{
			// Unskilled, a second takes 6 stamina, so 60 lasts 10 seconds - 20 meters at 2 a second
			Assert.Equal(20f, BoatRules.SwimMetersLeft(60f, 0f, 1f, 2f), 3);
			Assert.Equal(0f, BoatRules.SwimMetersLeft(0f, 0f, 1f, 2f), 3);
			Assert.True(BoatRules.SwimMetersLeft(50f, 1f, 1f, 2f) > BoatRules.SwimMetersLeft(50f, 0f, 1f, 2f));
		}

		[Fact]
		public void AVikingOverboardSwimsOnlyForABoatWellWithinReach()
		{
			Assert.True(BoatRules.SwimsForBoat(40f, 20f));
			Assert.True(BoatRules.SwimsForBoat(40f, 40f * BoatRules.SwimMargin));
			Assert.False(BoatRules.SwimsForBoat(40f, 35f));
			Assert.False(BoatRules.SwimsForBoat(0f, 3f));
		}

		/// <summary>
		/// Checks that a quest's boat stuck short of where its crew would be gone lets them off to walk out from the
		/// village, and one stuck farther out lets them off where it is
		/// </summary>
		[Fact]
		public void AQuestBoatStuckByItsLaunchTurnsBack()
		{
			Assert.True(BoatRules.TurnsBack(25f));
			Assert.True(BoatRules.TurnsBack(BoatRules.QuestSailAway - 1f));
			Assert.False(BoatRules.TurnsBack(BoatRules.QuestSailAway));
			Assert.False(BoatRules.TurnsBack(400f));
		}

		/// <summary>
		/// Makes what a quest's boat knows of its quest with the village loaded
		/// </summary>
		/// <param name="sinceGo">How long ago its vikings were let go to leave, in seconds, or less than 0 before</param>
		/// <param name="boarding">Whether any of them is still getting on board</param>
		/// <param name="calledOffFor">How long the quest has been called off, in seconds, or less than 0 when it isn't</param>
		/// <returns>What it knows</returns>
		private static BoatRules.QuestLaunch Launch(float sinceGo, bool boarding = false, float calledOffFor = -1f)
		{
			return(new BoatRules.QuestLaunch { Seen = true, SinceGo = sinceGo, Boarding = boarding, CalledOffFor = calledOffFor, Waited = 36000f });
		}

		/// <summary>
		/// Checks that a quest's boat waits until its vikings are let go to leave, however long it has been boarding
		/// </summary>
		[Fact]
		public void AQuestBoatWaitsUntilTheyLeaveTogether()
		{
			Assert.Equal(BoatRules.LaunchCall.Wait, Launch(-1f).Decide());
			Assert.Equal(BoatRules.LaunchCall.Wait, Launch(-1f, true).Decide());
			Assert.False(Launch(-1f).Stalled());
		}

		/// <summary>
		/// Checks that a quest's boats sail once nobody is getting on board them any more, or after the time to board
		/// </summary>
		[Fact]
		public void AQuestBoatSailsOnceNobodyIsBoarding()
		{
			Assert.Equal(BoatRules.LaunchCall.Sail, Launch(0f).Decide());
			Assert.Equal(BoatRules.LaunchCall.Wait, Launch(0f, true).Decide());
			Assert.Equal(BoatRules.LaunchCall.Wait, Launch(VikingBoat.BoardTime - 1f, true).Decide());
			Assert.Equal(BoatRules.LaunchCall.Sail, Launch(VikingBoat.BoardTime, true).Decide());
		}

		/// <summary>
		/// Checks that a quest's boat lets its crew off once the quest has been called off for a moment
		/// </summary>
		[Fact]
		public void AQuestBoatLetsItsCrewOffAQuestCalledOff()
		{
			Assert.Equal(BoatRules.LaunchCall.Wait, Launch(-1f, false, 0f).Decide());
			Assert.Equal(BoatRules.LaunchCall.LetOff, Launch(-1f, false, BoatRules.CalledOffSettle).Decide());
			Assert.Equal(BoatRules.LaunchCall.LetOff, Launch(-1f, true, BoatRules.CalledOffSettle).Decide());
		}

		/// <summary>
		/// Checks that a quest's boat whose village isn't loaded sails after as long as its vikings can take to get on
		/// board
		/// </summary>
		[Fact]
		public void AQuestBoatWithItsVillageNotLoadedSailsInTheEnd()
		{
			BoatRules.QuestLaunch launch = new BoatRules.QuestLaunch { UnseenFor = 36000f, SinceGo = -1f, CalledOffFor = -1f, Waited = BoatRules.QuestBoardMost - 1f };
			Assert.Equal(BoatRules.LaunchCall.Wait, launch.Decide());
			launch.Waited = BoatRules.QuestBoardMost;
			Assert.Equal(BoatRules.LaunchCall.Sail, launch.Decide());
			Assert.False(launch.Stalled());
			launch.Waited = BoatRules.QuestBoardMost + BoatRules.LaunchStallGrace + 1f;
			Assert.True(launch.Stalled());
			Assert.True(BoatRules.QuestBoardMost >= QuestRules.StartWait + QuestRules.PackTime(true, false, 3));
		}

		/// <summary>
		/// Checks that a quest's boat that has been boarding for long gives its village a while to load as well before it
		/// sails without it
		/// </summary>
		[Fact]
		public void AQuestBoatThatLoadsBeforeItsVillageWaitsForIt()
		{
			BoatRules.QuestLaunch launch = new BoatRules.QuestLaunch { SinceGo = -1f, CalledOffFor = -1f, Waited = 36000f };
			Assert.Equal(BoatRules.LaunchCall.Wait, launch.Decide());
			Assert.False(launch.Stalled());
			launch.UnseenFor = BoatRules.UnseenSettle;
			Assert.Equal(BoatRules.LaunchCall.Sail, launch.Decide());
		}

		/// <summary>
		/// Checks that a quest's boat still boarding counts as never setting off only once it's LaunchStallGrace past the
		/// latest it was to set off or let its crew off
		/// </summary>
		[Fact]
		public void AQuestBoatStillBoardingLongPastItsTimeStalled()
		{
			Assert.False(Launch(VikingBoat.BoardTime + BoatRules.LaunchStallGrace).Stalled());
			Assert.True(Launch(VikingBoat.BoardTime + BoatRules.LaunchStallGrace + 1f).Stalled());
			Assert.False(Launch(-1f, false, BoatRules.CalledOffSettle + BoatRules.LaunchStallGrace).Stalled());
			Assert.True(Launch(-1f, false, BoatRules.CalledOffSettle + BoatRules.LaunchStallGrace + 1f).Stalled());
		}

		/// <summary>
		/// Makes a road from points, each leg on foot or by sea
		/// </summary>
		/// <param name="legs">Each point's x, along the road, and whether the leg to it is by sea - the first's ignored</param>
		/// <returns>The road</returns>
		private static TravelRoad RoadOf(params (float X, bool Sea)[] legs)
		{
			TravelRoad road = new TravelRoad();
			foreach ((float X, bool Sea) leg in legs)
			{
				road.Add(new Vector3(leg.X, 30f, 0f), (leg.Sea ? TravelLeg.Sea : TravelLeg.Foot));
			}
			return(road);
		}

		[Fact]
		public void AQuestSailsWhenItsRoadTakesToTheSeaByTheVillage()
		{
			TravelRoad road = RoadOf((0f, false), (50f, false), (110f, true), (300f, true), (450f, false), (500f, false));
			TravelRoad sea = BoatRules.QuestSea(road, Vector3.zero, BoatRules.QuestSeaReach);
			Assert.NotNull(sea);
			Assert.Equal(new Vector3(50f, 30f, 0f), sea.Points[0]);
			Assert.Equal(new Vector3(450f, 30f, 0f), sea.Points[sea.Count - 1]);
			Assert.True(sea.SeaLeg(1));
			Assert.True(sea.SeaLeg(2));
			Assert.False(sea.SeaLeg(3));
		}

		[Fact]
		public void AQuestWalksWhenTheSeaIsFarOffShortOrPastAPortal()
		{
			// The shore 200 meters off the village
			Assert.Null(BoatRules.QuestSea(RoadOf((0f, false), (200f, false), (500f, true), (700f, false)), Vector3.zero, BoatRules.QuestSeaReach));
			// Only 100 meters of sea
			Assert.Null(BoatRules.QuestSea(RoadOf((0f, false), (50f, false), (150f, true), (200f, false)), Vector3.zero, BoatRules.QuestSeaReach));
			// No sea at all
			Assert.Null(BoatRules.QuestSea(RoadOf((0f, false), (500f, false)), Vector3.zero, BoatRules.QuestSeaReach));
			TravelRoad portal = RoadOf((0f, false), (10f, false));
			portal.Add(new Vector3(20f, 30f, 0f), TravelLeg.Portal);
			portal.Add(new Vector3(400f, 30f, 0f), TravelLeg.Sea);
			Assert.Null(BoatRules.QuestSea(portal, Vector3.zero, BoatRules.QuestSeaReach));
		}

		[Fact]
		public void ACitysQuestSailsFromAShorePastItsMoat()
		{
			// The shore 200 meters off the city's middle, within 120 meters of a moat 100 meters out
			TravelRoad road = RoadOf((0f, false), (200f, false), (500f, true), (700f, false));
			float reach = BoatRules.QuestSeaReach + CityDock.Edge(CityLayout.Box.Of(new Vector2(-80f, -60f), new Vector2(70f, 90f)), 10f);
			Assert.Equal(220f, reach);
			Assert.NotNull(BoatRules.QuestSea(road, Vector3.zero, reach));
		}

		/// <summary>
		/// Checks that a quest takes the smallest boat that holds it, and the biggest first when none does
		/// </summary>
		/// <param name="crew">How many vikings sail</param>
		/// <param name="seats">How many each of the village's boats seats</param>
		/// <param name="picked">The boats it takes, by their index</param>
		[Theory]
		[InlineData(2, new[] { 25, 10, 10 }, new[] { 1 })]
		[InlineData(5, new[] { 25, 10, 6 }, new[] { 2 })]
		[InlineData(10, new[] { 6, 25, 10 }, new[] { 2 })]
		[InlineData(12, new[] { 6, 25, 10 }, new[] { 1 })]
		[InlineData(5, new[] { 25 }, new[] { 0 })]
		[InlineData(28, new[] { 10, 6, 25 }, new[] { 2, 1 })]
		[InlineData(50, new[] { 10, 6 }, new[] { 0, 1 })]
		[InlineData(3, new int[0], new int[0])]
		public void AQuestTakesTheSmallestBoatThatHoldsIt(int crew, int[] seats, int[] picked)
		{
			Assert.Equal(picked, BoatRules.QuestBoats(new List<int>(seats), crew));
		}

		[Fact]
		public void TheVillagesOwnBoatsFillUpFirst()
		{
			List<string> ids = new List<string> { "a", "b", "c", "d", "e", "f", "g" };
			List<List<string>> built = BoatRules.QuestCrews(ids, new List<int> { 4 }, 6, out List<List<string>> owned);
			Assert.Single(owned);
			Assert.Equal(new List<string> { "a", "b", "c", "d" }, owned[0]);
			Assert.Single(built);
			Assert.Equal(3, built[0].Count);
			// The village's boats hold them all, so none is built, and a boat not needed isn't taken
			built = BoatRules.QuestCrews(new List<string> { "a", "b" }, new List<int> { 10, 6 }, 6, out owned);
			Assert.Single(owned);
			Assert.Empty(built);
			// No boat of the village's, so all are built for
			built = BoatRules.QuestCrews(new List<string> { "a", "b", "c" }, new List<int>(), 2, out owned);
			Assert.Empty(owned);
			Assert.Equal(2, built.Count);
		}

		[Fact]
		public void AQuestsBoatsComeBackFromOutAtSea()
		{
			TravelRoad sea = RoadOf((0f, false), (100f, true), (300f, true), (450f, false));
			Vector3 start = BoatRules.SailInFrom(sea, BoatRules.QuestSailIn, out TravelRoad home);
			Assert.Equal(BoatRules.QuestSailIn, start.x, 2);
			Assert.Equal(start, home.Points[0]);
			Assert.Equal(new Vector3(100f, 30f, 0f), home.Points[home.Count - 1]);
			Assert.True(home.SeaLeg(home.Count - 1));
			// A sea shorter than that, they come back from its far end
			TravelRoad short1 = RoadOf((0f, false), (80f, true), (120f, false));
			Assert.Equal(80f, BoatRules.SailInFrom(short1, BoatRules.QuestSailIn, out TravelRoad _).x, 2);
		}

		[Fact]
		public void AQuestsBoatsComeBackFromNearerTheShoreWhenAskedTo()
		{
			TravelRoad sea = RoadOf((0f, false), (100f, true), (300f, true), (450f, false));
			// Still past the sea's first point, they sail in by it
			Vector3 start = BoatRules.SailInFrom(sea, 120f, out TravelRoad home);
			Assert.Equal(120f, start.x, 2);
			Assert.Equal(2, home.Count);
			Assert.Equal(new Vector3(100f, 30f, 0f), home.Points[1]);
			// Short of it, the road home is only the spot itself, and they sail in to the shore from there
			start = BoatRules.SailInFrom(sea, 60f, out home);
			Assert.Equal(60f, start.x, 2);
			Assert.Equal(1, home.Count);
			Assert.Equal(start, home.Points[0]);
		}

		[Fact]
		public void ABoatComesInUntilItsNearShallowOrAground()
		{
			Assert.False(BoatRules.Beached(25f, 6f, 0f));
			Assert.True(BoatRules.Beached(BoatRules.ShoreNear, 6f, 0f));
			Assert.True(BoatRules.Beached(25f, 1f, 0f));
			Assert.True(BoatRules.Beached(25f, -0.5f, 0f));
			Assert.True(BoatRules.Beached(25f, 6f, BoatRules.BeachStall));
			Assert.False(BoatRules.Beached(25f, BoatRules.ShoalDepth, BoatRules.BeachStall - 1f));
		}

		/// <summary>
		/// Checks that a viking can land on dry ground and in water it can wade in, but not in deeper water
		/// </summary>
		[Fact]
		public void AVikingLandsWhereItCanWade()
		{
			Assert.False(BoatRules.TooDeepToLand(-2f));
			Assert.False(BoatRules.TooDeepToLand(1f));
			Assert.True(BoatRules.TooDeepToLand(BoatRules.OutInWaterDepth));
			Assert.True(BoatRules.TooDeepToLand(6f));
		}

		/// <summary>
		/// Checks that a boat's way ends at sea only when it lets its crew off at the last point it sails to, in water too
		/// deep to land in - and not at a shore under shallow water, or one the road swims on from
		/// </summary>
		[Fact]
		public void ABoatsWayEndsAtSeaOnlyWithNoShorePastIt()
		{
			TravelRoad route = RoadOf((0f, false), (200f, true), (400f, true));
			Vector3 end = route.Points[2];
			Vector3 shore = new Vector3(432f, 0f, 0f);
			Assert.True(BoatRules.EndsAtSea(route, end, 20f));
			// The height a point is given isn't the same everywhere
			Assert.True(BoatRules.EndsAtSea(route, new Vector3(end.x, 0f, end.z), 20f));
			Assert.False(BoatRules.EndsAtSea(route, end, -1f));
			Assert.False(BoatRules.EndsAtSea(route, end, 1f));
			Assert.False(BoatRules.EndsAtSea(route, shore, -1f));
			Assert.False(BoatRules.EndsAtSea(route, shore, 1f));
			Assert.False(BoatRules.EndsAtSea(route, shore, 2f));
			Assert.False(BoatRules.EndsAtSea(new TravelRoad(), end, 20f));
		}

		/// <summary>
		/// Checks that a swim ashore counts as held up only after SwimStall seconds without getting SwimGain nearer, and
		/// that getting nearer starts the count over
		/// </summary>
		[Fact]
		public void ASwimAshoreStallsOnceItGetsNoNearer()
		{
			float nearest = float.MaxValue;
			float since = 0f;
			Assert.False(BoatRules.SwimStalled(30f, 100f, ref nearest, ref since));
			Assert.Equal(30f, nearest);
			Assert.False(BoatRules.SwimStalled(29.5f, 100f + BoatRules.SwimStall - 1f, ref nearest, ref since));
			Assert.True(BoatRules.SwimStalled(29.5f, 100f + BoatRules.SwimStall, ref nearest, ref since));
			Assert.False(BoatRules.SwimStalled(29f, 100f + BoatRules.SwimStall, ref nearest, ref since));
			Assert.False(BoatRules.SwimStalled(35f, 101f + BoatRules.SwimStall, ref nearest, ref since));
			Assert.True(BoatRules.SwimStalled(35f, 100f + 2f * BoatRules.SwimStall, ref nearest, ref since));
		}

		/// <summary>
		/// Checks that a boat comes in to the far shore only past the last waypoint of its road, from anywhere within
		/// ComeInReach of the spot ashore
		/// </summary>
		[Fact]
		public void ABoatPastItsRoadComesInFromWellOutFromTheSpotAshore()
		{
			// Waypoints still ahead, it sails on however near the spot is
			Assert.False(BoatRules.ComingIn(false, 10f));
			// A spot ashore farther from the water than it can come, like 32m inland, still brings it in
			Assert.True(BoatRules.ComingIn(true, 32f));
			Assert.True(BoatRules.ComingIn(true, BoatRules.ComeInReach - 1f));
			Assert.False(BoatRules.ComingIn(true, BoatRules.ComeInReach));
			Assert.False(BoatRules.ComingIn(true, 100f));
		}

		/// <summary>
		/// Checks that a boat coming in keeps half sail until it's within ShoreSlow of the spot ashore
		/// </summary>
		[Fact]
		public void ABoatComingInSlowsNearTheSpotAshore()
		{
			Assert.Equal(Ship.Speed.Half, BoatRules.ComeInSpeed(45f));
			Assert.Equal(Ship.Speed.Half, BoatRules.ComeInSpeed(BoatRules.ShoreSlow));
			Assert.Equal(Ship.Speed.Slow, BoatRules.ComeInSpeed(BoatRules.ShoreSlow - 1f));
			Assert.Equal(Ship.Speed.Slow, BoatRules.ComeInSpeed(5f));
		}

		/// <summary>
		/// Checks that a boat moved in to a dock lies in its berth facing out within a minute and a half, whichever way it
		/// comes in and faces, keeping off the dock and going no faster than DockBackSpeed beside it
		/// </summary>
		/// <param name="x">How far out past the dock's end it starts, in meters</param>
		/// <param name="z">How far to the berth's side of its line it starts, in meters</param>
		/// <param name="heading">Which way it faces, in degrees to the right of facing out along the dock</param>
		[Theory]
		[InlineData(20f, 0f, 180f)]
		[InlineData(5f, 19f, 90f)]
		[InlineData(5f, -19f, -90f)]
		[InlineData(15f, 10f, 0f)]
		[InlineData(0f, 0f, 170f)]
		public void ABoatIsWorkedIntoItsBerthFacingOut(float x, float z, float heading)
		{
			Vector3 berth = Vector3.zero;
			Vector3 turnAt = new Vector3(20f, 0f, 0f);
			Vector3 at = turnAt + new Vector3(x, 0f, z);
			float radians = heading * Mathf.Deg2Rad;
			float step = 0.1f;
			float seconds = 0f;
			Vector3 forward = new Vector3(Mathf.Cos(radians), 0f, -Mathf.Sin(radians));
			Assert.True(BoatRules.DockGuided(at, berth, turnAt));
			while (!BoatRules.DockStep(at, forward, berth, turnAt, out Vector3 velocity, out float turn))
			{
				Assert.True(seconds < 90f, "it's still at " + at + " facing " + forward);
				Assert.True(BoatRules.DockGuided(at, berth, turnAt), "its crew works it in all the way");
				if (at.x < turnAt.x - 10f)
				{
					Assert.True(velocity.magnitude <= BoatRules.DockBackSpeed + 0.01f);
					Assert.InRange(at.z, -1f, 1f);
				}
				at += velocity * step;
				radians += turn * Mathf.Deg2Rad * step;
				forward = new Vector3(Mathf.Cos(radians), 0f, -Mathf.Sin(radians));
				seconds += step;
			}
			Assert.True(TravelRoad.Flat(at, berth) <= 1.2f);
			Assert.True(forward.x > 0.98f);
		}

		/// <summary>
		/// Checks that a boat's road to a dock leaves its road home where the way is clear, coming in from farther out when
		/// only that is, and that there's none when nothing is clear
		/// </summary>
		[Fact]
		public void ABoatsRoadToADockKeepsToClearWater()
		{
			TravelRoad home = RoadOf((150f, false), (100f, true), (50f, true));
			Vector3 turnAt = new Vector3(50f, 30f, 40f);
			TravelRoad road = BoatRules.DockRoad(home, turnAt, Vector3.right, (Vector3 from, Vector3 to) => true);
			Assert.Equal(new[] { home.Points[0], turnAt }, road.Points);
			Assert.True(road.SeaLeg(1));
			// Only clear in line with the dock, from its second point
			road = BoatRules.DockRoad(home, turnAt, Vector3.right, (Vector3 from, Vector3 to) => from.z == to.z || (from == home.Points[1] && to.x > 80f));
			Assert.Equal(new[] { home.Points[0], home.Points[1], new Vector3(90f, 30f, 40f), turnAt }, road.Points);
			Assert.Null(BoatRules.DockRoad(home, turnAt, Vector3.right, (Vector3 from, Vector3 to) => false));
		}

		/// <summary>
		/// Checks that a boat makes for the point of a quest's sea that gets it across soonest of those it has clear water
		/// to, and for none when land is in the way or they're all too far
		/// </summary>
		[Fact]
		public void ABoatJoinsAQuestsSeaWhereItsWayIsClear()
		{
			TravelRoad sea = RoadOf((0f, false), (40f, true), (80f, true), (120f, true), (400f, true), (440f, false));
			Vector3 from = new Vector3(40f, 30f, 30f);
			// Farther along is the shorter way across
			Assert.Equal(3, BoatRules.JoinSea(from, sea, (Vector3 a, Vector3 b) => true));
			Assert.Equal(1, BoatRules.JoinSea(from, sea, (Vector3 a, Vector3 b) => b.x < 60f));
			Assert.Equal(2, BoatRules.JoinSea(from, sea, (Vector3 a, Vector3 b) => b.x > 60f && b.x < 100f));
			Assert.Equal(-1, BoatRules.JoinSea(from, sea, (Vector3 a, Vector3 b) => false));
			Assert.Equal(-1, BoatRules.JoinSea(new Vector3(40f, 30f, 500f), sea, (Vector3 a, Vector3 b) => true));
		}

		/// <summary>
		/// Checks that vikings who can't get to a shore try the last ground before the swim first, then spots back from it,
		/// and where they stand last
		/// </summary>
		[Fact]
		public void VikingsShortOfAShoreSetSailFromTheLastGroundBeforeTheSwim()
		{
			Vector3 from = new Vector3(0f, 35f, 0f);
			Vector3 shore = new Vector3(40f, 0f, 0f);
			Assert.Equal(new[] { new Vector3(10f, 35f, 0f), new Vector3(4f, 35f, 0f), from }, BoatRules.LaunchStands(from, shore, (Vector3 at) => at.x > 11f));
			// Ground past the first water doesn't count
			Assert.Equal(new[] { new Vector3(4f, 35f, 0f), from }, BoatRules.LaunchStands(from, shore, (Vector3 at) => at.x > 5f && at.x < 20f));
			Assert.Equal(new[] { from }, BoatRules.LaunchStands(from, shore, (Vector3 at) => true));
			Assert.Equal(new[] { from }, BoatRules.LaunchStands(from, from, (Vector3 at) => false));
			List<Vector3> far = BoatRules.LaunchStands(from, shore, (Vector3 at) => false);
			Assert.Equal(BoatRules.StandTries, far.Count);
			Assert.Equal(40f, far[0].x, 3);
			Assert.Equal(from, far[far.Count - 1]);
		}

		/// <summary>
		/// Checks that boats go side by side at the nearest place out from the shore where they all fit and have a way to
		/// the sea, and nowhere when there's none
		/// </summary>
		[Fact]
		public void BoatsAreLaunchedWhereTheyAllFitWithAWayToTheSea()
		{
			Vector3 stand = new Vector3(0f, 30f, 0f);
			Vector3 toward = new Vector3(100f, 0f, 0f);
			Assert.True(BoatRules.LaunchBoats(stand, toward, 3, 2f, 60f, 12f, (Vector3 spot) => spot.x >= 7f, (Vector3 spot) => ((spot.x >= 9f) ? 2 : -1), out List<Vector3> spots, out List<int> joined));
			Assert.Equal(new[] { 2, 2, 2 }, joined);
			Assert.Equal(3, spots.Count);
			Assert.All(spots, (Vector3 spot) => Assert.Equal(10f, spot.x, 3));
			Assert.All(spots, (Vector3 spot) => Assert.Equal(30f, spot.y, 3));
			Assert.Equal(0f, spots[0].z, 3);
			Assert.Equal(12f, Mathf.Abs(spots[1].z), 3);
			Assert.Equal(-spots[1].z, spots[2].z, 3);
			// One of them never fits
			Assert.False(BoatRules.LaunchBoats(stand, toward, 2, 2f, 60f, 12f, (Vector3 spot) => Mathf.Abs(spot.z) < 5f, (Vector3 spot) => 1, out spots, out joined));
			Assert.Empty(spots);
			Assert.False(BoatRules.LaunchBoats(stand, stand, 1, 2f, 60f, 12f, (Vector3 spot) => true, (Vector3 spot) => 1, out spots, out joined));
			// The way to the sea is only looked for from a few places
			int looked = 0;
			System.Func<Vector3, int> joins = (Vector3 spot) =>
			{
				looked++;
				return(-1);
			};
			Assert.False(BoatRules.LaunchBoats(stand, toward, 1, 2f, 60f, 12f, (Vector3 spot) => true, joins, out spots, out joined));
			Assert.Equal(BoatRules.LaunchJoinTries, looked);
		}

		/// <summary>
		/// Checks that a boat's road on a quest starts where it lies and goes on along the sea from the point it joins it
		/// at, without the shore past it
		/// </summary>
		[Fact]
		public void ABoatsQuestRoadGoesOnFromWhereItJoinsTheSea()
		{
			TravelRoad sea = RoadOf((0f, false), (40f, true), (80f, true), (120f, false));
			Vector3 at = new Vector3(60f, 30f, 20f);
			Assert.Equal(new[] { at, sea.Points[1], sea.Points[2] }, BoatRules.QuestRoute(at, sea, 1).Points);
			TravelRoad route = BoatRules.QuestRoute(at, sea, 2);
			Assert.Equal(new[] { at, sea.Points[2] }, route.Points);
			Assert.True(route.SeaLeg(1));
		}

		/// <summary>
		/// Checks that a boat lying bow-first on the shore is pushed off to the nearest spot behind it with room to turn,
		/// stays where it is when it has room there, and is left when there's no such spot or its way there isn't clear
		/// </summary>
		[Fact]
		public void ABoatOnTheShoreIsPushedOffToWhereItCanTurn()
		{
			System.Func<Vector3, Vector3, bool> clear = (Vector3 from, Vector3 to) => true;
			// It faces a shore to the east, with room to turn from 9m west of it
			Assert.True(BoatRules.PushOffSpot(Vector3.zero, Vector3.right, 5f, (Vector3 spot) => spot.x <= -9f, clear, out Vector3 off));
			Assert.Equal(-10f, off.x, 3);
			Assert.Equal(0f, off.z, 3);
			Assert.True(BoatRules.PushOffSpot(Vector3.zero, Vector3.right, 5f, (Vector3 spot) => true, clear, out off));
			Assert.Equal(Vector3.zero, off);
			// Only room to one side of dead astern
			Assert.True(BoatRules.PushOffSpot(Vector3.zero, Vector3.right, 5f, (Vector3 spot) => spot.x <= -5f && spot.z >= 3f, clear, out off));
			Assert.InRange(off.x, -10f, -5f);
			Assert.InRange(off.z, 3f, 6f);
			Assert.False(BoatRules.PushOffSpot(Vector3.zero, Vector3.right, 5f, (Vector3 spot) => spot.x < -BoatRules.PushOffReach - 1f, clear, out off));
			Assert.False(BoatRules.PushOffSpot(Vector3.zero, Vector3.right, 5f, (Vector3 spot) => spot.x <= -9f, (Vector3 from, Vector3 to) => false, out off));
		}

		/// <summary>
		/// Checks that a boat is backed off the shore as far as it's pushed and turned right around well within the time its
		/// crew has for it
		/// </summary>
		[Fact]
		public void ABoatIsPushedOffAndTurnedWithinItsTime()
		{
			Vector3 spot = new Vector3(0f, 0f, -BoatRules.PushOffReach);
			Vector3 at = Vector3.zero;
			float yaw = 0f;
			float step = 0.1f;
			float seconds = 0f;
			bool off = false;
			while (true)
			{
				Assert.True(seconds < BoatRules.PushOffMost / 2f, "it's still at " + at + " turned " + yaw);
				Vector3 forward = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
				bool there = BoatRules.HarborStep(at, forward, spot, (off ? Vector3.back : forward), out Vector3 velocity, out float turn);
				if (there && off)
				{
					break;
				}
				off = off || there;
				at += velocity * step;
				yaw += turn * step;
				seconds += step;
			}
			Assert.InRange(Mathf.Abs(yaw), 180f - BoatRules.DockLineAngle, 180f + BoatRules.DockLineAngle);
		}

		/// <summary>
		/// Checks that a viking jumping off its boat comes down on the spot it jumps to, higher or lower than it stands
		/// </summary>
		/// <param name="rise">How much higher the spot is, in meters</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(0.8f)]
		[InlineData(-1.5f)]
		public void AJumpComesDownOnItsSpot(float rise)
		{
			Vector3 to = new Vector3(3f, rise, 4f);
			Vector3 leap = BoatRules.Leap(Vector3.zero, to, 6f, 9.81f, 9f);
			float air = to.x / leap.x;
			Assert.Equal(to.z, leap.z * air, 2);
			Assert.Equal(rise, leap.y * air - 9.81f * air * air / 2f, 2);
			Assert.True(leap.y - 9.81f * air < 0f, "it comes down on it");
			Vector3 far = BoatRules.Leap(Vector3.zero, new Vector3(50f, 0f, 0f), 6f, 9.81f, 9f);
			Assert.Equal(9f, far.x, 2);
		}

		[Fact]
		public void ABoatSlowsAndStopsForSomeoneOverboard()
		{
			Assert.Equal(Ship.Speed.Half, BoatRules.RescueSpeed(100f));
			Assert.Equal(Ship.Speed.Slow, BoatRules.RescueSpeed(BoatRules.RescueSlow));
			Assert.Equal(Ship.Speed.Stop, BoatRules.RescueSpeed(BoatRules.RescueStop));
			Assert.Equal(Ship.Speed.Stop, BoatRules.RescueSpeed(2f));
		}

		[Fact]
		public void ASailCatchesTheWindTheWayTheGameWorksItOut()
		{
			Assert.Equal(1f, BoatRules.WindAngle(0f), 3);
			Assert.Equal(0.7f, BoatRules.WindAngle(-1f), 3);
			Assert.Equal(0f, BoatRules.WindAngle(1f), 3);
			Assert.Equal(0f, BoatRules.WindAngle(0.8f), 3);
		}

		[Fact]
		public void AVikingsBoatFollowsTheWindButNeverStopsDead()
		{
			Assert.Equal(1f, BoatRules.SailWind(0f, 1f), 3);
			Assert.Equal(0.25f, BoatRules.SailWind(0f, 0f), 3);
			Assert.Equal(BoatRules.HeadwindFloor, BoatRules.SailWind(1f, 1f), 3);
			Assert.True(BoatRules.SailWind(1f, 1f) < BoatRules.SailWind(-1f, 1f));
			Assert.True(BoatRules.SailWind(-1f, 0.2f) < BoatRules.SailWind(-1f, 0.9f));
		}

		[Fact]
		public void ModerHelpsOnlyIntoTheWind()
		{
			Assert.True(BoatRules.ModerHelps(1f));
			Assert.True(BoatRules.ModerHelps(0.78f));
			Assert.False(BoatRules.ModerHelps(0.5f));
			Assert.False(BoatRules.ModerHelps(0f));
			Assert.False(BoatRules.ModerHelps(-1f));
		}

		[Fact]
		public void ShipFloatsWherePushMeetsGravity()
		{
			// The longship's m_force, m_forceDistance and m_disableLevel
			Assert.Equal(9.81f / 50f * 3f, BoatRules.FloatDepth(9.81f, 1f, 3f, -0.5f), 4);
			// A push strong enough to hold it higher still rides no higher than where the push starts
			Assert.Equal(0.5f, BoatRules.FloatDepth(9.81f, 4f, 3f, -0.5f), 4);
			Assert.Equal(0.5f, BoatRules.FloatDepth(9.81f, 0f, 3f, -0.5f), 4);
		}

		[Theory]
		[InlineData(1f, 3f, -0.5f, 0.05f)]
		[InlineData(1f, 3f, -0.5f, 0.02f)]
		[InlineData(0.5f, 1f, -0.5f, 0.05f)]
		public void ShipSettlesAtItsFloatDepth(float force, float forceDistance, float disableLevel, float damping)
		{
			float depth = BoatRules.FloatDepth(9.81f, force, forceDistance, disableLevel);
			float level = SettledLevel(9.81f, force, forceDistance, disableLevel, damping);
			Assert.Equal(-depth, level, 1);
		}

		[Theory]
		[InlineData(0.05f, 0.001f)]
		[InlineData(0.085f, 0.002f)]
		[InlineData(0.0175f, 0.001f)]
		public void ShipSailsAtItsCruiseSpeed(float push, float dampingForward)
		{
			float depth = BoatRules.FloatDepth(9.81f, 1f, 3f, -0.5f);
			float cruise = BoatRules.CruiseSpeed(push, dampingForward, depth, 3f);
			Assert.True(cruise > 0f);
			Assert.Equal(cruise, SailedSpeed(push, dampingForward, depth, 3f, 0f), 2);
			Assert.Equal(cruise, SailedSpeed(push, dampingForward, depth, 3f, cruise), 2);
		}

		[Fact]
		public void ShipWithNoPushOrDragHasNoCruiseSpeed()
		{
			Assert.Equal(0f, BoatRules.CruiseSpeed(0f, 0.001f, 0.5f, 3f));
			Assert.Equal(0f, BoatRules.CruiseSpeed(0.05f, 0f, 0.5f, 3f));
		}

		/// <summary>
		/// Runs a ship's rise and fall the way the game's buoyancy does each fixed step (see Ship.CustomFixedUpdate), from
		/// its water line, until it settles
		/// </summary>
		/// <param name="gravity">How strong gravity is</param>
		/// <param name="force">The ship's m_force</param>
		/// <param name="forceDistance">The ship's m_forceDistance</param>
		/// <param name="disableLevel">The ship's m_disableLevel</param>
		/// <param name="damping">The ship's m_damping</param>
		/// <returns>How far above its water line it settles, below 0 for under it</returns>
		private static float SettledLevel(float gravity, float force, float forceDistance, float disableLevel, float damping)
		{
			const float step = 0.02f;
			float level = 0f;
			float speed = 0f;
			float sum = 0f;
			int counted = 0;
			for (int i = 0; i < 20000; i++)
			{
				speed -= gravity * step;
				if (level <= disableLevel)
				{
					float share = Mathf.Clamp01(Mathf.Abs(level) / forceDistance);
					speed += force * share * step * 50f;
					speed -= Mathf.Clamp(speed * speed * Mathf.Sign(speed) * damping * share, -1f, 1f);
				}
				level += speed * step;
				if (i >= 15000)
				{
					sum += level;
					counted++;
				}
			}
			return(sum / counted);
		}

		/// <summary>
		/// Runs a ship's speed ahead under a steady sail push the way the game does each fixed step (see
		/// Ship.CustomFixedUpdate), until it settles
		/// </summary>
		/// <param name="push">The sail's push each step</param>
		/// <param name="dampingForward">The ship's m_dampingForward</param>
		/// <param name="depth">How far below its water line it rides</param>
		/// <param name="forceDistance">The ship's m_forceDistance</param>
		/// <param name="start">Its speed to start with</param>
		/// <returns>The speed it settles at</returns>
		private static float SailedSpeed(float push, float dampingForward, float depth, float forceDistance, float start)
		{
			float share = Mathf.Clamp01(depth / forceDistance);
			float speed = start;
			for (int i = 0; i < 100000; i++)
			{
				speed -= Mathf.Clamp(speed * speed * dampingForward * share, -1f, 1f);
				speed += push;
			}
			return(speed);
		}
	}
}
