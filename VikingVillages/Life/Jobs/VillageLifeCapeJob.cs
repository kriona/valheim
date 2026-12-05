using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Vikings swapping their capes at the Weaver Shop (see CapeJob) - a wolf cape for a quest to a freezing
	/// biome, leaving their own cape there, and their own back once they're home
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a city viking, whether it left its own cape at the Weaver Shop for a wolf cape, so it swaps back once home
		/// </summary>
		internal static readonly int CapeSwappedKey = "kriona.VikingVillages.cityCapeSwapped".GetStableHashCode();

		/// <summary>
		/// The quest this viking last tried to swap its cape for, so a swap that can't be made doesn't hold it back from
		/// setting out, and when it next looks to swap its cape back, in Time.time seconds
		/// </summary>
		private string capeTriedFor = "";
		private float nextCapeLook;

		/// <summary>
		/// Seconds between a viking's looks to swap its cape back
		/// </summary>
		private const float CapeLookInterval = 30f;

		/// <summary>
		/// Finds the job swapping a city viking's own cape for a wolf cape from the Weaver Shop before it sets out on a
		/// quest to a freezing biome (see CityWarmth.FreezingQuest) - once a quest, when it has no wolf cape and the
		/// Weaver Shop's chest holds one
		/// </summary>
		/// <param name="record">The quest it's setting out on</param>
		/// <returns>The job, or null when it needs none or can't get one</returns>
		private Job FindCapeForQuest(QuestRecord record)
		{
			if (!village.IsCity() || !CityWarmth.FreezingQuest(record.QuestBiome) || capeTriedFor == record.Id)
			{
				return(null);
			}
			capeTriedFor = record.Id;
			if (OwnCape(CityCrafts.WolfCape) != null)
			{
				return(null);
			}
			Container chest = CapeChest(CityCrafts.WolfCape);
			return((chest != null) ? new CapeJob(this, chest, true) : null);
		}

		/// <summary>
		/// Finds the job swapping a city viking's wolf cape back for its own cape at the Weaver Shop, once it's home from
		/// the quest it took it for and the chest holds a cape of its own kind
		/// </summary>
		/// <returns>The job, or null when it has nothing to swap back</returns>
		private Job FindCapeBackWork()
		{
			if (village == null || !village.IsCity() || Time.time < nextCapeLook || !nview.GetZDO().GetBool(CapeSwappedKey))
			{
				return(null);
			}
			nextCapeLook = Time.time + CapeLookInterval;
			if (VillageQuests.ReadFor(village, VikingIdentity.Get(nview.GetZDO())) != null)
			{
				return(null);
			}
			if (OwnCape(CityCrafts.WolfCape) == null)
			{
				SetCapeSwapped(false);
				return(null);
			}
			Container chest = CapeChest(CityColors.CapePrefab);
			return((chest != null) ? new CapeJob(this, chest, false) : null);
		}

		/// <summary>
		/// Finds a cape of the viking's own, not one it carries for the village
		/// </summary>
		/// <param name="prefab">The cape's prefab name</param>
		/// <returns>The cape, or null when it has none</returns>
		private ItemDrop.ItemData OwnCape(string prefab)
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => !VikingItems.IsCarried(item) && item.m_dropPrefab != null && item.m_dropPrefab.name == prefab));
		}

		/// <summary>
		/// Finds the Weaver Shop's chest that keeps capes (see CityCrafts.Chests), when it holds one of a kind
		/// </summary>
		/// <param name="prefab">The cape's prefab name</param>
		/// <returns>The chest, or null when it isn't loaded or holds none</returns>
		private Container CapeChest(string prefab)
		{
			string[] roles = CityCrafts.Chests(CityCrafts.WolfCape);
			List<Container> chests = UsableChests();
			return(chests.Find((Container chest) => System.Array.IndexOf(roles, CityChests.RoleNameOf(chest)) >= 0 && chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == prefab)));
		}

		/// <summary>
		/// Notes whether the viking left its own cape at the Weaver Shop
		/// </summary>
		/// <param name="swapped">True when it did</param>
		private void SetCapeSwapped(bool swapped)
		{
			if (nview.IsOwner())
			{
				nview.GetZDO().Set(CapeSwappedKey, swapped);
			}
		}

		/// <summary>
		/// A city viking swapping capes at the Weaver Shop's chest - taking a wolf cape and leaving the cape it wears,
		/// for a quest to a freezing biome, or the other way around once it's home
		/// </summary>
		private class CapeJob : Job
		{
			private readonly Container chest;
			private readonly bool toWolf;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="store">The Weaver Shop's chest</param>
			/// <param name="wolf">True to take a wolf cape, false to take its own kind of cape back</param>
			public CapeJob(VillageLife owner, Container store, bool wolf) : base(owner)
			{
				chest = store;
				toWolf = wolf;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return(toWolf ? "Taking a wolf cape for a quest" : "Leaving the wolf cape at the Weaver Shop");
			}

			/// <summary>
			/// Walks to the chest and swaps capes
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's swapped, or it can't</returns>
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
					Swap();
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
			/// Swaps the cape it wears for the one it came for, leaving its own in the chest - or keeping both when the
			/// chest has no room
			/// </summary>
			private void Swap()
			{
				string wanted = (toWolf ? CityCrafts.WolfCape : CityColors.CapePrefab);
				if (!life.OpenChest(chest))
				{
					return;
				}
				Inventory store = chest.GetInventory();
				ItemDrop.ItemData taken = store.GetAllItems().Find((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == wanted);
				if (taken == null)
				{
					return;
				}
				ItemDrop.ItemData worn = (toWolf ? life.humanoid.m_shoulderItem : life.OwnCape(CityCrafts.WolfCape));
				store.RemoveItem(taken);
				if (!life.humanoid.GetInventory().AddItem(taken))
				{
					store.AddItem(taken);
					return;
				}
				if (worn != null)
				{
					life.humanoid.UnequipItem(worn, false);
					life.humanoid.GetInventory().RemoveItem(worn);
					if (!store.AddItem(worn))
					{
						life.humanoid.GetInventory().AddItem(worn);
					}
				}
				life.humanoid.EquipItem(taken, false);
				life.SetCapeSwapped(toWolf);
				Plugin.Log.LogInfo("City: " + life.LogName() + (toWolf ? " takes a wolf cape from the Weaver Shop for a quest" : " leaves the wolf cape at the Weaver Shop and takes back a cape of its own"));
				TestLog.Count("City capes", (toWolf ? "wolf capes taken for quests" : "wolf capes left back"));
			}
		}
	}
}
