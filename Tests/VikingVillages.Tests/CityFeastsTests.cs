using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a city's feasts (see CityFeasts)
	/// </summary>
	public class CityFeastsTests
	{
		/// <summary>
		/// Makes a feast to pick from
		/// </summary>
		/// <param name="left">The servings left</param>
		/// <param name="building">The building it's in</param>
		/// <param name="home">Whether the viking lives there</param>
		/// <param name="distance">How far off it is, in meters</param>
		/// <returns>The feast</returns>
		private static CityFeasts.Stand Stand(int left, int building, bool home, float distance)
		{
			return(new CityFeasts.Stand { Left = left, Building = building, Home = home, Distance = distance });
		}

		/// <summary>
		/// Checks that a viking eats from the feast with the fewest servings left at home, however near another is
		/// </summary>
		[Fact]
		public void EatsTheMostEatenAtHome()
		{
			Assert.Equal(2, CityFeasts.Pick(new List<CityFeasts.Stand> { Stand(1, 0, false, 1f), Stand(10, 1, true, 5f), Stand(3, 1, true, 9f), Stand(0, 1, true, 2f) }));
			Assert.Equal(1, CityFeasts.Pick(new List<CityFeasts.Stand> { Stand(10, 1, true, 9f), Stand(10, 1, true, 5f) }));
		}

		/// <summary>
		/// Checks that with none left at home a viking eats the most eaten in the nearest building with any, and that
		/// there's nothing to pick once every feast is empty
		/// </summary>
		[Fact]
		public void EatsElsewhereWithNoneAtHome()
		{
			Assert.Equal(2, CityFeasts.Pick(new List<CityFeasts.Stand> { Stand(0, 0, true, 2f), Stand(10, 1, false, 30f), Stand(4, 1, false, 35f), Stand(1, 2, false, 60f) }));
			Assert.Equal(-1, CityFeasts.Pick(new List<CityFeasts.Stand> { Stand(0, 0, true, 2f), Stand(-1, 1, false, 30f) }));
			Assert.Equal(-1, CityFeasts.Pick(new List<CityFeasts.Stand>()));
		}

		/// <summary>
		/// Checks that the nine feasts of the Barracks and the two Taverns feed a whole city in a day, whichever building
		/// each viking starts at, leaving at most one in each building partly eaten
		/// </summary>
		/// <param name="eaters">How many eat a serving</param>
		[Theory]
		[InlineData(52)]
		[InlineData(58)]
		[InlineData(63)]
		public void FeedsTheCityWithFewLeftovers(int eaters)
		{
			int[] buildings = { 0, 0, 0, 0, 0, 1, 1, 2, 2 };
			int[] left = new int[buildings.Length];
			System.Array.Fill(left, CityFeasts.Servings);
			for (int eater = 0; eater < eaters; eater++)
			{
				int home = eater * 7 % 3;
				List<CityFeasts.Stand> stands = new List<CityFeasts.Stand>();
				for (int i = 0; i < left.Length; i++)
				{
					stands.Add(Stand(left[i], buildings[i], buildings[i] == home, Mathf.Abs(buildings[i] - home) * 50f + i));
				}
				int pick = CityFeasts.Pick(stands);
				Assert.True(pick >= 0);
				left[pick]--;
				for (int building = 0; building < 3; building++)
				{
					int partly = 0;
					for (int i = 0; i < left.Length; i++)
					{
						partly += ((buildings[i] == building && left[i] > 0 && left[i] < CityFeasts.Servings) ? 1 : 0);
					}
					Assert.True(partly <= 1);
				}
			}
		}

		/// <summary>
		/// Checks that a whole feast counts as its servings beside those left on the ones set out
		/// </summary>
		[Fact]
		public void CountsServings()
		{
			Assert.Equal(37, CityFeasts.ServingsIn(7, 3));
			Assert.Equal(20, CityFeasts.ServingsIn(-1, 2));
			Assert.Equal(0, CityFeasts.ServingsIn(0, 0));
		}

		/// <summary>
		/// Checks that a city sets out nine feasts, five in its Barracks and two in each Tavern, and none in the Jarl's
		/// house, whose Mountains feast is decoration
		/// </summary>
		[Fact]
		public void SetsOutNineFeasts()
		{
			CityPlan plan = CityPlanTests.Make(1);
			Dictionary<string, int> counts = new Dictionary<string, int>();
			List<CityFeasts.Spot> spots = CityFeasts.SpotsIn(plan, CityFeasts.Plains);
			foreach (CityFeasts.Spot spot in spots)
			{
				string name = plan.Buildings[spot.Building].Design.Name;
				counts.TryGetValue(name, out int count);
				counts[name] = count + 1;
			}
			Assert.Equal(9, spots.Count);
			Assert.Equal(5, counts["Barracks"]);
			Assert.Equal(4, counts["Tavern"]);
		}

		/// <summary>
		/// Checks that the Bakery's chest has the slots for every feast, pie and spice it keeps, and that none is out of
		/// place there
		/// </summary>
		[Fact]
		public void KeepsTheFeastsAndWhatTheyTake()
		{
			CityChests.Kept[] role = CityChests.RoleFrom(CityFeasts.Chest);
			CityChests.Facts feast = new CityChests.Facts { Prefab = CityFeasts.Item, MaxStack = 5 };
			CityChests.Facts pie = new CityChests.Facts { Prefab = CityFood.LoxPie, MaxStack = 10 };
			Assert.False(CityChests.Misplaced(role, feast));
			Assert.Equal(CityFeasts.Kept, CityChests.Limit(role, CityChests.KeptBy(role, feast), 32, feast.MaxStack));
			Assert.Equal(CityFeasts.PiesKept, CityChests.Limit(role, CityChests.KeptBy(role, pie), 32, pie.MaxStack));
			Assert.True(Mathf.CeilToInt(CityFeasts.Kept / 5f) + Mathf.CeilToInt(CityFeasts.PiesKept / 10f) + 1 <= 32);
		}

		/// <summary>
		/// Checks that the last serving leaves a feast empty rather than whole again, as an unset 0 would read
		/// </summary>
		[Fact]
		public void LastServingLeavesItEmpty()
		{
			Assert.Equal(9, CityFeasts.LeftAfter(10));
			Assert.Equal(1, CityFeasts.LeftAfter(2));
			Assert.Equal(-1, CityFeasts.LeftAfter(1));
		}

		/// <summary>
		/// Checks that a city's feasts are all loaded once each place has its feast or is ready without one, and that only
		/// the places without a feast are asked whether they're ready
		/// </summary>
		/// <param name="ready">Whether the place without a feast is ready</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AsksOnlyPlacesWithoutAFeastWhetherTheyreReady(bool ready)
		{
			Vector3 set = new Vector3(1f, 0f, 0f);
			Vector3 bare = new Vector3(5f, 0f, 0f);
			List<CityFeasts.Spot> spots = new List<CityFeasts.Spot> { new CityFeasts.Spot { Position = set }, new CityFeasts.Spot { Position = bare } };
			List<Vector3> asked = new List<Vector3>();
			bool loaded = CityFeasts.AllLoaded(spots, (Vector3 at) => at == set, (Vector3 at) =>
			{
				asked.Add(at);
				return(ready);
			});
			Assert.Equal(ready, loaded);
			Assert.Equal(new[] { bare }, asked);
		}

		/// <summary>
		/// Checks that a city with no places for feasts doesn't count as having them all loaded
		/// </summary>
		[Fact]
		public void NoPlacesAreNotLoaded()
		{
			Assert.False(CityFeasts.AllLoaded(new List<CityFeasts.Spot>(), (Vector3 at) => true, (Vector3 at) => true));
		}

		/// <summary>
		/// Checks that only the Baker keeps a Serving Tray, and that the Bakery starts with a spare and has room for both
		/// </summary>
		[Fact]
		public void KeepsASpareTray()
		{
			Assert.True(CityFeasts.KeepsTray(CityProfessions.Profession.Baker));
			Assert.False(CityFeasts.KeepsTray(CityProfessions.Profession.MaintenanceWorker));
			CityChests.Kept[] misc = CityChests.RoleFrom("Bakery:5");
			CityChests.Facts tray = new CityChests.Facts { Prefab = CityFeasts.TrayPrefab, MaxStack = 1 };
			Assert.Equal(2, CityChests.Limit(misc, CityChests.KeptBy(misc, tray), 24, tray.MaxStack));
			Assert.Contains(CityStock.Buildings["Bakery"][5], (CityStock.Entry entry) => entry.Item == CityFeasts.TrayPrefab);
		}
	}
}
