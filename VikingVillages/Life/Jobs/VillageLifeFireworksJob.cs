using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Jarl and the fireworks bought for a celebration (see CityFireworks) - fetching them from the chests they're
	/// kept in on the day, setting them off in the plaza's fire, and putting back any left once it's over (see
	/// FireworksJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What the Jarl carries the fireworks for, so they're never taken for its own
		/// </summary>
		private const string CarryFireworks = "fireworks";

		/// <summary>
		/// How often the Jarl looks for an errand with the fireworks, in seconds
		/// </summary>
		private const float FireworksLook = 20f;

		/// <summary>
		/// When the Jarl next looks for an errand with the fireworks
		/// </summary>
		private float nextFireworksLook;

		/// <summary>
		/// Finds the fireworks the viking carries for a celebration
		/// </summary>
		/// <returns>Their stacks</returns>
		private List<ItemDrop.ItemData> HeldFireworks()
		{
			return(humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryFireworks)));
		}

		/// <summary>
		/// Finds a city's Jarl's errand with the fireworks while it's up and about - on the day of a celebration (see
		/// CityCelebration.Holiday), before its show, fetching every one in the nearest chest holding any while it carries
		/// none, and the thunderstone or surtling core of the show's finale (see CityFireworks.FinaleOf) while it carries
		/// none, and putting back what it still carries once the day is over, in the nearest chest that keeps it with room
		/// for it - looking every FireworksLook seconds
		/// </summary>
		/// <returns>The job, or null when it has none</returns>
		private Job FindFireworksWork()
		{
			if (Time.time < nextFireworksLook || village == null || !village.IsCity() || IsTraveler() || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Jarl)
			{
				return(null);
			}
			CitySchedule.Activity? activity = CityActivity();
			if (activity != CitySchedule.Activity.Work && activity != CitySchedule.Activity.Free)
			{
				return(null);
			}
			nextFireworksLook = Time.time + FireworksLook;
			CityCelebration.Stage stage = CityCelebration.Of(village);
			bool holiday = CityCelebration.Holiday(stage);
			List<ItemDrop.ItemData> held = HeldFireworks();
			List<Container> chests = UsableChests();
			if (holiday)
			{
				float showHour = ((stage == CityCelebration.Stage.Wedding) ? CityWedding.FireworksHour : CityFestival.FireworksHour);
				if (EnvMan.instance.GetDayFraction() * 24f >= showHour)
				{
					return(null);
				}
				bool wantsFireworks = !held.Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && CityFireworks.IsFirework(item.m_dropPrefab.name));
				string finale = CityFireworks.FinaleOf(village);
				bool wantsFinale = !held.Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == finale);
				Container source = Nearest(chests.FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && !VikingItems.IsCarried(item) && ((wantsFireworks && CityFireworks.IsFirework(item.m_dropPrefab.name)) || (wantsFinale && item.m_dropPrefab.name == finale)))));
				return((source != null) ? new FireworksJob(this, source, true) : null);
			}
			if (!holiday && held.Count > 0)
			{
				Container store = Nearest(chests.FindAll((Container chest) => CityChests.KeepsOf(chest) != null && CityChests.RoomIn(CityChests.KeepsOf(chest), chest, held[0]) > 0));
				return((store != null) ? new FireworksJob(this, store, false) : null);
			}
			return(null);
		}

		/// <summary>
		/// Picks what the viking sets off next of what it carries for a show (see CityFireworks.NextOfShow)
		/// </summary>
		/// <param name="finale">Set to whether it's the show's finale</param>
		/// <returns>Each item's prefab name, or none when it carries nothing for the show</returns>
		private List<string> NextOfShow(out bool finale)
		{
			List<KeyValuePair<string, int>> held = new List<KeyValuePair<string, int>>();
			foreach (ItemDrop.ItemData item in HeldFireworks())
			{
				if (item.m_dropPrefab != null)
				{
					held.Add(new KeyValuePair<string, int>(item.m_dropPrefab.name, item.m_stack));
				}
			}
			string cityPrefab = CityFireworks.PrefabOf(CityFireworks.ColorFor(CityColors.Of(village.Zdo).Name));
			return(CityFireworks.NextOfShow(held, cityPrefab, out finale));
		}

		/// <summary>
		/// Sets off one of the things the viking carries for a show in a fire - a firework, or the thunderstone or surtling
		/// core of its finale - the way a player throwing one in does (Fireplace.UseItem) - the fire's effect for it, which
		/// every client sees
		/// </summary>
		/// <param name="fire">The fire, burning</param>
		/// <param name="prefab">What it sets off, by its prefab name</param>
		/// <returns>False when it carries none of it the fire takes</returns>
		private bool SetOffFirework(Fireplace fire, string prefab)
		{
			foreach (ItemDrop.ItemData item in HeldFireworks())
			{
				if (item.m_dropPrefab == null || item.m_dropPrefab.name != prefab)
				{
					continue;
				}
				foreach (Fireplace.FireworkItem kind in fire.m_fireworkItemList)
				{
					if (kind.m_fireworkItem == null || kind.m_fireworkItem.m_itemData.m_shared.m_name != item.m_shared.m_name || item.m_stack < kind.m_fireworkItemCount)
					{
						continue;
					}
					humanoid.GetInventory().RemoveItem(item, kind.m_fireworkItemCount);
					float x = Random.Range(0f - fire.m_fireworksMaxRandomAngle, fire.m_fireworksMaxRandomAngle);
					float z = Random.Range(0f - fire.m_fireworksMaxRandomAngle, fire.m_fireworksMaxRandomAngle);
					kind.m_fireworksEffects.Create(fire.transform.position, Quaternion.Euler(x, 0f, z));
					fire.m_fuelAddedEffects.Create(fire.transform.position, fire.transform.rotation);
					Plugin.Log.LogInfo("City: " + LogName() + " sets off " + item.m_dropPrefab.name + " in the plaza's fire");
					TestLog.Count("City celebrations", "fireworks set off");
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// A city's Jarl fetching the fireworks from a chest for a celebration, or putting back those left after it
		/// </summary>
		private class FireworksJob : Job
		{
			private readonly Container chest;
			private readonly bool fetch;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Jarl's life</param>
			/// <param name="store">The chest</param>
			/// <param name="fetching">True to take every firework from the chest, false to put back every one it
			/// carries</param>
			public FireworksJob(VillageLife owner, Container store, bool fetching) : base(owner)
			{
				chest = store;
				fetch = fetching;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return(fetch ? "Fetching the fireworks for the celebration" : "Putting back the fireworks left over");
			}

			/// <summary>
			/// Walks to the chest and takes the fireworks or puts them back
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
			/// Takes every firework in the chest that fits, marking them as carried for the celebration, or puts back
			/// every one it carries that fits
			/// </summary>
			private void Act()
			{
				if (!life.OpenChest(chest))
				{
					return;
				}
				Inventory store = chest.GetInventory();
				Inventory inventory = life.humanoid.GetInventory();
				int moved = 0;
				if (fetch)
				{
					List<ItemDrop.ItemData> held = life.HeldFireworks();
					if (!held.Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && CityFireworks.IsFirework(item.m_dropPrefab.name)))
					{
						foreach (ItemDrop.ItemData item in store.GetAllItems().FindAll((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && CityFireworks.IsFirework(stored.m_dropPrefab.name) && !VikingItems.IsCarried(stored)))
						{
							ItemDrop.ItemData taken = item.Clone();
							taken.m_customData[VikingItems.CarryKey] = CarryFireworks;
							if (!inventory.AddItem(taken))
							{
								break;
							}
							store.RemoveItem(item);
							moved += taken.m_stack;
						}
					}
					// One thunderstone or surtling core for the finale, however many the chest holds
					string finale = CityFireworks.FinaleOf(life.village);
					ItemDrop.ItemData special = (held.Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == finale) ? null : store.GetAllItems().Find((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == finale && !VikingItems.IsCarried(stored)));
					bool tookFinale = false;
					if (special != null)
					{
						ItemDrop.ItemData taken = special.Clone();
						taken.m_stack = 1;
						taken.m_customData[VikingItems.CarryKey] = CarryFireworks;
						if (inventory.AddItem(taken))
						{
							store.RemoveItem(special, 1);
							tookFinale = true;
						}
					}
					Plugin.Log.LogInfo("City: " + life.LogName() + " fetches " + moved + " fireworks" + (tookFinale ? " and a " + finale + " for the finale" : "") + " for the celebration");
					TestLog.Count("City celebrations", "fireworks fetched");
					return;
				}
				foreach (ItemDrop.ItemData item in life.HeldFireworks())
				{
					ItemDrop.ItemData back = item.Clone();
					back.m_customData.Remove(VikingItems.CarryKey);
					if (!store.AddItem(back))
					{
						break;
					}
					inventory.RemoveItem(item);
					moved += back.m_stack;
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + " puts back " + moved + " fireworks left over");
				TestLog.Count("City celebrations", "fireworks put back");
			}
		}
	}
}
