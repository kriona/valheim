using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which ground a city owns the pieces on (see Village.OwnsPiece) - the ground it cleared and built on, rather
	/// than the circle around its farthest corner its zones reach over
	/// </summary>
	public class CityOwnershipTests
	{
		/// <summary>
		/// How far past the edge of the city's ground the points beside it are taken, in meters
		/// </summary>
		private const float Past = 5f;

		/// <summary>
		/// Checks that every piece of the city's plan, every part of its farms and every landing and trail past a gate with
		/// no farm stands on its ground, so none of what it built is left out of what it owns
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		[InlineData(99)]
		public void OwnsWhatItBuilt(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			foreach (CityPlan.Item item in plan.Items)
			{
				Assert.True(plan.InSite(new Vector2(item.Position.x, item.Position.z)), item.Kind + " " + item.Prefab + " at " + item.Position + " is off the city's ground");
			}
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				AssertBoxInSite(plan, farm.Box, "farm");
				AssertBoxInSite(plan, farm.Path, "farm path");
				foreach (CityFarms.Thing thing in farm.Things)
				{
					AssertBoxInSite(plan, thing.Box, thing.Kind.ToString());
				}
			}
			foreach (CityFarms.Farm landing in plan.Landings)
			{
				AssertBoxInSite(plan, landing.Box, "landing");
			}
			foreach (CityLayout.Box trail in plan.Trails)
			{
				AssertBoxInSite(plan, trail, "trail");
			}
		}

		/// <summary>
		/// Checks that the wild ground straight out past the bank on each side with no farm, and beside the far end of
		/// each farm past its bank, is off the city's ground, though the circle around its farthest corner reaches over it
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		[InlineData(99)]
		public void LeavesWildGroundBesideIt(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			float circle = CityBuilder.Reach(plan) + Village.PieceMargin;
			for (int side = 0; side < CityLayout.Sides.Length; side++)
			{
				if (plan.Farms.Exists((CityFarms.Farm farm) => farm.Side == side))
				{
					continue;
				}
				Vector2 point = CityLayout.Sides[side] * (CityLayout.Reach(plan.Walls.Line, side) + plan.MoatTo + CityPlan.BankMax + Past);
				AssertWild(plan, point, circle, "past side " + side);
			}
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Vector2 aside = new Vector2(farm.Out.y, -farm.Out.x);
				Vector2 size = farm.Box.Max - farm.Box.Min;
				float outward = Mathf.Abs(farm.Out.x) * size.x / 2f + Mathf.Abs(farm.Out.y) * size.y / 2f;
				float across = Mathf.Abs(aside.x) * size.x / 2f + Mathf.Abs(aside.y) * size.y / 2f;
				Vector2 farEnd = farm.Box.Center + farm.Out * (outward - Past);
				foreach (float sign in new[] { 1f, -1f })
				{
					Vector2 point = farEnd + aside * sign * (across + CityPlan.FarmMargin + CityPlan.FarmBankMax + Past);
					AssertWild(plan, point, circle, "beside the farm on side " + farm.Side);
				}
			}
		}

		/// <summary>
		/// Asserts that a box's corners and middle lie on the city's ground
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="box">The box, in the city's coordinates</param>
		/// <param name="what">What the box is, for the message</param>
		private static void AssertBoxInSite(CityPlan plan, CityLayout.Box box, string what)
		{
			foreach (Vector2 point in new[] { box.Min, box.Max, new Vector2(box.Min.x, box.Max.y), new Vector2(box.Max.x, box.Min.y), box.Center })
			{
				Assert.True(plan.InSite(point), what + " at " + point + " is off the city's ground");
			}
		}

		/// <summary>
		/// Asserts that a point lies off the city's ground but inside the circle its zones reach over
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="circle">How far the circle reaches from the city's middle, with the margin pieces are owned past
		/// it, in meters</param>
		/// <param name="what">Where the point is, for the message</param>
		private static void AssertWild(CityPlan plan, Vector2 point, float circle, string what)
		{
			Assert.True(point.magnitude <= circle, what + " at " + point + " is outside the circle, " + circle + "m out");
			Assert.False(plan.InSite(point), what + " at " + point + " is on the city's ground");
		}
	}
}
