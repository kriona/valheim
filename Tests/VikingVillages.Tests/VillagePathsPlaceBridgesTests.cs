using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the bridges a Swamp village's vikings build out to places they'd swim to - where a swim starts and ends, the
	/// way a bridge finds to the village's dry ground, how its stairs, floors and poles are laid out, and how it's noted
	/// </summary>
	public class VillagePathsPlaceBridgesTests
	{
		/// <summary>
		/// The water's height in the tests, how deep a viking can wade, and how high a deck stands, in meters
		/// </summary>
		private const float Water = 0f;
		private const float Wade = 1.2f;
		private const float Deck = 0.5f;

		/// <summary>
		/// A list of no houses
		/// </summary>
		private static readonly List<VillagePaths.House> noHouses = new List<VillagePaths.House>();

		/// <summary>
		/// Makes a grid of ground 50 meters each way - the village's dry ground east of x 30, shallows around a hut west
		/// of x 20, and deep water between
		/// </summary>
		/// <param name="islet">True for a dry islet in the deep water, nearer the hut than the village is</param>
		/// <returns>The grid</returns>
		private static VillagePaths.Grid Swamp(bool islet)
		{
			return(new VillagePaths.Grid(Vector3.zero, new Vector3(50f, 0f, 50f), Water, (Vector3 point) => Ground(point, islet)));
		}

		/// <summary>
		/// Gives the ground's height in the swamp
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="islet">True with the dry islet</param>
		/// <returns>The height</returns>
		private static float Ground(Vector3 point, bool islet)
		{
			if (point.x >= 30f)
			{
				return(1f);
			}
			if (islet && point.x >= 22f && point.x <= 26f && point.z >= 23f && point.z <= 27f)
			{
				return(1f);
			}
			return((point.x < 20f) ? -0.5f : -3f);
		}

		/// <summary>
		/// Checks that the swim on a way is found from the last spot it's walked from to the first it's walked from again,
		/// taking in an islet between two swims
		/// </summary>
		[Fact]
		public void FindsWhereASwimStartsAndEnds()
		{
			List<Vector3> way = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(20f, 0f, 0f) };
			Assert.True(VillagePaths.FindSwim(way, 1f, (Vector3 spot) => (spot.x > 4.5f && spot.x < 8.5f) || (spot.x > 11.5f && spot.x < 15.5f), out Vector3 near, out Vector3 far));
			Assert.Equal(4f, near.x, 3);
			Assert.Equal(16f, far.x, 3);
		}

		/// <summary>
		/// Checks that no swim is found on a way that's walked throughout, or that starts or ends in the water
		/// </summary>
		[Fact]
		public void FindsNoSwimWithoutGroundAtBothEnds()
		{
			List<Vector3> way = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f) };
			Assert.False(VillagePaths.FindSwim(way, 1f, (Vector3 spot) => false, out Vector3 _, out Vector3 _));
			Assert.False(VillagePaths.FindSwim(way, 1f, (Vector3 spot) => spot.x < 5f, out Vector3 _, out Vector3 _));
			Assert.False(VillagePaths.FindSwim(way, 1f, (Vector3 spot) => spot.x > 5f, out Vector3 _, out Vector3 _));
		}

		/// <summary>
		/// Checks that a bridge runs on to the village's ground, around an islet that's nearer but that no one gets to
		/// without swimming
		/// </summary>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void RunsToTheVillagesGround(bool islet)
		{
			Assert.True(VillagePaths.FindPlaceBridgeRoute(Swamp(islet), new Vector3(19f, -0.5f, 25f), new Vector3(30f, 0f, 25f), noHouses, Wade, out List<Vector3> route, out string why), why);
			Assert.Equal(30f, route[route.Count - 1].x, 3);
			for (int i = 1; i < route.Count; i++)
			{
				for (float t = 0f; t <= 1f && route[i].x < 30f; t += 0.05f)
				{
					Assert.True(Ground(Vector3.Lerp(route[i - 1], route[i], t), islet) < Water, "Crosses the islet");
				}
			}
		}

		/// <summary>
		/// Checks that there's no bridge when the village's ground is farther than its reach, or when the place is joined
		/// to dry ground by shallows
		/// </summary>
		[Fact]
		public void GivesUpWithoutAWayAcross()
		{
			VillagePaths.Grid wide = new VillagePaths.Grid(Vector3.zero, new Vector3(60f, 0f, 10f), Water, (Vector3 point) => ((point.x >= 50f) ? 1f : ((point.x < 10f) ? -0.5f : -3f)));
			Assert.False(VillagePaths.FindPlaceBridgeRoute(wide, new Vector3(9f, -0.5f, 5f), new Vector3(50f, 0f, 5f), noHouses, Wade, out List<Vector3> _, out string far));
			Assert.NotNull(far);
			VillagePaths.Grid shallow = new VillagePaths.Grid(Vector3.zero, new Vector3(30f, 0f, 10f), Water, (Vector3 point) => ((point.x >= 20f) ? 1f : -0.5f));
			Assert.False(VillagePaths.FindPlaceBridgeRoute(shallow, new Vector3(9f, -0.5f, 5f), new Vector3(20f, 0f, 5f), noHouses, Wade, out List<Vector3> _, out string joined));
			Assert.NotNull(joined);
		}

		/// <summary>
		/// Checks that a bridge's stairs come up from the ground to its deck, as many as the ground's depth takes, with
		/// its floors starting where they end
		/// </summary>
		[Theory]
		[InlineData(-0.5f, 1)]
		[InlineData(-1.2f, 2)]
		[InlineData(0.3f, 0)]
		public void StairsReachTheGround(float ground, int stairs)
		{
			List<Vector3> route = new List<Vector3> { new Vector3(0f, ground, 0f), new Vector3(20f, 1f, 0f) };
			List<VillagePaths.PlaceBridgePart> parts = VillagePaths.PlaceBridgeParts(route, Deck);
			List<VillagePaths.PlaceBridgePart> steps = parts.FindAll((VillagePaths.PlaceBridgePart part) => part.Stair);
			Assert.Equal(stairs, steps.Count);
			float lowest = Deck - stairs * VillageDocks.StairDrop;
			Assert.True(lowest <= ground + VillagePaths.PlaceBridgeStep, "Too high to step up on from the ground");
			for (int i = 0; i < steps.Count; i++)
			{
				Assert.Equal(Deck - i * VillageDocks.StairDrop, steps[i].Spot.y, 3);
				Assert.Equal((stairs - i - 0.5f) * VillageDocks.StairRun, steps[i].Spot.x, 3);
			}
			VillagePaths.PlaceBridgePart first = parts.Find((VillagePaths.PlaceBridgePart part) => !part.Stair);
			Assert.Equal(stairs * VillageDocks.StairRun + VillagePaths.BoardwalkFloor / 2f, first.Spot.x, 3);
		}

		/// <summary>
		/// Checks that stairs longer than a bridge's first stretch reach back past where it starts, with its floors
		/// starting at the turn
		/// </summary>
		[Fact]
		public void StairsReachBackPastAShortStretch()
		{
			List<Vector3> route = new List<Vector3> { new Vector3(0f, -0.5f, 0f), new Vector3(1f, 0f, 0f), new Vector3(1f, 1f, 10f) };
			List<VillagePaths.PlaceBridgePart> parts = VillagePaths.PlaceBridgeParts(route, Deck);
			Assert.True(parts[0].Stair);
			Assert.Equal(0f, parts[0].Spot.x, 3);
			Assert.All(parts.GetRange(1, parts.Count - 1), (VillagePaths.PlaceBridgePart part) => Assert.Equal(1f, part.Spot.x, 3));
		}

		/// <summary>
		/// Checks that a bridge's first floor, every third one after it and its last stand on poles
		/// </summary>
		[Fact]
		public void StandsOnPolesEveryThirdFloorAndAtBothEnds()
		{
			List<Vector3> route = new List<Vector3> { new Vector3(0f, 0.3f, 0f), new Vector3(10f, 0.5f, 0f), new Vector3(10f, 1f, 6f) };
			List<VillagePaths.PlaceBridgePart> parts = VillagePaths.PlaceBridgeParts(route, Deck);
			Assert.Equal(8, parts.Count);
			for (int i = 0; i < parts.Count; i++)
			{
				Assert.Equal(i % 3 == 0 || i == parts.Count - 1, parts[i].OnPoles);
			}
		}

		/// <summary>
		/// Checks that bridges read back as they were noted, and that none are read from a village without any
		/// </summary>
		[Fact]
		public void ReadsBackWhatWasNoted()
		{
			VillagePaths.BuiltPlaceBridge bridge = new VillagePaths.BuiltPlaceBridge { Far = new Vector3(1f, 2f, 3f) };
			bridge.Pieces.Add(new Vector3(4f, 5f, 6f));
			bridge.Pieces.Add(new Vector3(7f, 8f, 9f));
			List<VillagePaths.BuiltPlaceBridge> read = VillagePaths.ReadPlaceBridges(VillagePaths.WritePlaceBridges(new List<VillagePaths.BuiltPlaceBridge> { bridge, new VillagePaths.BuiltPlaceBridge() }));
			Assert.Equal(2, read.Count);
			Assert.Equal(bridge.Far, read[0].Far);
			Assert.Equal(bridge.Pieces, read[0].Pieces);
			Assert.Empty(read[1].Pieces);
			Assert.Empty(VillagePaths.ReadPlaceBridges(null));
		}

		/// <summary>
		/// Checks that a bridge's pieces are left out of those a village's zones reach around, matched within the
		/// centimeter noted pieces are rounded to, and the rest are kept
		/// </summary>
		[Fact]
		public void LeavesBridgesOutOfTheZones()
		{
			VillagePaths.BuiltPlaceBridge bridge = new VillagePaths.BuiltPlaceBridge();
			bridge.Pieces.Add(new Vector3(20.004f, 0f, 0f));
			List<PieceRecord> pieces = new List<PieceRecord> { new PieceRecord { Position = Vector3.zero }, new PieceRecord { Position = new Vector3(20f, 0f, 0f) } };
			List<PieceRecord> left = VillagePaths.WithoutPlaceBridges(new List<VillagePaths.BuiltPlaceBridge> { bridge }, pieces);
			Assert.Single(left);
			Assert.Equal(Vector3.zero, left[0].Position);
			Assert.Same(pieces, VillagePaths.WithoutPlaceBridges(new List<VillagePaths.BuiltPlaceBridge>(), pieces));
		}
	}
}
