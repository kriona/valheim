using System;
using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Counts every loaded village's resources once each game day during a test run, writing a line with every item it
	/// holds and how each changed since its last count, along with what the local player moved in or out of it, so what
	/// the village makes and uses itself shows apart from what players bring it (see ResourceTally)
	/// </summary>
	/// <remarks>
	/// A village's resources are what it has to work with (see VillageLife.HoldingsOf) - the items in its chests,
	/// carried by its vikings and lying in it, and what its smelters and windmills hold - without its stations. What's
	/// queued in those counts as the ore or barley it still is, though the village's goal counts it as what it will be.
	/// The line ends with how much is queued in them and how much they've finished but not dropped, where no one can use
	/// it yet. A village is counted as a game day begins, or as soon after as every zone it reaches across has loaded
	/// and settled, so one only partly loaded isn't counted short, and a new one once it's stocked and its vikings have
	/// moved in (see VillageCountWait). One that wasn't loaded for a while is counted against its last count, days
	/// before. Only the local player's moves are seen - what they put in or take out of a village
	/// chest, noted as they close it, and what they drop in the village or pick up from it - so another player's moves
	/// count as the village's own
	/// </remarks>
	internal static class ResourceLedger
	{
		/// <summary>
		/// Each village's tally, by where its farm stands on the ground, rounded to the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, ResourceTally> tallies = new Dictionary<Vector2Int, ResourceTally>();

		/// <summary>
		/// The village chest the local player has open, its village, and how many of each item it held as they opened
		/// it, by prefab name, with an item of each
		/// </summary>
		private static Container opened;
		private static Village openedVillage;
		private static Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>> openedHeld;

		/// <summary>
		/// Counts each loaded village that hasn't been counted today, once it's ready (see VillageCountWait) - call it from
		/// the test log's checks. A village whose count throws costs only its own (see TestLog.Caught)
		/// </summary>
		public static void CheckDay()
		{
			if (EnvMan.instance == null)
			{
				return;
			}
			int today = EnvMan.instance.GetDay();
			foreach (Village village in Village.Loaded())
			{
				try
				{
					ResourceTally tally = TallyOf(village);
					if (tally.Day == today || !VillageCountWait.Ready(village))
					{
						continue;
					}
					string when = "day " + today + " " + TestLog.Clock(DayClock.Now());
					VillageLife.InStations(village, out Dictionary<string, int> queued, out Dictionary<string, int> queuedAsMade, out Dictionary<string, int> finished);
					Dictionary<string, int> counts = ResourceTally.CountedAsQueued(Resources(village), queued, queuedAsMade);
					Plugin.Log.LogInfo("Resources: " + tally.Label + " on " + tally.Count(counts, queued, finished, when, today));
				}
				catch (Exception exception)
				{
					TestLog.Caught(exception);
				}
			}
		}

		/// <summary>
		/// Gets what a village has to work with, by prefab name, leaving out its stations
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many of each item it has</returns>
		private static Dictionary<string, int> Resources(Village village)
		{
			Dictionary<string, int> counts = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> item in VillageLife.HoldingsOf(village).Stock)
			{
				if (item.Value > 0 && !item.Key.StartsWith("station:"))
				{
					counts[item.Key] = item.Value;
				}
			}
			return(counts);
		}

		/// <summary>
		/// Finds a village's tally, making it the first time
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Its tally</returns>
		private static ResourceTally TallyOf(Village village)
		{
			Vector2Int key = new Vector2Int(Mathf.RoundToInt(village.Farm.x), Mathf.RoundToInt(village.Farm.z));
			if (!tallies.TryGetValue(key, out ResourceTally tally))
			{
				tally = new ResourceTally { Label = "the village at " + Coords.Of(village.Farm) };
				tallies[key] = tally;
			}
			return(tally);
		}

		/// <summary>
		/// Notes items the local player put into a village or took out of it, and coins for the gold ledger too (see
		/// GoldLedger)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="amount">How many - above 0 for put in, below 0 for taken out</param>
		private static void PlayerMoved(Village village, string item, int amount)
		{
			if (!TestLog.On || village == null)
			{
				return;
			}
			TallyOf(village).PlayerMoved(item, amount);
			if (GoldLedger.IsCoins(item))
			{
				if (amount > 0)
				{
					GoldLedger.In(village, "put in by players", "", amount);
				}
				else
				{
					GoldLedger.Out(village, "taken by players", "", -amount);
				}
			}
		}

		/// <summary>
		/// Notes what a village chest holds as the local player opens it, to tell what they took or put in once they
		/// close it (see PlayerClosed)
		/// </summary>
		/// <param name="chest">The chest</param>
		public static void PlayerOpened(Container chest)
		{
			opened = null;
			if (!TestLog.On || chest == null)
			{
				return;
			}
			Village village = Village.Find(chest.transform.position);
			if (village == null || !VillageLife.IsVillageChest(village, chest))
			{
				return;
			}
			opened = chest;
			openedVillage = village;
			openedHeld = Held(chest);
		}

		/// <summary>
		/// Notes what the local player took from the village chest they had open, or put in it, as they close it - for
		/// the village's resources, and its food for the food ledger (see FoodLedger)
		/// </summary>
		/// <param name="chest">The chest</param>
		public static void PlayerClosed(Container chest)
		{
			if (chest == null || chest != opened)
			{
				return;
			}
			opened = null;
			Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>> now = Held(chest);
			HashSet<string> names = new HashSet<string>(openedHeld.Keys);
			names.UnionWith(now.Keys);
			foreach (string name in names)
			{
				bool had = openedHeld.TryGetValue(name, out KeyValuePair<ItemDrop.ItemData, int> before);
				bool has = now.TryGetValue(name, out KeyValuePair<ItemDrop.ItemData, int> after);
				int change = (has ? after.Value : 0) - (had ? before.Value : 0);
				ItemDrop.ItemData item = (has ? after.Key : before.Key);
				PlayerMoved(openedVillage, name, change);
				if (change < 0)
				{
					FoodLedger.Out(openedVillage, "taken by players", item, -change);
				}
				else if (change > 0)
				{
					FoodLedger.In(openedVillage, "put in by players", item, change);
				}
			}
		}

		/// <summary>
		/// Counts the items a chest holds that count toward the village's resources (see VillageLife.HoldingsOf)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>How many of each, by prefab name, with an item of each</returns>
		private static Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>> Held(Container chest)
		{
			Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>> held = new Dictionary<string, KeyValuePair<ItemDrop.ItemData, int>>();
			foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
			{
				if (item.m_dropPrefab == null || VikingItems.IsCarried(item))
				{
					continue;
				}
				string name = item.m_dropPrefab.name;
				int count = (held.TryGetValue(name, out KeyValuePair<ItemDrop.ItemData, int> had) ? had.Value : 0);
				held[name] = new KeyValuePair<ItemDrop.ItemData, int>(item.Clone(), count + item.m_stack);
			}
			return(held);
		}

		/// <summary>
		/// Notes items the local player dropped in a village, where they count toward its resources as they lie there
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="amount">How many</param>
		public static void PlayerDropped(Humanoid player, string item, int amount)
		{
			if (!TestLog.On || player == null || player != Player.m_localPlayer)
			{
				return;
			}
			Vector3 position = player.transform.position;
			Village village = Village.Find(position);
			if (village != null && village.Contains(position))
			{
				PlayerMoved(village, item, amount);
			}
		}

		/// <summary>
		/// Notes items the local player picked up lying in a village, where they counted toward its resources
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="amount">How many</param>
		/// <param name="position">Where they lay</param>
		public static void PlayerPickedUp(Humanoid player, string item, int amount, Vector3 position)
		{
			if (!TestLog.On || player == null || player != Player.m_localPlayer)
			{
				return;
			}
			Village village = Village.Find(position);
			if (village != null && village.Contains(position) && village.OwnsPiece(position))
			{
				PlayerMoved(village, item, -amount);
			}
		}

		/// <summary>
		/// Forgets every village's tally, as a run starts
		/// </summary>
		public static void Clear()
		{
			tallies.Clear();
			opened = null;
		}
	}
}
