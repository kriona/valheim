using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for where a viking stands to use something - how good a spot is, which spots are tried and how
	/// long what was found is kept
	/// </summary>
	public class StandRulesTests
	{
		/// <summary>
		/// How far past a fire's flames a viking's path keeps, in meters - FireSafety's PathMargin
		/// </summary>
		private const float PathMargin = 1f;

		/// <summary>
		/// How near a forge the game lets a player use it, the least of the crafting stations, in meters
		/// </summary>
		private const float ForgeUseDistance = 1.7f;

		/// <summary>
		/// A city Cookhouse's two hearths side by side with a cooking station between them, over the edge of the second,
		/// and how far a hearth's flames reach from its middle and how high they rise, in meters
		/// </summary>
		private static readonly Vector3 OtherHearth = new Vector3(-2695.5f, 39.8f, 5019.2f);
		private static readonly Vector3 StationHearth = new Vector3(-2692.5f, 39.8f, 5019.2f);
		private static readonly Vector3 HearthStation = new Vector3(-2692.9f, 39.9f, 5019.4f);
		private const float HearthFlames = 1.39f;
		private const float HearthTop = 1f;

		/// <summary>
		/// Checks that a spot with no way to it is none at all, one reached from outside the house is the worst whether or
		/// not it's clear of the fires, and one on the house's floor is good only when it's clear of them
		/// </summary>
		[Fact]
		public void RanksByTheWayThereAndThenTheFires()
		{
			Assert.Equal(StandRules.Rank.None, StandRules.RankOf(StandRules.Way.None, true));
			Assert.Equal(StandRules.Rank.LeavesHouse, StandRules.RankOf(StandRules.Way.Outside, true));
			Assert.Equal(StandRules.Rank.LeavesHouse, StandRules.RankOf(StandRules.Way.Outside, false));
			Assert.Equal(StandRules.Rank.ByFire, StandRules.RankOf(StandRules.Way.Inside, false));
			Assert.Equal(StandRules.Rank.Good, StandRules.RankOf(StandRules.Way.Inside, true));
		}

		/// <summary>
		/// Checks that the ranks compare worst first, so a spot in the house by a fire beats one outside the house
		/// </summary>
		[Fact]
		public void RanksRunWorstFirst()
		{
			Assert.True(StandRules.Rank.None < StandRules.Rank.LeavesHouse);
			Assert.True(StandRules.Rank.LeavesHouse < StandRules.Rank.ByFire);
			Assert.True(StandRules.Rank.ByFire < StandRules.Rank.Good);
		}

		/// <summary>
		/// Checks that the navmesh nearest a spot is its floor only when it's near across the ground and in height
		/// </summary>
		/// <param name="across">How far across the ground it is, in meters</param>
		/// <param name="up">How far above the spot it is, in meters</param>
		/// <param name="expected">Whether it's the spot's floor</param>
		[Theory]
		[InlineData(0f, 0f, true)]
		[InlineData(0.4f, 0.4f, true)]
		[InlineData(0.6f, 0f, false)]
		[InlineData(0f, 0.6f, false)]
		[InlineData(0f, -0.6f, false)]
		public void FloorIsNearTheSpot(float across, float up, bool expected)
		{
			Vector3 spot = new Vector3(3f, 40f, -2f);
			Assert.Equal(expected, StandRules.OnFloor(spot, spot + new Vector3(across, up, 0f), 0.5f));
		}

		/// <summary>
		/// Checks that a good spot is kept longest, a worse one or none for less, one with no floor by it only a few
		/// seconds, and one whose thing moved or whose walk failed only a second
		/// </summary>
		/// <param name="age">How long ago it was looked for, in seconds</param>
		/// <param name="rank">How good the spot was</param>
		/// <param name="anyFloor">Whether there was any floor</param>
		/// <param name="stale">Whether the thing moved or the walk failed</param>
		/// <param name="expected">Whether it's looked for again</param>
		[Theory]
		[InlineData(119f, 3, true, false, false)]
		[InlineData(120f, 3, true, false, true)]
		[InlineData(29f, 2, true, false, false)]
		[InlineData(30f, 2, true, false, true)]
		[InlineData(30f, 0, true, false, true)]
		[InlineData(4f, 0, false, false, false)]
		[InlineData(5f, 0, false, false, true)]
		[InlineData(0.5f, 3, true, true, false)]
		[InlineData(1f, 3, true, true, true)]
		public void LooksAgainSoonerForAWorseSpot(float age, int rank, bool anyFloor, bool stale, bool expected)
		{
			Assert.Equal(expected, StandRules.LooksAgain(age, (StandRules.Rank)rank, anyFloor, stale));
		}

		/// <summary>
		/// Checks that a crafting station is tried right in front first, everywhere in front before anywhere behind, and
		/// its ends last, each spot within the use distance of a forge and at the station's height
		/// </summary>
		[Fact]
		public void StationIsTriedInFrontThenBehindThenAtItsEnds()
		{
			Vector3 at = new Vector3(20f, 31f, -7f);
			Vector3 forward = new Vector3(0.6f, 0f, 0.8f);
			List<Vector3> spots = StandRules.StationSpots(at, forward);
			Assert.Equal(24, spots.Count);
			Assert.Equal(0f, Vector3.Distance(at + forward, spots[0]), 3);
			for (int i = 0; i < spots.Count; i++)
			{
				Vector3 offset = spots[i] - at;
				Assert.Equal(0f, offset.y, 4);
				Assert.True(offset.magnitude < ForgeUseDistance);
				float ahead = Vector3.Dot(offset, forward);
				Assert.True((i < 10) ? ahead > 0.4f : ((i < 20) ? ahead < -0.4f : Mathf.Abs(ahead) < 0.01f));
			}
		}

		/// <summary>
		/// Checks that a crafting station with floor all around it has room for six side by side, three in front of it
		/// before three behind
		/// </summary>
		[Fact]
		public void SixWorkAtAnOpenStationSideBySide()
		{
			Vector3 at = new Vector3(20f, 31f, -7f);
			Vector3 forward = new Vector3(0.6f, 0f, 0.8f);
			List<Vector3> taken = new List<Vector3>();
			foreach (Vector3 spot in StandRules.StationSpots(at, forward))
			{
				if (StandRules.Clear(spot, taken))
				{
					taken.Add(spot);
				}
			}
			Assert.Equal(6, taken.Count);
			Assert.Equal(0f, Vector3.Distance(at + forward, taken[0]), 3);
			for (int i = 0; i < taken.Count; i++)
			{
				Assert.Equal(i < 3, Vector3.Dot(taken[i] - at, forward) > 0f);
			}
		}

		/// <summary>
		/// Checks that a spot is taken by someone near it on its floor, and not by one farther off or on the floor above
		/// </summary>
		/// <param name="across">How far across the ground the other stands, in meters</param>
		/// <param name="up">How far above the spot the other stands, in meters</param>
		/// <param name="expected">Whether the spot leaves room for the other</param>
		[Theory]
		[InlineData(0f, 0f, false)]
		[InlineData(0.8f, 0f, false)]
		[InlineData(0.8f, 0.5f, false)]
		[InlineData(1f, 0f, true)]
		[InlineData(0f, 2f, true)]
		[InlineData(0f, -2f, true)]
		public void ASpotLeavesRoomForThoseNearIt(float across, float up, bool expected)
		{
			Vector3 spot = new Vector3(3f, 40f, -2f);
			Assert.Equal(expected, StandRules.Clear(spot, new List<Vector3> { spot + new Vector3(across, up, 0f) }));
		}

		/// <summary>
		/// Checks that a viking takes the first spot no one is at, and none when they're all taken or there are none
		/// </summary>
		[Fact]
		public void TheFirstSpotNoOneIsAtIsTaken()
		{
			List<Vector3> spots = new List<Vector3> { new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0.5f), new Vector3(-1f, 0f, 0.5f) };
			Assert.Equal(0, StandRules.FreeSpot(spots, new List<Vector3>()));
			Assert.Equal(0, StandRules.FreeSpot(spots, new List<Vector3> { spots[1] }));
			Assert.Equal(1, StandRules.FreeSpot(spots, new List<Vector3> { spots[0] }));
			Assert.Equal(2, StandRules.FreeSpot(spots, new List<Vector3> { spots[1], spots[0] }));
			Assert.Equal(-1, StandRules.FreeSpot(spots, spots));
			Assert.Equal(-1, StandRules.FreeSpot(new List<Vector3>(), new List<Vector3>()));
		}

		/// <summary>
		/// Checks that the spots around a chest start in front of it and run all the way around, RingOut from it on the
		/// floor under it
		/// </summary>
		[Fact]
		public void RingRunsAroundTheThingOnTheFloor()
		{
			Vector3 at = new Vector3(5f, 43.2f, 9f);
			List<Vector3> spots = StandRules.RingSpots(at, Vector3.forward, 41.2f);
			Assert.Equal(12, spots.Count);
			Assert.Equal(0f, Vector3.Distance(new Vector3(5f, 41.2f, 9f + StandRules.RingOut), spots[0]), 3);
			Assert.Equal(0f, Vector3.Distance(new Vector3(5f, 41.2f, 9f - StandRules.RingOut), spots[11]), 3);
			foreach (Vector3 spot in spots)
			{
				Assert.Equal(StandRules.RingOut, Utils.DistanceXZ(at, spot), 3);
				Assert.Equal(41.2f, spot.y, 3);
			}
		}

		/// <summary>
		/// Checks that the floor is looked for at each drop under a feast when only its table's top was found, leaving out
		/// the heights of floors found already and never looking level with the feast
		/// </summary>
		[Fact]
		public void FloorIsLookedForUnderATabletop()
		{
			float[] drops = { 0f, 1f, 2f, 3f };
			Assert.Equal(new List<float> { 47.5f, 46.5f, 45.5f }, StandRules.LowerFloors(48.5f, drops, new List<float> { 48.7f }, 0.5f));
			Assert.Equal(new List<float> { 46.5f, 45.5f }, StandRules.LowerFloors(48.5f, drops, new List<float> { 48.7f, 47.7f }, 0.5f));
			Assert.Equal(new List<float> { 47.5f, 46.5f, 45.5f }, StandRules.LowerFloors(48.5f, drops, new List<float>(), 0.5f));
		}

		/// <summary>
		/// Checks that a spot around a feast on a city barracks' long table, a meter under the feast, takes the floor just
		/// past the table's edge as its own
		/// </summary>
		[Fact]
		public void FloorBesideALongTableIsFoundFromUnderIt()
		{
			Vector3 feast = new Vector3(5779f, 48.5f, 2148.5f);
			Vector3 floor = new Vector3(5779f, 47.7f, 2149.9f);
			float height = StandRules.LowerFloors(feast.y, new[] { 0f, 1f }, new List<float> { 48.7f }, 0.5f)[0];
			Assert.Contains(StandRules.RingSpots(feast, Vector3.forward, height), (Vector3 spot) => StandRules.OnFloor(spot, floor, 0.5f));
		}

		/// <summary>
		/// Checks that the floor past the open leaf of the gate at the end of a city barracks' long table is found from
		/// the farther spots around the feast there, as none of the nearer ones has floor
		/// </summary>
		[Fact]
		public void FloorPastAnOpenGateIsFoundFromFartherOut()
		{
			Vector3 feast = new Vector3(4248.5f, 42.7f, -1422.7f);
			Vector3 floor = new Vector3(4249.9f, 42f, -1421.6f);
			float height = StandRules.LowerFloors(feast.y, new[] { 0f, 1f }, new List<float> { 43f }, 0.5f)[0];
			Assert.DoesNotContain(StandRules.RingSpots(feast, Vector3.forward, height), (Vector3 spot) => StandRules.OnFloor(spot, floor, 0.5f));
			Assert.Contains(StandRules.RingSpots(feast, Vector3.forward, height, StandRules.RingFar), (Vector3 spot) => StandRules.OnFloor(spot, floor, 0.5f));
		}

		/// <summary>
		/// Checks that a house's floor is the patch most samples lie on, even when the first sample is on a smaller one,
		/// like the niche between a Cookhouse's hearths and its wall, and that no samples give no floor
		/// </summary>
		/// <param name="patches">The patch each sample is on, a letter each</param>
		/// <param name="expected">The sample it should give</param>
		[Theory]
		[InlineData("", -1)]
		[InlineData("a", 0)]
		[InlineData("nffff", 1)]
		[InlineData("nnfffo", 2)]
		[InlineData("ab", 0)]
		public void FloorIsTheLargestPatch(string patches, int expected)
		{
			Assert.Equal(expected, StandRules.LargestPatch(patches.Length, (int first, int other) => patches[first] == patches[other]));
		}

		/// <summary>
		/// Checks that the samples stop being compared once a patch holds more than half of them
		/// </summary>
		[Fact]
		public void FloorStopsAtAMajority()
		{
			int compared = 0;
			int largest = StandRules.LargestPatch(16, (int first, int other) =>
			{
				compared++;
				return(true);
			});
			Assert.Equal(0, largest);
			Assert.Equal(8, compared);
		}

		/// <summary>
		/// Checks that a mead on the shelf over a city Brewery's chests, whose top has its own navmesh, is looked for from
		/// the floor in front of the chests, and not from the shelf again
		/// </summary>
		[Fact]
		public void FloorInFrontOfAShelfIsFoundFromLootOnIt()
		{
			Vector3 mead = new Vector3(5792.3f, 48.9f, 2245.1f);
			Vector3 floor = new Vector3(5791f, 47.7f, 2245.1f);
			List<float> heights = StandRules.LowerFloors(mead.y, new[] { 0f, 1f, 2f, 3f }, new List<float> { 48.9f }, 0.5f);
			Assert.Equal(3, heights.Count);
			List<Vector3> spots = StandRules.RingSpots(mead, Vector3.left, heights[0]);
			Assert.True(StandRules.OnFloor(spots[0], floor, 0.5f));
			Assert.DoesNotContain(spots, (Vector3 spot) => StandRules.OnFloor(spot, new Vector3(spot.x, 48.9f, spot.z), 0.5f));
		}

		/// <summary>
		/// Checks that a station between two hearths is cooked at from its own, the one whose middle is nearer
		/// </summary>
		[Fact]
		public void StationIsOverTheNearerFire()
		{
			Assert.True(FireSafety.NearerFire(HearthStation, StationHearth, OtherHearth));
			Assert.False(FireSafety.NearerFire(HearthStation, OtherHearth, StationHearth));
		}

		/// <summary>
		/// Checks that of the sides a cook tries at a station between two hearths, its own and the next two turning one
		/// way are too near the other hearth's flames, while the one a quarter turn around, out in the room, is clear of
		/// both
		/// </summary>
		[Fact]
		public void CookAtTwoHearthsStandsClearOfBoth()
		{
			List<Vector3> sides = FireSafety.SpotSides(FireSafety.StationSide(HearthStation, Vector3.zero, StationHearth));
			foreach (int blocked in new[] { 0, 1, 3 })
			{
				Vector3 near = FireSafety.SpotOn(sides[blocked], HearthStation, StationHearth, HearthFlames);
				Assert.True(FireSafety.WithinFlames(near, OtherHearth, HearthFlames, HearthTop, PathMargin));
			}
			Vector3 spot = FireSafety.SpotOn(sides[5], HearthStation, StationHearth, HearthFlames);
			Assert.False(FireSafety.WithinFlames(spot, OtherHearth, HearthFlames, HearthTop, PathMargin));
			Assert.False(FireSafety.WithinFlames(spot, StationHearth, HearthFlames, HearthTop, PathMargin));
			Assert.True(spot.z < StationHearth.z - HearthFlames);
		}
	}
}
