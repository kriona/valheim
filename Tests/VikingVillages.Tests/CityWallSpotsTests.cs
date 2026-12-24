using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the spots archers shoot from up on a city's walls, and how they move between them (see CityWallSpots)
	/// </summary>
	public class CityWallSpotsTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with gates in the middle of its north and east sides,
		/// and the index of its north side
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2[] Gates = { new Vector2(0f, 40f), new Vector2(50f, 0f) };
		private const int North = 0;

		/// <summary>
		/// No spots taken by others
		/// </summary>
		private static readonly List<Vector2> None = new List<Vector2>();

		/// <summary>
		/// Checks that every side's spots stand at the outer edge, apart from each other, and clear of the towers and
		/// the gates
		/// </summary>
		[Fact]
		public void SpotsKeepToTheOuterEdge()
		{
			for (int side = 0; side < CityLayout.Sides.Length; side++)
			{
				List<Vector2> spots = CityWallSpots.All(Line, Gates, side);
				Assert.NotEmpty(spots);
				Vector2 axis = CityWalls.AxisOf(side);
				float half = ((side % 2 == 0) ? 50f : 40f);
				for (int i = 0; i < spots.Count; i++)
				{
					Assert.Equal(CityWallSpots.OuterLane, CityWallSpots.Outward(Line, side, spots[i]), 3);
					Assert.True(CityWallSpots.OnWalkway(Line, side, spots[i]));
					Assert.True(Mathf.Abs(Vector2.Dot(spots[i], axis)) <= half - CityRaid.CornerClear + 0.001f);
					foreach (Vector2 gate in Gates)
					{
						Assert.True(Vector2.Distance(gate, spots[i]) >= CityWallSpots.GateClear);
					}
					for (int j = 0; j < i; j++)
					{
						Assert.True(Vector2.Distance(spots[i], spots[j]) >= CityWallSpots.Spacing - 0.001f);
					}
				}
			}
		}

		/// <summary>
		/// Checks that archers picking one after another for the same place each get another spot, until none is left
		/// </summary>
		[Fact]
		public void NoTwoTakeTheSameSpot()
		{
			List<Vector2> taken = new List<Vector2>();
			int count = CityWallSpots.All(Line, Gates, North).Count;
			for (int i = 0; i < count; i++)
			{
				Assert.True(CityWallSpots.Nearest(Line, Gates, North, new Vector2(10f, 40f), taken, out Vector2 spot));
				Assert.True(CityWallSpots.Free(spot, taken));
				taken.Add(spot);
			}
			Assert.Equal(10f, taken[0].x, 3);
			Assert.False(CityWallSpots.Nearest(Line, Gates, North, new Vector2(10f, 40f), taken, out Vector2 _));
		}

		/// <summary>
		/// Checks that an archer keeps its spot while the raid shifts a little, and gives it up once the raid is at another
		/// side or far along this one, or another has the spot
		/// </summary>
		[Fact]
		public void KeepsItsSpotWhileAcrossFromTheRaid()
		{
			Vector2 held = CityWallSpots.At(Line, North, 10f, CityWallSpots.OuterLane);
			Assert.True(CityWallSpots.Keeps(Line, held, new Vector2(10f, 120f), None));
			Assert.True(CityWallSpots.Keeps(Line, held, new Vector2(-10f, 120f), None));
			Assert.False(CityWallSpots.Keeps(Line, held, new Vector2(-40f, 120f), None));
			Assert.False(CityWallSpots.Keeps(Line, held, new Vector2(120f, 0f), None));
			Assert.False(CityWallSpots.Keeps(Line, held, new Vector2(10f, 120f), new List<Vector2> { held }));
		}

		/// <summary>
		/// Checks that the spots tried for a shot are the free ones in reach of the target, nearest the archer first, no
		/// more than TriesPerLook, and never the one it stands at
		/// </summary>
		[Fact]
		public void TriesTheNearestSpotsInReach()
		{
			Vector2 here = CityWallSpots.At(Line, North, -20f, CityWallSpots.OuterLane);
			Vector2 target = new Vector2(10f, 52f);
			List<Vector2> taken = new List<Vector2> { CityWallSpots.At(Line, North, 4f, CityWallSpots.OuterLane) };
			List<Vector2> spots = CityWallSpots.ToTry(Line, Gates, North, here, target, 18f, taken);
			Assert.Equal(CityWallSpots.TriesPerLook, spots.Count);
			Assert.Equal(-4f, spots[0].x, 3);
			Assert.Equal(6f, spots[1].x, 3);
			foreach (Vector2 spot in spots)
			{
				Assert.True(Vector2.Distance(spot, target) <= 18f);
			}
			Assert.DoesNotContain(here, CityWallSpots.ToTry(Line, Gates, North, here, here, 18f, None));
			Assert.Empty(CityWallSpots.ToTry(Line, Gates, North, here, new Vector2(10f, 90f), 18f, None));
		}

		/// <summary>
		/// Checks that the spots tried at night are none past how far from its post an archer goes, however far along the
		/// walls it already stands
		/// </summary>
		[Fact]
		public void TriesNoSpotFarFromItsPost()
		{
			Vector2 post = Gates[0];
			Vector2 here = CityWallSpots.At(Line, North, 12f, CityWallSpots.OuterLane);
			Vector2 target = new Vector2(20f, 50f);
			List<Vector2> spots = CityWallSpots.ToTry(Line, Gates, North, here, target, 18f, None, post, CityWatch.GateRoam);
			Assert.NotEmpty(spots);
			foreach (Vector2 spot in spots)
			{
				Assert.True(Vector2.Distance(spot, post) <= CityWatch.GateRoam);
			}
			Assert.Contains(CityWallSpots.ToTry(Line, Gates, North, here, target, 18f, None), (Vector2 spot) => Vector2.Distance(spot, post) > CityWatch.GateRoam);
		}

		/// <summary>
		/// Checks that a lookout up at a corner looks along whichever of its two sides the enemy is off, and one along a
		/// side looks along that side wherever the enemy is
		/// </summary>
		[Fact]
		public void LooksAlongTheSideTheEnemyIsOff()
		{
			int east = CityRaid.SideFacing(Line, new Vector2(100f, 0f));
			Vector2 corner = new Vector2(50f, 40f);
			Assert.Equal(North, CityWallSpots.SideToward(Line, corner, new Vector2(35f, 55f)));
			Assert.Equal(east, CityWallSpots.SideToward(Line, corner, new Vector2(65f, 25f)));
			Vector2 along = CityWallSpots.At(Line, North, 30f, CityWallSpots.OuterLane);
			Assert.Equal(North, CityWallSpots.SideToward(Line, along, new Vector2(35f, 55f)));
			Assert.Equal(North, CityWallSpots.SideToward(Line, along, new Vector2(65f, 25f)));
		}

		/// <summary>
		/// Checks that one on watch at night looks for a spot only for an enemy in bowshot, with no walk just failed, and
		/// once another's look is NightLookGap ago
		/// </summary>
		/// <param name="inRange">Whether its enemy is in bowshot</param>
		/// <param name="stayUntil">Until when it stays where it is</param>
		/// <param name="nextLook">The soonest anyone looks</param>
		/// <param name="expected">True when it looks</param>
		[Theory]
		[InlineData(true, 0f, 0f, true)]
		[InlineData(true, 100f, 100f, true)]
		[InlineData(false, 0f, 0f, false)]
		[InlineData(true, 104f, 0f, false)]
		[InlineData(true, 0f, 100f + CityWallSpots.NightLookGap, false)]
		public void LooksAtNightOneAtATime(bool inRange, float stayUntil, float nextLook, bool expected)
		{
			Assert.Equal(expected, CityWallSpots.LooksAtNight(inRange, 100f, stayUntil, nextLook));
		}

		/// <summary>
		/// Checks that height takes from how far across the ground a shot reaches
		/// </summary>
		[Fact]
		public void HeightShortensTheReach()
		{
			Assert.Equal(20f, CityWallSpots.ReachAcross(20f, 0f), 3);
			Assert.Equal(4f, CityWallSpots.ReachAcross(5f, 3f), 3);
			Assert.Equal(4f, CityWallSpots.ReachAcross(5f, -3f), 3);
			Assert.Equal(0f, CityWallSpots.ReachAcross(5f, 6f), 3);
		}

		/// <summary>
		/// Checks that an archer looks for another spot only after a while with no shot, a rest at its spot, and a wait
		/// since its last look
		/// </summary>
		[Fact]
		public void RestsBetweenMoves()
		{
			Assert.True(CityWallSpots.LooksAgain(100f, 98f, 90f, 97f));
			Assert.False(CityWallSpots.LooksAgain(100f, 99f, 90f, 97f));
			Assert.False(CityWallSpots.LooksAgain(100f, 98f, 95f, 97f));
			Assert.False(CityWallSpots.LooksAgain(100f, 98f, 90f, 99f));
			Assert.True(CityWallSpots.LooksAgain(100f, 98f, float.NegativeInfinity, float.NegativeInfinity));
		}

		/// <summary>
		/// Checks that an archer walking to another spot gets there, both ways and on every side, passing along the inner
		/// side with room to spare behind everyone at the outer edge
		/// </summary>
		[Fact]
		public void WalksBehindThoseShooting()
		{
			for (int side = 0; side < CityLayout.Sides.Length; side++)
			{
				List<Vector2> spots = CityWallSpots.All(Line, Gates, side);
				foreach (bool back in new[] { false, true })
				{
					Vector2 start = spots[back ? spots.Count - 1 : 0];
					Vector2 end = spots[back ? 0 : spots.Count - 1];
					Vector2 here = start;
					int steps = 0;
					while (Vector2.Distance(here, end) > 0.05f)
					{
						here = Vector2.MoveTowards(here, CityWallSpots.Step(Line, side, here, end), 0.1f);
						Assert.True(CityWallSpots.OnWalkway(Line, side, here));
						foreach (Vector2 other in spots)
						{
							Assert.True(other == start || other == end || Vector2.Distance(here, other) >= 1.2f);
						}
						Assert.True(++steps < 2000);
					}
				}
			}
		}
	}
}
