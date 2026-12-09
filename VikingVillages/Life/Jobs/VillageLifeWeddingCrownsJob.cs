using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Jarl and the Midsummer Crowns for a wedding's couple (see CityWedding) - on the morning of the wedding,
	/// up ahead of the couple (see CityWedding.JarlWake), fetching them from the chest the city keeps them in, with one
	/// made for each the chest is short of, and handing one to each of the couple once they're up (see HandCrownJob), or
	/// leaving it in a chest of their home for them to put on when the Jarl can't reach them, then putting back any left
	/// (see WeddingCrownsJob)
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
		/// How near one of the couple the Jarl walks to hand them their crown, in meters, and how long it follows them
		/// before giving up for now, in seconds
		/// </summary>
		private const float CrownHandReach = 2f;
		private const float CrownHandGiveUp = 90f;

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
		/// Finds the life of a viking loaded on this client
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>Its life, or null when it isn't loaded here</returns>
		private static VillageLife LoadedLife(ZDO zdo)
		{
			foreach (VillageLife other in All)
			{
				if (other != null && other.nview != null && other.nview.IsValid() && other.nview.GetZDO() == zdo)
				{
					return(other);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether one of the couple loaded on this client holds a Midsummer Crown of its own
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it does</returns>
		private static bool HoldsCrown(ZDO zdo)
		{
			VillageLife member = LoadedLife(zdo);
			return(member != null && CityFestiveGear.Own(member.humanoid.GetInventory(), CityCrafts.Crown) != null);
		}

		/// <summary>
		/// Lists the wedding's couple still waiting on a crown - leaving out one who holds a crown, and one for each crown
		/// already in a chest of their home
		/// </summary>
		/// <param name="chests">The chests the Jarl may use</param>
		/// <returns>Their ZDOs</returns>
		private List<ZDO> CrownsWaiting(List<Container> chests)
		{
			List<ZDO> waiting = new List<ZDO>();
			CityCelebration.CoupleOf(village, out ZDO first, out ZDO second);
			foreach (ZDO member in new[] { first, second })
			{
				if (member != null && !HoldsCrown(member))
				{
					waiting.Add(member);
				}
			}
			foreach (Container chest in chests)
			{
				int left = CityChests.Held(chest, CityCrafts.Crown);
				for (int i = 0; i < left; i++)
				{
					int found = waiting.FindIndex((ZDO member) => HomeOf(member, out VillagePaths.House house) && Village.InHouse(house, chest.transform.position, 0.5f));
					if (found < 0)
					{
						break;
					}
					waiting.RemoveAt(found);
				}
			}
			return(waiting);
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
		/// Finds a city's Jarl's errand with the Midsummer Crowns while it's up - on a wedding's day before the city
		/// gathers, as soon as it gets up, fetching one for each of the couple waiting on one (see CrownsWaiting) from the
		/// chest the city keeps them in, with one made for each that chest is short of, then handing one to each of the
		/// couple this client runs once they're up and the Jarl may go where they are (see CityReaches) with room for it,
		/// and otherwise leaving it in a chest of their home; and putting back the crowns it still carries once that's
		/// done, in the chest the city keeps them in, in its work or free time - looking every CrownsLook seconds
		/// </summary>
		/// <returns>The job, or null when it has none</returns>
		private Job FindWeddingCrownsWork()
		{
			if (Time.time < nextCrownsLook || village == null || !village.IsCity() || IsTraveler() || EnvMan.instance == null || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Jarl)
			{
				return(null);
			}
			CitySchedule.Activity? activity = CityActivity();
			bool up = (activity == CitySchedule.Activity.Work || activity == CitySchedule.Activity.Free);
			if (!up && activity != CitySchedule.Activity.WakeUp)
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
				Container store = ((held > 0 && up) ? Nearest(kept.FindAll((Container chest) => chest.GetInventory().HaveEmptySlot())) : null);
				return((store != null) ? new WeddingCrownsJob(this, store, CrownsErrand.PutBack, 0) : null);
			}
			List<ZDO> waiting = CrownsWaiting(chests);
			if (waiting.Count == 0)
			{
				zdo.Set(CrownsDayKey, today);
				Plugin.Log.LogInfo("City: " + LogName() + " has given the couple their crowns for their wedding");
				return(null);
			}
			if (held < waiting.Count)
			{
				Container source = Nearest(kept.FindAll((Container chest) => CityChests.Held(chest, CityCrafts.Crown) > 0));
				if (source != null)
				{
					return(new WeddingCrownsJob(this, source, CrownsErrand.Fetch, waiting.Count - held));
				}
				// With too few kept, the couple get one anyway
				int made = Carry(ItemOf(CityCrafts.Crown), waiting.Count - held, CarryCrowns);
				Plugin.Log.LogInfo("City: " + LogName() + " has " + made + " Midsummer Crowns made for the wedding, the city keeping too few");
				TestLog.Count("City celebrations", "wedding crowns made");
			}
			foreach (ZDO member in waiting)
			{
				VillageLife taker = LoadedLife(member);
				bool runs = (taker != null && taker.active && taker.nview.IsOwner() && !taker.humanoid.IsDead());
				// One still asleep is handed its crown once it's up
				if (runs && taker.Asleep())
				{
					continue;
				}
				if (runs && CityReaches(taker.transform.position) && taker.humanoid.GetInventory().HaveEmptySlot())
				{
					return(new HandCrownJob(this, taker, false));
				}
				Container chest = (HomeOf(member, out VillagePaths.House house) ? CrownChestIn(chests, house) : null);
				if (chest != null)
				{
					return(new WeddingCrownsJob(this, chest, CrownsErrand.Leave, 1));
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the city's Jarl for one of a wedding's couple to give their Midsummer Crown back to - one this client
		/// runs, up, somewhere the viking may go (see CityReaches), and with room for it
		/// </summary>
		/// <returns>The Jarl's life, or null when there's none to give it to now</returns>
		private VillageLife CrownJarl()
		{
			foreach (VillageLife other in All)
			{
				if (other == this || other == null || !other.active || other.village != village || !other.nview.IsOwner() || !other.IsCityJarl() || other.IsTraveler())
				{
					continue;
				}
				if (!other.humanoid.IsDead() && !other.Asleep() && CityReaches(other.transform.position) && other.humanoid.GetInventory().HaveEmptySlot())
				{
					return(other);
				}
			}
			return(null);
		}

		/// <summary>
		/// A city's Jarl handing one of a wedding's couple their Midsummer Crown, or one of the couple giving theirs back
		/// to the Jarl after the wedding - walking up to the other until within CrownHandReach and holding it out to them,
		/// giving up after CrownHandGiveUp seconds or when the other falls asleep. The Jarl carries a crown given back
		/// to put back in their wardrobe (see FindWeddingCrownsWork)
		/// </summary>
		private class HandCrownJob : Job
		{
			private readonly VillageLife taker;
			private readonly bool back;
			private float giveUpAt;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The life of the viking handing the crown over</param>
			/// <param name="to">The life of the viking it hands the crown to</param>
			/// <param name="giveBack">True for one of the couple giving their crown back to the Jarl, false for the Jarl
			/// handing one of the couple theirs</param>
			public HandCrownJob(VillageLife owner, VillageLife to, bool giveBack) : base(owner)
			{
				taker = to;
				back = giveBack;
			}

			/// <summary>
			/// Notes when it gives up
			/// </summary>
			public override void Begin()
			{
				giveUpAt = Time.time + CrownHandGiveUp;
			}

			/// <summary>
			/// Finds the viking it hands the crown to
			/// </summary>
			/// <returns>Them</returns>
			public override Character Focus()
			{
				return((taker != null) ? taker.humanoid : null);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				if (back)
				{
					return("Giving " + ((taker != null) ? taker.LogName() : "the Jarl") + " back the Midsummer Crown");
				}
				return("Handing " + ((taker != null) ? taker.LogName() : "the couple") + " a Midsummer Crown for the wedding");
			}

			/// <summary>
			/// Walks up to the viking it hands the crown to and holds it out to them, handing it over once it has reached
			/// out
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has handed it over, or it can't</returns>
			public override bool Tick(float dt)
			{
				if (taker == null || !taker.active || taker.humanoid.IsDead() || !taker.nview.IsOwner() || taker.Asleep() || Time.time >= giveUpAt)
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
				if (Vector3.Distance(taker.transform.position, life.transform.position) > CrownHandReach)
				{
					life.Go(dt, taker.transform.position, CrownHandReach - 0.5f, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
					return(false);
				}
				life.ai.StopMoving();
				life.Face(taker.transform.position);
				taker.Face(life.transform.position);
				VikingPoses.Interact(life.humanoid);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Hands one of the crowns the Jarl carries to the one of the couple as their own, or the crown one of the
			/// couple holds back to the Jarl, carried to put away
			/// </summary>
			private void Act()
			{
				Inventory inventory = taker.humanoid.GetInventory();
				if (back)
				{
					ItemDrop.ItemData own = CityFestiveGear.Own(life.humanoid.GetInventory(), CityCrafts.Crown);
					if (own == null || !inventory.HaveEmptySlot())
					{
						return;
					}
					life.humanoid.UnequipItem(own, false);
					if (taker.CarryLaden(own, 1, CarryCrowns) < 1)
					{
						return;
					}
					life.humanoid.GetInventory().RemoveItem(own, 1);
					Plugin.Log.LogInfo("City: " + life.LogName() + " gives " + taker.LogName() + " back the Midsummer Crown from their wedding");
					TestLog.Count("City celebrations", "wedding crowns given back");
					return;
				}
				ItemDrop.ItemData crown = life.HeldCrowns().Find((ItemDrop.ItemData item) => item.m_stack > 0);
				if (crown == null || !inventory.HaveEmptySlot())
				{
					return;
				}
				ItemDrop.ItemData given = crown.Clone();
				given.m_stack = 1;
				given.m_equipped = false;
				given.m_customData.Remove(VikingItems.CarryKey);
				if (!inventory.AddItem(given))
				{
					return;
				}
				life.humanoid.GetInventory().RemoveItem(crown, 1);
				Plugin.Log.LogInfo("City: " + life.LogName() + " hands " + taker.LogName() + " a Midsummer Crown for their wedding");
				TestLog.Count("City celebrations", "wedding crowns handed");
			}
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
