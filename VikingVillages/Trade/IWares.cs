using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A wandering trader whose wares a player opens (see TraderWindow) and the village's vikings trade with (see
	/// VillageLife.FindMerchantTradeWork) - a viking of a merchant's party (see VillageLife), or one of the game's Dvergr
	/// (see EnvoyLife). The wares are kept on its ZDO (see Merchant.StockKey), changed on its owner
	/// </summary>
	internal interface IWares
	{
		/// <summary>
		/// Gets the trader's body
		/// </summary>
		/// <returns>The body</returns>
		Character WaresBody();

		/// <summary>
		/// Gets the trader's network view, its wares on its ZDO
		/// </summary>
		/// <returns>The view</returns>
		ZNetView WaresView();

		/// <summary>
		/// Checks whether the trader trades now - come to the village's middle, its time to leave not come, the other of
		/// its party alive and no danger near
		/// </summary>
		/// <returns>True when it does</returns>
		bool TradesNow();

		/// <summary>
		/// Checks whether the trader is in danger, so it won't trade
		/// </summary>
		/// <returns>True when it is</returns>
		bool InDanger();

		/// <summary>
		/// Tells the trader's owner the local player has its wares open, so it holds still facing them
		/// </summary>
		void Browse();

		/// <summary>
		/// Has the trader, on its owner, pick again what it does when it's only standing at its spot, so it goes over to
		/// a city's Merchant calling it at once, or back to its spot once the call has ended (see CityTraderCall)
		/// </summary>
		void Called();

		/// <summary>
		/// Asks the trader's owner to change its stock - taking a set out for a buy, which it answers (see
		/// TraderWindow.Traded), or putting one in for a sale
		/// </summary>
		/// <param name="request">The buy's number, for its answer, or 0 for a sale</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="change">How many it gains, or loses when below zero</param>
		void AskTrade(int request, string prefab, int change);
	}

	/// <summary>
	/// Finds the wandering traders, vikings and Dvergr alike (see IWares)
	/// </summary>
	internal static class Wares
	{
		/// <summary>
		/// Finds the wandering trader a character is, when it's one
		/// </summary>
		/// <param name="character">The character, or null</param>
		/// <returns>The trader, or null when it's none</returns>
		public static IWares Of(Character character)
		{
			if (character == null || !Merchant.IsMerchant(character))
			{
				return(null);
			}
			VillageLife life = character.GetComponent<VillageLife>();
			if (life != null)
			{
				return(life);
			}
			EnvoyLife dvergr = character.GetComponent<EnvoyLife>();
			return((dvergr != null) ? dvergr : null);
		}

		/// <summary>
		/// Finds the wandering traders loaded here that are trading in a village now (see IWares.TradesNow)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The traders</returns>
		public static List<IWares> TradingIn(Village village)
		{
			List<IWares> trading = new List<IWares>();
			foreach (Character character in Character.GetAllCharacters())
			{
				IWares wares = Of(character);
				if (wares != null && !character.IsDead() && Village.ForFarm(Traveler.HostOf(character.m_nview.GetZDO())) == village && wares.TradesNow())
				{
					trading.Add(wares);
				}
			}
			return(trading);
		}

		/// <summary>
		/// Checks whether a trader is still there to trade with - not destroyed as it unloaded
		/// </summary>
		/// <param name="wares">The trader, or null</param>
		/// <returns>True when it is</returns>
		public static bool Here(IWares wares)
		{
			return(wares is MonoBehaviour behaviour && behaviour != null);
		}
	}
}
