using System.Collections.Generic;
using TorchChores.Config;
using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// Fills the loaded fires and ovens near fuel chests from the chests on each interval - torches, sconces, braziers,
	/// campfires, hearths, stone ovens and anything else that burns fuel, as the fire lines of the config file allow
	/// </summary>
	/// <remarks>
	/// So that no fuel is ever lost or doubled in multiplayer, fuel is only taken from a chest the local player owns,
	/// asking for the chest through ChestHandoff otherwise, and a fire is claimed through FireClaims before it's filled,
	/// so only one player fills it at a time. The fuel is handed to the fire's owner the way the game adds fuel for any
	/// player (see Burners.AddFuel). What a fire takes is measured from the local copy of its fuel, which only lags
	/// behind by what has burned since, so it never takes more than fits
	/// </remarks>
	internal static class Refuel
	{
		/// <summary>
		/// Every fire and oven that has been loaded, each a Fireplace or CookingStation, added as each one wakes -
		/// destroyed ones are pruned before each round
		/// </summary>
		public static readonly HashSet<MonoBehaviour> Fires = new HashSet<MonoBehaviour>();

		/// <summary>
		/// The fuel chests the local player may take from, and those in range of one fire sorted nearest first, kept
		/// between rounds to save allocating them
		/// </summary>
		private static readonly List<Container> chests = new List<Container>();
		private static readonly List<Container> inRange = new List<Container>();

		/// <summary>
		/// When the next round runs, as a Time.time value
		/// </summary>
		private static float nextRound;

		/// <summary>
		/// Runs the next round straight away, for when a chest has just been handed over
		/// </summary>
		public static void RunSoon()
		{
			nextRound = 0f;
		}

		/// <summary>
		/// Runs a round of filling once the interval has passed since the last one
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextRound)
			{
				return;
			}
			nextRound = Time.time + FuelConfig.Interval;
			if (!CollectChests())
			{
				return;
			}
			Fires.RemoveWhere(fire => fire == null);
			bool alone = FireClaims.IsAlone();
			foreach (MonoBehaviour fire in Fires)
			{
				if (!NeedsFuel(fire) || FireClaims.IsClaimed(Burners.View(fire).GetZDO().m_uid) || !FindChests(fire))
				{
					continue;
				}
				if (!HasOwnedChest())
				{
					// A chest owned elsewhere is checked against the copy last sent here, which is only used to decide
					// whether to ask for it
					ChestHandoff.Ask(inRange[0], false);
					continue;
				}
				if (alone)
				{
					Fill(fire);
				}
				else
				{
					FireClaims.Send(fire);
				}
			}
		}

		/// <summary>
		/// Fills a fire or oven whose claim has settled
		/// </summary>
		/// <param name="fire">The Fireplace or CookingStation to fill</param>
		public static void FillNow(MonoBehaviour fire)
		{
			if (CollectChests() && NeedsFuel(fire) && FindChests(fire))
			{
				Fill(fire);
			}
		}

		/// <summary>
		/// Lists the loaded fuel chests the local player may take from
		/// </summary>
		/// <returns>Whether there's at least one</returns>
		private static bool CollectChests()
		{
			chests.Clear();
			if (Player.m_localPlayer == null || Game.instance == null || ZNet.instance == null)
			{
				return(false);
			}
			long playerID = Game.instance.GetPlayerProfile().GetPlayerID();
			FuelChest.Loaded.RemoveWhere(chest => chest == null);
			foreach (Container chest in FuelChest.Loaded)
			{
				if (FuelChest.IsFuelChest(chest) && FuelChest.HasAccess(chest, playerID, false))
				{
					chests.Add(chest);
				}
			}
			return(chests.Count > 0);
		}

		/// <summary>
		/// Whether a fire or oven takes fuel, is filled under the config file and has room for a whole piece, and has an
		/// owner to add the fuel - fuel sent to one with none would go to no one
		/// </summary>
		/// <param name="fire">The Fireplace or CookingStation to check</param>
		/// <returns>True when it can be filled</returns>
		private static bool NeedsFuel(MonoBehaviour fire)
		{
			ZNetView nview = Burners.View(fire);
			if (!Burners.TakesFuel(fire) || nview == null || !nview.IsValid())
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			return(zdo.HasOwner() && FuelConfig.ShouldFill(zdo.GetPrefab()) && FuelMath.Space(zdo.GetFloat(ZDOVars.s_fuel), Burners.MaxFuel(fire)) > 0);
		}

		/// <summary>
		/// Lists the fuel chests in range of a fire or oven that hold its fuel, nearest first
		/// </summary>
		/// <param name="fire">The Fireplace or CookingStation</param>
		/// <returns>Whether there's at least one</returns>
		private static bool FindChests(MonoBehaviour fire)
		{
			inRange.Clear();
			Vector3 position = fire.transform.position;
			float range = FuelConfig.Range;
			float rangeSquared = ((range > 0f) ? range * range : float.PositiveInfinity);
			string fuelName = Burners.Fuel(fire).m_shared.m_name;
			foreach (Container chest in chests)
			{
				if ((chest.transform.position - position).sqrMagnitude <= rangeSquared && chest.GetInventory().CountItems(fuelName) > 0)
				{
					inRange.Add(chest);
				}
			}
			inRange.Sort((a, b) => (a.transform.position - position).sqrMagnitude.CompareTo((b.transform.position - position).sqrMagnitude));
			return(inRange.Count > 0);
		}

		/// <summary>
		/// Whether the local player owns one of the chests FindChests listed
		/// </summary>
		/// <returns>True when fuel can be taken from one here</returns>
		private static bool HasOwnedChest()
		{
			foreach (Container chest in inRange)
			{
				if (chest.m_nview.IsOwner())
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Fills a fire or oven from the chests FindChests listed that the local player owns, nearest first, taking from
		/// the next chest when the nearest runs out
		/// </summary>
		/// <param name="fire">The Fireplace or CookingStation to fill</param>
		private static void Fill(MonoBehaviour fire)
		{
			ZNetView nview = Burners.View(fire);
			int space = FuelMath.Space(nview.GetZDO().GetFloat(ZDOVars.s_fuel), Burners.MaxFuel(fire));
			string fuelName = Burners.Fuel(fire).m_shared.m_name;
			int added = 0;
			foreach (Container chest in inRange)
			{
				if (!ChestHandoff.IsOwned(chest))
				{
					continue;
				}
				Inventory inventory = chest.GetInventory();
				int take = Mathf.Min(space - added, inventory.CountItems(fuelName));
				if (take <= 0)
				{
					continue;
				}
				inventory.RemoveItem(fuelName, take);
				added += take;
				if (added >= space)
				{
					break;
				}
			}
			if (added > 0)
			{
				Burners.AddFuel(fire, added, FuelConfig.FillEffects);
				if (FuelConfig.FillMessages)
				{
					ShowMessage(fire, added);
				}
				if (!HasFuelLeft(fuelName))
				{
					ShowOutOfFuel(fire);
				}
			}
		}

		/// <summary>
		/// Whether any of the chests FindChests listed still holds a fuel - those are every fuel chest in range of the
		/// fire that had it, so once all of them are empty the fire's fuel is out
		/// </summary>
		/// <param name="fuelName">The fuel's item name</param>
		/// <returns>True while one still holds some</returns>
		private static bool HasFuelLeft(string fuelName)
		{
			foreach (Container chest in inRange)
			{
				if (chest != null && chest.GetInventory().CountItems(fuelName) > 0)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Warns the local player in the middle of the screen that the fuel chests in range of a fire or oven have run
		/// out of its fuel
		/// </summary>
		/// <remarks>
		/// It shows only for the fill that took the last piece - the fires after it find no chest with the fuel and
		/// aren't filled, so the warning isn't repeated until a chest has the fuel again and runs out once more
		/// </remarks>
		/// <param name="fire">The Fireplace or CookingStation filled</param>
		private static void ShowOutOfFuel(MonoBehaviour fire)
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			player.Message(MessageHud.MessageType.Center, "Fuel chests are out of " + Burners.Fuel(fire).m_shared.m_name);
		}

		/// <summary>
		/// Shows the local player a message in the top left naming the fire or oven filled and the fuel it took, with
		/// the fuel's icon - the game joins it with the one before when that named the same fire and fuel
		/// </summary>
		/// <param name="fire">The Fireplace or CookingStation filled</param>
		/// <param name="amount">Pieces of fuel added</param>
		private static void ShowMessage(MonoBehaviour fire, int amount)
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			ItemDrop.ItemData fuel = Burners.Fuel(fire);
			player.Message(MessageHud.MessageType.TopLeft, "Filled " + Burners.Name(fire) + " with " + fuel.m_shared.m_name, amount, fuel.GetIcon());
		}
	}
}
