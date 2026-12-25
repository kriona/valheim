using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts a city's work orders (see CityWorkOrders) in words, for a Viking's debug hover text and the vv_cityorders
	/// console command (see CityOrdersCommand)
	/// </summary>
	internal static class CityOrderText
	{
		/// <summary>
		/// Describes what an order asks for - without how many for one with no amount
		/// </summary>
		/// <param name="order">The order</param>
		/// <param name="itemName">Names an item by its prefab name (see NameOf)</param>
		/// <returns>Like "Make 12 Onion Soup" or "Plant 30 spots"</returns>
		internal static string Work(CityWorkOrders.Order order, Func<string, string> itemName)
		{
			string amount = ((order.Amount > 0) ? order.Amount + " " : "");
			if (order.Kind == CityWorkOrders.Kind.Farm)
			{
				return("Plant " + ((order.Amount > 0) ? amount + ((order.Amount == 1) ? "spot" : "spots") : "the fields"));
			}
			return(order.Kind + " " + amount + itemName(order.Item));
		}

		/// <summary>
		/// Describes the orders a Viking works on for its debug hover text, each with how much the city's order asks for
		/// now - or without how much once the order has closed, as when the Viking's own run took what it counted
		/// </summary>
		/// <param name="working">The orders the Viking works on, of which only the kind and item are read</param>
		/// <param name="open">The city's open orders</param>
		/// <param name="itemName">Names an item by its prefab name (see NameOf)</param>
		/// <returns>Like "Order: Make 12 Onion Soup", or "" when it works on none</returns>
		internal static string Working(List<CityWorkOrders.Order> working, List<CityWorkOrders.Order> open, Func<string, string> itemName)
		{
			List<string> parts = new List<string>();
			foreach (CityWorkOrders.Order order in working)
			{
				string part = Work(CityWorkOrders.Find(open, order.Kind, order.Item) ?? new CityWorkOrders.Order { Kind = order.Kind, Item = order.Item }, itemName);
				if (!parts.Contains(part))
				{
					parts.Add(part);
				}
			}
			return((parts.Count > 0) ? "Order: " + string.Join(", ", parts) : "");
		}

		/// <summary>
		/// Describes an open order for the list of a city's orders (see CityOrdersCommand)
		/// </summary>
		/// <param name="order">The order</param>
		/// <param name="holder">The name of the Viking holding its claim, or null when no one does</param>
		/// <param name="itemName">Names an item by its prefab name (see NameOf)</param>
		/// <returns>Like "Deliver 6 Bread - Baker, urgent, claimed by Jane"</returns>
		internal static string Listed(CityWorkOrders.Order order, string holder, Func<string, string> itemName)
		{
			return(Work(order, itemName) + " - " + CityProfessions.Name(order.Profession) + (order.Urgent ? ", urgent" : "") + ((holder != null) ? ", claimed by " + holder : ""));
		}

		/// <summary>
		/// Describes how old a city's ledger is and whose game counts it - saying when it's too old for the city's Vikings
		/// to go by (see CityLedger.StaleAfter)
		/// </summary>
		/// <param name="seconds">How long ago it was counted, in seconds</param>
		/// <param name="runHere">Whether this game runs the city</param>
		/// <returns>Like "Counted 12 seconds ago, run by your game"</returns>
		internal static string Counted(float seconds, bool runHere)
		{
			int age = Math.Max(0, (int)Math.Round(seconds));
			return("Counted " + age + ((age == 1) ? " second" : " seconds") + " ago, run by " + (runHere ? "your game" : "another game") + ((seconds > CityLedger.StaleAfter) ? " - too old for its Vikings to go by" : ""));
		}

		/// <summary>
		/// Says that a city's orders can't be listed, as this game knows no count of it
		/// </summary>
		/// <param name="runHere">Whether this game runs the city</param>
		/// <returns>The line</returns>
		internal static string NotCounted(bool runHere)
		{
			return(runHere ? "Your game hasn't counted it yet, so it has no orders to list" : "Another game runs it and hasn't shared a count of it, so its orders can't be listed here");
		}

		/// <summary>
		/// Names a viking by its ZDO's ID
		/// </summary>
		/// <param name="id">The ID</param>
		/// <returns>Its name, or "a Viking not known here" when this game doesn't have its ZDO</returns>
		internal static string NameOfViking(ZDOID id)
		{
			ZDO zdo = ZDOMan.instance.GetZDO(id);
			return((zdo != null) ? TestLog.Name(zdo) : "a Viking not known here");
		}

		/// <summary>
		/// Names an item as players see it
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>Its name, or the prefab name when the item can't be found</returns>
		internal static string NameOf(string prefab)
		{
			GameObject item = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			return((drop != null) ? TestLog.ItemName(drop.m_itemData) : prefab);
		}
	}
}
