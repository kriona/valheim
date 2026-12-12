using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a city's standing stone goes - the roomiest spot it fits, clear of everything by CityStone.Clearance,
	/// or nowhere when no spot has room
	/// </summary>
	public class CityStoneTests
	{
		/// <summary>
		/// Checks that the stone takes the spot farthest from everything, the way round that leaves it the most room
		/// </summary>
		[Fact]
		public void TakesTheRoomiestSpot()
		{
			CityStone.Obstacles obstacles = new CityStone.Obstacles();
			obstacles.Inside = CityLayout.Box.Of(new Vector2(-30f, -30f), new Vector2(30f, 30f));
			obstacles.Boxes.Add(CityLayout.Box.Of(new Vector2(-30f, -30f), new Vector2(0f, 30f)));
			Assert.True(CityStone.Find(obstacles, out CityStone.Spot spot));
			// Halfway between the building and the far edge, its narrow side across
			Assert.False(spot.Turned);
			Assert.Equal(15f, spot.Center.x, 3);
			Assert.Equal(15f - CityStone.ClearHalf(false).x, spot.Room, 3);
		}

		/// <summary>
		/// Checks that a stretch of ground too small for the stone and Clearance around it either way round gets none
		/// </summary>
		[Fact]
		public void NoStoneWithoutRoom()
		{
			CityStone.Obstacles obstacles = new CityStone.Obstacles();
			float half = CityStone.ClearHalf(false).y + CityStone.Clearance - 0.5f;
			obstacles.Inside = CityLayout.Box.Of(new Vector2(-half, -half), new Vector2(half, half));
			Assert.False(CityStone.Find(obstacles, out CityStone.Spot spot));
		}

		/// <summary>
		/// Checks that the stone keeps Clearance from a path running through the middle of its ground, past how far the
		/// path reaches each side
		/// </summary>
		[Fact]
		public void KeepsClearOfPaths()
		{
			CityStone.Obstacles obstacles = new CityStone.Obstacles();
			obstacles.Inside = CityLayout.Box.Of(new Vector2(-20f, -20f), new Vector2(20f, 20f));
			obstacles.Paths.Add(new CityStone.Path { From = new Vector2(0f, -20f), To = new Vector2(0f, 20f), Half = 1f });
			Assert.True(CityStone.Find(obstacles, out CityStone.Spot spot));
			CityLayout.Box ground = CityLayout.Box.Around(spot.Center, CityStone.ClearHalf(spot.Turned));
			float clear = 1f + CityStone.Clearance - 0.001f;
			Assert.True(ground.Min.x >= clear || ground.Max.x <= -clear);
			Assert.True(CityStone.Room(obstacles, ground, CityStone.Clearance) >= CityStone.Clearance);
		}

		/// <summary>
		/// Checks that a city's stone, when it has one, stands inside the walls' ring road, Clearance from its buildings,
		/// roads and paths, with its dirt kept off them too, and that it has at most one
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		[InlineData(5)]
		[InlineData(6)]
		public void StoneClearOfTheCity(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			System.Collections.Generic.List<CityPlan.Item> stones = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Prefab && item.Prefab == CityStone.Prefab);
			Assert.True(stones.Count <= 1);
			if (stones.Count == 0)
			{
				return;
			}
			Vector2 center = new Vector2(stones[0].Position.x, stones[0].Position.z);
			bool turned = (Mathf.Abs(stones[0].Rotation.y) > 0.3f && Mathf.Abs(stones[0].Rotation.y) < 0.95f);
			CityLayout.Box ground = CityLayout.Box.Around(center, CityStone.ClearHalf(turned)).Grow(CityStone.Clearance - 0.01f);
			Assert.True(plan.Walls.RingInner.Contains(ground));
			Assert.False(ground.Overlaps(plan.Layout.PlazaRoad));
			foreach (CityPlan.Building building in plan.Buildings)
			{
				Assert.False(ground.Overlaps(building.Placed.Box), "the stone crowds " + building.Design.Name);
			}
			for (float x = ground.Min.x; x <= ground.Max.x; x += 0.5f)
			{
				for (float z = ground.Min.y; z <= ground.Max.y; z += 0.5f)
				{
					Assert.False(plan.OnRoad(new Vector2(x, z)), "the stone is on a road at " + x + ", " + z);
				}
			}
		}
	}
}
