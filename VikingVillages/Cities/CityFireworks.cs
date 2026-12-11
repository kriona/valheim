using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The fireworks a city sets off at its celebrations - bought from Hildir by its Merchant and an Adventurer while it
	/// prepares, half of them in the city's own color and the rest in any, white or of a color, which she sells ready made
	/// for 10 coins more than the white, and kept in the Merchant's shop until they're needed (see CITIES.md's Events). Its
	/// show ends with a finale of FinaleColored fireworks in its color and a thunderstone or surtling core, which a fire
	/// sets off as a firework too - a surtling core of its own half the time when it has one, and otherwise a thunderstone
	/// bought from Haldor on the same trip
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
		/// What a white firework costs from Hildir, one of a color, and a thunderstone from Haldor
		/// </summary>
		internal const int WhitePrice = 50;
		internal const int ColorPrice = 60;
		internal const int ThunderstonePrice = 50;

		/// <summary>
		/// The two things besides fireworks a fire sets off as one (Fireplace.m_fireworkItemList), either of which ends a
		/// city's show
		/// </summary>
		internal const string Thunderstone = "Thunderstone";
		internal const string SurtlingCore = "SurtlingCore";

		/// <summary>
		/// How many fireworks in the city's color its show's finale sets off with its thunderstone or surtling core
		/// </summary>
		internal const int FinaleColored = 2;

		/// <summary>
		/// On a city's generator, what its show's finale sets off besides its fireworks - Thunderstone or SurtlingCore
		/// </summary>
		public static readonly int FinaleKey = "kriona.VikingVillages.cityFinale".GetStableHashCode();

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
		/// Checks whether an item is one a city buys for its show - a firework, or the thunderstone for its finale
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsBoughtForShow(string prefab)
		{
			return(IsFirework(prefab) || prefab == Thunderstone);
		}

		/// <summary>
		/// Gets what a firework costs from Hildir, or a thunderstone from Haldor
		/// </summary>
		/// <param name="prefab">Its prefab name</param>
		/// <returns>The coins</returns>
		internal static int PriceOf(string prefab)
		{
			if (prefab == Thunderstone)
			{
				return(ThunderstonePrice);
			}
			return((prefab == PrefabOf(White)) ? WhitePrice : ColorPrice);
		}

		/// <summary>
		/// Checks whether an item is what a show's finale sets off besides its fireworks
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True for a thunderstone or a surtling core</returns>
		internal static bool IsFinaleItem(string prefab)
		{
			return(prefab == Thunderstone || prefab == SurtlingCore);
		}

		/// <summary>
		/// Picks what the Jarl sets off next from what they carry for a show - one firework at a time while any is left
		/// besides the finale's FinaleColored in the city's color, and once none is, the finale: those in its color and
		/// its thunderstone or surtling core, all at once
		/// </summary>
		/// <param name="held">What they carry for the show, each item's prefab name and how many</param>
		/// <param name="cityPrefab">The prefab of the firework in the city's color</param>
		/// <param name="finale">Set to whether it's the finale</param>
		/// <returns>Each item to set off, by its prefab name, or none when they carry nothing for the show</returns>
		internal static List<string> NextOfShow(List<KeyValuePair<string, int>> held, string cityPrefab, out bool finale)
		{
			int colored = 0;
			int fireworks = 0;
			foreach (KeyValuePair<string, int> entry in held)
			{
				if (IsFirework(entry.Key))
				{
					fireworks += entry.Value;
					colored += ((entry.Key == cityPrefab) ? entry.Value : 0);
				}
			}
			int kept = Mathf.Min(FinaleColored, colored);
			List<string> next = new List<string>();
			finale = (fireworks <= kept);
			if (!finale)
			{
				// The first left over from the finale - one in the city's color only past those kept for it
				int spareColored = colored - kept;
				foreach (KeyValuePair<string, int> entry in held)
				{
					if (IsFirework(entry.Key) && entry.Value > 0 && (entry.Key != cityPrefab || spareColored > 0))
					{
						next.Add(entry.Key);
						return(next);
					}
				}
				return(next);
			}
			for (int i = 0; i < kept; i++)
			{
				next.Add(cityPrefab);
			}
			foreach (KeyValuePair<string, int> entry in held)
			{
				if (IsFinaleItem(entry.Key) && entry.Value > 0 && !next.Contains(entry.Key))
				{
					next.Add(entry.Key);
				}
			}
			return(next);
		}

		/// <summary>
		/// Picks what a city's show's finale sets off besides its fireworks - a surtling core of its own half the time when
		/// it has one, and otherwise a thunderstone
		/// </summary>
		/// <param name="hasCore">Whether the city's chests hold a surtling core</param>
		/// <param name="pick">Picks a number from 0 up to the number given</param>
		/// <returns>Thunderstone or SurtlingCore</returns>
		internal static string PickFinale(bool hasCore, System.Func<int, int> pick)
		{
			return((hasCore && pick(2) == 0) ? SurtlingCore : Thunderstone);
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
		/// Picks the colors of the fireworks a city buys - the first few in the city's color, for its finale, and each of
		/// the rest in the city's color half the time, and otherwise any color, white among them - in the order of Colors
		/// </summary>
		/// <param name="count">How many it buys</param>
		/// <param name="colored">How many of them are in the city's color for its finale, at most count</param>
		/// <param name="cityColor">The city's color, one of Colors</param>
		/// <param name="pick">Picks a number from 0 up to the number given</param>
		/// <returns>Each firework's prefab name and how many, none left out at 0</returns>
		internal static List<KeyValuePair<string, int>> Basket(int count, int colored, string cityColor, System.Func<int, int> pick)
		{
			int[] counts = new int[Colors.Length];
			int city = System.Array.IndexOf(Colors, cityColor);
			counts[city] += Mathf.Clamp(colored, 0, Mathf.Max(0, count));
			for (int i = Mathf.Max(0, colored); i < count; i++)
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
		/// Counts the items in a city's chests that match
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="match">Checks an item's prefab name</param>
		/// <returns>How many</returns>
		internal static int Held(Village village, System.Func<string, bool> match)
		{
			int held = 0;
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && match(item.m_dropPrefab.name))
					{
						held += item.m_stack;
					}
				}
			}
			return(held);
		}

		/// <summary>
		/// Gets what a city's show's finale sets off besides its fireworks
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Thunderstone or SurtlingCore</returns>
		internal static string FinaleOf(Village village)
		{
			return(village.Zdo.GetString(FinaleKey, Thunderstone));
		}

		/// <summary>
		/// Works out what a city preparing to celebrate still has to buy for its show (see ShortOf), or nothing while it
		/// isn't preparing
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="colored">Set to how many of the fireworks have to be in its color for its finale</param>
		/// <param name="thunderstone">Set to whether it has to buy a thunderstone for its finale</param>
		/// <returns>How many fireworks</returns>
		internal static int Short(Village village, out int colored, out bool thunderstone)
		{
			colored = 0;
			thunderstone = false;
			if (!CityCelebration.Preparing(village))
			{
				return(0);
			}
			string cityPrefab = PrefabOf(ColorFor(CityColors.Of(village.Zdo).Name));
			int wanted = village.Zdo.GetInt(CityCelebration.FireworksKey, 0);
			int held = Held(village, IsFirework);
			int heldColored = Held(village, (string prefab) => prefab == cityPrefab);
			bool wantsThunderstone = (FinaleOf(village) == Thunderstone);
			return(ShortOf(wanted, held, heldColored, wantsThunderstone, Held(village, (string prefab) => prefab == Thunderstone), out colored, out thunderstone));
		}

		/// <summary>
		/// Works out what a city still has to buy for its show - the fireworks it wants less those in its chests, at least
		/// FinaleColored of them in its color, those in its color it has counting toward them, and the thunderstone of its
		/// finale when it has none
		/// </summary>
		/// <param name="wanted">How many fireworks its show wants, the finale's among them</param>
		/// <param name="held">How many fireworks its chests hold</param>
		/// <param name="heldColored">How many of those are in its color</param>
		/// <param name="wantsThunderstone">Whether its finale sets off a thunderstone</param>
		/// <param name="heldThunderstones">How many thunderstones its chests hold</param>
		/// <param name="colored">Set to how many of the fireworks it buys have to be in its color</param>
		/// <param name="thunderstone">Set to whether it buys a thunderstone</param>
		/// <returns>How many fireworks it buys</returns>
		internal static int ShortOf(int wanted, int held, int heldColored, bool wantsThunderstone, int heldThunderstones, out int colored, out bool thunderstone)
		{
			int count = Mathf.Max(0, wanted - held);
			colored = Mathf.Min(count, Mathf.Max(0, FinaleColored - heldColored));
			thunderstone = (wantsThunderstone && heldThunderstones == 0);
			return(count);
		}

		/// <summary>
		/// Picks what a city still has to buy for its show - the thunderstone for its finale first, so it's bought before
		/// any firework when the coins run short, then the fireworks in its color for its finale, and the rest in its
		/// color half the time (see Basket)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Each item's prefab name and how many, or none when it has them all</returns>
		internal static List<KeyValuePair<string, int>> BasketFor(Village village)
		{
			int count = Short(village, out int colored, out bool thunderstone);
			List<KeyValuePair<string, int>> basket = Basket(count, colored, ColorFor(CityColors.Of(village.Zdo).Name), (int range) => Random.Range(0, range));
			if (thunderstone)
			{
				basket.Insert(0, new KeyValuePair<string, int>(Thunderstone, 1));
			}
			return(basket);
		}
	}
}
