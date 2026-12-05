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
		/// Finds a city's Jarl's errand with the fireworks while it's up and about - fetching every one in the nearest
		/// chest holding any on the day of a celebration (see CityCelebration.Holiday), and putting back those it still
		/// carries once the day is over, in the nearest chest that keeps them with room for them - looking every
		/// FireworksLook seconds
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
			bool holiday = CityCelebration.Holiday(CityCelebration.Of(village));
			List<ItemDrop.ItemData> held = HeldFireworks();
			List<Container> chests = UsableChests();
			if (holiday && held.Count == 0)
			{
				Container source = Nearest(chests.FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && CityFireworks.IsFirework(item.m_dropPrefab.name) && !VikingItems.IsCarried(item))));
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
		/// Sets off one of the fireworks the viking carries in a fire, the way a player throwing one in does
		/// (Fireplace.UseItem) - the fire's effect for it, which every client sees
		/// </summary>
		/// <param name="fire">The fire, burning</param>
		/// <returns>False when it carries none the fire takes</returns>
		private bool SetOffFirework(Fireplace fire)
		{
			foreach (ItemDrop.ItemData item in HeldFireworks())
			{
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
					Plugin.Log.LogInfo("City: " + life.LogName() + " fetches " + moved + " fireworks for the celebration");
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
