using System.Collections.Generic;
using TorchChores.Config;
using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// Fills the loaded fires near fuel chests from the chests on each interval - torches, sconces, braziers,
	/// campfires, hearths and anything else that burns fuel, as the fire lines of the config file allow - and shield
	/// generators, ballistas and hot tubs while their settings are on. What's said of a fire here goes for those too
	/// (see FuelTarget for where they differ)
	/// </summary>
	/// <remarks>
	/// So that no fuel is ever lost or doubled in multiplayer, fuel is only taken from a chest the local player owns,
	/// asking for the chest through ChestHandoff otherwise, and a fire is claimed through FireClaims before it's filled,
	/// so only one player fills it at a time. The fuel is handed to the fire's owner through the game's own RPCs, or
	/// added here when the local player owns the fire (see FuelTarget.AddFuel). What a fire
	/// takes is measured from the local copy of its fuel, which only lags behind by what has burned since, so it never
	/// takes more than fits
	/// </remarks>
	internal static class Refuel
	{
		/// <summary>
		/// Every fire that has been loaded, added as each one wakes - destroyed fires are pruned before each round
		/// </summary>
		public static readonly HashSet<Fireplace> Fires = new HashSet<Fireplace>();

		/// <summary>
		/// Everything loaded that fuel chests can fill, the fires among them, added as each one loads - destroyed ones are
		/// pruned before each round
		/// </summary>
		public static readonly List<FuelTarget> Targets = new List<FuelTarget>();

		/// <summary>
		/// The fuel chests the local player may take from, those in range of one fire sorted nearest first, and the fuels
		/// one fire takes, kept between rounds to save allocating them
		/// </summary>
		private static readonly List<Container> chests = new List<Container>();
		private static readonly List<Container> inRange = new List<Container>();
		private static readonly List<ItemDrop> fuels = new List<ItemDrop>();

		/// <summary>
		/// When the next round runs, as a Time.time value
		/// </summary>
		private static float nextRound;

		/// <summary>
		/// Whether a fire burns fuel that can be added to it
		/// </summary>
		/// <param name="fire">The fire to check</param>
		/// <returns>True for a fire that takes fuel</returns>
		public static bool TakesFuel(Fireplace fire)
		{
			return(fire.m_canRefill && !fire.m_infiniteFuel && fire.m_fuelItem != null);
		}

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
			Targets.RemoveAll(target => target.Source == null);
			bool alone = FireClaims.IsAlone();
			foreach (FuelTarget target in Targets)
			{
				TryFill(target, alone);
			}
		}

		/// <summary>
		/// Fills a fire that needs fuel a chest in range has, claiming it first when others are in the world, or asks for
		/// the nearest chest when the local player owns none of them
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="alone">Whether the local game is the only one in the world</param>
		private static void TryFill(FuelTarget fire, bool alone)
		{
			if (!NeedsFuel(fire) || FireClaims.IsClaimed(fire.View.GetZDO().m_uid) || !FindChests(fire, out ItemDrop fuel))
			{
				return;
			}
			if (!HasOwnedChest())
			{
				// A chest owned elsewhere is checked against the copy last sent here, which is only used to decide
				// whether to ask for it
				ChestHandoff.Ask(inRange[0], false);
				return;
			}
			if (alone)
			{
				Fill(fire, fuel);
			}
			else
			{
				FireClaims.Send(fire);
			}
		}

		/// <summary>
		/// Fills a fire whose claim has settled
		/// </summary>
		/// <param name="fire">The fire to fill</param>
		public static void FillNow(FuelTarget fire)
		{
			if (CollectChests() && NeedsFuel(fire) && FindChests(fire, out ItemDrop fuel))
			{
				Fill(fire, fuel);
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
		/// Whether a fire takes fuel, is filled under the config file and has room for a whole piece, and has an owner
		/// to add the fuel - fuel sent to a fire with none would go to no one
		/// </summary>
		/// <param name="fire">The fire to check</param>
		/// <returns>True when the fire can be filled</returns>
		private static bool NeedsFuel(FuelTarget fire)
		{
			return(fire.View != null && fire.View.IsValid() && fire.View.GetZDO().HasOwner() && fire.IsFilled() && fire.Space() > 0);
		}

		/// <summary>
		/// Finds the first of a fire's fuels that a fuel chest in range of it holds, and lists the chests holding it,
		/// nearest first
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="fuel">Set to the fuel, or null when no chest in range holds any</param>
		/// <returns>Whether there's at least one chest</returns>
		private static bool FindChests(FuelTarget fire, out ItemDrop fuel)
		{
			fuels.Clear();
			fire.AddFuels(fuels);
			foreach (ItemDrop found in fuels)
			{
				if (found != null && FindChests(fire.Source.transform.position, found.m_itemData.m_shared.m_name))
				{
					fuel = found;
					return(true);
				}
			}
			fuel = null;
			return(false);
		}

		/// <summary>
		/// Lists the fuel chests in range of a position that hold a fuel, nearest first
		/// </summary>
		/// <param name="position">The position</param>
		/// <param name="fuelName">The fuel's item name</param>
		/// <returns>Whether there's at least one</returns>
		private static bool FindChests(Vector3 position, string fuelName)
		{
			inRange.Clear();
			float range = FuelConfig.Range;
			float rangeSquared = ((range > 0f) ? range * range : float.PositiveInfinity);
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
		/// Fills a fire from the chests FindChests listed that the local player owns, nearest first, taking from the
		/// next chest when the nearest runs out
		/// </summary>
		/// <param name="fire">The fire to fill</param>
		/// <param name="fuel">The fuel FindChests found</param>
		private static void Fill(FuelTarget fire, ItemDrop fuel)
		{
			int space = fire.Space();
			string fuelName = fuel.m_itemData.m_shared.m_name;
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
				fire.AddFuel(fuel, added);
				if (FuelConfig.FillMessages)
				{
					ShowMessage(fire, fuel.m_itemData, added);
				}
				// One that takes several fuels is only out once no chest in range holds any it can take
				if (!FindChests(fire, out ItemDrop _))
				{
					ShowOutOfFuel(fuel.m_itemData);
				}
			}
		}

		/// <summary>
		/// Warns the local player in the middle of the screen that the fuel chests in range of a fire have run out of
		/// its fuel
		/// </summary>
		/// <remarks>
		/// It shows only for the fill that took the last piece - the fires after it find no chest with the fuel and
		/// aren't filled, so the warning isn't repeated until a chest has the fuel again and runs out once more
		/// </remarks>
		/// <param name="fuel">The fuel the fire took the last of</param>
		private static void ShowOutOfFuel(ItemDrop.ItemData fuel)
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			player.Message(MessageHud.MessageType.Center, "Fuel chests are out of " + fuel.m_shared.m_name);
		}

		/// <summary>
		/// Shows the local player a message in the top left naming the fire filled and the fuel it took, with the
		/// fuel's icon - the game joins it with the one before when that named the same fire and fuel
		/// </summary>
		/// <param name="fire">The fire filled</param>
		/// <param name="fuel">The fuel it took</param>
		/// <param name="amount">Pieces of fuel added</param>
		private static void ShowMessage(FuelTarget fire, ItemDrop.ItemData fuel, int amount)
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			player.Message(MessageHud.MessageType.TopLeft, "Filled " + fire.Name() + " with " + fuel.m_shared.m_name, amount, fuel.GetIcon());
		}
	}
}
