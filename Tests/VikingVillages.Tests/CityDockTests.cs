using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the stone path from a city's gate down to its dock - which gate it starts at and the ground it paves
	/// </summary>
	public class CityDockTests
	{
		/// <summary>
		/// Makes walls 100 meters across with a gate in the middle of each side
		/// </summary>
		/// <returns>The walls, their gates north, east, south and west</returns>
		private static CityWalls.Plan Walls()
		{
			return(new CityWalls.Plan
			{
				Line = CityLayout.Box.Of(new Vector2(-50f, -50f), new Vector2(50f, 50f)),
				Gates = new[] { new Vector2(0f, 50f), new Vector2(50f, 0f), new Vector2(0f, -50f), new Vector2(-50f, 0f) }
			});
		}

		[Fact]
		public void StartsAtTheGateNearestTheDock()
		{
			CityWalls.Plan walls = Walls();
			Assert.Equal(1, CityDock.NearestGate(walls, 10f, new Vector2(120f, 30f)));
			Assert.Equal(2, CityDock.NearestGate(walls, 10f, new Vector2(-20f, -150f)));
			Assert.Equal(3, CityDock.NearestGate(walls, 10f, new Vector2(-90f, 10f)));
		}

		[Fact]
		public void TheMoatsEdgeIsItsFarthestSide()
		{
			Assert.Equal(60f, CityDock.Edge(CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(30f, 20f)), 10f));
			Assert.Equal(75f, CityDock.Edge(CityLayout.Box.Of(new Vector2(-10f, -40f), new Vector2(30f, 65f)), 10f));
		}

		[Fact]
		public void PavesAlongThePath()
		{
			List<Vector2> path = new List<Vector2> { new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 10f) };
			Assert.True(CityDock.OnPath(new Vector2(5f, 1.4f), path, CityDock.PathHalf));
			Assert.True(CityDock.OnPath(new Vector2(11.4f, 6f), path, CityDock.PathHalf));
			Assert.False(CityDock.OnPath(new Vector2(5f, 2f), path, CityDock.PathHalf));
			Assert.False(CityDock.OnPath(new Vector2(5f, 5f), path, CityDock.PathHalf));
			Assert.True(CityDock.OnPath(new Vector2(0.5f, 0.5f), new List<Vector2> { Vector2.zero }, CityDock.PathHalf));
		}
	}
}
