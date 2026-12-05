using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a Dvergr mage's fire would reach a city's farms (see CityDvergr)
	/// </summary>
	public class CityDvergrTests
	{
		/// <summary>
		/// Checks that a farm and the ground just past it count as by the farms, and the city's middle and ground well
		/// past a farm don't
		/// </summary>
		[Fact]
		public void FindsTheFarmsReach()
		{
			CityPlan plan = CityPlanTests.Make(1);
			Assert.NotEmpty(plan.Farms);
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Assert.True(CityDvergr.NearFarms(plan, farm.Box.Center));
				Assert.True(CityDvergr.NearFarms(plan, farm.Box.Max + Vector2.one * (CityDvergr.FarmMargin / 2f)));
			}
			Assert.False(CityDvergr.NearFarms(plan, Vector2.zero));
			Vector2 far = plan.Site.Max + Vector2.one * (CityDvergr.FarmMargin + 50f);
			Assert.False(CityDvergr.NearFarms(plan, far));
		}
	}
}
