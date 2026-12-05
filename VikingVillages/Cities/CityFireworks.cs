using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The fireworks a city sets off at its celebrations - bought from Hildir by its Merchant and an Adventurer while it
	/// prepares, half of them in the city's own color and the rest in any, white or of a color, which she sells ready made
	/// for 10 coins more than the white, and kept in the Merchant's shop until they're needed (see CITIES.md's Events)
	/// </summary>
	internal static class CityFireworks
	{
		/// <summary>
		/// The start of every firework's prefab name, and the colors that end them
		/// </summary>
		private const string Prefix = "FireworksRocket_";
		internal const string White = "White";
		internal static readonly string[] Colors = { White, "Red", "Blue", "Green", "Yellow", "Purple", "Cyan" };

		/// <summary>
		/// What a white firework costs from Hildir, and one of a color
		/// </summary>
		internal const int WhitePrice = 50;
		internal const int ColorPrice = 60;

		/// <summary>
		/// Gets a firework's prefab name
		/// </summary>
		/// <param name="color">Its color, one of Colors</param>
		/// <returns>The prefab name</returns>
		internal static string PrefabOf(string color)
		{
			return(Prefix + color);
		}

		/// <summary>
		/// Checks whether an item is a firework
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsFirework(string prefab)
		{
			return(prefab != null && prefab.StartsWith(Prefix, System.StringComparison.Ordinal));
		}

		/// <summary>
		/// Gets what a firework costs from Hildir
		/// </summary>
		/// <param name="prefab">Its prefab name</param>
		/// <returns>The coins</returns>
		internal static int PriceOf(string prefab)
		{
			return((prefab == PrefabOf(White)) ? WhitePrice : ColorPrice);
		}

		/// <summary>
		/// Gets the color of firework that matches a city's color scheme
		/// </summary>
		/// <param name="scheme">The scheme's name (see CityColors.Schemes)</param>
		/// <returns>The color, one of Colors - yellow for an orange city, which has no firework of its own</returns>
		internal static string ColorFor(string scheme)
		{
			switch (scheme)
			{
				case "red":
					return("Red");
				case "blue":
					return("Blue");
				case "green":
					return("Green");
				case "purple":
					return("Purple");
				default:
					return("Yellow");
			}
		}

		/// <summary>
		/// Picks the colors of the fireworks a city buys - each in the city's color half the time, and otherwise any
		/// color, white among them - in the order of Colors
		/// </summary>
		/// <param name="count">How many it buys</param>
		/// <param name="cityColor">The city's color, one of Colors</param>
		/// <param name="pick">Picks a number from 0 up to the number given</param>
		/// <returns>Each firework's prefab name and how many, none left out at 0</returns>
		internal static List<KeyValuePair<string, int>> Basket(int count, string cityColor, System.Func<int, int> pick)
		{
			int[] counts = new int[Colors.Length];
			for (int i = 0; i < count; i++)
			{
				string color = ((pick(2) == 0) ? cityColor : Colors[pick(Colors.Length)]);
				counts[System.Array.IndexOf(Colors, color)]++;
			}
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>>();
			for (int i = 0; i < Colors.Length; i++)
			{
				if (counts[i] > 0)
				{
					basket.Add(new KeyValuePair<string, int>(PrefabOf(Colors[i]), counts[i]));
				}
			}
			return(basket);
		}

		/// <summary>
		/// Works out what a basket of fireworks costs from Hildir
		/// </summary>
		/// <param name="basket">Each firework's prefab name and how many</param>
		/// <returns>The coins</returns>
		internal static int Cost(List<KeyValuePair<string, int>> basket)
		{
			int cost = 0;
			foreach (KeyValuePair<string, int> entry in basket)
			{
				cost += entry.Value * PriceOf(entry.Key);
			}
			return(cost);
		}

		/// <summary>
		/// Counts the fireworks in a city's chests
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>How many</returns>
		internal static int Held(Village village)
		{
			int held = 0;
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && IsFirework(item.m_dropPrefab.name))
					{
						held += item.m_stack;
					}
				}
			}
			return(held);
		}

		/// <summary>
		/// Works out how many fireworks a city preparing to celebrate still has to buy - its show's, less those in its
		/// chests - or none while it isn't preparing
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>How many</returns>
		internal static int Short(Village village)
		{
			if (!CityCelebration.Preparing(village))
			{
				return(0);
			}
			return(Mathf.Max(0, village.Zdo.GetInt(CityCelebration.FireworksKey, 0) - Held(village)));
		}

		/// <summary>
		/// Picks the fireworks a city still has to buy, in its color half the time (see Basket)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Each firework's prefab name and how many, or none when it has them all</returns>
		internal static List<KeyValuePair<string, int>> BasketFor(Village village)
		{
			return(Basket(Short(village), ColorFor(CityColors.Of(village.Zdo).Name), (int count) => Random.Range(0, count)));
		}
	}
}
