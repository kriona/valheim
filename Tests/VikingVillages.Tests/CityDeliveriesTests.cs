using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's Chef, Baker and Brewer deliver, where and how much, and where the Jarl's short trips go (see
	/// CityDeliveries)
	/// </summary>
	public class CityDeliveriesTests
	{
		/// <summary>
		/// Makes a building's need of food
		/// </summary>
		/// <param name="left">The smallest share it has left of a food</param>
		/// <param name="shortBy">How many of the foods it's short of</param>
		/// <returns>The need</returns>
		private static CityDeliveries.PlaceNeed Need(float left, int shortBy)
		{
			return(new CityDeliveries.PlaceNeed { Left = left, Short = shortBy });
		}

		/// <summary>
		/// Checks that a short trip goes to the buildings out of a food first, then to those with the least of one left,
		/// however many more another is short of, and to no more than its limit
		/// </summary>
		[Fact]
		public void ShortTripsGoWhereFoodIsNeededMost()
		{
			List<CityDeliveries.PlaceNeed> needs = new List<CityDeliveries.PlaceNeed> { Need(0.8f, 200), Need(0.5f, 6), Need(0f, 3), Need(0.2f, 10), Need(0f, 12) };
			Assert.Equal(new List<int> { 4, 2, 3 }, CityDeliveries.ShortTrip(needs, CityDeliveries.JarlPlaces));
			Assert.Equal(new List<int> { 4, 2, 3, 1, 0 }, CityDeliveries.ShortTrip(needs, 10));
		}

		/// <summary>
		/// Checks that a short trip leaves out the buildings short of nothing, and takes the nearest of those alike first
		/// </summary>
		[Fact]
		public void ShortTripsLeaveOutStockedBuildings()
		{
			List<CityDeliveries.PlaceNeed> needs = new List<CityDeliveries.PlaceNeed> { Need(1f, 0), Need(0.5f, 6), Need(0.5f, 6), Need(0f, 0) };
			Assert.Equal(new List<int> { 1, 2 }, CityDeliveries.ShortTrip(needs, CityDeliveries.JarlPlaces));
			Assert.Empty(CityDeliveries.ShortTrip(new List<CityDeliveries.PlaceNeed> { Need(1f, 0) }, CityDeliveries.JarlPlaces));
		}

		/// <summary>
		/// Checks that a trip walks from each stop to the nearest one left, passing over those it has nothing for
		/// </summary>
		[Fact]
		public void TripsWalkToTheNearestStopLeft()
		{
			List<Vector3?> stops = new List<Vector3?> { new Vector3(40f, 0f, 0f), null, new Vector3(-12f, 0f, 0f), new Vector3(10f, 0f, 0f) };
			Vector3 at = Vector3.zero;
			List<int> walked = new List<int>();
			for (int next = CityDeliveries.NearestStop(at, stops); next >= 0; next = CityDeliveries.NearestStop(at, stops))
			{
				walked.Add(next);
				at = stops[next].Value;
				stops[next] = null;
			}
			Assert.Equal(new List<int> { 3, 2, 0 }, walked);
		}

		/// <summary>
		/// Checks that every delivered item has a chest it's kept in that keeps it, and every building delivered to keeps
		/// it in one of its chests - but for the bread and cloudberries in the barracks, whose PC vikings don't eat them
		/// </summary>
		[Fact]
		public void DeliversBetweenChestsThatKeepIt()
		{
			foreach (CityProfessions.Profession profession in new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker, CityProfessions.Profession.Brewer })
			{
				foreach (string item in CityDeliveries.Delivers(profession))
				{
					CityChests.Facts facts = new CityChests.Facts { Prefab = item, MaxStack = 10 };
					Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(CityDeliveries.Sources[item]), facts));
					Dictionary<string, bool> kept = new Dictionary<string, bool>();
					foreach (string role in CityDeliveries.Destinations)
					{
						string building = role.Substring(0, role.IndexOf(':'));
						kept[building] = ((kept.TryGetValue(building, out bool already) && already) || CityChests.KeptBy(CityChests.RoleFrom(role), facts) != null);
					}
					foreach (KeyValuePair<string, bool> building in kept)
					{
						Assert.True(building.Value || (building.Key == CityDesigns.BarracksName && (item == "Bread" || item == CityFood.Cloudberry)), building.Key + " doesn't keep " + item);
					}
				}
			}
			Assert.Empty(CityDeliveries.Delivers(CityProfessions.Profession.Watch));
		}

		/// <summary>
		/// Checks that a place a food is delivered to takes that food put away only after the chest it's delivered from,
		/// so the Foragers' cloudberries go to the Bakery, and takes anything else as any chest does
		/// </summary>
		[Fact]
		public void DeliveredFoodGoesToItsSourceFirst()
		{
			Assert.True(CityDeliveries.TakesAfterSource(CityDesigns.TavernName + ":0", CityFood.Cloudberry));
			Assert.True(CityDeliveries.TakesAfterSource(CityDesigns.BarracksName + ":3", "OnionSoup"));
			Assert.False(CityDeliveries.TakesAfterSource(CityDeliveries.Sources[CityFood.Cloudberry], CityFood.Cloudberry));
			Assert.False(CityDeliveries.TakesAfterSource("Bakery:5", CityFood.LoxMeat));
			Assert.False(CityDeliveries.TakesAfterSource(null, CityFood.Cloudberry));
			Assert.False(CityDeliveries.TakesAfterSource(CityDesigns.TavernName + ":0", null));
		}

		/// <summary>
		/// Checks that the Baker delivers the cloudberries past those kept back for their lox meat pies, and that a tavern
		/// keeps room for the 3 days of them it's delivered - cloudberries lasting 900 seconds
		/// </summary>
		[Fact]
		public void DeliversCloudberriesPastThePies()
		{
			Assert.Contains(CityFood.Cloudberry, CityDeliveries.Delivers(CityProfessions.Profession.Baker));
			// By the ledger's hold-back once the city is counted, and the same before
			CityLedger ledger = new CityLedger();
			ledger.HeldBack[CityFood.Cloudberry] = 70;
			Assert.Equal(70, CityDeliveries.KeptBack(ledger, CityFood.Cloudberry));
			Assert.Equal(0, CityDeliveries.KeptBack(ledger, "Bread"));
			Assert.Equal(CityChests.BakeryCloudberries, CityDeliveries.KeptBack(null, CityFood.Cloudberry));
			Assert.Equal(0, CityDeliveries.KeptBack(null, "Bread"));
			Assert.True(CityDeliveries.IsDestination(CityDesigns.TavernName + ":0"));
			Assert.False(CityDeliveries.IsDestination(CityDeliveries.Sources[CityFood.Cloudberry]));
			Assert.False(CityDeliveries.IsDestination(null));
			CityChests.Kept[] keeps = CityChests.RoleFrom(CityDesigns.TavernName + ":0");
			CityChests.Kept kept = CityChests.KeptBy(keeps, new CityChests.Facts { Prefab = CityFood.Cloudberry, MaxStack = 50 });
			Assert.NotNull(kept);
			int limit = CityChests.Limit(keeps, kept, 24, 50);
			Assert.Equal(CityChests.ServedCloudberries, limit);
			Assert.True(CityDeliveries.Target(CityFood.Cloudberry, 0, CityStock.TavernNPCs, 1800f, 900f, CityFood.Diet.Deer) <= limit);
		}

		/// <summary>
		/// Checks that the Brewer gets only the Bakery's cloudberries past those left for the Baker, none delivered to the
		/// households, and all of what lies in any other chest or isn't delivered
		/// </summary>
		[Fact]
		public void SparesWhatsLeftForTheBaker()
		{
			string bakery = CityDeliveries.Sources[CityFood.Cloudberry];
			Assert.Equal(40, CityDeliveries.Spare(bakery, CityFood.Cloudberry, 200, 160));
			Assert.Equal(0, CityDeliveries.Spare(bakery, CityFood.Cloudberry, 160, 160));
			Assert.Equal(0, CityDeliveries.Spare(bakery, CityFood.Cloudberry, 90, 160));
			Assert.Equal(0, CityDeliveries.Spare(CityDesigns.TavernName + ":0", CityFood.Cloudberry, 50, 160));
			Assert.Equal(50, CityDeliveries.Spare("Brewery:0", CityFood.Cloudberry, 50, 160));
			Assert.Equal(50, CityDeliveries.Spare("", CityFood.Cloudberry, 50, 160));
			Assert.Equal(50, CityDeliveries.Spare(null, CityFood.Cloudberry, 50, 160));
			Assert.Equal(30, CityDeliveries.Spare("Brewery:0", "Honey", 30, 0));
		}

		/// <summary>
		/// Checks that the Chef and Baker leave out their own house, while the Brewer delivers mead to theirs too
		/// </summary>
		[Fact]
		public void LeavesOwnHouseOut()
		{
			Assert.False(CityDeliveries.DeliversTo(CityProfessions.Profession.Chef, "Cookhouse:6"));
			Assert.True(CityDeliveries.DeliversTo(CityProfessions.Profession.Chef, "Bakery:5"));
			Assert.False(CityDeliveries.DeliversTo(CityProfessions.Profession.Baker, "Bakery:5"));
			Assert.True(CityDeliveries.DeliversTo(CityProfessions.Profession.Brewer, "Brewery:5"));
			Assert.True(CityDeliveries.DeliversTo(CityProfessions.Profession.Chef, CityDesigns.BarracksName + ":3"));
			Assert.False(CityDeliveries.DeliversTo(CityProfessions.Profession.Chef, "Cookhouse:1"));
		}

		/// <summary>
		/// Checks that the Chef fetches only between chests that keep what's fetched, and no one else fetches
		/// </summary>
		[Fact]
		public void FetchesBetweenChestsThatKeepIt()
		{
			CityDeliveries.Fetch[] fetches = CityDeliveries.Fetches(CityProfessions.Profession.Chef);
			Assert.Equal(2, fetches.Length);
			foreach (CityDeliveries.Fetch fetch in fetches)
			{
				CityChests.Facts facts = new CityChests.Facts { Prefab = fetch.Item, MaxStack = 20 };
				Assert.False(CityChests.Misplaced(CityChests.RoleFrom(fetch.To), facts));
				Assert.All(fetch.From, (string role) => Assert.NotNull(CityChests.KeptBy(CityChests.RoleFrom(role), facts)));
			}
			Assert.Empty(CityDeliveries.Fetches(CityProfessions.Profession.Baker));
		}

		/// <summary>
		/// Checks that the Maintenance Worker fetches the same as the Chef, and is the only other profession to take the
		/// fetch chore
		/// </summary>
		[Fact]
		public void MaintenanceWorkerFetchesAsTheChef()
		{
			CityDeliveries.Fetch[] chef = CityDeliveries.Fetches(CityProfessions.Profession.Chef);
			CityDeliveries.Fetch[] worker = CityDeliveries.Fetches(CityProfessions.Profession.MaintenanceWorker);
			Assert.Equal(chef.Length, worker.Length);
			for (int i = 0; i < chef.Length; i++)
			{
				Assert.Equal(chef[i].Item, worker[i].Item);
				Assert.Equal(chef[i].To, worker[i].To);
				Assert.Equal(chef[i].From, worker[i].From);
			}
			Assert.True(CityChores.Takes(CityProfessions.Profession.MaintenanceWorker, CityChores.Chore.Fetch));
			Assert.False(CityChores.Takes(CityProfessions.Profession.MaintenanceWorker, CityChores.Chore.Cook));
			Assert.False(CityChores.Takes(CityProfessions.Profession.Baker, CityChores.Chore.Fetch));
		}

		/// <summary>
		/// Checks how much of a food or mead a place is stocked with - 3 days for those whose diet has it
		/// </summary>
		[Fact]
		public void StocksThreeDays()
		{
			// Eaten every 600 seconds of a 1800-second day - 3 a day each
			Assert.Equal(3 * 3 * 4, CityDeliveries.Target("CookedLoxMeat", 4, 2, 1800f, 1000f, CityFood.Diet.Deer));
			Assert.Equal(3 * 3 * 6, CityDeliveries.Target("OnionSoup", 4, 2, 1800f, 1000f, CityFood.Diet.Deer));
			Assert.Equal(3 * 3 * 2, CityDeliveries.Target("Bread", 4, 2, 1800f, 1000f, CityFood.Diet.Deer));
			Assert.Equal(3 * 3 * 2, CityDeliveries.Target(CityFood.Cloudberry, 4, 2, 1800f, 1000f, CityFood.Diet.Deer));
			Assert.Equal(3 * 6, CityDeliveries.Target("MeadHealthMedium", 4, 2, 1800f, 0f, CityFood.Diet.Deer));
			Assert.Equal(0, CityDeliveries.Target(CityFood.CookedDeerMeat, 0, 2, 1800f, 1000f, CityFood.Diet.Deer));
			// The Dvergr living there get mead but no food
			Assert.Equal(3 * 3 * 6, CityDeliveries.Target("OnionSoup", 4, 2, 1800f, 1000f, CityFood.Diet.Deer, 5));
			Assert.Equal(3 * 11, CityDeliveries.Target("MeadHealthMedium", 4, 2, 1800f, 0f, CityFood.Diet.Deer, 5));
		}

		/// <summary>
		/// Checks that the Chef delivers the cooked deer meat on the deer diet, and on the feast diet it stays in the
		/// pantry with no household short of it
		/// </summary>
		[Fact]
		public void DeliversDeerMeatOnTheDeerDiet()
		{
			Assert.Contains(CityFood.CookedDeerMeat, CityDeliveries.Delivers(CityProfessions.Profession.Chef));
			Assert.True(CityDeliveries.GoesOut(CityFood.CookedDeerMeat, CityFood.Diet.Deer));
			Assert.False(CityDeliveries.GoesOut(CityFood.CookedDeerMeat, CityFood.Diet.Feast));
			Assert.True(CityDeliveries.GoesOut("CookedLoxMeat", CityFood.Diet.Feast));
			Assert.Equal(3 * 3 * 4, CityDeliveries.Target(CityFood.CookedDeerMeat, 4, 2, 1800f, 1000f, CityFood.Diet.Deer));
			Assert.Equal(0, CityDeliveries.Target(CityFood.CookedDeerMeat, 4, 2, 1800f, 1000f, CityFood.Diet.Feast));
		}

		/// <summary>
		/// Checks that only the Chef's trips carry the city's backup food, while it's low on food, by a helper or by the
		/// Chef with no helper at work
		/// </summary>
		[Fact]
		public void ChefsTripsCarryBackupFood()
		{
			Assert.True(CityDeliveries.CarriesBackup(CityProfessions.Profession.Chef, false, false, true));
			Assert.True(CityDeliveries.CarriesBackup(CityProfessions.Profession.Chef, true, false, true));
			Assert.False(CityDeliveries.CarriesBackup(CityProfessions.Profession.Chef, false, true, true));
			Assert.False(CityDeliveries.CarriesBackup(CityProfessions.Profession.Chef, false, false, false));
			Assert.False(CityDeliveries.CarriesBackup(CityProfessions.Profession.Baker, false, false, true));
			Assert.False(CityDeliveries.CarriesBackup(CityProfessions.Profession.Brewer, true, false, true));
		}

		/// <summary>
		/// Checks that a place gets a day of meals for those on the PC vikings' diet while the city is low on food
		/// </summary>
		[Fact]
		public void StocksADayOfBackupFood()
		{
			Assert.Equal(20, CityDeliveries.BackupTarget(3, 6.5f));
			Assert.Equal(0, CityDeliveries.BackupTarget(0, 6.5f));
		}

		/// <summary>
		/// Checks that backup food is shared by how short each place is, the rounding going to the shortest, and that
		/// each place gets all it's short of when there's enough
		/// </summary>
		[Fact]
		public void SharesBackupFoodByNeed()
		{
			Assert.Equal(new[] { 10, 20, 0 }, CityDeliveries.BackupShares(new[] { 10, 20, -5 }, 100));
			Assert.Equal(new[] { 5, 10 }, CityDeliveries.BackupShares(new[] { 10, 20 }, 15));
			Assert.Equal(new[] { 3, 7, 0 }, CityDeliveries.BackupShares(new[] { 10, 20, 0 }, 10));
			Assert.Equal(new[] { 4, 3, 3 }, CityDeliveries.BackupShares(new[] { 10, 10, 10 }, 10));
			Assert.Equal(new[] { 0, 0 }, CityDeliveries.BackupShares(new[] { 10, 20 }, 0));
			Assert.Empty(CityDeliveries.BackupShares(new int[0], 10));
		}
	}
}
