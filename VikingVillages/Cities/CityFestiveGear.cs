using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Celebratory Caps, Tankards and the Horn of Celebration a city's vikings take for its celebrations (see
	/// CITIES.md's Events) - those living in the taverns and barracks fetching a cap from the Weaver Shop and a Tankard
	/// from a tavern while the city prepares, the rest taking theirs from their own house's chests on the day, the Jarl
	/// the Horn of Celebration in place of a Tankard, a wedding's couple a Midsummer Crown each from the Jarl, and each
	/// taking back what it used during the Clean Up Celebration
	/// </summary>
	internal static class CityFestiveGear
	{
		/// <summary>
		/// The items a viking takes for a celebration
		/// </summary>
		internal static readonly string[] Items = { CityCrafts.Cap, CityCrafts.Tankard, CityCrafts.Horn };

		/// <summary>
		/// When a viking fetches or takes back its gear - in its free time and the tavern's gathering, spread out, or as
		/// soon as it's up
		/// </summary>
		internal enum Errand
		{
			None,
			Fetch,
			FetchNow,
			Return
		}

		/// <summary>
		/// Lists the items a viking wants for a celebration's stage - a cap and a Tankard, or for the Jarl the Horn of
		/// Celebration, while preparing only for one living in the taverns and barracks - and for the wedding party none,
		/// but a Midsummer Crown for each of the couple on the wedding's day, which the Jarl hands them, or leaves in their
		/// house's chest when it can't
		/// </summary>
		/// <param name="stage">The city's celebration's stage today</param>
		/// <param name="shared">Whether the viking lives in a tavern or the barracks</param>
		/// <param name="jarl">Whether it's the Jarl</param>
		/// <param name="weddingParty">Whether it's the Jarl or one of the couple marrying, for a wedding</param>
		/// <param name="couple">Whether it's one of the couple marrying</param>
		/// <returns>The items' prefab names</returns>
		internal static string[] Wanted(CityCelebration.Stage stage, bool shared, bool jarl, bool weddingParty, bool couple)
		{
			bool wedding = (stage == CityCelebration.Stage.PrepareWedding || stage == CityCelebration.Stage.Wedding);
			if (wedding && weddingParty)
			{
				return((couple && stage == CityCelebration.Stage.Wedding) ? new[] { CityCrafts.Crown } : new string[0]);
			}
			string drink = ((jarl && stage == CityCelebration.Stage.Harvest) ? CityCrafts.Horn : CityCrafts.Tankard);
			switch (stage)
			{
				case CityCelebration.Stage.PrepareHarvest:
				case CityCelebration.Stage.PrepareWedding:
					return((shared ? new[] { CityCrafts.Cap, drink } : new string[0]));
				case CityCelebration.Stage.Harvest:
				case CityCelebration.Stage.Wedding:
					return(new[] { CityCrafts.Cap, drink });
				default:
					return(new string[0]);
			}
		}

		/// <summary>
		/// Works out the errand a viking has for its celebration gear - fetching what it lacks of what it wants (see
		/// Wanted), in its free time and the tavern's gathering while the city prepares and as soon as it's up on the day,
		/// or taking back what it holds once no celebration it would use it for is on
		/// </summary>
		/// <param name="stage">The city's celebration's stage today</param>
		/// <param name="lacking">Whether it lacks any of what it wants</param>
		/// <param name="holding">Whether it holds any celebration gear</param>
		/// <returns>The errand</returns>
		internal static Errand ErrandFor(CityCelebration.Stage stage, bool lacking, bool holding)
		{
			switch (stage)
			{
				case CityCelebration.Stage.PrepareHarvest:
				case CityCelebration.Stage.PrepareWedding:
					return((lacking ? Errand.Fetch : Errand.None));
				case CityCelebration.Stage.Harvest:
				case CityCelebration.Stage.Wedding:
					return((lacking ? Errand.FetchNow : Errand.None));
				default:
					return((holding ? Errand.Return : Errand.None));
			}
		}

		/// <summary>
		/// Checks whether an errand can be run at a time of a viking's day - fetching and taking back in its free time and
		/// the tavern's gathering, and fetching on the day as soon as it's up, work or not
		/// </summary>
		/// <param name="errand">The errand</param>
		/// <param name="activity">What the viking's schedule has it doing</param>
		/// <returns>True when it can</returns>
		internal static bool RunsAt(Errand errand, CitySchedule.Activity activity)
		{
			switch (errand)
			{
				case Errand.Fetch:
					return(activity == CitySchedule.Activity.Free || activity == CitySchedule.Activity.Tavern);
				case Errand.FetchNow:
					return(activity != CitySchedule.Activity.Sleep);
				case Errand.Return:
					return(activity == CitySchedule.Activity.Free);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Names a piece of celebration gear for the log and debug text
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>Its name, like "a Celebratory Cap"</returns>
		internal static string NameOf(string prefab)
		{
			switch (prefab)
			{
				case CityCrafts.Cap:
					return("a Celebratory Cap");
				case CityCrafts.Tankard:
					return("a Tankard");
				case CityCrafts.Horn:
					return("the Horn of Celebration");
				case CityCrafts.Crown:
					return("a Midsummer Crown");
				default:
					return(prefab);
			}
		}

		/// <summary>
		/// Checks whether an item is celebration gear
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsGear(string prefab)
		{
			return(System.Array.IndexOf(Items, prefab) >= 0);
		}

		/// <summary>
		/// Finds a viking's own piece of celebration gear, not one it carries for the city, like a Weaver's new cap
		/// </summary>
		/// <param name="inventory">The viking's inventory</param>
		/// <param name="prefab">The item's prefab name, or null for any of Items</param>
		/// <param name="crown">Whether a Midsummer Crown counts among any of Items - for one of a wedding's couple, but
		/// never the Jarl, whose crown is their own</param>
		/// <returns>The item, or null when it has none</returns>
		internal static ItemDrop.ItemData Own(Inventory inventory, string prefab, bool crown = false)
		{
			return(inventory.GetAllItems().Find((ItemDrop.ItemData item) => !VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && item.m_dropPrefab != null && ((prefab != null) ? item.m_dropPrefab.name == prefab : (IsGear(item.m_dropPrefab.name) || (crown && item.m_dropPrefab.name == CityCrafts.Crown)))));
		}

		/// <summary>
		/// Checks whether a city's viking lives in a tavern or the barracks, rather than a house of its own
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it does</returns>
		internal static bool LivesShared(Village village, ZDO zdo)
		{
			return(LivesShared(CityHomes.Places(village), zdo.GetVec3(Village.HomeKey, Vector3.zero)));
		}

		/// <summary>
		/// Checks whether a home is in one of a city's taverns or its barracks, rather than a house of its own
		/// </summary>
		/// <param name="places">The city's buildings (see CityHomes.Places)</param>
		/// <param name="home">Where the viking's home is, or Vector3.zero for none</param>
		/// <returns>True when it is</returns>
		internal static bool LivesShared(List<CityHomes.Place> places, Vector3 home)
		{
			if (home == Vector3.zero)
			{
				return(false);
			}
			foreach (CityHomes.Place place in places)
			{
				if (Utils.DistanceXZ(place.House.Center, home) <= CityHomes.Match)
				{
					return(CityDesigns.Is(place.Design, CityDesigns.TavernName) || CityDesigns.Is(place.Design, CityDesigns.BarracksName));
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts the pieces of an item a city's vikings living in the taverns and barracks hold for a celebration, which
		/// the Weaver and Tavernkeepers count with their chests so they don't craft more while they're out
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>How many</returns>
		internal static int Lent(Village village, string prefab)
		{
			int lent = 0;
			List<CityHomes.Place> places = CityHomes.Places(village);
			foreach (Character viking in village.Vikings())
			{
				Humanoid humanoid = viking as Humanoid;
				if (humanoid == null || humanoid.m_nview == null || !humanoid.m_nview.IsValid() || !LivesShared(places, humanoid.m_nview.GetZDO().GetVec3(Village.HomeKey, Vector3.zero)))
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
				{
					if (!VikingItems.IsCarried(item) && item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == prefab)
					{
						lent += item.m_stack;
					}
				}
			}
			return(lent);
		}

		/// <summary>
		/// Lists the chests a viking fetches an item from or takes it back to - its own house's, for one with a house, or
		/// the chests the city keeps it in (see CityCrafts.Chests)
		/// </summary>
		/// <param name="chests">The chests the viking may use</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="house">The viking's house, or null for one living in a tavern or the barracks</param>
		/// <returns>The chests</returns>
		internal static List<Container> SourcesOf(List<Container> chests, string prefab, VillagePaths.House? house)
		{
			if (house.HasValue)
			{
				return(chests.FindAll((Container chest) => Village.InHouse(house.Value, chest.transform.position, 0.5f)));
			}
			string[] roles = CityCrafts.Chests(prefab);
			return(chests.FindAll((Container chest) => System.Array.IndexOf(roles, CityChests.RoleNameOf(chest)) >= 0));
		}
	}
}
