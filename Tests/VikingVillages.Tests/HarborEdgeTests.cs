using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the barrier at the edges of a harbor's decks (see HarborEdge) - who it lets through to a boat, how deep the
	/// shore can be to wade, where a deck is looked for, and how the water is marked on the navmesh
	/// </summary>
	public class HarborEdgeTests
	{
		/// <summary>
		/// Checks that the barrier lets through those boarding, aboard or swimming back to a boat, only lifts out of the
		/// water those getting off one, and holds everyone else
		/// </summary>
		/// <param name="crossing">How far along crossing the sea one is</param>
		/// <param name="keeping">What the barrier does with them</param>
		[Theory]
		[InlineData((int)Crossing.None, (int)HarborEdge.Keeping.Held)]
		[InlineData((int)Crossing.Gathering, (int)HarborEdge.Keeping.Held)]
		[InlineData((int)Crossing.Building, (int)HarborEdge.Keeping.Held)]
		[InlineData((int)Crossing.Boarding, (int)HarborEdge.Keeping.Free)]
		[InlineData((int)Crossing.Landing, (int)HarborEdge.Keeping.Lifted)]
		[InlineData((int)Crossing.Aboard, (int)HarborEdge.Keeping.Free)]
		[InlineData((int)Crossing.Wrecked, (int)HarborEdge.Keeping.Held)]
		[InlineData((int)Crossing.Breaking, (int)HarborEdge.Keeping.Held)]
		[InlineData((int)Crossing.Overboard, (int)HarborEdge.Keeping.Free)]
		[InlineData((int)Crossing.Passenger, (int)HarborEdge.Keeping.Free)]
		public void LetsBoatCrewsThrough(int crossing, int keeping)
		{
			Assert.Equal((HarborEdge.Keeping)keeping, HarborEdge.KeepingOf((Crossing)crossing));
		}

		/// <summary>
		/// Checks that the shore can be waded out to WadeDepth and no deeper
		/// </summary>
		[Fact]
		public void WadesAtTheShore()
		{
			Assert.False(HarborEdge.Deep(31f, 30f));
			Assert.False(HarborEdge.Deep(30f - HarborEdge.WadeDepth + 0.01f, 30f));
			Assert.True(HarborEdge.Deep(30f - HarborEdge.WadeDepth - 0.01f, 30f));
		}

		/// <summary>
		/// Checks that a corpse lies on a deck only on top of one that's over the calm water at 30 meters - not floating
		/// under it, nor over a piece in the water, however high a wave lifts it
		/// </summary>
		/// <param name="body">How high the middle of the corpse is</param>
		/// <param name="deck">How high the top of what's under or by it is</param>
		/// <param name="lies">Whether it lies on it</param>
		[Theory]
		[InlineData(31.2f, 31f, true)]
		[InlineData(30.9f, 31f, true)]
		[InlineData(30.7f, 31f, false)]
		[InlineData(30f, 31f, false)]
		[InlineData(29.9f, 29.5f, false)]
		[InlineData(31f, 29.5f, false)]
		[InlineData(30.2f, 30.1f, false)]
		public void CorpsesLieOnlyOnTopOfDecksOverTheWater(float body, float deck, bool lies)
		{
			Assert.Equal(lies, HarborEdge.OnTopOf(body, deck, 30f));
		}

		/// <summary>
		/// Checks that a deck is looked for nearest first, from the point itself out to as far as asked
		/// </summary>
		[Fact]
		public void LooksNearestFirst()
		{
			List<float> distances = HarborEdge.Around(40f).Select((Vector2 offset) => offset.magnitude).ToList();
			Assert.Equal(0f, distances[0]);
			for (int i = 1; i < distances.Count; i++)
			{
				Assert.True(distances[i] >= distances[i - 1] - 0.001f);
			}
			Assert.InRange(distances[distances.Count - 1], 38f, 40.001f);
		}

		/// <summary>
		/// Checks that marked squares side by side are joined, up to both ends of the row
		/// </summary>
		[Fact]
		public void JoinsMarkedSquares()
		{
			Assert.Equal(new[] { new Vector2Int(0, 1), new Vector2Int(3, 3), new Vector2Int(5, 6) }, HarborEdge.Runs(new[] { true, true, false, true, false, true, true }));
			Assert.Empty(HarborEdge.Runs(new[] { false, false }));
		}

		/// <summary>
		/// Checks that one put back at an edge stops moving off it and falling, and keeps moving along it
		/// </summary>
		[Fact]
		public void StopsMovingOffTheEdge()
		{
			Vector3 moved = CityMoat.StopAway(new Vector3(3f, -5f, 2f), new Vector3(-0.4f, 0.2f, 0f));
			Assert.Equal(0f, moved.x, 3);
			Assert.Equal(0f, moved.y, 3);
			Assert.Equal(2f, moved.z, 3);
			Assert.Equal(new Vector3(-3f, -5f, 2f), CityMoat.StopAway(new Vector3(-3f, -5f, 2f), new Vector3(-0.4f, 0f, 0f)));
		}
	}
}
