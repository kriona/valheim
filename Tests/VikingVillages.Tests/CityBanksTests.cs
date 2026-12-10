using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the bumps and rocks breaking up the banks a city's farms slope back to the world's ground along
	/// </summary>
	public class CityBanksTests
	{
		/// <summary>
		/// Checks that the bumps run from -1 to 1, come out the same every time for the same seed, differ between
		/// seeds, change smoothly from point to point and rise and dip across a bank rather than staying flat
		/// </summary>
		[Fact]
		public void BumpsSmoothlyWithinRange()
		{
			float lowest = float.MaxValue;
			float highest = float.MinValue;
			int differs = 0;
			for (float x = -60f; x <= 60f; x += 0.5f)
			{
				for (float z = -60f; z <= 60f; z += 1.7f)
				{
					Vector2 point = new Vector2(x, z);
					float bump = CityBanks.Bump(point, 11);
					Assert.InRange(bump, -1f, 1f);
					Assert.Equal(bump, CityBanks.Bump(point, 11));
					Assert.True(Mathf.Abs(CityBanks.Bump(point + new Vector2(0.1f, 0f), 11) - bump) < 0.1f, "the bumps jump at " + point);
					if (Mathf.Abs(CityBanks.Bump(point, 12) - bump) > 0.01f)
					{
						differs++;
					}
					lowest = Mathf.Min(lowest, bump);
					highest = Mathf.Max(highest, bump);
				}
			}
			Assert.True(highest - lowest > 0.8f, "the bumps only run from " + lowest + " to " + highest);
			Assert.True(differs > 0, "another seed gives the same bumps");
		}

		/// <summary>
		/// Checks that a bump never moves a point past either end of a bank, leaves its foot and top where they are,
		/// and moves its middle
		/// </summary>
		[Fact]
		public void KeepsBumpedBanksBetweenTheirEnds()
		{
			foreach (float bump in new[] { -1f, -0.5f, 0f, 0.5f, 1f })
			{
				Assert.Equal(0f, CityBanks.Bumped(0f, bump));
				Assert.Equal(1f, CityBanks.Bumped(1f, bump));
				for (float past = 0.01f; past < 1f; past += 0.01f)
				{
					Assert.InRange(CityBanks.Bumped(past, bump), 0f, 1f);
				}
			}
			Assert.True(CityBanks.Bumped(0.5f, 1f) > 0.5f);
			Assert.True(CityBanks.Bumped(0.5f, -1f) < 0.5f);
		}

		/// <summary>
		/// Checks that the farms' banks on ground rising away from the city are bumped, still climbing no higher than the
		/// world's ground and no lower than the farm's, and meet the farm's leveled ground at its height
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void BumpsFarmBanks(int seed)
		{
			System.Func<Vector2, float> rising = Rising();
			CityPlan plan = CityPlan.Make(CityPlanTests.Designs(), seed, CityPlanTests.IsDoor, (string crop) => CityPlanTests.Spacing, null, rising);
			CityLayout.Box moat = plan.Walls.Line.Grow(plan.MoatTo + CityPlan.BankMax);
			int bumped = 0;
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				CityLayout.Box area = farm.Box.Grow(CityPlan.FarmMargin + CityPlan.FarmBankMax);
				for (float x = area.Min.x; x <= area.Max.x; x += 1f)
				{
					for (float z = area.Min.y; z <= area.Max.y; z += 1f)
					{
						Vector2 point = new Vector2(x, z);
						if (moat.Contains(point) || plan.Landings.Exists((CityFarms.Farm landing) => landing.DistanceFrom(point, CityPlan.FarmMargin + CityPlan.FarmBankMax) <= 0f))
						{
							continue;
						}
						float ground = rising(point) - plan.Level;
						float level = farm.LevelAt(point);
						float height = plan.GroundAt(point, ground);
						float distance = farm.DistanceFrom(point, CityPlan.FarmMargin);
						if (distance <= 0f)
						{
							Assert.Equal(level, height, 3);
							continue;
						}
						if (plan.Farms.Exists((CityFarms.Farm other) => other != farm && other.DistanceFrom(point, CityPlan.FarmMargin) <= CityPlan.FarmBankMax))
						{
							continue;
						}
						Assert.InRange(height, Mathf.Min(level, ground) - 0.001f, Mathf.Max(level, ground) + 0.001f);
						plan.BumpSeed++;
						if (Mathf.Abs(plan.GroundAt(point, ground) - height) > 0.05f)
						{
							bumped++;
						}
						plan.BumpSeed--;
					}
				}
			}
			Assert.True(bumped > 0, "no farm's bank is bumped");
		}

		/// <summary>
		/// Checks that rocks go on the farms' banks on ground rising away from the city - each on the ground there, at a
		/// size between the smallest and biggest, off the moat, the roads and paths and every farm's and landing's
		/// leveled ground - and none on flat ground
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void ScattersRocksOnFarmBanks(int seed)
		{
			System.Func<Vector2, float> rising = Rising();
			CityPlan plan = CityPlan.Make(CityPlanTests.Designs(), seed, CityPlanTests.IsDoor, (string crop) => CityPlanTests.Spacing, null, rising);
			List<CityPlan.Item> rocks = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Rock);
			Assert.NotEmpty(rocks);
			CityLayout.Box moat = plan.Walls.Line.Grow(plan.MoatTo);
			List<CityFarms.Farm> leveledGround = new List<CityFarms.Farm>(plan.Farms);
			leveledGround.AddRange(plan.Landings);
			foreach (CityPlan.Item rock in rocks)
			{
				Vector2 point = new Vector2(rock.Position.x, rock.Position.z);
				Assert.Equal(CityBanks.RockPrefab, rock.Prefab);
				Assert.Equal(plan.GroundAt(point, rising(point) - plan.Level), rock.Position.y, 3);
				Assert.InRange(rock.Scale, CityBanks.SmallRockLeast, CityBanks.BigRockMost);
				Assert.True(plan.InSite(point));
				Assert.True(CityPlan.DistanceOutside(moat, point) >= CityBanks.RockMoatClear, "a rock at " + point + " is by the moat");
				Assert.False(plan.OnRoad(point) || plan.OnFarmPath(point), "a rock at " + point + " is on a road or path");
				foreach (CityFarms.Farm leveled in leveledGround)
				{
					Assert.True(leveled.DistanceFrom(point, CityPlan.FarmMargin) > 0f, "a rock at " + point + " is on leveled ground");
				}
			}
			CityPlan flat = CityPlan.Make(CityPlanTests.Designs(), seed, CityPlanTests.IsDoor, (string crop) => CityPlanTests.Spacing, null, (Vector2 point) => 30f);
			Assert.DoesNotContain(flat.Items, (CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Rock);
		}

		/// <summary>
		/// Gets ground that's flat around a city's walls and rises away from them past 70 meters out
		/// </summary>
		/// <returns>The world's height at a point in the city's coordinates</returns>
		private static System.Func<Vector2, float> Rising()
		{
			return((Vector2 point) => 30f + 0.2f * Mathf.Max(0f, Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) - 70f));
		}
	}
}
