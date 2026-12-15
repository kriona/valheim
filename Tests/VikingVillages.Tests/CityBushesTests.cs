using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a city's bushes go - only in the open spaces inside its walls, spread out and about one for
	/// every CityBushes.AreaPerBush square meters of it
	/// </summary>
	public class CityBushesTests
	{
		/// <summary>
		/// Checks that an open square gets about one bush for every AreaPerBush square meters, each inside it and at
		/// least Spacing from the others
		/// </summary>
		[Fact]
		public void FillsAnOpenSpace()
		{
			CityStone.Obstacles obstacles = new CityStone.Obstacles();
			obstacles.Inside = CityLayout.Box.Of(new Vector2(-20f, -20f), new Vector2(20f, 20f));
			List<Vector2> open = CityBushes.OpenSpots(obstacles);
			Assert.NotEmpty(open);
			int count = CityBushes.CountFor(open.Count);
			List<Vector2> picked = CityBushes.Pick(open, count, new System.Random(1));
			Assert.True(picked.Count > count / 2, "only " + picked.Count + " of " + count + " bushes found room");
			Assert.True(picked.Count <= count);
			for (int i = 0; i < picked.Count; i++)
			{
				for (int j = i + 1; j < picked.Count; j++)
				{
					Assert.True(Vector2.Distance(picked[i], picked[j]) >= CityBushes.Spacing);
				}
			}
		}

		/// <summary>
		/// Checks that a gap too narrow to count as an open space gets no bushes
		/// </summary>
		[Fact]
		public void LeavesNarrowGapsBare()
		{
			CityStone.Obstacles obstacles = new CityStone.Obstacles();
			float half = CityBushes.Half + CityBushes.OpenRoom - 0.5f;
			obstacles.Inside = CityLayout.Box.Of(new Vector2(-half, -40f), new Vector2(half, 40f));
			Assert.Empty(CityBushes.OpenSpots(obstacles));
		}

		/// <summary>
		/// Checks that the bushes keep OpenRoom from a building beside their open space
		/// </summary>
		[Fact]
		public void KeepsClearOfBuildings()
		{
			CityStone.Obstacles obstacles = new CityStone.Obstacles();
			obstacles.Inside = CityLayout.Box.Of(new Vector2(-30f, -30f), new Vector2(30f, 30f));
			obstacles.Boxes.Add(CityLayout.Box.Of(new Vector2(-30f, -30f), new Vector2(0f, 30f)));
			foreach (Vector2 spot in CityBushes.OpenSpots(obstacles))
			{
				Assert.True(spot.x - CityBushes.Half >= CityBushes.OpenRoom - 0.001f, "a bush crowds the building at " + spot);
			}
		}

		/// <summary>
		/// Checks that a city's bushes stand inside the walls' ring road, OpenRoom from its buildings, the plaza, the
		/// roads and paths and its standing stone
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		[InlineData(5)]
		[InlineData(6)]
		public void BushesClearOfTheCity(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			List<CityPlan.Item> bushes = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Bush);
			CityPlan.Item? stone = null;
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind == CityPlan.ItemKind.Prefab && item.Prefab == CityStone.Prefab)
				{
					stone = item;
				}
			}
			foreach (CityPlan.Item bush in bushes)
			{
				Assert.Contains(bush.Prefab, CityBushes.Prefabs);
				Assert.InRange(bush.Scale, CityBushes.ScaleMin, CityBushes.ScaleMax);
				Vector2 center = new Vector2(bush.Position.x, bush.Position.z);
				CityLayout.Box own = CityLayout.Box.Around(center, new Vector2(CityBushes.Half, CityBushes.Half));
				float least = CityBushes.OpenRoom - 0.01f;
				Assert.True(plan.Walls.RingInner.Contains(own.Grow(least)), "a bush is out by the walls at " + center);
				Assert.True(CityStone.Between(own, plan.Layout.PlazaRoad) >= least, "a bush is by the plaza at " + center);
				foreach (CityPlan.Building building in plan.Buildings)
				{
					Assert.True(CityStone.Between(own, building.Placed.Box) >= least, "a bush at " + center + " crowds " + building.Design.Name);
				}
				for (float x = own.Min.x; x <= own.Max.x; x += 0.5f)
				{
					for (float z = own.Min.y; z <= own.Max.y; z += 0.5f)
					{
						Assert.False(plan.OnRoad(new Vector2(x, z)), "a bush at " + center + " is on a road at " + x + ", " + z);
					}
				}
				if (stone != null)
				{
					Vector2 at = new Vector2(stone.Value.Position.x, stone.Value.Position.z);
					float reach = Mathf.Max(CityStone.ClearHalf(false).x, CityStone.ClearHalf(false).y);
					Assert.True(CityStone.Between(own, CityLayout.Box.Around(at, new Vector2(reach, reach))) >= least, "a bush at " + center + " crowds the standing stone");
				}
			}
		}

		/// <summary>
		/// Checks that a city gets the same bushes each time its plan is made from the same seed
		/// </summary>
		[Fact]
		public void SameSeedSameBushes()
		{
			List<CityPlan.Item> first = CityPlanTests.Make(3).Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Bush);
			List<CityPlan.Item> second = CityPlanTests.Make(3).Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Bush);
			Assert.Equal(first.Count, second.Count);
			for (int i = 0; i < first.Count; i++)
			{
				Assert.Equal(first[i].Position, second[i].Position);
				Assert.Equal(first[i].Prefab, second[i].Prefab);
			}
		}
	}
}
