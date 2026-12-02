using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Filling the fires, lights and ovens within the village straight from its chests with Torch Chores installed, the
	/// way it fills a player's from their fuel chests (see TorchChores) - the vikings fuel by hand only what the chests
	/// can't
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a PC viking, until when in ZNet time ticks it's the one filling its village's fires from the chests, so only
		/// one viking does at once
		/// </summary>
		private static readonly int AutoFillKey = "kriona.VikingVillages.vikingAutoFilling".GetStableHashCode();

		/// <summary>
		/// When the viking next fills the village's fires from its chests, in Time.time seconds
		/// </summary>
		private float nextAutoFill;

		/// <summary>
		/// Every Torch Chores interval, with it installed and on, fills each fire, light and oven within the village that
		/// has room for a whole piece of its fuel from the village's chests the viking may use, the nearest to it first,
		/// taking from the next when one runs out - one viking at a time in a village
		/// </summary>
		private void UpdateAutoFill()
		{
			if (Time.time < nextAutoFill || village == null)
			{
				return;
			}
			nextAutoFill = Time.time + TorchChores.Interval();
			if (!TorchChores.On() || OtherDoing(AutoFillKey))
			{
				return;
			}
			SetDoing(AutoFillKey, true);
			List<Container> chests = UsableChests();
			if (chests.Count == 0)
			{
				return;
			}
			bool effects = TorchChores.Effects();
			foreach (MonoBehaviour burner in VillageBurners())
			{
				AutoFill(burner, chests, effects);
			}
		}

		/// <summary>
		/// Lists the loaded fires, lights and ovens within the village that burn fuel (see Burns)
		/// </summary>
		/// <returns>Each one's Fireplace or CookingStation</returns>
		private List<MonoBehaviour> VillageBurners()
		{
			List<MonoBehaviour> burners = new List<MonoBehaviour>();
			if (ZNetScene.instance == null)
			{
				return(burners);
			}
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZNetView view = instance.Value;
				if (view == null || !view.IsValid() || !InVillage(instance.Key.GetPosition()))
				{
					continue;
				}
				MonoBehaviour burner = view.GetComponent<Fireplace>();
				if (burner == null)
				{
					burner = view.GetComponent<CookingStation>();
				}
				if (burner != null && Burns(burner, out ZNetView _, out string _, out float _))
				{
					burners.Add(burner);
				}
			}
			return(burners);
		}

		/// <summary>
		/// Checks whether a point is within the village - in it, or inside one of its houses, as its chests are (see
		/// ChestOfVillage)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private bool InVillage(Vector3 point)
		{
			return(village.Contains(point) || village.InHouse(point, 1f));
		}

		/// <summary>
		/// Checks whether a fire, light or oven burns fuel that can be added to it, the way Torch Chores tells - a fire
		/// that can be refilled and doesn't burn forever, or an oven that uses fuel
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation</param>
		/// <param name="view">Set to its network view</param>
		/// <param name="fuel">Set to its fuel's prefab name</param>
		/// <param name="maxFuel">Set to the most fuel it holds</param>
		/// <returns>True when it does and is loaded</returns>
		private static bool Burns(MonoBehaviour burner, out ZNetView view, out string fuel, out float maxFuel)
		{
			view = null;
			fuel = null;
			maxFuel = 0f;
			ItemDrop fuelItem = null;
			if (burner is Fireplace fire)
			{
				if (!fire.m_canRefill || fire.m_infiniteFuel)
				{
					return(false);
				}
				view = fire.m_nview;
				fuelItem = fire.m_fuelItem;
				maxFuel = fire.m_maxFuel;
			}
			else if (burner is CookingStation oven)
			{
				if (!oven.m_useFuel)
				{
					return(false);
				}
				view = oven.m_nview;
				fuelItem = oven.m_fuelItem;
				maxFuel = oven.m_maxFuel;
			}
			if (fuelItem == null || view == null || !view.IsValid())
			{
				return(false);
			}
			fuel = fuelItem.gameObject.name;
			return(true);
		}

		/// <summary>
		/// Checks whether a fire, light or oven is filled from the chests rather than by hand (see UpdateAutoFill) - Torch
		/// Chores is installed and on, it's within the village, and one of the chests holds its fuel
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation</param>
		/// <returns>True when it is</returns>
		private bool FilledFromChests(MonoBehaviour burner)
		{
			if (burner == null || village == null || !TorchChores.On() || !Burns(burner, out ZNetView _, out string fuel, out float _))
			{
				return(false);
			}
			return(InVillage(burner.transform.position) && ChestWithCraft(fuel) != null);
		}

		/// <summary>
		/// Fills a fire, light or oven with as much of its fuel as fits in whole pieces from the chests, the nearest to it
		/// first, and taking from the next when one runs out - the fuel going in through the game that runs it, as when a
		/// player adds it by hand (see AddAutoFuel)
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="effects">Whether the sound and flare of fuel going in play</param>
		private void AutoFill(MonoBehaviour burner, List<Container> chests, bool effects)
		{
			if (burner == null || !Burns(burner, out ZNetView view, out string fuel, out float maxFuel))
			{
				return;
			}
			ZDO zdo = view.GetZDO();
			// Fuel sent to one no game runs would go to no one
			int space = TorchChores.Space(zdo.GetFloat(ZDOVars.s_fuel), maxFuel);
			if (space <= 0 || !zdo.HasOwner())
			{
				return;
			}
			Vector3 position = burner.transform.position;
			List<Container> stocked = chests.FindAll((Container chest) => chest != null && StoredFuel(chest, fuel) > 0);
			stocked.Sort((Container a, Container b) => (a.transform.position - position).sqrMagnitude.CompareTo((b.transform.position - position).sqrMagnitude));
			int added = 0;
			foreach (Container chest in stocked)
			{
				if (added >= space)
				{
					break;
				}
				added += TakeFuel(chest, fuel, space - added);
			}
			if (added > 0)
			{
				AddAutoFuel(burner, view, maxFuel, added, effects);
				TestLog.Count("Work done", "fuel filled from the chests", added);
			}
		}

		/// <summary>
		/// Counts the fuel in a chest that isn't a viking's own
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="fuel">The fuel's prefab name</param>
		/// <returns>How many</returns>
		private static int StoredFuel(Container chest, string fuel)
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
			{
				if (item.m_dropPrefab != null && item.m_dropPrefab.name == fuel && !VikingItems.IsCarried(item))
				{
					count += item.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Takes fuel out of a chest, opening it the way a viking opens one it has reached (see OpenChest)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="fuel">The fuel's prefab name</param>
		/// <param name="wanted">How many to take</param>
		/// <returns>How many it took</returns>
		private int TakeFuel(Container chest, string fuel, int wanted)
		{
			if (wanted <= 0 || !OpenChest(chest))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			int taken = 0;
			foreach (ItemDrop.ItemData item in store.m_inventory.FindAll((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == fuel && !VikingItems.IsCarried(stored)))
			{
				if (taken >= wanted)
				{
					break;
				}
				int took = Mathf.Min(wanted - taken, item.m_stack);
				store.RemoveItem(item, took);
				taken += took;
			}
			return(taken);
		}

		/// <summary>
		/// Adds fuel to a fire, light or oven the way Torch Chores does - a fire takes it all in one RPC_AddFuelAmount,
		/// which plays the sound and flare of fuel going in, or with them turned off on a fire this game runs, goes
		/// straight into it the way Fireplace.RPC_AddFuelAmount adds it. An oven takes a piece at a time through its
		/// RPC_AddFuel, so one another game runs is sent a call per piece, and one this game runs gets it all at once the
		/// way CookingStation.RPC_AddFuel adds a piece
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation</param>
		/// <param name="view">Its network view</param>
		/// <param name="maxFuel">The most fuel it holds</param>
		/// <param name="amount">The pieces of fuel</param>
		/// <param name="effects">Whether the sound and flare of fuel going in play</param>
		private static void AddAutoFuel(MonoBehaviour burner, ZNetView view, float maxFuel, int amount, bool effects)
		{
			if (burner is Fireplace fire)
			{
				if (effects || !view.IsOwner())
				{
					view.InvokeRPC("RPC_AddFuelAmount", (float)amount);
					return;
				}
				ZDO zdo = view.GetZDO();
				zdo.Set(ZDOVars.s_fuel, Mathf.Clamp(zdo.GetFloat(ZDOVars.s_fuel) + amount, 0f, maxFuel));
				fire.UpdateState();
				return;
			}
			CookingStation oven = (CookingStation)burner;
			if (!view.IsOwner())
			{
				for (int i = 0; i < amount; i++)
				{
					view.InvokeRPC("RPC_AddFuel");
				}
				return;
			}
			oven.SetFuel(oven.GetFuel() + amount);
			if (effects)
			{
				oven.m_fuelAddedEffects.Create(oven.transform.position, oven.transform.rotation, oven.transform);
			}
		}
	}
}
