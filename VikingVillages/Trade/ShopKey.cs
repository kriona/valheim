using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Opening a city's Merchant's shop with TradeKey while looking at them, as the use key does (see
	/// TraderWindow.AskShop)
	/// </summary>
	internal static class ShopKey
	{
		/// <summary>
		/// The key that opens the shop - the game's emote key too, which it takes over while the player looks at a
		/// Merchant they can trade with (see KeyClaims)
		/// </summary>
		public const KeyCode TradeKey = KeyCode.T;

		/// <summary>
		/// Finds the Merchant the player looks at when they can trade with them (see VillageLife.CanTradeWith)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>Their life, or null when they look at none</returns>
		private static VillageLife Hovered(Player player)
		{
			Character hovered = ((player != null) ? player.GetHoverCreature() : null);
			VillageLife life = ((hovered != null) ? hovered.GetComponent<VillageLife>() : null);
			return((life != null && life.CanTradeWith(player)) ? life : null);
		}

		/// <summary>
		/// Checks whether TradeKey was pressed this frame to open the shop of the Merchant the local player looks at, so
		/// the game leaves the press alone (see KeyClaims)
		/// </summary>
		/// <returns>True when it was</returns>
		public static bool TakesKey()
		{
			Player player = Player.m_localPlayer;
			return(player != null && KeyClaims.Down(TradeKey) && Hovered(player) != null);
		}

		/// <summary>
		/// Asks the Merchant the player looks at to open their shop when TradeKey is pressed - call it from the plugin's
		/// Update
		/// </summary>
		public static void UpdateKey()
		{
			Player player = Player.m_localPlayer;
			if (player == null || !KeyClaims.Down(TradeKey) || !player.TakeInput() || InventoryGui.IsVisible())
			{
				return;
			}
			VillageLife life = Hovered(player);
			if (life != null)
			{
				TraderWindow.AskShop(life);
			}
		}
	}
}
