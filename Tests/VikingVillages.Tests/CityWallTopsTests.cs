using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a city's Watch keep watch up on the walls and where (see CityWatch.TopPointsFor), the probes
	/// that find the walkway around a spot (see CityWallTops), and why one found none and how soon it looks again (see
	/// CityWallTops.JudgeMiss and VillageLife.StintFor), and how often one at its post keeps the navmesh under it (see
	/// VillageLife.NavmeshKeepDue)
	/// </summary>
	public class CityWallTopsTests
	{
		/// <summary>
		/// Checks that the towers' lookouts, the second of each gate's two and the walls' patrol go up top, while the
		/// first of each gate's and the streets' patrol stay on the ground
		/// </summary>
		[Fact]
		public void PicksWhoGoesUpTop()
		{
			Assert.True(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Tower, 2)));
			Assert.True(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Walls, 0)));
			Assert.True(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Gate, 1)));
			Assert.False(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Gate, 2)));
			Assert.False(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Streets, 1)));
		}

		/// <summary>
		/// Checks that everyone up top leaves their post at night for a clear shot but a gate's while the guard below is
		/// away, a gate's staying nearer than a tower's, and nobody on the ground does
		/// </summary>
		[Fact]
		public void PicksWhoMovesForAShotAtNight()
		{
			CityWatch.Role tower = new CityWatch.Role(CityWatch.Kind.Tower, 2);
			CityWatch.Role walls = new CityWatch.Role(CityWatch.Kind.Walls, 0);
			CityWatch.Role gate = new CityWatch.Role(CityWatch.Kind.Gate, 1);
			Assert.True(CityWatch.MovesForShot(tower, false));
			Assert.True(CityWatch.MovesForShot(walls, false));
			Assert.True(CityWatch.MovesForShot(gate, false));
			Assert.False(CityWatch.MovesForShot(gate, true));
			Assert.False(CityWatch.MovesForShot(new CityWatch.Role(CityWatch.Kind.Gate, 2), false));
			Assert.False(CityWatch.MovesForShot(new CityWatch.Role(CityWatch.Kind.Streets, 1), false));
			Assert.True(CityWatch.RoamFor(gate) < CityWatch.RoamFor(tower));
			Assert.Equal(float.PositiveInfinity, CityWatch.RoamFor(walls));
		}

		/// <summary>
		/// Checks that a tower's lookout stands at its corner of the walls, a gate's on the walls' line by its gate, and
		/// the walls' patrol goes from corner to corner, while those on the ground have no spot up top
		/// </summary>
		[Fact]
		public void PutsThemOnTheWalls()
		{
			CityPlan plan = CityPlanTests.Make(1);
			CityLayout.Box line = plan.Walls.Line;
			List<Vector2> tower = CityWatch.TopPointsFor(plan, new CityWatch.Role(CityWatch.Kind.Tower, 0));
			Assert.Single(tower);
			Assert.Equal(line.Min, tower[0]);
			List<Vector2> gate = CityWatch.TopPointsFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 1));
			Assert.Single(gate);
			Assert.True(Vector2.Distance(gate[0], plan.Walls.Gates[0]) < 3f);
			Assert.Equal(0f, CityPlan.DistanceOutside(line, gate[0]), 3);
			List<Vector2> round = CityWatch.TopPointsFor(plan, new CityWatch.Role(CityWatch.Kind.Walls, 1));
			Assert.Equal(4, round.Count);
			Assert.Contains(line.Max, round);
			Assert.Empty(CityWatch.TopPointsFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 0)));
		}

		/// <summary>
		/// Checks that a tower's lookout keeps watch in the tower at its corner and a gate's in its gate, while the
		/// patrols have no piece of the walls of their own
		/// </summary>
		[Fact]
		public void FindsEachLookoutsTowerAndGate()
		{
			CityPlan plan = CityPlanTests.Make(1);
			HashSet<int> towers = new HashSet<int>();
			for (int index = 0; index < 4; index++)
			{
				int tower = CityWatch.PieceFor(plan, new CityWatch.Role(CityWatch.Kind.Tower, index));
				Assert.Equal(CityWalls.Kind.Tower, plan.Walls.Pieces[tower].Kind);
				towers.Add(tower);
			}
			Assert.Equal(4, towers.Count);
			int gate = CityWatch.PieceFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 0));
			Assert.Equal(CityWalls.Kind.Gate, plan.Walls.Pieces[gate].Kind);
			Assert.Equal(gate, CityWatch.PieceFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 1)));
			Assert.NotEqual(gate, CityWatch.PieceFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 2)));
			Assert.Equal(-1, CityWatch.PieceFor(plan, new CityWatch.Role(CityWatch.Kind.Walls, 0)));
			Assert.Equal(-1, CityWatch.PieceFor(plan, new CityWatch.Role(CityWatch.Kind.Streets, 1)));
			Assert.Equal(-1, CityWatch.PieceFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, plan.Walls.Gates.Length * 2)));
		}

		/// <summary>
		/// Checks that a gate's guard by it stands idle only at the spots its gate marks on the ground, and the guard up
		/// on it only at those up top, while a spot another piece of the walls marks is neither's
		/// </summary>
		[Fact]
		public void SplitsAGatesIdleSpotsByHeight()
		{
			CityPlan plan = CityPlanTests.Make(1);
			plan.IdleSpots.Clear();
			int gate = CityWatch.PieceFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 0));
			CityPlan.Mark ground = new CityPlan.Mark { Position = new Vector3(1f, 0f, 2f), Building = -1, Wall = gate };
			CityPlan.Mark top = new CityPlan.Mark { Position = new Vector3(1f, CityWallTops.WalkwayRise, 2f), Building = -1, Wall = gate };
			CityPlan.Mark elsewhere = new CityPlan.Mark { Position = new Vector3(5f, 0f, 2f), Building = -1, Wall = gate + 1 };
			plan.IdleSpots.Add(ground);
			plan.IdleSpots.Add(top);
			plan.IdleSpots.Add(elsewhere);
			CityPlan.Mark below = Assert.Single(CityWatch.IdleMarksFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 0)));
			Assert.Equal(ground.Position, below.Position);
			CityPlan.Mark above = Assert.Single(CityWatch.IdleMarksFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 1)));
			Assert.Equal(top.Position, above.Position);
			Assert.Empty(CityWatch.IdleMarksFor(plan, new CityWatch.Role(CityWatch.Kind.Walls, 0)));
		}

		/// <summary>
		/// Checks that a spot to stand idle at is free only with no other viking's spot, nor one to avoid, within the
		/// clearance across it, whatever the height, and that a kept spot is found again among them
		/// </summary>
		[Fact]
		public void PicksFreeIdleSpots()
		{
			List<CityMarks.Spot> spots = new List<CityMarks.Spot>
			{
				new CityMarks.Spot { Position = new Vector3(0f, 0f, 0f) },
				new CityMarks.Spot { Position = new Vector3(3f, 0f, 0f) },
				new CityMarks.Spot { Position = new Vector3(6f, 0f, 0f) }
			};
			List<CityMarks.Spot> free = CityMarks.Free(spots, new List<Vector3> { new Vector3(0.5f, 2f, 0f) }, new List<Vector3> { new Vector3(6f, 0f, 1f) }, 1.25f);
			CityMarks.Spot only = Assert.Single(free);
			Assert.Equal(new Vector3(3f, 0f, 0f), only.Position);
			Assert.Equal(1, CityMarks.IndexOf(spots, new Vector3(3.05f, 0f, 0f)));
			Assert.Equal(-1, CityMarks.IndexOf(spots, new Vector3(3.5f, 0f, 0f)));
		}

		/// <summary>
		/// Checks that the spots a viking can move on to leave out the one it keeps, even a little off its mark, but not
		/// one on the floor above it
		/// </summary>
		[Fact]
		public void FindsIdleSpotsElsewhere()
		{
			List<CityMarks.Spot> spots = new List<CityMarks.Spot>
			{
				new CityMarks.Spot { Position = new Vector3(0f, 0f, 0f) },
				new CityMarks.Spot { Position = new Vector3(0f, 4f, 0f) },
				new CityMarks.Spot { Position = new Vector3(3f, 0f, 0f) }
			};
			List<CityMarks.Spot> elsewhere = CityMarks.Elsewhere(spots, new Vector3(0.4f, 0f, 0f), 1.25f);
			Assert.Equal(2, elsewhere.Count);
			Assert.Equal(new Vector3(0f, 4f, 0f), elsewhere[0].Position);
			Assert.Equal(new Vector3(3f, 0f, 0f), elsewhere[1].Position);
		}

		/// <summary>
		/// Checks that a viking sits on a seat within 1.5 meters of its spot, but not on one farther off or on another
		/// floor
		/// </summary>
		/// <param name="across">How far the seat is from the spot, seen from above</param>
		/// <param name="up">How far it is above the spot</param>
		/// <param name="expected">Whether it's near enough</param>
		[Theory]
		[InlineData(0f, 0f, true)]
		[InlineData(1.4f, 0.1f, true)]
		[InlineData(1.4f, -0.5f, true)]
		[InlineData(1.6f, 0f, false)]
		[InlineData(0.5f, 3f, false)]
		[InlineData(0.5f, -3f, false)]
		public void FindsSeatsNearAnIdleSpot(float across, float up, bool expected)
		{
			Vector3 spot = new Vector3(10f, 2f, -4f);
			Assert.Equal(expected, CityMarks.SeatNear(spot, spot + new Vector3(0f, up, across)));
		}

		/// <summary>
		/// Checks that a viking moves on from its spot only once it has kept it long enough and has another to go to
		/// </summary>
		/// <param name="elsewhere">How many other spots it can take</param>
		/// <param name="now">The time now, with its spot kept until 100</param>
		/// <param name="expected">Whether it moves on</param>
		[Theory]
		[InlineData(1, 99f, false)]
		[InlineData(1, 100f, true)]
		[InlineData(3, 500f, true)]
		[InlineData(0, 500f, false)]
		public void MovesOnFromAnIdleSpot(int elsewhere, float now, bool expected)
		{
			Assert.Equal(expected, CityMarks.MovesOn(elsewhere, 100f, now));
		}

		/// <summary>
		/// Checks that a tower-top post jutting out past the walls stays in a Watch Viking's range, and the moat doesn't
		/// </summary>
		[Fact]
		public void KeepsTowerTopsInRange()
		{
			CityPlan plan = CityPlanTests.Make(1);
			Vector2 corner = plan.Walls.Line.Max;
			Assert.True(CityRange.Allows(plan, CityRange.Range.City, corner + new Vector2(3f, 3f)));
			Assert.False(CityRange.Allows(plan, CityRange.Range.City, corner + Vector2.one * (plan.MoatFrom + 1f)));
		}

		/// <summary>
		/// Checks that the walkway is looked for at the spot first, then in rings around it
		/// </summary>
		[Fact]
		public void ProbesOutward()
		{
			List<Vector2> probes = CityWallTops.Probes();
			Assert.Equal(17, probes.Count);
			Assert.Equal(Vector2.zero, probes[0]);
			Assert.Equal(1.5f, probes[1].magnitude, 3);
			Assert.Equal(3f, probes[16].magnitude, 3);
		}

		/// <summary>
		/// Checks that a spot up top is taken only at the walkway's height - the walkway and just above the probe's own
		/// height, but not part way up a tower's stepladders, under the walkway's floor or on the ground, though those up the
		/// stepladders still count as up on the walls
		/// </summary>
		/// <param name="height">The spot's height</param>
		/// <param name="expected">Whether it's at the walkway's height</param>
		[Theory]
		[InlineData(49.6f, true)]
		[InlineData(49.15f, true)]
		[InlineData(48.68f, false)]
		[InlineData(48.6f, false)]
		[InlineData(48.52f, false)]
		[InlineData(44.6f, false)]
		public void KeepsSpotsUpTopAtTheWalkwaysHeight(float height, bool expected)
		{
			const float level = 44.6f;
			Assert.Equal(expected, CityWallTops.AtWalkwayHeight(height, level));
			Assert.True(CityWallTops.IsUpTop(48.52f, level));
		}

		/// <summary>
		/// Checks that navmesh tiles are numbered the way the game's are, each centered on a multiple of their size, below
		/// zero too
		/// </summary>
		[Fact]
		public void NumbersTiles()
		{
			Assert.Equal(new Vector2Int(107, -13), CityWallTops.TileOf(new Vector3(3417.2f, 40f, -420.5f), 32f));
			Assert.Equal(new Vector2Int(0, 0), CityWallTops.TileOf(new Vector3(15.9f, 0f, -16f), 32f));
			Assert.Equal(new Vector2Int(1, -1), CityWallTops.TileOf(new Vector3(16f, 0f, -16.1f), 32f));
		}

		/// <summary>
		/// Checks how far a point lies from its tile's nearest edge - none on an edge, half a tile at its middle, and the
		/// nearer of the two axes, below zero too
		/// </summary>
		[Fact]
		public void MeasuresTileEdges()
		{
			Assert.Equal(0f, CityWallTops.TileEdgeDistance(new Vector3(3280f, 40f, -420f), 32f), 3);
			Assert.Equal(16f, CityWallTops.TileEdgeDistance(new Vector3(0f, 0f, 0f), 32f), 3);
			Assert.Equal(0.5f, CityWallTops.TileEdgeDistance(new Vector3(3300f, 40f, -431.5f), 32f), 3);
			Assert.Equal(1.2f, CityWallTops.TileEdgeDistance(new Vector3(-17.2f, 0f, 5f), 32f), 3);
		}

		/// <summary>
		/// Checks why a way up is said to be missing - none found first, then a whole path within reach, roofs cutting it,
		/// another area it leaves out cutting it, and a patch ending at a tile edge or elsewhere
		/// </summary>
		[Fact]
		public void NamesWhyThereIsNoWayUp()
		{
			Assert.Equal("no path", CityWallTops.WhyNoWayUp(false, true, true, true, 0f));
			Assert.Equal("a whole path, every corner within reach", CityWallTops.WhyNoWayUp(true, true, true, true, 0f));
			Assert.Equal("partial, roofs cut it", CityWallTops.WhyNoWayUp(true, false, true, true, 0f));
			Assert.Equal("partial, an area it leaves out cuts it", CityWallTops.WhyNoWayUp(true, false, false, true, 3f));
			Assert.Equal("partial, the spot's patch ends at a tile edge", CityWallTops.WhyNoWayUp(true, false, false, false, CityWallTops.TileEdgeReach));
			Assert.Equal("partial, the spot's patch ends elsewhere", CityWallTops.WhyNoWayUp(true, false, false, false, 3f));
		}

		/// <summary>
		/// Checks that the mod's navmesh areas are named by what they hold, and any other by its number
		/// </summary>
		[Fact]
		public void NamesAreas()
		{
			Assert.Equal("fire", CityWallTops.AreaName(NavmeshRoofs.FireArea));
			Assert.Equal("roof", CityWallTops.AreaName(NavmeshRoofs.RoofArea));
			Assert.Equal("moat", CityWallTops.AreaName(CityMoat.MoatArea));
			Assert.Equal("harbor water", CityWallTops.AreaName(HarborEdge.WaterArea));
			Assert.Equal("stakes", CityWallTops.AreaName(StakeSafety.StakeArea));
			Assert.Equal("area 2", CityWallTops.AreaName(2));
		}

		/// <summary>
		/// Checks that the first area a point is in that a viking's paths leave out is found, lowest first, and none when
		/// it's only in areas they walk
		/// </summary>
		[Fact]
		public void FindsTheAreaLeftOut()
		{
			int walked = ~((1 << NavmeshRoofs.FireArea) | (1 << CityMoat.MoatArea));
			Assert.Equal(NavmeshRoofs.FireArea, CityWallTops.LeftOutArea(1 << NavmeshRoofs.FireArea, walked));
			Assert.Equal(NavmeshRoofs.FireArea, CityWallTops.LeftOutArea((1 << NavmeshRoofs.FireArea) | (1 << CityMoat.MoatArea), walked));
			Assert.Equal(-1, CityWallTops.LeftOutArea(1, walked));
			Assert.Equal(-1, CityWallTops.LeftOutArea(0, walked));
		}

		/// <summary>
		/// Checks that a Watch viking's climbing path is searched again once it's a second old or the spot has moved a
		/// meter, and kept otherwise
		/// </summary>
		[Fact]
		public void KeepsClimbPathsBriefly()
		{
			Vector3 spot = new Vector3(10f, 45f, 20f);
			Assert.True(VillageLife.ClimbPathFresh(5f, spot, 5.9f, spot + new Vector3(0.5f, 0f, 0f)));
			Assert.False(VillageLife.ClimbPathFresh(5f, spot, 6f, spot));
			Assert.False(VillageLife.ClimbPathFresh(5f, spot, 5.1f, spot + new Vector3(0f, 1f, 0f)));
		}

		/// <summary>
		/// Checks that a Watch viking climbs toward the first corner of its path it isn't within reach of, seen from
		/// above, and finds none when it stands within reach of them all
		/// </summary>
		[Fact]
		public void PicksTheFirstCornerPastReach()
		{
			Vector3 from = new Vector3(0f, 40f, 0f);
			List<Vector3> corners = new List<Vector3> { new Vector3(0.1f, 40f, 0f), new Vector3(0f, 45f, 0.3f), new Vector3(0f, 41f, 2f), new Vector3(0f, 45f, 9f) };
			Assert.Equal(2, VillageLife.FirstCornerPast(corners, from, 0.5f));
			Assert.Equal(-1, VillageLife.FirstCornerPast(corners.GetRange(0, 2), from, 0.5f));
			Assert.Equal(-1, VillageLife.FirstCornerPast(new List<Vector3>(), from, 0.5f));
		}

		/// <summary>
		/// Checks that the walkway is looked for out to the farthest probe and the reach past it
		/// </summary>
		[Fact]
		public void LooksOutToTheLastRing()
		{
			float farthest = 0f;
			foreach (Vector2 probe in CityWallTops.Probes())
			{
				farthest = Mathf.Max(farthest, probe.magnitude);
			}
			Assert.Equal(farthest + 1f, CityWallTops.LookReach, 4);
		}

		/// <summary>
		/// Checks that a Watch viking that found no spot up top while the navmesh there isn't built yet or hasn't caught
		/// up with the walls looks again within seconds, and one that otherwise keeps a whole stint
		/// </summary>
		[Fact]
		public void LooksAgainSoonWhenTheNavmeshIsNotBuilt()
		{
			Assert.Equal(5f, VillageLife.StintFor(true));
			Assert.Equal(60f, VillageLife.StintFor(false));
		}

		/// <summary>
		/// Checks that a Watch viking standing at its post marks the navmesh under it as in use as soon as it stands
		/// there, and again every NavmeshKeep seconds, well within the 30 seconds after which the game drops a tile
		/// nothing has used
		/// </summary>
		[Fact]
		public void KeepsTheNavmeshUnderAPostInUse()
		{
			Assert.True(VillageLife.NavmeshKeepDue(-1f, 100f));
			Assert.False(VillageLife.NavmeshKeepDue(100f, 100f + VillageLife.NavmeshKeep - 0.1f));
			Assert.True(VillageLife.NavmeshKeepDue(100f, 100f + VillageLife.NavmeshKeep));
			Assert.True(VillageLife.NavmeshKeep < 30f);
		}

		/// <summary>
		/// Checks that a point outside the ring road's outer edge, on the walls, their stairs or a tower jutting out past
		/// them, is on the walls' strip, while one over the city inside it, like a house's upstairs, isn't
		/// </summary>
		/// <param name="x">The point's x, in the city's coordinates</param>
		/// <param name="z">The point's z, in the city's coordinates</param>
		/// <param name="expected">Whether it's on the walls' strip</param>
		[Theory]
		[InlineData(47f, 0f, true)]
		[InlineData(0f, -48f, true)]
		[InlineData(53f, 53f, true)]
		[InlineData(44.9f, 10f, false)]
		[InlineData(-30f, 12f, false)]
		[InlineData(0f, 0f, false)]
		public void TellsTheWallsFromUpstairsInTheCity(float x, float z, bool expected)
		{
			CityWalls.Plan walls = new CityWalls.Plan
			{
				Line = CityLayout.Box.Of(new Vector2(-50f, -50f), new Vector2(50f, 50f)),
				RingOuter = CityLayout.Box.Of(new Vector2(-45f, -45f), new Vector2(45f, 45f))
			};
			Assert.Equal(expected, CityWallTops.OnWallStrip(new Vector2(x, z), walls));
		}

		/// <summary>
		/// Checks that a miss up top only stands once every navmesh tile there has been built since the first look found
		/// none, with the zone there settled - a tile never built, the first look, a tile last built before it, as one
		/// built while the walls there were unloaded, or a zone still settling all keep looking
		/// </summary>
		/// <param name="neverBuilt">Whether a tile there was never built</param>
		/// <param name="firstLook">Whether it's the first look there to find none</param>
		/// <param name="builtSince">Whether every tile there has been built since the first look</param>
		/// <param name="settled">Whether the zone there has settled</param>
		/// <param name="expected">The judgment</param>
		[Theory]
		[InlineData(true, false, true, true, CityWallTops.Miss.NotBuilt)]
		[InlineData(true, true, false, false, CityWallTops.Miss.NotBuilt)]
		[InlineData(false, true, false, true, CityWallTops.Miss.NotCaughtUp)]
		[InlineData(false, true, true, true, CityWallTops.Miss.NotCaughtUp)]
		[InlineData(false, false, false, true, CityWallTops.Miss.NotCaughtUp)]
		[InlineData(false, false, true, false, CityWallTops.Miss.NotCaughtUp)]
		[InlineData(false, false, true, true, CityWallTops.Miss.Stands)]
		public void MissStandsOnlyOnceTheNavmeshIsBuiltAgain(bool neverBuilt, bool firstLook, bool builtSince, bool settled, object expected)
		{
			Assert.Equal((CityWallTops.Miss)expected, CityWallTops.JudgeMiss(neverBuilt, firstLook, builtSince, settled));
		}

		/// <summary>
		/// Checks that each reason a miss up top is counted under has a name of its own
		/// </summary>
		[Fact]
		public void NamesEachMiss()
		{
			HashSet<string> names = new HashSet<string>
			{
				CityWallTops.MissName(CityWallTops.Miss.NotBuilt),
				CityWallTops.MissName(CityWallTops.Miss.NotCaughtUp),
				CityWallTops.MissName(CityWallTops.Miss.Stands)
			};
			Assert.Equal(3, names.Count);
		}

		/// <summary>
		/// Checks that a viking walks to a spot without the city's roads only when both it and the spot are up on the
		/// walls, 3 meters or more above the city's ground - so one going down off the walls, or up to them from the
		/// ground, still takes the roads
		/// </summary>
		/// <param name="from">How far above the ground the viking stands, in meters</param>
		/// <param name="to">How far above the ground the spot is, in meters</param>
		/// <param name="expected">Whether it walks there without the roads</param>
		[Theory]
		[InlineData(5.1f, 5.1f, true)]
		[InlineData(3f, 5.1f, true)]
		[InlineData(2.9f, 5.1f, false)]
		[InlineData(5.1f, 0f, false)]
		[InlineData(0f, 5.1f, false)]
		[InlineData(0f, 0f, false)]
		public void SkipsTheRoadsOnlyAlongTheWallTops(float from, float to, bool expected)
		{
			const float level = 37.2f;
			Assert.Equal(expected, VillageLife.AlongWallTops(level + from, level + to, level));
		}
	}
}
