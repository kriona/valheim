using System;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when the nearest navmesh is over a viking's head, and which way it walks out from under a deck
	/// </summary>
	public class UnderDeckTests
	{
		/// <summary>
		/// The water's height, the underside of a dock's deck over it, how far the deck reaches either side of its
		/// middle at x 0, the most water a viking wades in and the room its body needs, in meters
		/// </summary>
		private const float Water = 30f;
		private const float Underside = 30.9f;
		private const float HalfWidth = 2f;
		private const float DeepestWade = 1.1f;
		private const float Body = 1.8f;

		/// <summary>
		/// Looks for the way out for a viking under a deck that runs along z
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="ground">The ground's height by x and z</param>
		/// <param name="spot">Set to the spot picked</param>
		/// <param name="ends">Set to what ended the ways that lead nowhere</param>
		/// <param name="blocked">Checks whether something like a pole stands at a spot, or null for nothing</param>
		/// <param name="good">Checks whether an open spot is one to walk on from, or null for all of them</param>
		/// <param name="halfWidth">How far the deck reaches either side of its middle, in meters</param>
		/// <returns>True when there's a way out</returns>
		private static bool Look(Vector3 feet, Func<float, float, float> ground, out Vector3 spot, out UnderDeck.Ends ends, Func<Vector3, bool> blocked = null, Func<Vector3, bool> good = null, float halfWidth = HalfWidth)
		{
			Func<Vector3, bool> open = (Vector3 at) => Mathf.Abs(at.x) >= halfWidth + 0.4f;
			Func<Vector3, bool> room = (Vector3 at) => (Mathf.Abs(at.x) > halfWidth || Underside - at.y >= Body) && (blocked == null || !blocked(at));
			return(UnderDeck.WayOut(feet, Water, ground, (Vector3 at) => Water - at.y > DeepestWade, room, open, (Vector3 at) => good == null || good(at), out spot, out ends));
		}

		/// <summary>
		/// Checks that a dock's deck counts as over the head of a viking in the shallows under it, and a floor at its feet
		/// or a step up doesn't
		/// </summary>
		[Fact]
		public void OverheadOnlyWellOverTheFeet()
		{
			Assert.True(UnderDeck.Overhead(29f, 31.06f));
			Assert.False(UnderDeck.Overhead(29f, 29f));
			Assert.False(UnderDeck.Overhead(29f, 30f));
			Assert.False(UnderDeck.Overhead(31f, 29f));
		}

		/// <summary>
		/// Checks that a path starting on a dock's stairs or deck is out of reach of a swimmer and of a viking standing
		/// under it, and one starting on the water, the bank or a stair it stands on isn't
		/// </summary>
		/// <param name="feet">The height of the viking's feet</param>
		/// <param name="swimming">Whether it swims</param>
		/// <param name="start">The height the path starts at</param>
		/// <param name="ground">The ground's height there</param>
		/// <param name="expected">Whether it's out of reach</param>
		[Theory]
		// Swimming beside the stairs, and under the deck on a wave
		[InlineData(28.2f, true, 30.3f, 27f, true)]
		[InlineData(29.6f, true, 31f, 27f, true)]
		// Swimming in the open, and by a steep bank
		[InlineData(28.2f, true, 30f, 27f, false)]
		[InlineData(28.2f, true, 30.6f, 30.5f, false)]
		// Standing under the deck in the shallows, and on the stairs on its way up
		[InlineData(29f, false, 31f, 29f, true)]
		[InlineData(30.3f, false, 30.3f, 27f, false)]
		public void StartsOutOfReachOnADeckOverTheWater(float feet, bool swimming, float start, float ground, bool expected)
		{
			Assert.Equal(expected, UnderDeck.StartsOutOfReach(feet, swimming, start, Water + 0.2f, ground));
		}

		/// <summary>
		/// Checks that a viking on level ground comes out at the nearer side, clear of the deck's edge
		/// </summary>
		[Fact]
		public void LevelGroundTakesTheNearerSide()
		{
			Assert.True(Look(new Vector3(1f, 29f, 0f), (float x, float z) => 29f, out Vector3 spot, out UnderDeck.Ends _));
			Assert.InRange(spot.x, HalfWidth + 0.4f, HalfWidth + 0.7f);
			Assert.Equal(29f, spot.y, 3);
		}

		/// <summary>
		/// Checks that a viking comes out toward the shore rather than the nearer side out in deeper water
		/// </summary>
		[Fact]
		public void ShoreSideBeatsTheNearerSide()
		{
			Assert.True(Look(new Vector3(0.25f, 29f, 0f), (float x, float z) => 29f - x * 0.03f, out Vector3 spot, out UnderDeck.Ends _));
			Assert.True(spot.x < 0f);
		}

		/// <summary>
		/// Checks that a viking never goes where it would have to swim, taking the side it can wade even when it's farther
		/// </summary>
		[Fact]
		public void NeverThroughDeepWater()
		{
			Assert.True(Look(new Vector3(1.5f, 29f, 0f), (float x, float z) => (x > 1.6f) ? 28.8f : 29f, out Vector3 spot, out UnderDeck.Ends ends));
			Assert.True(spot.x < 0f);
			Assert.True(ends.Deep > 0);
		}

		/// <summary>
		/// Checks that a viking stays when every way out is too deep to wade
		/// </summary>
		[Fact]
		public void StaysWithDeepWaterAllAround()
		{
			Vector3 feet = new Vector3(0f, 29f, 0f);
			Assert.False(Look(feet, (float x, float z) => (Mathf.Abs(x) > 1f || Mathf.Abs(z) > 1f) ? 28.8f : 29f, out Vector3 spot, out UnderDeck.Ends ends));
			Assert.Equal(feet, spot);
			Assert.Equal(UnderDeck.Sides, ends.Deep);
		}

		/// <summary>
		/// Checks that a viking doesn't take a bank that rises until there's no room under the deck
		/// </summary>
		[Fact]
		public void RisingBankLeavesNoRoom()
		{
			Assert.True(Look(new Vector3(0f, 29f, 0f), (float x, float z) => 29f + Mathf.Max(0f, x) * 0.2f, out Vector3 spot, out UnderDeck.Ends ends));
			Assert.True(spot.x < 0f);
			Assert.True(ends.NoRoom > 0);
		}

		/// <summary>
		/// Checks that a viking goes around a pole on its way
		/// </summary>
		[Fact]
		public void GoesAroundAPole()
		{
			Func<Vector3, bool> pole = (Vector3 at) => at.x > 1f && at.x < 2f && Mathf.Abs(at.z) < 0.3f;
			Assert.True(Look(new Vector3(0.5f, 29f, 0f), (float x, float z) => 29f, out Vector3 spot, out UnderDeck.Ends ends, pole));
			Assert.True(spot.x > 0f);
			Assert.True(Mathf.Abs(spot.z) > 0.3f);
			Assert.True(ends.NoRoom > 0);
		}

		/// <summary>
		/// Checks that a drop too steep to walk down ends a way
		/// </summary>
		[Fact]
		public void DropEndsAWay()
		{
			Assert.True(Look(new Vector3(1f, 29.05f, 0f), (float x, float z) => (x > 1.5f) ? 29.05f - UnderDeck.StepMost - 0.1f : 29.05f, out Vector3 spot, out UnderDeck.Ends ends));
			Assert.True(spot.x < 0f);
			Assert.True(ends.Steep > 0);
		}

		/// <summary>
		/// Checks that a viking passes over open spots that are no good, like ones off the navmesh, trying only OpenTries
		/// of them on each way
		/// </summary>
		[Fact]
		public void TriesFewOpenSpots()
		{
			int tried = 0;
			Func<Vector3, bool> none = (Vector3 at) =>
			{
				tried++;
				return(false);
			};
			Assert.False(Look(new Vector3(0f, 29f, 0f), (float x, float z) => 29f, out Vector3 _, out UnderDeck.Ends ends, null, none));
			Assert.True(ends.NoGood > 0);
			Assert.InRange(tried, 1, UnderDeck.Sides * UnderDeck.OpenTries);
		}

		/// <summary>
		/// Checks that a viking stays when the deck reaches farther than it looks
		/// </summary>
		[Fact]
		public void StaysUnderAWideDeck()
		{
			Assert.False(Look(new Vector3(0f, 29f, 0f), (float x, float z) => 29f, out Vector3 _, out UnderDeck.Ends ends, null, null, 10f));
			Assert.Equal(UnderDeck.Sides, ends.Covered);
		}
	}
}
