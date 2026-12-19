using System.Collections.Generic;
using System.Globalization;
using TorchChores.Config;
using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// Marks chests as fuel chests in their ZDOs, so the mark stays with the chest in the world and every player with
	/// the mod fills lights from it
	/// </summary>
	internal static class FuelChest
	{
		/// <summary>
		/// The ZDO key set to true on a fuel chest
		/// </summary>
		private static readonly int DataKey = "kriona.TorchChores.FuelChest".GetStableHashCode();

		/// <summary>
		/// Every chest that has been loaded, added as each one wakes - destroyed chests are left for Refuel to prune
		/// </summary>
		public static readonly HashSet<Container> Loaded = new HashSet<Container>();

		/// <summary>
		/// Whether a container is a chest that can be made a fuel chest - a built piece of its own, rather than a
		/// cart's or ship's storage or a tombstone
		/// </summary>
		/// <param name="container">The container to check</param>
		/// <returns>True for a built chest with a ZDO</returns>
		public static bool CanBeFuelChest(Container container)
		{
			return(container != null && container.m_piece != null && container.m_wagon == null && container.m_rootObjectOverride == null && container.m_nview != null && container.m_nview.IsValid());
		}

		/// <summary>
		/// Whether a chest has been made a fuel chest
		/// </summary>
		/// <param name="container">The chest to check</param>
		/// <returns>True when the chest is a fuel chest</returns>
		public static bool IsFuelChest(Container container)
		{
			return(CanBeFuelChest(container) && container.m_nview.GetZDO().GetBool(DataKey));
		}

		/// <summary>
		/// The chest the player is looking at, when it can be made a fuel chest
		/// </summary>
		/// <param name="player">The player looking around</param>
		/// <returns>The chest, or null when the player isn't looking at one</returns>
		public static Container GetHovered(Player player)
		{
			GameObject hover = player.GetHoverObject();
			if (hover == null)
			{
				return(null);
			}
			Container container = hover.GetComponentInParent<Container>();
			return(CanBeFuelChest(container) ? container : null);
		}

		/// <summary>
		/// Whether a player may take from a chest under the game's rules for opening it - the ward it stands in, if it
		/// checks one, and its privacy setting
		/// </summary>
		/// <param name="container">The chest to check</param>
		/// <param name="playerID">The player's ID</param>
		/// <param name="flash">Whether a ward that keeps the player out flashes</param>
		/// <returns>True when the player could open the chest</returns>
		public static bool HasAccess(Container container, long playerID, bool flash)
		{
			if (container.m_checkGuardStone && !PrivateArea.CheckAccess(container.transform.position, 0f, flash))
			{
				return(false);
			}
			return(container.CheckAccess(playerID));
		}

		/// <summary>
		/// Makes a chest a fuel chest or stops it being one, when the player could open it - straight away when the
		/// local player owns it, or once its owner has handed it over
		/// </summary>
		/// <param name="container">The chest to change</param>
		/// <param name="player">The local player, told when the chest can't be opened</param>
		public static void Toggle(Container container, Player player)
		{
			if (!HasAccess(container, Game.instance.GetPlayerProfile().GetPlayerID(), true))
			{
				player.Message(MessageHud.MessageType.Center, "$msg_cantopen");
				return;
			}
			if (container.m_nview.IsOwner())
			{
				ApplyToggle(container, player);
				return;
			}
			ChestHandoff.Ask(container, true);
		}

		/// <summary>
		/// Makes a chest the local player owns a fuel chest or stops it being one
		/// </summary>
		/// <param name="container">The chest to change</param>
		/// <param name="player">The local player, told which way the chest went</param>
		public static void ApplyToggle(Container container, Player player)
		{
			bool fuelChest = !IsFuelChest(container);
			container.m_nview.GetZDO().Set(DataKey, fuelChest);
			player.Message(MessageHud.MessageType.Center, (fuelChest ? "Fuel chest - " + RangeText() : "No longer a fuel chest"));
		}

		/// <summary>
		/// Builds the hover lines for a chest - whether it's a fuel chest, the key that changes it, formatted like the
		/// game's own key hints, and for a fuel chest the fuel its fires burn in a game day (see FuelUse)
		/// </summary>
		/// <param name="container">The chest being hovered</param>
		/// <returns>The lines, each starting with a line break</returns>
		public static string HoverLines(Container container)
		{
			bool fuelChest = IsFuelChest(container);
			string lines = (fuelChest ? "\nFuel chest - " + RangeText() : "");
			if (FuelConfig.FuelChestMainKey != KeyCode.None)
			{
				lines += "\n[<color=yellow><b>" + ConfigText.FormatKey(FuelConfig.FuelChestMainKey, FuelConfig.FuelChestModifiers) + "</b></color>] " + (fuelChest ? "Stop using as fuel chest" : "Use as fuel chest");
			}
			if (fuelChest)
			{
				lines += FuelUse.DailyLine(container);
			}
			return(lines);
		}

		/// <summary>
		/// Says how far a fuel chest reaches
		/// </summary>
		/// <returns>The text, e.g. "fills lights within 30 m", or "fills lights nearby" when it has no range</returns>
		private static string RangeText()
		{
			if (FuelConfig.Range <= 0f)
			{
				return("fills lights nearby");
			}
			return("fills lights within " + FuelConfig.Range.ToString("0.#", CultureInfo.InvariantCulture) + " m");
		}
	}
}
