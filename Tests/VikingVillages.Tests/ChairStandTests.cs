using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where someone getting up from a chair tries to stand, and which floor they can stand on
	/// </summary>
	public class ChairStandTests
	{
		/// <summary>
		/// Checks that the spots are beside the seat, right then left, nearer first, and behind it last - never in front,
		/// where the table is
		/// </summary>
		[Fact]
		public void SpotsAreBesideThenBehind()
		{
			Vector3 seat = new Vector3(10f, 2f, 5f);
			List<Vector3> spots = ChairStand.Spots(seat, Vector3.right, Vector3.forward);
			Assert.Equal(5, spots.Count);
			Assert.True(spots[0].x > seat.x && spots[0].z == seat.z);
			Assert.True(spots[1].x < seat.x && spots[1].z == seat.z);
			Assert.True(spots[2].x > spots[0].x);
			Assert.True(spots[3].x < spots[1].x);
			Assert.True(spots[4].z < seat.z && spots[4].x == seat.x);
			foreach (Vector3 spot in spots)
			{
				Assert.True(spot.z <= seat.z);
				Assert.Equal(seat.y, spot.y);
			}
		}

		/// <summary>
		/// Checks that only a floor a little below the seat can be stood on - not a bench or table top level with it or
		/// above, nor ground off a drop
		/// </summary>
		[Fact]
		public void OnlyAFloorBelowTheSeatFits()
		{
			Assert.True(ChairStand.FloorFits(1.5f, 1f));
			Assert.True(ChairStand.FloorFits(1.5f, 0.1f));
			Assert.False(ChairStand.FloorFits(1.5f, 1.45f));
			Assert.False(ChairStand.FloorFits(1.5f, 2f));
			Assert.False(ChairStand.FloorFits(1.5f, -0.5f));
		}
	}
}
