using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Names the portals of a city's Player House (see CityPlayerHouse), which the game joins to any other portal of the
	/// same name - each a random name as it's built, and once the house is sold, each the first of CityHouse1 to
	/// CityHouse9 no other portal in the world has, or a random name when those are taken. No two share a name, so they
	/// lead nowhere, not even to each other, until their owner renames them
	/// </summary>
	/// <remarks>
	/// Only the server has every portal in the world, so the sale notes on the portals that they're waiting for their
	/// names (see AwaitName), and the server names them just before it next joins the world's portals (see NameSold)
	/// </remarks>
	internal static class CityPlayerHousePortals
	{
		/// <summary>
		/// What a sold house's portal is named, with a number from 1 to MostNumber after it - the most that fits in the
		/// VillagePortals.TagMax characters of a portal's name
		/// </summary>
		internal const string SoldName = "CityHouse";
		internal const int MostNumber = 9;

		/// <summary>
		/// What a random name starts with, which keeps Creature Marker from marking the portal, what the rest is made of,
		/// and how long it is in all - as long as a portal's name can be
		/// </summary>
		internal const string RandomPrefix = "__";
		internal const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
		internal const string Digits = "0123456789";
		internal const int RandomLength = VillagePortals.TagMax;

		/// <summary>
		/// On each portal of a house just sold, that it's waiting for the server to name it
		/// </summary>
		private static readonly int WaitingKey = "kriona.VikingVillages.playerHousePortalWaiting".GetStableHashCode();

		/// <summary>
		/// Gives a portal just built in a house for sale a random name no portal this game knows of has
		/// </summary>
		/// <param name="zdo">The portal's ZDO, owned by this client</param>
		public static void NameBuilt(ZDO zdo)
		{
			zdo.Set(ZDOVars.s_tag, RandomName(VillagePortals.PortalTags(zdo), Roll));
		}

		/// <summary>
		/// Notes on a portal of a house just sold that it's waiting for the server to name it
		/// </summary>
		/// <param name="zdo">The portal's ZDO, owned by this client</param>
		public static void AwaitName(ZDO zdo)
		{
			zdo.Set(WaitingKey, true);
		}

		/// <summary>
		/// Names the portals of sold houses waiting for their names, on the server - each a name no other portal has, the
		/// ones just named included
		/// </summary>
		public static void NameSold()
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null)
			{
				return;
			}
			foreach (ZDO portal in ZDOMan.instance.GetPortalList())
			{
				if (!portal.GetBool(WaitingKey))
				{
					continue;
				}
				string name = NameForSold(VillagePortals.PortalTags(portal), Roll);
				portal.SetOwner(ZDOMan.GetSessionID());
				portal.Set(ZDOVars.s_tag, name);
				portal.Set(WaitingKey, false);
				ZDOMan.instance.ForceSendZDO(portal.m_uid);
				Plugin.Log.LogInfo("City: named the sold Player House's portal at " + Coords.Of(portal.GetPosition()) + " " + name);
			}
		}

		/// <summary>
		/// Picks the name of a sold house's portal - SoldName with the first number no portal has, or a random name when
		/// they're all taken
		/// </summary>
		/// <param name="taken">The names of the world's other portals</param>
		/// <param name="roll">Picks a number from 0 up to but not including the one given</param>
		/// <returns>The name</returns>
		internal static string NameForSold(ICollection<string> taken, System.Func<int, int> roll)
		{
			HashSet<string> used = new HashSet<string>(taken, System.StringComparer.OrdinalIgnoreCase);
			for (int number = 1; number <= MostNumber; number++)
			{
				if (!used.Contains(SoldName + number))
				{
					return(SoldName + number);
				}
			}
			return(RandomName(taken, roll));
		}

		/// <summary>
		/// Makes a random name no portal has - RandomPrefix, then letters and numbers up to RandomLength, with at least one
		/// of each
		/// </summary>
		/// <param name="taken">The names of the world's other portals</param>
		/// <param name="roll">Picks a number from 0 up to but not including the one given</param>
		/// <returns>The name</returns>
		internal static string RandomName(ICollection<string> taken, System.Func<int, int> roll)
		{
			HashSet<string> used = new HashSet<string>(taken, System.StringComparer.OrdinalIgnoreCase);
			string all = Letters + Digits;
			while (true)
			{
				string name = RandomPrefix;
				while (name.Length < RandomLength)
				{
					name += all[roll(all.Length)];
				}
				if (name.IndexOfAny(Letters.ToCharArray()) >= 0 && name.IndexOfAny(Digits.ToCharArray()) >= 0 && !used.Contains(name))
				{
					return(name);
				}
			}
		}

		/// <summary>
		/// Picks a random number with the game's own random numbers
		/// </summary>
		/// <param name="count">One more than the highest it can be</param>
		/// <returns>The number, from 0</returns>
		private static int Roll(int count)
		{
			return(Random.Range(0, count));
		}
	}
}
