using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the ground a city's markers shape - the zones they stand in and the heights they give the ground
	/// </summary>
	public class CityGroundTests
	{
		/// <summary>
		/// How far apart the points across a city's areas are checked to lie in a listed zone, in meters
		/// </summary>
		private const float PointSpacing = 4f;

		/// <summary>
		/// Checks that a spot's zone and a zone's middle come out the way ZoneSystem works them out - zones 64 meters
		/// across, the middle of zone 0 at 0
		/// </summary>
		[Fact]
		public void FindsZones()
		{
			Assert.Equal(0, CityGround.ZoneOf(0f));
			Assert.Equal(0, CityGround.ZoneOf(31.9f));
			Assert.Equal(1, CityGround.ZoneOf(32f));
			Assert.Equal(0, CityGround.ZoneOf(-32f));
			Assert.Equal(-1, CityGround.ZoneOf(-32.1f));
			Assert.Equal(new Vector2(64f, -128f), CityGround.ZoneMiddle(new Vector2Int(1, -2)));
		}

		/// <summary>
		/// Checks that the zones a city's markers stand in take in every point of its areas, edges included, each zone
		/// listed once, and none farther than a meter from its areas
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(7)]
		[InlineData(42)]
		public void MarksEveryZone(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			Vector2 anchor = new Vector2(1000.5f, -2000.25f);
			List<Vector2Int> zones = CityGround.Zones(anchor, plan);
			Assert.Equal(zones.Count, new HashSet<Vector2Int>(zones).Count);
			foreach (CityLayout.Box area in plan.Areas)
			{
				for (float x = area.Min.x; x <= area.Max.x + PointSpacing; x += PointSpacing)
				{
					for (float z = area.Min.y; z <= area.Max.y + PointSpacing; z += PointSpacing)
					{
						Vector2 point = anchor + new Vector2(Mathf.Min(x, area.Max.x), Mathf.Min(z, area.Max.y));
						Vector2Int zone = new Vector2Int(CityGround.ZoneOf(point.x), CityGround.ZoneOf(point.y));
						Assert.True(zones.Contains(zone), "the zone of " + point + " isn't marked");
					}
				}
			}
			foreach (Vector2Int zone in zones)
			{
				Vector2 middle = CityGround.ZoneMiddle(zone) - anchor;
				CityLayout.Box square = CityLayout.Box.Around(middle, new Vector2(ZoneSystem.c_ZoneSizeHalf + 1f, ZoneSystem.c_ZoneSizeHalf + 1f));
				Assert.True(plan.Areas.Exists((CityLayout.Box area) => Overlaps(square, area)), "zone " + zone + " is marked but reaches none of the city's areas");
			}
		}

		/// <summary>
		/// Checks that the city's ground is level at its height inside the walls, dug down in the moat - but left at the
		/// city's height in the heightmap's own ground, for the building to dig - and the world's own beyond its banks
		/// and where its ground doesn't reach
		/// </summary>
		[Fact]
		public void ShapesHeights()
		{
			CityPlan plan = CityPlanTests.Make(7, CityPlanTests.ThreeGates);
			const float level = 40f;
			const float ground = 62f;
			Assert.Equal(level, CityGround.HeightAt(plan, Vector2.zero, ground, level));
			Vector2 moat = new Vector2(plan.Walls.Line.Max.x + (plan.MoatFrom + plan.MoatTo) / 2f, 0f);
			Assert.True(plan.InMoat(moat));
			Assert.False(plan.InMoat(Vector2.zero));
			Assert.Equal(level - CityPlan.MoatDepth, CityGround.HeightAt(plan, moat, ground, level));
			Assert.Equal(level, CityGround.HeightAt(plan, moat, ground, level, false));
			// The game lets ground be dug 8 meters at most, so a moat that deep can't be dug deeper
			Assert.Equal(8f, CityPlan.MoatDepth);
			Assert.Equal(ground, CityGround.HeightAt(plan, plan.Site.Max + Vector2.one, ground, level));
			Vector2 bank = Bank(plan, CityPlan.Blend / 2f);
			float banked = CityGround.HeightAt(plan, bank, ground, level);
			Assert.True(banked > level && banked < ground, "the bank at " + bank + " stands at " + banked);
		}

		/// <summary>
		/// Checks that a city leaves no lava inside its walls, in its moat, on its farms' leveled ground or its landings,
		/// some of it on its banks, and all of it outside the ground its markers shape
		/// </summary>
		[Fact]
		public void ClearsLava()
		{
			CityPlan plan = CityPlanTests.Make(7, CityPlanTests.ThreeGates);
			Assert.Equal(0f, plan.LavaLeft(Vector2.zero));
			Assert.Equal(0f, plan.LavaLeft(new Vector2(plan.Walls.Line.Max.x + (plan.MoatFrom + plan.MoatTo) / 2f, 0f)));
			Assert.Equal(0f, plan.LavaLeft(Bank(plan, CityPlan.LavaClear)));
			Assert.InRange(plan.LavaLeft(Bank(plan, (CityPlan.LavaClear + CityPlan.LavaFull) / 2f)), 0.4f, 0.6f);
			Assert.Equal(1f, plan.LavaLeft(Bank(plan, CityPlan.LavaFull + 0.1f)));
			Assert.NotEmpty(plan.Farms);
			CityLayout.Box around = plan.Site.Grow(20f);
			for (float x = around.Min.x; x <= around.Max.x; x += PointSpacing)
			{
				for (float z = around.Min.y; z <= around.Max.y; z += PointSpacing)
				{
					Vector2 point = new Vector2(x, z);
					float left = plan.LavaLeft(point);
					if (plan.Farms.Exists((CityFarms.Farm farm) => farm.DistanceFrom(point, CityPlan.FarmMargin) <= 0f) || plan.Landings.Exists((CityFarms.Farm landing) => landing.Box.Contains(point)))
					{
						Assert.True(left == 0f, "lava is left on the leveled ground at " + point);
					}
					if (!plan.InSite(point))
					{
						Assert.True(left == 1f, "lava is taken out of the world's own ground at " + point);
					}
				}
			}
		}

		/// <summary>
		/// Finds a point on the city's bank, a distance out past its moat, away from its farms and landings - in the
		/// middle of the first side of its walls with no farm or landing banking over it
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="past">How far past the moat's outer edge, in meters</param>
		/// <returns>The point, in the city's coordinates</returns>
		internal static Vector2 Bank(CityPlan plan, float past)
		{
			float reach = plan.MoatTo + past;
			CityLayout.Box line = plan.Walls.Line;
			Vector2 middle = (line.Min + line.Max) / 2f;
			Vector2[] points =
			{
				new Vector2(line.Max.x + reach, middle.y),
				new Vector2(line.Min.x - reach, middle.y),
				new Vector2(middle.x, line.Max.y + reach),
				new Vector2(middle.x, line.Min.y - reach)
			};
			foreach (Vector2 point in points)
			{
				System.Predicate<CityFarms.Farm> banksOver = (CityFarms.Farm farm) => farm.Box.Grow(CityPlan.FarmMargin + CityPlan.FarmBankMax).Contains(point);
				if (!plan.Farms.Exists(banksOver) && !plan.Landings.Exists(banksOver))
				{
					return(point);
				}
			}
			Assert.Fail("every side of the walls has a farm or a landing");
			return(Vector2.zero);
		}

		/// <summary>
		/// Checks whether two boxes overlap, edges touching included
		/// </summary>
		/// <param name="a">One box</param>
		/// <param name="b">The other</param>
		/// <returns>True when they do</returns>
		private static bool Overlaps(CityLayout.Box a, CityLayout.Box b)
		{
			return(a.Min.x <= b.Max.x && b.Min.x <= a.Max.x && a.Min.y <= b.Max.y && b.Min.y <= a.Max.y);
		}
	}
}
