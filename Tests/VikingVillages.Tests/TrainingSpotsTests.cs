using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for several vikings training side by side - which dummy stands where, which one a viking takes, and
	/// that no one training in the barracks is in another's line of fire
	/// </summary>
	public class TrainingSpotsTests
	{
		/// <summary>
		/// Two rooms of two dummies, laid out like the barracks' - the first two in one, the others in the other
		/// </summary>
		private static readonly List<Vector3> Rooms = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 3.4f), new Vector3(11f, 0f, 0f), new Vector3(11f, 0f, 3.4f) };

		/// <summary>
		/// Checks that each dummy is matched to its own spot, whatever their order, and a spot without one is left empty
		/// </summary>
		[Fact]
		public void MatchesDummiesToTheirSpots()
		{
			List<Vector3> dummies = new List<Vector3> { Rooms[3], Rooms[0], Rooms[1] };
			Assert.Equal(new[] { 1, 2, -1, 0 }, TrainingSpots.Match(Rooms, dummies, 4f));
			Assert.Equal(new[] { -1, -1, -1, -1 }, TrainingSpots.Match(Rooms, new List<Vector3>(), 4f));
			Assert.Empty(TrainingSpots.Match(new List<Vector3>(), dummies, 4f));
		}

		/// <summary>
		/// Checks that a dummy knocked nearer its neighbor's spot than its own still counts as standing at its own while
		/// the neighbor stands, and that one out of reach of every spot stands at none
		/// </summary>
		[Fact]
		public void MatchesAKnockedDummy()
		{
			List<Vector3> spots = new List<Vector3> { Rooms[0], Rooms[1] };
			Assert.Equal(new[] { 1, 0 }, TrainingSpots.Match(spots, new List<Vector3> { new Vector3(0f, 0f, 1.2f), Rooms[0] }, 4f));
			Assert.Equal(new[] { -1, -1 }, TrainingSpots.Match(spots, new List<Vector3> { new Vector3(0f, 0f, 9f) }, 4f));
		}

		/// <summary>
		/// Checks that vikings coming from the same way take the nearest dummy, then one in the empty room, then those
		/// left beside the others, and none once all four are taken
		/// </summary>
		[Fact]
		public void SpreadsOverTheRoomsFirst()
		{
			Vector3 from = new Vector3(-2f, 0f, -1f);
			List<Vector3> taken = new List<Vector3>();
			List<int> picks = new List<int>();
			for (int i = 0; i < 4; i++)
			{
				int pick = TrainingSpots.Pick(Rooms, taken, from);
				picks.Add(pick);
				taken.Add(Rooms[pick]);
			}
			Assert.Equal(new[] { 0, 2, 1, 3 }, picks);
			Assert.Equal(-1, TrainingSpots.Pick(Rooms, taken, from));
		}

		/// <summary>
		/// Checks that a village's only dummy is taken by one viking at a time
		/// </summary>
		[Fact]
		public void OneDummyTakesOneViking()
		{
			List<Vector3> only = new List<Vector3> { Rooms[0] };
			Assert.Equal(0, TrainingSpots.Pick(only, new List<Vector3>(), new Vector3(30f, 0f, 0f)));
			Assert.Equal(-1, TrainingSpots.Pick(only, new List<Vector3> { Rooms[0] }, Vector3.zero));
			Assert.Equal(-1, TrainingSpots.Pick(new List<Vector3>(), new List<Vector3>(), Vector3.zero));
		}

		/// <summary>
		/// Checks that someone between an archer and its dummy is in the way, but not someone beside the line, behind the
		/// archer or on the floor above
		/// </summary>
		[Fact]
		public void HoldsFireForSomeoneInTheWay()
		{
			Vector3 archer = new Vector3(0f, 4f, 8f);
			Vector3 dummy = new Vector3(0f, 4f, 0f);
			Assert.True(TrainingSpots.InTheWay(archer, dummy, new Vector3(0.5f, 4f, 4f)));
			Assert.False(TrainingSpots.InTheWay(archer, dummy, new Vector3(1.5f, 4f, 4f)));
			Assert.False(TrainingSpots.InTheWay(archer, dummy, new Vector3(0f, 4f, 9.5f)));
			Assert.False(TrainingSpots.InTheWay(archer, dummy, new Vector3(0f, 8f, 4f)));
		}

		/// <summary>
		/// Checks that with a viking at each of the barracks' four dummies, hand to hand or with a bow, no one is in
		/// another's line of fire, even an archer knocked a meter to either side, and those fighting hand to hand stand
		/// 3 meters or more apart
		/// </summary>
		[Fact]
		public void BarracksLanesKeepClear()
		{
			VillageBlueprints.Design barracks = CityLayoutTests.Design("Barracks");
			CityPlan plan = new CityPlan();
			plan.AddDesign(barracks, Vector2.zero, 0f, 0f, 0, null);
			Assert.Equal(4, plan.DummySpots.Count);
			foreach (CityPlan.Mark own in plan.DummySpots)
			{
				Vector3 facing = CityPlan.Yaw(own.Yaw) * Vector3.forward;
				Vector3 side = new Vector3(facing.z, 0f, -facing.x);
				foreach (CityPlan.Mark other in plan.DummySpots)
				{
					if (other.Position == own.Position)
					{
						continue;
					}
					Vector3 otherFacing = CityPlan.Yaw(other.Yaw) * Vector3.forward;
					Vector3 fighter = other.Position + otherFacing * VillageLife.TrainStand;
					Vector3 bowman = other.Position + otherFacing * VillageLife.TrainBowStand;
					Assert.True(Vector3.Distance(own.Position + facing * VillageLife.TrainStand, fighter) >= 3f);
					foreach (float knocked in new[] { -1f, 0f, 1f })
					{
						Vector3 archer = own.Position + facing * VillageLife.TrainBowStand + side * knocked;
						Assert.False(TrainingSpots.InTheWay(archer, own.Position, fighter), "the viking at " + fighter + " is in the way of the archer at " + archer);
						Assert.False(TrainingSpots.InTheWay(archer, own.Position, bowman), "the archer at " + bowman + " is in the way of the archer at " + archer);
					}
				}
			}
		}
	}
}
