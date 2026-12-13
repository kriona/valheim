using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Filling the fires and lights within the village straight from its chests with Torch Chores installed, the way it
	/// fills a player's from their fuel chests (see TorchChores) - the vikings fuel by hand only what the chests can't
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a PC viking, until when in ZNet time ticks it's the one filling its village's fires from the chests, so only
		/// one viking does at once (see VikingsPerJob)
		/// </summary>
		internal static readonly int AutoFillKey = "kriona.VikingVillages.vikingAutoFilling".GetStableHashCode();

		/// <summary>
		/// When the viking next fills the village's fires from its chests, in Time.time seconds
		/// </summary>
		private float nextAutoFill;

		/// <summary>
		/// Every Torch Chores interval, with it installed and on, fills each fire and light within the village that has
		/// room for a whole piece of its fuel from the village's chests the viking may use, the nearest to it first,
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
			foreach (Fireplace fire in VillageFires())
			{
				AutoFill(fire, chests, effects);
			}
		}

		/// <summary>
		/// The lists AutoFill and VillageFires fill each time rather than making new ones - the fires, and the chests
		/// holding a fire's fuel with where that fire stands, which NearerFuelChest sorts them by
		/// </summary>
		private static readonly List<Fireplace> autoFillFires = new List<Fireplace>();
		private static readonly List<Container> fuelChests = new List<Container>();
		private static Vector3 fuelChestsFor;

		/// <summary>
		/// Sorts the chests holding a fire's fuel by how near they are to it (see fuelChestsFor)
		/// </summary>
		private static readonly System.Comparison<Container> NearerFuelChest = (Container a, Container b) => (a.transform.position - fuelChestsFor).sqrMagnitude.CompareTo((b.transform.position - fuelChestsFor).sqrMagnitude);

		/// <summary>
		/// Lists the loaded fires and lights within the village that burn fuel (see Burns), but for a city's Player House's
		/// </summary>
		/// <returns>The fires, a list kept to be filled again on the next call</returns>
		private List<Fireplace> VillageFires()
		{
			List<Fireplace> fires = autoFillFires;
			fires.Clear();
			if (ZNetScene.instance == null)
			{
				return(fires);
			}
			foreach (Fireplace fire in LoadedObjects.Fires.Loaded())
			{
				ZDO zdo = fire.m_nview.GetZDO();
				if (!CityPlayerHouse.IsPiece(zdo) && InVillage(zdo.GetPosition()) && Burns(fire, out string _))
				{
					fires.Add(fire);
				}
			}
			return(fires);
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
		/// Checks whether a fire or light burns fuel that can be added to it, the way Torch Chores tells - one that can be
		/// refilled and doesn't burn forever
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="fuel">Set to its fuel's prefab name, or null</param>
		/// <returns>True when it does and is loaded</returns>
		private static bool Burns(Fireplace fire, out string fuel)
		{
			fuel = null;
			if (fire == null || !fire.m_canRefill || fire.m_infiniteFuel || fire.m_fuelItem == null || fire.m_nview == null || !fire.m_nview.IsValid())
			{
				return(false);
			}
			fuel = fire.m_fuelItem.gameObject.name;
			return(true);
		}

		/// <summary>
		/// Checks whether a fire or light is filled from the chests rather than by hand (see UpdateAutoFill) - Torch
		/// Chores is installed and on, it's within the village, and one of the chests holds its fuel
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>True when it is</returns>
		private bool FilledFromChests(Fireplace fire)
		{
			if (village == null || !TorchChores.On() || !Burns(fire, out string fuel))
			{
				return(false);
			}
			return(InVillage(fire.transform.position) && ChestWithCraft(fuel) != null);
		}

		/// <summary>
		/// Fills a fire or light with as much of its fuel as fits in whole pieces from the chests, the nearest to it
		/// first, and taking from the next when one runs out - the fuel going in through the game that runs it, as when a
		/// player adds it by hand (see AddAutoFuel) - and switches a light that was put out back on (see
		/// VillageLighting.SwitchOn)
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="effects">Whether the sound and flare of fuel going in play</param>
		private void AutoFill(Fireplace fire, List<Container> chests, bool effects)
		{
			if (!Burns(fire, out string fuel))
			{
				return;
			}
			ZDO zdo = fire.m_nview.GetZDO();
			// Fuel sent to one no game runs would go to no one
			int space = TorchChores.Space(zdo.GetFloat(ZDOVars.s_fuel), fire.m_maxFuel);
			if (space <= 0 || !zdo.HasOwner())
			{
				return;
			}
			List<Container> stocked = fuelChests;
			stocked.Clear();
			foreach (Container chest in chests)
			{
				if (chest != null && StoredFuel(chest, fuel) > 0)
				{
					stocked.Add(chest);
				}
			}
			fuelChestsFor = fire.transform.position;
			stocked.Sort(NearerFuelChest);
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
				AddAutoFuel(fire, added, effects);
				TestLog.Count("Work done", "fuel filled from the chests", added);
				if (VillageLighting.SwitchOn(fire))
				{
					TestLog.Count("Work done", "lights switched back on");
				}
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
		/// Adds fuel to a fire or light the way Torch Chores does - all in one RPC_AddFuelAmount, which plays the sound and
		/// flare of fuel going in, or with them turned off on a fire this game runs, straight into it the way
		/// Fireplace.RPC_AddFuelAmount adds it
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="amount">The pieces of fuel</param>
		/// <param name="effects">Whether the sound and flare of fuel going in play</param>
		private static void AddAutoFuel(Fireplace fire, int amount, bool effects)
		{
			ZNetView view = fire.m_nview;
			if (effects || !view.IsOwner())
			{
				view.InvokeRPC("RPC_AddFuelAmount", (float)amount);
				return;
			}
			ZDO zdo = view.GetZDO();
			zdo.Set(ZDOVars.s_fuel, Mathf.Clamp(zdo.GetFloat(ZDOVars.s_fuel) + amount, 0f, fire.m_maxFuel));
			fire.UpdateState();
		}
	}
}
