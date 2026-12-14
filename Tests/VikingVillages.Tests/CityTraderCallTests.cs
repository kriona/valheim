using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a trader a city's Merchant calls over stands, and when it walks over to them (see CityTraderCall)
	/// </summary>
	public class CityTraderCallTests
	{
		/// <summary>
		/// Checks that a called trader that stays put, anywhere along any way from the Merchant, is within their reach
		/// </summary>
		[Fact]
		public void CalledTraderThatStaysIsWithinReach()
		{
			Vector3 merchant = new Vector3(2164f, 49f, 4560f);
			Vector3[] ways = { new Vector3(1f, 0f, 0f), new Vector3(-0.24f, 0f, 0.97f), new Vector3(-0.6f, 0f, -0.8f) };
			foreach (Vector3 way in ways)
			{
				for (int step = 0; step <= 100; step++)
				{
					Vector3 trader = merchant + way.normalized * (step * 0.1f);
					Vector3 spot = CityTraderCall.SpotBeside(merchant, trader);
					if (!CityTraderCall.OffSpot(trader, spot, VillageLife.StallReach, true))
					{
						Assert.True(Vector3.Distance(trader, merchant) <= CityTraderCall.Reach, "trader at " + (step * 0.1f) + "m stays out of reach");
					}
				}
			}
		}

		/// <summary>
		/// Checks that a called trader whose walk ends as far from its spot as it may is still within the Merchant's reach
		/// </summary>
		[Fact]
		public void WalkEndsWithinReach()
		{
			Assert.True(CityTraderCall.Beside + VillageLife.StallReach <= CityTraderCall.Reach);
		}

		/// <summary>
		/// Checks that the trader in the Plains run, 3.3m and 3.6m from the Merchant, walks over once called
		/// </summary>
		[Fact]
		public void CalledTraderJustOutOfReachWalks()
		{
			Vector3 merchant = new Vector3(0f, 49f, 0f);
			foreach (float distance in new[] { 3.3f, 3.6f })
			{
				Vector3 trader = merchant + new Vector3(0f, 0f, distance);
				Vector3 spot = CityTraderCall.SpotBeside(merchant, trader);
				Assert.True(CityTraderCall.OffSpot(trader, spot, VillageLife.StallReach, true));
			}
		}

		/// <summary>
		/// Checks that a trader or guard that isn't called keeps a meter of slack past its reach before walking back
		/// </summary>
		[Fact]
		public void UncalledKeepsSlack()
		{
			Vector3 spot = new Vector3(10f, 30f, 10f);
			Assert.False(CityTraderCall.OffSpot(spot + new Vector3(2.4f, 0f, 0f), spot, 1.5f, false));
			Assert.True(CityTraderCall.OffSpot(spot + new Vector3(2.6f, 0f, 0f), spot, 1.5f, false));
			Assert.True(CityTraderCall.OffSpot(spot + new Vector3(1.6f, 0f, 0f), spot, 1.5f, true));
		}

		/// <summary>
		/// Checks that only the distance across the ground counts, not a step up or down
		/// </summary>
		[Fact]
		public void IgnoresHeight()
		{
			Vector3 spot = new Vector3(0f, 30f, 0f);
			Assert.False(CityTraderCall.OffSpot(spot + new Vector3(1f, 5f, 0f), spot, 1.5f, true));
		}
	}
}
