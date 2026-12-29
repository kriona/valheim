using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests finding a spot on a shore for the Gate and the Roost, on made-up ground
	/// </summary>
	public class HarborSiteTests
	{
		private const float Water = 30f;
		private const float Deck = Water + HarborDeck.DeckAbove;

		/// <summary>
		/// Lays out the Gate joined to the Roost
		/// </summary>
		/// <returns>The layout</returns>
		private static HarborTryLayout Harbor()
		{
			return(HarborTryLayout.Make(HarborTryCommand.ReadParts("Gate"), HarborTryCommand.ReadParts("Roost"), HarborTryCommand.ReadParts("Bridge"), (string text) => false));
		}

		/// <summary>
		/// Gives the height of a beach that slopes down into the sea one way, level with the water through 0
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="sea">The way out to sea</param>
		/// <returns>The height</returns>
		private static float Beach(Vector3 point, Vector3 sea)
		{
			return(Water - Mathf.Clamp(Vector3.Dot(point, sea) * 0.1f, -1.5f, 12f));
		}

		/// <summary>
		/// Checks that on a beach the harbor heads out to sea, its decks over the water and its stairs down on dry ground
		/// near the player, whichever way the sea is and wherever the player looks
		/// </summary>
		/// <param name="seaYaw">The way out to sea, in degrees</param>
		/// <param name="faceYaw">The way the player faces</param>
		[Theory]
		[InlineData(0f, 0f)]
		[InlineData(90f, 90f)]
		[InlineData(135f, 135f)]
		[InlineData(200f, 180f)]
		[InlineData(0f, 180f)]
		public void StandsOnABeach(float seaYaw, float faceYaw)
		{
			Vector3 sea = Way(seaYaw);
			Vector3 player = sea * -10f;
			HarborTryLayout layout = Harbor();
			System.Func<Vector3, float?> ground = (Vector3 point) => Beach(point, sea);
			Assert.True(HarborSite.OnShore(layout, ground, ground, new List<Vector3> { player }, player, Way(faceYaw), Water, Deck, out Vector3 origin, out Quaternion turn));
			Assert.Equal(Deck, origin.y);
			Assert.True(Vector3.Dot(turn * Vector3.back, sea) > 0.7f);
			foreach (VillageBlueprints.Part part in layout.Parts)
			{
				Vector3 spot = origin + turn * part.Position;
				Assert.True(part.Position.z > layout.Shore || Beach(spot, sea) < Water);
			}
			Assert.Null(layout.CarryStairsOn((Vector3 spot) => Beach(origin + turn * spot, sea) - origin.y, out List<VillageBlueprints.Part> added));
			Assert.All(added.FindAll((VillageBlueprints.Part part) => !HarborTryLayout.IsPillar(part)), (VillageBlueprints.Part stair) => Assert.InRange(origin.y + stair.Position.y, Water - 0.1f, Deck));
			foreach (HarborStairs stair in HarborStairs.Find(layout.Parts))
			{
				Vector3 foot = origin + turn * stair.Next;
				Assert.InRange(Beach(foot, sea), Water - 0.3f, Deck);
				foot.y = player.y;
				Assert.InRange(Vector3.Distance(foot, player), 0f, HarborSite.Reach + 5f);
			}
			Assert.False(HarborTryLayout.Covers(player, origin, turn, layout.Min, layout.Max));
		}

		/// <summary>
		/// Checks that nothing is found with no shore near - out at sea, inland, on cliffs higher than the deck or where
		/// the ground hasn't loaded
		/// </summary>
		[Fact]
		public void FindsNothingWithNoShore()
		{
			System.Func<Vector3, float?>[] grounds =
			{
				(Vector3 point) => Water - 10f,
				(Vector3 point) => Water + 1f,
				(Vector3 point) => ((point.z < 0f) ? Water + 8f : Water - 8f),
				(Vector3 point) => null
			};
			foreach (System.Func<Vector3, float?> ground in grounds)
			{
				Assert.False(HarborSite.OnShore(Harbor(), ground, ground, new List<Vector3>(), Vector3.zero, Vector3.forward, Water, Deck, out _, out _));
			}
		}

		/// <summary>
		/// Checks that a layout with no stairs down to land is never put on the shore
		/// </summary>
		[Fact]
		public void OnlyStairsNeedAShore()
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Base_3x3"), null, (string text) => false);
			System.Func<Vector3, float?> ground = (Vector3 point) => Beach(point, Vector3.forward);
			Assert.False(HarborSite.OnShore(layout, ground, ground, new List<Vector3>(), Vector3.back * 10f, Vector3.forward, Water, Deck, out _, out _));
		}

		/// <summary>
		/// Checks that it stands clear of what's already built, moving along the beach
		/// </summary>
		[Fact]
		public void KeepsClearOfWhatsBuilt()
		{
			Vector3 player = Vector3.back * 10f;
			System.Func<Vector3, float?> ground = (Vector3 point) => Beach(point, Vector3.forward);
			HarborTryLayout layout = Harbor();
			Assert.True(HarborSite.OnShore(layout, ground, ground, new List<Vector3>(), player, Vector3.forward, Water, Deck, out Vector3 first, out Quaternion firstTurn));
			Vector3 built = first + firstTurn * ((layout.Min + layout.Max) / 2f);
			Assert.True(HarborSite.OnShore(layout, ground, ground, new List<Vector3> { built }, player, Vector3.forward, Water, Deck, out Vector3 second, out Quaternion secondTurn));
			Assert.True(Vector3.Distance(first, second) > 1f);
			Assert.False(HarborTryLayout.Covers(built, second, secondTurn, layout.Min, layout.Max));
		}

		/// <summary>
		/// Checks that the stairs never come down with a cliff behind them, whether it's ground or a rock standing on it -
		/// with one behind the beach by the player, they come down farther along where there's none, and nowhere when it
		/// runs on past their reach
		/// </summary>
		/// <param name="rock">Whether the cliff is a rock</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void KeepsClearOfCliffs(bool rock)
		{
			Vector3 player = new Vector3(-10f, 0f, -5f);
			HarborTryLayout layout = Harbor();
			foreach (float end in new[] { 5f, 200f })
			{
				System.Func<Vector3, float?> beach = (Vector3 point) => Beach(point, Vector3.forward);
				System.Func<Vector3, float?> cliff = (Vector3 point) => Beach(point, Vector3.forward) + ((point.z < -6f && point.x < end) ? 10f : 0f);
				bool found = HarborSite.OnShore(layout, (rock ? beach : cliff), cliff, new List<Vector3>(), player, Vector3.forward, Water, Deck, out Vector3 origin, out Quaternion turn);
				Assert.Equal(end < 100f, found);
				if (found)
				{
					Vector3 foot = origin + turn * HarborStairs.Find(layout.Parts)[1].Next;
					foot.y = 0f;
					Assert.False(float.IsInfinity(HarborLanding.Rise(cliff, foot, turn * Vector3.forward, Water - 1f)));
				}
			}
		}

		/// <summary>
		/// Checks that flatter ground farther off is picked over rougher ground by the player
		/// </summary>
		[Fact]
		public void PicksTheFlattestShore()
		{
			System.Func<Vector3, float?> ground = (Vector3 point) => ((point.z >= 0f) ? Water - Mathf.Min(12f, point.z * 0.3f) : Water - point.z * ((point.x < 10f) ? 0.4f : 0.05f));
			HarborTryLayout layout = Harbor();
			Assert.True(HarborSite.OnShore(layout, ground, ground, new List<Vector3>(), new Vector3(-10f, 0f, -5f), Vector3.forward, Water, Deck, out Vector3 origin, out Quaternion turn));
			Assert.True((origin + turn * HarborStairs.Find(layout.Parts)[1].Next).x > 10f);
		}

		/// <summary>
		/// Works out the level way a compass angle points
		/// </summary>
		/// <param name="yaw">The angle from z, in degrees</param>
		/// <returns>The way, 1 long</returns>
		private static Vector3 Way(float yaw)
		{
			return(new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad)));
		}
	}
}
