using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the forsaken powers quests use - which they pick for their fights and work, how much faster Moder's power
	/// gets them along a road and how a trip a group is kept on goes at that pace
	/// </summary>
	public class QuestPowersTests
	{
		/// <summary>
		/// Checks that a quest fighting several enemies counts at least two near at once, even one at a time, and one
		/// fighting a single enemy counts one
		/// </summary>
		/// <param name="pack">How many come at once</param>
		/// <param name="total">How many it fights in all</param>
		/// <param name="expected">How many it counts</param>
		[Theory]
		[InlineData(1, 1, 1)]
		[InlineData(1, 6, 2)]
		[InlineData(3, 9, 3)]
		[InlineData(2, 1, 1)]
		public void FightCountsTheEnemiesThatKeepComing(int pack, int total, int expected)
		{
			Assert.Equal(expected, QuestPowers.FightEnemies(pack, total));
		}

		/// <summary>
		/// Checks that a quest wants its fight's powers first, then the Elder's for tool work and Yagluth's for farming
		/// finds, each once
		/// </summary>
		[Fact]
		public void WorkAddsTheElderForToolsAndYagluthForFarming()
		{
			Assert.Equal(new List<int> { VikingPowers.Queen, VikingPowers.Elder, VikingPowers.Yagluth }, QuestPowers.Wanted(new List<int> { VikingPowers.Queen }, true, true));
			Assert.Equal(new List<int> { VikingPowers.Elder }, QuestPowers.Wanted(new List<int> { VikingPowers.Elder }, true, false));
			Assert.Empty(QuestPowers.Wanted(new List<int>(), false, false));
		}

		/// <summary>
		/// Checks that a fight counts as hurting once it harms any viking by a tenth of its health
		/// </summary>
		[Fact]
		public void FightHurtsOnceAVikingLosesATenth()
		{
			Assert.True(QuestPowers.Hurts(new List<float> { 0f, 0.1f }));
			Assert.False(QuestPowers.Hurts(new List<float> { 0.05f }));
			Assert.False(QuestPowers.Hurts(null));
		}

		/// <summary>
		/// Checks that a quest keeps its powers for the work only when one of its vikings knows one it wants
		/// </summary>
		[Fact]
		public void PowersAreKeptOnlyWhenSomeoneKnowsOne()
		{
			List<PowerTimeline.User> users = new List<PowerTimeline.User> { new PowerTimeline.User { Known = 1 << VikingPowers.Eikthyr } };
			Assert.False(QuestPowers.CanUse(new List<int> { VikingPowers.Elder }, users));
			users.Add(new PowerTimeline.User { Known = 1 << VikingPowers.Elder });
			Assert.True(QuestPowers.CanUse(new List<int> { VikingPowers.Elder }, users));
		}

		/// <summary>
		/// Checks that Moder's power speeds a boat up by about 11% over every wind
		/// </summary>
		[Fact]
		public void ModerSpeedsBoatsUpAboutAsMuchAsWalkers()
		{
			// The sail's push averaged over every wind, with the power turning it whenever that helps
			Assert.Equal(1.107f, ModerTravel.BoatBoost(360), 2);
			Assert.Equal(ModerTravel.BoatBoost(360), ModerTravel.SeaBoost, 4);
		}

		/// <summary>
		/// Checks that Moder's power speeds a road's legs on foot and at sea by their own boosts, and not a portal, and
		/// that a group with no one who knows it goes at the road's usual pace
		/// </summary>
		[Fact]
		public void RoadGoesFasterOnFootAndAtSeaButNotThroughAPortal()
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(500f, 0f, 0f), TravelLeg.Foot);
			road.Add(new Vector3(500f, 0f, 1000f), TravelLeg.Sea);
			road.Add(new Vector3(900f, 0f, 1000f), TravelLeg.Portal);
			float foot = 500f / TravelTime.Speed;
			float sea = 1000f / 10f;
			List<PowerTimeline.User> users = new List<PowerTimeline.User>();
			for (int i = 0; i < 4; i++)
			{
				users.Add(new PowerTimeline.User { Known = 1 << VikingPowers.Moder });
			}
			float taken = ModerTravel.Road(new PowerTimeline(users), 0f, road, 10f);
			Assert.Equal(foot / ModerTravel.FootBoost + sea / ModerTravel.SeaBoost + TravelTime.PortalSeconds, taken, 2);
			Assert.Equal(road.TotalSeconds(10f), ModerTravel.Road(new PowerTimeline(new List<PowerTimeline.User>()), 0f, road, 10f), 3);
		}

		/// <summary>
		/// Checks that a trip's stage takes its pace's share of the road's time, the group gets along it as fast, and
		/// the pace is kept when the trip is written and when the rest of it is made
		/// </summary>
		[Fact]
		public void TripGoesAtItsStagesPace()
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(100f, 0f, 0f), TravelLeg.Foot);
			TravelJourney journey = new TravelJourney { BoatSpeed = 10f };
			journey.AddRoad(road, false, false, 0.5f);
			float plain = 100f / TravelTime.Speed;
			Assert.Equal(plain / 2f, journey.TotalSeconds(), 3);
			Assert.Equal(50f, journey.At(plain / 4f, Vector3.zero).Position.x, 2);
			TravelJourney read = TravelJourney.Decode(journey.Encode());
			Assert.Equal(0.5f, read.Stages[0].Pace, 3);
			Assert.Equal(0.5f, journey.From(1f).Stages[0].Pace, 3);
		}

		/// <summary>
		/// Checks that the Elder's power heals a viking faster through a quest, the extra while it's harmed noted to
		/// count against the harm
		/// </summary>
		[Fact]
		public void ElderHealsFasterAndCountsAgainstTheHarm()
		{
			QuestMeals meals = QuestSimTests.FullSet(200f);
			// Both heal 6 a tick, the one under the power 30% more, through 100 s of harm with no time after to heal back
			float plain = QuestSim.Health(meals, 1000f, 120f, 0f, 100f, 100f, 0, 0f, 0f, null, 1.3f, out int _, out float _, out float none);
			List<KeyValuePair<float, float>> elder = new List<KeyValuePair<float, float>> { new KeyValuePair<float, float>(0f, 100f) };
			float faster = QuestSim.Health(meals, 1000f, 120f, 0f, 100f, 100f, 0, 0f, 0f, elder, 1.3f, out int _, out float _, out float boosted);
			Assert.Equal(0f, none);
			Assert.Equal(18f, boosted, 2);
			Assert.Equal(plain + 18f, faster, 2);
		}
	}
}
