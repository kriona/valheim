using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a harbor's boat fetching someone out of the water - its way between the pillars (see HarborRoute), how it
	/// moves along it (see BoatRules.HarborStep) - which way out of the water a swimmer picks (see HarborWayOut), and where
	/// one jumps in to swim across (see HarborCrossing)
	/// </summary>
	public class HarborRouteTests
	{
		private const float Step = 1.5f;
		private const int Most = 3000;

		/// <summary>
		/// Checks that every point along a way has room, an eighth of a meter apart
		/// </summary>
		/// <param name="way">The way</param>
		/// <param name="clear">Checks whether the boat has room at a point</param>
		private static void AssertClear(List<Vector2> way, System.Func<Vector2, bool> clear)
		{
			for (int i = 1; i < way.Count; i++)
			{
				int steps = Mathf.CeilToInt(Vector2.Distance(way[i - 1], way[i]) * 8f);
				for (int j = 0; j <= steps; j++)
				{
					Assert.True(clear(Vector2.Lerp(way[i - 1], way[i], (float)j / steps)), "bumps into something on the way to " + way[i]);
				}
			}
		}

		[Fact]
		public void OpenWaterIsCrossedInOneLine()
		{
			List<Vector2> way = HarborRoute.Find(Vector2.zero, new Vector2(30f, 0f), 6f, Step, Most, (Vector2 at) => true);
			Assert.Equal(2, way.Count);
			Assert.Equal(Vector2.zero, way[0]);
			Assert.InRange(Vector2.Distance(way[1], new Vector2(30f, 0f)), 0f, 6f);
		}

		[Fact]
		public void GoesAroundADeckInTheWay()
		{
			// A deck across the way, which the boat passes at its north end, with room to spare for checking finer than it does
			bool Clear(Vector2 at) => !(at.x > 10f && at.x < 14f && at.y < 12f && at.y > -60f);
			bool Loose(Vector2 at) => !(at.x > 10.8f && at.x < 13.2f && at.y < 11.2f && at.y > -60f);
			List<Vector2> way = HarborRoute.Find(Vector2.zero, new Vector2(24f, 0f), 2f, Step, Most, Clear);
			Assert.NotNull(way);
			Assert.Contains(way, (Vector2 at) => at.y >= 12f);
			AssertClear(way, Loose);
		}

		[Fact]
		public void HasNoWayToSomeoneShutIn()
		{
			bool Clear(Vector2 at) => Mathf.Abs(Vector2.Distance(at, new Vector2(30f, 0f)) - 10f) > 3f && at.magnitude < 60f;
			Assert.Null(HarborRoute.Find(Vector2.zero, new Vector2(30f, 0f), 4f, Step, Most, Clear));
		}

		[Fact]
		public void GivesUpAfterTheMostSquares()
		{
			Assert.Null(HarborRoute.Find(Vector2.zero, new Vector2(1000f, 0f), 4f, Step, 50, (Vector2 at) => true));
		}

		[Fact]
		public void LeavesABerthThatIsntClearItself()
		{
			bool Clear(Vector2 at) => at != Vector2.zero;
			Assert.NotNull(HarborRoute.Find(Vector2.zero, new Vector2(12f, 0f), 2f, Step, Most, Clear));
		}

		/// <summary>
		/// Moves a boat by HarborStep, a twentieth of a second at a time
		/// </summary>
		/// <param name="to">The point it goes to</param>
		/// <param name="facing">Which way it faces as it goes there, or zero</param>
		/// <param name="yaw">Which way it faces at first, in degrees, changed to how it ends up</param>
		/// <param name="at">Where it starts, changed to where it ends up</param>
		/// <returns>True when it got there within a minute</returns>
		private static bool Sail(Vector3 to, Vector3 facing, ref float yaw, ref Vector3 at)
		{
			for (int i = 0; i < 1200; i++)
			{
				Vector3 forward = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
				if (BoatRules.HarborStep(at, forward, to, facing, out Vector3 velocity, out float turn))
				{
					return(true);
				}
				Assert.InRange(velocity.magnitude, 0f, BoatRules.HarborSpeed + 0.001f);
				Assert.InRange(Mathf.Abs(turn), 0f, BoatRules.HarborTurnMost + 0.001f);
				at += velocity * 0.05f;
				yaw += turn * 0.05f;
			}
			return(false);
		}

		[Theory]
		[InlineData(0f)]
		[InlineData(90f)]
		[InlineData(179f)]
		[InlineData(-135f)]
		public void TurnsAndSailsToAPoint(float yaw)
		{
			Vector3 at = Vector3.zero;
			Assert.True(Sail(new Vector3(0f, 0f, 20f), Vector3.zero, ref yaw, ref at));
			Assert.InRange(at.x, -0.01f, 0.01f);
		}

		[Fact]
		public void IsWorkedIntoItsBerthFacingTheWayItLay()
		{
			Vector3 at = Vector3.zero;
			float yaw = 150f;
			Assert.True(Sail(new Vector3(2f, 0f, 1f), Vector3.forward, ref yaw, ref at));
			Assert.InRange(Vector3.Distance(at, new Vector3(2f, 0f, 1f)), 0f, BoatRules.HarborReach);
			Assert.InRange(Mathf.Abs(yaw), 0f, BoatRules.DockLineAngle + 0.01f);
		}

		[Fact]
		public void PicksTheNearestWayOutItsStaminaReaches()
		{
			HarborWayOut ladder = new HarborWayOut { Out = HarborWayOut.Kind.Ladder, Meters = 30f };
			HarborWayOut stairs = new HarborWayOut { Out = HarborWayOut.Kind.Ground, Meters = 12f };
			List<HarborWayOut> ways = new List<HarborWayOut> { ladder, stairs };
			Assert.Same(stairs, HarborWayOut.Pick(ways, 100f));
			Assert.Same(stairs, HarborWayOut.Pick(ways, 12f / BoatRules.SwimMargin + 0.1f));
			Assert.Null(HarborWayOut.Pick(ways, 12f));
			Assert.Null(HarborWayOut.Pick(new List<HarborWayOut>(), float.MaxValue));
		}

		/// <summary>
		/// Checks that a viking in the water, its feet 1.5 meters under it, can use every tall ladder hung from a building's
		/// deck, and none of those that stand on the deck
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <param name="hung">How many hang from its deck</param>
		/// <param name="standing">How many stand on it</param>
		[Theory]
		[InlineData("Gate", 2, 0)]
		[InlineData("Roost", 4, 4)]
		[InlineData("City_Dock", 11, 0)]
		[InlineData("Visitors_Dock", 6, 0)]
		[InlineData("Smithy", 2, 0)]
		public void ReachesTheLaddersFromTheWater(string name, int hung, int standing)
		{
			List<VillageBlueprints.Part> parts = HarborTryCommand.ReadParts(name);
			float top = HarborDeck.Find(parts).Top;
			List<float> ladders = parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "DvergrTownShipLadder").ConvertAll((VillageBlueprints.Part part) => part.Position.y - top);
			Assert.Equal(hung, ladders.FindAll((float over) => over < 0f).Count);
			Assert.Equal(standing, ladders.FindAll((float over) => over > 0f).Count);
			Assert.All(ladders, (float over) => Assert.Equal(over < 0f, HarborWayOut.InReach(HarborDeck.DeckAbove + over + 1.5f, 4.5f)));
		}

		[Fact]
		public void JumpsInAtTheEdgeFacingTheOtherSide()
		{
			// A deck 10 meters wide around the viking, the ladder it swims for 18 meters off its east side
			HarborEdge.JumpSpot east = new HarborEdge.JumpSpot { Stand = new Vector3(5f, 4f, 0f), Landing = new Vector3(6.5f, 0f, 0f) };
			HarborEdge.JumpSpot west = new HarborEdge.JumpSpot { Stand = new Vector3(-5f, 4f, 0f), Landing = new Vector3(-6.5f, 0f, 0f) };
			List<HarborEdge.JumpSpot> spots = new List<HarborEdge.JumpSpot> { west, east };
			HarborCrossing.Sort(spots, new Vector3(-4f, 4f, 0f), new List<Vector3> { new Vector3(23f, 1f, 0f) });
			Assert.Equal(east.Stand, spots[0].Stand);
			// With a ladder off the west side as well, it takes the one it's beside
			HarborCrossing.Sort(spots, new Vector3(-4f, 4f, 0f), new List<Vector3> { new Vector3(23f, 1f, 0f), new Vector3(-23f, 1f, 0f) });
			Assert.Equal(west.Stand, spots[0].Stand);
		}

		[Fact]
		public void WalksFartherForAShorterSwim()
		{
			Assert.True(HarborCrossing.Cost(15f, 18f) < HarborCrossing.Cost(1f, 30f));
			Assert.True(HarborCrossing.Cost(40f, 18f) > HarborCrossing.Cost(1f, 20f));
		}

		[Fact]
		public void NeverSwimsBackToABuildingItCameFrom()
		{
			Assert.True(HarborCrossing.IsStep(80f, 50f));
			Assert.False(HarborCrossing.IsStep(50f, 45f));
			Assert.False(HarborCrossing.IsStep(50f, 80f));
		}

		[Fact]
		public void JumpsOffADeckOnlyIntoDeeperWaterThanItWadesInto()
		{
			Assert.Equal(HarborEdge.WadeDepth, HarborEdge.DepthToJump(0.2f));
			Assert.True(HarborEdge.DepthToJump(HarborDeck.DeckAbove) > HarborEdge.WadeDepth);
		}

		[Fact]
		public void MeasuresAWayWithoutItsHeight()
		{
			List<Vector3> path = new List<Vector3> { new Vector3(3f, 5f, 0f), new Vector3(3f, -5f, 4f) };
			Assert.Equal(7f, HarborWayOut.Length(Vector3.zero, path), 3);
		}

		[Fact]
		public void LooksForStairsNearestFirst()
		{
			List<Vector2> offsets = HarborWayOut.Offsets(6f, 1.5f);
			Assert.Equal(Vector2.zero, offsets[0]);
			for (int i = 1; i < offsets.Count; i++)
			{
				Assert.InRange(offsets[i].magnitude, offsets[i - 1].magnitude - 0.001f, 6.001f);
			}
		}
	}
}
