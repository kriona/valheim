using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what's worked out from a city's walls once they're laid out - the ground its towers stand on
	/// </summary>
	public class CityWallsTests
	{
		/// <summary>
		/// Checks that each tower's footprint lies around its middle, turned the way the tower is, and that the walls'
		/// other pieces have none
		/// </summary>
		[Fact]
		public void FindsEachTowersTurnedFootprint()
		{
			CityWalls.Plan walls = new CityWalls.Plan();
			walls.Pieces.Add(new CityWalls.Placed { Kind = CityWalls.Kind.Tower, Position = new Vector2(10f, 20f), Yaw = 0f });
			walls.Pieces.Add(new CityWalls.Placed { Kind = CityWalls.Kind.Wall, Position = new Vector2(0f, 0f), Yaw = 0f });
			walls.Pieces.Add(new CityWalls.Placed { Kind = CityWalls.Kind.Tower, Position = new Vector2(-10f, 20f), Yaw = 90f });
			walls.Pieces.Add(new CityWalls.Placed { Kind = CityWalls.Kind.Tower, Position = new Vector2(-10f, -20f), Yaw = -180f });
			List<CityLayout.Box> towers = CityWalls.TowerFootprints(walls, new Vector2(3f, 5f));
			Assert.Equal(3, towers.Count);
			Assert.Equal(new Vector2(7f, 15f), towers[0].Min);
			Assert.Equal(new Vector2(13f, 25f), towers[0].Max);
			Assert.Equal(new Vector2(-15f, 17f), towers[1].Min);
			Assert.Equal(new Vector2(-5f, 23f), towers[1].Max);
			Assert.Equal(new Vector2(-13f, -25f), towers[2].Min);
			Assert.Equal(new Vector2(-7f, -15f), towers[2].Max);
			Assert.True(towers[1].Contains(new Vector2(-14f, 22f)));
			Assert.False(towers[1].Contains(new Vector2(-12f, 24f)));
		}
	}
}
