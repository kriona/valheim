using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Which of a village's chores each city profession takes on in its work time (see CITIES.md's Professions) - a
	/// city viking does only its own profession's, and none of them in its free time. What every viking does for itself,
	/// like eating, putting away loot and seeing to its own gear, isn't a chore and is left to every profession
	/// </summary>
	internal static class CityChores
	{
		/// <summary>
		/// A village chore, as a viking finds it (see VillageLife.FindWork and the rolled jobs of ChooseJob)
		/// </summary>
		internal enum Chore
		{
			PenFence,
			Trade,
			Deliver,
			IdleDeliver,
			Fetch,
			FarmDrops,
			Brew,
			Honey,
			Cook,
			Meal,
			Food,
			Paths,
			Repair,
			Snow,
			Fire,
			TakeDown,
			Cart,
			Boats,
			Chests,
			RefineryGate,
			FeedValkyrie,
			FuelShield,
			Tools,
			Arrows,
			Smelt,
			Craft,
			Wood,
			Lights,
			Trees,
			Sort,
			LightSupplies,
			Torch,
			SilverArrows,
			Goal,
			Mill,
			Flour,
			Farm,
			Feed,
			Hive,
			Stock,
			ShopWood,
			Forage,
			Hunt,
			Butcher
		}

		/// <summary>
		/// Each chore's professions - a chore missing from the table is one cities don't have (see CITIES.md's Jobs
		/// Cities Don't Have)
		/// </summary>
		private static readonly Dictionary<Chore, CityProfessions.Profession[]> Takers = new Dictionary<Chore, CityProfessions.Profession[]>
		{
			{ Chore.PenFence, new[] { CityProfessions.Profession.MaintenanceWorker, CityProfessions.Profession.FarmGuard } },
			{ Chore.Trade, new[] { CityProfessions.Profession.Merchant } },
			{ Chore.Deliver, new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker, CityProfessions.Profession.Brewer, CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.IdleDeliver, new[] { CityProfessions.Profession.Jarl } },
			{ Chore.Fetch, new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.FarmDrops, new[] { CityProfessions.Profession.Farmer } },
			{ Chore.Brew, new[] { CityProfessions.Profession.Brewer } },
			{ Chore.Honey, new[] { CityProfessions.Profession.Brewer } },
			{ Chore.Cook, new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker } },
			{ Chore.Meal, new[] { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker } },
			{ Chore.Food, new[] { CityProfessions.Profession.Hunter } },
			{ Chore.Repair, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Snow, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Fire, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Cart, new[] { CityProfessions.Profession.FarmGuard } },
			{ Chore.Boats, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.RefineryGate, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.FeedValkyrie, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.FuelShield, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Tools, new[] { CityProfessions.Profession.Smith } },
			{ Chore.Arrows, new[] { CityProfessions.Profession.Smith } },
			{ Chore.Smelt, new[] { CityProfessions.Profession.Smith } },
			{ Chore.Craft, new[] { CityProfessions.Profession.Weaver, CityProfessions.Profession.Tavernkeeper } },
			{ Chore.Wood, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Lights, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Trees, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Sort, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Goal, new[] { CityProfessions.Profession.Smith } },
			{ Chore.Mill, new[] { CityProfessions.Profession.Farmer, CityProfessions.Profession.Weaver, CityProfessions.Profession.Baker } },
			{ Chore.Flour, new[] { CityProfessions.Profession.MaintenanceWorker } },
			{ Chore.Farm, new[] { CityProfessions.Profession.Farmer, CityProfessions.Profession.FarmGuard, CityProfessions.Profession.Weaver } },
			{ Chore.Feed, new[] { CityProfessions.Profession.Farmer } },
			{ Chore.Hive, new[] { CityProfessions.Profession.Brewer } },
			{ Chore.ShopWood, new[] { CityProfessions.Profession.Woodcutter } },
			{ Chore.Forage, new[] { CityProfessions.Profession.Forager } },
			{ Chore.Hunt, new[] { CityProfessions.Profession.Hunter } },
			{ Chore.Butcher, new[] { CityProfessions.Profession.Farmer, CityProfessions.Profession.FarmGuard } }
		};

		/// <summary>
		/// Checks whether a profession takes on a chore, one another mod added too
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="chore">The chore</param>
		/// <returns>True when it does</returns>
		internal static bool Takes(CityProfessions.Profession profession, Chore chore)
		{
			if (AddedProfessions.IsAdded(profession))
			{
				return(AddedProfessions.All.Takes(profession, chore));
			}
			return(Takers.TryGetValue(chore, out CityProfessions.Profession[] takers) && System.Array.IndexOf(takers, profession) >= 0);
		}

		/// <summary>
		/// Checks whether a city viking takes on a chore now - one of its profession's, in its work time
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="activity">What its schedule has it doing</param>
		/// <param name="chore">The chore</param>
		/// <returns>True when it does</returns>
		internal static bool TakesNow(CityProfessions.Profession profession, CitySchedule.Activity activity, Chore chore)
		{
			return(activity == CitySchedule.Activity.Work && Takes(profession, chore));
		}

		/// <summary>
		/// Checks whether a viking foraging at home picks wild plants - any it finds in a village, and in a city, whose
		/// Foragers go on quests for its plants (see CityNeeds.Forage), only the one thing crafting is short of
		/// </summary>
		/// <param name="city">Whether its village is a city</param>
		/// <param name="only">The prefab name of the one thing it's after, or null for any food or flint</param>
		/// <returns>True when it does</returns>
		internal static bool PicksWild(bool city, string only)
		{
			return(!city || only != null);
		}

		/// <summary>
		/// Checks whether a city's Foragers leave its beehives to its Brewer - while someone in it works as one. With the
		/// Brewer dead, or standing in for another profession (see CityStandIns), the Foragers take the honey, so no hive
		/// fills up and stops making it
		/// </summary>
		/// <param name="working">The professions the city's living vikings work at (see CityProfessions.Of)</param>
		/// <returns>True when they do</returns>
		internal static bool LeavesHoney(List<CityProfessions.Profession> working)
		{
			return(working.Contains(CityProfessions.Profession.Brewer));
		}

		/// <summary>
		/// Checks whether a profession works a city's Plains station - the Farmers and the Baker grinding barley at the
		/// windmills, the Weaver spinning flax at the spinning wheels, and none of them the other's
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="station">The station's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool MillsAt(CityProfessions.Profession profession, string station)
		{
			switch (station)
			{
				case CropUse.WindmillPrefab:
					return(profession == CityProfessions.Profession.Farmer || profession == CityProfessions.Profession.Baker);
				case VillageLife.SpinningWheelPrefab:
					return(profession == CityProfessions.Profession.Weaver);
				default:
					return(false);
			}
		}
	}
}
