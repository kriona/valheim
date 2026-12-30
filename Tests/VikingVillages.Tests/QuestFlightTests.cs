using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests timing a quest flown on valkyries, and when its vikings fly rather than go by road
	/// </summary>
	public class QuestFlightTests
	{
		private static readonly Vector3 Home = new Vector3(1000f, 34f, -500f);

		/// <summary>
		/// Plans a flight from Home to places on the way east
		/// </summary>
		/// <param name="east">How far east of Home each is, in meters</param>
		/// <returns>The flight</returns>
		private static QuestFlight.Trip PlanEast(params float[] east)
		{
			return(QuestFlight.Plan(Home, new List<float>(east).ConvertAll((float far) => Home + new Vector3(far, 90f, 0f)), null));
		}

		/// <summary>
		/// Checks that they fly one line to the nearest place and back, three times as fast as on foot, with height left
		/// out as on any road
		/// </summary>
		[Fact]
		public void FliesToTheNearestPlaceAndBack()
		{
			QuestFlight.Trip trip = PlanEast(2400f, 900f, 1500f);
			Assert.Equal(Home + new Vector3(900f, 90f, 0f), trip.Target);
			Assert.Equal(60f, trip.ThereSeconds, 3);
			Assert.Equal(60f, trip.BackSeconds, 3);
			Assert.Equal(TravelTime.Seconds(900f) / 3f, trip.ThereSeconds, 3);
			Assert.Equal(TravelLeg.Flight, trip.There.LegTo(1));
			Assert.Equal(Home, trip.Back.Points[1]);
			Assert.Null(QuestFlight.Plan(Home, new List<Vector3>(), null));
		}

		/// <summary>
		/// Checks that a quest going on to a second place flies there from the first and home from there, by whichever is
		/// the shortest way round
		/// </summary>
		[Fact]
		public void GoesOnToASecondPlace()
		{
			Vector3 first = Home + new Vector3(600f, 0f, 0f);
			List<Vector3> after = new List<Vector3> { first + new Vector3(300f, 0f, 0f), Home + new Vector3(300f, 0f, 0f) };
			QuestFlight.Trip trip = QuestFlight.Plan(Home, new List<Vector3> { first }, (Vector3 spot) => after);
			Assert.Equal(first, trip.Target);
			Assert.Equal(3, trip.There.Count);
			Assert.Equal(60f, trip.ThereSeconds, 3);
			Assert.Equal(20f, trip.BackSeconds, 3);
		}

		/// <summary>
		/// Checks that they all fly or none do, and only when it's sooner than the road, setting out included
		/// </summary>
		/// <param name="far">How far the place is, in meters</param>
		/// <param name="vikings">How many vikings go</param>
		/// <param name="valkyries">How many valkyries are home</param>
		/// <param name="road">How long the road takes each way, in seconds</param>
		/// <param name="sails">Whether the road sets out by sea</param>
		/// <param name="flies">Whether they fly</param>
		[Theory]
		[InlineData(900f, 4, 4, 180f, false, true)]
		[InlineData(900f, 1, 2, 180f, false, true)]
		[InlineData(900f, 4, 3, 180f, false, false)]
		[InlineData(900f, 5, 4, 180f, false, false)]
		[InlineData(900f, 2, 0, 180f, false, false)]
		[InlineData(900f, 2, 4, 90f, false, false)]
		[InlineData(900f, 2, 4, 91f, false, true)]
		[InlineData(900f, 2, 4, 50f, true, true)]
		[InlineData(900f, 2, 4, 5f, false, false)]
		[InlineData(150f, 2, 4, 30f, false, false)]
		public void FliesWhenItsSoonerAndAllCan(float far, int vikings, int valkyries, float road, bool sails, bool flies)
		{
			Assert.Equal(flies, QuestFlight.Flies(PlanEast(far), vikings, valkyries, road, road, sails, ResourceBook.Plains));
			Assert.False(QuestFlight.Flies(null, vikings, valkyries, road, road, sails, ResourceBook.Plains));
		}

		/// <summary>
		/// Checks that a quest in the Mistlands, like a mine raid, never flies however long its road is, on foot or by sea,
		/// while a trip up a rock spire always does
		/// </summary>
		/// <param name="sails">Whether the road sets out by sea</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void LeavesTheMistlandsToTheRoad(bool sails)
		{
			Assert.True(QuestFlight.Flies(PlanEast(3000f), 4, 4, 900f, 900f, sails, ResourceBook.Swamp));
			Assert.False(QuestFlight.Flies(PlanEast(3000f), 4, 4, 900f, 900f, sails, ResourceBook.Mistlands));
			Assert.True(QuestFlight.OnlyFlies(QuestKind.FetchHook));
		}

		/// <summary>
		/// Checks which quests can be flown, by what they bring back
		/// </summary>
		[Fact]
		public void LeavesHeavyLoadsToTheRoad()
		{
			Assert.True(QuestFlight.CanFly(QuestKind.Hunt, true));
			Assert.True(QuestFlight.CanFly(QuestKind.Forage, true));
			Assert.True(QuestFlight.CanFly(QuestKind.BuySpice, true));
			Assert.False(QuestFlight.CanFly(QuestKind.ChopTrees, true));
			Assert.False(QuestFlight.CanFly(QuestKind.MineStone, true));
			Assert.False(QuestFlight.CanFly(QuestKind.HuntSerpents, true));
			Assert.False(QuestFlight.CanFly(QuestKind.RaidCrypts, false));
		}

		/// <summary>
		/// Checks that the sim keeps a party flying as it does one on foot - partway along by the time that's passed,
		/// with none of it spent on foot, and the same once written and read
		/// </summary>
		[Fact]
		public void TheSimFliesThemAlong()
		{
			QuestFlight.Trip trip = PlanEast(1500f);
			TravelJourney journey = new TravelJourney { BoatSpeed = 6f };
			journey.Stages.Add(new TravelJourney.Stage { Road = TravelRoad.Decode(trip.There.Encode()), Pace = 1f });
			TravelJourney.Place place = journey.At(40f, Vector3.zero);
			Assert.Equal(TravelLeg.Flight, place.Leg);
			Assert.Equal(Home.x + 600f, place.Position.x, 1);
			journey.FootLegs(0, (Vector3 middle, float seconds) => Assert.Fail("No leg is on foot"));
			Assert.Equal("air", TravelPlanner.DescribeRoad(trip.There));
			Assert.Equal("on a valkyrie", VillageArrivals.Leg(TravelLeg.Flight));
		}
	}
}
