using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Jarl and the Midsummer Crowns for a wedding's couple (see CityWedding) - on the morning of the wedding,
	/// fetching them from the chest the city keeps them in, with one made for each the chest is short of, and leaving one
	/// in a chest of each of the couple's homes for them to put on, then putting back any left (see WeddingCrownsJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What the Jarl carries the crowns for, so they're never taken for its own
		/// </summary>
		private const string CarryCrowns = "crowns";

		/// <summary>
		/// How often the Jarl looks for an errand with the crowns, in seconds
		/// </summary>
		private const float CrownsLook = 20f;

		/// <summary>
		/// The day the Jarl last left the couple's crowns, kept on the Jarl's ZDO so it doesn't leave them again
		/// </summary>
		public static readonly int CrownsDayKey = "kriona.VikingVillages.cityWeddingCrownsDay".GetStableHashCode();

		/// <summary>
		/// When the Jarl next looks for an errand with the crowns
		/// </summary>
		private float nextCrownsLook;

		/// <summary>
		/// What the Jarl does with the crowns at a chest
		/// </summary>
		private enum CrownsErrand
		{
			Fetch,
			Leave,
			PutBack
		}

		/// <summary>
		/// Finds the crowns the viking carries for a wedding
		/// </summary>
		/// <returns>Their stacks</returns>
		private List<ItemDrop.ItemData> HeldCrowns()
		{
			return(humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryCrowns)));
		}

		/// <summary>
		/// Counts the crowns the viking carries for a wedding
		/// </summary>
		/// <returns>How many</returns>
		private int HeldCrownCount()
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in HeldCrowns())
			{
				count += item.m_stack;
			}
			return(count);
		}

		/// <summary>
		/// Finds a city viking's home, the way the viking finds it for itself (see Home) - the core house nearest where it
		/// lives
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="house">Its home</param>
		/// <returns>False when it has none</returns>
		private bool HomeOf(ZDO zdo, out VillagePaths.House house)
		{
			house = default(VillagePaths.House);
			Vector3 center = zdo.GetVec3(Village.HomeKey, Vector3.zero);
			if (center == Vector3.zero || !village.NearestHouse(center, out house))
			{
				return(false);
			}
			if (!village.IsCore(house) && village.NearestCoreHouse(house.Center, out VillagePaths.House core))
			{
				house = core;
			}
			return(true);
		}

		/// <summary>
		/// Checks whether one of the couple loaded on this client holds a Midsummer Crown of its own
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it does</returns>
		private static bool HoldsCrown(ZDO zdo)
		{
			foreach (VillageLife other in All)
			{
				if (other != null && other.nview != null && other.nview.IsValid() && other.nview.GetZDO() == zdo)
				{
					return(CityFestiveGear.Own(other.humanoid.GetInventory(), CityCrafts.Crown) != null);
				}
			}
			return(false);
		}

		/// <summary>
		/// Lists the homes of the wedding's couple still waiting on a crown, a home once for each of them - leaving out one
		/// who holds a crown, and a home for each crown already in its chests
		/// </summary>
		/// <param name="chests">The chests the Jarl may use</param>
		/// <returns>The homes</returns>
		private List<VillagePaths.House> CrownHomes(List<Container> chests)
		{
			List<VillagePaths.House> homes = new List<VillagePaths.House>();
			CityCelebration.CoupleOf(village, out ZDO first, out ZDO second);
			foreach (ZDO member in new[] { first, second })
			{
				if (member != null && !HoldsCrown(member) && HomeOf(member, out VillagePaths.House house))
				{
					homes.Add(house);
				}
			}
			foreach (Container chest in chests)
			{
				int waiting = CityChests.Held(chest, CityCrafts.Crown);
				for (int i = 0; i < waiting; i++)
				{
					int found = homes.FindIndex((VillagePaths.House house) => Village.InHouse(house, chest.transform.position, 0.5f));
					if (found < 0)
					{
						break;
					}
					homes.RemoveAt(found);
				}
			}
			return(homes);
		}

		/// <summary>
		/// Finds a chest in a home with room for a crown, loaded on this client - one keeping nothing in particular first
		/// </summary>
		/// <param name="chests">The chests the Jarl may use</param>
		/// <param name="house">The home</param>
		/// <returns>The chest, or null when none is loaded with room</returns>
		private Container CrownChestIn(List<Container> chests, VillagePaths.House house)
		{
			List<Container> inside = chests.FindAll((Container chest) => Village.InHouse(house, chest.transform.position, 0.5f) && chest.GetInventory().HaveEmptySlot());
			List<Container> plain = inside.FindAll((Container chest) => CityChests.KeepsOf(chest) == null);
			return(Nearest((plain.Count > 0) ? plain : inside));
		}

		/// <summary>
		/// Finds a city's Jarl's errand with the Midsummer Crowns while it's up and about - on a wedding's day before the
		/// city gathers, fetching one for each of the couple's homes waiting on one (see CrownHomes) from the chest the
		/// city keeps them in, with one made for each that chest is short of, then leaving one in a chest of each home;
		/// and putting back the crowns it still carries once that's done, in the chest the city keeps them in - looking
		/// every CrownsLook seconds
		/// </summary>
		/// <returns>The job, or null when it has none</returns>
		private Job FindWeddingCrownsWork()
		{
			if (Time.time < nextCrownsLook || village == null || !village.IsCity() || IsTraveler() || EnvMan.instance == null || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Jarl)
			{
				return(null);
			}
			CitySchedule.Activity? activity = CityActivity();
			if (activity != CitySchedule.Activity.Work && activity != CitySchedule.Activity.Free)
			{
				return(null);
			}
			nextCrownsLook = Time.time + CrownsLook;
			ZDO zdo = nview.GetZDO();
			long today = EnvMan.instance.GetDay();
			bool due = (CityCelebration.Of(village) == CityCelebration.Stage.Wedding && EnvMan.instance.GetDayFraction() * 24f < CityWedding.GatherHour && zdo.GetLong(CrownsDayKey, -1L) != today);
			List<Container> chests = UsableChests();
			List<Container> kept = CityFestiveGear.SourcesOf(chests, CityCrafts.Crown, null);
			int held = HeldCrownCount();
			if (!due)
			{
				Container store = ((held > 0) ? Nearest(kept.FindAll((Container chest) => chest.GetInventory().HaveEmptySlot())) : null);
				return((store != null) ? new WeddingCrownsJob(this, store, CrownsErrand.PutBack, 0) : null);
			}
			List<VillagePaths.House> homes = CrownHomes(chests);
			if (homes.Count == 0)
			{
				zdo.Set(CrownsDayKey, today);
				Plugin.Log.LogInfo("City: " + LogName() + " has left the couple's crowns for their wedding");
				return(null);
			}
			if (held < homes.Count)
			{
				Container source = Nearest(kept.FindAll((Container chest) => CityChests.Held(chest, CityCrafts.Crown) > 0));
				if (source != null)
				{
					return(new WeddingCrownsJob(this, source, CrownsErrand.Fetch, homes.Count - held));
				}
				// With too few kept, the couple get one anyway
				int made = Carry(ItemOf(CityCrafts.Crown), homes.Count - held, CarryCrowns);
				Plugin.Log.LogInfo("City: " + LogName() + " has " + made + " Midsummer Crowns made for the wedding, the city keeping too few");
				TestLog.Count("City celebrations", "wedding crowns made");
			}
			foreach (VillagePaths.House house in homes)
			{
				Container chest = CrownChestIn(chests, house);
				if (chest != null)
				{
					return(new WeddingCrownsJob(this, chest, CrownsErrand.Leave, 1));
				}
			}
			return(null);
		}

		/// <summary>
		/// A city's Jarl fetching Midsummer Crowns from a chest for a wedding, leaving one in a chest of one of the
		/// couple's homes, or putting back those left after
		/// </summary>
		private class WeddingCrownsJob : Job
		{
			private readonly Container chest;
			private readonly CrownsErrand errand;
			private readonly int count;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Jarl's life</param>
			/// <param name="store">The chest</param>
			/// <param name="what">What it does at the chest</param>
			/// <param name="crowns">How many crowns it fetches or leaves</param>
			public WeddingCrownsJob(VillageLife owner, Container store, CrownsErrand what, int crowns) : base(owner)
			{
				chest = store;
				errand = what;
				count = crowns;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				switch (errand)
				{
					case CrownsErrand.Fetch:
						return("Fetching the Midsummer Crowns for the wedding");
					case CrownsErrand.Leave:
						return("Leaving a Midsummer Crown for the wedding");
					default:
						return("Putting back the Midsummer Crowns left over");
				}
			}

			/// <summary>
			/// Walks to the chest and fetches, leaves or puts back the crowns
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has, or it can't</returns>
			public override bool Tick(float dt)
			{
				if (chest == null)
				{
					return(true);
				}
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					Act();
					return(true);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					return(life.moveFailed);
				}
				life.Face(chest.transform.position);
				VikingPoses.Interact(life.humanoid);
				life.ShowChestOpen(chest);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Takes up to count crowns from the chest, marked as carried for the wedding, leaves one in it as its own, or
			/// puts back every one it carries that fits
			/// </summary>
			private void Act()
			{
				if (!life.OpenChest(chest))
				{
					return;
				}
				Inventory store = chest.GetInventory();
				Inventory inventory = life.humanoid.GetInventory();
				if (errand == CrownsErrand.Fetch)
				{
					int moved = 0;
					ItemDrop.ItemData stored;
					while (moved < count && (stored = store.GetAllItems().Find((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == CityCrafts.Crown && !VikingItems.IsCarried(item))) != null)
					{
						if (life.Carry(stored, 1, CarryCrowns) < 1)
						{
							break;
						}
						store.RemoveItem(stored, 1);
						moved++;
					}
					Plugin.Log.LogInfo("City: " + life.LogName() + " fetches " + moved + " Midsummer Crowns for the wedding");
					TestLog.Count("City celebrations", "wedding crowns fetched");
					return;
				}
				int left = 0;
				foreach (ItemDrop.ItemData item in life.HeldCrowns())
				{
					int moving = ((errand == CrownsErrand.Leave) ? Mathf.Min(count - left, item.m_stack) : item.m_stack);
					if (moving <= 0)
					{
						break;
					}
					ItemDrop.ItemData given = item.Clone();
					given.m_stack = moving;
					given.m_customData.Remove(VikingItems.CarryKey);
					if (!store.AddItem(given))
					{
						break;
					}
					inventory.RemoveItem(item, moving);
					left += moving;
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + ((errand == CrownsErrand.Leave) ? " leaves " + left + " Midsummer Crown in one of the couple's homes for their wedding" : " puts back " + left + " Midsummer Crowns after the wedding"));
				TestLog.Count("City celebrations", ((errand == CrownsErrand.Leave) ? "wedding crowns left" : "wedding crowns put back"));
			}
		}
	}
}
