using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a PC viking's path bends around a fire and where it stands to cook over one
	/// </summary>
	public class FireSafetyTests
	{
		/// <summary>
		/// How far past a fire's flames a viking stands to cook over it, in meters - FireSafety's CookMargin
		/// </summary>
		private const float CookMargin = 1.75f;

		/// <summary>
		/// How far a bonfire's flames reach from its middle, and how near a cauldron the game lets a player use it, in
		/// meters
		/// </summary>
		private const float BonfireFlames = 1.8f;
		private const float CauldronUseDistance = 1.9f;

		/// <summary>
		/// How high a bonfire's flames rise above its middle, in meters
		/// </summary>
		private const float BonfireTop = 5.01f;

		/// <summary>
		/// The iron fire pit on a city tower's top - where its middle stands, how far its flames reach and how high they
		/// rise, and how far a viking's path keeps from its middle - and the upper flight of ladders up to the top beside
		/// it, its link's foot on the landing 3.9 meters under the fire pit's middle and its head on the top floor, from
		/// Plains-19's Tower 3
		/// </summary>
		private static readonly Vector3 TowerFire = new Vector3(2092f, 53.6f, 4667.2f);
		private const float TowerFireFlames = 0.75f;
		private const float TowerFireTop = 1f;
		private const float TowerFireClear = TowerFireFlames + 0.3f + 1f;
		private static readonly Vector3 TowerRunFoot = new Vector3(2090.5f, 49.7f, 4667.6f);
		private static readonly Vector3 TowerRunHead = new Vector3(2090.5f, 52.6f, 4663.4f);

		/// <summary>
		/// How far the flames reach from the fire's middle in the bend tests, which keep 5 meters from it, in meters
		/// </summary>
		private const float Flames = 2f;

		/// <summary>
		/// How far from a bonfire's middle a viking's path keeps - its flames, a body's radius and FireSafety's
		/// PathMargin - and how far out the navmesh's corners around it stand, in meters
		/// </summary>
		private const float PathClear = BonfireFlames + 0.49f + 1f;
		private const float NavmeshEdge = 2.8f;

		/// <summary>
		/// How far apart the spots VillageCooking tries for a cauldron are, in meters - its OffsetStep
		/// </summary>
		private const float OffsetStep = 0.1f;

		/// <summary>
		/// How much a distance can come up short of where it should be from float rounding, in meters
		/// </summary>
		private const float Tolerance = 0.0001f;

		/// <summary>
		/// Works out how near a segment comes to a point, seen from above
		/// </summary>
		/// <param name="a">One end of the segment</param>
		/// <param name="b">The other end</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters</returns>
		private static float SegmentDistance(Vector3 a, Vector3 b, Vector3 point)
		{
			Vector2 start = new Vector2(a.x - point.x, a.z - point.z);
			Vector2 leg = new Vector2(b.x - a.x, b.z - a.z);
			float along = ((leg.sqrMagnitude > 0f) ? Mathf.Clamp01(-Vector2.Dot(start, leg) / leg.sqrMagnitude) : 0f);
			return((start + leg * along).magnitude);
		}

		/// <summary>
		/// Checks that every straight stretch of a bent path, from its start through its corners to its end, keeps a
		/// distance from a point
		/// </summary>
		/// <param name="start">Where the path starts</param>
		/// <param name="corners">Its corners</param>
		/// <param name="end">Where it ends</param>
		/// <param name="middle">The point</param>
		/// <param name="clear">How far from the point it keeps, in meters</param>
		private static void AssertKeepsClear(Vector3 start, List<Vector3> corners, Vector3 end, Vector3 middle, float clear)
		{
			List<Vector3> points = new List<Vector3> { start };
			points.AddRange(corners);
			points.Add(end);
			for (int i = 0; i + 1 < points.Count; i++)
			{
				Assert.True(SegmentDistance(points[i], points[i + 1], middle) >= clear - Tolerance);
			}
		}

		/// <summary>
		/// Checks that a leg passing no nearer than the distance, or exactly at it, isn't bent
		/// </summary>
		/// <param name="side">How far to the side of the fire's middle the leg passes, in meters</param>
		[Theory]
		[InlineData(6f)]
		[InlineData(5f)]
		[InlineData(-5f)]
		public void LegKeepingClearIsLeftAlone(float side)
		{
			Assert.Null(FireSafety.Bend(new Vector3(-10f, 0f, side), new Vector3(10f, 0f, side), Vector3.zero, 5f, Flames));
		}

		/// <summary>
		/// Checks that a leg heading away from the fire isn't bent, though the line it lies on runs through the middle
		/// </summary>
		[Fact]
		public void LegHeadingAwayIsLeftAlone()
		{
			Assert.Null(FireSafety.Bend(new Vector3(-10f, 0f, 0f), new Vector3(-20f, 0f, 0f), Vector3.zero, 5f, Flames));
		}

		/// <summary>
		/// Checks that a leg ending inside the distance isn't bent, since the viking is headed for a spot beside the
		/// flames
		/// </summary>
		[Fact]
		public void LegEndingTooNearIsLeftAlone()
		{
			Assert.Null(FireSafety.Bend(new Vector3(-10f, 0f, 0f), new Vector3(0f, 0f, 4f), Vector3.zero, 5f, Flames));
		}

		/// <summary>
		/// Checks that a leg starting in the flames isn't bent, since the viking runs straight out of them
		/// </summary>
		[Fact]
		public void LegStartingInTheFlamesIsLeftAlone()
		{
			Assert.Null(FireSafety.Bend(new Vector3(-1.5f, 0f, 0f), new Vector3(10f, 0f, 0f), Vector3.zero, 5f, Flames));
			Assert.Null(FireSafety.Bend(Vector3.zero, new Vector3(10f, 0f, 0f), Vector3.zero, 5f, Flames));
		}

		/// <summary>
		/// Checks that a leg starting between the flames and the distance and heading away from the fire isn't bent,
		/// since it only gets clearer as it goes
		/// </summary>
		/// <param name="x">Where the leg ends across from the fire's middle</param>
		/// <param name="z">Where it ends deep from it</param>
		[Theory]
		[InlineData(-20f, 0f)]
		[InlineData(-10f, 8f)]
		public void LegStartingNearAndHeadingAwayIsLeftAlone(float x, float z)
		{
			Assert.Null(FireSafety.Bend(new Vector3(-3f, 0f, 0f), new Vector3(x, 0f, z), Vector3.zero, 5f, Flames));
		}

		/// <summary>
		/// Checks that a leg starting between the flames and the distance and heading through the fire steps straight
		/// out to the distance first, at its start's height, and then goes round, keeping clear all along from there
		/// </summary>
		[Fact]
		public void LegStartingNearStepsOutThenBendsAround()
		{
			Vector3 middle = new Vector3(100f, 20f, -50f);
			Vector3 start = middle + new Vector3(-3f, 0f, 0f);
			Vector3 end = middle + new Vector3(10f, 2f, 0f);
			List<Vector3> corners = FireSafety.Bend(start, end, middle, 5f, Flames);
			Assert.NotNull(corners);
			Assert.True(corners.Count > 1);
			Assert.True(corners[0].x <= middle.x - 5f);
			Assert.Equal(middle.z, corners[0].z, 4);
			Assert.Equal(start.y, corners[0].y, 4);
			foreach (Vector3 corner in corners)
			{
				Assert.True(Utils.DistanceXZ(corner, middle) >= 5f - Tolerance);
			}
			AssertKeepsClear(corners[0], corners.GetRange(1, corners.Count - 1), end, middle, 5f);
		}

		/// <summary>
		/// Checks that a viking pushed in beside a fire, heading past it on a slant, steps out and goes round on the
		/// side it stands, keeping clear from there on
		/// </summary>
		[Fact]
		public void LegStartingNearOnASlantGoesRoundItsOwnSide()
		{
			Vector3 start = new Vector3(0f, 0f, 3f);
			Vector3 end = new Vector3(10f, 0f, -3f);
			List<Vector3> corners = FireSafety.Bend(start, end, Vector3.zero, 5f, Flames);
			Assert.NotNull(corners);
			Assert.Equal(0f, corners[0].x, 4);
			Assert.True(corners[0].z >= 5f);
			for (int i = 1; i < corners.Count; i++)
			{
				Assert.True(corners[i].x > 0f);
			}
			AssertKeepsClear(corners[0], corners.GetRange(1, corners.Count - 1), end, Vector3.zero, 5f);
		}

		/// <summary>
		/// Checks that a leg straight through the fire's middle gets corners at least the distance out, and that the path
		/// through them keeps clear all along
		/// </summary>
		[Fact]
		public void LegThroughTheMiddleBendsAround()
		{
			Vector3 middle = new Vector3(100f, 20f, -50f);
			Vector3 start = middle + new Vector3(-10f, 0f, 0f);
			Vector3 end = middle + new Vector3(10f, 0f, 0f);
			List<Vector3> corners = FireSafety.Bend(start, end, middle, 5f, Flames);
			Assert.NotNull(corners);
			// A half turn has a corner between each 30 degree stretch - 5, or 6 when rounding takes the turn just past 180
			Assert.InRange(corners.Count, 5, 6);
			foreach (Vector3 corner in corners)
			{
				Assert.True(Utils.DistanceXZ(corner, middle) >= 5f);
			}
			AssertKeepsClear(start, corners, end, middle, 5f);
		}

		/// <summary>
		/// Checks that a leg passing a little to one side of the fire's middle goes round that side, the shorter way,
		/// keeping clear all along
		/// </summary>
		/// <param name="side">How far to the side of the fire's middle the leg passes, in meters</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(-1f)]
		[InlineData(4.9f)]
		public void LegGoesRoundTheShorterWay(float side)
		{
			Vector3 start = new Vector3(-10f, 0f, side);
			Vector3 end = new Vector3(10f, 0f, side);
			List<Vector3> corners = FireSafety.Bend(start, end, Vector3.zero, 5f, Flames);
			Assert.NotNull(corners);
			Assert.NotEmpty(corners);
			foreach (Vector3 corner in corners)
			{
				Assert.Equal(Mathf.Sign(side), Mathf.Sign(corner.z));
			}
			AssertKeepsClear(start, corners, end, Vector3.zero, 5f);
		}

		/// <summary>
		/// Checks that the corners' heights climb evenly from the leg's start to its end
		/// </summary>
		[Fact]
		public void CornersClimbFromStartToEnd()
		{
			// The leg turns about 169 degrees around the middle, so it has 6 stretches and 5 corners
			List<Vector3> corners = FireSafety.Bend(new Vector3(-10f, 0f, 1f), new Vector3(10f, 6f, 1f), Vector3.zero, 5f, Flames);
			Assert.NotNull(corners);
			Assert.Equal(5, corners.Count);
			for (int i = 0; i < corners.Count; i++)
			{
				Assert.Equal(i + 1f, corners[i].y, 4);
			}
		}

		/// <summary>
		/// Checks that a leg ending just past the distance, nearer than the bend's corners stand, goes round to the end's
		/// side and steps straight in, at the end's height, keeping clear all along
		/// </summary>
		[Fact]
		public void LegEndingJustClearStepsIn()
		{
			Vector3 start = new Vector3(-10f, 0f, 0f);
			Vector3 end = new Vector3(0f, 2f, 5.01f);
			List<Vector3> corners = FireSafety.Bend(start, end, Vector3.zero, 5f, Flames);
			Assert.NotNull(corners);
			Vector3 last = corners[corners.Count - 1];
			Assert.Equal(0f, last.x, 4);
			Assert.True(last.z > end.z);
			Assert.Equal(end.y, last.y, 4);
			AssertKeepsClear(start, corners, end, Vector3.zero, 5f);
		}

		/// <summary>
		/// Checks that a corner between a bonfire's flames and the distance its path keeps is pushed straight out from
		/// the fire's middle to just past that distance, at its own height
		/// </summary>
		[Fact]
		public void CornerNearTheFlamesIsPushedOut()
		{
			Vector3 middle = new Vector3(100f, 20f, -50f);
			Vector3 corner = middle + new Vector3(0f, 3f, -2.8f);
			Vector3 pushed = FireSafety.PushOut(corner, middle, PathClear, BonfireFlames);
			Assert.Equal(middle.x, pushed.x, 4);
			Assert.True(pushed.z < middle.z);
			Assert.Equal(corner.y, pushed.y, 4);
			Assert.InRange(Utils.DistanceXZ(pushed, middle), PathClear, PathClear + 0.02f);
		}

		/// <summary>
		/// Checks that a corner as far from the fire as its path keeps, or in its flames, stays where it is
		/// </summary>
		/// <param name="distance">How far the corner stands from the fire's middle, in meters</param>
		[Theory]
		[InlineData(4f)]
		[InlineData(PathClear)]
		[InlineData(1f)]
		[InlineData(0f)]
		public void CornerClearOrInTheFlamesStays(float distance)
		{
			Vector3 corner = new Vector3(distance, 1f, 0f);
			Assert.Equal(corner, FireSafety.PushOut(corner, Vector3.zero, PathClear, BonfireFlames));
		}

		/// <summary>
		/// Checks that a path around a bonfire through corners hugging its flames, the way the navmesh's corners around
		/// one stand, keeps the distance all along once it's bent, from where the viking stands to where it ends
		/// </summary>
		[Fact]
		public void PathHuggingTheFlamesKeepsClear()
		{
			Vector3 middle = new Vector3(100f, 20f, -50f);
			Vector3 start = middle + new Vector3(-8f, 0f, 0f);
			Vector3 end = middle + new Vector3(8f, 0f, 0f);
			List<Vector3> path = new List<Vector3>();
			foreach (float angle in new[] { 150f, 90f, 30f })
			{
				path.Add(middle + new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad)) * NavmeshEdge);
			}
			path.Add(end);
			FireSafety.BendAround(start, path, middle, PathClear, BonfireFlames, BonfireTop);
			Assert.Equal(end, path[path.Count - 1]);
			for (int i = 0; i + 1 < path.Count; i++)
			{
				Assert.True(Utils.DistanceXZ(path[i], middle) >= PathClear - Tolerance);
			}
			AssertKeepsClear(start, path.GetRange(0, path.Count - 1), end, middle, PathClear);
		}

		/// <summary>
		/// Checks that a path ending nearer the fire than the distance it keeps still ends there, with the corners before
		/// it pushed out
		/// </summary>
		[Fact]
		public void PathEndingNearTheFlamesKeepsItsEnd()
		{
			Vector3 start = new Vector3(-8f, 0f, 2f);
			Vector3 end = new Vector3(NavmeshEdge, 0f, 0f);
			List<Vector3> path = new List<Vector3> { new Vector3(0f, 0f, NavmeshEdge), end };
			FireSafety.BendAround(start, path, Vector3.zero, PathClear, BonfireFlames, BonfireTop);
			Assert.Equal(end, path[path.Count - 1]);
			for (int i = 0; i + 1 < path.Count; i++)
			{
				Assert.True(Utils.DistanceXZ(path[i], Vector3.zero) >= PathClear - Tolerance);
			}
		}

		/// <summary>
		/// Checks that the path of a viking on a tower's upper ladder flight, down to the landing and on down the lower
		/// flight beside it, is left as it was by the fire pit on the tower's top - a story above, though near enough seen
		/// from above to bend it on its own floor
		/// </summary>
		[Fact]
		public void PathAStoryBelowAFireIsLeftAlone()
		{
			Vector3 start = new Vector3(2090.5f, 51.6f, 4665.4f);
			List<Vector3> path = new List<Vector3> { TowerRunFoot, new Vector3(2090.4f, 49.7f, 4668.5f), new Vector3(2093.6f, 47.6f, 4668.5f), new Vector3(2095.8f, 47.5f, 4661.9f) };
			List<Vector3> before = new List<Vector3>(path);
			FireSafety.BendAround(start, path, TowerFire, TowerFireClear, TowerFireFlames, TowerFireTop);
			Assert.Equal(before, path);
		}

		/// <summary>
		/// Checks that the same path on the fire pit's own floor is bent around it, its corner beside it pushed out
		/// </summary>
		[Fact]
		public void PathOnTheFiresStoryIsBent()
		{
			float lift = TowerFire.y - 0.5f - TowerRunFoot.y;
			Vector3 start = new Vector3(2090.5f, 51.6f + lift, 4665.4f);
			Vector3 foot = TowerRunFoot + Vector3.up * lift;
			Vector3 end = new Vector3(2095.8f, 47.5f + lift, 4661.9f);
			List<Vector3> path = new List<Vector3> { foot, end };
			FireSafety.BendAround(start, path, TowerFire, TowerFireClear, TowerFireFlames, TowerFireTop);
			Assert.True(path.Count > 2);
			Assert.Equal(end, path[path.Count - 1]);
			Assert.DoesNotContain(foot, path);
		}

		/// <summary>
		/// Checks that the leg up a tower's ladder flight from the landing to the top floor isn't bent around the fire pit
		/// on the top, since it passes nearest the fire pit down by the landing, a story under it
		/// </summary>
		[Fact]
		public void LegClimbingPastAFireFromBelowIsLeftAlone()
		{
			List<Vector3> path = new List<Vector3> { TowerRunHead, new Vector3(2092.1f, 52.6f, 4668.8f) };
			List<Vector3> before = new List<Vector3>(path);
			FireSafety.BendAround(TowerRunFoot, path, TowerFire, TowerFireClear, TowerFireFlames, TowerFireTop);
			Assert.Equal(before, path);
		}

		/// <summary>
		/// Checks that the corners before the first that can move stay where they are, even one nearer the fire than its
		/// path keeps, the path bending from the last of them on - so a viking on a ladder's rungs keeps the end of the
		/// run first
		/// </summary>
		[Fact]
		public void CornersBeforeTheFirstAreKept()
		{
			Vector3 kept = new Vector3(-2.8f, 0f, 1f);
			Vector3 end = new Vector3(8f, 0f, 1f);
			List<Vector3> path = new List<Vector3> { kept, end };
			FireSafety.BendAround(kept, path, Vector3.zero, PathClear, BonfireFlames, BonfireTop, 1);
			Assert.Equal(kept, path[0]);
			Assert.True(path.Count > 2);
			Assert.Equal(end, path[path.Count - 1]);
			AssertKeepsClear(path[1], path.GetRange(2, path.Count - 3), end, Vector3.zero, PathClear);
		}

		/// <summary>
		/// Checks that a spot is on a fire's story within 2 meters above or below its middle, or above it up to its flames'
		/// top when they rise higher
		/// </summary>
		/// <param name="rise">How far the spot stands above the fire's middle, in meters</param>
		/// <param name="top">How high the fire's flames rise above its middle, in meters</param>
		/// <param name="expected">Whether it's on the fire's story</param>
		[Theory]
		[InlineData(0f, 1f, true)]
		[InlineData(-1.9f, 1f, true)]
		[InlineData(-2f, 1f, false)]
		[InlineData(-3.9f, 1f, false)]
		[InlineData(1.9f, 1f, true)]
		[InlineData(2f, 1f, false)]
		[InlineData(4.9f, 5.01f, true)]
		[InlineData(5.1f, 5.01f, false)]
		public void SpotIsOnAFiresStoryWithinTwoMeters(float rise, float top, bool expected)
		{
			Assert.Equal(expected, FireSafety.SameStory(rise, top));
		}

		/// <summary>
		/// Checks that a leg's height where it passes nearest a fire is its height between its ends at that point, seen
		/// from above, held to its ends
		/// </summary>
		[Fact]
		public void PassingHeightIsTheLegsHeightNearestTheFire()
		{
			Assert.Equal(1f, FireSafety.PassingHeight(new Vector3(-2f, 0f, 1f), new Vector3(2f, 2f, 1f), Vector3.zero), 4);
			Assert.Equal(2f, FireSafety.PassingHeight(new Vector3(-4f, 0f, 1f), new Vector3(-2f, 2f, 1f), Vector3.zero), 4);
			Assert.Equal(3f, FireSafety.PassingHeight(new Vector3(1f, 3f, 1f), new Vector3(1f, 3f, 1f), Vector3.zero), 4);
		}

		/// <summary>
		/// Checks that a viking cooking at a station over a fire stands CookMargin past the flames on the station's side,
		/// at the station's height
		/// </summary>
		[Fact]
		public void CookSpotIsOnTheStationsSide()
		{
			Vector3 middle = new Vector3(10f, 5f, 10f);
			Vector3 spot = FireSafety.SpotAround(new Vector3(10f, 5.8f, 11f), new Vector3(30f, 4f, 10f), middle, 1.5f);
			Assert.Equal(10f, spot.x, 4);
			Assert.Equal(10f + 1.5f + CookMargin, spot.z, 4);
			Assert.Equal(5.8f, spot.y, 4);
		}

		/// <summary>
		/// Checks that the spot is the same distance past the flames whichever side the station leans to, however far
		/// from the middle it stands
		/// </summary>
		/// <param name="x">Where the station stands across from the fire's middle</param>
		/// <param name="z">Where it stands deep from it</param>
		[Theory]
		[InlineData(0.3f, 0.4f)]
		[InlineData(-3f, 2f)]
		[InlineData(0f, -8f)]
		public void CookSpotIsFlamesPlusMarginOut(float x, float z)
		{
			Vector3 spot = FireSafety.SpotAround(new Vector3(x, 0f, z), new Vector3(20f, 0f, 20f), Vector3.zero, 2f);
			Assert.Equal(2f + CookMargin, Utils.DistanceXZ(spot, Vector3.zero), 4);
			Assert.True(Vector2.Dot(new Vector2(spot.x, spot.z), new Vector2(x, z)) > 0f);
		}

		/// <summary>
		/// Checks that the spot to cook over a bonfire from stands past where a viking's path keeps from its flames, which
		/// is also where one running out of them stops, so a viking walking to the spot or standing at it keeps clear
		/// </summary>
		[Fact]
		public void CookSpotIsPastWherePathsKeep()
		{
			Vector3 spot = FireSafety.SpotAround(new Vector3(1.9f, 0f, 0f), new Vector3(10f, 0f, 0f), Vector3.zero, BonfireFlames);
			Assert.True(Utils.DistanceXZ(spot, Vector3.zero) > PathClear);
		}

		/// <summary>
		/// Checks that a station right over the fire's middle has the viking stand on its own side, ignoring how high it
		/// stands
		/// </summary>
		[Fact]
		public void StationOverTheMiddleFallsBackOnTheVikingsSide()
		{
			Vector3 spot = FireSafety.SpotAround(new Vector3(0f, 1f, 0.05f), new Vector3(-6f, 40f, 0f), Vector3.zero, 1f);
			Assert.Equal(-1f - CookMargin, spot.x, 4);
			Assert.Equal(0f, spot.z, 4);
			Assert.Equal(1f, spot.y, 4);
		}

		/// <summary>
		/// Checks that with both the station and the viking over the fire's middle, the viking stands along the world's
		/// forward axis
		/// </summary>
		[Fact]
		public void EverythingOverTheMiddleFallsBackOnForward()
		{
			Vector3 spot = FireSafety.SpotAround(new Vector3(0f, 1f, 0f), new Vector3(0f, 3f, 0f), Vector3.zero, 1f);
			Assert.Equal(0f, spot.x, 4);
			Assert.Equal(1f + CookMargin, spot.z, 4);
			Assert.Equal(1f, spot.y, 4);
		}

		/// <summary>
		/// Checks that the sides a viking tries to cook from start with the station's, then turn from it 30 degrees at a
		/// time, one way and then the other, around to the side opposite it, each flat and a meter long, with no side twice
		/// </summary>
		[Fact]
		public void CookSidesTurnOutFromTheStationsSide()
		{
			Vector3 side = FireSafety.StationSide(new Vector3(10f, 6f, 9.8f), new Vector3(10f, 5f, 20f), new Vector3(10f, 5f, 10f));
			Assert.Equal(new Vector3(0f, 0f, -1f), side);
			List<Vector3> sides = FireSafety.SpotSides(side);
			float[] turns = { 0f, 30f, 30f, 60f, 60f, 90f, 90f, 120f, 120f, 150f, 150f, 180f };
			Assert.Equal(turns.Length, sides.Count);
			for (int i = 0; i < sides.Count; i++)
			{
				Assert.Equal(0f, sides[i].y);
				Assert.Equal(1f, sides[i].magnitude, 4);
				Assert.Equal(turns[i], Vector3.Angle(side, sides[i]), 2);
				for (int j = 0; j < i; j++)
				{
					Assert.True(Vector3.Angle(sides[i], sides[j]) > 1f);
				}
			}
			// The opposite side, where a hearth set in a wall with its station toward the back is open, comes last
			Assert.Equal(1f, sides[sides.Count - 1].z, 4);
		}

		/// <summary>
		/// Checks that a spot on any side stands CookMargin past the flames that way, at the station's height
		/// </summary>
		[Fact]
		public void CookSpotOnASideIsFlamesPlusMarginOut()
		{
			Vector3 middle = new Vector3(4f, 2f, -3f);
			Vector3 spot = FireSafety.SpotOn(new Vector3(0.6f, 0f, 0.8f), new Vector3(4f, 2.6f, -3.2f), middle, 1.44f);
			Assert.Equal(1.44f + CookMargin, Utils.DistanceXZ(spot, middle), 4);
			Assert.Equal(2.6f, spot.y, 4);
			Assert.True(spot.x > middle.x && spot.z > middle.z);
		}

		/// <summary>
		/// Checks that a cauldron within a step of the edge of a bonfire's flames, as VillageCooking places it, is worked
		/// from outside them within the game's use distance
		/// </summary>
		/// <param name="angle">Which way from the fire's middle the cauldron stands, in degrees</param>
		/// <param name="inside">How far inside the flames' edge it stands, in steps</param>
		[Theory]
		[InlineData(0f, 0)]
		[InlineData(90f, 1)]
		[InlineData(225f, 1)]
		public void CauldronAtTheFlamesEdgeIsInReachFromOutside(float angle, int inside)
		{
			Vector3 middle = new Vector3(50f, 30f, -20f);
			Vector3 outward = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad));
			Vector3 cauldron = middle + outward * (BonfireFlames - inside * OffsetStep);
			Vector3 spot = FireSafety.SpotAround(cauldron, middle + new Vector3(-10f, 0f, 3f), middle, BonfireFlames);
			Assert.True(Utils.DistanceXZ(spot, middle) > BonfireFlames);
			Assert.True(Vector3.Distance(spot, cauldron) < CauldronUseDistance);
		}

		/// <summary>
		/// Checks that a cauldron over a bonfire's middle is out of the game's use distance from outside its flames, so
		/// it would only be used from inside them
		/// </summary>
		[Fact]
		public void CauldronOverTheMiddleIsOutOfReachFromOutside()
		{
			Vector3 spot = FireSafety.SpotAround(Vector3.zero, new Vector3(-10f, 0f, 3f), Vector3.zero, BonfireFlames);
			Assert.True(Vector3.Distance(spot, Vector3.zero) > CauldronUseDistance);
		}

		/// <summary>
		/// Checks that a viking blocked running out of flames tries six flat ways a meter long, turned 45, 90 and then 135
		/// degrees from straight out, to one side and then the other, ignoring how far up or down straight out leans
		/// </summary>
		[Fact]
		public void EscapeHeadingsTurnBothWaysNearestFirst()
		{
			Vector3 away = new Vector3(3f, 5f, 4f);
			Vector2 flat = new Vector2(0.6f, 0.8f);
			Vector3[] headings = FireSafety.EscapeHeadings(away);
			float[] turns = { 45f, 45f, 90f, 90f, 135f, 135f };
			Assert.Equal(turns.Length, headings.Length);
			for (int i = 0; i < headings.Length; i++)
			{
				Vector2 heading = new Vector2(headings[i].x, headings[i].z);
				Assert.Equal(0f, headings[i].y, 4);
				Assert.Equal(1f, heading.magnitude, 4);
				Assert.Equal(turns[i], Mathf.Acos(Mathf.Clamp(Vector2.Dot(flat, heading), -1f, 1f)) * Mathf.Rad2Deg, 2);
			}
			for (int i = 0; i < headings.Length; i += 2)
			{
				float side = flat.x * headings[i].z - flat.y * headings[i].x;
				float other = flat.x * headings[i + 1].z - flat.y * headings[i + 1].x;
				Assert.True(side * other < 0f);
			}
		}

		/// <summary>
		/// Checks that there's no way to turn from straight out when it points straight up
		/// </summary>
		[Fact]
		public void EscapeHeadingsStraightUpHaveNone()
		{
			Assert.Empty(FireSafety.EscapeHeadings(new Vector3(0f, 2f, 0f)));
		}

		/// <summary>
		/// Checks that a viking pinned at the back of a city's hearth, 1.51 meters from its middle with its flames reaching
		/// 1.4, looks along a way turned 90 degrees from straight out far enough to find ground clear of the flames and
		/// half a meter past them - 1.5 meters along isn't, and the probes go on a step past where it would be
		/// </summary>
		[Fact]
		public void TurnProbesReachPastAHearthsFlames()
		{
			const float hearthFlames = 1.4f;
			const float body = 0.49f;
			const float pinned = 1.51f;
			float stop = hearthFlames + body + FlameEscape.Step;
			float[] probes = FlameEscape.TurnProbes(hearthFlames, body);
			Assert.Equal(new float[] { 1.5f, 3f, 4.5f }, probes);
			Assert.True(new Vector2(pinned, probes[0]).magnitude < stop);
			Assert.True(new Vector2(pinned, probes[1]).magnitude > stop);
			Assert.True(probes[probes.Length - 1] >= stop + FlameEscape.TurnStep);
		}

		/// <summary>
		/// Checks that a creature beside a fire with no flames to speak of still looks one TurnStep along each way
		/// </summary>
		[Fact]
		public void TurnProbesLookAtLeastOneStep()
		{
			Assert.Equal(new float[] { FlameEscape.TurnStep }, FlameEscape.TurnProbes(-5f, 0f));
		}

		/// <summary>
		/// Checks that a spot counts as by a fire nearer its middle than CookMargin past its flames, seen from above - like
		/// a spot on top of a city's hearth or between it and the wall behind - and not past that, nor with the fire a
		/// story above or below
		/// </summary>
		[Theory]
		[InlineData(0.8f, 0.5f, true)]
		[InlineData(1.51f, 0.5f, true)]
		[InlineData(3.1f, 0f, true)]
		[InlineData(3.2f, 0f, false)]
		[InlineData(1f, 2.5f, false)]
		[InlineData(1f, -2.5f, false)]
		public void SpotByAFireIsWithinItsStandOff(float distance, float rise, bool expected)
		{
			const float hearthFlames = 1.4f;
			const float hearthTop = 1.12f;
			Vector3 middle = new Vector3(-3004.5f, 55.9f, 4061f);
			Vector3 point = middle + new Vector3(0.6f * distance, rise, 0.8f * distance);
			Assert.Equal(expected, FireSafety.WithinStandOff(point, middle, hearthFlames, hearthTop));
		}

		/// <summary>
		/// Checks that a spot above a bonfire counts as by it up to the top of its flames, 5 meters up - like a spot on
		/// the top of its path blocker, 1.7 meters from its middle and 2.1 above it, where the navmesh runs - and not past
		/// that, nor with the bonfire more than a story above
		/// </summary>
		[Theory]
		[InlineData(2.1f, true)]
		[InlineData(4.9f, true)]
		[InlineData(5.1f, false)]
		[InlineData(-1.9f, true)]
		[InlineData(-2.1f, false)]
		public void SpotAboveABonfireIsByItUpToItsFlamesTop(float rise, bool expected)
		{
			const float bonfireFlames = 1.8f;
			const float bonfireTop = 5.01f;
			Vector3 middle = new Vector3(-1999.9f, 39.4f, 4700.2f);
			Vector3 point = new Vector3(-2000f, middle.y + rise, 4698.5f);
			Assert.Equal(expected, FireSafety.WithinStandOff(point, middle, bonfireFlames, bonfireTop));
		}

		/// <summary>
		/// Checks that loot counts as by a fire within half a meter past its flames - like the gear of a viking who died
		/// behind a city's hearth, 1.6 meters from its middle - and not past that
		/// </summary>
		[Theory]
		[InlineData(1.6f, true)]
		[InlineData(1.85f, true)]
		[InlineData(1.95f, false)]
		public void LootByAFireIsWithinHalfAMeterOfItsFlames(float distance, bool expected)
		{
			const float hearthFlames = 1.4f;
			const float hearthTop = 1.12f;
			Vector3 middle = new Vector3(-3004.5f, 55.9f, 4061f);
			Vector3 point = middle + new Vector3(0.6f * distance, 0.6f, 0.8f * distance);
			Assert.Equal(expected, FireSafety.WithinFlames(point, middle, hearthFlames, hearthTop, FlameEscape.Step));
		}
	}
}
