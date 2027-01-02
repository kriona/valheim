using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the biome a wandering merchant's party comes from, when it leaves, and where its cart is set down
	/// </summary>
	public class MerchantRulesTests
	{
		/// <summary>
		/// A game day's length, in seconds
		/// </summary>
		private const long Day = 1800;

		/// <summary>
		/// Checks that half the rolls give the village's own biome, a quarter one easier and a quarter two easier
		/// </summary>
		[Fact]
		public void HalfAreOfTheVillagesOwnBiome()
		{
			Assert.Equal(TraderStock.Swamp, Merchant.PickBiome(TraderStock.Swamp, 0.1f));
			Assert.Equal(TraderStock.Swamp, Merchant.PickBiome(TraderStock.Swamp, 0.49f));
			Assert.Equal(TraderStock.BlackForest, Merchant.PickBiome(TraderStock.Swamp, 0.5f));
			Assert.Equal(TraderStock.BlackForest, Merchant.PickBiome(TraderStock.Swamp, 0.74f));
			Assert.Equal(TraderStock.Meadows, Merchant.PickBiome(TraderStock.Swamp, 0.75f));
			Assert.Equal(TraderStock.Meadows, Merchant.PickBiome(TraderStock.Swamp, 1f));
		}

		/// <summary>
		/// Checks that a Black Forest village gets Black Forest or Meadows merchants, half and half, and a Meadows village
		/// only its own
		/// </summary>
		[Fact]
		public void NoneComesFromPastTheMeadows()
		{
			Assert.Equal(TraderStock.BlackForest, Merchant.PickBiome(TraderStock.BlackForest, 0.2f));
			Assert.Equal(TraderStock.Meadows, Merchant.PickBiome(TraderStock.BlackForest, 0.6f));
			Assert.Equal(TraderStock.Meadows, Merchant.PickBiome(TraderStock.BlackForest, 0.9f));
			Assert.Equal(TraderStock.Meadows, Merchant.PickBiome(TraderStock.Meadows, 0.9f));
		}

		/// <summary>
		/// Checks that no merchant comes to a village or a city from a harder biome, whatever portals the city has joined
		/// </summary>
		[Fact]
		public void NoneComesFromAHarderBiome()
		{
			List<int> every = new List<int>();
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				every.Add(biome);
			}
			foreach (int home in every)
			{
				for (float roll = 0f; roll <= 1f; roll += 0.05f)
				{
					Assert.InRange(Merchant.PickBiome(home, roll), TraderStock.Meadows, home);
					Assert.InRange(Merchant.PickCityBiome(home, every, 0f, roll), TraderStock.Meadows, home);
					Assert.False(Merchant.Supplies(home, Merchant.PickCityBiome(home, every, 0f, roll)));
					Assert.Equal(home, Merchant.PickCityBiome(home, every, 1f, roll));
				}
			}
		}

		/// <summary>
		/// Checks that a merchant from the Deep North comes only to the Deep North's own villages and cities, whatever
		/// portals a city has joined
		/// </summary>
		[Fact]
		public void TheDeepNorthsComeOnlyToTheDeepNorth()
		{
			List<int> portals = new List<int> { TraderStock.DeepNorth };
			for (int home = TraderStock.Meadows; home < TraderStock.DeepNorth; home++)
			{
				for (float roll = 0f; roll <= 1f; roll += 0.05f)
				{
					Assert.NotEqual(TraderStock.DeepNorth, Merchant.PickBiome(home, roll));
					Assert.NotEqual(TraderStock.DeepNorth, Merchant.PickCityBiome(home, portals, 0f, roll));
				}
				Assert.False(Merchant.CityOriginOpen(home, TraderStock.DeepNorth, portals));
			}
			Assert.Equal(TraderStock.DeepNorth, Merchant.PickBiome(TraderStock.DeepNorth, 0f));
			Assert.Equal(TraderStock.DeepNorth, Merchant.PickCityBiome(TraderStock.DeepNorth, portals, 0f, 0f));
		}

		/// <summary>
		/// Checks that merchants from the Mistlands come to an Ashlands city by the road whatever portals it has, the
		/// first at once and each 2 days after the last, and on the days after that until one has come
		/// </summary>
		[Fact]
		public void TheMistlandsSupplyAnAshlandsCity()
		{
			Assert.True(Merchant.Supplies(TraderStock.Ashlands, TraderStock.Mistlands));
			Assert.False(Merchant.Supplies(TraderStock.Mistlands, TraderStock.Mistlands));
			Assert.False(Merchant.Supplies(TraderStock.Ashlands, TraderStock.Plains));
			Assert.False(Merchant.ThroughPortal(TraderStock.Ashlands, TraderStock.Mistlands));
			Assert.True(Merchant.ThroughPortal(TraderStock.Ashlands, TraderStock.Plains));
			Assert.False(Merchant.ThroughPortal(TraderStock.Ashlands, TraderStock.Ashlands));
			Assert.True(Merchant.CityOriginOpen(TraderStock.Ashlands, TraderStock.Mistlands, new List<int>()));
			Assert.True(Merchant.SupplierDue(-1, 40));
			Assert.False(Merchant.SupplierDue(40, 40));
			Assert.False(Merchant.SupplierDue(40, 41));
			Assert.True(Merchant.SupplierDue(40, 42));
			Assert.True(Merchant.SupplierDue(40, 43));
		}

		/// <summary>
		/// Checks that half the merchants coming to a city come through its hub from an easier biome it has a joined
		/// portal to, each as likely, and the rest come by the road from the city's own biome - all of them by the road
		/// when no easier biome's portal is joined
		/// </summary>
		[Fact]
		public void HalfComeToACityThroughItsPortals()
		{
			List<int> portals = new List<int> { TraderStock.Mountains, TraderStock.Meadows, TraderStock.Mistlands };
			Assert.Equal(TraderStock.Meadows, Merchant.PickCityBiome(TraderStock.Plains, portals, 0.1f, 0.2f));
			Assert.Equal(TraderStock.Mountains, Merchant.PickCityBiome(TraderStock.Plains, portals, 0.49f, 0.8f));
			Assert.Equal(TraderStock.Plains, Merchant.PickCityBiome(TraderStock.Plains, portals, 0.5f, 0.2f));
			Assert.Equal(TraderStock.Plains, Merchant.PickCityBiome(TraderStock.Plains, portals, 0.9f, 0.9f));
			Assert.Equal(TraderStock.Plains, Merchant.PickCityBiome(TraderStock.Plains, new List<int> { TraderStock.Mistlands }, 0.1f, 0.2f));
		}

		/// <summary>
		/// Checks that a merchant picked to come to a city by the road can always still come from there, one picked to come
		/// through a portal only while the hub has that portal joined, and one from a harder biome never
		/// </summary>
		[Fact]
		public void ACityOriginStaysOpenWhileItsWayInDoes()
		{
			List<int> portals = new List<int> { TraderStock.Mountains, TraderStock.Mistlands };
			Assert.True(Merchant.CityOriginOpen(TraderStock.Plains, TraderStock.Plains, portals));
			Assert.True(Merchant.CityOriginOpen(TraderStock.Plains, TraderStock.Mountains, portals));
			Assert.False(Merchant.CityOriginOpen(TraderStock.Plains, TraderStock.Swamp, portals));
			Assert.False(Merchant.CityOriginOpen(TraderStock.Plains, TraderStock.Mountains, new List<int>()));
			Assert.False(Merchant.CityOriginOpen(TraderStock.Plains, TraderStock.Mistlands, portals));
		}

		/// <summary>
		/// Checks that a party arriving in the morning leaves the same day at 15:36 on the clock, 71% of the way through
		/// the world's day
		/// </summary>
		[Fact]
		public void LeavesTheSameAfternoon()
		{
			double morning = 10 * Day + 0.3 * Day;
			Assert.Equal(10 * Day + 0.71 * Day, Merchant.LeaveAt(morning, Day), 2);
		}

		/// <summary>
		/// Checks that a party sent late in the day, at 17:00, stays 3 of the clock's hours anyway, until 20:00
		/// </summary>
		[Fact]
		public void StaysAWhileWhenSentLate()
		{
			double evening = 10 * Day + DayClock.Unscaled(17f / 24f) * Day;
			Assert.Equal(10 * Day + 0.9 * Day, Merchant.LeaveAt(evening, Day), 2);
		}

		/// <summary>
		/// Checks that a spot on the circle around the village lies toward the point, some way in from the circle
		/// </summary>
		[Fact]
		public void ASpotOnTheCircleLiesTowardThePoint()
		{
			Vector3 spot = Merchant.EdgeSpot(new Vector3(100f, 5f, 100f), 30f, new Vector3(160f, 0f, 100f), 3f);
			Assert.Equal(127f, spot.x, 3);
			Assert.Equal(100f, spot.z, 3);
			Assert.Equal(5f, spot.y, 3);
		}

		/// <summary>
		/// Checks that the cart is set down a little inside where the village's own ground starts on the way in - not out
		/// on the circle around all of it - and a little in from where the party stands when it's already inside, so it
		/// never pulls the cart away from the village
		/// </summary>
		[Fact]
		public void TheCartStopsJustInsideTheVillageOnTheWayIn()
		{
			Vector3 middle = new Vector3(100f, 0f, 100f);
			// A village reaching 20 meters out from its middle on every side
			System.Func<Vector3, bool> contains = (Vector3 point) => Vector2.Distance(new Vector2(point.x, point.z), new Vector2(middle.x, middle.z)) <= 20f;
			Vector3 outside = Merchant.EdgeIn(middle, new Vector3(140f, 0f, 100f), 3f, contains);
			Assert.Equal(117f, outside.x, 3);
			Assert.Equal(100f, outside.z, 3);
			Vector3 inside = Merchant.EdgeIn(middle, new Vector3(110f, 0f, 100f), 3f, contains);
			Assert.Equal(107f, inside.x, 3);
			Vector3 near = Merchant.EdgeIn(middle, new Vector3(101f, 0f, 100f), 3f, contains);
			Assert.Equal(100f, near.x, 3);
		}

		/// <summary>
		/// Checks that a party leaving heads straight out from the village's middle, flat on the ground, and turns aside
		/// clockwise for a turn to the right
		/// </summary>
		[Fact]
		public void HeadsAwayFromTheVillagesMiddle()
		{
			Vector3 middle = new Vector3(100f, 5f, 100f);
			Vector3 straight = Merchant.AwayWay(middle, new Vector3(140f, 9f, 100f), 0f);
			Assert.Equal(1f, straight.x, 3);
			Assert.Equal(0f, straight.y, 3);
			Assert.Equal(0f, straight.z, 3);
			Vector3 right = Merchant.AwayWay(middle, new Vector3(100f, 0f, 140f), 90f);
			Assert.Equal(1f, right.x, 3);
			Assert.Equal(0f, right.z, 3);
			Vector3 atMiddle = Merchant.AwayWay(middle, middle, 0f);
			Assert.Equal(1f, atMiddle.z, 3);
		}

		/// <summary>
		/// Checks that a party comes to a city after the last one, which stayed the night, has left in the morning -
		/// leaving room for its time to leave to be put off by the city's other guests - and before the city's travelers
		/// start to come
		/// </summary>
		[Fact]
		public void ComesToACityAfterTheLastHasLeft()
		{
			float lastLeaves = Traveler.DawnFraction + Traveler.StayMaxHours / 24f;
			Assert.True(MerchantEvent.CityArriveFrom + 0.0001f >= lastLeaves + 2f * EventRules.ArrivalGap);
			Assert.True(MerchantEvent.CityArriveUntil <= TravelerEvent.ArriveFrom);
			Assert.True(MerchantEvent.CityArriveUntil > MerchantEvent.CityArriveFrom);
		}

		/// <summary>
		/// Checks that the guard stands GuardBeside from the merchant's spot in a city's shop, level with it, toward the
		/// shop's middle whatever the middle's height
		/// </summary>
		[Fact]
		public void GuardStandsBesideTheTraderTowardTheShopsMiddle()
		{
			Vector3 spot = VillageLife.BesideTrader(new Vector3(10f, 5f, 20f), new Vector3(10f, 9f, 30f));
			Assert.Equal(10f, spot.x, 3);
			Assert.Equal(5f, spot.y, 3);
			Assert.Equal(20f + VillageLife.GuardBeside, spot.z, 3);
		}

		/// <summary>
		/// Checks that the guard still stands GuardBeside from the merchant when the merchant's spot is the shop's middle
		/// </summary>
		[Fact]
		public void GuardStandsBesideATraderAtTheShopsMiddle()
		{
			Vector3 trader = new Vector3(10f, 5f, 20f);
			Vector3 spot = VillageLife.BesideTrader(trader, trader);
			Assert.Equal(VillageLife.GuardBeside, Vector3.Distance(spot, trader), 3);
			Assert.Equal(5f, spot.y, 3);
		}
	}
}
